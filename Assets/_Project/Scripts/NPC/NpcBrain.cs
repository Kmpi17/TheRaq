using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// Cabeza de un NPC (civil o pandillero). Piensa cada 0.2 s y anda con un NavMeshAgent. Reglas (NPCS.md):
    /// <list type="bullet">
    /// <item>Vida normal: elige un sitio (<see cref="NpcSpot"/>) por puntuación (<see cref="NpcMath.SpotScore"/>): su
    /// esquina habitual, un banco, una tienda abierta, algo a cubierto si llueve; va, se queda un rato y cambia.</item>
    /// <item>Civiles: huyen de los disparos y de quien les apunta, se agachan un rato y se van.</item>
    /// <item>Enemigos (Dunmore, Larkin): si ven al jugador en su territorio, sospechan; primero miran, luego le encaran
    /// y al final sacan el arma (<see cref="NpcMath.SuspicionRate"/>). Fuera de su barrio solo atacan en incursiones o
    /// si les provocas.</item>
    /// <item>Aliados: no te atacan (salvo que les dispares: entonces te guardan rencor) y defienden su zona: disparan a
    /// los enemigos que entren en su territorio o que estén peleando cerca.</item>
    /// <item>Incursión (<see cref="Raider"/>): van armados hacia un punto del bloque y atacan a lo que encuentren del
    /// otro bando; luego se van.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed partial class NpcBrain : MonoBehaviour
    {
        public enum State { Idle, Walking, AtSpot, Flee, Cower, Stare, Confront, Combat, Raid, Leave, Dead, Respond, Order, Chase, Downed, Surrender, Knocked, HeldUp,
            /// <summary>Se aparta andando hacia atrás sin dejar de mirar (le apuntan, NpcBrain.Threat.cs).</summary>
            BackOff,
            /// <summary>Va a mirar un ruido o la última posición conocida (trap houses, NpcBrain.TrapHouse.cs).</summary>
            Investigate,
            /// <summary>Alerta en su puesto, con el arma fuera, sin moverse (trap houses).</summary>
            Hold,
            /// <summary>Se aparta de un coche que viene (NpcBrain.Vehicles.cs).</summary>
            Evade }

        [SerializeField] Transform muzzle;
        [SerializeField] GameObject pistolModel;
        [SerializeField] float walkSpeed = 1.35f, runSpeed = 4.6f;
        // El daño, el cargador y la cadencia los pone su arma (WeaponId, ItemCatalog); la zona la decide Health.
        [SerializeField] int magazine = 12;

        public Faction Faction { get; private set; }
        public NpcRole Role { get; private set; }
        public bool Armed { get; private set; }
        public bool Raider { get; private set; }
        public State Current { get; private set; } = State.Idle;
        public float Suspicion { get; private set; }
        public Health Target { get; private set; }
        public float DeadSince { get; private set; }
        public bool Dead => Current == State.Dead;
        /// <summary>Le guarda rencor al jugador (le ha disparado a él o a alguien de su bando).</summary>
        public bool Grudge { get; private set; }

        // Para el animador.
        public bool Aiming { get; private set; }
        public float AimPitch { get; private set; }
        public float PunchExtend { get; private set; }
        /// <summary>Por dónde va el puñetazo (0–1) y cuántos lleva, para el clip de boxeo (NpcAnimator).</summary>
        public float PunchProgress => Mathf.Clamp01((Time.time - punchStart) / NpcPunchSeconds);
        public bool Punching => Time.time - punchStart < NpcPunchSeconds;
        public int PunchCount { get; private set; }
        const float NpcPunchSeconds = 0.35f;
        public bool PistolOut => Armed && pistolModel && pistolModel.activeSelf;
        public NpcActivity Activity => spot ? spot.Activity : trapQueue ? NpcActivity.Wait : NpcActivity.Hangout;
        public bool AtSpot => Current == State.AtSpot;
        public bool Cowering => Current == State.Cower;
        public Vector3 Velocity => agent && agent.enabled ? agent.velocity : Vector3.zero;
        public Vector3 LookAt { get; private set; }
        public bool Looking { get; private set; }

        public NpcPopulation Owner { get; set; }
        public Health Health => health;

        NavMeshAgent agent;
        Health health;
        NpcSpot spot;
        Vector3 slot, raidGoal, lastSeenPos;
        float stateUntil, nextThink, lastSeenTime, nextShot, reloadUntil, punchStart = -10f, nextPunch, confrontSaid, walkingSince;
        int rounds, burst;
        float skill;
        AudioSource audioSource;
        Light flash;
        float flashUntil;
        static AudioClip shotClip, punchClip;
        static readonly List<NpcBrain> scratch = new();

        // El jugador (se busca una vez).
        static Transform player;
        static Health playerHealth;
        static PlayerCombat playerCombat;

        const float ThinkInterval = 0.2f;
        static readonly int SeeMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc));

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            // Cada uno anda a su paso (2026-11-30): todos son clones de la plantilla y andaban igual de deprisa.
            walkSpeed *= Random.Range(0.85f, 1.15f);
            runSpeed *= Random.Range(0.93f, 1.07f);
            AwakeFight();
            if (!GetComponent<StealthTakedown>()) gameObject.AddComponent<StealthTakedown>(); // F por la espalda
            if (!GetComponent<CrewRecruit>()) gameObject.AddComponent<CrewRecruit>();         // F a uno de tu bloque: a tu crew
            if (!GetComponent<MugTarget>()) gameObject.AddComponent<MugTarget>();             // F de frente: atracarle
            if (health)
            {
                health.Damaged += OnDamaged;
                health.Died += Die;
            }
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 4f;
            audioSource.maxDistance = 90f;
            shotClip ??= ProceduralSfx.Gunshot();
            punchClip ??= ProceduralSfx.Punch();
            if (muzzle)
            {
                flash = new GameObject("FogonazoLuz").AddComponent<Light>();
                flash.transform.SetParent(muzzle, false);
                flash.type = LightType.Point;
                flash.color = new Color(1f, 0.75f, 0.4f);
                flash.range = 6f;
                flash.intensity = 4f;
                flash.enabled = false;
            }
        }

        void OnDestroy()
        {
            if (health)
            {
                health.Damaged -= OnDamaged;
                health.Died -= Die;
            }
            ReleaseSpot();
        }

        /// <summary>Lo llama la población al sacarlo.</summary>
        public void Init(Faction faction, NpcRole role, bool armed, bool raider = false, Vector3 raidGoal = default)
        {
            Faction = faction;
            Role = role;
            Armed = armed && role != NpcRole.Civilian;
            Raider = raider;
            this.raidGoal = raidGoal;
            skill = Random.Range(0f, 1f);
            Personality = PersonalityMath.Roll(role, raider, Random.value); // NpcBrain.Threat.cs
            ClearThreat();
            carjacked = false;
            InitFight();
            nextThink = Time.time + Random.Range(0f, ThinkInterval);
            agent.speed = Role == NpcRole.Gang ? walkSpeed * 0.9f : walkSpeed * Random.Range(0.9f, 1.15f);
            if (pistolModel) pistolModel.SetActive(false);
            if (raider)
            {
                Current = State.Raid;
                agent.speed = 3.2f;
                SetDestination(raidGoal);
                if (pistolModel) pistolModel.SetActive(HasHeldWeapon);
            }
        }

        public bool HostileToPlayer => Role == NpcRole.Gang && (Grudge || NpcMemory.Remembers(Faction) || FactionCatalog.Hostile(Faction, FactionCatalog.PlayerFaction));

        static void FindPlayer()
        {
            if (player) return;
            var go = GameObject.FindWithTag("Player");
            if (!go) return;
            player = go.transform;
            playerHealth = go.GetComponent<Health>();
            playerCombat = go.GetComponent<PlayerCombat>();
        }

        /// <summary>Para los tests: olvida el jugador guardado.</summary>
        public static void ResetPlayerCache() => player = null;

        // ---------- Bucle ----------

        void Update()
        {
            if (Current == State.Dead) return;
            float now = Time.time;
            if (Current == State.Knocked)
            {
                KnockTick(now, Time.deltaTime);
                return;
            }
            if (now >= nextThink)
            {
                nextThink = now + ThinkInterval;
                Think(now);
            }
            if (Current is State.Combat or State.Order or State.Downed) CombatTick(now);
            else
            {
                Aiming = false;
                if (agent.enabled) agent.updateRotation = true;
                if (IsClerk) ClerkFace();
                else if (Current == State.BackOff && player) FaceWhileMoving(player.position, 360f);
                else if (Current == State.Evade) EvadeFace(); // NpcBrain.Vehicles.cs
                else if (Current is State.Stare or State.Confront or State.HeldUp && player) Face(player.position, 360f);
                else if (Current is State.Hold or State.Investigate) HouseFace(); // NpcBrain.TrapHouse.cs
                else if (Current == State.AtSpot && trapQueue) CustomerFace(); // NpcBrain.TrapCustomer.cs
                else if (Current == State.AtSpot && spot) Face(transform.position + (AtWorkStop ? WorkStop.forward : spot.FacingFrom(slot)), 180f);
            }
            PunchExtend = Mathf.Sin(Mathf.Clamp01((now - punchStart) / 0.35f) * Mathf.PI);
            if (flash) flash.enabled = now < flashUntil;
        }

        void Think(float now)
        {
            FindPlayer();
            TickCall(now);
            if (IsClerk)
            {
                ClerkThink(now);
                return;
            }
            if (Current == State.HeldUp)
            {
                MugThink(now); // NpcBrain.Mugging.cs: atracado, con las manos arriba
                return;
            }
            if (DodgeCars(now)) return; // NpcBrain.Vehicles.cs
            SquadThink(now);            // NpcBrain.Squad.cs: llamadas de los suyos, cadáveres, memoria
            FightPerception(now);
            if (Current == State.Downed)
            {
                DownedThink(now);
                return;
            }
            if (Current == State.Surrender)
            {
                SurrenderThink(now);
                return;
            }
            if (Role == NpcRole.Police)
            {
                PoliceThink(now);
                return;
            }
            if (ThreatPerception(now)) return; // NpcBrain.Threat.cs: le apuntan
            if (StreetThink(now)) return; // NpcBrain.Street.cs: cliente de una esquina o de la crew
            if (CustomerThink(now)) return; // NpcBrain.TrapCustomer.cs: cliente de la ventanilla de un piso trap
            if (HouseThink(now)) return;  // NpcBrain.TrapHouse.cs: la gente de una trap house, en su puesto
            if (NpcAlerts.Heard(transform.position, 0.5f, gameObject, out var alert)) React(alert);
            if (Role == NpcRole.Gang) GangPerception(now);
            if (CrossingWait(now)) // NpcBrain.Crossing.cs: en el bordillo, esperando al verde
            {
                ResetProgress();
                return;
            }
            Watchdog(now);

            switch (Current)
            {
                case State.Idle:
                    ChooseSomething();
                    break;
                case State.Walking:
                    if (Arrived())
                    {
                        Current = State.AtSpot;
                        stateUntil = now + StayTime();
                        agent.ResetPath();
                    }
                    else if (now - walkingSince > 60f) GoIdle();
                    break;
                case State.AtSpot:
                    // Se le ha cerrado algo encima (la persiana de la tienda): se va. Sentado, el banco ya cuenta.
                    bool squeezed = spot && spot.Activity != NpcActivity.Sit && Blocked(transform.position);
                    if (now > stateUntil || (spot && !spot.Open) || squeezed)
                    {
                        ReleaseSpot();
                        if (Role == NpcRole.Civilian && Random.value < 0.35f) Leave();
                        else GoIdle();
                    }
                    break;
                case State.Flee:
                    if (Arrived() || now > stateUntil)
                    {
                        Current = State.Cower;
                        agent.ResetPath();
                        stateUntil = now + Random.Range(4f, 9f);
                    }
                    break;
                case State.Cower:
                    if (now > stateUntil)
                    {
                        if (Role == NpcRole.Civilian) Leave();
                        else GoIdle();
                    }
                    break;
                case State.Combat:
                    CombatThink(now);
                    break;
                case State.Raid:
                    if (Arrived())
                    {
                        if (stateUntil <= 0f) stateUntil = now + 25f;
                        else if (now > stateUntil) Leave();
                    }
                    break;
                case State.Leave:
                    if (Arrived() && now > stateUntil) Leave();
                    break;
            }
        }

        // ---------- Percepción ----------

        void React(NpcAlert a)
        {
            if (Current is State.Dead or State.Downed or State.Surrender) return;
            if (Role == NpcRole.Civilian)
            {
                // Lo ha hecho el jugador: quizá llama a la policía (según el barrio; ver PoliceMath.CallChance).
                if (a.Source && player && a.Source.transform == player)
                    Witness(a.Gunshot ? Crime.ShotsFired : Crime.Assault, a.Position, a.Target ? a.Target.GetComponentInParent<Health>() : null);
                if (Current != State.Flee && Current != State.Cower) Flee(a.Position);
                return;
            }
            var sourceFaction = FactionOf(a.Source, out bool sourceIsPlayer);
            var targetBrain = a.Target ? a.Target.GetComponentInParent<NpcBrain>() : null;
            bool targetIsPlayer = a.Target && player && a.Target.transform == player;

            // Le han disparado a alguien de mi bando el jugador: rencor.
            if (sourceIsPlayer && targetBrain && targetBrain != this && FactionCatalog.Relation(Faction, targetBrain.Faction) == FactionRelation.Ally
                && (transform.position - a.Position).sqrMagnitude < 35f * 35f)
                Grudge = true;

            bool sourceHostile = sourceIsPlayer ? HostileToPlayer : FactionCatalog.Hostile(Faction, sourceFaction);
            if (sourceHostile)
            {
                if (Armed) Engage(a.Source ? a.Source.GetComponentInParent<Health>() : null);
                else if (Current != State.Combat && Random.value < 0.5f) Flee(a.Position);
                return;
            }
            // Un aliado (o el jugador, si no hay rencor) pelea con alguien: le ayudo si es enemigo mío y está cerca.
            if (Armed && Current != State.Combat && (transform.position - a.Position).sqrMagnitude < 35f * 35f)
            {
                if (targetBrain && targetBrain.Role == NpcRole.Gang && FactionCatalog.Hostile(Faction, targetBrain.Faction)) Engage(targetBrain.Health);
                else if (targetIsPlayer && sourceFaction != Faction.None && FactionCatalog.Hostile(FactionCatalog.PlayerFaction, sourceFaction) && !HostileToPlayer)
                    Engage(a.Source ? a.Source.GetComponentInParent<Health>() : null);
            }
        }

        Faction FactionOf(GameObject go, out bool isPlayer)
        {
            isPlayer = go && player && go.transform == player;
            if (isPlayer) return FactionCatalog.PlayerFaction;
            var b = go ? go.GetComponentInParent<NpcBrain>() : null;
            return b ? (b.Role == NpcRole.Gang ? b.Faction : Faction.None) : Faction.None;
        }

        void GangPerception(float now)
        {
            if (Current is State.Combat or State.Flee or State.Dead or State.Downed or State.Surrender) return;
            if (DisperseFromPolice()) return;
            float daylight = WeatherSystem.Instance ? WeatherSystem.Instance.LastLook.Daylight : 1f;

            // El jugador.
            bool sawPlayer = false;
            if (player && playerHealth && !playerHealth.IsDead && HostileToPlayer && PlayerOnFoot())
            {
                float dist = Vector3.Distance(transform.position, player.position);
                if (dist < NpcMath.SightRange(daylight) && CanSee(player.position + Vector3.up * 1.3f))
                {
                    sawPlayer = true;
                    if (Raider || (Grudge && CanFightPlayer(true))) { Engage(playerHealth); return; }
                    bool inOurBlock = FactionCatalog.TerritoryAt(player.position) == Faction || (dist < 12f && FactionCatalog.TerritoryAt(transform.position) == Faction);
                    if (inOurBlock || Grudge) Suspicion += NpcMath.SuspicionRate(dist, daylight) * PersonalityMath.SuspicionFactor(Personality) * ThinkInterval;
                    else sawPlayer = false;
                }
            }
            if (!sawPlayer) Suspicion = Mathf.Max(0f, Suspicion - 0.35f * ThinkInterval);

            if (Suspicion >= NpcMath.AttackAt)
            {
                // Sin pistola, solo los que buscan pelea van a por ti (petición del usuario, 2026-12-02: los desarmados no
                // atacan solos); los demás se quedan en el aviso.
                if (CanFightPlayer(Grudge)) { Engage(playerHealth); return; }
                Suspicion = NpcMath.AttackAt - 0.05f;
            }
            if (Suspicion >= NpcMath.ConfrontAt)
            {
                if (Current != State.Confront)
                {
                    ReleaseSpot();
                    Current = State.Confront;
                    agent.speed = walkSpeed * 1.1f;
                    if (now - confrontSaid > 30f && Owner)
                    {
                        confrontSaid = now;
                        Owner.Toast($"Los de {FactionCatalog.Name(Faction)} te han reconocido: «tú no eres de aquí»");
                    }
                }
                // Los que aguantan su sitio (defensivos, cobardes) no se acercan: te miran desde donde están.
                if (player && !PersonalityMath.HoldsGround(Personality) && Vector3.Distance(transform.position, player.position) > 6f) SetDestination(player.position);
                else agent.ResetPath();
                return;
            }
            if (Suspicion >= NpcMath.StareAt)
            {
                if (Current != State.Stare && Current != State.Confront)
                {
                    Current = State.Stare;
                    agent.ResetPath();
                }
                return;
            }
            if (Current is State.Stare or State.Confront && Suspicion < 0.5f) GoIdle();

            // Enemigos del otro bando: los que entran en mi zona, los de una incursión o los que ya pelean.
            if (!Armed || Owner == null) return;
            Health best = null;
            float bestSqr = 25f * 25f;
            foreach (var other in Owner.Active)
            {
                if (!other || other == this || other.Dead || other.Role != NpcRole.Gang || !FactionCatalog.Hostile(Faction, other.Faction)) continue;
                float sqr = (other.transform.position - transform.position).sqrMagnitude;
                if (sqr > bestSqr) continue;
                bool intrudes = FactionCatalog.SideOf(FactionCatalog.TerritoryAt(other.transform.position)) == FactionCatalog.SideOf(Faction)
                    || FactionCatalog.IsDisputed(other.transform.position); // en zona en disputa, se disparan al verse
                if (!(intrudes || other.Raider || Raider || other.Current == State.Combat)) continue;
                if (!CanSee(other.transform.position + Vector3.up * 1.3f)) continue;
                best = other.Health;
                bestSqr = sqr;
            }
            if (best) Engage(best);
        }

        /// <summary>¿Va a por el jugador? Armado, sí; sin pistola, según su carácter (y si ya le has provocado).</summary>
        bool CanFightPlayer(bool provoked) => Armed || PersonalityMath.UnarmedAttacks(Personality, MeleeId != null, provoked);

        bool PlayerOnFoot()
        {
            var cc = player ? player.GetComponent<CharacterController>() : null;
            return !cc || cc.enabled; // en el coche no se le reconoce (por ahora)
        }

        bool CanSee(Vector3 point)
        {
            var eye = transform.position + Vector3.up * 1.6f;
            return !Physics.Linecast(eye, point, SeeMask, QueryTriggerInteraction.Ignore);
        }

        void OnDamaged(DamageInfo info)
        {
            if (Current == State.Dead || health.IsDead) return;
            FindPlayer(); // puede llegar antes de que haya pensado por primera vez
            var src = info.Source;
            lastHitByPlayer = src && player && src.transform == player;
            if (lastHitByPlayer && Role == NpcRole.Police) WantedSystem.Instance?.Report(Crime.AttackPolice, player.position, ReportSource.Police);
            if (src && player && src.transform == player && Role == NpcRole.Gang && !HostileToPlayer && !InCrew) Grudge = true;
            if (src && player && src.transform == player && Role == NpcRole.Gang && !InCrew) NpcMemory.Remember(Faction, NpcMemory.HitSeconds);
            if (InCrew && lastHitByPlayer) return; // a los tuyos se les escapa alguno: no se enfadan
            Provoke(); // NpcBrain.Threat.cs: aguantaba sin disparar; ya no
            if (aimSurrender) aimSurrender = false;
            if (House && lastHitByPlayer) House.Report(player.position, transform.position); // NpcBrain.TrapHouse.cs
            if (Current == State.Knocked) return; // tirado por un coche: ya reacciona al levantarse (NpcBrain.Vehicles.cs)
            if (IsClerk)
            {
                if (Shop && Shop.Defends && lastHitByPlayer)
                {
                    DefendShop(); // el armero saca la escopeta (NpcBrain.Gunsmith.cs)
                    return;
                }
                ClerkHurt();
                return;
            }
            // Moral, supresión, respingo; con la pierna destrozada o muy herido, al suelo (NpcBrain.Fight.cs).
            if (FightOnDamaged(info))
            {
                if (Current == State.Surrender)
                {
                    HandsUp = false; // rendido y le disparan: sale corriendo
                    Flee(src ? src.transform.position : transform.position - info.Direction);
                }
                return;
            }
            if (Role == NpcRole.Civilian)
            {
                Flee(src ? src.transform.position : transform.position - info.Direction);
                return;
            }
            var h = src ? src.GetComponentInParent<Health>() : null;
            bool closeFight = h && (h.transform.position - transform.position).sqrMagnitude < 4f && Personality != NpcPersonality.Coward;
            if (Armed || closeFight) Engage(h);
            else Flee(src ? src.transform.position : transform.position);
        }

        // ---------- Vida normal ----------

        void GoIdle()
        {
            ReleaseSpot();
            Current = State.Idle;
            Suspicion = Mathf.Min(Suspicion, 0.4f);
            ClearThreat();
            if (agent.enabled)
            {
                agent.updateRotation = true;
                agent.speed = Role == NpcRole.Gang ? walkSpeed * 0.9f : walkSpeed;
                agent.ResetPath();
            }
            if (pistolModel && !Raider) pistolModel.SetActive(false);
            if (InCrew) Current = State.Walking; // la crew vuelve a seguirte (NpcBrain.Street.cs)
        }

        void ChooseSomething()
        {
            var w = WeatherSystem.Instance;
            float precip = w ? Mathf.Max(w.Rain, w.Snow) : 0f;
            NpcSpot best = null;
            float bestScore = 0f;
            var pos = transform.position;
            foreach (var s in NpcSpot.All)
            {
                if (!s.Serves(Role)) continue;
                float d = Vector3.Distance(pos, s.transform.position);
                if (d > 90f) continue;
                float score = NpcMath.SpotScore(Role, Faction, s.Faction, s.Habitual, s.Covered, s.Open, precip, d, s.Occupants, s.Capacity, Random.Range(0.6f, 1.4f));
                if (score > bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            if (best && Random.value < 0.85f)
            {
                // El puesto se aparta si cae dentro de algo, y solo se va si hay camino hasta él.
                var s = FreeSlot(best.Claim(this));
                bool byWall = WallSlot(best, ref s);
                if (TryGo(s))
                {
                    slotByWall = byWall;
                    spot = best;
                    slot = s;
                    Current = State.Walking;
                    walkingSince = Time.time;
                    return;
                }
                best.Release(this);
            }
            // Pasear: un punto cualquiera a 15–40 m al que se pueda llegar.
            var dir = Random.insideUnitCircle.normalized * Random.Range(15f, 40f);
            if (NavMesh.SamplePosition(pos + new Vector3(dir.x, 0f, dir.y), out var hit, 6f, NavMesh.AllAreas) && hit.position.y < 2f && TryGo(hit.position))
            {
                spot = null;
                slotByWall = false;
                Current = State.Walking;
                walkingSince = Time.time;
            }
        }

        float StayTime()
        {
            if (!spot) return Random.Range(3f, 10f);
            return spot.Activity switch
            {
                NpcActivity.Errand => Random.Range(6f, 14f),
                NpcActivity.Mourn => Random.Range(15f, 40f),
                _ => Role == NpcRole.Gang ? Random.Range(60f, 200f) : Random.Range(15f, 60f),
            };
        }

        void ReleaseSpot()
        {
            if (spot) spot.Release(this);
            spot = null;
        }

        void Flee(Vector3 from)
        {
            ReleaseSpot();
            Current = State.Flee;
            stateUntil = Time.time + 12f;
            agent.speed = runSpeed + Random.Range(-0.3f, 0.4f);
            if (CustomerFlee(from)) return; // NpcBrain.TrapCustomer.cs: a la escalera, o al suelo
            // Civiles: primero un refugio a cubierto lejos del peligro (NpcBrain.Squad.cs).
            if (TryShelter(from))
            {
                stateUntil = Time.time + 20f;
                return;
            }
            if (HouseFlee(from)) return; // NpcBrain.TrapHouse.cs: en un piso trap, a otro cuarto
            var away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            away.y = 0f;
            // Huye en dirección contraria; si por ahí no hay salida, prueba a los lados (±50°, ±100°).
            foreach (float turn in new[] { 0f, 50f, -50f, 100f, -100f })
            {
                var goal = transform.position + Quaternion.Euler(0f, turn, 0f) * away.normalized * Random.Range(22f, 35f);
                if (NavMesh.SamplePosition(goal, out var hit, 10f, NavMesh.AllAreas) && TryGo(hit.position)) return;
            }
        }

        /// <summary>Se va lejos del jugador (la población lo quita cuando no se ve).</summary>
        void Leave()
        {
            ReleaseSpot();
            if (trapQueue)
            {
                CustomerGoHome(); // NpcBrain.TrapCustomer.cs
                return;
            }
            Current = State.Leave;
            if (agent.enabled) agent.speed = walkSpeed;
            var from = player ? player.position : transform.position;
            var away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 1f) away = Random.insideUnitSphere;
            away.y = 0f;
            // Se aleja del jugador por donde haya camino; si no hay ninguno, espera un poco y vuelve a probar
            // (la población lo quita en cuanto no se ve).
            stateUntil = Time.time + 3f;
            foreach (float turn in new[] { 0f, 40f, -40f, 80f, -80f, 130f, -130f })
            {
                var goal = transform.position + Quaternion.Euler(0f, turn, 0f) * away.normalized * 70f;
                if (NavMesh.SamplePosition(goal, out var hit, 15f, NavMesh.AllAreas) && TryGo(hit.position)) return;
            }
            if (agent.enabled) agent.ResetPath();
        }

        bool Arrived() => agent.enabled && !agent.pathPending && (!agent.hasPath || Remaining <= agent.stoppingDistance + (slotByWall && Current == State.Walking ? 0.06f : 0.35f));

        void SetDestination(Vector3 p)
        {
            // Los de una trap house no salen de ella persiguiendo (NpcBrain.TrapHouse.cs).
            if (HouseLeashBlocks(p))
            {
                if (agent.enabled && agent.hasPath) agent.ResetPath();
                return;
            }
            if (agent.enabled && agent.isOnNavMesh) agent.SetDestination(p);
        }

        void Face(Vector3 point, float degPerSec)
        {
            var d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f || (agent.enabled && agent.velocity.sqrMagnitude > 0.2f)) return;
            if (agent.enabled) agent.updateRotation = false;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degPerSec * Time.deltaTime);
            LookAt = point;
            Looking = true;
        }

        // ---------- Combate ----------

        public void Engage(Health target)
        {
            if (!target || target.IsDead || target == health || Current == State.Dead) return;
            if (Current is State.Downed or State.Surrender)
            {
                if (Current == State.Downed) Target = target; // desde el suelo, si tiene ánimo
                return;
            }
            if (Current != State.Combat)
            {
                engageSince = Time.time;
                raidFightSeconds = Random.Range(12f, 20f);
            }
            ReleaseSpot();
            Target = target;
            Current = State.Combat;
            // Si no lo ve (le han avisado, o ha oído la puerta), sabe dónde está, pero no apunta hasta verlo.
            lastSeenTime = CanSee(target.transform.position + Vector3.up * 1.3f) ? Time.time : Time.time - 1.5f;
            lastSeenPos = target.transform.position;
            agent.speed = Armed ? 3.2f : runSpeed;
            if (pistolModel) pistolModel.SetActive(HasHeldWeapon);
            FindPlayer();
            if (player && target.transform == player) Shout(target); // NpcBrain.Squad.cs: avisa a los suyos
        }

        public bool Reloading => Time.time < reloadUntil;

        // ---------- Muerte ----------

        void Die()
        {
            if (Current == State.Dead) return;
            ReleaseSpot();
            Current = State.Dead;
            HandsUp = false;
            ReleaseCover();
            Crouched = false;
            NpcAlerts.Fell(transform.position, gameObject);
            DeadSince = Time.time;
            callAt = 0f;
            if (lastHitByPlayer) WantedSystem.Instance?.OnKilledByPlayer(this);
            Aiming = false;
            Target = null;
            if (agent.enabled) agent.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (pistolModel) pistolModel.SetActive(false);
            if (flash) flash.enabled = false;
            // El cuerpo se queda con lo que llevaba: se registra con F (CorpseLoot), no se tira nada al suelo.
            RegisterCorpse(); // NpcBrain.Squad.cs
            var loot = NpcLoot.Roll(Role, Armed, Raider, Armed ? rounds : 0, health.Pool.Armor, new System.Random(Random.Range(0, int.MaxValue)), WeaponId, WeaponMods);
            gameObject.AddComponent<CorpseLoot>().Fill(loot);
            if (Owner) Owner.OnNpcDied(this);
        }
    }
}
