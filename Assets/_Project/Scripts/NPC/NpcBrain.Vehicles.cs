using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Los NPC y los coches (petición del usuario, 2026-11-28: «si golpeas a un NPC lo suyo es que caiga al suelo, no que
    /// el coche se pare»):
    /// <list type="bullet">
    /// <item><b>Atropello</b> (<see cref="RunOver"/>, lo llama <see cref="VehicleController"/> al chocar): sale despedido
    /// con la velocidad del coche (<see cref="NpcMath.KnockVelocity"/>), cae, se queda tirado unos segundos y se
    /// levanta dolorido (o no se levanta: el daño va con la velocidad, <see cref="NpcMath.RunOverDamage"/>). El coche
    /// sigue casi sin frenar. Si conducía el jugador, cuenta como agresión (los testigos lo oyen por
    /// <see cref="NpcAlerts.Hit"/>) y, si muere, como homicidio.</item>
    /// <item><b>Esquivar</b>: cada vez que piensa mira los coches que van rápido hacia él
    /// (<see cref="NpcMath.TimeToImpact"/>); si lo ve venir (<see cref="NpcMath.DodgeChance"/>) se tira a un lado (clip
    /// <c>Goalkeeper Diving Save</c> si está horneado) y luego huye o, si es de una banda y le iban a atropellar a
    /// propósito, va a por el conductor.</item>
    /// </list>
    /// Mientras está por los aires o en el suelo el estado es <see cref="State.Knocked"/>: el NavMeshAgent va apagado y
    /// se mueve a mano con gravedad.
    /// </summary>
    public sealed partial class NpcBrain
    {
        /// <summary>Tirado por un coche (o tras tirarse para esquivarlo).</summary>
        public bool Knocked => Current == State.Knocked;
        /// <summary>Por los aires tras el golpe (el animador lo deja girar).</summary>
        public bool KnockAirborne => Current == State.Knocked && knockAir;
        /// <summary>Clip de acción que manda en el cuerpo (tirarse, ser ejecutado...): el animador lo pone con peso 1.</summary>
        public JointClip ActionClip { get; private set; }
        public float ActionStart { get; private set; }
        public bool ActionMirror { get; private set; }
        /// <summary>0…1 mientras se levanta del suelo (el animador vuelve a la pose de pie).</summary>
        public float GettingUp => Current == State.Knocked || knockGetUpAt <= 0f ? 0f : Mathf.Clamp01((Time.time - knockGetUpAt) / 0.8f);

        Vector3 knockVel;
        bool knockAir, knockDive;
        float knockDamage, knockLieUntil, knockGetUpAt, nextDodgeCheck;
        GameObject knockSource;
        Vector3 knockFrom;
        static JointClip diveClip;
        static bool diveClipLooked;

        static readonly int KnockGroundMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc) | (1 << GameLayers.Vehicle));

        /// <summary>
        /// Le ha dado un coche que iba a <paramref name="carVelocity"/>. Devuelve true si el coche debe seguir (le ha
        /// tirado o ya estaba en el suelo); false si iba tan despacio que solo le empuja.
        /// </summary>
        public bool RunOver(VehicleController car, Vector3 carVelocity, Vector3 point)
        {
            if (Current == State.Dead) return true;
            if (Current == State.Knocked)
            {
                IgnoreCar(car);
                return true;
            }
            float speed = new Vector3(carVelocity.x, 0f, carVelocity.z).magnitude;
            if (speed < NpcMath.RunOverMinSpeed) return false;

            FindPlayer();
            var entry = player ? player.GetComponent<VehicleEntry>() : null;
            bool byPlayer = entry && entry.IsDriving && entry.CurrentVehicle == car;
            knockSource = byPlayer ? player.gameObject : null;
            if (byPlayer)
            {
                lastHitByPlayer = true;
                if (Role == NpcRole.Gang && !HostileToPlayer) Grudge = true;
                if (Role == NpcRole.Police) WantedSystem.Instance?.Report(Crime.AttackPolice, player.position, ReportSource.Police);
            }
            NpcAlerts.Hit(point, knockSource, gameObject);

            var right = car ? car.transform.right : Vector3.Cross(Vector3.up, carVelocity.normalized);
            float side = Mathf.Sign(Vector3.Dot(transform.position - (car ? car.transform.position : point), right));
            StartKnock(NpcMath.KnockVelocity(carVelocity, right, side), NpcMath.RunOverDamage(speed), dive: false);
            knockFrom = car ? car.transform.position : point;
            IgnoreCar(car);
            return true;
        }

        void StartKnock(Vector3 velocity, float damage, bool dive)
        {
            ReleaseSpot();
            ReleaseCover();
            SetCrouched(false);
            HandsUp = false;
            Aiming = false;
            Current = State.Knocked;
            knockVel = velocity;
            knockAir = true;
            knockDive = dive;
            knockDamage = damage;
            knockLieUntil = float.PositiveInfinity;
            knockGetUpAt = 0f;
            if (agent.enabled) agent.enabled = false;
            // Por los aires no para balas ni coches; al caer, la cápsula se tumba (como derribado).
            if (bodyCollider) bodyCollider.enabled = false;
            // De espaldas a hacia donde sale despedido (cae de espaldas); al tirarse, mirando al coche.
            var flat = new Vector3(velocity.x, 0f, velocity.z);
            if (!dive && flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(-flat);
        }

        void IgnoreCar(VehicleController car)
        {
            if (!car) return;
            var mine = GetComponentsInChildren<Collider>(true);
            foreach (var c in car.GetComponentsInChildren<Collider>())
                foreach (var m in mine)
                    if (c && m) Physics.IgnoreCollision(c, m, true);
        }

        /// <summary>Cada fotograma mientras está tirado: vuela con gravedad, cae, se queda en el suelo y se levanta.</summary>
        void KnockTick(float now, float dt)
        {
            if (ExecutionTick(now)) return;
            if (knockAir)
            {
                knockVel += Physics.gravity * dt;
                var pos = transform.position;
                var step = knockVel * dt;
                // Contra una pared: pierde la velocidad de lado.
                var flat = new Vector3(step.x, 0f, step.z);
                if (flat.sqrMagnitude > 1e-6f && Physics.SphereCast(pos + Vector3.up * 0.6f, 0.25f, flat.normalized, out _, flat.magnitude + 0.05f, KnockGroundMask, QueryTriggerInteraction.Ignore))
                {
                    knockVel.x *= -0.15f;
                    knockVel.z *= -0.15f;
                    step = new Vector3(0f, step.y, 0f);
                }
                var next = pos + step;
                float ground = pos.y - 50f;
                if (Physics.Raycast(new Vector3(next.x, Mathf.Max(pos.y, next.y) + 1f, next.z), Vector3.down, out var hit, 60f, KnockGroundMask, QueryTriggerInteraction.Ignore))
                    ground = hit.point.y;
                if (next.y <= ground && knockVel.y <= 0f)
                {
                    next.y = ground;
                    Land(now);
                }
                transform.position = next;
                return;
            }

            // En el suelo: resbala un poco y frena.
            if (knockVel.sqrMagnitude > 0.01f)
            {
                knockVel = Vector3.MoveTowards(knockVel, Vector3.zero, 9f * dt);
                transform.position += knockVel * dt;
            }
            if (now >= knockLieUntil && !health.IsDead) GetUp(now);
        }

        void Land(float now)
        {
            knockAir = false;
            knockVel = new Vector3(knockVel.x, 0f, knockVel.z) * 0.35f;
            if (bodyCollider)
            {
                bodyCollider.enabled = true;
                bodyCollider.direction = 2;
                bodyCollider.height = 1.7f;
                bodyCollider.radius = 0.25f;
                bodyCollider.center = new Vector3(0f, 0.25f, 0f);
            }
            if (knockDamage > 0f)
            {
                NpcAlerts.Fell(transform.position, gameObject);
                health.TakeDamage(new DamageInfo(knockDamage, DamageKind.Fall, transform.position + Vector3.up, knockVel, knockSource));
                if (health.IsDead) return; // Die() ya lo ha dejado en el suelo
            }
            knockLieUntil = now + (knockDive ? Random.Range(0.6f, 1.1f) : NpcMath.KnockLieSeconds(health.Pool.Current / health.Pool.Max) * Random.Range(0.8f, 1.2f));
        }

        void GetUp(float now)
        {
            knockGetUpAt = now;
            ActionClip = null;
            if (bodyCollider)
            {
                bodyCollider.direction = bodyDirection;
                bodyCollider.height = bodyHeight;
                bodyCollider.radius = bodyRadius;
                bodyCollider.center = bodyCenter;
            }
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
            {
                agent.enabled = true;
                agent.Warp(hit.position);
            }
            Current = State.Idle;
            stateUntil = now;
            if (!agent.enabled) return; // fuera de la malla: se queda quieto hasta que la población lo quite

            // Levantado: los civiles huyen del coche; los de una banda a los que el jugador ha ido a atropellar van a por él.
            bool angry = Role == NpcRole.Gang && knockSource && player && knockSource.transform == player && (Armed || Morale > 0.5f);
            if (angry && playerHealth) Engage(playerHealth);
            else if (Role == NpcRole.Police && knockSource) Engage(playerHealth);
            else Flee(knockFrom);
        }

        /// <summary>Un golpe que le tumba (el tercero del bate): sale un poco despedido, cae y se levanta.</summary>
        public void Shove(Vector3 velocity, GameObject by)
        {
            if (Current is State.Dead or State.Knocked || IsClerk) return;
            knockSource = by;
            knockFrom = by ? by.transform.position : transform.position - velocity;
            ActionClip = null;
            StartKnock(velocity, 0f, dive: false);
        }

        // ---------- Asesinato por la espalda (StealthTakedown) ----------

        float executeAt;
        GameObject executioner;
        static JointClip struggleClip;
        static bool struggleLooked;

        /// <summary>Le están ejecutando por la espalda (forcejea de pie, no se tumba).</summary>
        public bool BeingExecuted => executioner != null;

        /// <summary>Se le puede matar por la espalda: vivo, de pie y sin estar pendiente del jugador.</summary>
        public bool CanBeTakenDown
        {
            get
            {
                if (IsClerk || executioner) return false;
                if (Current is State.Dead or State.Knocked or State.Downed or State.Surrender or State.Combat or State.Confront
                    or State.Stare or State.Order or State.Chase or State.Flee) return false;
                return !Aiming;
            }
        }

        /// <summary>Lo agarran por detrás: se queda quieto forcejeando y muere a los <paramref name="killAfter"/> s.</summary>
        public void BeginExecution(GameObject by, float killAfter, float total)
        {
            if (!struggleLooked)
            {
                struggleLooked = true;
                struggleClip = JointClips.First("Hit Reaction", "Hit Reaction (1)");
            }
            executioner = by;
            executeAt = Time.time + killAfter;
            ReleaseSpot();
            ReleaseCover();
            Current = State.Knocked;
            knockAir = false;
            knockVel = Vector3.zero;
            knockDamage = 0f;
            knockLieUntil = float.PositiveInfinity;
            if (agent.enabled) agent.enabled = false;
            ActionClip = struggleClip;
            ActionStart = Time.time;
            ActionMirror = false;
        }

        /// <summary>Mientras le ejecutan (desde KnockTick): al llegar el momento, muere sin ruido.</summary>
        bool ExecutionTick(float now)
        {
            if (!executioner) return false;
            if (now < executeAt) return true;
            var by = executioner;
            ActionClip = null;
            FindPlayer();
            lastHitByPlayer = player && by.transform == player;
            health.TakeDamage(new DamageInfo(500f, DamageKind.Cut, transform.position + Vector3.up * 1.45f, transform.forward, by));
            executioner = null;
            return true;
        }

        /// <summary>
        /// Le quitan el arma de un empujón: se queda sin ella (y sin ánimo) y huye. Devuelve qué arma era y cuántas
        /// balas le quedaban en el cargador (null si no llevaba).
        /// </summary>
        public (string id, int rounds) Disarm(GameObject by)
        {
            if (!Armed || WeaponId == null) return (null, 0);
            var id = WeaponId;
            int left = rounds;
            Armed = false;
            WeaponId = null;
            Aiming = false;
            rounds = 0;
            if (pistolModel) pistolModel.SetActive(false);
            Morale = Mathf.Min(Morale, 0.2f);
            ReleaseCover();
            SetCrouched(false);
            Flee(by ? by.transform.position : transform.position - transform.forward);
            return (id, left);
        }

        // ---------- Esquivar ----------

        /// <summary>Lo mira cada vez que piensa: si un coche rápido va hacia él, se tira a un lado. True si se ha tirado.</summary>
        bool DodgeCars(float now)
        {
            if (now < nextDodgeCheck || IsClerk || !agent.enabled) return false;
            if (Current is State.Dead or State.Knocked or State.Downed or State.Surrender) return false;
            nextDodgeCheck = now + 0.1f;
            var me = transform.position;
            foreach (var car in VehicleController.All)
            {
                if (!car) continue;
                var v = car.Velocity;
                if ((car.transform.position - me).sqrMagnitude > 40f * 40f) continue;
                float t = NpcMath.TimeToImpact(me, car.transform.position, v, 2.1f, 1.3f, out var away);
                if (float.IsInfinity(t) || t < 0.25f) continue; // demasiado tarde: le pilla
                // Se decide una vez por coche y pasada (que no lo vuelva a tirar a los dados en el siguiente vistazo).
                if (dodgeRolledFor == car && now - dodgeRolledAt < 2f) { if (!dodgeWillJump) continue; }
                else
                {
                    dodgeRolledFor = car;
                    dodgeRolledAt = now;
                    float daylight = WeatherSystem.Instance ? WeatherSystem.Instance.LastLook.Daylight : 1f;
                    dodgeWillJump = Random.value < NpcMath.DodgeChance(skill, daylight, Current == State.AtSpot && Activity == NpcActivity.Sit);
                    if (!dodgeWillJump) continue;
                }
                Dive(car, away, now);
                return true;
            }
            return false;
        }

        VehicleController dodgeRolledFor;
        float dodgeRolledAt;
        bool dodgeWillJump;

        void Dive(VehicleController car, Vector3 away, float now)
        {
            if (!diveClipLooked)
            {
                diveClipLooked = true;
                diveClip = JointClips.Get("Goalkeeper Diving Save");
            }
            FindPlayer();
            var entry = player ? player.GetComponent<VehicleEntry>() : null;
            knockSource = entry && entry.IsDriving && entry.CurrentVehicle == car ? player.gameObject : null;
            knockFrom = car.transform.position;
            // El clip se tira hacia un lado concreto; se espeja si hace falta para tirarse hacia donde se aparta.
            var facing = car.transform.position - transform.position;
            facing.y = 0f;
            var rightOfFacing = Vector3.Cross(Vector3.up, facing.sqrMagnitude > 0.01f ? facing.normalized : transform.forward);
            bool toRight = Vector3.Dot(away, rightOfFacing) > 0f;
            ActionMirror = diveClip && (DiveClipGoesRight() != toRight);
            ActionClip = diveClip;
            ActionStart = now;
            StartKnock(away * 4.5f + Vector3.up * 2.2f, 0f, dive: true);
            if (facing.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(facing.normalized);
            NpcAlerts.Hit(transform.position, knockSource, null); // los de alrededor se asustan
        }

        /// <summary>Hacia qué lado acaba la pelvis del clip de tirarse (sin espejar).</summary>
        static bool DiveClipGoesRight()
        {
            if (!diveClip || !diveClip.Valid) return true;
            return diveClip.pelvis[diveClip.frames - 1].x >= diveClip.pelvis[0].x;
        }
    }
}
