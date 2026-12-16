using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Animación del personaje (sin Animator: el modelo es de piezas). Encima de la pose procedural van los clips de
    /// Mixamo horneados (<see cref="JointClip"/>, <see cref="ClipLocomotion"/>): andar, correr, de lado y hacia atrás
    /// apuntando, morir, caer y aterrizar, y el impulso al trepar; si no están, todo sigue siendo procedural. Mueve las articulaciones
    /// que crea el generador dentro de <c>Modelo</c>: <c>Cuerpo</c> (pelvis), <c>Cadera/Rodilla/Tobillo</c> Izq/Der,
    /// <c>Columna</c>, <c>Craneo</c> y <c>Hombro/Codo</c> Izq/Der. Capas:
    /// <list type="bullet">
    /// <item>ciclo de paso de <see cref="AnimationMath.Gait"/> (curvas de la marcha real: andar, trotar, esprintar), con
    /// la pelvis que bota, se va sobre la pierna de apoyo y cae del otro lado, y los hombros contra las caderas;</item>
    /// <item>peso: todo el cuerpo se inclina hacia dentro en las curvas, hacia delante al arrancar y hacia atrás al
    /// frenar, y se hunde al caer de alto;</item>
    /// <item>personalidad: quieto carga el peso en una pierna y lo cambia de vez en cuando, respira, mira alrededor; la
    /// cabeza se mantiene estable y mira al frente aunque el cuerpo se incline;</item>
    /// <item>agachado (C), en cobertura, escalando, en el aire y muerto;</item>
    /// <item>IK de brazo (<see cref="AnimationMath.SolveTwoBone"/>): las dos manos en la pistola al apuntar o recargar,
    /// puñetazos con guardia, las dos manos en la puerta al forzar un coche y en el borde al escalar. Con la pistola
    /// bajada, el brazo se balancea y la pistola va en la mano (la coloca este componente).</item>
    /// </list>
    /// Corre en LateUpdate, después de que el combate coloque la pistola.
    /// </summary>
    public sealed class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] float runSpeed = 4.4f, sprintSpeed = 7.2f;
        [Tooltip("Rapidez con la que las articulaciones van a su pose (más alto, más seco).")]
        [SerializeField] float sharpness = 14f;
        [Tooltip("Cuánto se inclina hacia dentro en las curvas (grados por (°/s · m/s)).")]
        [SerializeField] float bankPerTurn = 0.008f;
        [Tooltip("Actitud (0–1): balanceo de hombros y caderas, cabeceo y brazos algo abiertos.")]
        [Range(0f, 1f)] [SerializeField] float swagger = 0.6f;

        Transform model, pelvis, spine, chest, neck, head, pistol;
        readonly Transform[] hip = new Transform[2], knee = new Transform[2], ankle = new Transform[2];
        readonly Transform[] clavicle = new Transform[2], shoulder = new Transform[2], elbow = new Transform[2], hand = new Transform[2];
        Vector3 pelvisRest;

        PlayerMovement movement;
        CharacterController controller;
        PlayerClimb climb;
        PlayerCover cover;
        PlayerCombat combat;
        PlayerVitals vitals;
        VehicleEntry entry;
        PlayerSearch search; // registrar (Scripts/Loot), se añade en juego
        PlayerKick kick;     // patada a una puerta (Scripts/Interaction), se añade en juego

        float phase, airTime, moveBlend, jogBlend, sprintBlend;
        Vector3 moveDir = Vector3.forward; // dirección del movimiento en el espacio del cuerpo, suavizada
        Vector3 modelRest;
        float modelYaw, coverFacing = 1f;
        // Peso y personalidad.
        float lastYaw, lastForwardSpeed, accelSmooth, bank, tilt, landDip;
        float weight, weightTarget = 1f, nextWeightSwap = 3f;
        float lookYaw, lookTarget, nextLook = 4f, idleTime;
        bool wasInAir;

        // Clips de Mixamo (JointClip): paso, muerte, caída y aterrizaje, impulso al trepar. Y el respingo al recibir.
        ClipLocomotion clips;
        JointClip clipDie, clipWalkDie, clipDoorPull, clipJumpDown, clipJumpUp, deathClip, actionClip;
        // Pasos de transición (2026-11-30): parar en seco, media vuelta corriendo y girar en el sitio, con clips.
        JointClip clipStop, clipTurnL, clipTurnR, clipTurn180, stepClip;
        float stepStart, stepDur, stepFrom, stepTo, prevSpeed, stepYaw0, stepClipYaw0;
        bool stepLegsOnly, stepMirror;
        // Pies plantados al girar quieto (2026-12-13): hacia dónde miran las piernas en el mundo. Quieto se quedan
        // donde pisan mientras el cuerpo gira (la columna compensa, así que el tronco y la mira siguen al cuerpo) y el
        // paso de giro las lleva hasta el cuerpo; moviéndose, lo alcanzan enseguida.
        const float PlantSpeed = 0.6f, TurnStepAngle = 35f, MaxLegTwist = 80f, LegsCatchUp = 14f;
        /// <summary>Por debajo de esta velocidad (m/s) los pies que pisan se bloquean (FootIk/FootLock).</summary>
        const float LockSpeed = 0.3f;
        float legsYaw, stepLegs0, stepLegsTarget;
        bool legsInit;
        Quaternion plantPelvis = Quaternion.identity, plantSpine = Quaternion.identity;
        float vaultPeak; // pelvis más alta del tramo de saltar del clip (se calcula una vez)
        FootIk footIk;
        Vector3 hitPelvis;
        readonly JointPose stepPose = new();
        float actionStart, actionDuration;

        float actionFrom, actionTo = 1f;
        readonly JointPose boxPose = new();
        bool boxing;
        // Armas de dos manos bajadas (WeaponHold): se llevan cruzadas delante del cuerpo con las dos manos.
        bool carryTwoHands, carryOnShoulder;
        float twoHandW;
        // Dedos (HandPoser, en el cuerpo de Blender) y cuánto manda el IK en cada brazo (sube y baja en ~0,15 s).
        HandPoser poser;
        readonly float[] ikW = new float[2];
        readonly bool[] handIk = new bool[2];

        /// <summary>
        /// Hace <paramref name="clip"/> (o su tramo <paramref name="from01"/>–<paramref name="to01"/>) en
        /// <paramref name="duration"/> s por encima de todo (salvo morir). El desplazamiento de la pelvis del clip no se usa:
        /// el personaje se queda donde lo pone quien lo llama.
        /// </summary>
        public void PlayAction(JointClip clip, float duration, float from01 = 0f, float to01 = 1f)
        {
            actionClip = clip;
            actionStart = Time.time;
            actionDuration = Mathf.Max(0.1f, duration);
            actionFrom = from01;
            actionTo = to01;
        }

        /// <summary>Haciendo una acción con clip (para que nada más mueva los brazos).</summary>
        public bool InAction => actionClip && Time.time < actionStart + actionDuration;
        readonly JointPose clipPose = new(), landPose = new();
        float deathStart, jumpAirT = 0.4f, jumpLandT = 0.55f, jumpLandEnd = 0.75f, jumpUpStart = 0.1f, jumpUpTop = 0.45f;
        Health health;
        readonly HitReaction hitReaction = new();

        /// <summary>Hay clip de morir: la caída la hace el animador (<see cref="PlayerVitals"/> no tumba el modelo).</summary>
        public bool AnimatesDeath => clipDie || clipWalkDie;

        /// <summary>Fase del ciclo de paso (radianes), para tests y depurar.</summary>
        public float Phase => phase;
        /// <summary>
        /// Altura (en el espacio de <c>Modelo</c>) del pivote de la pistola al apuntar: el hombro derecho. Baja al
        /// agacharse, así que <see cref="PlayerCombat"/> no pone la pistola a la altura de pie (antes, agachado, los
        /// brazos se iban por encima de la cabeza). 0 si no se ha calculado aún.
        /// </summary>
        public float AimPivotY { get; private set; }

        void Awake()
        {
            model = transform.Find("Modelo");
            Transform Find(string name) => model ? FindDeep(model, name) : null;
            pelvis = Find("Cuerpo");
            spine = Find("Columna");
            chest = Find("Pecho");
            neck = Find("Cuello");
            head = Find("Craneo");
            pistol = Find("Pistola");
            poser = model ? model.GetComponentInChildren<HandPoser>(true) : null;
            string[] sides = { "Izq", "Der" };
            for (int i = 0; i < 2; i++)
            {
                hip[i] = Find("Cadera" + sides[i]);
                knee[i] = Find("Rodilla" + sides[i]);
                ankle[i] = Find("Tobillo" + sides[i]);
                clavicle[i] = Find("Clavicula" + sides[i]);
                shoulder[i] = Find("Hombro" + sides[i]);
                elbow[i] = Find("Codo" + sides[i]);
                hand[i] = Find("Mano" + sides[i]);
            }
            if (!pelvis || !spine || !hip[0] || !hip[1] || !shoulder[0] || !shoulder[1])
            {
                enabled = false; // modelo antiguo sin articulaciones
                return;
            }
            pelvisRest = pelvis.localPosition;
            modelRest = model.localPosition;
            footIk = new FootIk(transform, pelvis, hip, knee, ankle);
            if (!GetComponent<Footsteps>()) gameObject.AddComponent<Footsteps>();
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            climb = GetComponent<PlayerClimb>();
            cover = GetComponent<PlayerCover>();
            combat = GetComponent<PlayerCombat>();
            vitals = GetComponent<PlayerVitals>();
            entry = GetComponent<VehicleEntry>();
            lastYaw = transform.eulerAngles.y;

            clips = new ClipLocomotion();
            clipDie = JointClips.First("Dying", "Falling Back Death", "Death From The Back");
            clipWalkDie = JointClips.Get("Walking To Dying");
            clipDoorPull = JointClips.Get("Car Door Pull");
            clipJumpDown = JointClips.Get("Jumping Down");
            clipStop = JointClips.First("Run To Stop", "Running To Stop");
            clipTurnL = JointClips.First("Left Turn 90", "Left Turn");
            clipTurnR = JointClips.First("Turn 90 Right", "Right Turn 90", "Right Turn");
            clipTurn180 = JointClips.First("Running Turn 180", "Run Turn 180");
            clipJumpUp = JointClips.Get("Jumping Up");
            if (clipJumpDown) ClipLocomotion.JumpDownWindows(clipJumpDown, out jumpAirT, out jumpLandT, out jumpLandEnd);
            if (clipJumpUp) ClipLocomotion.JumpUpWindow(clipJumpUp, out jumpUpStart, out jumpUpTop);
            health = GetComponent<Health>();
            if (health) health.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (health) health.Damaged -= OnDamaged;
        }

        void OnDamaged(DamageInfo info)
        {
            if (model && health) hitReaction.OnHit(info, model, health.LastHitSide);
        }

        Quaternion Mix(Bone b, Quaternion procedural, float w) => w <= 0f ? procedural : Quaternion.Slerp(procedural, clipPose.Rot[(int)b], w);

        static Bone Side(Bone left, int i) => (Bone)((int)left + i);

        /// <summary>
        /// Decide si empieza un paso de transición: soltar el movimiento corriendo ("Run To Stop"), pedir lo contrario
        /// corriendo ("Running Turn 180") o girar más de 35° casi quieto ("Left Turn 90" / "Turn 90 Right"; apuntando,
        /// solo las piernas).
        /// </summary>
        void UpdateStep(float t, float dt, float speed, float yawRate, bool aiming, bool blocked)
        {
            float before = prevSpeed;
            prevSpeed = speed;
            float yaw = transform.eulerAngles.y;
            if (!legsInit)
            {
                legsYaw = yaw;
                legsInit = true;
            }
            if (blocked)
            {
                stepClip = null;
                legsYaw = yaw;
                return;
            }
            bool busy = stepClip && t < stepStart + stepDur * 0.6f;
            var wish = movement ? movement.InputDirection : Vector3.zero;
            if (!busy && !aiming && clipStop && before > 3.2f && wish.sqrMagnitude < 0.01f && speed < before)
                StartStep(clipStop, t, 0.04f, 0.95f, 0.75f, false);
            else if (!busy && !aiming && clipTurn180 && speed > 3f && wish.sqrMagnitude > 0.25f && Vector3.Dot(wish.normalized, transform.forward) < -0.5f)
                // El clip gira a la derecha; si se va a girar a la izquierda, espejado.
                StartStep(clipTurn180, t, 0.05f, 0.95f, 0.6f, false, Vector3.Cross(transform.forward, wish).y < 0f);
            // Girar quieto: las piernas se quedan plantadas hasta que el cuerpo les saca TurnStepAngle y entonces dan el paso
            // de giro (lo lleva el bloque del paso, con el ritmo de pasos del clip). Sin clips de giro, siguen al cuerpo.
            if (speed >= PlantSpeed || !clipTurnL || !clipTurnR)
            {
                if (!IsTurnStep) legsYaw = Mathf.LerpAngle(legsYaw, yaw, 1f - Mathf.Exp(-LegsCatchUp * dt));
                return;
            }
            if (stepClip) return; // el paso que haya (girar, parar) manda
            float twist = Mathf.DeltaAngle(legsYaw, yaw);
            if (Mathf.Abs(twist) > MaxLegTwist) legsYaw = yaw - Mathf.Sign(twist) * MaxLegTwist; // más torcido, no
            if (Mathf.Abs(twist) > TurnStepAngle)
            {
                // El clip se reproduce hasta que ha girado lo que llevan torcidas las piernas, a su velocidad de siempre
                // (0.7 del clip en 0.55 s): la pelvis gira 1:1 con el clip, así que el pie que pisa no se mueve.
                var clip = twist > 0f ? clipTurnR : clipTurnL;
                float to = TurnClipEnd(clip, TurnFrom, twist);
                StartStep(clip, t, TurnFrom, to, TurnSeconds * (to - TurnFrom) / (TurnTo - TurnFrom), aiming, false, twist);
                stepLegs0 = legsYaw;
                stepLegsTarget = yaw;
            }
        }

        const float TurnFrom = 0.1f, TurnTo = 0.8f, TurnSeconds = 0.55f, TurnMaxTo = 0.97f;

        /// <summary>Instante del clip (desde <paramref name="from"/>) en que ha girado <paramref name="degrees"/>; si no llega, el final.</summary>
        float TurnClipEnd(JointClip clip, float from, float degrees)
        {
            stepPose.Sample(clip, from);
            float yaw0 = StripYaw(stepPose);
            for (float u = from + 0.02f; u < TurnMaxTo; u += 0.02f)
            {
                stepPose.Sample(clip, u);
                if (Mathf.Abs(Mathf.DeltaAngle(yaw0, StripYaw(stepPose))) >= Mathf.Abs(degrees)) return u;
            }
            return TurnMaxTo;
        }

        bool IsTurnStep => stepClip && (stepClip == clipTurnL || stepClip == clipTurnR);

        void StartStep(JointClip clip, float t, float from, float to, float duration, bool legsOnly, bool mirror = false, float alreadyTurned = 0f)
        {
            stepClip = clip;
            stepMirror = mirror;
            stepYaw0 = transform.eulerAngles.y - alreadyTurned;
            stepPose.Sample(clip, from, mirror);
            stepClipYaw0 = StripYaw(stepPose);
            stepStart = t;
            stepFrom = from;
            stepTo = to;
            stepDur = duration;
            stepLegsOnly = legsOnly;
        }

        /// <summary>Quita a la pelvis el giro sobre la vertical (el clip gira el cuerpo; aquí lo gira el movimiento) y lo devuelve en grados.</summary>
        static float StripYaw(JointPose pose)
        {
            var q = pose.Rot[(int)Bone.Pelvis];
            float m = Mathf.Sqrt(q.y * q.y + q.w * q.w);
            if (m < 1e-5f) return 0f;
            var twist = new Quaternion(0f, q.y / m, 0f, q.w / m);
            pose.Rot[(int)Bone.Pelvis] = Quaternion.Inverse(twist) * q;
            return 2f * Mathf.Atan2(twist.y, twist.w) * Mathf.Rad2Deg;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void LateUpdate()
        {
            footIk?.Restore();
            // Sin cápsula (teletransportes) no se anima; en el coche sí: subiendo, bajando y al volante (2026-12-03), para que al
            // bajar salga sentado sin saltos aunque mientras conduce no se vea.
            bool withCar = entry && (entry.IsDriving || entry.Boarding);
            if (!withCar && controller && !controller.enabled && !(vitals && vitals.Dead) && !(climb && climb.Climbing)) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float k = 1f - Mathf.Exp(-sharpness * dt);
            float t = Time.time;
            hitReaction.Tick(dt);

            bool dead = vitals && vitals.Dead;
            bool climbing = climb && climb.Climbing;
            bool inCover = cover && cover.InCover;
            // Bloqueado (forzando una puerta, subiendo al coche) no se aplica la gravedad y el controlador deja de
            // tocar el suelo: no por eso está cayendo (antes salía la pose de caer, con la pelvis metida en el coche).
            bool grounded = !controller || !controller.enabled || controller.isGrounded || (movement && movement.Locked && !(climb && climb.Climbing));
            float airBefore = airTime;
            airTime = grounded || climbing ? 0f : airTime + dt;
            bool inAir = airTime > 0.18f;
            // Agachado por su cuenta (C), fuera de la cobertura; o tras una cobertura baja.
            bool crouchStance = movement && movement.Crouching && !inCover && !climbing && !dead && !inAir;
            bool crouched = (cover && cover.Crouched) || crouchStance;
            bool aiming = combat && combat.WeaponRaised && !dead && !climbing;
            float aimPitch = aiming ? combat.AimPitch : 0f;

            // Al tocar suelo después de una caída: se hunde (más cuanto más tiempo en el aire) y se recupera.
            if (wasInAir && !inAir && !climbing) landDip = Mathf.Max(landDip, Mathf.Clamp01((airBefore + 0.1f) / 0.9f));
            if (inAir) landDip = 0f;
            wasInAir = inAir;
            landDip = Mathf.MoveTowards(landDip, 0f, 2.8f * dt);

            // Velocidad: la del movimiento a pie, o la real del controlador en cobertura (se mueve de lado).
            var velocity = movement ? movement.PlanarVelocity : Vector3.zero;
            if (inCover && controller && controller.enabled) velocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
            float speed = velocity.magnitude;
            bool still = dead || climbing || inAir;
            bool slowGait = inCover || crouchStance || aiming; // pasos de andar, nunca de correr
            moveBlend = Mathf.MoveTowards(moveBlend, still ? 0f : Mathf.Clamp01(speed / 1.2f), 6f * dt);
            jogBlend = Mathf.MoveTowards(jogBlend, slowGait ? 0f : Mathf.Clamp01((speed - 2.6f) / Mathf.Max(0.1f, runSpeed - 3f)), 3f * dt);
            sprintBlend = Mathf.MoveTowards(sprintBlend, slowGait ? 0f : Mathf.Clamp01((speed - runSpeed - 0.4f) / Mathf.Max(0.1f, sprintSpeed - runSpeed - 0.6f)), 2.5f * dt);
            // Agachado los pasos son cortos: la fase va más deprisa para que los pies no patinen.
            float phaseSpeed = still ? 0f : crouchStance ? speed * AnimationMath.Stride(0f, 0f) / AnimationMath.CrouchStride : speed;
            phase = AnimationMath.AdvancePhase(phase, phaseSpeed, jogBlend, sprintBlend, dt);
            var g = AnimationMath.Gait(phase, moveBlend, jogBlend, sprintBlend);
            float idle = 1f - moveBlend;

            // ---------- Peso: inclinarse en las curvas y al arrancar o frenar (todo el cuerpo, desde los pies) ----------
            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;
            float forwardSpeed = Vector3.Dot(velocity, transform.forward);
            accelSmooth = Mathf.Lerp(accelSmooth, (forwardSpeed - lastForwardSpeed) / dt, 1f - Mathf.Exp(-8f * dt));
            lastForwardSpeed = forwardSpeed;
            bool weighted = grounded && !climbing && !inCover && !dead && !inAir;
            float bankTarget = weighted ? Mathf.Clamp(-yawRate * speed * bankPerTurn, -13f, 13f) : 0f;
            float tiltTarget = weighted && !aiming ? Mathf.Clamp(accelSmooth * 0.45f, -8f, 6f) : 0f;
            bank = Mathf.Lerp(bank, bankTarget, 1f - Mathf.Exp(-6f * dt));
            tilt = Mathf.Lerp(tilt, tiltTarget, 1f - Mathf.Exp(-5f * dt));

            // Cobertura alta sin asomarse: de lado, con el hombro contra la pared y mirando a lo largo de ella hacia
            // donde se movió por última vez (no abrazado a la pared). Al apuntar se gira para asomarse.
            bool sideOn = inCover && !cover.LowCover && !cover.Peeking && !dead;
            if (inCover && speed > 0.3f)
            {
                var alongWall = transform.InverseTransformDirection(velocity);
                if (Mathf.Abs(alongWall.x) > 0.3f) coverFacing = Mathf.Sign(alongWall.x);
            }
            if (!dead)
            {
                modelYaw = Mathf.MoveTowards(modelYaw, sideOn ? coverFacing * 75f : 0f, 420f * dt);
                model.localRotation = Quaternion.Euler(tilt, 0f, bank) * Quaternion.Euler(0f, modelYaw, 0f);
                // Se separa un poco de la pared para que el hombro no se meta en ella.
                model.localPosition = modelRest + Vector3.back * (0.14f * Mathf.Abs(modelYaw) / 75f);
            }

            // Hacia dónde se mueve respecto al cuerpo (suavizado): apuntando o en cobertura se anda de lado y hacia
            // atrás, y las piernas tienen que dar el paso hacia allí, no hacia delante.
            if (speed > 0.3f)
            {
                var local = Quaternion.Euler(0f, -modelYaw, 0f) * transform.InverseTransformDirection(velocity);
                local.y = 0f;
                moveDir = Vector3.Slerp(moveDir, local.normalized, 1f - Mathf.Exp(-10f * dt));
            }
            else moveDir = Vector3.Slerp(moveDir, Vector3.forward, 1f - Mathf.Exp(-4f * dt));
            float ahead = moveDir.z;                  // 1 hacia delante, −1 hacia atrás, 0 de lado
            float forwardOnly = Mathf.Max(0f, ahead); // inclinarse y torcer el tronco solo al ir hacia delante
            var swingAxis = AnimationMath.SwingAxis(moveDir);

            // ---------- Personalidad quieto: peso en una pierna, respirar, mirar alrededor ----------
            if (!search) search = GetComponent<PlayerSearch>();
            if (!kick) kick = GetComponent<PlayerKick>();
            bool searching = search && search.Searching, kicking = kick && kick.Kicking;
            bool boarding = entry && (entry.Boarding || entry.IsDriving) && entry.Current != VehicleEntry.Stage.Approach;
            bool relaxed = !dead && !climbing && !inAir && !inCover && !crouchStance && !aiming && !(combat && combat.Punching) && !boarding && !searching && !kicking;
            idleTime = relaxed && moveBlend < 0.1f ? idleTime + dt : 0f;
            if (t > nextWeightSwap)
            {
                weightTarget = -weightTarget;
                nextWeightSwap = t + Random.Range(4.5f, 9f);
            }
            weight = Mathf.Lerp(weight, relaxed ? weightTarget * idle : 0f, 1f - Mathf.Exp(-2.2f * dt));
            AnimationMath.WeightShift(weight, out float weightSway, out float weightRoll, out float looseKnee);
            if (t > nextLook)
            {
                // Mira a un lado un rato y vuelve al frente.
                bool lookAway = Mathf.Approximately(lookTarget, 0f) && idleTime > 1.5f;
                lookTarget = lookAway ? Random.Range(18f, 35f) * (Random.value < 0.5f ? -1f : 1f) : 0f;
                nextLook = t + (lookAway ? Random.Range(1.2f, 2.6f) : Random.Range(3f, 6.5f));
            }
            if (!relaxed) lookTarget = 0f;
            lookYaw = Mathf.Lerp(lookYaw, lookTarget, 1f - Mathf.Exp(-4f * dt));
            float breathe = Mathf.Sin(t * 1.7f) * 1.3f * idle;

            // ---------- Piernas, pelvis, columna y cabeza ----------
            var hipA = new[] { g.HipL, g.HipR };
            var kneeA = new[] { g.KneeL, g.KneeR };
            var ankleA = new float[2];
            var spread = new float[2];   // abrir la pierna hacia fuera (grados)
            var hipSwing = new float[2]; // paso encima de la pose (en el eje del movimiento), agachado
            float drop = g.Bob, swayX = g.SwayX, roll = g.PelvisRoll * (1f + 0.6f * swagger);
            float lean = g.Lean * forwardOnly + breathe + 2f; // de base, algo cargado de hombros
            float pelvisYaw = g.PelvisYaw * Mathf.Abs(ahead), spineYaw = g.SpineYaw * Mathf.Abs(ahead) * (1f + 0.4f * swagger);
            // La cabeza compensa la inclinación del tronco: mira al frente (con un leve cabeceo al paso).
            float headPitch = -g.Lean * 0.75f * forwardOnly - 2f + Mathf.Sin(2f * phase) * 1.5f * swagger * moveBlend;
            bool locomotion = false;
            if (crouched)
            {
                swayX = 0f;
                roll = 0f;
                drop = -0.36f;
                for (int i = 0; i < 2; i++)
                {
                    hipA[i] = -78f + (i == 0 ? -6f : 6f);
                    kneeA[i] = 118f;
                    ankleA[i] = -38f;
                    spread[i] = 8f;
                }
                lean = 22f + breathe;
                headPitch = -16f;
                if (crouchStance)
                {
                    // Agachado en medio de la calle: algo menos hundido que tras un muro, un pie algo adelantado, y
                    // pasos cortos hacia donde vaya (delante, de lado o atrás) con el ciclo de andar encima de la pose.
                    drop = -0.32f + g.Bob;
                    for (int i = 0; i < 2; i++)
                    {
                        float side = i == 0 ? -1f : 1f;
                        hipSwing[i] = AnimationMath.SideStepHip((i == 0 ? g.HipL : g.HipR) * 0.8f, side, moveDir);
                        hipA[i] = -70f + (i == 0 ? -8f : 6f) * idle;
                        kneeA[i] = 108f + (i == 0 ? g.KneeL : g.KneeR) * 0.45f;
                        ankleA[i] = -(hipA[i] + hipSwing[i] * ahead + kneeA[i]) * 0.9f;
                        spread[i] = 7f;
                    }
                    lean = 16f + breathe;
                    headPitch = -10f;
                    if (aiming)
                    {
                        lean = 8f + aimPitch * 0.35f;
                        headPitch = aimPitch * 0.4f - 4f;
                    }
                }
                // Tras la cobertura y moviéndose de lado: pasitos cortos hacia donde va.
                else if (moveBlend > 0.05f)
                    for (int i = 0; i < 2; i++)
                        spread[i] += Mathf.Sin(phase + i * Mathf.PI) * 10f * moveBlend * Mathf.Abs(moveDir.x);
            }
            else if (climbing)
            {
                swayX = roll = 0f;
                var kind = climb.CurrentKind;
                float below = climb.EdgeY - transform.position.y; // los pies, por debajo del borde
                if (kind is ClimbKind.Vault or ClimbKind.SlideOver)
                {
                    // Por encima con una mano apoyada: piernas recogidas a un lado y el cuerpo echado hacia delante.
                    hipA = new[] { -85f, -55f };
                    kneeA = new[] { 115f, 105f };
                    ankleA = new[] { -20f, -20f };
                    spread = new[] { 6f, 14f };
                    lean = 26f;
                    headPitch = -12f;
                }
                else if (below > 0.4f)
                {
                    // Colgado del borde y trepando: los pies buscan apoyo en la pared, alternando.
                    float sc = Mathf.Sin(t * 10f);
                    hipA = new[] { -45f + 22f * sc, -45f - 22f * sc };
                    kneeA = new[] { 85f - 25f * sc, 85f + 25f * sc };
                    ankleA = new[] { -10f, -10f };
                    lean = 6f;
                    headPitch = -22f; // mira al borde
                }
                else if (below < -0.05f)
                {
                    // Ya arriba: se endereza y da el paso para pasar o bajar.
                    hipA = new[] { -22f, -4f };
                    kneeA = new[] { 35f, 12f };
                    ankleA = new[] { -8f, -4f };
                    lean = 8f;
                    headPitch = 0f;
                }
                else
                {
                    // Encaramándose: una rodilla sobre el borde y el pecho echado encima.
                    hipA = new[] { -100f, -12f };
                    kneeA = new[] { 125f, 25f };
                    ankleA = new[] { -20f, 10f };
                    lean = 34f;
                    headPitch = -8f;
                }
            }
            else if (kicking)
            {
                // Patada frontal a una puerta (PlayerKick): la derecha recoge la rodilla y se estira de golpe, con el
                // cuerpo echado atrás; la izquierda aguanta el peso algo flexionada.
                PlayerKick.Pose(kick.Phase, out float kh, out float kk, out float kl);
                swayX = 0f;
                roll = 0f;
                drop = -0.03f;
                hipA = new[] { -8f, kh };
                kneeA = new[] { 14f, kk };
                ankleA = new[] { -4f, 18f };
                spread = new[] { 4f, 2f };
                lean = kl;
                headPitch = 4f;
            }
            else if (entry && entry.Forcing)
            {
                // Forzando la cerradura (2026-12-03): de cara a la puerta, junto a ella; el tronco echado hacia delante sobre
                // la cerradura, rodillas algo dobladas y la izquierda adelantada; a rachas se acerca más y en las pausas se
                // endereza un poco (prueba el tirador). Mira de reojo por encima del hombro de vez en cuando.
                float busy = VehicleEntry.ForceRhythm(entry.StageTime, out float probe);
                float lean01 = Mathf.Lerp(0.85f, 1f, busy) - 0.25f * probe;
                swayX = 0f;
                roll = 2f * Mathf.Sin(t * 1.3f);
                drop = -0.09f * lean01;
                hipA = new[] { -30f * lean01, -14f * lean01 };
                kneeA = new[] { 30f * lean01, 24f * lean01 };
                ankleA = new[] { -(hipA[0] + kneeA[0]), -(hipA[1] + kneeA[1]) + 4f };
                spread = new[] { 6f, 8f };
                lean = 24f * lean01 + breathe;
                headPitch = 14f - 10f * probe;
            }
            else if (inAir)
            {
                // Cayendo: una pierna adelantada buscando el suelo y la otra recogida.
                swayX = roll = 0f;
                hipA = new[] { -32f, -6f };
                kneeA = new[] { 40f, 55f };
                ankleA = new[] { 0f, -15f };
                spread = new[] { 4f, 6f };
                lean = 6f;
            }
            else if (dead)
            {
                swayX = roll = 0f;
                hipA = new[] { -4f, 6f };
                kneeA = new[] { 12f, 4f };
                ankleA = new[] { 0f, 0f };
                lean = 0f;
                headPitch = 10f;
            }
            else
            {
                locomotion = true;
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    hipA[i] = AnimationMath.SideStepHip(hipA[i], side, moveDir);
                    spread[i] = 3f * idle;
                }
                // Quieto: el peso en una pierna; la otra, con la rodilla suelta y el pie algo adelantado y abierto.
                if (Mathf.Abs(weight) > 0.01f)
                {
                    int loose = weight < 0f ? 1 : 0; // con el peso a la izquierda, la derecha va suelta
                    hipA[loose] -= looseKnee * 0.45f;
                    kneeA[loose] += looseKnee;
                    spread[loose] += 3f * Mathf.Abs(weight);
                    swayX += weightSway;
                    roll += weightRoll;
                }
                // Apuntando parado: piernas abiertas, la izquierda algo adelantada, rodillas sueltas, y el tronco y la
                // cabeza siguiendo la mira arriba y abajo.
                if (aiming)
                {
                    hipA[0] -= 9f * idle;
                    hipA[1] += 6f * idle;
                    for (int i = 0; i < 2; i++)
                    {
                        kneeA[i] += 9f * idle;
                        spread[i] += 4f * idle;
                    }
                    drop -= 0.02f * idle;
                    lean += 3f + aimPitch * 0.35f;
                    headPitch = aimPitch * 0.4f;
                }
                // El pie con la inclinación del ciclo respecto al suelo (al ir hacia atrás, al revés; de lado, plano).
                for (int i = 0; i < 2; i++)
                {
                    float foot = (i == 0 ? g.FootL : g.FootR) * ahead;
                    ankleA[i] = foot - (hipA[i] * ahead + kneeA[i]);
                }
            }

            // Sentándose, sentado al volante o levantándose (VehicleEntry.SitBlend): la cadera baja a la altura del asiento,
            // los muslos adelante, las rodillas dobladas con los pies en el suelo del coche y la espalda contra el respaldo.
            float sitW = entry ? entry.SitBlend : 0f;
            if (sitW > 0.001f && !dead)
            {
                float seatDrop = Mathf.Clamp(entry.SeatHeight - pelvisRest.y, -0.5f, -0.1f);
                float w = Mathf.SmoothStep(0f, 1f, sitW);
                for (int i = 0; i < 2; i++)
                {
                    float sitHip = -84f + (i == 0 ? 4f : -2f), sitKnee = 82f + (i == 0 ? -6f : 4f);
                    hipA[i] = Mathf.Lerp(hipA[i], sitHip, w);
                    kneeA[i] = Mathf.Lerp(kneeA[i], sitKnee, w);
                    ankleA[i] = Mathf.Lerp(ankleA[i], -(sitHip + sitKnee) + 6f, w);
                    spread[i] = Mathf.Lerp(spread[i], 7f, w);
                    hipSwing[i] *= 1f - w;
                }
                drop = Mathf.Lerp(drop, seatDrop, w);
                swayX *= 1f - w;
                roll *= 1f - w;
                lean = Mathf.Lerp(lean, -10f, w);
                headPitch = Mathf.Lerp(headPitch, 9f, w);
                pelvisYaw *= 1f - w;
                spineYaw *= 1f - w;
                if (w > 0.5f) locomotion = false;
            }

            // Al caer de alto: rodillas y caderas se doblan y el tronco se echa adelante para amortiguar.
            if (landDip > 0.01f && !climbing && !dead)
            {
                float d = Mathf.SmoothStep(0f, 1f, landDip);
                drop -= 0.16f * d;
                for (int i = 0; i < 2; i++)
                {
                    hipA[i] -= 30f * d;
                    kneeA[i] += 50f * d;
                    ankleA[i] -= 20f * d;
                }
                lean += 14f * d;
                headPitch -= 8f * d;
            }

            // ---------- Clips de Mixamo, encima de la pose procedural, con un peso para piernas, tronco y brazos ----------
            float legsW = 0f, torsoW = 0f, armsW = 0f;
            var wounds = health ? health.Wounds : null;
            if (!dead) deathClip = null;
            else if (!deathClip && AnimatesDeath)
            {
                // Al morir corriendo, cae hacia delante desde el paso; si no, se desploma donde está.
                deathStart = t;
                deathClip = speed > 2f && clipWalkDie ? clipWalkDie : clipDie ? clipDie : clipWalkDie;
            }
            if (deathClip)
            {
                clipPose.Sample(deathClip, (t - deathStart) / Mathf.Max(0.1f, deathClip.length));
                legsW = torsoW = armsW = 1f;
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.identity, k);
                model.localPosition = Vector3.Lerp(model.localPosition, modelRest, k);
            }
            else if (actionClip && t < actionStart + actionDuration)
            {
                // Una acción entera (asesinato por la espalda...): el clip manda en todo el cuerpo.
                clipPose.Sample(actionClip, Mathf.Lerp(actionFrom, actionTo, Mathf.Clamp01((t - actionStart) / Mathf.Max(0.1f, actionDuration))));
                clipPose.Pelvis = new Vector3(pelvisRest.x, clipPose.Pelvis.y, pelvisRest.z);
                legsW = torsoW = armsW = 1f;
            }
            else if (clipDoorPull && entry && entry.Current is VehicleEntry.Stage.Open or VehicleEntry.Stage.PullOut)
            {
                // Tirar de la puerta del coche (hecho a mano en Blender): el peso hacia el coche, el tirón echándose atrás y
                // los pasos del cuerpo, que mueve VehicleEntry. La izquierda va al tirador por IK. Al asaltar un coche, el
                // mismo tirón saca al conductor (las dos manos a su ropa por IK).
                float u = entry.StageT;
                clipPose.Sample(clipDoorPull, u);
                clipPose.Pelvis = new Vector3(pelvisRest.x, clipPose.Pelvis.y, pelvisRest.z);
                legsW = torsoW = armsW = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.12f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.12f));
            }
            else if (climb && climb.VaultingWithClip)
            {
                // Saltar el coche ("Vault Over Box"): todo el cuerpo con el clip, sin su giro en el aire (el cuerpo va de
                // frente), y la altura de la pelvis escalada para pasar a 35 cm por encima de lo alto del coche.
                var vc = climb.VaultClip;
                clipPose.Sample(vc, climb.VaultTime / vc.length);
                StripYaw(clipPose);
                float baseY = vc.PelvisAt(PlayerClimb.VaultFrom / vc.length).y;
                if (vaultPeak <= 0f)
                    for (float s = PlayerClimb.VaultFrom; s <= PlayerClimb.VaultTo; s += 0.05f) vaultPeak = Mathf.Max(vaultPeak, vc.PelvisAt(s / vc.length).y);
                float want = climb.EdgeY - transform.position.y + 0.3f;
                float scale = vaultPeak > baseY + 0.05f ? Mathf.Max(0.3f, (want - baseY) / (vaultPeak - baseY)) : 1f;
                // Antes de despegar y al caer, la altura la pone el suelo (el cuerpo baja por la rampa del recorrido).
                float dy = clipPose.Pelvis.y - baseY;
                clipPose.Pelvis = new Vector3(pelvisRest.x, baseY + (dy > 0f ? dy * scale : dy), pelvisRest.z);
                legsW = torsoW = armsW = 1f;
            }
            else if (locomotion && clips.Available && moveBlend > 0.001f)
            {
                clips.Update(moveDir, speed, jogBlend, sprintBlend, aiming, wounds != null ? wounds.Limp : 0f, wounds != null ? wounds.LimpSide : 0, dt,
                    relaxed: !aiming && !inCover && !crouched);
                clipPose.CopyFrom(clips.Pose);
                legsW = Mathf.Max(moveBlend, clips.LimpWeight * Mathf.Clamp01(speed / 0.4f));
                // Apuntando o en cobertura, el tronco y los brazos siguen siendo los de apuntar (IK a la pistola).
                torsoW = aiming || inCover ? 0.3f * moveBlend : moveBlend;
                armsW = aiming || inCover || (combat && combat.Punching) || boarding || (search && search.Searching) ? 0f : moveBlend;
            }
            else if (inAir && clipJumpDown)
            {
                clipPose.Sample(clipJumpDown, jumpAirT);
                clipPose.Pelvis = new Vector3(pelvisRest.x, clipPose.Pelvis.y, pelvisRest.z); // regla: sin el avance del clip
                legsW = torsoW = 0.8f;
                armsW = 0.6f;
            }
            else if (climbing && clipJumpUp && (climb.CurrentKind is ClimbKind.ClimbUp or ClimbKind.ClimbOver) && climb.Progress < 0.3f)
            {
                // El impulso para agarrarse a lo alto: de agachado a estirado; las manos van al borde (IK).
                float p = climb.Progress / 0.3f;
                clipPose.Sample(clipJumpUp, Mathf.Lerp(jumpUpStart, jumpUpTop, p));
                legsW = 1f - p;
                torsoW = 0.4f * (1f - p);
            }
            // Pasos de transición: parar en seco, media vuelta corriendo, girar en el sitio. Las piernas (y el tronco, si no
            // apunta) toman el clip; el giro lo hace el cuerpo (PlayerMovement), del clip solo se usan los pasos.
            // En el coche (subiendo, al volante, bajando) el jugador va con el coche: las piernas no se plantan.
            UpdateStep(t, dt, speed, yawRate, aiming, dead || climbing || inCover || crouched || inAir || InAction || deathClip || withCar);
            if (stepClip)
            {
                float u = (t - stepStart) / stepDur;
                bool turnStep = IsTurnStep;
                if (u >= 1f)
                {
                    if (turnStep) legsYaw = stepLegsTarget;
                    stepClip = null;
                }
                else
                {
                    float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.15f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.35f));
                    stepPose.Sample(stepClip, Mathf.Lerp(stepFrom, stepTo, u), stepMirror);
                    float clipYaw = Mathf.DeltaAngle(stepClipYaw0, StripYaw(stepPose));
                    if (turnStep)
                    {
                        // Girar quieto: las piernas giran desde donde estaban plantadas lo mismo que el clip (1:1: mientras
                        // un pie pisa, el pie no se mueve), hasta donde miraba el cuerpo al empezar. El giro se pone abajo,
                        // en la pelvis, con el de los pies plantados.
                        float need = Mathf.DeltaAngle(stepLegs0, stepLegsTarget);
                        float turnedLegs = Mathf.Sign(need) * Mathf.Min(Mathf.Abs(clipYaw), Mathf.Abs(need));
                        legsYaw = stepLegs0 + turnedLegs;
                    }
                    else
                    {
                        // Parar y media vuelta: del giro del clip queda solo lo que el cuerpo aún no ha girado (los pies van
                        // por delante o por detrás del cuerpo unos grados y lo alcanzan).
                        float turned = Mathf.DeltaAngle(stepYaw0, transform.eulerAngles.y);
                        float rest = Mathf.Clamp(Mathf.DeltaAngle(turned, clipYaw), -45f, 45f);
                        stepPose.Rot[(int)Bone.Pelvis] = Quaternion.Euler(0f, rest, 0f) * stepPose.Rot[(int)Bone.Pelvis];
                    }
                    stepPose.Pelvis = new Vector3(pelvisRest.x, stepPose.Pelvis.y, pelvisRest.z);
                    if (legsW <= 0f) clipPose.CopyFrom(stepPose);
                    else clipPose.BlendTowards(stepPose, w);
                    legsW = Mathf.Max(legsW, w);
                    if (!stepLegsOnly)
                    {
                        torsoW = Mathf.Max(torsoW, 0.8f * w);
                        armsW = Mathf.Max(armsW, 0.7f * w);
                    }
                }
            }
            // Aterrizaje tras caer de alto: la recepción de "Jumping Down" (rodillas, tronco y brazos), más larga cuanto más alto.
            if (landDip > 0.01f && clipJumpDown && !climbing && !dead && !inAir)
            {
                float w = Mathf.SmoothStep(0f, 1f, landDip);
                landPose.Sample(clipJumpDown, Mathf.Lerp(jumpLandEnd, jumpLandT, landDip));
                landPose.Pelvis = new Vector3(pelvisRest.x, landPose.Pelvis.y, pelvisRest.z);
                if (legsW <= 0f)
                {
                    clipPose.CopyFrom(landPose);
                    legsW = torsoW = w;
                    armsW = 0.5f * w;
                }
                else
                {
                    clipPose.BlendTowards(landPose, w);
                    legsW = Mathf.Max(legsW, w);
                    torsoW = Mathf.Max(torsoW, w);
                }
            }
            // Puñetazo sin arma: el tronco y los brazos hacen un golpe de verdad de los clips de boxeo (las piernas siguen
            // con lo suyo); sin clips, el IK de siempre.
            boxing = false;
            if (!dead && !deathClip && !InAction && combat && combat.Punching && combat.WeaponId == null
                && BoxingStrikes.Sample(boxPose, combat.PunchSide > 0 ? 1 : 0, combat.Combo, combat.PunchProgress))
            {
                clipPose.CopyUpperFrom(boxPose);
                torsoW = 0.85f;
                armsW = 1f;
                boxing = true;
            }
            float kLegs = Mathf.Lerp(k, 1f, legsW * 0.7f), kTorso = Mathf.Lerp(k, 1f, torsoW * 0.7f);

            // Los pies plantados van aparte del suavizado (como el tambaleo del golpe): se quita el giro del fotograma
            // anterior y abajo se pone el de ahora.
            pelvis.localRotation = Quaternion.Inverse(plantPelvis) * pelvis.localRotation;
            spine.localRotation = Quaternion.Inverse(plantSpine) * spine.localRotation;
            var pelvisTarget = Vector3.Lerp(pelvisRest + new Vector3(swayX, drop, 0f), clipPose.Pelvis, legsW);
            // El tambaleo del golpe va aparte del suavizado: se quita el del fotograma anterior y se pone el de ahora.
            pelvis.localPosition = Vector3.Lerp(pelvis.localPosition - hitPelvis, pelvisTarget, kLegs) + hitReaction.Pelvis;
            hitPelvis = hitReaction.Pelvis;
            Blend(pelvis, Mix(Bone.Pelvis, Quaternion.Euler(0f, pelvisYaw, roll), legsW), kLegs);
            // Los hombros, contra la caída de la cadera (y de lado al cargar el peso, al revés que la pelvis).
            float spineRoll = -roll * 1.6f;
            // Apuntando, cada arma a su manera: con la de culata, el tronco adelante y la mejilla en el arma.
            float headRoll = roll * 0.4f;
            if (aiming && combat)
            {
                var (aimLean, aimHead, aimRoll) = WeaponHold.AimBody(combat.Hold);
                lean += aimLean;
                headPitch += aimHead;
                headRoll += aimRoll;
            }
            // Corriendo, el tronco se echa adelante con la velocidad (encima del clip, que va casi vertical); la cabeza lo compensa.
            float runLean = aiming || inCover || crouched || climbing || dead ? 0f : moveBlend * 6f * jogBlend * (1f - sprintBlend); // al esprintar manda el clip ("Sprint Forward" ya va echado; v13)
            // El tronco dobla en dos tramos (columna y pecho, 2026-12-16): cada uno se lleva su parte del giro procedural.
            var torsoBend = Quaternion.Euler(lean, spineYaw, spineRoll);
            float chestShare = chest ? SkeletonLayout.ChestShare : 0f;
            Blend(spine, hitReaction.Spine * Mix(Bone.Spine, SkeletonLayout.Part(torsoBend, 1f - chestShare), torsoW) * Quaternion.Euler(runLean * (1f - chestShare), 0f, 0f), kTorso);
            if (chest) Blend(chest, Mix(Bone.Chest, SkeletonLayout.Part(torsoBend, chestShare), torsoW) * Quaternion.Euler(runLean * chestShare, 0f, 0f), kTorso);
            // Pies plantados: la pelvis (y con ella las piernas) gira hacia donde miran las piernas y la columna lo deshace,
            // así que del tronco para arriba todo sigue al cuerpo (la mira incluida).
            plantPelvis = Quaternion.Euler(0f, Mathf.DeltaAngle(yaw, legsYaw), 0f);
            var pelvisRot = pelvis.localRotation;
            plantSpine = Quaternion.Inverse(pelvisRot) * Quaternion.Inverse(plantPelvis) * pelvisRot;
            pelvis.localRotation = plantPelvis * pelvisRot;
            spine.localRotation = plantSpine * spine.localRotation;
            // La cabeza: casi nivelada y mirando al frente, contra el giro y la caída del tronco; quieto, mira alrededor.
            float headYaw = -(pelvisYaw + spineYaw) + lookYaw + (entry ? entry.GlanceYaw : 0f);
            // La cabeza gira sobre el cuello: el cuello se lleva parte del giro y el cráneo el resto.
            var headTurn = Quaternion.Euler(headPitch, headYaw, headRoll);
            float neckShare = neck ? SkeletonLayout.NeckShare : 0f;
            if (neck) Blend(neck, Mix(Bone.Neck, SkeletonLayout.Part(headTurn, neckShare), torsoW * 0.6f) * Quaternion.Euler(-0.8f * runLean * neckShare, 0f, 0f), kTorso);
            if (head) Blend(head, hitReaction.Head * Mix(Bone.Head, SkeletonLayout.Part(headTurn, 1f - neckShare), torsoW * 0.6f) * Quaternion.Euler(-0.8f * runLean * (1f - neckShare), 0f, 0f), kTorso);
            // Las piernas no se mueven de sitio con la pelvis: compensan su desplazamiento y su caída.
            float legComp = -Mathf.Asin(Mathf.Clamp(swayX / 0.86f, -0.5f, 0.5f)) * Mathf.Rad2Deg - roll;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var axis = locomotion ? swingAxis : Vector3.right;
                Blend(hip[i], Mix(Side(Bone.HipL, i), Quaternion.AngleAxis(hipSwing[i], swingAxis) * Quaternion.AngleAxis(hipA[i], axis)
                              * Quaternion.Euler(0f, 0f, side * spread[i] + legComp), legsW), kLegs);
                if (knee[i]) Blend(knee[i], Mix(Side(Bone.KneeL, i), Quaternion.Euler(kneeA[i], 0f, 0f), legsW) * Quaternion.Euler(hitReaction.KneeBend(i), 0f, 0f), kLegs);
                if (ankle[i]) Blend(ankle[i], Mix(Side(Bone.AnkleL, i), Quaternion.Euler(ankleA[i], 0f, 0f), legsW), kLegs);
            }

            // Pies en el suelo (bordillos, escalones, cuestas): en el suelo y haciendo lo suyo; en el aire, escalando,
            // muerto o en un clip de acción (subir al coche, asesinato), no.
            // Quieto, además los pies que pisan no se mueven en horizontal (mezclas de clips, girar en el sitio, levantar el
            // arma): si la pose se les va lejos, dan un paso.
            footIk?.Apply(grounded && !inAir && !climbing && !dead && !deathClip && !InAction && sitW < 0.01f && !(entry && entry.IsDriving) ? 1f : 0f, dt,
                lockFeet: speed < LockSpeed && !inCover && !withCar);

            // ---------- Brazos: primero la pose de movimiento (FK) y encima el IK de lo que haga con las manos ----------
            // Abriendo o cerrando una puerta con bisagras: la mano del lado del tirador va a él (la muñeca, algo antes).
            reachingDoor = !boarding && !dead && HingedDoor.PlayerReach(out reachPoint);
            if (reachingDoor)
            {
                reachHand = Vector3.Dot(reachPoint - transform.position, transform.right) >= 0f ? 1 : 0;
                var back = transform.position - reachPoint;
                back.y = 0f;
                reachPoint += back.normalized * 0.07f;
            }
            bool carryPistol = CarryingLoweredPistol();
            // Las de dos manos (subfusil, AK corta, recortada) no van en una mano: cruzadas delante del cuerpo, cañón
            // abajo; corriendo, sobre el pecho con el cañón arriba. Van con la columna (botan con ella) y las dos manos
            // las cogen por IK.
            carryTwoHands = carryPistol && combat && WeaponHold.TwoHandCarry(combat.Hold);
            carryOnShoulder = carryPistol && combat && WeaponHold.ShoulderCarry(combat.WeaponId); // el bate, al hombro
            if (carryTwoHands || carryOnShoulder) carryPistol = false;
            twoHandW = Mathf.MoveTowards(twoHandW, carryTwoHands || carryOnShoulder ? 1f : 0f, 6f * dt);
            if (twoHandW > 0f && spine && pistol && pistol.gameObject.activeInHierarchy)
            {
                WeaponHold.Carry(Mathf.Max(jogBlend, sprintBlend), out var carryPos, out var carryRot);
                if (combat && WeaponHold.ShoulderCarry(combat.WeaponId))
                {
                    carryPos = WeaponHold.ShoulderPos;
                    carryRot = Quaternion.Euler(WeaponHold.ShoulderEuler);
                }
                pistol.SetPositionAndRotation(Vector3.Lerp(pistol.position, spine.TransformPoint(carryPos), twoHandW),
                    Quaternion.Slerp(pistol.rotation, spine.rotation * carryRot, twoHandW));
            }
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float sway = Mathf.Sin(t * 1.7f + i * 1.3f) * 2f * idle;
                // La clavícula (2026-12-16): el hombro sube y baja con el clip; apuntando o con el IK, en reposo. Va antes
                // que el brazo, porque el IK sale de dónde queda el hombro.
                if (clavicle[i]) Blend(clavicle[i], Mix(Side(Bone.ClavicleL, i), Quaternion.identity, i == 1 && carryPistol ? 0f : armsW), k);
                Quaternion sh, el;
                if (dead)
                {
                    sh = Quaternion.Euler(-10f, 0f, side * 65f);
                    el = Quaternion.Euler(-10f, 0f, 0f);
                }
                else if (climbing)
                {
                    // La mano que no se apoya: al saltar, adelantada y algo arriba para equilibrarse (no en cruz);
                    // subiendo, bajando tras pasar el borde.
                    bool vault = climb.CurrentKind is ClimbKind.Vault or ClimbKind.SlideOver;
                    sh = vault ? Quaternion.Euler(-65f, 0f, side * 22f) : Quaternion.Euler(-25f, 0f, side * 18f);
                    el = Quaternion.Euler(vault ? -35f : -40f, 0f, 0f);
                }
                else if (inAir)
                {
                    // Brazos algo abiertos y adelantados para equilibrarse.
                    sh = Quaternion.Euler(-30f, 0f, side * 28f);
                    el = Quaternion.Euler(-35f, 0f, 0f);
                }
                else if (crouched)
                {
                    // Tras la cobertura, brazos recogidos delante, listos. Agachado por su cuenta, más bajos, con las
                    // manos sobre las rodillas, y se balancean un poco al andar.
                    float swing = crouchStance ? (i == 0 ? g.ShoulderL : g.ShoulderR) * 0.4f * Mathf.Abs(ahead) : 0f;
                    sh = Quaternion.Euler((crouchStance ? -16f : -35f) + swing, 0f, side * (crouchStance ? 14f : 10f));
                    el = Quaternion.Euler(crouchStance ? -48f : -75f, 0f, 0f);
                }
                else if (sideOn)
                {
                    // De lado contra la pared: brazos recogidos delante, listos.
                    sh = Quaternion.Euler(-22f, 0f, side * 8f);
                    el = Quaternion.Euler(-60f, 0f, 0f);
                }
                else if (inCover)
                {
                    // Asomándose: de cara, con las manos cerca del pecho.
                    sh = Quaternion.Euler(-45f, 0f, side * 10f);
                    el = Quaternion.Euler(-70f, 0f, 0f);
                }
                else
                {
                    // Los brazos se balancean al ir hacia delante o atrás; de lado, casi quietos. Quietos, relajados:
                    // algo separados del cuerpo y con el codo un poco doblado. El brazo de la pistola, más corto.
                    float swing = (i == 0 ? g.ShoulderL : g.ShoulderR) * Mathf.Max(0.25f, Mathf.Abs(ahead));
                    float elbowBend = (i == 0 ? g.ElbowL : g.ElbowR) - 14f * idle;
                    if (i == 1 && carryPistol)
                    {
                        // El brazo del arma se balancea menos y el codo no se cierra tanto: el arma va baja, al costado.
                        swing *= 0.55f;
                        elbowBend = Mathf.Max(elbowBend * 0.55f, -42f);
                    }
                    float open = side * (6f + 4f * swagger + 3f * jogBlend);
                    sh = Quaternion.Euler(swing + sway - 2f * idle, 0f, open);
                    el = Quaternion.Euler(elbowBend, 0f, 0f);
                }

                // El clip (andar, correr, morir) manda en el brazo salvo en el que lleva la pistola bajada; encima, el
                // respingo y, si la mano está haciendo algo (apuntar, pegar, forzar, agarrarse), el IK.
                float armW = i == 1 && carryPistol ? 0f : armsW;
                if (armW > 0f)
                {
                    sh = Mix(Side(Bone.ShoulderL, i), sh, armW);
                    el = Mix(Side(Bone.ElbowL, i), el, armW);
                }
                sh = hitReaction.Shoulder(i) * sh;
                var target = Vector3.zero;
                Quaternion? handRot = null;
                bool ik = !dead && HandTarget(i, out target, out handRot);
                handIk[i] = ik;
                // La mano: la del clip, recta o, con la pistola bajada, doblada para que el cañón vaya adelante y abajo.
                var handLocal = ik || armW <= 0f ? Quaternion.identity : Mix(Side(Bone.HandL, i), Quaternion.identity, armW);
                bool loweredGun = i == 1 && carryPistol && !ik && combat;
                if (ik)
                {
                    // IK con la mano orientada (ArmRig): la palma al mango y el antebrazo girado hacia él.
                    ArmRig.Solve(shoulder[i], elbow[i], hand[i], side, target, handRot, ArmRig.DefaultPole(side), out sh, out el, out var hl);
                    if (handRot.HasValue) handLocal = hl;
                }
                ikW[i] = Mathf.MoveTowards(ikW[i], ik ? 1f : 0f, 7f * dt);
                float kArm = Mathf.Min(1f, Mathf.Lerp(k * 1.6f, 1f, armW * 0.7f));
                // Con el IK puesto, el brazo va clavado al objetivo (sin retraso: la mano no se suelta del arma al moverse
                // ni al disparar); solo la entrada y la salida del IK se suavizan.
                if (ik) kArm = Mathf.Lerp(kArm, 1f, ikW[i]);
                Blend(shoulder[i], sh, kArm);
                if (elbow[i]) Blend(elbow[i], el, kArm);
                // Con el arma bajada, la muñeca la lleva con el cañón adelante y abajo, se balancee como se balancee el brazo.
                if (loweredGun && elbow[i])
                    handLocal = WeaponHold.LoweredHand(elbow[i].rotation, WeaponHold.LoweredGun(model.rotation, Mathf.Max(jogBlend, sprintBlend)),
                        WeaponModels.GripPose(combat.WeaponId).rotation);
                if (hand[i]) Blend(hand[i], handLocal, kArm);
            }

            // Con la pistola (o la navaja, la botella) bajada, va en la mano derecha, empuñada por su agarre.
            if (carryPistol && hand[1] && combat)
            {
                var grip = WeaponModels.GripPose(combat.WeaponId);
                var rot = hand[1].rotation * Quaternion.Inverse(grip.rotation);
                pistol.rotation = rot;
                pistol.position = hand[1].TransformPoint(GripCenter(1)) - rot * grip.position;
            }

            UpdateFingers(dead, carryPistol, dt);
            UpdateTool();

            // Pivote de la pistola al apuntar (para el combate): a la altura del hombro derecho, sea cual sea la pose.
            if (shoulder[1])
            {
                float y = model.InverseTransformPoint(shoulder[1].position).y + 0.03f;
                AimPivotY = AimPivotY <= 0f ? y : Mathf.Lerp(AimPivotY, y, 1f - Mathf.Exp(-12f * dt));
            }
        }

        // La mano que va al tirador de una puerta con bisagras (HingedDoor), y dónde.
        bool reachingDoor;
        int reachHand;
        Vector3 reachPoint;
        Transform tool;

        /// <summary>
        /// El destornillador con el que se fuerza la cerradura del coche (2026-12-03): en el puño derecho, con la punta hacia
        /// la cerradura. Solo se ve mientras se fuerza.
        /// </summary>
        void UpdateTool()
        {
            bool show = entry && entry.Forcing && hand[1] && !(vitals && vitals.Dead);
            if (!show)
            {
                if (tool && tool.gameObject.activeSelf) tool.gameObject.SetActive(false);
                return;
            }
            if (!tool) tool = BuildTool();
            if (!tool.gameObject.activeSelf) tool.gameObject.SetActive(true);
            var grip = hand[1].TransformPoint(GripCenter(1));
            var aim = entry.ForceHandle - grip;
            tool.SetPositionAndRotation(grip, aim.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(aim) : hand[1].rotation);
        }

        Transform BuildTool()
        {
            var root = new GameObject("Destornillador").transform;
            root.SetParent(model, false);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            void Piece(string name, Vector3 pos, Vector3 scale, Color color)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = name;
                Destroy(go.GetComponent<Collider>());
                go.layer = model.gameObject.layer;
                go.transform.SetParent(root, false);
                go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(90f, 0f, 0f));
                go.transform.localScale = scale;
                var r = go.GetComponent<Renderer>();
                if (shader) r.material = new Material(shader) { color = color };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Piece("Mango", new Vector3(0f, 0f, -0.01f), new Vector3(0.03f, 0.055f, 0.03f), new Color(0.75f, 0.55f, 0.08f));
            Piece("Punta", new Vector3(0f, 0f, 0.1f), new Vector3(0.008f, 0.06f, 0.008f), new Color(0.6f, 0.6f, 0.62f));
            root.gameObject.layer = model.gameObject.layer;
            return root;
        }

        /// <summary>Lleva la pistola bajada (no apunta, no recarga, no pega): va en la mano y el brazo se balancea.</summary>
        bool CarryingLoweredPistol()
            => pistol && pistol.gameObject.activeInHierarchy && combat && !combat.WeaponRaised && !combat.Reloading && !combat.Punching
               && !(entry && (entry.Boarding || entry.IsDriving) && entry.Current != VehicleEntry.Stage.Approach) && !(vitals && vitals.Dead);

        Vector3 GripCenter(int i) => poser ? poser.GripCenter(i) : HandPoser.DefaultGripCenter;

        /// <summary>La muñeca y el giro de la mano <paramref name="i"/> para coger el arma por <paramref name="grip"/> (espacio del arma).</summary>
        bool GripGoal(int i, Pose grip, out Vector3 wrist, out Quaternion? rotation)
        {
            var rot = pistol.rotation * grip.rotation;
            rotation = rot;
            wrist = ArmRig.WristFor(pistol.TransformPoint(grip.position), rot, GripCenter(i));
            return true;
        }

        /// <summary>
        /// Postura de los dedos de cada mano según lo que haga (HandPoser): el arma empuñada (el índice al gatillo al
        /// apuntar y apretando al disparar), la de apoyo, puños, el borde al escalar, la puerta al forzar; si no, sueltos,
        /// algo más cerrados corriendo.
        /// </summary>
        void UpdateFingers(bool dead, bool carryPistol, float dt)
        {
            if (!poser) return;
            bool armed = pistol && pistol.gameObject.activeInHierarchy && combat && !dead;
            bool melee = armed && combat.WeaponId != null && WeaponHold.Style(combat.WeaponId) == HoldStyle.Melee;
            float run = Mathf.Max(jogBlend, sprintBlend);
            var loose = new FingerPose(0.55f * run, 0.7f * run, 0.5f * run); // corriendo, el puño cerrado sin apretar
            for (int i = 0; i < 2; i++)
            {
                FingerPose pose = loose;
                if (dead) pose = new FingerPose(0f, 0f, 0f, 0.3f);
                else if (climb && climb.Climbing && handIk[i]) pose = FingerPose.Edge;
                else if (entry && entry.Forcing) pose = i == 1 ? FingerPose.Fist : FingerPose.Edge; // el destornillador; la otra, apoyada
                else if (handIk[i] && entry && (entry.Boarding || entry.IsDriving)) pose = FingerPose.Handle;   // tirador, marco, volante
                else if (handIk[i] && reachingDoor) pose = FingerPose.Handle;
                else if (combat && combat.Punching && combat.WeaponId == null) pose = FingerPose.Fist;
                else if (boxing) pose = FingerPose.Fist;
                else if (armed && i == 1)
                    pose = melee ? FingerPose.Handle
                        : combat.WeaponRaised ? FingerPose.Lerp(FingerPose.GunTrigger, FingerPose.Fist, 0.12f * combat.GunKick)
                        : FingerPose.GunReady;
                else if (armed && i == 0 && handIk[i])
                    pose = melee ? FingerPose.Handle : FingerPose.Support;
                poser.Set(i, pose);
            }
            poser.Apply(dt);
        }

        /// <summary>
        /// Dónde va la muñeca de la mano <paramref name="i"/> (0 izquierda, 1 derecha) si está haciendo algo, en el mundo,
        /// y cómo va girada la mano (null: recta con el antebrazo). Con un arma, la mano se coloca por su agarre
        /// (<see cref="WeaponModels.GripPose"/>): la palma en el mango y no la muñeca.
        /// </summary>
        bool HandTarget(int i, out Vector3 target, out Quaternion? handRot)
        {
            target = default;
            handRot = null;
            float side = i == 0 ? -1f : 1f;
            float t = Time.time;

            // Escalando: las manos agarran el borde (las dos al trepar; una, la izquierda, al saltar por encima) hasta
            // que el cuerpo lo ha pasado. Si el borde queda lejos, el brazo se estira hacia él.
            if (climb && climb.Climbing)
            {
                var forward = climb.ClimbForward;
                var right = Vector3.Cross(Vector3.up, forward).normalized;
                var edge = climb.EdgePoint + Vector3.up * 0.02f;
                float past = Vector3.Dot(transform.position - edge, forward);
                if (climb.VaultingWithClip)
                {
                    // Saltando el coche: la izquierda se planta en el capó mientras el cuerpo pasa por encima.
                    float vt = climb.VaultTime;
                    if (i != 0 || vt < 0.38f || vt > 1.05f) return false;
                    target = edge + forward * 0.3f - right * 0.12f;
                    return true;
                }
                if (climb.CurrentKind is ClimbKind.Vault or ClimbKind.SlideOver)
                {
                    if (i != 0 || past > 0.35f) return false;
                    target = edge - right * 0.1f;
                    return true;
                }
                if (past > 0.45f || transform.position.y > climb.EdgeY + 0.1f) return false;
                target = edge + right * (side * 0.22f);
                return true;
            }

            // Registrando (PlayerSearch): las dos manos dentro de lo que se registra, rebuscando a destiempo.
            if (search && search.Searching)
            {
                var p = search.Point;
                var toward = p - transform.position;
                toward.y = 0f;
                var fwd = toward.sqrMagnitude > 0.01f ? toward.normalized : transform.forward;
                var right = Vector3.Cross(Vector3.up, fwd).normalized;
                float r = search.Rummage * (i == 0 ? 1f : -1f);
                target = p + right * (side * 0.16f + r * 0.06f) + fwd * (0.05f * Mathf.Sin(t * 7f + i * 2f)) + Vector3.up * (0.04f * r);
                // No más lejos de lo que llega el brazo desde el hombro.
                var shoulder = transform.position + Vector3.up * (movement && movement.Crouching ? 1.0f : 1.4f) + right * (side * 0.2f);
                var reach = target - shoulder;
                if (reach.magnitude > 0.62f) target = shoulder + reach.normalized * 0.62f;
                return true;
            }

            // Con el coche (subir, bajar, forzar, al volante): VehicleEntry dice dónde va cada mano.
            if (entry && entry.HandGoal(i, out target)) return true;
            if (entry && (entry.Boarding || entry.IsDriving) && entry.Current != VehicleEntry.Stage.Approach) return false;

            // Abriendo o cerrando una puerta de casa (HingedDoor): la mano del lado del tirador, a él.
            if (reachingDoor && i == reachHand)
            {
                target = reachPoint;
                return true;
            }

            if (!combat) return false;

            // Puñetazos: el puño sale de la guardia hacia delante; la otra mano protege la cara.
            if (combat.Punching && combat.WeaponId != null && pistol && pistol.gameObject.activeInHierarchy)
            {
                // Con un arma blanca la derecha va pegada al puño del arma (PlayerCombat la mueve en el golpe); con el
                // bate, la izquierda también.
                if (i == 1) return GripGoal(i, WeaponModels.GripPose(combat.WeaponId), out target, out handRot);
                var support = WeaponModels.SupportPose(combat.WeaponId);
                if (support.HasValue && WeaponModels.SupportLocal(combat.WeaponId).HasValue) return GripGoal(i, support.Value, out target, out handRot);
                target = model.TransformPoint(new Vector3(side * 0.14f, 1.42f, 0.24f));
                return true;
            }
            if (combat.Punching && boxing) return false; // lo lleva el clip de boxeo
            if (combat.Punching)
            {
                int punchHand = combat.PunchSide > 0 ? 1 : 0;
                float e = combat.PunchExtend;
                target = i == punchHand
                    ? model.TransformPoint(new Vector3(side * Mathf.Lerp(0.2f, 0.06f, e), 1.35f + (combat.PunchIsHook ? 0.08f * e : 0f), 0.2f + 0.48f * e))
                    : model.TransformPoint(new Vector3(side * 0.14f, 1.42f, 0.24f));
                return true;
            }

            // Pistola levantada (apuntando o recargando): la derecha la empuña y la izquierda la sujeta. Bajada, la
            // lleva la mano derecha (ver CarryingLoweredPistol) y no hay IK.
            // El bate al hombro: solo la derecha (la izquierda se balancea).
            if (carryOnShoulder && pistol && pistol.gameObject.activeInHierarchy)
            {
                if (i != 1) return false;
                return GripGoal(i, WeaponModels.GripPose(combat.WeaponId), out target, out handRot);
            }
            if (pistol && pistol.gameObject.activeInHierarchy && (combat.WeaponRaised || combat.Reloading || carryTwoHands))
            {
                // La derecha empuña; la izquierda, bajo el guardamanos, en la empuñadura delantera o envolviendo la derecha.
                if (i == 1) return GripGoal(i, WeaponModels.GripPose(combat.WeaponId), out target, out handRot);
                var support = WeaponModels.SupportPose(combat.WeaponId);
                if (support.HasValue) return GripGoal(i, support.Value, out target, out handRot);
                return false;
            }
            return false;
        }

        static void Blend(Transform t, Quaternion target, float k)
        {
            if (t) t.localRotation = Quaternion.Slerp(t.localRotation, target, k);
        }
    }
}
