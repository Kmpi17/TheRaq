using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>Las salas de tienda en la escena real: de lejos apagadas, aunque la carga por zonas encienda todo lo suyo (#79).</summary>
    [Category("Escena")]
    public class ShopInteriorPlayTests
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator WorldStreaming_NoEnciendeLoQueApagaLaTienda()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            if (NpcPopulation.Instance) NpcPopulation.Instance.AutoSpawn = false;
            var player = GameObject.FindWithTag("Player");
            player.GetComponent<PlayerMovement>().enabled = false;
            var cc = player.GetComponent<CharacterController>();
            var shops = Object.FindObjectsByType<ShopInterior>(FindObjectsSortMode.None).Where(s => s.Lamps.Count > 0).ToArray();
            Assert.Greater(shops.Length, 20, "tiendas con luces que apagar (regenera la escena)");
            Assert.IsTrue(shops.All(s => s.Detail.Count > 0), "todas tienen detalle");
            var market = shops.First(s => s.GetComponent<ShopRobbery>());

            cc.enabled = false;
            player.transform.position = market.transform.TransformPoint(new Vector3(0f, 0.2f, -20f));
            cc.enabled = true;
            yield return null;
            yield return null;
            Check(shops, player, "al llegar");

            // En pausa, la carga enciende todo lo que lleva; al quitarla, lo vuelve a poner por distancia.
            WorldStreaming.Instance.Paused = true;
            yield return null;
            Check(shops, player, "con la carga encendiendo todo");
            WorldStreaming.Instance.HideFarObjects = true;
            WorldStreaming.Instance.Paused = false;
            yield return null;
            Check(shops, player, "con la carga apagando lo lejano");
        }

        /// <summary>
        /// Lo que se ve por la puerta de la de licores desde la acera de enfrente, con la sala encendida y apagada como de
        /// lejos → ingame/tiendas_lejos/&lt;GTACHIRAQ_CAPTURA&gt;/ (PPM). Vale en batchmode.
        /// </summary>
        [UnityTest, Explicit("Capturas: se lanza a mano"), Category("Capturas"), Timeout(600000)]
        public IEnumerator CaptureFromAcrossTheStreet()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            string outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "tiendas_lejos", folder);
            Directory.CreateDirectory(outDir);
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            if (NpcPopulation.Instance) NpcPopulation.Instance.AutoSpawn = false;
            WeatherSystem.Instance.ForceWeather(Weather.Nublado, 0f, instant: true);
            var player = GameObject.FindWithTag("Player");
            player.GetComponent<PlayerMovement>().enabled = false;
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            Object.FindAnyObjectByType<ThirdPersonCamera>().enabled = false;
            var root = Object.FindObjectsByType<ShopRobbery>(FindObjectsSortMode.None)
                .OrderBy(r => Vector3.Distance(r.transform.position, new Vector3(89f, 0f, 93f))).First().transform;
            float doorX = root.Find("Dintel").localPosition.x;
            var cam = Camera.main;
            cam.transform.SetPositionAndRotation(root.TransformPoint(new Vector3(doorX, 1.7f, -14f)), root.rotation);
            cam.fieldOfView = 30f;
            foreach (var (time, hour) in new[] { ("dia", 13f), ("noche", 21f) })
            foreach (var (state, distance) in new[] { ("cerca", 16f), ("lejos", 80f) })
            {
                WeatherSystem.Instance.SetHour(hour);
                player.transform.position = root.TransformPoint(new Vector3(doorX - 6f, 0.2f, -distance)); // fuera de cuadro
                yield return new WaitForSeconds(1f);
                Save(cam, Path.Combine(outDir, $"{time}_{state}.ppm"));
            }
        }

        internal static void Save(Camera cam, string path)
        {
            var screen = new RenderTexture(1280, 720, 24);
            cam.targetTexture = screen;
            cam.Render();
            RenderTexture.active = screen;
            var tex = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            var px = tex.GetRawTextureData();
            int row = screen.width * 3;
            using var f = File.Create(path);
            var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{screen.width} {screen.height}\n255\n");
            f.Write(header, 0, header.Length);
            for (int y = screen.height - 1; y >= 0; y--) f.Write(px, y * row, row); // PPM va de arriba abajo
            Object.Destroy(tex);
            screen.Release();
        }

        static void Check(ShopInterior[] shops, GameObject player, string when)
        {
            int near = 0;
            foreach (var s in shops)
            {
                float d = Vector3.Distance(player.transform.position, s.transform.TransformPoint(s.RoomCenter));
                if (d > ShopInterior.ShowRange - 1f && d < ShopInterior.HideRange + 1f) continue; // en el margen vale de las dos formas
                bool on = d < ShopInterior.ShowRange;
                if (on) near++;
                Assert.IsTrue(s.Detail.All(r => r.enabled == on), $"{when}: detalle de {s.name} a {d:F0} m");
                Assert.IsTrue(s.Lamps.All(l => l.enabled == on), $"{when}: luces de {s.name} a {d:F0} m");
            }
            Assert.Greater(near, 0, "hay una tienda cerca");
            Assert.Less(near, shops.Length, "y otras lejos");
        }
    }
}
