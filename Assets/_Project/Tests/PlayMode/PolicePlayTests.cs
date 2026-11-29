using System.Collections;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// La policía en un suelo plano con malla hecha en el momento (sin la escena ni patrullas): te dan el alto y, si te
    /// quedas quieto, te detienen (pierdes armas y el 30 % del dinero); si huyes, sube a nivel 2 y te persiguen a pie; si
    /// les disparas, disparan; y los testigos de un tiroteo llaman al 911. Peticiones del usuario (docs/npcs/policia.md).
    /// </summary>
    public class PolicePlayTests
    {
        GameObject ground, player, system;
        Health playerHealth;
        CharacterController controller;
        WantedSystem wanted;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return TestScenes.Fresh();
            NpcAlerts.Clear();
            NpcBrain.ResetPlayerCache();
            Time.timeScale = 4f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            foreach (var b in Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None)) Object.Destroy(b.gameObject);
            if (ground) Object.Destroy(ground);
            if (player) Object.Destroy(player);
            if (system) Object.Destroy(system);
            NpcBrain.ResetPlayerCache();
        }

        void World(Vector3 center)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Suelo";
            ground.transform.position = center + Vector3.down * 0.5f;
            ground.transform.localScale = new Vector3(120f, 1f, 120f);
            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc));
            surface.BuildNavMesh();

            player = new GameObject("Jugador") { tag = "Player", layer = GameLayers.IgnoreRaycast };
            player.transform.position = center;
            controller = player.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.height = 1.8f;
            playerHealth = player.AddComponent<Health>();

            system = new GameObject("Policia");
            wanted = system.AddComponent<WantedSystem>();
            wanted.Frisks = false;
        }

        static NpcBrain Npc(Vector3 position, NpcRole role, bool armed)
        {
            var go = new GameObject(role == NpcRole.Police ? "Policia" : "NPC") { layer = GameLayers.Npc };
            go.transform.position = position;
            go.AddComponent<Health>();
            var brain = go.AddComponent<NpcBrain>();
            brain.Init(Faction.None, role, armed);
            if (role == NpcRole.Police) brain.InitPolice(null);
            return brain;
        }

        [UnityTest]
        public IEnumerator StandingStillInFrontOfAnOfficerGetsYouArrested()
        {
            var center = new Vector3(0f, 0f, -150f);
            World(center);
            var inventory = player.AddComponent<PlayerInventory>();
            inventory.Items.Add(ItemCatalog.Pistol, 1);
            inventory.Items.Add(ItemCatalog.Ammo9mm, 24);
            var cop = Npc(center + new Vector3(0f, 0f, 14f), NpcRole.Police, true);
            int money = inventory.Money;
            wanted.Report(Crime.Assault, center, ReportSource.Police);
            Assert.AreEqual(1, wanted.Level);

            bool ordered = false;
            for (float t = 0f; t < 20f && !wanted.Arresting; t += Time.deltaTime)
            {
                if (cop.Current == NpcBrain.State.Order) ordered = true;
                yield return null;
            }
            Assert.IsTrue(ordered, "primero le da el alto apuntándole");
            Assert.IsTrue(wanted.Arresting, "quieto delante del policía: detenido");
            while (wanted.Arresting) yield return null;
            Assert.AreEqual(0, wanted.Level);
            Assert.AreEqual(0, inventory.Items.Count(ItemCatalog.Pistol), "le quitan la pistola");
            Assert.AreEqual(0, inventory.Items.Count(ItemCatalog.Ammo9mm), "y las balas");
            Assert.AreEqual(money - PoliceMath.JailFine(money), inventory.Money, "y el 30 % del dinero");
        }

        [UnityTest]
        public IEnumerator RunningFromTheOrderRaisesTheLevelAndTheyChaseOnFoot()
        {
            var center = new Vector3(0f, 0f, -150f);
            World(center);
            var cop = Npc(center + new Vector3(0f, 0f, 7f), NpcRole.Police, true);
            wanted.Report(Crime.Assault, center, ReportSource.Police);
            for (float t = 0f; t < 6f && cop.Current != NpcBrain.State.Order; t += Time.deltaTime) yield return null;
            Assert.AreEqual(NpcBrain.State.Order, cop.Current);
            yield return new WaitForSeconds(0.4f);

            bool chased = false;
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                controller.Move(Vector3.back * 6.5f * Time.deltaTime); // esprintando, alejándose
                if (cop.Current == NpcBrain.State.Chase) chased = true;
                yield return null;
            }
            Assert.AreEqual(2, wanted.Level, "huir del alto sube a nivel 2");
            Assert.IsTrue(chased, "y le persigue a pie");
            Assert.IsFalse(wanted.Arresting, "esprintando no le alcanza");
        }

        [UnityTest]
        public IEnumerator ShootingAnOfficerMakesThePoliceShootBack()
        {
            var center = new Vector3(0f, 0f, -150f);
            World(center);
            var cop = Npc(center + new Vector3(0f, 0f, 10f), NpcRole.Police, true);
            yield return null;
            cop.Health.TakeDamage(new DamageInfo(20f, DamageKind.Bullet, cop.transform.position + Vector3.up * 0.4f, Vector3.forward, player));
            Assert.AreEqual(4, wanted.Level, "disparar a la policía: nivel 4");
            for (float t = 0f; t < 15f && playerHealth.Pool.Current >= playerHealth.Pool.Max; t += Time.deltaTime) yield return null;
            Assert.Less(playerHealth.Pool.Current, playerHealth.Pool.Max, "disparan a matar");
        }

        [UnityTest]
        public IEnumerator WitnessesOfAShootingCallTheCops()
        {
            var center = new Vector3(0f, 0f, -150f); // zona neutral: la mayoría llama
            World(center);
            for (int i = 0; i < 8; i++) Npc(center + new Vector3(-12f + i * 3f, 0f, 15f), NpcRole.Civilian, false);
            yield return new WaitForSeconds(0.5f);
            NpcAlerts.Gunshot(center, player, null);
            bool someoneCalls = false;
            for (float t = 0f; t < 12f && wanted.Level == 0; t += Time.deltaTime)
            {
                foreach (var b in Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None)) if (b.Calling) someoneCalls = true;
                yield return null;
            }
            Assert.IsTrue(someoneCalls, "alguien saca el móvil");
            Assert.AreEqual(2, wanted.Level, "un tiroteo denunciado es nivel 2");
            Assert.Less(Vector3.Distance(wanted.LastKnown, center), 1f, "la policía va a donde fue el tiroteo");
        }
    }
}
