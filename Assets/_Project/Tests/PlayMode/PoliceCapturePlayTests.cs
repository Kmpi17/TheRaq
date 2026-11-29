using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Capturas de la policía en la escena de verdad (docs/npcs/policia.md): la patrulla que llega y aparca, los agentes
    /// dando el alto, las luces de noche, el coche camuflado, una persecución en coche, el helicóptero con el foco y un
    /// cacheo en una esquina. Además de la imagen, cada vista deja un .txt con el estado de coches y agentes.
    /// Salida: &lt;proyecto&gt;/ingame/policia/&lt;GTACHIRAQ_CAPTURA&gt;/&lt;vista&gt;.ppm.
    /// </summary>
    [Explicit("Capturas de la policía: se lanzan a mano")]
    [Category("Capturas")]
    public class PoliceCapturePlayTests
    {
        const int Width = 1280, Height = 720;
        string outDir;
        Camera cam;
        NpcPopulation population;
        WeatherSystem weather;
        WantedSystem wanted;
        GameObject player;

        [UnityTest]
        public IEnumerator CapturePolice()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "policia", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            population = Object.FindAnyObjectByType<NpcPopulation>();
            weather = Object.FindAnyObjectByType<WeatherSystem>();
            wanted = Object.FindAnyObjectByType<WantedSystem>();
            Assert.IsNotNull(wanted, "La escena no tiene policía (regenera la escena).");
            population.AutoSpawn = false;
            population.Raids = false;
            population.Clear();
            wanted.Frisks = false;
            cam = Camera.main;
            var follow = cam.GetComponent<ThirdPersonCamera>();
            if (follow) follow.enabled = false;
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            yield return Hour(13f);

            // 1. Te ven pegar a alguien en la calle sur: llega la patrulla y bajan los agentes.
            var spot = new Vector3(-40f, 0.2f, -76f);
            MovePlayer(spot);
            cam.transform.SetPositionAndRotation(spot + new Vector3(0f, 30f, -5f), Quaternion.Euler(80f, 0f, 0f)); // que no vea dónde sale
            wanted.Report(Crime.Assault, spot, ReportSource.Police);
            PoliceCar car = null;
            float arrival = 0f;
            for (; arrival < 60f && !(car && car.Deployed); arrival += 0.25f)
            {
                float t = arrival;
                car = wanted.Cars.FirstOrDefault(c => c);
                if (car && t > 5f && !car.Deployed && Mathf.Repeat(t, 5f) < 0.25f) Log("viaje_" + Mathf.RoundToInt(t));
                yield return Wait(0.25f);
            }
            Assert.IsNotNull(car, "sale una patrulla");
            Note("llegada", $"del aviso a aparcar: {arrival:0.0} s (incluye 3 s de despacho)");
            Shot("patrulla_llega", car.transform.position + car.transform.right * 7f + Vector3.up * 2.5f - car.transform.forward * 3f, car.transform.position + Vector3.up);

            // 2. El alto: «¡Quieto! ¡Manos arriba!».
            NpcBrain ordering = null;
            for (float t = 0f; t < 15f && !ordering; t += 0.1f)
            {
                ordering = WantedSystem.Officers.FirstOrDefault(o => o && o.Current == NpcBrain.State.Order);
                yield return Wait(0.1f);
            }
            var to = ordering ? ordering.transform.position : car.transform.position;
            var side = Vector3.Cross(Vector3.up, (to - player.transform.position).normalized);
            Shot("alto", player.transform.position - (to - player.transform.position).normalized * 3f + side * 1.5f + Vector3.up * 1.9f, (to + player.transform.position) / 2f + Vector3.up);
            Assert.IsNotNull(ordering, "un agente le da el alto");
            yield return Reset();

            // 3. De noche: luces y destellos.
            yield return Hour(22.5f);
            wanted.Report(Crime.ShotsFired, spot, ReportSource.Police);
            yield return Wait(4f);
            car = wanted.Cars.FirstOrDefault(c => c);
            if (car)
            {
                PlaceCarNear(car, spot + new Vector3(14f, 0f, 0f), 90f);
                yield return Wait(0.3f);
                Shot("noche_luces", spot + new Vector3(4f, 2f, -6f), car.transform.position + Vector3.up);
            }
            else Note("noche_luces", "sin patrulla: " + wanted.LastSpawnInfo);
            yield return Reset();

            // 4. Asesinato: llega el camuflado de la unidad táctica.
            yield return Hour(15f);
            wanted.Report(Crime.Murder, spot, ReportSource.Police);
            var tactical = wanted.SpawnCar(true, null);
            if (tactical)
            {
                PlaceCarNear(tactical, spot + new Vector3(12f, 0f, 0f), -90f);
                yield return Wait(0.5f);
                Shot("camuflado", spot + new Vector3(7f, 1.8f, -4f), tactical.transform.position + Vector3.up);
            }
            else Note("camuflado", "SpawnCar no encontró sitio: " + wanted.LastSpawnInfo);
            yield return Reset();

            // 5. Persecución: vas en coche y te siguen.
            var playerCar = Object.FindObjectsByType<VehicleController>(FindObjectsSortMode.None).First(v => v.name == "Coche_Sedan");
            var entry = player.GetComponent<VehicleEntry>();
            playerCar.transform.SetPositionAndRotation(new Vector3(-60f, 0.5f, -76.5f), Quaternion.Euler(0f, 90f, 0f));
            entry.EnterVehicle(playerCar);
            wanted.Report(Crime.StolenCarSpotted, playerCar.transform.position, ReportSource.Police);
            var chaser = wanted.SpawnCar(false, null);
            if (chaser) PlaceCarNear(chaser, playerCar.transform.position - new Vector3(25f, 0f, 0f), 90f);
            else Note("persecucion_spawn", $"SpawnCar no encontró sitio; arrestando={wanted.Arresting} nivel={wanted.Level} {wanted.LastSpawnInfo}");
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                playerCar.SetAutoInput(new Vector2(0f, 0.6f));
                yield return null;
            }
            Log("persecucion");
            var pc = playerCar.transform.position;
            Shot("persecucion", pc + new Vector3(-6f, 3.5f, -8f), (chaser ? chaser.transform.position : pc) + Vector3.up);
            playerCar.ClearAutoInput();
            entry.ExitVehicle();
            yield return Reset();

            // 6. Nivel 4 de noche: el helicóptero con el foco.
            yield return Hour(23f);
            MovePlayer(spot);
            wanted.Report(Crime.AttackPolice, spot, ReportSource.Police);
            var health = player.GetComponent<Health>();
            for (float t = 0f; t < 25f; t += 0.25f)
            {
                if (health) health.Heal(1000f); // a nivel 4 disparan: que no le maten antes de la foto
                yield return Wait(0.25f);
            }
            var heli = Object.FindAnyObjectByType<PoliceHelicopter>();
            Log("helicoptero");
            if (heli) Shot("helicoptero", spot + new Vector3(0f, 2.5f, -34f), Vector3.Lerp(spot, heli.transform.position, 0.45f)); // el helicóptero y el foco en el suelo
            if (heli) Shot("helicoptero_foco", heli.transform.position + new Vector3(0f, 25f, -30f), spot);
            yield return Reset();

            // 7. Cacheo: una patrulla para al grupo de una esquina y lo registra.
            yield return Hour(16f);
            MovePlayer(new Vector3(-10f, 0.2f, -71.5f));
            for (int i = 0; i < 3; i++) population.Spawn(Faction.AshBlock, NpcRole.Gang, false, new Vector3(-26f + i * 0.8f, 0f, 19f), false, default);
            yield return Wait(12f); // que lleguen a su sitio (la zona de reunión)
            bool sent = wanted.TryFrisk();
            var trip = new System.Text.StringBuilder();
            for (float t = 0f; t < 60f && sent && !WantedSystem.Officers.Any(o => o && o.Frisking && Vector3.Distance(o.transform.position, new Vector3(-25f, 0f, 19f)) < 5f); t += 0.25f)
            {
                if (Mathf.Repeat(t, 3f) < 0.01f)
                    foreach (var c in wanted.Cars)
                        if (c) trip.AppendLine($"t={t:0} {c.transform.position} v={c.GetComponent<VehicleController>().ForwardSpeed:F1} fuera={c.Deployed} {c.DebugInfo}");
                yield return Wait(0.25f);
            }
            Note("cacheo_viaje", trip.ToString());
            yield return Wait(2f);
            Log("cacheo");
            Shot("cacheo", new Vector3(-16f, 3f, 8f), new Vector3(-25f, 1f, 19f));
            Assert.IsTrue(sent, "hay un grupo en su sitio para cachear");
        }

        IEnumerator Reset()
        {
            while (wanted.Arresting) yield return null; // una detención de la vista anterior
            wanted.RemoveAllUnits();
            wanted.Clear(null);
            population.Clear();
        }

        void Note(string view, string text) => File.WriteAllText(Path.Combine(outDir, view + ".txt"), text);

        static void PlaceCarNear(PoliceCar car, Vector3 p, float yaw)
        {
            var body = car.GetComponent<Rigidbody>();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            car.transform.SetPositionAndRotation(p + Vector3.up * 0.5f, Quaternion.Euler(0f, yaw, 0f));
            body.position = car.transform.position;
            body.rotation = car.transform.rotation;
        }

        IEnumerator Hour(float hour)
        {
            if (weather) weather.SetHour(hour);
            yield return null;
            yield return null;
        }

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

        void Log(string view)
        {
            var log = new System.Text.StringBuilder();
            log.AppendLine($"nivel={wanted.Level} ultima={wanted.LastKnown} vista={wanted.SeenRecently} jugador={player.transform.position}");
            foreach (var c in wanted.Cars)
                if (c) log.AppendLine($"{c.name} {c.transform.position} v={c.GetComponent<VehicleController>().ForwardSpeed:F1} fuera={c.Deployed} vuelta={c.Leaving}");
            foreach (var o in WantedSystem.Officers)
                if (o) log.AppendLine($"{o.name} {o.transform.position} {o.Current} cacheo={o.Frisking}");
            foreach (var b in population.Active)
                if (b && !b.IsPolice) log.AppendLine($"{b.name} {b.transform.position} {b.Current}");
            File.WriteAllText(Path.Combine(outDir, view + ".txt"), log.ToString());
        }

        void Shot(string view, Vector3 from, Vector3 lookAt)
        {
            Log(view);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
            var rt = RenderTexture.GetTemporary(Width, Height, 24);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            cam.targetTexture = previous;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            var pixels = tex.GetPixels32();
            var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
            var data = new byte[header.Length + Width * Height * 3];
            header.CopyTo(data, 0);
            int o = header.Length;
            for (int y = Height - 1; y >= 0; y--)
                for (int x = 0; x < Width; x++)
                {
                    var c = pixels[y * Width + x];
                    data[o++] = c.r;
                    data[o++] = c.g;
                    data[o++] = c.b;
                }
            File.WriteAllBytes(Path.Combine(outDir, view + ".ppm"), data);
            Object.Destroy(tex);
        }
    }
}
