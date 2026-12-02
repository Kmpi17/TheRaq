using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// La parte de <see cref="NpcBrain"/> que tiene que ver con la policía (docs/npcs/policia.md):
    /// <list type="bullet">
    /// <item>Policías (<see cref="NpcRole.Police"/>): buscan donde te vieron por última vez; si te ven, te dan el alto
    /// apuntándote (<see cref="NpcBrain.State.Order"/>) y, si te quedas quieto, te detienen; si huyes, te persiguen a pie
    /// (<see cref="NpcBrain.State.Chase"/>) y te reducen si te alcanzan; si disparan a matar (<see cref="PoliceMath.Lethal"/>),
    /// pelean como cualquier armado. Responden a los tiroteos entre bandas. Cachean las esquinas.</item>
    /// <item>Civiles testigos: según el barrio, sacan el móvil y llaman al 911 unos segundos después (<see cref="Witness"/>).</item>
    /// <item>Pandilleros: con la policía cerca dejan la esquina (algunos se deshacen del arma) o, si los cachean, se
    /// quedan quietos con las manos en la cabeza.</item>
    /// </list>
    /// </summary>
    public sealed partial class NpcBrain
    {
        // ---------- Testigos ----------

        float callAt, witnessRolled = -10f;
        Crime callCrime;
        Health callVictim;
        Vector3 callWhere;
        bool lastHitByPlayer;

        /// <summary>Está llamando a la policía (para el animador: el móvil en la oreja).</summary>
        public bool Calling => callAt > 0f && Current != State.Dead;
        public bool IsPolice => Role == NpcRole.Police;

        /// <summary>
        /// Un civil ve un delito del jugador: según el barrio (<see cref="PoliceMath.CallChance"/>) llama al 911 unos
        /// segundos después. Si muere antes, no llega el aviso; si la víctima ha muerto cuando llama, es un asesinato.
        /// </summary>
        public void Witness(Crime crime, Vector3 where, Health victim)
        {
            if (Role != NpcRole.Civilian || Dead || callAt > 0f || !WantedSystem.Instance) return;
            if (Time.time - witnessRolled < 4f) return; // una tirada por suceso, aunque se oiga varias veces
            witnessRolled = Time.time;
            if (Random.value >= PoliceMath.CallChance(FactionCatalog.TerritoryAt(transform.position))) return;
            callAt = Time.time + PoliceMath.CallSeconds(Random.value);
            callCrime = crime;
            callWhere = where;
            callVictim = victim;
        }

        void TickCall(float now)
        {
            if (callAt <= 0f || now < callAt) return;
            callAt = 0f;
            var crime = callCrime != Crime.CarTheft && callVictim && callVictim.IsDead ? Crime.Murder : callCrime;
            WantedSystem.Instance?.Report(crime, callWhere, ReportSource.Witness);
        }

        /// <summary>Ve este punto (sin contar a los personajes ni al jugador).</summary>
        public bool Sees(Vector3 point) => CanSee(point);

        // ---------- Pandilleros ante la policía ----------

        float friskedUntil;

        /// <summary>Con un policía cerca y a la vista: si está cacheando, se deja; si no, se va (y a veces tira el arma).</summary>
        bool DisperseFromPolice()
        {
            if (Raider || Grudge || Current == State.Leave) return false;
            if (Current == State.Cower) return Time.time < friskedUntil;
            foreach (var cop in WantedSystem.Officers)
            {
                if (!cop || cop.Dead) continue;
                float d = Vector3.Distance(cop.transform.position, transform.position);
                if (d > 18f || !CanSee(cop.transform.position + Vector3.up * 1.4f)) continue;
                if (cop.frisking && Vector3.Distance(cop.friskPoint, transform.position) < 9f)
                {
                    // Cacheo: quieto, manos en la cabeza.
                    ReleaseSpot();
                    Current = State.Cower;
                    friskedUntil = cop.friskUntil + 1f;
                    stateUntil = friskedUntil;
                    if (agent.enabled) agent.ResetPath();
                    return true;
                }
                if (Armed && Random.value < 0.3f) Armed = false; // se deshace del arma antes de que le paren
                Leave();
                return true;
            }
            return false;
        }

        // ---------- Policías ----------

        PoliceCar car;
        float stillFor, orderSince, nextSearchPick, lastSample;
        Vector3 lastPlayerSample;
        float playerSpeed;
        bool frisking, friskedPlayer;
        Vector3 friskPoint;
        float friskUntil;

        public PoliceCar Car => car;
        public bool Frisking => frisking;

        /// <summary>Lo llama <see cref="NpcPopulation.SpawnPolice"/>: sale de su coche.</summary>
        public void InitPolice(PoliceCar fromCar)
        {
            car = fromCar;
            agent.speed = 3.2f;
            Current = State.Respond;
            WantedSystem.Register(this);
        }

        /// <summary>Cacheo de una esquina: va al grupo y los registra durante <paramref name="seconds"/>.</summary>
        float friskSeconds;
        bool friskArrived;

        public void StartFrisk(Vector3 point, float seconds)
        {
            frisking = true;
            friskedPlayer = false;
            friskPoint = point;
            friskSeconds = seconds;
            friskUntil = Time.time + seconds + 60f; // el tiempo cuenta desde que llega al grupo (tope si no llega)
            friskArrived = false;
            agent.speed = walkSpeed * 1.1f;
            SetDestination(point);
        }

        void PoliceThink(float now)
        {
            var w = WantedSystem.Instance;
            if (!w) return;
            SamplePlayerSpeed(now);
            if (NpcAlerts.Heard(transform.position, 0.5f, gameObject, out var alert)) PoliceHear(alert, w);

            float daylight = WeatherSystem.Instance ? WeatherSystem.Instance.LastLook.Daylight : 1f;
            bool sees = SeesPlayer(daylight, out float dist);
            int level = w.Level;

            // Apuntar a un policía es atacarle.
            if (sees && level > 0 && playerCombat && playerCombat.IsAiming && dist < 30f
                && Vector3.Angle(player.forward, transform.position - player.position) < 20f)
            {
                w.Report(Crime.AttackPolice, player.position, ReportSource.Police);
                level = w.Level;
            }

            if (Current == State.Combat)
            {
                bool atPlayer = Target && Target == playerHealth;
                if (atPlayer && !PoliceMath.Lethal(level, PlayerWeaponOut()))
                {
                    Target = null; // vuelve a dar el alto
                    Current = State.Respond;
                }
                else
                {
                    if (atPlayer && sees) w.Spotted(player.position);
                    CombatThink(now);
                    if (Current == State.Idle) Current = State.Respond;
                    return;
                }
            }

            if (Current == State.Leave)
            {
                if (level > 0 && !frisking) Current = State.Respond; // vuelve a haber búsqueda
                else
                {
                    if (car && car.isActiveAndEnabled && Vector3.Distance(transform.position, car.transform.position) < 3.5f) car.Board(this);
                    else if (Arrived()) PoliceLeave();
                    return;
                }
            }

            if (frisking && level == 0)
            {
                FriskThink(now, sees, dist, w);
                return;
            }
            frisking = false;
            if (level == 0)
            {
                PoliceLeave();
                return;
            }

            // En el coche y alejándose: de vuelta a la patrulla para seguirle.
            if (!PlayerOnFoot() && dist > 25f && car && car.isActiveAndEnabled && !car.Leaving)
            {
                Current = State.Leave;
                agent.speed = RunSpeedPolice;
                SetDestination(car.transform.position);
                return;
            }

            if (sees)
            {
                w.Spotted(player.position);
                lastSeenTime = now;
                lastSeenPos = player.position;
                if (PoliceMath.Lethal(level, PlayerWeaponOut()))
                {
                    Engage(playerHealth);
                    return;
                }
                if (!PlayerOnFoot())
                {
                    // Coche parado y un policía al lado: se acabó.
                    var v = player.GetComponentInParent<VehicleController>();
                    float carSpeed = v ? Mathf.Abs(v.ForwardSpeed) : 0f;
                    stillFor = dist < 5f && carSpeed < 1f ? stillFor + ThinkInterval : 0f;
                    if (stillFor >= PoliceMath.SurrenderSeconds) { w.Arrest(); return; }
                    Chase();
                    return;
                }
                if (Current == State.Order && dist <= PoliceMath.OrderDistance + 3f)
                {
                    if (agent.enabled) agent.ResetPath();
                    Target = playerHealth;
                    w.Ordering(this);
                    stillFor = playerSpeed < 0.5f && !PlayerWeaponOut() ? stillFor + ThinkInterval : 0f;
                    if (stillFor >= PoliceMath.SurrenderSeconds) { w.Arrest(); return; }
                    if (playerSpeed > PoliceMath.FleeSpeed && now - orderSince > 0.8f)
                    {
                        w.Report(Crime.Fleeing, player.position, ReportSource.Police);
                        Chase();
                    }
                    return;
                }
                if (dist <= PoliceMath.OrderDistance && !(Current == State.Chase && playerSpeed > PoliceMath.FleeSpeed))
                {
                    Order(now);
                    return;
                }
                Chase();
                if (dist <= PoliceMath.TackleDistance) w.Arrest(); // te alcanza: te reduce
                return;
            }

            // No le ve: primero a donde le vio; luego a buscar por la zona.
            stillFor = 0f;
            if (Current is State.Order or State.Chase && now - lastSeenTime < 4f)
            {
                agent.speed = RunSpeedPolice;
                SetDestination(lastSeenPos);
                return;
            }
            Current = State.Respond;
            Target = null;
            if (now >= nextSearchPick || Arrived())
            {
                nextSearchPick = now + Random.Range(6f, 10f);
                var center = w.LastKnown;
                bool near = Vector3.Distance(transform.position, center) < 12f;
                var o = Random.insideUnitCircle * (near ? Mathf.Clamp(w.SearchRadiusNow * 0.5f, 18f, 35f) : 4f); // la zona crece con el tiempo
                agent.speed = near ? walkSpeed * 1.3f : 3.4f;
                if (NavMesh.SamplePosition(center + new Vector3(o.x, 0f, o.y), out var hit, 8f, NavMesh.AllAreas)) SetDestination(hit.position);
            }
            if (pistolModel) pistolModel.SetActive(level >= 2);
        }

        const float RunSpeedPolice = PoliceMath.RunSpeed;

        void Order(float now)
        {
            Current = State.Order;
            orderSince = now;
            stillFor = 0f;
            Target = playerHealth;
            lastSeenTime = now;
            if (agent.enabled) agent.ResetPath();
            if (pistolModel) pistolModel.SetActive(true);
            WantedSystem.Instance.Ordering(this);
        }

        void Chase()
        {
            if (Current != State.Chase) Current = State.Chase;
            Target = null;
            agent.speed = RunSpeedPolice;
            if (player) SetDestination(player.position);
            if (pistolModel) pistolModel.SetActive(true);
        }

        void PoliceLeave()
        {
            Current = State.Leave;
            Target = null;
            frisking = false;
            if (pistolModel) pistolModel.SetActive(false);
            if (agent.enabled) agent.speed = walkSpeed * 1.2f;
            if (car && car.isActiveAndEnabled) SetDestination(car.transform.position);
            else Leave();
        }

        void FriskThink(float now, bool sees, float dist, WantedSystem w)
        {
            if (now > friskUntil)
            {
                PoliceLeave();
                return;
            }
            // El jugador está en medio: también le cachean.
            if (sees && PlayerOnFoot() && !friskedPlayer && dist < 7f)
            {
                if (Current != State.Order) Order(now);
                lastSeenTime = now;
                if (agent.enabled) agent.ResetPath();
                w.Ordering(this, frisk: true);
                stillFor = playerSpeed < 0.5f ? stillFor + ThinkInterval : 0f;
                if (playerSpeed > PoliceMath.FleeSpeed && now - orderSince > 0.8f)
                {
                    w.Report(Crime.Fleeing, player.position, ReportSource.Police);
                    return;
                }
                if (stillFor >= PoliceMath.SurrenderSeconds)
                {
                    friskedPlayer = true;
                    var inv = player.GetComponent<PlayerInventory>();
                    bool gun = false;
                    if (inv)
                        foreach (var def in ItemCatalog.All)
                            if (def.Kind == ItemKind.Weapon && inv.Items.Count(def.Id) > 0) gun = true;
                    if (gun) w.Report(Crime.CarryingGun, player.position, ReportSource.Police);
                    else w.Toast("Te han cacheado: no llevas nada. Puedes irte");
                    Current = State.Respond;
                    Target = null;
                    if (pistolModel) pistolModel.SetActive(false);
                }
                return;
            }
            if (Current == State.Order)
            {
                Current = State.Respond;
                Target = null;
                if (pistolModel) pistolModel.SetActive(false);
            }
            if (Vector3.Distance(transform.position, friskPoint) > 3f) SetDestination(friskPoint);
            else
            {
                if (!friskArrived)
                {
                    friskArrived = true;
                    friskUntil = now + friskSeconds;
                }
                if (agent.enabled) agent.ResetPath();
                Face(friskPoint + transform.forward, 180f);
            }
        }

        void PoliceHear(NpcAlert a, WantedSystem w)
        {
            if (!a.Source) return;
            bool gun = a.Radius >= 40f;
            if (player && a.Source.transform == player)
            {
                var targetBrain = a.Target ? a.Target.GetComponentInParent<NpcBrain>() : null;
                var crime = targetBrain && targetBrain.IsPolice ? Crime.AttackPolice : gun ? Crime.ShotsFired : Crime.Assault;
                w.Report(crime, a.Position, ReportSource.Police);
                return;
            }
            // Tiroteo entre bandas: si no van detrás del jugador (o está lejos), a por el que dispara.
            if (!gun || Current == State.Combat) return;
            var shooter = a.Source.GetComponentInParent<NpcBrain>();
            if (!shooter || shooter.IsPolice || shooter.Role != NpcRole.Gang) return;
            if (w.Level > 0 && player && Vector3.Distance(player.position, transform.position) < 45f) return;
            Engage(shooter.Health);
        }

        bool SeesPlayer(float daylight, out float dist)
        {
            dist = float.MaxValue;
            if (!player || !playerHealth || playerHealth.IsDead) return false;
            dist = Vector3.Distance(transform.position, player.position);
            if (dist > PoliceMath.SightRange(daylight)) return false;
            if (PlayerOnFoot()) return CanSee(player.position + Vector3.up * 1.3f);
            // En el coche: vale ver el coche.
            var v = player.GetComponentInParent<VehicleController>();
            var eye = transform.position + Vector3.up * 1.6f;
            var target = player.position + Vector3.up * 1.2f;
            if (!Physics.Linecast(eye, target, out var hit, SeeMask, QueryTriggerInteraction.Ignore)) return true;
            return v && hit.collider.transform.IsChildOf(v.transform);
        }

        bool PlayerWeaponOut() => playerCombat && playerCombat.WeaponRaised;

        void SamplePlayerSpeed(float now)
        {
            if (!player) return;
            float dt = now - lastSample;
            if (dt <= 0.05f) return;
            var d = player.position - lastPlayerSample;
            d.y = 0f;
            playerSpeed = lastSample > 0f ? d.magnitude / dt : 0f;
            if (playerSpeed > 40f) playerSpeed = 0f; // un teletransporte
            lastPlayerSample = player.position;
            lastSample = now;
        }
    }
}
