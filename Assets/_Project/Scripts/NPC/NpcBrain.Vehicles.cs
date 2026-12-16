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
    /// <item><b>Apartarse</b> (rehecho el 2026-12-02): cada vez que piensa mira los coches que vienen
    /// (<see cref="NpcMath.CarApproach"/>) y solo reacciona si hay riesgo de verdad (<see cref="NpcMath.Evade"/>: menos de
    /// 28 m y 2.2 s, en su trayectoria y sin nada sólido en medio): se aparta andando, corre a un lado, se echa atrás,
    /// se queda helado o, en el último momento, se tira (clip <c>Goalkeeper Diving Save</c>) y luego huye o, si es de
    /// una banda y le iban a atropellar a propósito, va a por el conductor.</item>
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

            // Le han sacado de su coche: los que se atreven (CanFightPlayer, provocado) van a por el jugador a puñetazos
            // (o con lo que lleven); los demás huyen y llaman a la policía.
            if (carjacked)
            {
                carjacked = false;
                if (playerHealth && knockSource && player && knockSource.transform == player && CanFightPlayer(provoked: true))
                    Engage(playerHealth);
                else
                {
                    Flee(knockFrom);
                    Witness(Crime.CarTheft, knockFrom, null);
                }
                return;
            }

            // Levantado: los civiles huyen del coche; los de una banda a los que el jugador ha ido a atropellar van a por él.
            bool angry = Role == NpcRole.Gang && knockSource && player && knockSource.transform == player && (Armed || Morale > 0.5f);
            if (angry && playerHealth) Engage(playerHealth);
            else if (Role == NpcRole.Police && knockSource) Engage(playerHealth);
            else Flee(knockFrom);
        }

        bool carjacked;

        /// <summary>Le acaban de sacar a tirones de su coche (<see cref="VehicleEntry"/>): cae junto al coche y se levanta.</summary>
        public bool Carjacked => carjacked;

        /// <summary>
        /// El jugador (<paramref name="by"/>) le saca a tirones del asiento de <paramref name="car"/> y le tira al suelo con
        /// <paramref name="velocity"/>. Sin daño. Al levantarse se encara con él o huye y llama a la policía (GetUp).
        /// </summary>
        public void PullFromCar(VehicleController car, Vector3 velocity, GameObject by)
        {
            if (Current == State.Dead) return;
            FindPlayer();
            knockSource = by;
            knockFrom = car ? car.transform.position : transform.position;
            lastHitByPlayer = by && player && by.transform == player;
            if (Role == NpcRole.Gang && lastHitByPlayer) Grudge = true;
            carjacked = true;
            ActionClip = null;
            IgnoreCar(car);
            StartKnock(velocity, 0f, dive: false);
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
        public (string id, int rounds) Disarm(GameObject by) => Disarm(by, out _);

        /// <summary>Como el otro, y en <paramref name="weapon"/> el arma con sus piezas.</summary>
        public (string id, int rounds) Disarm(GameObject by, out ItemStack weapon)
        {
            weapon = WeaponStack;
            if (!Armed || WeaponId == null) return (null, 0);
            var id = WeaponId;
            int left = rounds;
            Armed = false;
            WeaponId = null;
            WeaponMods = null;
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

        /// <summary>
        /// Lo mira cada vez que piensa (2026-12-02, rehecho: antes se tiraban con el coche a 40 m). Para cada coche que
        /// viene: cuándo pasa, a qué distancia y si hay algo sólido en medio; la decisión (<see cref="NpcMath.Evade"/>)
        /// depende de eso, de sus reflejos y su carácter, y de lo que tarda en reaccionar (cada uno, distinto). True si
        /// está apartándose (no piensa en otra cosa).
        /// </summary>
        bool DodgeCars(float now)
        {
            if (Current == State.Evade) return EvadeTick(now);
            if (reactionTime < 0f) reactionTime = Random.Range(0.12f, 0.4f); // cada uno reacciona a su ritmo
            if (now < nextDodgeCheck || IsClerk || !agent.enabled) return false;
            if (Current is State.Dead or State.Knocked or State.Downed or State.Surrender or State.HeldUp) return false;
            nextDodgeCheck = now + 0.1f;
            var me = transform.position;
            foreach (var car in VehicleController.All)
            {
                if (!car) continue;
                var cp = car.transform.position;
                var flat = new Vector3(cp.x - me.x, 0f, cp.z - me.z);
                if (flat.sqrMagnitude > NpcMath.EvadeMaxDistance * NpcMath.EvadeMaxDistance) continue;
                var v = car.Velocity;
                NpcMath.CarApproach(me, cp, v, out float t, out float miss, out var away);
                float speed = new Vector3(v.x, 0f, v.z).magnitude;
                var reaction = NpcMath.Evade(t, miss, flat.magnitude, speed, reactionTime, Composure, Random.value);
                if (reaction == EvadeReaction.None) continue;
                // Algo sólido en medio (una pared, un pilar, un muro): el coche no le va a llegar.
                if (Physics.Linecast(cp + Vector3.up * 0.8f, me + Vector3.up * 0.8f, out var block, EvadeBlockMask, QueryTriggerInteraction.Ignore)
                    && !block.collider.transform.IsChildOf(car.transform) && !block.collider.transform.IsChildOf(transform)) continue;
                // Una decisión por coche y pasada; solo se cambia a tirarse si se le echa encima.
                if (dodgeRolledFor == car && now - dodgeRolledAt < 2f && !(reaction == EvadeReaction.Dive && lastEvade != EvadeReaction.Dive)) continue;
                dodgeRolledFor = car;
                dodgeRolledAt = now;
                lastEvade = reaction;
                if (reaction == EvadeReaction.Dive)
                {
                    Dive(car, away, now);
                    return true;
                }
                StartEvade(car, reaction, away, now);
                return true;
            }
            return false;
        }

        VehicleController dodgeRolledFor, evadeCar;
        float dodgeRolledAt, reactionTime = -1f;
        EvadeReaction lastEvade;
        static readonly int EvadeBlockMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc) | (1 << GameLayers.Vehicle));

        /// <summary>Reflejos y sangre fría (0–1): la destreza, menos si es nervioso o cobarde, y peor de noche o sentado.</summary>
        float Composure
        {
            get
            {
                float daylight = WeatherSystem.Instance ? WeatherSystem.Instance.LastLook.Daylight : 1f;
                float c = skill * Mathf.Lerp(0.75f, 1f, daylight);
                if (Personality is NpcPersonality.Nervous or NpcPersonality.Coward) c -= 0.2f;
                if (Current == State.AtSpot && Activity == NpcActivity.Sit) c -= 0.25f;
                return Mathf.Clamp01(c);
            }
        }

        void StartEvade(VehicleController car, EvadeReaction reaction, Vector3 away, float now)
        {
            evadeCar = car;
            if (reaction == EvadeReaction.Freeze)
            {
                // Helado: se encoge donde está (si el coche no frena, le pilla).
                ReleaseSpot();
                Current = State.Evade;
                stateUntil = now + 1.2f;
                if (agent.enabled) agent.ResetPath();
                return;
            }
            float dist = reaction switch { EvadeReaction.StepAside => 2.2f, EvadeReaction.RunAside => 3.8f, _ => 1.6f };
            float speed = reaction switch { EvadeReaction.StepAside => walkSpeed * 1.4f, EvadeReaction.RunAside => runSpeed, _ => walkSpeed };
            // Hacia el lado contrario a la línea del coche; si por ahí no hay sitio, hacia atrás (contra el coche, no).
            var back = -new Vector3(car.Velocity.x, 0f, car.Velocity.z).normalized;
            Vector3? goal = null;
            foreach (var dir in new[] { away, (away + back * 0.6f).normalized, (away - back * 0.6f).normalized })
                if (NavMesh.SamplePosition(transform.position + dir * dist, out var hit, 1f, NavMesh.AllAreas)
                    && !NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas))
                {
                    goal = hit.position;
                    break;
                }
            if (!goal.HasValue) return;
            ReleaseSpot();
            Current = State.Evade;
            stateUntil = now + 1.8f;
            agent.speed = speed;
            agent.updateRotation = reaction != EvadeReaction.BackOff;
            SetDestination(goal.Value);
            // Arranca ya (el agente acelera despacio y un paso al lado tiene que ser inmediato).
            var push = goal.Value - transform.position;
            push.y = 0f;
            if (push.sqrMagnitude > 0.01f) agent.velocity = push.normalized * speed * 0.8f;
        }

        /// <summary>En Update: al echarse atrás, sin perder de vista el coche.</summary>
        void EvadeFace()
        {
            if (evadeCar && lastEvade == EvadeReaction.BackOff) FaceWhileMoving(evadeCar.transform.position, 540f);
        }

        /// <summary>Apartándose: hasta que llega o pasa el coche; luego sigue con lo suyo (o se queda mirando).</summary>
        bool EvadeTick(float now)
        {
            if (now < stateUntil && !(Arrived() && lastEvade != EvadeReaction.Freeze && now > stateUntil - 1.2f)) return true;
            if (agent.enabled) agent.updateRotation = true;
            evadeCar = null;
            // Se ha llevado un buen susto: los civiles se van; los demás vuelven a lo suyo.
            if (Role == NpcRole.Civilian && lastEvade is EvadeReaction.RunAside or EvadeReaction.Freeze && Random.value < 0.4f) Leave();
            else GoIdle();
            return false;
        }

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
