using System.Collections;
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
    }
}
