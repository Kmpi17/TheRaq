using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq
{
    /// <summary>
    /// La gente del barrio alrededor del jugador (NPCS.md). Cada segundo compara cuántos civiles y pandilleros hay a
    /// menos de <see cref="despawnRadius"/> con los que tocan según la hora y el tiempo (<see cref="NpcMath"/>) y saca
    /// o quita. Los nuevos salen fuera de la vista, entre <see cref="spawnMin"/> y <see cref="spawnMax"/> m, en un
    /// sitio (<see cref="NpcSpot"/>): los pandilleros en grupos de 1–3 en un sitio de su barrio (el del territorio del
    /// sitio) y vestidos con su color; los civiles en cualquier sitio para civiles. Se quitan cuando quedan lejos y no
    /// se ven, y los muertos a los 40 s. Los NPC se clonan de una plantilla inactiva (la crea el generador).
    /// <para>Incursiones: cada minuto, si el jugador está en un barrio de su bando, tira <see cref="NpcMath.RaidChance"/>;
    /// si sale, 3–4 armados del grupo enemigo más cercano llegan desde fuera de la vista hacia él.</para>
    /// </summary>
    public sealed class NpcPopulation : MonoBehaviour
    {
        public static NpcPopulation Instance { get; private set; }

        [SerializeField] GameObject template;
        [SerializeField] Transform player;
        [SerializeField] float spawnMin = 35f, spawnMax = 110f, despawnRadius = 140f;
        [SerializeField] int maxNpcs = 55;
        [Tooltip("A partir de esta velocidad (m/s, en coche) la gente sale por delante, también dentro de la niebla.")]
        [SerializeField] float fastSpeed = 8f;
        [SerializeField] int seed = 2013;
        [Tooltip("Apagado, no saca a nadie (para tests y capturas que ponen los NPC a mano).")]
        [SerializeField] bool autoSpawn = true;
        [SerializeField] bool raids = true;

        readonly List<NpcBrain> active = new();
        // Clones sin usar, apagados (2026-12-02, rendimiento): se hacen de uno en uno en fotogramas tranquilos y Spawn
        // solo los enciende, en vez de hacer 6–9 Instantiate de golpe en la misma pasada (el tirón al salir gente).
        // Son clones nuevos, nunca usados: un NPC que se quita se sigue destruyendo (su estado no se reinicia).
        readonly Stack<GameObject> ready = new();
        public const int ReadyTarget = 9;
        public int ReadyCount => ready.Count;
        // La gente de fondo sale de una en una por fotograma (encender un NPC son ~3 ms de Awake/Start/ropa).
        readonly Queue<(Faction faction, NpcRole role, bool armed, Vector3 position)> queued = new();
        public int QueuedCount => queued.Count;
        System.Random rng;
        float nextTick, nextRaidRoll = 60f, lastRaid = -999f;
        Vector3 lastPlayerPos, velocity;
        float lastTickTime;
        bool Fast => velocity.magnitude > fastSpeed;
        string message;
        float messageUntil;
        Camera cam;

        public IReadOnlyList<NpcBrain> Active => active;
        public string Message => Time.time < messageUntil ? message : null;
        public bool AutoSpawn { get => autoSpawn; set => autoSpawn = value; }
        public bool Raids { get => raids; set => raids = value; }

        /// <summary>El barrio donde está el jugador, para el HUD.</summary>
        public string TerritoryLabel
        {
            get
            {
                if (!player) return "";
                var f = FactionCatalog.TerritoryAt(player.position);
                if (f == Faction.None) return "Zona neutral";
                string rel = FactionCatalog.Relation(FactionCatalog.PlayerFaction, f) switch
                {
                    FactionRelation.Hostile => " (enemigo)",
                    _ => f == FactionCatalog.PlayerFaction ? " (tu bloque)" : " (aliado)",
                };
                return FactionCatalog.Name(f) + rel;
            }
        }

        public Color TerritoryColor
        {
            get
            {
                if (!player) return Color.white;
                var f = FactionCatalog.TerritoryAt(player.position);
                return FactionCatalog.Hostile(FactionCatalog.PlayerFaction, f) ? new Color(1f, 0.45f, 0.4f)
                    : f == Faction.None ? new Color(0.8f, 0.8f, 0.8f) : new Color(0.6f, 0.9f, 0.6f);
            }
        }

        /// <summary>Lo usa el generador.</summary>
        public void Configure(GameObject template, Transform player)
        {
            this.template = template;
            this.player = player;
        }

        void Awake()
        {
            Instance = this;
            rng = new System.Random(seed);
            if (!player)
            {
                var go = GameObject.FindWithTag("Player");
                if (go) player = go.transform;
            }
            if (template) template.SetActive(false);
            MusicCareer.ResetShared(); // escena nueva: la carrera se vuelve a leer de lo guardado
            if (player && !GetComponent<StreetFame>()) gameObject.AddComponent<StreetFame>().Configure(this, player);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Toast(string text, float seconds = 4f)
        {
            message = text;
            messageUntil = Time.time + seconds;
        }

        void Start()
        {
            // La calzada, cara; los pasos de cebra, normales (la malla los marca: PrototypeSceneBuilder.Npc.cs).
            NavMesh.SetAreaCost(NpcMath.RoadArea, NpcMath.RoadCost);
            NavMesh.SetAreaCost(NpcMath.CrosswalkArea, 1f);
        }

        void Update()
        {
            if (queued.Count > 0)
            {
                var q = queued.Dequeue();
                if (autoSpawn) Spawn(q.faction, q.role, q.armed, q.position, false, default);
            }
            else if (autoSpawn && template && ready.Count < ReadyTarget) Prewarm();
            if (Time.time < nextTick) return;
            if (!player) return;
            // Velocidad del jugador (también en coche: va emparentado a él), para sacar gente por delante.
            float dt = Time.time - lastTickTime;
            if (dt > 0.05f && lastTickTime > 0f)
            {
                var v = (player.position - lastPlayerPos) / dt;
                v.y = 0f;
                velocity = v.magnitude > 60f ? Vector3.zero : v; // un teletransporte no es velocidad
            }
            lastPlayerPos = player.position;
            lastTickTime = Time.time;
            nextTick = Time.time + (Fast ? 0.5f : 1f);
            if (!cam) cam = Camera.main;
            Despawn();
            TrimCorpses();
            if (autoSpawn && template) Populate();
            if (raids && template && Time.time >= nextRaidRoll)
            {
                nextRaidRoll = Time.time + 60f;
                TryRaid(false);
            }
            if (template) GangChaseTick();
        }

        // ---------- Persecuciones en coche de las bandas (GangCar) ----------

        GangCar gangCar;
        float lastGangCar = -999f;

        /// <summary>
        /// El jugador se escapa en coche de una pelea con una banda (alguno de ellos le tenía de blanco hace poco y se ha
        /// quedado a más de 25 m): sale un coche suyo detrás (uno a la vez, con 2 min de respiro).
        /// </summary>
        void GangChaseTick()
        {
            if (gangCar || Time.time - lastGangCar < NpcMath.GangCarCooldown) return;
            var entry = player.GetComponent<VehicleEntry>();
            if (!entry || !entry.IsDriving || !WantedSystem.Instance) return;
            var playerHealth = player.GetComponent<Health>();
            Faction chaser = Faction.None;
            foreach (var b in active)
            {
                if (!b || b.Dead || b.Role != NpcRole.Gang || b.Target != playerHealth || !b.HostileToPlayer) continue;
                if ((b.transform.position - player.position).sqrMagnitude < 25f * 25f) continue;
                chaser = b.Faction;
                break;
            }
            if (chaser == Faction.None) return;
            var template = GangCarTemplate();
            if (!template || !WantedSystem.Instance.FindRoadSpawn(player.position, out var at, out var dir)) return;
            var go = Instantiate(template.gameObject, at + Vector3.up * 0.3f, Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.forward), transform);
            go.name = "CocheBanda_" + chaser;
            foreach (var extra in go.GetComponents<GangCar>()) Destroy(extra);
            var body = go.GetComponent<Rigidbody>();
            if (body)
            {
                body.isKinematic = false;
                body.linearVelocity = Vector3.zero;
            }
            var vc = go.GetComponent<VehicleController>();
            vc.SetDriver(false);
            gangCar = go.AddComponent<GangCar>();
            gangCar.Init(this, player, chaser);
            lastGangCar = Time.time;
            Toast($"Los de {FactionCatalog.Name(chaser)} te siguen en coche", 4f);
        }

        /// <summary>Un coche aparcado cualquiera (ni de policía, ni ocupado, ni el del jugador) para copiarlo.</summary>
        static VehicleController GangCarTemplate()
        {
            foreach (var v in VehicleController.All)
            {
                if (!v || v.HasDriver || v.AutoDriving || v.GetComponent<PoliceCar>() || v.GetComponent<GangCar>() || v.GetComponent<TrafficCar>()) continue;
                return v;
            }
            return null;
        }

        // ---------- Quitar ----------

        void Despawn()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var b = active[i];
                if (!b)
                {
                    active.RemoveAt(i);
                    continue;
                }
                // Los agentes con su patrulla vuelven a ella y se van solos (WantedSystem): no se quitan por distancia.
                if (b.IsPolice && !b.Dead && b.Car) continue;
                // Los dependientes los saca y los quita su tienda (ShopInterior).
                if (b.IsClerk || b.Pinned && !b.Dead) continue; // los de una misión, los suyos (MissionRunner)
                float d = Vector3.Distance(b.transform.position, player.position);
                // Los cuerpos se quedan hasta que el jugador se va lejos (o hay demasiados: ver TrimCorpses).
                bool gone = d > despawnRadius && !Visible(b.transform.position)
                      || b.Current == NpcBrain.State.Leave && d > spawnMin && !Visible(b.transform.position)
                      || !b.Dead && Behind(b.transform.position, 90f); // en coche, lo que queda atrás se quita antes
                if (gone) Recycle(b, i);
            }
        }

        /// <summary>Como mucho <see cref="MaxCorpses"/> cuerpos: se quitan los más viejos que no se vean.</summary>
        public const int MaxCorpses = 12;

        void TrimCorpses()
        {
            int dead = 0;
            foreach (var b in active) if (b && b.Dead) dead++;
            while (dead > MaxCorpses)
            {
                int oldest = -1;
                for (int i = 0; i < active.Count; i++)
                {
                    var b = active[i];
                    if (b && b.Dead && !Visible(b.transform.position) && (oldest < 0 || b.DeadSince < active[oldest].DeadSince)) oldest = i;
                }
                if (oldest < 0) return;
                Recycle(active[oldest], oldest);
                dead--;
            }
        }

        void Recycle(NpcBrain b, int index)
        {
            active.RemoveAt(index);
            b.gameObject.SetActive(false);
            Destroy(b.gameObject); // el cuerpo cambia (ropa, colliders apagados): más simple que reutilizarlo
        }

        /// <summary>Quita un NPC ya (lo usa la tienda con su dependiente cuando el jugador se va lejos).</summary>
        public void Release(NpcBrain b)
        {
            int i = active.IndexOf(b);
            if (i >= 0) Recycle(b, i);
            else if (b) Destroy(b.gameObject);
        }

        /// <summary>Lo llama el NPC al morir.</summary>
        public void OnNpcDied(NpcBrain b) { }

        // ---------- Sacar ----------

        void Populate()
        {
            var w = WeatherSystem.Instance;
            float daylight = w ? w.LastLook.Daylight : 1f;
            float rain = w ? w.Rain : 0f, snow = w ? w.Snow : 0f;
            int civTarget = NpcMath.Civilians(daylight, rain, snow);
            int gangTarget = NpcMath.GangMembers(daylight, rain, snow);
            int civ = 0, gang = 0, dead = 0;
            foreach (var q in queued)
                if (q.role == NpcRole.Civilian) civ++;
                else gang++;
            foreach (var b in active)
            {
                if (b && b.Dead) dead++;
                if (!b || b.Dead || b.Raider || b.IsPolice || b.IsClerk || b.Pinned) continue;
                if (b.Role == NpcRole.Civilian) civ++;
                else gang++;
            }
            int spawned = 0;
            // Lo que más falta, primero; como mucho dos tandas por pasada (tres en coche) para no dar tirones.
            while (spawned < (Fast ? 3 : 2) && active.Count + queued.Count - dead < maxNpcs) // los cuerpos no cuentan
            {
                float civNeed = civTarget - civ, gangNeed = gangTarget - gang;
                if (civNeed <= 0 && gangNeed <= 0) break;
                if (gangNeed / Mathf.Max(1f, gangTarget) >= civNeed / Mathf.Max(1f, civTarget))
                {
                    int n = SpawnGangGroup(daylight, gangTarget - gang);
                    if (n == 0) break;
                    gang += n;
                }
                else
                {
                    if (!SpawnCivilian()) break;
                    civ++;
                }
                spawned++;
            }
        }

        bool SpawnCivilian()
        {
            var s = PickSpot(NpcRole.Civilian, Faction.None);
            if (!s) return false;
            var pos = Around(s.transform.position, 3f);
            if (pos == null) return false;
            queued.Enqueue((Faction.None, NpcRole.Civilian, false, pos.Value));
            return true;
        }

        int SpawnGangGroup(float daylight, int max)
        {
            var s = PickSpot(NpcRole.Gang, Faction.None);
            if (!s) return 0;
            var f = s.Faction;
            if (f == Faction.None) return 0;
            int n = Mathf.Clamp(rng.Next(1, 4), 1, Mathf.Max(1, max));
            int made = 0;
            for (int i = 0; i < n && active.Count + queued.Count < maxNpcs; i++)
            {
                var pos = Around(s.transform.position, 3f);
                if (pos == null) continue;
                queued.Enqueue((f, NpcRole.Gang, rng.NextDouble() < NpcMath.ArmedChance(daylight), pos.Value));
                made++;
            }
            return made;
        }

        /// <summary>Lejos, detrás y sin verse: en coche, lo que va quedando atrás.</summary>
        bool Behind(Vector3 p, float distance)
        {
            if (!Fast) return false;
            var to = p - player.position;
            to.y = 0f;
            return to.magnitude > distance && Vector3.Dot(to.normalized, velocity.normalized) < -0.2f && !Visible(p);
        }

        /// <summary>
        /// Un sitio a la distancia de aparición y fuera de la vista (al azar, pesando los habituales). En coche, el
        /// anillo se adelanta hacia donde va el jugador (<see cref="NpcMath.SpawnLead"/>), pesan más los sitios de
        /// delante y valen los que se ven si están lo bastante lejos para que la niebla disimule que aparecen.
        /// </summary>
        NpcSpot PickSpot(NpcRole role, Faction only)
        {
            NpcSpot best = null;
            double bestScore = 0;
            bool fast = Fast;
            var center = player.position + NpcMath.SpawnLead(velocity);
            var heading = velocity.normalized;
            foreach (var s in NpcSpot.All)
            {
                if (!s.Serves(role) || (only != Faction.None && s.Faction != only)) continue;
                if (role == NpcRole.Gang && s.Faction == Faction.None) continue;
                var p = s.transform.position;
                float d = Vector3.Distance(p, player.position);
                if (d < spawnMin || Vector3.Distance(p, center) > spawnMax) continue;
                if (Visible(p) && !(fast && d > NpcMath.FogSpawnDistance)) continue;
                double score = rng.NextDouble() * (s.Habitual ? 3 : 1);
                if (fast)
                {
                    var to = p - player.position;
                    to.y = 0f;
                    score *= 1.0 + Mathf.Max(0f, Vector3.Dot(to.normalized, heading)) * 2.0;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            return best;
        }

        Vector3? Around(Vector3 center, float radius)
        {
            for (int tries = 0; tries < 4; tries++)
            {
                var o = new Vector3((float)(rng.NextDouble() * 2 - 1) * radius, 0f, (float)(rng.NextDouble() * 2 - 1) * radius);
                // Solo el suelo: nada encima de mesas, coches o muros (la malla también los cubre).
                if (NavMesh.SamplePosition(center + o, out var hit, 3f, NavMesh.AllAreas) && hit.position.y < center.y + 0.6f) return hit.position;
            }
            return null;
        }

        bool Visible(Vector3 p)
        {
            if (!cam) return false;
            var v = cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f && v.z < 160f;
        }

        static readonly Vector3 ParkedAt = new(0f, -500f, 0f);

        /// <summary>Hace un clon apagado de reserva (uno por fotograma).</summary>
        void Prewarm()
        {
            var go = Instantiate(template, ParkedAt, Quaternion.identity, transform);
            go.SetActive(false);
            ready.Push(go);
        }

        GameObject TakeClone(Vector3 position, Quaternion rotation)
        {
            while (ready.Count > 0)
            {
                var go = ready.Pop();
                if (!go) continue;
                go.transform.SetPositionAndRotation(position, rotation);
                return go;
            }
            return Instantiate(template, position, rotation, transform);
        }

        /// <summary>Saca un NPC (también para tests y capturas).</summary>
        public NpcBrain Spawn(Faction faction, NpcRole role, bool armed, Vector3 position, bool raider, Vector3 raidGoal, float? yaw = null)
        {
            if (!template) return null;
            var go = TakeClone(position, Quaternion.Euler(0f, yaw ?? (float)(rng.NextDouble() * 360.0), 0f));
            go.name = role switch { NpcRole.Civilian => "Civil", NpcRole.Police => "Policia", _ => "Pandillero_" + faction };
            var outfit = go.GetComponent<PlayerOutfit>();
            var brain = go.GetComponent<NpcBrain>();
            go.SetActive(true);
            if (outfit)
            {
                // En el polígono, de día, la mayoría de los civiles son obreros.
                var w = WeatherSystem.Instance;
                bool day = !w || w.LastLook.Daylight > 0.3f;
                var ids = role == NpcRole.Police ? FactionCatalog.PoliceOutfit(policeTactical, rng)
                    : role == NpcRole.Civilian && day && FactionCatalog.IsIndustrial(position) && rng.NextDouble() < 0.7
                    ? FactionCatalog.WorkerOutfit(rng)
                    : raider && role == NpcRole.Gang ? FactionCatalog.RaiderOutfit(faction, rng)
                    : FactionCatalog.RandomOutfit(role == NpcRole.Gang ? faction : Faction.None, rng);
                outfit.Wear(ids, 0.7f + (float)rng.NextDouble() * 0.75f, rng.Next(1, int.MaxValue)); // peinado y cara al azar
            }
            var agent = go.GetComponent<NavMeshAgent>();
            if (agent && !agent.isOnNavMesh && NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) agent.Warp(hit.position);
            brain.Owner = this;
            brain.Init(faction, role, armed, raider, raidGoal);
            if (rng.NextDouble() < NpcMath.VestChance(role, armed, raider)) go.GetComponent<Health>().AddArmor(NpcMath.VestArmor);
            active.Add(brain);
            return brain;
        }

        bool policeTactical;

        /// <summary>Probabilidad de que el conductor que se saca de un coche en territorio de una banda sea de ella.</summary>
        const double GangDriverChance = 0.2, ArmedGangDriverChance = 0.5;

        /// <summary>
        /// El conductor de un coche del tráfico que asalta el jugador, de pie en <paramref name="position"/>: un civil o,
        /// a veces en territorio de una banda, uno de los suyos (armado o no). Null si no hay plantilla.
        /// </summary>
        public NpcBrain SpawnDriver(Vector3 position, float yaw)
        {
            var territory = FactionCatalog.TerritoryAt(position);
            bool gang = territory != Faction.None && rng.NextDouble() < GangDriverChance;
            return gang
                ? Spawn(territory, NpcRole.Gang, rng.NextDouble() < ArmedGangDriverChance, position, false, default, yaw)
                : Spawn(Faction.None, NpcRole.Civilian, false, position, false, default, yaw);
        }

        /// <summary>Un agente que baja de su patrulla (<see cref="PoliceCar"/>): uniforme (o de paisano con chaleco, la unidad táctica) y chaleco antibalas.</summary>
        public NpcBrain SpawnPolice(Vector3 position, float yaw, PoliceCar car, bool tactical)
        {
            if (!template) return null;
            if (NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) position = hit.position;
            else return null;
            policeTactical = tactical;
            var brain = Spawn(Faction.None, NpcRole.Police, true, position, false, default, yaw);
            policeTactical = false;
            if (!brain) return null;
            brain.InitPolice(car);
            brain.GetComponent<Health>().AddArmor(NpcMath.VestArmor);
            return brain;
        }

        // ---------- Incursiones ----------

        /// <summary>
        /// Tira la incursión (o la fuerza): solo si el jugador está en un barrio de su bando (el suyo o uno aliado) y
        /// ha pasado el respiro. Vienen del grupo enemigo cuyo barrio queda más cerca.
        /// </summary>
        public bool TryRaid(bool force)
        {
            if (!player || !template) return false;
            var here = FactionCatalog.TerritoryAt(player.position);
            if (FactionCatalog.SideOf(here) != FactionSide.Block) return false;
            if (!force)
            {
                if (Time.time - lastRaid < NpcMath.RaidCooldown) return false;
                var w = WeatherSystem.Instance;
                float chance = NpcMath.RaidChance(w ? w.LastLook.Daylight : 1f, w ? w.Rain : 0f, w ? w.Snow : 0f);
                if (rng.NextDouble() >= chance) return false;
            }
            Faction enemy = Faction.None;
            float best = float.MaxValue;
            foreach (var f in FactionCatalog.Gangs)
            {
                if (!FactionCatalog.Hostile(FactionCatalog.PlayerFaction, f)) continue;
                float d = Vector2.Distance(FactionCatalog.Center(f), new Vector2(player.position.x, player.position.z));
                if (d < best)
                {
                    best = d;
                    enemy = f;
                }
            }
            // Entran desde el lado de su barrio, a 70–90 m, por donde no se ve.
            var from = FactionCatalog.Center(enemy);
            var dir = new Vector3(from.x - player.position.x, 0f, from.y - player.position.z).normalized;
            Vector3? start = null;
            for (int tries = 0; tries < 12 && start == null; tries++)
            {
                var d = Quaternion.Euler(0f, (float)(rng.NextDouble() * 120 - 60), 0f) * dir;
                var p = player.position + d * (70f + (float)rng.NextDouble() * 20f);
                if (NavMesh.SamplePosition(p, out var hit, 8f, NavMesh.AllAreas) && hit.position.y < 2f && (force || !Visible(hit.position))) start = hit.position;
            }
            if (start == null) return false;
            int n = 3 + rng.Next(0, 2);
            for (int i = 0; i < n; i++)
            {
                var p = Around(start.Value, 2.5f) ?? start.Value;
                var goal = Around(player.position, 8f) ?? player.position;
                Spawn(enemy, NpcRole.Gang, true, p, true, goal);
            }
            lastRaid = Time.time;
            Toast($"¡Incursión! Los de {FactionCatalog.Name(enemy)} se han metido en el bloque", 6f);
            return true;
        }

        readonly Dictionary<Faction, float> lastBackup = new();

        /// <summary>
        /// Refuerzos (NpcBrain.Squad.cs): 2–3 armados de <paramref name="faction"/> salen a 45–65 m de
        /// <paramref name="where"/>, por donde no se ve, y van corriendo a la pelea. Como mucho una vez por minuto y
        /// medio por banda.
        /// </summary>
        public bool CallBackup(Faction faction, Vector3 where)
        {
            if (!template || faction == Faction.None) return false;
            if (lastBackup.TryGetValue(faction, out var last) && Time.time - last < NpcMath.BackupCooldown) return false;
            Vector3? start = null;
            for (int tries = 0; tries < 12 && start == null; tries++)
            {
                var d = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f) * Vector3.forward;
                var p = where + d * (45f + (float)rng.NextDouble() * 20f);
                if (NavMesh.SamplePosition(p, out var hit, 8f, NavMesh.AllAreas) && hit.position.y < 2f && !Visible(hit.position)) start = hit.position;
            }
            if (start == null) return false;
            lastBackup[faction] = Time.time;
            int n = 2 + rng.Next(0, 2);
            for (int i = 0; i < n; i++)
            {
                var p = Around(start.Value, 2.5f) ?? start.Value;
                var b = Spawn(faction, NpcRole.Gang, true, p, true, Around(where, 6f) ?? where);
                if (b && player) b.Engage(player.GetComponent<Health>());
            }
            Toast($"Los de {FactionCatalog.Name(faction)} han llamado a los suyos", 4f);
            return true;
        }

        [ContextMenu("Forzar incursión")]
        void ForceRaid() => TryRaid(true);

        /// <summary>Quita a todos (tests).</summary>
        public void Clear()
        {
            foreach (var b in active)
                if (b) Destroy(b.gameObject);
            active.Clear();
        }
    }
}
