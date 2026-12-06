using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Pegar y disparar.
    /// - Puños (sin arma, clic izquierdo): combo de 3 golpes (el tercero, un gancho más fuerte). Se orienta solo hacia
    ///   el objetivo más cercano delante y da un paso. Cuesta energía; agotado, pega la mitad.
    /// - Pistola: clic derecho apunta (cámara al hombro, mira y paso lento) y el izquierdo dispara (semiautomática).
    ///   Desde la cadera también se puede, con más dispersión. Cada tiro abre la dispersión (bloom), que se cierra
    ///   sola, y da retroceso a la cámara. R recarga del inventario. El tiro sale de la cámara (lo que hay bajo la
    ///   mira) y se comprueba desde el arma, así que una pared delante del cañón lo para. Tiro en la cabeza ×2.5.
    /// - Armas blancas (2026-11-28: bate, navaja, botella): el mismo combo que los puños con el daño y el alcance del
    ///   arma; la navaja y la botella rota cortan (sangrado); la botella se rompe al primer golpe y queda la botella
    ///   rota; apuntando, la botella se lanza (<see cref="ThrownBottle"/>). El tercer golpe del bate tumba.
    /// - En cobertura sin asomarse, disparar es tirar a ciegas por encima (o por el borde): sin mira y con mucha
    ///   dispersión, pero sin enseñar el cuerpo.
    /// - Sin arma, apuntar (clic derecho) y pegar empuja (y tumba un poco); si el otro empuña un arma y está delante,
    ///   a veces se la quita (te la quedas con lo que le quedara en el cargador).
    /// - Las armas baratas se encasquillan (<see cref="ItemDef.JamChance"/>): clic y hay que recargar (R).
    /// Los golpes buscan <see cref="Health"/> en lo que tocan y empujan los Rigidbody.
    /// </summary>
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] ThirdPersonCamera followCamera;
        [Tooltip("Punta del cañón (hija del modelo de la pistola).")]
        [SerializeField] Transform muzzle;
        [SerializeField] GameObject pistolModel;
        [SerializeField] Transform fist;
        [SerializeField] LayerMask mask = ~(1 << 2);
        [SerializeField] float[] punchDamage = { 12f, 12f, 24f };
        [SerializeField] float punchStamina = 7f;

        PlayerMovement movement;
        PlayerAnimator animator;
        PlayerInventory inventory;
        PlayerVitals vitals;
        PlayerCover cover;
        PlayerClimb climb;
        CharacterController controller;
        Health ownHealth;
        VehicleEntry entry;
        readonly RaycastHit[] driveByHits = new RaycastHit[16];
        AudioSource audioSource;
        AudioClip shotClip, punchClip, clickClip;
        Light flash;
        float flashUntil, nextShot, bloom, hipFireUntil, blindUntil;
        // Piezas (WeaponParts): cuándo se puede disparar tras sacar el arma, desde cuándo se apunta, y el haz del láser.
        float drawReadyAt, aimingSince = -1f;
        int drawnSlot = -2;
        LineRenderer laserBeam;
        string reloadingId, jammedId;
        ItemDef swingWeapon; // el arma blanca del golpe en curso (null: puños)
        static AudioClip glassClip;
        float reloadEnd;
        int combo;
        bool punching, punchLanded, queuedPunch, tiredPunch;
        float punchStart, punchEnd, punchHitAt, comboUntil;
        Vector3 fistRest;
        readonly List<GameObject> holes = new();
        string shownWeaponId = "-";
        string shownLook;
        static Material holeMaterial;

        public bool IsAiming { get; private set; }
        public bool Reloading => reloadingId != null;
        /// <summary>El arma equipada está encasquillada (hay que recargar).</summary>
        public bool Jammed => jammedId != null && WeaponId == jammedId;
        /// <summary>Disparando a ciegas desde la cobertura (el arma, por encima o por el borde).</summary>
        public bool BlindFiring => Time.time < blindUntil;
        public float ReloadProgress => Reloading ? 1f - Mathf.Clamp01((reloadEnd - Time.time) / ItemCatalog.Get(reloadingId).ReloadSeconds) : 0f;
        public float CurrentSpread { get; private set; }
        public float LastHitTime { get; private set; } = -10f;
        public bool LastHitKilled { get; private set; }
        /// <summary>Se ve la mira: apuntando o justo después de disparar desde la cadera.</summary>
        public bool ShowCrosshair => IsAiming || Time.time < hipFireUntil;
        /// <summary>
        /// Cuánto hay que recoger el arma porque delante hay una pared o un obstáculo (0 libre, 1 sin nada de sitio;
        /// 2026-12-02, petición del usuario: «el arma nunca debe atravesar paredes»). El arma se acerca al pecho y sube
        /// el cañón; desde <see cref="ObstructedAt"/> no se puede disparar.
        /// </summary>
        public float WeaponObstruction { get; private set; }
        public const float ObstructedAt = 0.6f;
        /// <summary>No hay sitio para apuntar desde aquí (para el HUD y para no disparar).</summary>
        public bool WeaponBlocked => WeaponRaised && WeaponObstruction >= ObstructedAt;
        /// <summary>Lo último que tapó el arma (para depurar y tests).</summary>
        public Collider ObstructedBy { get; private set; }

        /// <summary>Con el arma levantada (apuntando o justo después de disparar desde la cadera). Para la animación.</summary>
        public bool WeaponRaised => IsAiming || Time.time < hipFireUntil || BlindFiring;
        /// <summary>Puñetazo en curso: cuánto ha salido el puño (0–1, sale y vuelve), con qué mano (+1 derecha) y si es el gancho.</summary>
        public float PunchExtend { get; private set; }
        public int PunchSide { get; private set; } = 1;
        public bool PunchIsHook => combo == 2;
        public bool Punching => punching;
        /// <summary>Por dónde va el puñetazo (0–1; el golpe llega en 0.45).</summary>
        public float PunchProgress => punching ? Mathf.Clamp01((Time.time - punchStart) / Mathf.Max(0.01f, punchEnd - punchStart)) : 0f;
        /// <summary>Golpe de la combinación (0, 1, 2), para variar el clip.</summary>
        public int Combo => combo;
        /// <summary>Inclinación de la mira (grados, positivo hacia abajo), para subir o bajar los brazos y la pistola.</summary>
        public float AimPitch { get; private set; }

        /// <summary>Cómo se coge el arma que lleva (<see cref="WeaponHold"/>); pistola si no lleva.</summary>
        public HoldStyle Hold { get; private set; }

        /// <summary>Retroceso del arma en la mano (1 justo al disparar, baja solo).</summary>
        float gunKick;

        /// <summary>Retroceso del arma ahora (1 al disparar, baja solo): el índice aprieta el gatillo con él.</summary>
        public float GunKick => gunKick;
        /// <summary>El arma equipada (null = puños), para el animador (dónde va la mano izquierda).</summary>
        public string WeaponId => inventory && inventory.EquippedWeapon != null ? inventory.EquippedWeapon.Id : null;
        /// <summary>Apuntando desde el coche (drive-by).</summary>
        public bool DriveByAiming { get; private set; }
        /// <summary>Apuntando desde el coche hacia delante: no se puede disparar (el parabrisas).</summary>
        public bool DriveByBlocked { get; private set; }

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            animator = GetComponent<PlayerAnimator>();
            inventory = GetComponent<PlayerInventory>();
            vitals = GetComponent<PlayerVitals>();
            cover = GetComponent<PlayerCover>();
            climb = GetComponent<PlayerClimb>();
            controller = GetComponent<CharacterController>();
            ownHealth = GetComponent<Health>();
            if (ownHealth) ownHealth.Damaged += info => ThirdPersonCamera.Shake(info.Kind == DamageKind.Bullet ? 0.45f : 0.25f);
            entry = GetComponent<VehicleEntry>();
            if (!followCamera) followCamera = FindAnyObjectByType<ThirdPersonCamera>();
            if (fist) fistRest = fist.localPosition;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            shotClip = ProceduralSfx.Gunshot();
            punchClip = ProceduralSfx.Punch();
            clickClip = ProceduralSfx.Click();

            flash = new GameObject("FogonazoLuz").AddComponent<Light>();
            flash.transform.SetParent(muzzle ? muzzle : transform, false);
            if (!muzzle) flash.transform.localPosition = new Vector3(0.3f, 1.4f, 0.6f);
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.75f, 0.4f);
            flash.range = 6f;
            flash.intensity = 4f;
            flash.enabled = false;
        }

        // Subiendo, bajando o forzando un coche no se apunta ni se pega (las manos están en la puerta).
        bool CanAct => controller.enabled && !GameUi.MenuOpen && !(vitals && vitals.Dead) && !(climb && climb.Climbing) && !(entry && entry.Boarding);

        void Update()
        {
            var weapon = inventory ? inventory.EquippedWeapon : null;
            bool can = CanAct;
            var actions = GameInput.Actions;
            if (entry && entry.IsDriving)
            {
                DriveByUpdate(weapon);
                return;
            }
            if (DriveByAiming) EndDriveBy();

            // Con un arma blanca no se apunta (salvo la botella, para lanzarla).
            IsAiming = can && weapon != null && (!weapon.Melee || weapon.Throwable) && actions.Aim.IsPressed();
            if (movement)
            {
                movement.Aiming = IsAiming || (can && Time.time < hipFireUntil);
                movement.AimYaw = followCamera ? followCamera.Yaw : transform.eulerAngles.y;
            }
            if (cover)
            {
                cover.Peeking = IsAiming && cover.InCover;
                cover.NeedsRoom = cover.Peeking && WeaponObstruction > 0.25f;
            }
            if (followCamera) followCamera.SetAiming(IsAiming, weapon != null ? weapon.AimFovScale : 1f);
            if (IsAiming && aimingSince < 0f) aimingSince = Time.time;
            else if (!IsAiming) aimingSince = -1f;
            TrackDraw(weapon);
            // En cobertura, al apuntar se gira hacia la mira deprisa pero sin saltos (2026-12-02: transiciones suaves).
            if (IsAiming && cover && cover.InCover)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, movement.AimYaw, 0f), 900f * Time.deltaTime);

            bloom = Mathf.MoveTowards(bloom, 0f, 6f * Time.deltaTime);
            float speed = movement ? movement.PlanarVelocity.magnitude : 0f;
            CurrentSpread = weapon != null && !weapon.Melee ? CombatMath.PartSpread(weapon, IsAiming, AimSettled(weapon), speed, bloom, movement && movement.Crouching) * WoundSpread : 0f;
            flash.enabled = Time.time < flashUntil;
            UpdateLaser(weapon);
            UpdateReload(weapon);
            UpdateVisuals(weapon);
            if (!can)
            {
                punching = queuedPunch = false;
                return;
            }

            if (actions.Reload.WasPressedThisFrame() && weapon != null && weapon.UsesAmmo) StartReload(weapon);
            if (weapon == null || weapon.Melee)
            {
                if (actions.Attack.WasPressedThisFrame())
                {
                    if (weapon != null && weapon.Throwable && IsAiming) ThrowBottle(weapon);
                    else if (weapon == null && actions.Aim.IsPressed() && !(cover && cover.InCover)) Shove();
                    else RequestPunch();
                }
            }
            else if (TriggerPulled(weapon))
            {
                if (cover && cover.InCover && !IsAiming) Fire(weapon, blind: true);
                else Fire(weapon);
            }
            TickPunch();
        }

        // ---------- Desde el coche (drive-by) ----------

        /// <summary>
        /// Conduciendo: con el arma equipada, apuntar (clic derecho / LT) suelta la cámara y saca la mira; disparar tira
        /// por la ventanilla hacia donde apunta la cámara, a los lados o atrás (hacia delante no: el parabrisas). Mismo
        /// daño, munición, recarga y avisos (NpcAlerts: testigos y policía) que a pie; más dispersión con la velocidad.
        /// </summary>
        void DriveByUpdate(ItemDef weapon)
        {
            var actions = GameInput.Actions;
            var car = entry.CurrentVehicle;
            bool dead = vitals && vitals.Dead;
            bool aiming = weapon != null && !weapon.Melee && !GameUi.MenuOpen && !dead && actions.Aim.IsPressed();
            IsAiming = aiming;
            DriveByAiming = aiming;
            if (followCamera) followCamera.FreeLook = aiming;
            punching = queuedPunch = false;
            bloom = Mathf.MoveTowards(bloom, 0f, 6f * Time.deltaTime);
            float speed = car ? car.ForwardSpeed : 0f;
            CurrentSpread = weapon != null ? CombatMath.DriveBySpread(weapon.Spread, speed, bloom) * WoundSpread : 0f;
            flash.enabled = Time.time < flashUntil;
            UpdateReload(weapon);
            var aimRay = followCamera ? followCamera.AimRay : new Ray(transform.position, transform.forward);
            DriveByBlocked = aiming && car && !CombatMath.DriveByAllowed(aimRay.direction, car.transform.forward);
            if (weapon == null || weapon.Melee || GameUi.MenuOpen || dead) return;
            if (actions.Reload.WasPressedThisFrame()) StartReload(weapon);
            if (aiming && !DriveByBlocked && TriggerPulled(weapon)) FireFromCar(weapon, car, aimRay);
        }

        void EndDriveBy()
        {
            DriveByAiming = DriveByBlocked = false;
            if (followCamera) followCamera.FreeLook = false;
        }

        /// <summary>Las automáticas disparan mientras se mantiene el botón; las demás, una vez por pulsación.</summary>
        static bool TriggerPulled(ItemDef weapon)
            => weapon.Automatic ? GameInput.Actions.Attack.IsPressed() : GameInput.Actions.Attack.WasPressedThisFrame();

        /// <summary>Con un brazo herido se dispersa más (WoundState.SpreadFactor).</summary>
        float WoundSpread => ownHealth ? ownHealth.Wounds.SpreadFactor : 1f;

        /// <summary>Con un brazo herido, la mira tiembla: el tiro se desvía un poco, despacio (ruido de Perlin), hasta 1.5°.</summary>
        Vector3 Tremor(Vector3 dir)
        {
            float amount = ownHealth ? ownHealth.Wounds.ArmPenalty * 1.5f : 0f;
            if (amount <= 0.01f) return dir;
            float t = Time.time * 1.7f;
            var offset = new Vector2(Mathf.PerlinNoise(t, 3.1f) - 0.5f, Mathf.PerlinNoise(7.3f, t) - 0.5f) * 2f;
            return CombatMath.Scatter(dir, amount, offset);
        }

        /// <summary>
        /// La bala o los perdigones de un disparo, desde <paramref name="origin"/> hacia <paramref name="dir"/>: daño,
        /// agujero (no en los personajes: ahí sale sangre) y aviso del recorrido para la supresión de los NPC. Con
        /// <paramref name="wallHit"/> (el cañón metido en una pared), todo se queda en ella.
        /// </summary>
        void Shoot(ItemDef weapon, Vector3 origin, Vector3 dir, VehicleController car, RaycastHit? wallHit)
        {
            int pellets = Mathf.Max(1, weapon.Pellets);
            // La cámara se sacude con el disparo: más cuanto más pega el arma (y con perdigones).
            ThirdPersonCamera.Shake(Mathf.Clamp(0.06f + weapon.Damage * pellets * 0.004f, 0.06f, 0.35f));
            bool fromCar = entry && entry.IsDriving;
            for (int p = 0; p < pellets; p++)
            {
                var d = pellets > 1 ? CombatMath.Scatter(dir, weapon.PelletSpread, Random.insideUnitCircle) : dir;
                RaycastHit hit = default;
                bool any;
                if (wallHit.HasValue)
                {
                    hit = wallHit.Value;
                    any = true;
                }
                else if (fromCar) any = NearestHit(new Ray(origin, d), weapon.Range, car, out hit);
                else any = Physics.Raycast(origin, d, out hit, weapon.Range, mask, QueryTriggerInteraction.Ignore);
                if (any)
                {
                    // La zona (cabeza, tronco, brazo o pierna) la decide Health con el punto de impacto (DamageModel).
                    ApplyHit(hit.collider, hit.rigidbody, hit.point, d, weapon.Damage, DamageKind.Bullet, pellets > 1 ? 1.5f : 4f);
                    CarDamage.BulletHit(hit.collider, hit.point, d); // un coche: bollo y, en las ventanillas, cristal roto
                    var victim = hit.collider.GetComponentInParent<Health>();
                    if (!(victim && victim.IsCharacter) && p < 3) BulletHole(hit);
                }
                NpcAlerts.Bullet(origin, any ? hit.point : origin + d * weapon.Range, gameObject);
            }
        }

        /// <summary>Un disparo desde el coche por <paramref name="aimRay"/> (público para los tests).</summary>
        public void FireFromCar(ItemDef weapon, VehicleController car, Ray aimRay)
        {
            if (Reloading || Time.time < nextShot || JamCheck(weapon)) return;
            int rounds = inventory.Magazine(weapon.Id);
            if (rounds <= 0)
            {
                audioSource.PlayOneShot(clickClip);
                nextShot = Time.time + 0.25f;
                StartReload(weapon);
                return;
            }
            inventory.SetMagazine(weapon.Id, rounds - 1);
            inventory.SoilAt(inventory.EquippedSlot);
            nextShot = Time.time + weapon.FireInterval;

            // Sale por la ventanilla del lado al que se apunta (a la altura de la cabeza del conductor).
            var carT = car ? car.transform : transform;
            float side = Vector3.Dot(aimRay.direction, carT.right) >= 0f ? 1f : -1f;
            var origin = transform.position + Vector3.up * 1.1f + carT.right * (side * 0.9f);
            var target = NearestHit(aimRay, weapon.Range, car, out var aimHit) ? aimHit.point : aimRay.GetPoint(weapon.Range);
            var dir = Tremor(CombatMath.Scatter((target - origin).normalized, CurrentSpread, Random.insideUnitCircle));
            bloom = Mathf.Min(bloom + weapon.Bloom, weapon.MaxBloom);
            Shoot(weapon, origin, dir, car, null);
            var shotAt = aimHit.collider ? aimHit.collider.GetComponentInParent<Health>() : null;
            NpcAlerts.Gunshot(transform.position, gameObject, shotAt ? shotAt.gameObject : null, weapon.Suppressed);
            if (followCamera) followCamera.AddRecoil(weapon.Recoil * 0.7f, Random.Range(-0.4f, 0.4f));
            flashUntil = Time.time + 0.05f;
            audioSource.PlayOneShot(ProceduralSfx.GunshotFor(weapon.Id, weapon.Suppressed), weapon.Suppressed ? 0.6f : 0.9f);
        }

        /// <summary>El primer impacto del rayo que no sea el propio coche ni el jugador.</summary>
        bool NearestHit(Ray ray, float range, VehicleController car, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(ray, driveByHits, range, mask, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = driveByHits[i];
                if (car && h.collider.transform.IsChildOf(car.transform)) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    best = h;
                }
            }
            return bestDist < float.MaxValue;
        }

        // ---------- Pistola ----------

        /// <summary>Encasquillada (o se encasquilla ahora): clic y no sale el tiro. True si no se dispara.</summary>
        bool JamCheck(ItemDef weapon)
        {
            if (jammedId == weapon.Id)
            {
                if (GameInput.Actions.Attack.WasPressedThisFrame()) audioSource.PlayOneShot(clickClip);
                return true;
            }
            // Sucia se encasquilla más (WeaponParts.JamChance: la del arma + 1 % del todo sucia).
            float chance = WeaponParts.JamChance(weapon, inventory ? inventory.DirtAt(inventory.EquippedSlot) : 0f);
            if (chance <= 0f || Random.value >= chance) return false;
            jammedId = weapon.Id;
            audioSource.PlayOneShot(clickClip);
            nextShot = Time.time + 0.25f;
            return true;
        }

        /// <summary>Apuntando y ya asentado (la mira de punto rojo tarda <see cref="ItemDef.AimSeconds"/>).</summary>
        bool AimSettled(ItemDef weapon) => IsAiming && aimingSince >= 0f && Time.time - aimingSince >= weapon.AimSeconds;

        /// <summary>Al sacar otra arma, no dispara hasta pasado su <see cref="ItemDef.DrawSeconds"/> (la culata plegable).</summary>
        void TrackDraw(ItemDef weapon)
        {
            int slot = inventory ? inventory.EquippedSlot : -1;
            if (slot == drawnSlot) return;
            drawnSlot = slot;
            drawReadyAt = Time.time + (weapon != null ? weapon.DrawSeconds : 0f);
        }

        /// <summary>El láser: de noche, el haz se ve desde el cañón hasta donde apunta (la pega del láser).</summary>
        void UpdateLaser(ItemDef weapon)
        {
            bool night = WeatherSystem.Instance && DayCycleMath.Daylight(WeatherSystem.Instance.Hour) < 0.35f;
            bool show = weapon != null && weapon.Laser && night && (IsAiming || DriveByAiming) && muzzle;
            if (!show)
            {
                if (laserBeam) laserBeam.enabled = false;
                return;
            }
            if (!laserBeam)
            {
                laserBeam = new GameObject("HazLaser").AddComponent<LineRenderer>();
                laserBeam.positionCount = 2;
                laserBeam.startWidth = laserBeam.endWidth = 0.008f;
                laserBeam.material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
                laserBeam.material.color = new Color(1f, 0.1f, 0.08f);
                laserBeam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var ray = followCamera ? followCamera.AimRay : new Ray(muzzle.position, muzzle.forward);
            var end = Physics.Raycast(ray, out var hit, weapon.Range, mask, QueryTriggerInteraction.Ignore) ? hit.point : ray.GetPoint(weapon.Range);
            laserBeam.enabled = true;
            laserBeam.SetPosition(0, muzzle.position);
            laserBeam.SetPosition(1, end);
        }

        void Fire(ItemDef weapon, bool blind = false)
        {
            if (Reloading || Time.time < nextShot || Time.time < drawReadyAt || JamCheck(weapon)) return;
            // Sin sitio para el arma (pegado a la pared, en medio de una cobertura alta): no sale el tiro.
            if (!blind && WeaponObstruction >= ObstructedAt) return;
            int rounds = inventory.Magazine(weapon.Id);
            if (rounds <= 0)
            {
                audioSource.PlayOneShot(clickClip);
                nextShot = Time.time + 0.25f;
                StartReload(weapon);
                return;
            }
            inventory.SetMagazine(weapon.Id, rounds - 1);
            inventory.SoilAt(inventory.EquippedSlot);
            nextShot = Time.time + weapon.FireInterval;

            float yaw = movement ? movement.AimYaw : transform.eulerAngles.y;
            if (blind) blindUntil = Time.time + 0.5f;
            else if (!IsAiming)
            {
                hipFireUntil = Time.time + 0.6f;
                if (!(cover && cover.InCover)) transform.rotation = Quaternion.Euler(0f, yaw, 0f); // gira hacia la mira
            }

            var chest = transform.position + Vector3.up * 1.35f;
            var origin = muzzle ? muzzle.position : chest + transform.forward * 0.5f;
            if (blind)
            {
                // A ciegas: el arma asoma por encima de la cobertura baja o por el borde de la alta.
                var edge = cover.EdgeDirection;
                origin = cover.LowCover || edge.sqrMagnitude < 0.01f
                    ? transform.position + Vector3.up * 1.45f - cover.WallNormal * 0.45f
                    : chest + edge.normalized * 0.55f - cover.WallNormal * 0.3f;
                chest = origin;
            }
            var aimRay = followCamera ? followCamera.AimRay : new Ray(chest, transform.forward);
            var target = Physics.Raycast(aimRay, out var aimHit, weapon.Range, mask, QueryTriggerInteraction.Ignore) ? aimHit.point : aimRay.GetPoint(weapon.Range);
            var toTarget = target - origin;
            if (Vector3.Dot(toTarget, aimRay.direction) <= 0.1f) toTarget = aimRay.direction; // la mira apunta a algo detrás del arma
            var dir = Tremor(CombatMath.Scatter(toTarget.normalized, blind ? CombatMath.BlindFireSpread(CurrentSpread) : CurrentSpread, Random.insideUnitCircle));
            bloom = Mathf.Min(bloom + weapon.Bloom, weapon.MaxBloom);

            // Del pecho al cañón: si el cañón está metido en una pared, el tiro (todos los perdigones) se queda en ella.
            bool blocked = Physics.Linecast(chest, origin, out var wallHit, mask, QueryTriggerInteraction.Ignore);
            Shoot(weapon, origin, dir, null, blocked ? wallHit : null);
            // Los NPC lo oyen: los civiles huyen y los grupos responden (a quien se apuntaba, aunque se fallara).
            var shotAt = aimHit.collider ? aimHit.collider.GetComponentInParent<Health>() : null;
            NpcAlerts.Gunshot(transform.position, gameObject, shotAt ? shotAt.gameObject : null, weapon.Suppressed);

            if (followCamera) followCamera.AddRecoil(weapon.Recoil, Random.Range(-0.4f, 0.4f));
            gunKick = 1f;
            flashUntil = Time.time + 0.05f;
            audioSource.PlayOneShot(ProceduralSfx.GunshotFor(weapon.Id, weapon.Suppressed), weapon.Suppressed ? 0.6f : 0.9f);
        }

        void StartReload(ItemDef weapon)
        {
            if (!weapon.UsesAmmo || Reloading) return;
            bool jammed = jammedId == weapon.Id;
            if (!jammed && (inventory.Magazine(weapon.Id) >= weapon.MagazineSize || !inventory.Items.Has(weapon.AmmoId))) return;
            reloadingId = weapon.Id;
            reloadEnd = Time.time + weapon.ReloadSeconds;
            audioSource.PlayOneShot(clickClip, 0.5f);
        }

        void UpdateReload(ItemDef weapon)
        {
            if (!Reloading) return;
            bool driving = entry && entry.IsDriving;
            if (weapon == null || weapon.Id != reloadingId || !(CanAct || driving)) reloadingId = null; // cambió de arma: se cancela
            else if (Time.time >= reloadEnd)
            {
                inventory.Reload(reloadingId);
                if (jammedId == reloadingId) jammedId = null; // desencasquillada
                reloadingId = null;
                audioSource.PlayOneShot(clickClip, 0.7f);
            }
        }

        /// <summary>
        /// Lo que estorba al arma levantada: del hombro hacia donde apunta, lo que mide el brazo con el arma. Devuelve 0 si
        /// cabe y hasta 1 si la pared está pegada al hombro. Una esfera fina, una vez por fotograma solo apuntando.
        /// </summary>
        float MeasureObstruction(Transform gun, Vector3 pivotLocal)
        {
            var parent = gun.parent ? gun.parent : transform;
            var shoulder = parent.TransformPoint(pivotLocal);
            var dir = parent.TransformDirection(Quaternion.Euler(AimPitch, 0f, 0f) * Vector3.forward);
            float barrel = muzzle ? Vector3.Distance(gun.position, muzzle.position) : 0.2f;
            float need = WeaponHold.AimOffset(Hold).magnitude + barrel + 0.04f;
            if (Physics.SphereCast(shoulder - dir * 0.05f, 0.05f, dir, out var hit, need + 0.05f, mask, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform) && hit.collider.GetComponentInParent<Health>() == null)
            {
                ObstructedBy = hit.collider;
                return CombatMath.WeaponObstruction(hit.distance - 0.05f, need);
            }
            ObstructedBy = null;
            return 0f;
        }

        void BulletHole(RaycastHit hit)
        {
            if (!holeMaterial)
            {
                holeMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                holeMaterial.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f));
            }
            var hole = GameObject.CreatePrimitive(PrimitiveType.Quad);
            hole.name = "Impacto";
            Destroy(hole.GetComponent<Collider>());
            hole.GetComponent<Renderer>().sharedMaterial = holeMaterial;
            hole.transform.SetPositionAndRotation(hit.point + hit.normal * 0.01f, Quaternion.LookRotation(-hit.normal));
            hole.transform.localScale = Vector3.one * 0.09f;
            if (hit.collider.GetComponentInParent<Health>() || hit.rigidbody) hole.transform.SetParent(hit.collider.transform, true);
            holes.Add(hole);
            if (holes.Count > 40)
            {
                if (holes[0]) Destroy(holes[0]);
                holes.RemoveAt(0);
            }
        }

        // ---------- Puños ----------

        void RequestPunch()
        {
            if (cover && cover.InCover) return;
            if (punching) queuedPunch = true; // se encadena al acabar este
            else StartPunch();
        }

        void StartPunch()
        {
            combo = Time.time < comboUntil ? (combo + 1) % 3 : 0;
            tiredPunch = vitals && !vitals.Stamina.TrySpend(punchStamina);
            var w = inventory ? inventory.EquippedWeapon : null;
            swingWeapon = w != null && w.Melee ? w : null;
            float baseDuration = swingWeapon != null ? swingWeapon.FireInterval : 0.32f;
            float duration = combo == 2 ? baseDuration * 1.55f : baseDuration;
            punching = true;
            punchLanded = queuedPunch = false;
            punchStart = Time.time;
            punchEnd = Time.time + duration;
            punchHitAt = Time.time + duration * 0.45f;

            // Se orienta al objetivo más cercano delante (o hacia donde se pide ir) y da un paso.
            var target = FindMeleeTarget();
            var input = movement ? movement.InputDirection : Vector3.zero;
            Vector3 face = target ? target.transform.position - transform.position : input.sqrMagnitude > 0.1f ? input : transform.forward;
            face.y = 0f;
            if (face.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(face);
            if (movement) movement.AddImpulse(transform.forward * (combo == 2 ? 3.5f : 2f));
        }

        void TickPunch()
        {
            if (!punching) return;
            if (!punchLanded && Time.time >= punchHitAt)
            {
                punchLanded = true;
                PunchHit();
            }
            if (Time.time < punchEnd) return;
            punching = false;
            comboUntil = Time.time + 0.45f;
            if (queuedPunch) StartPunch();
        }

        void PunchHit()
        {
            var w = swingWeapon;
            float reach = w != null ? w.Range : 0.85f;
            var center = transform.position + Vector3.up * 1.2f + transform.forward * reach;
            float damage = (w != null ? w.Damage * (combo == 2 ? 1.6f : 1f) : punchDamage[Mathf.Clamp(combo, 0, punchDamage.Length - 1)]) * (tiredPunch ? 0.5f : 1f);
            var kind = w != null && w.Cuts ? DamageKind.Cut : DamageKind.Melee;
            var done = new HashSet<Object>();
            bool any = false, anyone = false;
            foreach (var c in Physics.OverlapSphere(center, w != null ? 0.7f : 0.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.transform.IsChildOf(transform)) continue;
                var key = (Object)c.GetComponentInParent<Health>() ?? c.attachedRigidbody;
                if (key == null || !done.Add(key)) continue;
                ApplyHit(c, c.attachedRigidbody, c.ClosestPoint(center), transform.forward, damage, kind, combo == 2 ? 6f : 3f);
                any = true;
                var npc = c.GetComponentInParent<NpcBrain>();
                if (npc) anyone = true;
                // El tercer golpe del bate tumba (se levanta después, si puede).
                if (npc && !npc.Dead && w != null && w.Id == ItemCatalog.Bat && combo == 2)
                    npc.Shove(transform.forward * 3.5f + Vector3.up * 1.5f, gameObject);
            }
            if (any) audioSource.PlayOneShot(punchClip);
            // La botella se rompe en el primer golpe que da a alguien: te quedas con la botella rota en la mano.
            if (anyone && w != null && w.BreaksInto != null && inventory) BreakHeldWeapon(w);
        }

        void BreakHeldWeapon(ItemDef w)
        {
            if (inventory.Items.Remove(w.Id, 1) <= 0) return;
            inventory.Items.Add(w.BreaksInto, 1);
            inventory.Equip(w.BreaksInto);
            glassClip ??= ProceduralSfx.Glass();
            audioSource.PlayOneShot(glassClip, 0.9f);
        }

        /// <summary>Apuntando con la botella: se lanza hacia la mira (se gasta).</summary>
        void ThrowBottle(ItemDef w)
        {
            if (Time.time < nextShot || inventory.Items.Remove(w.Id, 1) <= 0) return;
            nextShot = Time.time + 0.6f;
            var aimRay = followCamera ? followCamera.AimRay : new Ray(transform.position + Vector3.up * 1.5f, transform.forward);
            var target = Physics.Raycast(aimRay, out var hit, 35f, mask, QueryTriggerInteraction.Ignore) ? hit.point : aimRay.GetPoint(35f);
            var from = transform.position + Vector3.up * 1.6f + transform.right * 0.25f + transform.forward * 0.4f;
            ThrownBottle.Launch(from, target, gameObject);
            if (!inventory.Items.Has(w.Id)) inventory.Equip(null);
        }

        /// <summary>
        /// Empujón (sin arma, apuntando y pegando): al de delante le tumba un poco; si está empuñando un arma de frente
        /// a ti, a veces se la quitas (<see cref="CombatMath.DisarmChance"/>).
        /// </summary>
        void Shove()
        {
            if (punching || (vitals && !vitals.Stamina.TrySpend(punchStamina * 1.5f))) return;
            var target = FindMeleeTarget();
            StartPunch();
            punchLanded = true; // el empujón no hace el daño del puñetazo
            if (!target || (target.transform.position - transform.position).sqrMagnitude > 1.7f * 1.7f) return;
            var npc = target.GetComponent<NpcBrain>();
            var push = (target.transform.position - transform.position);
            push.y = 0f;
            push = push.normalized;
            target.TakeDamage(new DamageInfo(3f, DamageKind.Melee, target.transform.position + Vector3.up * 1.2f, push, gameObject));
            NpcAlerts.Hit(target.transform.position, gameObject, target.gameObject);
            audioSource.PlayOneShot(punchClip, 0.7f);
            if (!npc || npc.Dead) return;
            bool facing = Vector3.Angle(npc.transform.forward, -push) < 60f;
            if (npc.PistolOut && facing && Random.value < CombatMath.DisarmChance(npc.Aiming, vitals ? vitals.Stamina.Current / vitals.Stamina.Max : 1f))
            {
                var (id, rounds) = npc.Disarm(gameObject, out var taken);
                if (id != null && inventory)
                {
                    inventory.Items.AddStack(taken, out int slot); // con sus piezas
                    inventory.SetMagazineAt(slot, rounds);
                    inventory.EquipSlot(slot);
                }
                return;
            }
            npc.Shove(push * 2.6f + Vector3.up * 1.2f, gameObject);
        }

        Health FindMeleeTarget()
        {
            Health best = null;
            float bestSqr = 2.5f * 2.5f;
            var forward = movement && movement.InputDirection.sqrMagnitude > 0.1f ? movement.InputDirection.normalized : transform.forward;
            foreach (var c in Physics.OverlapSphere(transform.position + Vector3.up, 2.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var h = c.GetComponentInParent<Health>();
                if (!h || h == ownHealth || h.IsDead) continue;
                var d = h.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > bestSqr || Vector3.Angle(forward, d) > 70f) continue;
                bestSqr = d.sqrMagnitude;
                best = h;
            }
            return best;
        }

        // ---------- Común ----------

        void ApplyHit(Collider c, Rigidbody body, Vector3 point, Vector3 direction, float damage, DamageKind kind, float force)
        {
            var health = c.GetComponentInParent<Health>();
            if (health && health != ownHealth && !health.IsDead)
            {
                health.TakeDamage(new DamageInfo(damage, kind, point, direction, gameObject));
                if (kind is DamageKind.Melee or DamageKind.Cut) NpcAlerts.Hit(point, gameObject, health.gameObject);
                LastHitTime = Time.time;
                LastHitKilled = health.IsDead;
            }
            if (body && !body.isKinematic) body.AddForceAtPosition(direction * force, point, ForceMode.Impulse);
        }

        void UpdateVisuals(ItemDef weapon)
        {
            // Escalando no se ve: las manos van al borde.
            bool showPistol = weapon != null && !(climb && climb.Climbing);
            if (pistolModel && pistolModel.activeSelf != showPistol) pistolModel.SetActive(showPistol);
            if (pistolModel && weapon != null && weapon.Id != shownWeaponId)
            {
                WeaponModels.Show(pistolModel.transform, muzzle, weapon.Id); // subfusil, escopeta o cargador largo
                shownWeaponId = weapon.Id;
                shownLook = null;
            }
            // Las piezas, el acabado y la suciedad del arma en la mano (WeaponLook); se rehace si cambian.
            if (pistolModel && weapon != null && inventory && inventory.EquippedSlot >= 0)
            {
                var stack = inventory.Items[inventory.EquippedSlot];
                string look = $"{inventory.EquippedSlot}|{stack.Mods}|{stack.Metal}|{stack.Tape}|{Mathf.RoundToInt(stack.Dirt * 10f)}";
                if (look != shownLook)
                {
                    WeaponLook.Apply(pistolModel.transform, muzzle, stack);
                    shownLook = look;
                }
            }
            if (pistolModel && weapon != null)
            {
                // Se levanta al apuntar (a la altura de la barbilla, con los brazos casi estirados) y gira alrededor
                // del hombro siguiendo la mira arriba y abajo; baja al recargar.
                var t = pistolModel.transform;
                Hold = WeaponHold.Style(weapon.Id);
                bool raised = (IsAiming || Time.time < hipFireUntil || BlindFiring) && !weapon.Melee;
                float pitch = 0f;
                if (raised && followCamera)
                    pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(followCamera.AimRay.direction.y, -1f, 1f)) * Mathf.Rad2Deg, -55f, 60f);
                AimPitch = Mathf.Lerp(AimPitch, pitch, 1f - Mathf.Exp(-14f * Time.deltaTime));
                // A la altura del hombro de verdad (la da PlayerAnimator): agachado o en cobertura baja, más abajo.
                float shoulderY = animator && animator.AimPivotY > 0f ? animator.AimPivotY : 1.45f;
                var pivot = new Vector3(0.1f, shoulderY, 0f);
                // Cada tipo de arma a su manera: la pistola lejos con los brazos estirados, el subfusil con la culata al
                // hombro, la AK corta y la recortada delante del pecho (WeaponHold). Al disparar, el arma salta atrás y arriba.
                var (kickBack, kickDeg) = WeaponHold.Recoil(Hold, weapon.Id);
                gunKick = Mathf.MoveTowards(gunKick, 0f, 7f * Time.deltaTime);
                float kick = gunKick * gunKick;
                var aimPose = pivot + Quaternion.Euler(AimPitch, 0f, 0f) * (WeaponHold.AimOffset(Hold) + Vector3.back * (kickBack * kick));
                // Una pared delante: el arma se recoge hacia el pecho y el cañón sube (no se mete en la geometría).
                float block = raised && !weapon.Melee ? MeasureObstruction(t, pivot) : 0f;
                WeaponObstruction = Mathf.MoveTowards(WeaponObstruction, block, (block > WeaponObstruction ? 12f : 5f) * Time.deltaTime);
                float tuck = Mathf.SmoothStep(0f, 1f, WeaponObstruction);
                if (tuck > 0.001f)
                    aimPose = Vector3.Lerp(aimPose, pivot + Quaternion.Euler(AimPitch, 0f, 0f) * new Vector3(0.02f, 0.06f, 0.16f), tuck);
                var idle = new Vector3(0.3f, shoulderY - 0.47f, 0.16f);
                var pose = raised ? aimPose : idle;
                if (Reloading) pose += Vector3.down * 0.25f;
                if (BlindFiring && cover && cover.LowCover) pose += Vector3.up * 0.3f; // por encima de la cobertura
                float follow = 1f - Mathf.Exp(-18f * Time.deltaTime);
                float restPitch = 55f;
                if (weapon.Melee)
                {
                    // Arma blanca: en reposo, apoyada hacia abajo; al pegar sale de atrás arriba (cargada) hacia delante y
                    // abajo. La mano la sigue (IK al puño del arma). Apuntando con la botella, en alto para tirarla.
                    restPitch = weapon.Id == ItemCatalog.Bat ? 35f : 70f;
                    if (punching)
                    {
                        float sk = Mathf.Clamp01((Time.time - punchStart) / Mathf.Max(0.01f, punchEnd - punchStart));
                        float wind = Mathf.Clamp01(1f - sk / 0.35f), strike = Mathf.Sin(Mathf.Clamp01((sk - 0.25f) / 0.6f) * Mathf.PI);
                        float swingSide = combo % 2 == 0 ? 1f : -1f;
                        pose = new Vector3(0.18f + 0.12f * swingSide * (1f - strike), shoulderY - 0.1f + 0.25f * wind, 0.15f + 0.45f * strike);
                        restPitch = Mathf.Lerp(-70f, 60f, Mathf.Clamp01(sk / 0.6f));
                        follow = 1f - Mathf.Exp(-30f * Time.deltaTime);
                    }
                    else if (IsAiming)
                    {
                        pose = new Vector3(0.22f, shoulderY + 0.15f, -0.05f);
                        restPitch = -40f;
                    }
                }
                t.localPosition = Vector3.Lerp(t.localPosition, pose, follow);
                // Apuntando, el cañón sigue la mira; en reposo, hacia el suelo delante, como se lleva de verdad.
                t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(raised ? AimPitch - kickDeg * kick - 70f * tuck : restPitch, 0f, 0f), follow);
            }
            PunchExtend = punching ? Mathf.Sin(Mathf.Clamp01((Time.time - punchStart) / Mathf.Max(0.01f, punchEnd - punchStart)) * Mathf.PI) : 0f;
            PunchSide = combo % 2 == 0 ? 1 : -1;
            if (!fist) return; // con brazos animados (PlayerAnimator) no hace falta un puño suelto
            bool show = punching;
            if (fist.gameObject.activeSelf != show) fist.gameObject.SetActive(show);
            if (!show) return;
            float k = Mathf.Clamp01((Time.time - punchStart) / Mathf.Max(0.01f, punchEnd - punchStart));
            float extend = Mathf.Sin(k * Mathf.PI); // sale y vuelve
            float side = combo % 2 == 0 ? 1f : -1f;
            fist.localPosition = new Vector3(fistRest.x * side, fistRest.y + (combo == 2 ? 0.1f * extend : 0f), fistRest.z + 0.6f * extend);
        }
    }
}
