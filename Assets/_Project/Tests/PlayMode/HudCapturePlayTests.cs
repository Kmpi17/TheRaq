using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Capturas del HUD en la escena real (se lanza a mano y **sin -batchmode**: en batchmode no se dibuja OnGUI). Pone al
    /// jugador en varios estados (con pistola y chaleco, con un aviso de F, herido y buscado, con un mensaje del juego) y
    /// guarda una captura de cada uno en &lt;proyecto&gt;/ingame/hud/&lt;GTACHIRAQ_CAPTURA&gt;/ (en PPM; se pasan a PNG fuera).
    /// No guarda nada en PlayerPrefs.
    /// </summary>
    [Explicit("Capturas del HUD: se lanza a mano, sin batchmode")]
    [Category("Capturas")]
    public class HudCapturePlayTests
    {
        string outDir;
        GameObject player;

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureHud()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "hud", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            var weather = Object.FindAnyObjectByType<WeatherSystem>();
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            if (weather) weather.SetHour(13f);
            var pop = NpcPopulation.Instance;
            if (pop) pop.AutoSpawn = false;
            var inv = player.GetComponent<PlayerInventory>();
            var health = player.GetComponent<Health>();

            // 1. A pie, con la pistola, el chaleco a medias y algo de dinero, en una calle.
            Place(new Vector3(-10f, 0.2f, -71.5f));
            inv.Items.Add(ItemCatalog.Pistol, 1);
            inv.Items.Add(ItemCatalog.Ammo9mm, 36);
            inv.Equip(ItemCatalog.Pistol);
            inv.SetMagazine(ItemCatalog.Pistol, 9);
            inv.AddMoney(1250);
            health.Pool.AddArmor(55f);
            yield return Wait(1.5f);
            yield return Shot("01_a_pie_pistola");

            // 2. Al lado de un coche aparcado: el aviso de F.
            VehicleController near = null;
            float best = float.MaxValue;
            foreach (var v in VehicleController.All)
            {
                float d = (v.transform.position - player.transform.position).sqrMagnitude;
                if (!v.HasDriver && d < best) { best = d; near = v; }
            }
            if (near)
            {
                Place(near.transform.position - near.transform.right * 2.2f + Vector3.up * 0.2f);
                player.transform.rotation = Quaternion.LookRotation(near.transform.right);
                yield return Wait(1f);
                yield return Shot("02_aviso_coche");
            }

            // 3. Herido (sangra y cojea) y buscado por la policía, con un mensaje del juego arriba.
            Place(new Vector3(110f, 0.2f, 0f));
            yield return Wait(0.5f);
            var p = player.transform.position;
            health.TakeDamage(new DamageInfo(20f, DamageKind.Bullet, p + Vector3.up * 0.5f + player.transform.right * 0.15f, player.transform.forward, null));
            health.TakeDamage(new DamageInfo(15f, DamageKind.Bullet, p + Vector3.up * 1.3f, player.transform.forward, null));
            var wanted = WantedSystem.Instance;
            if (wanted)
            {
                wanted.Report(Crime.ShotsFired, p, ReportSource.Police);
                wanted.Report(Crime.ShotsFired, p, ReportSource.Police);
            }
            pop?.Toast("Los de Dunmore te han reconocido: «tú no eres de aquí»", 6f);
            yield return Wait(0.6f);
            yield return Shot("03_herido_buscado");

            // 4. De noche, en la misma calle (que se lea sobre lo oscuro).
            if (wanted) wanted.Clear(null);
            if (weather) weather.SetHour(23f);
            yield return Wait(1.5f);
            yield return Shot("04_noche");
            if (weather) weather.SetHour(13f);

            // 5. El mapa grande (M): al abrirlo, cerca y centrado en el jugador; y entero.
            var map = player.GetComponent<Minimap>();
            if (map)
            {
                map.SetFullMap(true);
                yield return Wait(0.5f);
                yield return Shot("05_mapa_cerca");
                typeof(Minimap).GetField("zoom", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(map, 1f);
                yield return Wait(0.3f);
                yield return Shot("06_mapa_entero");
                typeof(Minimap).GetField("zoom", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(map, 6f);
                yield return Wait(0.3f);
                yield return Shot("07_mapa_zoom_max");
                map.SetFullMap(false);
            }

            // 6. El menú de pausa con cada pestaña (las opciones no se guardan: GameSettings.Disabled).
            var pause = PauseMenu.Instance;
            Assert.IsNotNull(pause, "el menú de pausa se crea solo");
            pause.Open();
            var tabField = typeof(PauseMenu).GetField("tab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            string[] tabs = { "graficos", "sonido", "control", "interfaz" };
            for (int i = 0; i < tabs.Length; i++)
            {
                tabField.SetValue(pause, System.Enum.ToObject(tabField.FieldType, i));
                yield return Wait(0.3f);
                yield return Shot($"{8 + i:00}_pausa_{tabs[i]}");
            }
            pause.Close();
            Assert.AreEqual(1f, Time.timeScale, "al cerrar la pausa vuelve el tiempo");
        }

        void Place(Vector3 p)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.transform.position = p;
            Physics.SyncTransforms();
            if (cc) cc.enabled = true;
        }

        static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        IEnumerator Shot(string name)
        {
            if (Application.isBatchMode)
            {
                Debug.Log($"[HudCapture] {name}: sin captura (batchmode)");
                yield break;
            }
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var px = tex.GetPixels32();
            using (var f = File.Create(Path.Combine(outDir, name + ".ppm")))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{tex.width} {tex.height}\n255\n");
                f.Write(header, 0, header.Length);
                var row = new byte[tex.width * 3];
                for (int y = tex.height - 1; y >= 0; y--)
                {
                    for (int x = 0; x < tex.width; x++)
                    {
                        var c = px[y * tex.width + x];
                        row[x * 3] = c.r;
                        row[x * 3 + 1] = c.g;
                        row[x * 3 + 2] = c.b;
                    }
                    f.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(tex);
        }
    }
}
