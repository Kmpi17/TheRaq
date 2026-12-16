using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Asaltar un coche del tráfico en la escena generada (Prototype): un coche que va deprisa no se puede asaltar; uno
    /// parado sí. El jugador va a la puerta, saca al conductor (que cae fuera, en el suelo), sube y se lo lleva; el coche
    /// deja el tráfico, queda marcado como robado y el conductor, al levantarse, huye o se encara con él.
    /// </summary>
    public class CarjackPlayTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Carjack_PullsTheDriverOutAndDrivesAway()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var player = GameObject.FindWithTag("Player");
            var entry = player.GetComponent<VehicleEntry>();
            var controller = player.GetComponent<CharacterController>();
            Assert.IsNotNull(NpcPopulation.Instance, "La escena no tiene población de NPC (hace falta para el conductor).");

            // Uno que va lanzado no se puede asaltar; uno parado (en un semáforo, un STOP o una cola), sí.
            TrafficCar moving = null, stopped = null;
            Time.timeScale = 4f;
            try
            {
                for (float t = 0f; t < 120f && (!moving || !stopped); t += Time.deltaTime)
                {
                    yield return null;
                    foreach (var c in TrafficCar.Active)
                    {
                        if (c.IsBus || !c.GetComponent<VehicleController>()) continue;
                        if (!moving && c.Speed > TrafficCar.JackMaxSpeed + 2f) moving = c;
                        if (!stopped && c.CanBeJacked && c.Speed < 0.2f) stopped = c;
                    }
                }
            }
            finally { Time.timeScale = 1f; }
            Assert.IsNotNull(moving, "Ningún coche del tráfico circula.");
            Assert.IsNotNull(stopped, "Ningún coche del tráfico se para en dos minutos de juego.");
            Assert.IsFalse(moving.CanBeJacked, "Un coche lanzado no se debería poder asaltar.");
            Assert.IsFalse(entry.Carjack(moving), "Ha asaltado un coche lanzado.");

            // Junto a la puerta del conductor del parado, y a por él.
            var car = stopped;
            var door = car.GetComponent<CarDoor>();
            Assert.IsNotNull(door, "El coche del tráfico no tiene puerta del conductor (CarDoor).");
            Assert.IsTrue(door.HasLeaf, "La puerta del conductor no tiene hoja.");
            controller.enabled = false;
            var stand = door.StandToOpen + door.Outward * 0.8f;
            player.transform.SetPositionAndRotation(stand + Vector3.up * 0.05f, Quaternion.LookRotation(-door.Outward));
            controller.enabled = true;
            Physics.SyncTransforms();
            Assert.IsTrue(entry.Carjack(car), "No empieza el asalto de un coche parado.");
            Assert.IsTrue(car.Hijacked && !car.enabled, "El coche asaltado sigue en el tráfico.");
            var vehicle = car.GetComponent<VehicleController>();
            Assert.IsTrue(vehicle.enabled, "El coche asaltado no se puede conducir.");
            var startPos = car.transform.position;

            bool pulled = false;
            var stages = new System.Text.StringBuilder();
            var lastStage = (VehicleEntry.Stage)(-1);
            for (float t = 0f; t < 15f && !entry.IsDriving; t += Time.deltaTime)
            {
                if (entry.Current != lastStage) { lastStage = entry.Current; stages.Append($"{lastStage}@{t:F2} "); }
                if (entry.Current == VehicleEntry.Stage.PullOut) pulled = true;
                Assert.Less(Vector3.Distance(car.transform.position, startPos), 0.5f, "El coche se mueve mientras lo asaltan.");
                yield return null;
            }
            Assert.IsTrue(pulled, $"No ha pasado por sacar al conductor. Fases: {stages}; sin sitio hace {Time.time - entry.BlockedAt:F1} s.");
            Assert.IsTrue(entry.IsDriving && entry.CurrentVehicle == vehicle, "No acaba al volante del coche asaltado.");
            Assert.IsTrue(car.GetComponent<VehicleLock>().Stolen, "El coche asaltado no cuenta como robado.");

            // El conductor: fuera del coche y en el suelo, no dentro ni encima.
            var driver = entry.LastJackedDriver;
            Assert.IsNotNull(driver, "No ha salido ningún conductor.");
            var local = car.transform.InverseTransformPoint(driver.transform.position);
            Assert.Greater(Mathf.Abs(local.x), 1.2f, $"El conductor ha quedado pegado al coche o dentro ({local}).");
            Assert.Less(Mathf.Abs(driver.transform.position.y - door.FloorWorldY), 0.6f, "El conductor no ha caído al suelo.");

            // Se lo lleva.
            vehicle.SetAutoInput(new Vector2(0f, 1f));
            yield return new WaitForSeconds(2.5f);
            vehicle.ClearAutoInput();
            Assert.Greater(Vector3.Distance(car.transform.position, startPos), 3f, "El coche asaltado no anda.");

            // El conductor se levanta y huye o va a por él (no se queda tirado ni de pie sin hacer nada).
            for (float t = 0f; t < 12f && (driver.Knocked || driver.Carjacked); t += Time.deltaTime) yield return null;
            Assert.IsFalse(driver.Knocked, "El conductor no se levanta.");
            var state = driver.Current;
            Assert.IsTrue(state is NpcBrain.State.Flee or NpcBrain.State.Combat or NpcBrain.State.Chase,
                $"Al levantarse, el conductor ni huye ni se encara ({state}).");

            entry.ExitVehicle();
        }

        /// <summary>
        /// Fotogramas del asalto, de tres cuartos junto a la puerta del conductor, para mirar cómo queda: llegar, abrir,
        /// sacar al conductor (cuatro momentos), meterse, sentarse y el conductor en el suelo y levantándose. Salida:
        /// &lt;proyecto&gt;/ingame/trafico/&lt;GTACHIRAQ_CAPTURA&gt;/asalto_NN.ppm (se pasan a PNG fuera).
        /// </summary>
        [UnityTest, Explicit("Capturas del asalto: se lanzan a mano"), Timeout(300000)]
        public IEnumerator Carjack_Capture()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            var outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "trafico", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var weather = Object.FindFirstObjectByType<WeatherSystem>();
            if (weather) weather.SetHour(12f);
            var player = GameObject.FindWithTag("Player");
            var entry = player.GetComponent<VehicleEntry>();
            var controller = player.GetComponent<CharacterController>();

            TrafficCar car = null;
            Time.timeScale = 4f;
            try
            {
                for (float t = 0f; t < 120f && !car; t += Time.deltaTime)
                {
                    yield return null;
                    foreach (var c in TrafficCar.Active)
                        if (c.CanBeJacked && c.Speed < 0.2f && c.GetComponent<CarDoor>()) { car = c; break; }
                }
            }
            finally { Time.timeScale = 1f; }
            Assert.IsNotNull(car, "Ningún coche del tráfico se para.");
            var door = car.GetComponent<CarDoor>();
            controller.enabled = false;
            var stand = door.StandToOpen + door.Outward * 0.8f;
            player.transform.SetPositionAndRotation(stand + Vector3.up * 0.05f, Quaternion.LookRotation(-door.Outward));
            controller.enabled = true;
            Physics.SyncTransforms();

            var camGo = new GameObject("CamaraAsalto");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.enabled = false;
            var focus = door.SeatHip;
            var eye = focus + door.Outward * 4.2f - door.Forward * 2.6f + Vector3.up * 0.9f;
            int n = 0;
            void Shot() => SavePpm(cam, eye, focus + door.Outward * 0.9f, Path.Combine(outDir, $"asalto_{n++:00}.ppm"));

            Assert.IsTrue(entry.Carjack(car), "No empieza el asalto.");
            var moments = new List<(VehicleEntry.Stage stage, float u)>
            {
                (VehicleEntry.Stage.Open, 0.5f), (VehicleEntry.Stage.PullOut, 0.15f), (VehicleEntry.Stage.PullOut, 0.38f),
                (VehicleEntry.Stage.PullOut, 0.6f), (VehicleEntry.Stage.PullOut, 0.95f), (VehicleEntry.Stage.StepIn, 0.6f),
                (VehicleEntry.Stage.Sit, 0.6f),
            };
            Shot(); // llegando a la puerta
            int next = 0;
            for (float t = 0f; t < 15f && !entry.IsDriving; t += Time.deltaTime)
            {
                if (next < moments.Count && entry.Current == moments[next].stage && entry.StageT >= moments[next].u)
                {
                    Shot();
                    next++;
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            Shot(); // ya dentro; el conductor en el suelo
            eye = focus + door.Outward * 6f + Vector3.up * 1.6f;
            for (float t = 0f; t < 10f && entry.LastJackedDriver && entry.LastJackedDriver.Knocked; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.7f);
            Shot(); // levantado: huye o va a por él
            Object.Destroy(camGo);
            entry.ExitVehicle();
        }

        /// <summary>
        /// La puerta del conductor abierta del todo, de cerca, en un coche aparcado de cada modelo: de tres cuartos por
        /// delante, de lado y desde detrás de la hoja, para mirar el vano y el interior. Salida:
        /// &lt;proyecto&gt;/ingame/coches/&lt;GTACHIRAQ_CAPTURA&gt;/puerta_&lt;modelo&gt;_N.ppm.
        /// </summary>
        [UnityTest, Explicit("Capturas de la puerta abierta: se lanzan a mano"), Timeout(300000)]
        public IEnumerator CarDoor_Capture()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            var outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "coches", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var weather = Object.FindFirstObjectByType<WeatherSystem>();
            if (weather) weather.SetHour(12f);

            var camGo = new GameObject("CamaraPuerta");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            cam.enabled = false;
            var seen = new HashSet<string>();
            foreach (var door in Object.FindObjectsByType<CarDoor>(FindObjectsSortMode.None))
            {
                if (!door.HasLeaf || door.GetComponent<TrafficCar>()) continue;
                string model = $"{door.DoorLength:0.00}_{door.SeatHeight:0.00}"; // medidas propias de cada modelo
                if (!seen.Add(model) || seen.Count > 6) continue;
                door.Open01 = 1f;
                var focus = door.SeatHip + Vector3.up * 0.25f;
                var views = new[]
                {
                    focus + door.Outward * 2.6f + door.Forward * 1.6f + Vector3.up * 0.5f,
                    focus + door.Outward * 2.8f + Vector3.up * 0.3f,
                    focus + door.Outward * 1.6f - door.Forward * 2.2f + Vector3.up * 0.6f,
                };
                for (int i = 0; i < views.Length; i++)
                    SavePpm(cam, views[i], focus, Path.Combine(outDir, $"puerta_{seen.Count:00}_{i}.ppm"));
                door.Open01 = 0f;
            }
            Object.Destroy(camGo);
            Assert.Greater(seen.Count, 0, "No hay coches aparcados con puerta.");
        }

        static void SavePpm(Camera cam, Vector3 from, Vector3 lookAt, string path)
        {
            const int w = 960, h = 540;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
            var rt = RenderTexture.GetTemporary(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            cam.targetTexture = null;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            var pixels = tex.GetPixels32();
            var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n");
            var data = new byte[header.Length + w * h * 3];
            header.CopyTo(data, 0);
            int o = header.Length;
            for (int y = h - 1; y >= 0; y--)
                for (int x = 0; x < w; x++)
                {
                    var c = pixels[y * w + x];
                    data[o++] = c.r;
                    data[o++] = c.g;
                    data[o++] = c.b;
                }
            File.WriteAllBytes(path, data);
            Object.Destroy(tex);
        }
    }
}
