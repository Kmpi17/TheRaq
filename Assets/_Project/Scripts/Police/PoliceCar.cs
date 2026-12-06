using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Patrulla (o coche camuflado de la unidad táctica) que conduce sola con <see cref="VehicleController.SetAutoInput"/>:
    /// <list type="bullet">
    /// <item>Lejos o sin verte, va por la red de calles (<see cref="PolicePath"/>); cerca y a la vista, directa.</item>
    /// <item>A pie: va hasta donde te vieron por última vez, para y bajan los dos agentes (<see cref="Deploy"/>).</item>
    /// <item>En coche: te persigue; si te paras y te cierra, bajan a detenerte. Si te vas con los agentes fuera, vuelven
    /// a subir (<see cref="Board"/>) y sigue.</item>
    /// <item>Cacheo (sin búsqueda): va a la esquina, bajan y registran al grupo; luego se van.</item>
    /// <item>Sin búsqueda: recoge a los agentes y se va; desaparece lejos y sin verse. Si matan a los dos, queda abandonada
    /// (se puede coger).</item>
    /// </list>
    /// Sirena y luces cuando hay búsqueda; con un coche robado a la vista, a veces lo reconoce.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class PoliceCar : MonoBehaviour
    {
        [SerializeField] Renderer[] redLights = new Renderer[0];
        [SerializeField] Renderer[] blueLights = new Renderer[0];
        [SerializeField] Light redGlow, blueGlow;
        [SerializeField] bool tactical;
        [SerializeField] int crewSize = 2;

        VehicleController vehicle;
        WantedSystem wanted;
        readonly List<NpcBrain> crew = new();
        List<Vector3> path = new();
        int pathIndex;
        float repathAt, stuckFor, reverseUntil, reverseSteer, recognizeRolled = -100f, leaveSince;
        Vector3 pathGoal, leaveGoal;
        Vector3? frisk;
        int boarded, lost;
        Vector3 searchGoal;
        float searchGoalUntil;
        bool hasSearchGoal;
        AudioSource siren;
        static AudioClip sirenClip;
        Camera cam;

        public bool Tactical => tactical;
        public bool Deployed { get; private set; }
        public bool Leaving { get; private set; }
        public bool Abandoned { get; private set; }
        public bool IsFrisk => frisk.HasValue;
        public IReadOnlyList<NpcBrain> Crew => crew;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(Renderer[] red, Renderer[] blue, Light redLight, Light blueLight, bool isTactical)
        {
            redLights = red;
            blueLights = blue;
            redGlow = redLight;
            blueGlow = blueLight;
            tactical = isTactical;
        }

        void Awake()
        {
            vehicle = GetComponent<VehicleController>();
            sirenClip ??= ProceduralSfx.SirenLoop();
            siren = gameObject.AddComponent<AudioSource>();
            siren.clip = sirenClip;
            siren.loop = true;
            siren.spatialBlend = 1f;
            siren.minDistance = 8f;
            siren.maxDistance = 140f;
            siren.rolloffMode = AudioRolloffMode.Linear;
            siren.dopplerLevel = 0.6f;
            siren.volume = 0.55f;
            siren.playOnAwake = false;
        }

        /// <summary>La manda <see cref="WantedSystem"/>: a por el jugador o, con <paramref name="friskPoint"/>, a cachear.</summary>
        public void Dispatch(WantedSystem system, Vector3? friskPoint)
        {
            wanted = system;
            frisk = friskPoint;
        }

        void OnDestroy()
        {
            if (wanted) wanted.OnCarGone(this);
        }

        void Update()
        {
            if (!wanted || Abandoned) return;
            if (!cam) cam = Camera.main;
            float now = Time.time;
            var player = wanted.Player;
            if (!player) return;
            crew.RemoveAll(c => !c);
            foreach (var c in crew.ToArray())
                if (c.Dead) { crew.Remove(c); lost++; }
            int level = wanted.Level;
            bool chasing = level > 0 && !Leaving;
            UpdateLights(now, chasing && PoliceMath.Siren(wanted.Phase, level), (chasing || frisk.HasValue) && !Leaving);

            if (Deployed)
            {
                vehicle.ClearAutoInput(); // sin conductor: frenado
                if (crew.Count == 0)
                {
                    if (lost > 0 && boarded == 0)
                    {
                        Abandon();
                        return;
                    }
                    // Han vuelto a subir: sigue (persecución) o se va.
                    Deployed = false;
                    if (level == 0) Leave();
                }
                return;
            }

            if (Leaving)
            {
                Drive(leaveGoal, 14f, false, now);
                float d = Flat(transform.position - player.position);
                if (d > 90f && !Visible(transform.position) || now - leaveSince > 60f && !Visible(transform.position)) Destroy(gameObject);
                return;
            }

            var entry = player.GetComponent<VehicleEntry>();
            bool playerDriving = entry && entry.IsDriving;
            if (level == 0)
            {
                if (frisk.HasValue)
                {
                    RecognizeStolen(player, playerDriving, now);
                    if (Flat(transform.position - frisk.Value) < 12f || AtRoadEnd(frisk.Value)) Deploy(frisk.Value);
                    else Drive(frisk.Value, 13f, false, now);
                    return;
                }
                Leave();
                return;
            }

            bool sees = SeesPlayer(player, out float dist);
            if (sees) wanted.Spotted(player.position);
            // Te han perdido: patrullan las calles de la zona de búsqueda (sin saber dónde estás) hasta que te ven.
            if (!sees && wanted.Phase == PolicePhase.Searching)
            {
                stoppedFor = 0f;
                Cruise(now);
                return;
            }
            hasSearchGoal = false;
            if (playerDriving)
            {
                var target = entry.CurrentVehicle;
                var tp = target.transform.position;
                if (sees && dist < 10f && Mathf.Abs(target.ForwardSpeed) < 1.5f)
                {
                    stoppedFor += Time.deltaTime;
                    if (stoppedFor > 1.5f) { Deploy(tp); return; }
                }
                else stoppedFor = 0f;
                var lead = sees ? tp + target.GetComponent<Rigidbody>().linearVelocity * 0.4f : wanted.LastKnown;
                Drive(lead, 27f, sees && dist < 55f, now);
                return;
            }
            stoppedFor = 0f;
            var goal = sees ? player.position : wanted.LastKnown;
            if (Flat(transform.position - goal) < (sees ? 14f : 18f) || AtRoadEnd(goal)) Deploy(goal);
            else Drive(goal, 20f, sees && dist < 45f, now);
        }

        float stoppedFor;

        /// <summary>Buscando: de un punto de la zona a otro, a velocidad de patrulla.</summary>
        void Cruise(float now)
        {
            if (!hasSearchGoal || now > searchGoalUntil || Flat(transform.position - searchGoal) < 12f)
            {
                searchGoal = wanted.PickSearchPoint();
                searchGoalUntil = now + 25f;
                hasSearchGoal = true;
            }
            Drive(searchGoal, 11f, false, now);
        }

        /// <summary>Hacia dónde va buscando (para tests y depurar).</summary>
        public Vector3? SearchGoal => hasSearchGoal ? searchGoal : null;

        void RecognizeStolen(Transform player, bool playerDriving, float now)
        {
            if (!playerDriving || now - recognizeRolled < 30f) return;
            var v = player.GetComponentInParent<VehicleController>();
            var carLock = v ? v.GetComponent<VehicleLock>() : null;
            if (!carLock || !carLock.Stolen || !SeesPlayer(player, out float d) || d > 30f) return;
            recognizeRolled = now;
            if (Random.value < PoliceMath.StolenRecognizeChance) wanted.Report(Crime.StolenCarSpotted, player.position, ReportSource.Police);
        }

        bool SeesPlayer(Transform player, out float dist)
        {
            dist = Vector3.Distance(transform.position, player.position);
            float daylight = WeatherSystem.Instance ? WeatherSystem.Instance.LastLook.Daylight : 1f;
            if (dist > PoliceMath.SightRange(daylight) + 15f) return false; // desde el coche se ve algo más lejos (faros)
            var eye = transform.position + Vector3.up * 1.5f;
            var target = player.position + Vector3.up * 1.2f;
            var mask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc));
            if (!Physics.Linecast(eye, target, out var hit, mask, QueryTriggerInteraction.Ignore)) return true;
            if (hit.collider.transform.IsChildOf(transform)) return true; // su propio coche (raro: el ojo va encima)
            var v = player.GetComponentInParent<VehicleController>();
            return v && hit.collider.transform.IsChildOf(v.transform);
        }

        // ---------- Conducir ----------

        void Drive(Vector3 goal, float cruise, bool direct, float now)
        {
            float dt = Time.deltaTime;
            Vector3 aim;
            float toGoal = Flat(goal - transform.position);
            if (direct || toGoal < 25f) aim = goal;
            else
            {
                if (path.Count == 0 || now > repathAt || Flat(pathGoal - goal) > 25f)
                {
                    path = wanted.Network ? PolicePath.Find(wanted.Network, transform.position, transform.forward, goal) : new List<Vector3>();
                    pathIndex = ClosestPathIndex();
                    repathAt = now + 3f;
                    pathGoal = goal;
                }
                // Se salta los puntos ya alcanzados y los que han quedado detrás (si no, da vueltas alrededor de uno).
                while (pathIndex < path.Count)
                {
                    var p = path[pathIndex];
                    float d = Flat(p - transform.position);
                    if (d < 5f || d < 25f && transform.InverseTransformPoint(p).z < 0f && pathIndex + 1 < path.Count) pathIndex++;
                    else break;
                }
                aim = pathIndex < path.Count ? path[pathIndex] : goal;
            }

            var local = transform.InverseTransformPoint(aim);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            // Lo que gira lo que viene después: frena antes de las esquinas.
            float ahead = Mathf.Abs(angle);
            if (!direct && pathIndex + 2 < path.Count)
            {
                var l2 = transform.InverseTransformPoint(path[pathIndex + 2]);
                ahead = Mathf.Max(ahead, Mathf.Abs(Mathf.Atan2(l2.x, l2.z) * Mathf.Rad2Deg));
            }
            float speed = vehicle.ForwardSpeed;
            float desired = Mathf.Lerp(cruise, 6f, Mathf.Clamp01(ahead / 70f));
            if (!direct) desired = Mathf.Min(desired, toGoal * 0.7f + 4f);
            float steer = Mathf.Clamp(angle / 28f, -1f, 1f);
            float throttle = Mathf.Clamp((desired - speed) * 0.25f, -1f, 1f);
            bool handbrake = Mathf.Abs(angle) > 75f && speed > 9f;

            // Atascado (contra una pared o un coche): marcha atrás un momento con el volante al revés.
            stuckFor = throttle > 0.3f && Mathf.Abs(speed) < 0.7f ? stuckFor + dt : 0f;
            // Lo que busca queda detrás y va despacio: cambio de sentido con marcha atrás (no le da el giro en la calle).
            // Después de cada marcha atrás, 2,5 s hacia delante girando (si no, solo daría marcha atrás).
            if (Mathf.Abs(angle) > 110f && Mathf.Abs(speed) < 4f && now >= reverseUntil + 2.5f)
            {
                reverseUntil = now + 1.4f;
                reverseSteer = -Mathf.Sign(angle);
            }
            if (stuckFor > 1.5f)
            {
                stuckFor = 0f;
                reverseUntil = now + 1.6f;
                reverseSteer = -Mathf.Sign(angle == 0f ? 1f : angle);
            }
            if (now < reverseUntil)
            {
                throttle = -0.8f;
                steer = reverseSteer;
                handbrake = false;
            }
            vehicle.SetAutoInput(new Vector2(steer, throttle), handbrake);
        }

        /// <summary>Ha llegado al final del camino por la calle y el objetivo está fuera de ella (un patio): bajan andando.</summary>
        bool AtRoadEnd(Vector3 goal) =>
            path.Count > 0 && Flat(path[path.Count - 1] - transform.position) < 10f && Flat(goal - transform.position) < 80f;

        /// <summary>Para depurar: el camino que sigue.</summary>
        public string DebugInfo => $"camino={path.Count} punto={pathIndex} " + (pathIndex < path.Count ? path[pathIndex].ToString() : "-") + (path.Count > 0 ? " fin=" + path[path.Count - 1] : "");

        int ClosestPathIndex()
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < path.Count; i++)
            {
                float d = Flat(path[i] - transform.position);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ---------- Agentes ----------

        void Deploy(Vector3 point)
        {
            if (Deployed) return;
            Deployed = true;
            boarded = 0;
            vehicle.ClearAutoInput();
            var population = NpcPopulation.Instance;
            if (!population) return;
            if (crew.Count > 0) return; // ya estaban fuera (no debería)
            if (vehicle) CarDoor.For(vehicle).Pulse(); // la puerta del conductor se abre y se cierra al bajar
            for (int i = 0; i < crewSize; i++)
            {
                var side = i == 0 ? -1f : 1f;
                var pos = transform.TransformPoint(new Vector3(side * 1.9f, 0.2f, 0.3f - i * 0.6f));
                var cop = population.SpawnPolice(pos, transform.eulerAngles.y + side * 90f, this, tactical);
                if (!cop) continue;
                crew.Add(cop);
                if (frisk.HasValue && wanted.Level == 0) cop.StartFrisk(point, Random.Range(16f, 22f));
            }
        }

        /// <summary>Un agente vuelve a subir (desaparece dentro del coche).</summary>
        public void Board(NpcBrain cop)
        {
            if (!crew.Remove(cop)) return;
            boarded++;
            if (vehicle) CarDoor.For(vehicle).Pulse();
            Destroy(cop.gameObject);
        }

        /// <summary>Se va: recoge a los agentes (vuelven solos) y se aleja.</summary>
        public void Leave()
        {
            if (Leaving || Abandoned) return;
            if (Deployed && crew.Count > 0) return; // espera a que suban (sus agentes se vuelven con el nivel a 0)
            Leaving = true;
            leaveSince = Time.time;
            frisk = null;
            var player = wanted ? wanted.Player : null;
            var away = player ? transform.position - player.position : transform.forward;
            away.y = 0f;
            leaveGoal = transform.position + (away.sqrMagnitude > 1f ? away.normalized : transform.forward) * 160f;
        }

        void Abandon()
        {
            Abandoned = true;
            vehicle.ClearAutoInput();
            UpdateLights(Time.time, false, false);
            if (wanted) wanted.OnCarGone(this);
        }

        // ---------- Luces y sirena ----------

        void UpdateLights(float now, bool chasing, bool lightsOnly)
        {
            // chasing: con sirena; lightsOnly: solo las luces (cacheos, avisos leves, buscando en silencio).
            bool on = chasing || lightsOnly;
            bool redPhase = Mathf.Repeat(now * 2.5f, 1f) < 0.5f;
            foreach (var r in redLights) if (r) r.enabled = on && redPhase;
            foreach (var r in blueLights) if (r) r.enabled = on && !redPhase;
            if (redGlow) redGlow.enabled = on && redPhase;
            if (blueGlow) blueGlow.enabled = on && !redPhase;
            bool sound = chasing && !Deployed;
            if (sound && !siren.isPlaying)
            {
                siren.time = Random.Range(0f, sirenClip.length * 0.9f);
                siren.Play();
            }
            else if (!sound && siren.isPlaying) siren.Stop();
        }

        bool Visible(Vector3 p)
        {
            if (!cam) return false;
            var v = cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0f && v.z < 160f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
