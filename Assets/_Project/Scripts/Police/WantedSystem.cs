using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Quién ha avisado a la policía.</summary>
    public enum ReportSource { Witness, Police, Detector }

    /// <summary>
    /// En qué está la policía (2026-12-02, petición del usuario: «diferencia entre investigar un delito, buscar a un
    /// sospechoso, detectarle, perseguirle, perderle y acabar la búsqueda»).
    /// </summary>
    public enum PolicePhase
    {
        /// <summary>Sin búsqueda.</summary>
        None,
        /// <summary>Ha llegado un aviso: van al sitio del delito, pero no saben quién ni dónde está. Si te ven allí, te reconocen.</summary>
        Investigating,
        /// <summary>Te ven (o te han visto hace un momento): persecución.</summary>
        Pursuit,
        /// <summary>Te han perdido de vista: patrullan las calles de la zona, que se agranda con el tiempo, hasta rendirse.</summary>
        Searching,
    }

    /// <summary>
    /// La búsqueda del jugador (docs/npcs/policia.md). Lleva el nivel (0–4), dónde le vieron por última vez y cuándo;
    /// manda patrullas (<see cref="PoliceCar"/>) cuando toca (la primera tarda 20–40 s según el barrio, ver
    /// <see cref="PoliceMath.ResponseDelay"/>), el coche camuflado en el nivel 3 y el helicóptero en el 4. Se pierde
    /// saliendo de la zona de búsqueda y sin que te vean un rato. Detiene al jugador (cárcel: pierde armas, balas y el
    /// 30 % del dinero que lleva; sale horas después donde reaparece al morir, mientras no haya comisaría).
    /// <para>También escucha el detector de disparos, el robo de coches (<see cref="VehicleLock.Opened"/>) y, sin
    /// búsqueda, manda de vez en cuando una patrulla a cachear una esquina cerca del jugador.</para>
    /// </summary>
    public sealed class WantedSystem : MonoBehaviour
    {
        public static WantedSystem Instance { get; private set; }

        [SerializeField] PoliceCar patrolTemplate;
        [SerializeField] PoliceCar tacticalTemplate;
        [SerializeField] TrafficNetwork network;
        [SerializeField] Transform player;
        [SerializeField] int maxCars = 6;
        [Tooltip("Apagado, no hay cacheos al azar (tests y capturas).")]
        [SerializeField] bool frisks = true;

        static readonly List<NpcBrain> officers = new();
        readonly List<PoliceCar> cars = new();
        PoliceHelicopter helicopter;

        public static IReadOnlyList<NpcBrain> Officers => officers;
        public IReadOnlyList<PoliceCar> Cars => cars;
        public PoliceHelicopter Helicopter => helicopter;
        public int Level { get; private set; }
        public Vector3 LastKnown { get; private set; }
        public float LastSeenTime { get; private set; } = -100f;
        public bool SeenRecently => Level > 0 && Time.time - LastSeenTime < 1.5f;
        /// <summary>La policía te ha visto en esta búsqueda (si no, solo investiga el aviso).</summary>
        public bool Confirmed { get; private set; }
        /// <summary>En qué está ahora (<see cref="PolicePhase"/>).</summary>
        public PolicePhase Phase => Level == 0 ? PolicePhase.None : !Confirmed ? PolicePhase.Investigating
            : Time.time - LastSeenTime < PoliceMath.PursuitMemorySeconds ? PolicePhase.Pursuit : PolicePhase.Searching;
        /// <summary>Radio de la zona donde te buscan ahora (crece desde que te perdieron de vista).</summary>
        public float SearchRadiusNow => PoliceMath.SearchZone(Level, Time.time - LastSeenTime);
        /// <summary>Un policía le está dando el alto (para el HUD).</summary>
        public bool OrderActive => Time.time - lastOrder < 0.5f;
        public bool OrderIsFrisk { get; private set; }
        public bool Arresting { get; private set; }
        public bool Frisks { get => frisks; set => frisks = value; }
        public Transform Player => player;
        public TrafficNetwork Network => network;

        float dispatchAt = -1f, lastOrder = -10f, nextFriskRoll = 60f, lastFrisk = -999f;
        PolicePhase lastPhase;
        float detectorAt = -1f, lastShotSeen;
        Vector3 detectorPos;
        VehicleEntry entry;
        PlayerInventory inventory;
        PlayerVitals vitals;
        PlayerMovement movement;
        Camera cam;
        float fade;
        string jailText;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(PoliceCar patrol, PoliceCar tactical, TrafficNetwork net, Transform playerTransform)
        {
            patrolTemplate = patrol;
            tacticalTemplate = tactical;
            network = net;
            player = playerTransform;
        }

        void Awake()
        {
            Instance = this;
            officers.Clear();
            if (!player)
            {
                var go = GameObject.FindWithTag("Player");
                if (go) player = go.transform;
            }
            if (!network) network = FindFirstObjectByType<TrafficNetwork>();
            if (patrolTemplate) patrolTemplate.gameObject.SetActive(false);
            if (tacticalTemplate) tacticalTemplate.gameObject.SetActive(false);
            if (player)
            {
                entry = player.GetComponent<VehicleEntry>();
                inventory = player.GetComponent<PlayerInventory>();
                vitals = player.GetComponent<PlayerVitals>();
                movement = player.GetComponent<PlayerMovement>();
                var h = player.GetComponent<Health>();
                if (h) h.Died += OnPlayerDied;
            }
            VehicleLock.Opened += OnCarOpened;
        }

        void OnDestroy()
        {
            VehicleLock.Opened -= OnCarOpened;
            if (Instance == this) Instance = null;
        }

        public static void Register(NpcBrain cop)
        {
            if (!officers.Contains(cop)) officers.Add(cop);
        }

        public void Toast(string text, float seconds = 4f)
        {
            if (NpcPopulation.Instance) NpcPopulation.Instance.Toast(text, seconds);
        }

        // ---------- Avisos ----------

        /// <summary>Un delito del jugador: sube la búsqueda y, si es la primera, programa la patrulla.</summary>
        public void Report(Crime crime, Vector3 where, ReportSource source)
        {
            if (Arresting || !player) return;
            int before = Level;
            Level = PoliceMath.Raise(Level, crime);
            float now = Time.time;
            bool police = source == ReportSource.Police;
            // El detector solo da la zona: no mueve la búsqueda si hace poco que le vieron.
            if (source != ReportSource.Detector || before == 0 || now - LastSeenTime > 5f) LastKnown = where;
            if (police || before == 0) LastSeenTime = now;

            if (before == 0)
            {
                Confirmed = false;
                var territory = FactionCatalog.TerritoryAt(where);
                // ResponseDelay es hasta que llega: la patrulla sale a 70–140 m y tarda unos TravelSeconds en el viaje.
                dispatchAt = now + (police ? 3f : Mathf.Max(3f, PoliceMath.ResponseDelay(territory, FactionCatalog.IsIndustrial(where), Random.value) - PoliceMath.TravelSeconds));
                Toast(source switch
                {
                    ReportSource.Witness => "Un testigo ha llamado a la policía",
                    ReportSource.Detector => "El detector de disparos ha avisado a la policía",
                    _ => crime == Crime.StolenCarSpotted ? "La policía ha reconocido el coche robado" : "¡La policía te ha visto!",
                }, 4f);
            }
            else if (Level > before)
            {
                dispatchAt = dispatchAt < 0f ? now + 4f : Mathf.Min(dispatchAt, now + 4f);
                Toast(Level switch
                {
                    2 => "La policía te persigue",
                    3 => "Te buscan por asesinato: si sacas el arma, disparan",
                    _ => "Has atacado a la policía: tiran a matar",
                }, 4f);
            }
        }

        /// <summary>Un policía (o el helicóptero) ve al jugador.</summary>
        public void Spotted(Vector3 where)
        {
            if (Level == 0) return;
            LastKnown = where;
            LastSeenTime = Time.time;
            Confirmed = true;
        }

        /// <summary>
        /// Un punto de la red de calles dentro de la zona de búsqueda (<see cref="SearchRadiusNow"/> alrededor de donde
        /// te vieron): las patrullas van de uno a otro. No usa dónde está el jugador.
        /// </summary>
        public Vector3 PickSearchPoint()
        {
            float radius = SearchRadiusNow;
            if (network && network.Lanes.Count > 0)
                for (int tries = 0; tries < 40; tries++)
                {
                    var lane = network.Lanes[Random.Range(0, network.Lanes.Count)];
                    var pts = lane.Points;
                    if (pts.Length < 2) continue;
                    int i = Random.Range(0, pts.Length - 1);
                    var p = Vector3.Lerp(pts[i], pts[i + 1], Random.value);
                    if (Flat(p - LastKnown) < radius) return p;
                }
            var o = Random.insideUnitCircle * radius;
            return LastKnown + new Vector3(o.x, 0f, o.y);
        }

        /// <summary>Un policía le está dando el alto (o cacheando).</summary>
        public void Ordering(NpcBrain cop, bool frisk = false)
        {
            lastOrder = Time.time;
            OrderIsFrisk = frisk;
        }

        /// <summary>El jugador ha matado a alguien.</summary>
        public void OnKilledByPlayer(NpcBrain victim)
        {
            if (!victim) return;
            if (victim.IsPolice)
            {
                Report(Crime.KillPolice, player ? player.position : victim.transform.position, ReportSource.Police);
                return;
            }
            float daylight = WeatherSystem.Instance ? WeatherSystem.Instance.LastLook.Daylight : 1f;
            foreach (var cop in officers)
            {
                if (!cop || cop.Dead) continue;
                if (Vector3.Distance(cop.transform.position, victim.transform.position) > PoliceMath.SightRange(daylight)) continue;
                if (!cop.Sees(victim.transform.position + Vector3.up)) continue;
                Report(Crime.Murder, player.position, ReportSource.Police);
                return;
            }
        }

        void OnCarOpened(VehicleLock carLock)
        {
            if (carLock) CarTheftAt(carLock.transform.position);
        }

        /// <summary>
        /// El jugador roba un coche en <paramref name="pos"/> (forzando la cerradura o sacando al conductor): los agentes
        /// que lo ven lo denuncian y los civiles que lo ven pueden llamar.
        /// </summary>
        public void CarTheftAt(Vector3 pos)
        {
            if (!player) return;
            var population = NpcPopulation.Instance;
            if (!population) return;
            foreach (var b in population.Active)
            {
                if (!b || b.Dead) continue;
                float d = Vector3.Distance(b.transform.position, pos);
                if (b.IsPolice)
                {
                    if (d < 35f && b.Sees(pos + Vector3.up)) Report(Crime.CarTheft, pos, ReportSource.Police);
                }
                else if (b.Role == NpcRole.Civilian && d < 25f && b.Sees(pos + Vector3.up)) b.Witness(Crime.CarTheft, pos, null);
            }
        }

        void OnPlayerDied()
        {
            // Al hospital: se acaba la búsqueda.
            if (Level > 0) Clear(null);
        }

        // ---------- Bucle ----------

        void Update()
        {
            if (!player || Arresting) return;
            if (!cam) cam = Camera.main;
            officers.RemoveAll(o => !o);
            cars.RemoveAll(c => !c);
            float now = Time.time;
            WatchDetector(now);

            if (Level == 0)
            {
                if (frisks) FriskTick(now);
                return;
            }

            AnnouncePhase();

            // Perder la búsqueda: sin que te vean un rato (más dentro de la zona de búsqueda).
            bool outside = Flat(player.position - LastKnown) > PoliceMath.SearchRadius(Level);
            float need = PoliceMath.LoseSeconds(Level) * (outside ? 1f : PoliceMath.InsideZoneFactor);
            if (now - LastSeenTime > need)
            {
                Clear("Has despistado a la policía");
                return;
            }

            // Patrullas: las que persiguen (si vas en coche, las que tienen a los agentes fuera no cuentan).
            bool driving = entry && entry.IsDriving;
            int pursuing = 0;
            bool hasTactical = false;
            foreach (var c in cars)
            {
                if (c.Leaving || c.Abandoned) continue;
                if (c.Tactical) hasTactical = true;
                if (!(driving && c.Deployed)) pursuing++;
            }
            // Al investigar un aviso van menos (según lo grave); persiguiendo o buscando, las del nivel.
            int wanted = Phase == PolicePhase.Investigating ? PoliceMath.InvestigationCars(Level)
                : PoliceMath.Cars(Level) + (PoliceMath.Tactical(Level) ? 1 : 0);
            if (pursuing < wanted && cars.Count < maxCars)
            {
                if (dispatchAt < 0f) dispatchAt = now + PoliceMath.ReinforcementDelay(Random.value);
                else if (now >= dispatchAt)
                {
                    bool tactical = PoliceMath.Tactical(Level) && !hasTactical && Phase != PolicePhase.Investigating;
                    // Buscando: la patrulla sale hacia un punto de la zona, no hacia donde estás.
                    SpawnCar(tactical, null, Phase == PolicePhase.Searching ? PickSearchPoint() : null);
                    dispatchAt = -1f;
                }
            }
            if (PoliceMath.Helicopter(Level) && !helicopter) helicopter = PoliceHelicopter.Create(this, player.position);
        }

        void WatchDetector(float now)
        {
            // Disparos del jugador en un barrio con detector: aviso a los pocos segundos, con la zona aproximada.
            var recent = NpcAlerts.Recent;
            for (int i = recent.Count - 1; i >= 0; i--)
            {
                var a = recent[i];
                if (a.Time <= lastShotSeen) break;
                if (!a.Gunshot || !a.Source || a.Source.transform != player) continue;
                lastShotSeen = a.Time;
                if (detectorAt < 0f && PoliceMath.DetectorTriggers(a))
                {
                    detectorAt = now + PoliceMath.DetectorDelay;
                    detectorPos = a.Position;
                }
                break;
            }
            if (detectorAt >= 0f && now >= detectorAt)
            {
                detectorAt = -1f;
                Report(Crime.GunshotDetected, PoliceMath.DetectorFix(detectorPos, Random.insideUnitCircle), ReportSource.Detector);
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Avisa en pantalla de los cambios de fase (te ven, te pierden).</summary>
        void AnnouncePhase()
        {
            var phase = Phase;
            if (phase == lastPhase) return;
            var before = lastPhase;
            lastPhase = phase;
            if (phase == PolicePhase.Searching && before == PolicePhase.Pursuit) Toast("Te han perdido de vista: buscan por la zona", 3f);
            else if (phase == PolicePhase.Pursuit && before == PolicePhase.Searching) Toast("¡Te han vuelto a ver!", 2.5f);
            else if (phase == PolicePhase.Pursuit && before == PolicePhase.Investigating) Toast("La policía te ha reconocido", 2.5f);
        }

        /// <summary>Se acaba la búsqueda: las patrullas recogen y se van.</summary>
        public void Clear(string message)
        {
            Level = 0;
            Confirmed = false;
            lastPhase = PolicePhase.None;
            dispatchAt = -1f;
            foreach (var c in cars) if (c) c.Leave();
            if (helicopter) helicopter.Leave();
            helicopter = null;
            if (message != null) Toast(message);
        }

        // ---------- Patrullas ----------

        /// <summary>
        /// Un punto de la red de calles a 70–140 m de <paramref name="goal"/>, a más de 60 m del jugador, fuera de la
        /// vista y mirando hacia el objetivo, con el camino más corto entre unos cuantos libres. Lo usan las patrullas y
        /// los coches de las bandas (<see cref="GangCar"/>).
        /// </summary>
        public bool FindRoadSpawn(Vector3 goal, out Vector3 best, out Vector3 bestDir)
        {
            best = default;
            bestDir = Vector3.forward;
            if (!network || network.Lanes.Count == 0) return false;
            int far = 0, nearPlayer = 0, seen = 0, wrongWay = 0;
            candidates.Clear();
            backup.Clear();
            int found = 0;
            foreach (var lane in network.Lanes)
            {
                var pts = lane.Points;
                // Los carriles rectos solo guardan sus extremos: se recorre cada tramo cada 8 m.
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    var seg = pts[i + 1] - pts[i];
                    int steps = Mathf.Max(1, Mathf.FloorToInt(seg.magnitude / 8f));
                    for (int k = 0; k < steps; k++)
                    {
                        var p = pts[i] + seg * (k / (float)steps);
                        float d = Flat(p - goal);
                        if (d < 70f || d > 140f) { far++; continue; }
                        if (Flat(p - player.position) < 60f) { nearPlayer++; continue; }
                        if (Visible(p)) { seen++; continue; }
                        // Que salga mirando hacia el objetivo: dar media vuelta en la calle le cuesta mucho.
                        if (Vector3.Dot(new Vector3(seg.x, 0f, seg.z), new Vector3(goal.x - p.x, 0f, goal.z - p.z)) < 0f) { wrongWay++; backup.Add((p, seg)); continue; }
                        found++;
                        candidates.Add((p, seg));
                    }
                }
            }
            LastSpawnInfo = $"válidos={found} fuera_del_anillo={far} cerca_del_jugador={nearPlayer} a_la_vista={seen} de_espaldas={wrongWay} objetivo={goal}";
            if (found == 0) candidates.AddRange(backup); // mejor de espaldas que ninguna
            // De unos cuantos al azar sin otro coche encima, el que tiene el camino más corto por las calles (que no
            // tenga que dar media vuelta ni rodear la manzana).
            bool free = false;
            float bestLength = float.MaxValue;
            for (int tries = 0, ok = 0; tries < 16 && ok < 5 && candidates.Count > 0; tries++)
            {
                int pick = Random.Range(0, candidates.Count);
                var (p, dir) = candidates[pick];
                candidates.RemoveAt(pick);
                if (Physics.CheckSphere(p + Vector3.up, 3f, 1 << GameLayers.Vehicle, QueryTriggerInteraction.Ignore)) continue;
                ok++;
                var route = PolicePath.Find(network, p, dir, goal);
                float length = route.Count == 0 ? 1000f : 0f;
                for (int i = 0; i < route.Count; i++) length += Flat((i == 0 ? p : route[i - 1]) - route[i]);
                if (length < bestLength)
                {
                    bestLength = length;
                    best = p;
                    bestDir = dir;
                    free = true;
                }
            }
            bestDir.y = 0f;
            return free;
        }

        /// <summary>Saca una patrulla en una calle a 70–140 m del objetivo, fuera de la vista.</summary>
        public PoliceCar SpawnCar(bool tactical, Vector3? frisk, Vector3? spawnToward = null)
        {
            var template = tactical && tacticalTemplate ? tacticalTemplate : patrolTemplate;
            if (!template || !network || network.Lanes.Count == 0)
            {
                LastSpawnInfo = $"plantilla={(bool)template} red={(bool)network}";
                return null;
            }
            var goal = frisk ?? spawnToward ?? LastKnown;
            if (!FindRoadSpawn(goal, out var best, out var bestDir)) return null;
            var car = Instantiate(template, best + Vector3.up * 0.15f, Quaternion.LookRotation(bestDir.sqrMagnitude > 0.01f ? bestDir : Vector3.forward), transform);
            car.name = tactical ? "Camuflado" : "Patrulla";
            car.gameObject.SetActive(true);
            car.Dispatch(this, frisk);
            cars.Add(car);
            return car;
        }

        public void OnCarGone(PoliceCar car) => cars.Remove(car);

        static readonly List<(Vector3 point, Vector3 dir)> candidates = new(), backup = new();

        /// <summary>Para depurar: cómo fue la última búsqueda de sitio para una patrulla.</summary>
        public string LastSpawnInfo { get; private set; }

        bool Visible(Vector3 p)
        {
            if (!cam) return false;
            var v = cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0f && v.z < 160f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
        }

        // ---------- Cacheos ----------

        void FriskTick(float now)
        {
            if (now < nextFriskRoll) return;
            nextFriskRoll = now + 60f;
            if (now - lastFrisk < PoliceMath.FriskCooldown || cars.Count > 0) return;
            float daylight = WeatherSystem.Instance ? WeatherSystem.Instance.LastLook.Daylight : 1f;
            if (Random.value >= PoliceMath.FriskChance(daylight)) return;
            TryFrisk();
        }

        /// <summary>Manda una patrulla a cachear el grupo de una esquina cerca del jugador (también para tests).</summary>
        public bool TryFrisk()
        {
            var population = NpcPopulation.Instance;
            if (!population || !player) return false;
            NpcBrain pick = null;
            int n = 0;
            foreach (var b in population.Active)
            {
                if (!b || b.Dead || b.Role != NpcRole.Gang || b.Raider || !b.AtSpot) continue;
                float d = Flat(b.transform.position - player.position);
                if (d < 30f || d > 110f) continue;
                n++;
                if (Random.Range(0, n) == 0) pick = b;
            }
            if (!pick) return false;
            var car = SpawnCar(false, pick.transform.position);
            if (!car) return false;
            lastFrisk = Time.time;
            return true;
        }

        // ---------- Detención ----------

        /// <summary>Le detienen: fundido, calabozo y sale horas después sin armas y con menos dinero.</summary>
        public void Arrest()
        {
            if (Arresting || !player) return;
            StartCoroutine(ArrestRoutine());
        }

        IEnumerator ArrestRoutine()
        {
            Arresting = true;
            // Se buscan ahora (en los tests se añaden después de crear la policía).
            entry = player.GetComponent<VehicleEntry>();
            inventory = player.GetComponent<PlayerInventory>();
            vitals = player.GetComponent<PlayerVitals>();
            movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.Locked = true;
            Toast("¡Detenido!", 2f);
            StreetRep.OnArrested();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                fade = t;
                yield return null;
            }
            fade = 1f;

            if (entry && entry.IsDriving) entry.ExitVehicle();
            int fine = 0;
            if (inventory)
            {
                foreach (var def in ItemCatalog.All)
                    if (def.Kind is ItemKind.Weapon or ItemKind.Ammo or ItemKind.Goods) // armas, balas y lo que vendías
                        inventory.Items.Remove(def.Id, inventory.Items.Count(def.Id));
                inventory.Equip(null);
                fine = PoliceMath.JailFine(inventory.Money);
                inventory.SpendMoney(fine);
            }
            // Mientras no haya comisaría, sale donde reaparece al morir.
            if (vitals) vitals.ReturnToSpawn();
            var weather = WeatherSystem.Instance;
            if (weather) weather.SetHour(weather.Hour + PoliceMath.JailHours);
            RemoveAllUnits();
            Level = 0;
            Confirmed = false;
            lastPhase = PolicePhase.None;
            dispatchAt = -1f;
            jailText = $"Pasas {PoliceMath.JailHours:0} horas en el calabozo.\nTe quitan las armas, las balas y ${fine}.";

            yield return new WaitForSecondsRealtime(3f);
            if (movement) movement.Locked = false;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                fade = 1f - t;
                yield return null;
            }
            fade = 0f;
            jailText = null;
            Arresting = false;
        }

        /// <summary>Quita a toda la policía (tras la detención y en los tests).</summary>
        public void RemoveAllUnits()
        {
            foreach (var c in cars) if (c) Destroy(c.gameObject);
            cars.Clear();
            foreach (var o in officers) if (o) Destroy(o.gameObject);
            officers.Clear();
            if (helicopter) Destroy(helicopter.gameObject);
            helicopter = null;
        }

        void OnGUI()
        {
            UiTheme.Use();
            if (fade <= 0f) return;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.DrawTexture(new Rect(0, 0, UiTheme.ScreenW, UiTheme.ScreenH), Texture2D.whiteTexture);
            GUI.color = old;
            if (jailText == null) return;
            var big = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            var small = new GUIStyle(big) { fontSize = 18 };
            GUI.Label(new Rect(0, UiTheme.ScreenH / 2f - 70, UiTheme.ScreenW, 60), "DETENIDO", big);
            GUI.Label(new Rect(0, UiTheme.ScreenH / 2f, UiTheme.ScreenW, 60), jailText, small);
        }
    }
}
