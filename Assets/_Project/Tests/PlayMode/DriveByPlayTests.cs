using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>Disparar desde el coche (drive-by) en la escena real: la bala sale por la ventanilla y no da al propio coche.</summary>
    [Explicit("Escena real: se lanza a mano")]
    public class DriveByPlayTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator ShootingFromTheCarHitsATargetBeside()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var player = GameObject.FindWithTag("Player");
            var entry = player.GetComponent<VehicleEntry>();
            var combat = player.GetComponent<PlayerCombat>();
            var inv = player.GetComponent<PlayerInventory>();

            // Una plataforma lejos del mundo, para que nada se cruce.
            var origin = new Vector3(0f, 400f, 0f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = origin + Vector3.down * 0.5f;
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            var car = TestCars.Sedan(origin + Vector3.up * 0.2f, out var carRoot);
            car.SetDriver(false);
            yield return new WaitForSeconds(0.5f);
            entry.EnterVehicle(car);
            Assert.IsTrue(entry.IsDriving);

            var target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            target.transform.position = origin + carRoot.transform.right * 8f + Vector3.up * 1f;
            var health = target.AddComponent<Health>();
            float before = health.Pool.Current;

            inv.Equip(ItemCatalog.Pistol);
            Assert.AreEqual(ItemCatalog.Pistol, inv.EquippedId, "la pistola se lleva en el coche");
            int rounds = inv.Magazine(ItemCatalog.Pistol);
            // El blanco acaba de crearse: la física aún no sabe dónde está.
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            var eye = origin + Vector3.up * 1.6f;
            var ray = new Ray(eye, (target.transform.position + Vector3.up * 0.3f - eye).normalized);
            combat.FireFromCar(ItemCatalog.Get(ItemCatalog.Pistol), car, ray);
            yield return null;

            Assert.AreEqual(rounds - 1, inv.Magazine(ItemCatalog.Pistol), "gasta una bala");
            Assert.Less(health.Pool.Current, before, "le da al blanco de la ventanilla");
            Assert.IsTrue(CombatMath.DriveByAllowed(ray.direction, carRoot.transform.forward));
            Assert.IsFalse(CombatMath.DriveByAllowed(carRoot.transform.forward, carRoot.transform.forward));

            entry.ExitVehicle();
            Object.Destroy(target);
            Object.Destroy(carRoot);
            Object.Destroy(ground);
        }
    }
}
