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
    /// Capturas de los pisos trap con su gente (2026-12-14): cada ocupante en su puesto y la cola de la ventanilla del
    /// piso de actividad. Las de los cuartos vacíos las hace <c>IngameScreenshots</c> (elemento <c>trap</c>).
    /// Salida: &lt;proyecto&gt;/ingame/trap_gente/&lt;GTACHIRAQ_CAPTURA&gt;/&lt;vista&gt;.ppm.
    /// </summary>
    [Explicit("Capturas de los pisos trap: se lanzan a mano")]
    [Category("Capturas")]
    public class TrapFlatCapturePlayTests
    {
        const int Width = 960, Height = 540;
        string outDir;
        Camera cam;

        [UnityTest, Timeout(600000)]
        public IEnumerator CapturePeople()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "trap_gente", folder);
            Directory.CreateDirectory(outDir);
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var player = GameObject.FindWithTag("Player");
            player.GetComponent<PlayerMovement>().enabled = false;
            NpcPopulation.Instance.AutoSpawn = false;
            WantedSystem.Instance.Frisks = false;
            cam = Camera.main;
            cam.GetComponent<ThirdPersonCamera>().enabled = false;

            foreach (var flat in Object.FindObjectsByType<TrapFlat>(FindObjectsSortMode.None).OrderBy(f => f.Kind))
            {
                var house = flat.GetComponent<TrapHouse>();
                // Al fondo del pasillo del edificio: los de dentro no le ven.
                var cc = player.GetComponent<CharacterController>();
                cc.enabled = false;
                player.transform.position = flat.transform.TransformPoint(new Vector3(11.5f, 0.05f, 0f));
                cc.enabled = true;
                cam.transform.position = player.transform.position + Vector3.up * 2f; // con la cámara lejos, el piso apaga sus luces
                yield return new WaitForSeconds(6f);
                for (int i = 0; i < house.Occupants.Count; i++)
                {
                    var o = house.Occupants[i];
                    // De lado y por delante, sin salir del cuarto: se acerca si hay pared.
                    var head = o.transform.position + Vector3.up * 1.1f;
                    var dir = (o.transform.forward + o.transform.right * 0.8f + Vector3.up * 0.25f).normalized;
                    float d = Physics.SphereCast(head, 0.15f, dir, out var hit, 3.2f, ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc)), QueryTriggerInteraction.Ignore) ? hit.distance : 3.2f;
                    Shot($"{flat.Kind}_{i}_{o.HouseRole}", head + dir * d, head);
                }
                var queue = house.GetComponent<TrapCustomers>();
                if (!queue) continue;
                for (float t = 0f; t < 90f && queue.Customers.Count(c => c.InTrapQueue && c.AtSpot) < 2; t += Time.deltaTime) yield return null;
                Shot("cola_ventanilla", flat.transform.TransformPoint(new Vector3(3.8f, 1.9f, -1.3f)), flat.transform.TransformPoint(new Vector3(0f, 1f, 1.2f)));
            }
        }

        void Shot(string view, Vector3 eye, Vector3 target)
        {
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            var rt = RenderTexture.GetTemporary(Width, Height, 24);
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var before = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = before;
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            Object.Destroy(tex);
            var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
            var data = new byte[header.Length + Width * Height * 3];
            header.CopyTo(data, 0);
            int k = header.Length;
            for (int y = Height - 1; y >= 0; y--)
            for (int x = 0; x < Width; x++)
            {
                var c = px[y * Width + x];
                data[k++] = c.r;
                data[k++] = c.g;
                data[k++] = c.b;
            }
            File.WriteAllBytes(Path.Combine(outDir, view + ".ppm"), data);
        }
    }
}
