using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Subir y bajar del coche con la puerta de verdad (2026-12-03, queja del usuario: el personaje se elevaba, flotaba y
    /// aparecía sentado). En la escena real, con un coche aparcado copiado a una plataforma lejos del mundo: el jugador
    /// llega andando desde el otro lado, abre, se sienta y cierra, y al bajar sale y cierra; en ningún fotograma flota
    /// ni salta de sitio, la puerta se abre y acaba cerrada, y al final está de pie fuera del coche.
    /// </summary>
    public class VehicleBoardingPlayTests
    {
        static readonly Vector3 Origin = new(0f, 400f, 0f);

        [UnityTest, Timeout(300000)]
        public IEnumerator BoardsFromTheFarSideAndLeavesWithoutFloatingOrTeleporting()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var player = GameObject.FindWithTag("Player");
            var entry = player.GetComponent<VehicleEntry>();
            var controller = player.GetComponent<CharacterController>();
            var pop = NpcPopulation.Instance;
            if (pop) pop.enabled = false;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = Origin + Vector3.down * 0.5f;
            ground.transform.localScale = new Vector3(40f, 1f, 40f);

            // Un aparcado de la escena (con su CarDoor y su puerta), abierto, mirando a +Z, con el suelo a ras de la plataforma.
            CarDoor source = null;
            foreach (var d in Object.FindObjectsByType<CarDoor>(FindObjectsSortMode.None))
                if (d.HasLeaf && d.GetComponent<VehicleLock>() && !d.GetComponent<TrafficCar>()) { source = d; break; } // aparcado, no del tráfico
            Assert.IsNotNull(source, "Ningún coche de la escena tiene puerta del conductor (CarDoor con hoja).");
            var carGo = Object.Instantiate(source.gameObject);
            carGo.transform.SetPositionAndRotation(Origin, Quaternion.identity);
            var door = carGo.GetComponent<CarDoor>();
            carGo.transform.position += Vector3.up * (Origin.y - door.FloorWorldY);
            carGo.GetComponent<Rigidbody>().isKinematic = true;
            carGo.GetComponent<VehicleLock>().Configure(false, 1f, 0f);
            var car = carGo.GetComponent<VehicleController>();
            Physics.SyncTransforms();

            // Al otro lado (el del copiloto), a 2.4 m del centro.
            controller.enabled = false;
            player.transform.SetPositionAndRotation(Origin + new Vector3(2.4f, 0.05f, 0.4f), Quaternion.Euler(0f, -90f, 0f));
            controller.enabled = true;
            yield return new WaitForSeconds(0.5f);
            float groundY = player.transform.position.y;

            Assert.IsTrue(entry.BoardAnimated(car), "No empieza a subir.");
            float maxRise = 0f, maxStep = 0f, maxOpen = 0f;
            string stepAt = "";
            var last = player.transform.position;
            for (float t = 0f; t < 12f && !entry.IsDriving; t += Time.deltaTime)
            {
                yield return null;
                var p = player.transform.position;
                maxRise = Mathf.Max(maxRise, p.y - groundY);
                float step = Vector3.Distance(p, last) / Mathf.Max(Time.deltaTime, 1e-3f) * 0.02f; // m por 1/50 s
                if (step > maxStep) { maxStep = step; stepAt = $"{entry.Current} t={entry.StageT:0.00} de {last} a {p}"; }
                maxOpen = Mathf.Max(maxOpen, door.Open01);
                last = p;
                // Nunca dentro de la carrocería con la cápsula puesta.
                if (controller.enabled)
                {
                    var local = carGo.transform.InverseTransformPoint(p);
                    Assert.IsFalse(Mathf.Abs(local.x) < -door.SideX - 0.05f && Mathf.Abs(local.z) < door.HalfLength - 0.1f,
                        $"De pie dentro del coche ({local}) en la etapa {entry.Current}.");
                }
            }
            Assert.IsTrue(entry.IsDriving, $"No llega a conducir (etapa {entry.Current}).");
            Assert.Less(maxRise, 0.12f, "El cuerpo sube (flota) al subir al coche.");
            Assert.Less(maxStep, 0.2f, $"Salta de sitio al subir (más de 10 m/s): {stepAt}.");
            Assert.Greater(maxOpen, 0.85f, "La puerta no se abre del todo.");
            Assert.Less(Mathf.Abs(door.Open01), 0.01f, "La puerta no queda cerrada al conducir.");

            // Bajar.
            yield return new WaitForSeconds(0.3f);
            entry.ExitAnimated();
            Assert.IsTrue(entry.Boarding, "No hace la secuencia de bajar.");
            maxRise = maxStep = maxOpen = 0f;
            stepAt = "";
            last = player.transform.position;
            for (float t = 0f; t < 6f && entry.Boarding; t += Time.deltaTime)
            {
                yield return null;
                var p = player.transform.position;
                maxRise = Mathf.Max(maxRise, p.y - groundY);
                float step = Vector3.Distance(p, last) / Mathf.Max(Time.deltaTime, 1e-3f) * 0.02f;
                if (step > maxStep) { maxStep = step; stepAt = $"{entry.Current} t={entry.StageT:0.00} de {last} a {p}"; }
                maxOpen = Mathf.Max(maxOpen, door.Open01);
                last = p;
            }
            Assert.IsFalse(entry.Boarding, $"Se queda a medias (etapa {entry.Current}).");
            Assert.IsFalse(entry.IsDriving);
            Assert.IsTrue(controller.enabled, "Sin cápsula tras bajar.");
            Assert.Less(maxRise, 0.12f, "El cuerpo sube al bajar.");
            Assert.Less(maxStep, 0.2f, $"Salta de sitio al bajar: {stepAt}.");
            Assert.Greater(maxOpen, 0.85f, "Al bajar no abre la puerta.");
            Assert.Less(Mathf.Abs(door.Open01), 0.01f, "La puerta se queda abierta al bajar.");
            var after = carGo.transform.InverseTransformPoint(player.transform.position);
            Assert.Less(after.x, door.SideX - 0.25f, $"No acaba fuera del lado del conductor ({after}).");
            Assert.Less(Mathf.Abs(player.transform.position.y - groundY), 0.12f, "No acaba de pie en el suelo.");

            Object.Destroy(carGo);
            Object.Destroy(ground);
        }
    }
}
