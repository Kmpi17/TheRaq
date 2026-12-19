using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Medición de rendimiento en la escena real (se lanza a mano, con la escena generada): recorre el mapa a pie y "en
    /// coche" (el jugador se mueve a 20 m/s por las calles grandes) de día y de noche, y por tramo da el tiempo por
    /// fotograma (media, p95 y máximo), lo que se lleva cada sistema (scripts, física, render, culling), las llamadas
    /// de dibujo y cuánta gente hay a menos de 60 m. Salida: &lt;proyecto&gt;/ingame/rendimiento/&lt;GTACHIRAQ_CAPTURA&gt;/informe.txt.
    /// Los números de batchmode no son los del editor (sin la vista Scene ni el inspector), pero sirven para comparar
    /// antes y después.
    /// </summary>
    [Explicit("Medición de rendimiento: se lanza a mano")]
    [Category("Capturas")]
    public class PerformancePlayTests
    {
        GameObject player;
        WeatherSystem weather;
        NpcPopulation population;
        readonly StringBuilder report = new();
        double lastGpuMs;
        readonly FrameTiming[] timing = new FrameTiming[1];

        static readonly string[] Markers =
        {
            "BehaviourUpdate", "LateBehaviourUpdate", "FixedBehaviourUpdate", "Physics.Simulate", "Physics.Processing",
            "PreLateUpdate.DirectorUpdateAnimationBegin", "Camera.Render", "RenderPipelineManager.DoRenderLoop_Internal()",
            "CullScriptable", "Inl_CullScriptable", "Shadows.Draw", "PostLateUpdate.FinishFrameRendering", "NavMeshManager",
            "AI.NavMeshUpdate", "Gfx.WaitForPresentOnGfxThread",
        };

        [UnityTest, Timeout(1800000)]
        public IEnumerator MeasureRoute()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            string outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "rendimiento", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            weather = Object.FindAnyObjectByType<WeatherSystem>();
            population = Object.FindAnyObjectByType<NpcPopulation>();
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            var movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.enabled = false;
            var cc = player.GetComponent<CharacterController>();

            report.AppendLine($"Escena: {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length} renderers, " +
                $"{Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length} luces, " +
                $"{Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length} colliders, " +
                $"{Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Length} scripts; " +
                $"cámara a {Camera.main.farClipPlane} m");
            report.AppendLine();

            // A/B en el mismo sitio: con y sin carga por zonas (sin gente ni tráfico nuevos, para que solo cambie eso).
            var streaming = Object.FindAnyObjectByType<WorldStreaming>();
            if (weather) weather.SetHour(13f);
            if (population) population.AutoSpawn = false;
            if (population) population.Clear();
            foreach (var (label, spot) in new[] { ("inicio", new Vector3(-10f, 0.2f, -71.5f)), ("avenida", new Vector3(110f, 0.2f, 0f)), ("plaza_norte", new Vector3(40f, 0.2f, 430f)) })
            {
                if (streaming) streaming.Paused = true;
                yield return Segment($"ab_{label}_sin_carga", 8f, cc, t => spot);
                if (streaming) streaming.Paused = false;
                yield return Segment($"ab_{label}_con_carga", 8f, cc, t => spot);
            }
            if (population) population.AutoSpawn = true;

            // A/B de los personajes (2026-11-29): con la versión ligera de lejos (LODGroup del personaje de Blender) y
            // con todos a la entera, en el mismo sitio y con la misma gente.
            // Primero se llena la plaza y luego se congela la población, para que los dos tramos tengan la misma gente.
            yield return Segment("ab_gente_llenar", 6f, cc, t => new Vector3(40f, 0.2f, 430f));
            static void ForceCharacterLod(int level)
            {
                foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (g.name == "CuerpoPS2") g.ForceLOD(level);
            }
            if (population) population.AutoSpawn = false;
            yield return Segment("ab_gente_lod", 10f, cc, t => new Vector3(40f, 0.2f, 430f));
            ForceCharacterLod(0);
            yield return Segment("ab_gente_sin_lod", 10f, cc, t => new Vector3(40f, 0.2f, 430f));
            ForceCharacterLod(-1);
            if (population) population.AutoSpawn = true;

            // Día.
            yield return Segment("dia_a_pie_inicio", 12f, cc, t => new Vector3(-10f, 0.2f, -71.5f));
            // En coche (20 m/s): calle sur hacia el oeste, la calle x = −110 hacia el norte y el bulevar al este.
            var route = new[]
            {
                new Vector3(95f, 0.2f, -80f), new Vector3(-110f, 0.2f, -80f), new Vector3(-110f, 0.2f, 395f), new Vector3(100f, 0.2f, 395f),
            };
            yield return Segment("dia_en_coche", Length(route) / 20f, cc, t => Along(route, t * 20f));
            yield return Segment("dia_a_pie_plaza_norte", 12f, cc, t => new Vector3(40f, 0.2f, 430f));
            yield return Segment("dia_a_pie_avenida", 12f, cc, t => new Vector3(110f, 0.2f, 0f));

            // Noche.
            if (weather) weather.SetHour(23f);
            yield return Segment("noche_a_pie_inicio", 12f, cc, t => new Vector3(-10f, 0.2f, -71.5f));
            var back = route.Reverse().ToArray();
            yield return Segment("noche_en_coche", Length(back) / 20f, cc, t => Along(back, t * 20f));

            File.WriteAllText(Path.Combine(outDir, "informe.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        /// <summary>
        /// Los cuatro pisos trap por dentro, de noche y con su gente (2026-12-14), contra la calle de noche: en el cuarto
        /// más grande y en la puerta del pasillo del piso. Las luces con sombras son lo que más podría pesar.
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator MeasureTrapFlats()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            string outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "rendimiento", folder);
            Directory.CreateDirectory(outDir);
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            var health = player.GetComponent<Health>();
            health.Damaged += _ => health.Heal(1000f); // le ven dentro: que no le maten a mitad
            weather = Object.FindAnyObjectByType<WeatherSystem>();
            population = Object.FindAnyObjectByType<NpcPopulation>();
            weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            weather.SetHour(23f);
            player.GetComponent<PlayerMovement>().enabled = false;
            var cc = player.GetComponent<CharacterController>();
            yield return Segment("noche_calle_inicio", 10f, cc, t => new Vector3(-10f, 0.2f, -71.5f));
            yield return Segment("noche_calle_avenida", 10f, cc, t => new Vector3(110f, 0.2f, 0f));
            foreach (var flat in Object.FindObjectsByType<TrapFlat>(FindObjectsSortMode.None).OrderBy(f => f.Kind))
            {
                var big = flat.Spaces.Skip(1).OrderByDescending(r => r.width * r.height).First().center;
                var hall = flat.transform.TransformPoint(new Vector3(0f, 0.05f, flat.Spaces[0].yMin + 1.5f));
                var room = flat.transform.TransformPoint(new Vector3(big.x, 0.05f, big.y));
                yield return Segment($"piso_{flat.Kind}_pasillo", 8f, cc, t => hall);
                yield return Segment($"piso_{flat.Kind}_cuarto_grande", 8f, cc, t => room);
            }
            File.WriteAllText(Path.Combine(outDir, "informe_pisos.txt"), report.ToString());
        }

        /// <summary>
        /// La tienda de licores de la franja (#79): desde la acera de enfrente, vacía, llena (tres clientes puestos a mano,
        /// el máximo de ese tipo) y llena sin dibujar la calle, de día y de noche. La cámara va fija en la puerta mirando al mostrador y dibuja a
        /// 1920 × 1080 sin VSync. Se lanza <b>sin</b> <c>-batchmode</c>: con él, el tiempo de GPU sale 0. Objetivo: 8 ms.
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator MeasureShop()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            string outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "rendimiento", folder);
            Directory.CreateDirectory(outDir);
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            weather = Object.FindAnyObjectByType<WeatherSystem>();
            population = Object.FindAnyObjectByType<NpcPopulation>();
            weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            player.GetComponent<PlayerMovement>().enabled = false;
            Object.FindAnyObjectByType<ThirdPersonCamera>().enabled = false;
            var cc = player.GetComponent<CharacterController>();
            var shop = Object.FindObjectsByType<ShopRobbery>(FindObjectsSortMode.None)
                .OrderBy(r => Vector3.Distance(r.transform.position, new Vector3(89f, 0f, 93f))).First().GetComponent<ShopInterior>();
            var root = shop.transform;
            float doorX = root.Find("Dintel").localPosition.x;
            var service = root.Find("Interior/PuntoMostrador").position;

            var streaming = WorldStreaming.Instance;
            int vSync = QualitySettings.vSyncCount, frameRate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var cam = Camera.main;
            var screen = new RenderTexture(1920, 1080, 24, RenderTextureFormat.DefaultHDR);
            cam.targetTexture = screen;
            report.AppendLine($"Tienda de licores de la franja a {screen.width} × {screen.height}, sin VSync; {SystemInfo.graphicsDeviceName}");
            report.AppendLine($"  luces {shop.Lamps.Count} ({shop.Lamps.Count(l => l.shadows != LightShadows.None)} con sombra), piezas de detalle {shop.Detail.Count}");
            report.AppendLine();

            var customers = new List<NpcBrain>();
            try
            {
                foreach (var (label, hour) in new[] { ("dia", 13f), ("noche", 21f) })
                {
                    weather.SetHour(hour);
                    LookFrom(cam, root.TransformPoint(new Vector3(doorX, 1.7f, -14f)), root.TransformPoint(new Vector3(doorX, 1.4f, 0f)));
                    yield return Segment($"tienda_{label}_acera_enfrente", 8f, cc, t => root.TransformPoint(new Vector3(doorX, 0.2f, -14f)));
                    LookFrom(cam, root.TransformPoint(new Vector3(doorX, 1.9f, 0.5f)), service + Vector3.up * 1.1f);
                    yield return Segment($"tienda_{label}_vacia", 8f, cc, t => service);
                    var away = (root.TransformPoint(new Vector3(doorX, 0f, 1f)) - service) / 4f;
                    for (int i = 0; i < 3; i++)
                    {
                        var c = population.Spawn(Faction.None, NpcRole.Civilian, false, service + away * (i + 1) + root.right * (i % 2 == 0 ? 0.7f : -0.7f), false, default, root.eulerAngles.y);
                        c.enabled = false; // quietos donde se les pone
                        if (c.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent)) agent.enabled = false;
                        customers.Add(c);
                    }
                    yield return Segment($"tienda_{label}_llena", 12f, cc, t => service);
                    // Lo mismo sin dibujar la calle de detrás: la diferencia es lo que cuesta el mundo y no la sala.
                    streaming.enabled = false;
                    cam.farClipPlane = 12f;
                    yield return Segment($"tienda_{label}_llena_sin_calle", 12f, cc, t => service);
                    streaming.enabled = true;
                    foreach (var c in customers) Object.Destroy(c.gameObject);
                    customers.Clear();
                }
            }
            finally
            {
                if (cam) cam.targetTexture = null;
                screen.Release();
                QualitySettings.vSyncCount = vSync;
                Application.targetFrameRate = frameRate;
            }
            File.WriteAllText(Path.Combine(outDir, "informe_tiendas.txt"), report.ToString());
            Assert.Greater(lastGpuMs, 0.0, "sin tiempo de GPU: lánzalo sin -batchmode y con Frame Timing Stats activado en la copia");
        }

        static void LookFrom(Camera cam, Vector3 from, Vector3 at) => cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));

        /// <summary>
        /// Graba con el Profiler unos segundos en sitios típicos (a pie con gente, en coche, de noche) y guarda los
        /// .raw en ingame/rendimiento/&lt;GTACHIRAQ_CAPTURA&gt;/perfil_*.raw. Luego <c>GTAChiraq.Editor.ProfileDump.Dump</c>
        /// los vuelca a texto: qué se lleva el tiempo y qué genera basura, función a función.
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator ProfileHotspots()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            string outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "rendimiento", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            weather = Object.FindAnyObjectByType<WeatherSystem>();
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            if (weather) weather.SetHour(13f);
            var movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.enabled = false;
            var cc = player.GetComponent<CharacterController>();

            var route = new[] { new Vector3(95f, 0.2f, -80f), new Vector3(-110f, 0.2f, -80f), new Vector3(-110f, 0.2f, 395f) };
            var plan = new (string name, System.Func<float, Vector3> path, float hour)[]
            {
                ("plaza_norte", t => new Vector3(40f, 0.2f, 430f), 13f),
                ("en_coche", t => Along(route, 8f + t * 20f), 13f),
                ("noche_inicio", t => new Vector3(-10f, 0.2f, -71.5f), 23f),
            };
            foreach (var (name, path, hour) in plan)
            {
                if (weather) weather.SetHour(hour);
                float warm = Time.realtimeSinceStartup + 6f;
                Place(cc, path(0f));
                while (Time.realtimeSinceStartup < warm) { Place(cc, path(0f)); yield return null; }

                UnityEngine.Profiling.Profiler.maxUsedMemory = 512 * 1024 * 1024;
                UnityEngine.Profiling.Profiler.logFile = Path.Combine(outDir, $"perfil_{name}");
                UnityEngine.Profiling.Profiler.enableBinaryLog = true;
                UnityEngine.Profiling.Profiler.enabled = true;
                float start = Time.time;
                while (Time.time - start < 5f)
                {
                    Place(cc, path(Time.time - start));
                    yield return null;
                }
                UnityEngine.Profiling.Profiler.enabled = false;
                UnityEngine.Profiling.Profiler.enableBinaryLog = false;
                UnityEngine.Profiling.Profiler.logFile = "";
                yield return null;
            }
        }

        IEnumerator Segment(string name, float seconds, CharacterController cc, System.Func<float, Vector3> path)
        {
            // Un par de segundos para que la población y el tráfico se pongan al día, sin medir.
            float warm = Time.realtimeSinceStartup + 2f;
            Place(cc, path(0f));
            while (Time.realtimeSinceStartup < warm) yield return null;

            var recorders = new Dictionary<string, ProfilerRecorder>();
            foreach (var m in Markers)
            {
                var r = ProfilerRecorder.StartNew(ProfilerCategory.Internal, m, 1);
                recorders[m] = r;
            }
            var cpuMain = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
            var cpuRender = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Render Thread Frame Time");
            double mainSum = 0, renderSum = 0, gpuSum = 0;
            int gpuFrames = 0;
            var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");

            var frames = new List<float>();
            var sums = Markers.ToDictionary(m => m, _ => 0.0);
            double batchSum = 0, setPassSum = 0, triSum = 0, gcSum = 0;
            int nearSum = 0, nearMin = int.MaxValue, activeSum = 0;
            float start = Time.time;
            float last = Time.realtimeSinceStartup;
            yield return null;
            while (Time.time - start < seconds)
            {
                Place(cc, path(Time.time - start));
                yield return null;
                float now = Time.realtimeSinceStartup;
                frames.Add((now - last) * 1000f);
                last = now;
                foreach (var m in Markers)
                    if (recorders[m].Valid) sums[m] += recorders[m].LastValue / 1e6;
                mainSum += cpuMain.LastValue / 1e6;
                renderSum += cpuRender.LastValue / 1e6;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0.0)
                {
                    gpuSum += timing[0].gpuFrameTime;
                    gpuFrames++;
                }
                batchSum += batches.LastValue;
                setPassSum += setPass.LastValue;
                triSum += tris.LastValue;
                gcSum += gcAlloc.LastValue;
                int near = 0;
                if (population)
                    foreach (var b in population.Active)
                        if (b && !b.Dead && Vector3.Distance(b.transform.position, player.transform.position) < 60f) near++;
                nearSum += near;
                nearMin = Mathf.Min(nearMin, near);
                activeSum += population ? population.Active.Count : 0;
            }
            int n = Mathf.Max(1, frames.Count);
            lastGpuMs = gpuSum / Mathf.Max(1, gpuFrames);
            var sorted = frames.OrderBy(f => f).ToList();
            float avg = frames.Count > 0 ? frames.Average() : 0f;
            float p95 = sorted.Count > 0 ? sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * 0.95f))] : 0f;
            float max = sorted.Count > 0 ? sorted[^1] : 0f;
            report.AppendLine($"## {name} ({frames.Count} fotogramas)");
            report.AppendLine($"  fotograma: media {avg:F1} ms ({1000f / Mathf.Max(0.01f, avg):F0} fps), p95 {p95:F1} ms, máx {max:F1} ms, tirones > 50 ms: {frames.Count(f => f > 50f)}");
            report.AppendLine($"  CPU hilo principal {mainSum / n:F1} ms{(cpuMain.Valid ? "" : " (no disponible)")}, CPU hilo de render {renderSum / n:F1} ms{(cpuRender.Valid ? "" : " (no disponible)")}, GPU {lastGpuMs:F1} ms{(gpuFrames > 0 ? "" : " (no disponible)")}");
            report.AppendLine($"  batches {batchSum / n:F0}, setpass {setPassSum / n:F0}, triángulos {triSum / n / 1000:F0} k, GC {gcSum / n / 1024:F1} KB/fotograma");
            report.AppendLine($"  NPC a < 60 m: media {(float)nearSum / n:F1}, mínimo {nearMin}; NPC activos: media {(float)activeSum / n:F1}; coches: {(Object.FindAnyObjectByType<TrafficPopulation>() is { } tp ? tp.ActiveCount : 0)}");
            int on = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.enabled);
            report.AppendLine($"  renderers encendidos al final del tramo: {on}; cámara a {Camera.main.farClipPlane:F0} m");
            foreach (var m in Markers.Where(m => recorders[m].Valid && sums[m] > 0.0).OrderByDescending(m => sums[m]))
                report.AppendLine($"  {m}: {sums[m] / n:F2} ms");
            report.AppendLine();
            foreach (var r in recorders.Values) r.Dispose();
            cpuMain.Dispose();
            cpuRender.Dispose();
            batches.Dispose();
            setPass.Dispose();
            tris.Dispose();
            gcAlloc.Dispose();
        }

        void Place(CharacterController cc, Vector3 p)
        {
            if (cc) cc.enabled = false;
            player.transform.position = p;
            if (cc) cc.enabled = true;
        }

        static float Length(Vector3[] pts)
        {
            float l = 0f;
            for (int i = 1; i < pts.Length; i++) l += Vector3.Distance(pts[i - 1], pts[i]);
            return l;
        }

        static Vector3 Along(Vector3[] pts, float d)
        {
            for (int i = 1; i < pts.Length; i++)
            {
                float seg = Vector3.Distance(pts[i - 1], pts[i]);
                if (d <= seg)
                {
                    var p = Vector3.Lerp(pts[i - 1], pts[i], d / seg);
                    return p;
                }
                d -= seg;
            }
            return pts[^1];
        }
    }
}
