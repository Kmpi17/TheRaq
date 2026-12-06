using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// El armero en la escena generada (2026-12-06): se baja andando por la escalera, la malla llega de la calle al banco,
    /// abre de 14:00 a 4:00 con la puerta con candado, y si le pegas saca la escopeta y Crestline se pone en contra.
    /// </summary>
    public class GunsmithPlayTests
    {
        GameObject player;
        CharacterController controller;

        IEnumerator Load()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            Assert.IsNotNull(player);
            controller = player.GetComponent<CharacterController>();
            StreetRep.Reset();
        }

        [TearDown]
        public void ForgetRep() => StreetRep.Reset();

        void Place(Vector3 at)
        {
            controller.enabled = false;
            player.transform.position = at;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        static GunsmithBench Bench() => Object.FindObjectsByType<GunsmithBench>(FindObjectsSortMode.None).Single(b => b.Mode == GunsmithMode.Gunsmith);

        [UnityTest]
        public IEnumerator Basement_IsReachedOnFootAndByTheNavMesh_AndOpensFrom14To4()
        {
            yield return Load();
            var pop = NpcPopulation.Instance;
            if (pop) Object.Destroy(pop.gameObject); // sin gente: solo el sitio
            var movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.enabled = false;
            WeatherSystem.Instance.SetHour(15f);
            yield return Wait(2.5f); // ShopHours mira la hora cada 2 s: la puerta abierta

            var bench = Bench();
            var hours = bench.GetComponentInParent<ShopHours>();
            Assert.IsNotNull(hours);
            foreach (float hour in new[] { 4f, 8f, 13.9f })
                Assert.IsFalse(hours.IsOpenAt(hour), $"cerrado a las {hour}");
            foreach (float hour in new[] { 14f, 20f, 0f, 3.9f })
                Assert.IsTrue(hours.IsOpenAt(hour), $"abierto a las {hour}");
            Assert.IsTrue(bench.IsOpenNow);

            // La malla: de la acera de la calle D al banco, bajando por la escalera y por la puerta.
            var street = new Vector3(-137.3f, 0.15f, 137.7f);
            Assert.IsTrue(NavMesh.SamplePosition(street, out var from, 2f, NavMesh.AllAreas), "sin malla en la acera");
            Assert.IsTrue(NavMesh.SamplePosition(bench.transform.position, out var to, 1.2f, NavMesh.AllAreas), "sin malla junto al banco");
            Assert.Less(Mathf.Abs(to.position.y - bench.transform.position.y), 0.8f, "la malla del banco está en el sótano");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "de la calle no se llega al armero");

            // A pie: de arriba de la escalera al rellano y por la puerta hasta el banco.
            var ramp = bench.transform.parent.GetComponentsInChildren<BoxCollider>().First(c => c.name == "RampaEscalera");
            float half = ramp.size.z / 2f;
            Place(ramp.transform.TransformPoint(new Vector3(0f, 0f, -half - 0.6f)) + Vector3.up * 0.3f);
            yield return Wait(0.2f);
            yield return WalkTo(ramp.transform.TransformPoint(new Vector3(0f, 0f, half + 0.8f)), 6f);
            Assert.Less(player.transform.position.y, -2.8f, "no ha bajado la escalera");
            yield return WalkTo(new Vector3(-138f, -3.2f, 149.7f), 3f);
            yield return WalkTo(bench.transform.position, 4f);
            Assert.Less(Vector3.Distance(player.transform.position, bench.transform.position), 1.2f, "no llega al banco");

            // Cerrado: la puerta con candado no deja pasar y el banco no atiende.
            WeatherSystem.Instance.SetHour(10f);
            Place(new Vector3(-137.3f, -3.0f, 149.7f));
            yield return Wait(2.5f);
            Assert.IsFalse(bench.IsOpenNow, "a las 10 está cerrado");
            yield return WalkTo(bench.transform.position, 3f);
            Assert.Greater(player.transform.position.x, -138.8f, "con el candado no se entra");
        }

        [UnityTest]
        public IEnumerator HittingTheGunsmith_MakesHimDrawAShotgun_AndCrestlineTurnsOnYou()
        {
            yield return Load();
            WeatherSystem.Instance.SetHour(15f);
            var bench = Bench();
            var interior = bench.GetComponentInParent<ShopInterior>();
            Assert.IsTrue(interior.Defends);
            Place(bench.transform.position + Vector3.up * 0.3f);
            yield return Wait(1.5f); // ShopInterior mira cada 0.5 s: el armero sale solo al bajar (bug 2026-12-06: nunca salía)
            Assert.IsTrue(interior.HasClerk, "el armero no sale al bajar al sótano");
            var clerk = interior.Clerk;
            Assert.IsTrue(clerk.IsClerk);

            var health = clerk.GetComponent<Health>();
            health.TakeDamage(new DamageInfo(5f, DamageKind.Melee, clerk.transform.position + Vector3.up * 1.2f, Vector3.left, player));
            yield return null;
            Assert.IsTrue(clerk.DefendingShop, "no se defiende");
            Assert.IsFalse(clerk.IsClerk, "sigue atendiendo");
            Assert.AreEqual(ItemCatalog.Shotgun, clerk.WeaponId);
            Assert.AreEqual(Faction.Crestline, clerk.Faction);
            Assert.IsTrue(clerk.HostileToPlayer);
            Assert.Greater(StreetRep.Anger(Faction.Crestline), 0.5f, "Crestline no se enfada");
            StringAssert.Contains("no hay nadie", bench.Prompt);
        }

        IEnumerator WalkTo(Vector3 target, float maxSeconds)
        {
            const float speed = 3f, gravity = -20f;
            float vertical = 0f, t = 0f;
            while (t < maxSeconds)
            {
                var flat = target - controller.transform.position;
                flat.y = 0f;
                if (flat.magnitude < 0.12f) break;
                float dt = Time.deltaTime;
                vertical = controller.isGrounded ? -2f : vertical + gravity * dt;
                controller.Move((flat.normalized * Mathf.Min(speed, flat.magnitude / dt) + Vector3.up * vertical) * dt);
                t += dt;
                yield return null;
            }
        }
    }
}
