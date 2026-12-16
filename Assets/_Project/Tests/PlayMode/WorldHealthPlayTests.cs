using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Revisión automática de la escena real: deja la escena funcionando en varios sitios y horas, con gente y tráfico
    /// normales, y apunta lo raro que encuentra, para saber qué arreglar sin tener que jugar a mano:
    /// gente atascada, fuera de la malla, metida en paredes, una encima de otra o con los pies flotando o hundidos;
    /// tráfico parado o coches encajados; coches aparcados volcados, que se mueven solos o que se caen del mundo; y una
    /// prueba de conducción con un coche normal. Salida: &lt;proyecto&gt;/ingame/salud/&lt;GTACHIRAQ_CAPTURA&gt;/informe.txt
    /// y una foto de cada problema distinto (los primeros).
    /// </summary>
    [Explicit("Revisión del mundo: se lanza a mano")]
    [Category("Capturas")]
    public class WorldHealthPlayTests
    {
        const int Width = 1280, Height = 720, MaxShots = 10;
        const float Sample = 0.5f;

        string outDir;
        Camera cam;
        GameObject player;
        NpcPopulation population;
        WeatherSystem weather;

        sealed class Issue
        {
            public string Kind, Detail, Where;
            public Vector3 Position;
            public int Count;
        }

        readonly Dictionary<string, Issue> issues = new();
        readonly Dictionary<NpcBrain, List<(float t, Vector3 p)>> tracks = new();
        readonly Dictionary<(NpcBrain, NpcBrain), int> overlaps = new();
        readonly Dictionary<NpcBrain, int> floating = new(), sinking = new(), inside = new();
        readonly Dictionary<VehicleController, Vector3> parkedStart = new();
        int samples, npcSamples, trafficSamples;
        string where;

        static readonly (string name, Vector3 pos, float hour)[] Spots =
        {
            ("calle_central", new Vector3(-10f, 0.2f, -71.5f), 13f),
            ("negocios", new Vector3(60f, 0.2f, 71.5f), 18f),
            ("kessler", new Vector3(242f, 0.2f, 30f), 15f),
            ("dunmore", new Vector3(40f, 0.2f, 194f), 12f),
            ("calle_central_noche", new Vector3(-10f, 0.2f, -71.5f), 22.5f),
        };

        [UnityTest, Timeout(900000)]
        public IEnumerator CheckWorld()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "salud", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            population = Object.FindAnyObjectByType<NpcPopulation>();
            weather = Object.FindAnyObjectByType<WeatherSystem>();
            cam = Camera.main;
            var follow = cam.GetComponent<ThirdPersonCamera>();
            if (follow) follow.enabled = false;
            var wanted = Object.FindAnyObjectByType<WantedSystem>();
            if (wanted) wanted.Frisks = false;
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);

            // Los coches aparcados al empezar: luego se mira si se han movido solos o volcado.
            foreach (var v in Object.FindObjectsByType<VehicleController>(FindObjectsSortMode.None))
                if (!v.GetComponent<PoliceCar>() && !v.GetComponent<TrafficCar>()) parkedStart[v] = v.transform.position; // los del tráfico circulan

            var timing = new StringBuilder();
            foreach (var (name, pos, hour) in Spots)
            {
                where = name;
                if (weather) weather.SetHour(hour);
                population.Clear();
                tracks.Clear();
                MovePlayer(pos);
                float start = Time.realtimeSinceStartup;
                for (float t = 0f; t < 50f; t += Sample)
                {
                    yield return Wait(Sample);
                    if (t > 4f) Check(); // los primeros segundos aparecen y se colocan
                }
                timing.AppendLine($"{name}: {Time.realtimeSinceStartup - start:0} s reales, {population.Active.Count} NPC, {Object.FindObjectsByType<TrafficCar>(FindObjectsSortMode.None).Length} coches de tráfico activos");
            }

            CheckParked();
            yield return DriveTest();

            // Informe y fotos.
            var report = new StringBuilder();
            report.AppendLine($"Revisión del mundo: {samples} muestras ({npcSamples} de NPC, {trafficSamples} de tráfico).");
            report.Append(timing);
            report.AppendLine();
            var sorted = issues.Values.OrderByDescending(i => i.Count).ToList();
            report.AppendLine($"Problemas distintos: {sorted.Count}");
            foreach (var g in sorted.GroupBy(i => i.Kind).OrderByDescending(g => g.Sum(i => i.Count)))
                report.AppendLine($"  {g.Key}: {g.Count()} sitios, {g.Sum(i => i.Count)} veces");
            report.AppendLine();
            int shot = 0;
            foreach (var i in sorted)
            {
                string file = "";
                if (shot < MaxShots && !i.Kind.StartsWith("conduccion"))
                {
                    file = $"{++shot:00}_{i.Kind}";
                    Shot(file, i.Position);
                }
                report.AppendLine($"[{i.Kind}] x{i.Count} en {i.Where} {i.Position:F1} {i.Detail} {(file != "" ? "→ " + file + ".ppm" : "")}");
            }
            File.WriteAllText(Path.Combine(outDir, "informe.txt"), report.ToString());
            Debug.Log("[Salud] " + report);
        }

        // ---------- Comprobaciones ----------

        void Check()
        {
            samples++;
            float now = Time.time;
            var npcs = population.Active.Where(b => b && b.isActiveAndEnabled && !b.Dead).ToList();
            int blockMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc) | (1 << GameLayers.Vehicle));
            foreach (var b in npcs)
            {
                npcSamples++;
                var p = b.transform.position;
                // Atascado: quiere ir a algún sitio y en 6 s no se ha movido.
                if (!tracks.TryGetValue(b, out var track)) tracks[b] = track = new List<(float, Vector3)>();
                track.Add((now, p));
                track.RemoveAll(e => now - e.t > 6.5f);
                var agent = b.GetComponent<NavMeshAgent>();
                bool wantsToMove = agent && agent.enabled && agent.isOnNavMesh && agent.hasPath && agent.remainingDistance > 1.5f;
                if (wantsToMove && track.Count > 0 && now - track[0].t > 5.9f && Flat(p - track[0].p) < 0.4f)
                {
                    Add("npc_atascado", p, $"{b.name} {b.Current} quedan {agent.remainingDistance:0} m");
                    track.Clear();
                }
                // Fuera de la malla.
                if (agent && agent.enabled && !agent.isOnNavMesh) Add("npc_fuera_de_malla", p, $"{b.name} {b.Current}");
                if (p.y < -2f) Add("npc_bajo_el_suelo", p, b.name);
                // Metido en una pared o en un objeto.
                if (Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.4f, 0.14f, blockMask, QueryTriggerInteraction.Ignore))
                    Count(inside, b, 4, "npc_dentro_de_algo", p, $"{b.name} {b.Current}");
                else inside.Remove(b);
                // Pies: los tobillos deben quedar a ras de suelo.
                if (!b.Cowering)
                {
                    float gap = FootGap(b, blockMask);
                    if (gap > 0.25f) Count(floating, b, 4, "npc_pies_flotando", p, $"{b.name} {b.Current} {gap:0.00} m");
                    else floating.Remove(b);
                    if (gap < -0.12f && gap > -5f) Count(sinking, b, 4, "npc_pies_hundidos", p, $"{b.name} {b.Current} {gap:0.00} m");
                    else sinking.Remove(b);
                }
            }
            // Dos personas en el mismo sitio.
            for (int i = 0; i < npcs.Count; i++)
                for (int j = i + 1; j < npcs.Count; j++)
                {
                    var key = (npcs[i], npcs[j]);
                    if (Flat(npcs[i].transform.position - npcs[j].transform.position) < 0.4f)
                    {
                        overlaps.TryGetValue(key, out int n);
                        overlaps[key] = ++n;
                        if (n == 6) Add("npc_uno_encima_de_otro", npcs[i].transform.position, $"{npcs[i].name} {npcs[i].Current} / {npcs[j].name} {npcs[j].Current}");
                    }
                    else overlaps.Remove(key);
                }

            // Tráfico.
            var cars = Object.FindObjectsByType<TrafficCar>(FindObjectsSortMode.None).Where(c => c.isActiveAndEnabled).ToList();
            foreach (var c in cars)
            {
                trafficSamples++;
                if (c.BlockedSeconds > 25f && !c.Wrecked) Add("trafico_parado", c.transform.position, c.DebugState);
            }
            for (int i = 0; i < cars.Count; i++)
                for (int j = i + 1; j < cars.Count; j++)
                    if (Flat(cars[i].transform.position - cars[j].transform.position) < 2.2f)
                        Add("trafico_coches_encajados", cars[i].transform.position, $"{cars[i].DebugState} / {cars[j].DebugState}");
            foreach (var v in parkedStart.Keys)
                if (v && v.isActiveAndEnabled)
                    foreach (var c in cars)
                        if (Flat(c.transform.position - v.transform.position) < 2f && Mathf.Abs(c.transform.position.y - v.transform.position.y) < 1.5f)
                            Add("trafico_atraviesa_aparcado", c.transform.position, $"{v.name} {c.DebugState}");
        }

        void CheckParked()
        {
            foreach (var (v, start) in parkedStart)
            {
                if (!v) continue;
                var p = v.transform.position;
                if (p.y < -3f) Add("coche_caido_del_mundo", start, v.name);
                else if (v.transform.up.y < 0.6f) Add("coche_volcado", p, $"{v.name} inclinación {Vector3.Angle(v.transform.up, Vector3.up):0}°");
                else if (Flat(p - start) > 0.5f && !v.HasDriver) Add("coche_aparcado_se_ha_movido", p, $"{v.name} {Flat(p - start):0.0} m");
            }
        }

        /// <summary>Un coche normal por la calle central: acelera, frena, giros, un volantazo. Apunta vuelcos y saltos.</summary>
        IEnumerator DriveTest()
        {
            where = "prueba_conduccion";
            population.Clear();
            var start = new Vector3(-60f, 0.5f, -76f);
            MovePlayer(start + new Vector3(0f, 0f, 6f));
            var car = parkedStart.Keys.Where(v => v)
                .OrderBy(v => Flat(v.transform.position - start)).FirstOrDefault();
            if (!car) yield break;
            var body = car.GetComponent<Rigidbody>();
            car.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 90f, 0f));
            body.position = start;
            body.rotation = car.transform.rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            yield return Wait(1f);
            var log = new StringBuilder();
            float maxRoll = 0f, maxPitch = 0f, maxSpeed = 0f, maxAir = 0f;
            (float until, Vector2 input, bool brake, string phase)[] plan =
            {
                (6f, new Vector2(0f, 1f), false, "acelera"),
                (8f, new Vector2(0f, -1f), false, "frena"),
                (11f, new Vector2(0.6f, 0.7f), false, "curva"),
                (14f, new Vector2(-1f, 1f), false, "volantazo"),
                (16f, new Vector2(1f, 0.4f), true, "freno de mano"),
                (19f, new Vector2(0f, 0f), false, "suelta"),
            };
            float t0 = Time.time;
            foreach (var step in plan)
            {
                while (Time.time - t0 < step.until)
                {
                    car.SetAutoInput(step.input, step.brake);
                    var e = car.transform.eulerAngles;
                    float roll = Mathf.Abs(Mathf.DeltaAngle(0f, e.z)), pitch = Mathf.Abs(Mathf.DeltaAngle(0f, e.x));
                    maxRoll = Mathf.Max(maxRoll, roll);
                    maxPitch = Mathf.Max(maxPitch, pitch);
                    maxSpeed = Mathf.Max(maxSpeed, body.linearVelocity.magnitude);
                    if (Physics.Raycast(car.transform.position + Vector3.up, Vector3.down, out var hit, 10f, ~(1 << GameLayers.Vehicle), QueryTriggerInteraction.Ignore))
                        maxAir = Mathf.Max(maxAir, car.transform.position.y - hit.point.y);
                    yield return new WaitForFixedUpdate();
                }
                log.AppendLine($"  {step.phase}: v={body.linearVelocity.magnitude * 3.6f:0} km/h pos={car.transform.position:F1} balanceo={Mathf.DeltaAngle(0f, car.transform.eulerAngles.z):0}°");
            }
            car.ClearAutoInput();
            log.Insert(0, $"máx {maxSpeed * 3.6f:0} km/h, balanceo máx {maxRoll:0}°, cabeceo máx {maxPitch:0}°, altura máx sobre el suelo {maxAir:0.00} m\n");
            File.WriteAllText(Path.Combine(outDir, "conduccion.txt"), log.ToString());
            if (car.transform.up.y < 0.6f) Add("conduccion_vuelca", car.transform.position, log.ToString());
            if (maxRoll > 25f) Add("conduccion_balanceo_excesivo", car.transform.position, $"{maxRoll:0}°");
            if (maxAir > 1.2f) Add("conduccion_salta", car.transform.position, $"{maxAir:0.00} m");
        }

        // ---------- Ayudas ----------

        static float FootGap(NpcBrain b, int mask)
        {
            float best = float.MaxValue;
            foreach (var t in b.GetComponentsInChildren<Transform>())
            {
                if (t.name != "TobilloIzq" && t.name != "TobilloDer") continue;
                if (!Physics.Raycast(t.position + Vector3.up * 0.6f, Vector3.down, out var hit, 3f, mask, QueryTriggerInteraction.Ignore)) continue;
                best = Mathf.Min(best, t.position.y - hit.point.y - 0.08f); // el tobillo va ~8 cm sobre la suela
            }
            return best == float.MaxValue ? 0f : best;
        }

        void Count(Dictionary<NpcBrain, int> map, NpcBrain b, int needed, string kind, Vector3 p, string detail)
        {
            map.TryGetValue(b, out int n);
            map[b] = ++n;
            if (n == needed) Add(kind, p, detail);
        }

        void Add(string kind, Vector3 p, string detail)
        {
            string key = $"{kind}@{Mathf.Round(p.x / 6f)},{Mathf.Round(p.z / 6f)}";
            if (!issues.TryGetValue(key, out var i)) issues[key] = i = new Issue { Kind = kind, Position = p, Detail = detail, Where = where };
            i.Count++;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        void MovePlayer(Vector3 p)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = p;
            cc.enabled = true;
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        void Shot(string file, Vector3 at)
        {
            var from = at + new Vector3(4f, 3f, -5f);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at + Vector3.up - from));
            var rt = RenderTexture.GetTemporary(Width, Height, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            Object.Destroy(tex);
            using var f = File.Create(Path.Combine(outDir, file + ".ppm"));
            var header = Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
            f.Write(header, 0, header.Length);
            var row = new byte[Width * 3];
            for (int y = Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < Width; x++)
                {
                    var c = px[y * Width + x];
                    row[x * 3] = c.r;
                    row[x * 3 + 1] = c.g;
                    row[x * 3 + 2] = c.b;
                }
                f.Write(row, 0, row.Length);
            }
        }
    }
}
