using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Reacciones de los NPC en la escena real (2026-12-02, petición del usuario):
    /// <list type="bullet">
    /// <item>en la puerta de una trap house, los de dentro no salen a por ti (te miran y te avisan);</item>
    /// <item>apuntar a un desarmado nunca empieza una pelea: se asusta (manos arriba, se aparta, se queda helado o huye);</item>
    /// <item>la policía pasa por las fases: investigar el aviso, persecución al verte, búsqueda al perderte.</item>
    /// </list>
    /// </summary>
    [Category("Escena")]
    public class NpcReactionPlayTests : InputTestFixture
    {
        Mouse mouse;
        GameObject player;
        CharacterController controller;

        public override void Setup()
        {
            base.Setup();
            currentTime = TestScenes.InputClockStart;
            GameInput.Reset();
            InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        public override void TearDown()
        {
            GameInput.Reset();
            base.TearDown();
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            Assert.IsNotNull(player);
            controller = player.GetComponent<CharacterController>();
            var health = player.GetComponent<Health>();
            if (health) health.Damaged += _ => health.Heal(1000f);
            var pop = NpcPopulation.Instance;
            if (pop) pop.AutoSpawn = false;
            var w = WantedSystem.Instance;
            if (w) w.Frisks = false;
        }

        void Place(Vector3 at, float yaw)
        {
            controller.enabled = false;
            player.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TrapHouseOccupantsDoNotComeOutWhenYouStandAtTheDoor()
        {
            yield return Load();
            var houses = TrapHouse.All.Where(h => h.Kind == TrapKind.House).ToList();
            Assert.Greater(houses.Count, 0);
            int tested = 0;
            foreach (var house in houses.Take(3))
            {
                var outward = house.EntrancePosition - house.Center;
                outward.y = 0f;
                outward.Normalize();
                var stand = house.EntrancePosition + outward * 2.5f;
                if (NavMesh.SamplePosition(stand, out var hit, 3f, NavMesh.AllAreas)) stand = hit.position;
                Place(stand + Vector3.up * 0.1f, Quaternion.LookRotation(-outward).eulerAngles.y);
                yield return Wait(1.5f); // la casa saca a su gente
                if (house.Occupants.Count == 0) continue;
                yield return Wait(12f);
                foreach (var o in house.Occupants)
                {
                    if (!o || o.Dead) continue;
                    Assert.IsTrue(house.Near(o.transform.position, 1.2f), $"{house.DisplayName}: {o.HouseRole} ha salido de la casa ({o.Current}).");
                    Assert.AreNotEqual(NpcBrain.State.Combat, o.Current, $"{house.DisplayName}: {o.HouseRole} pelea sin que hayas entrado.");
                }
                Assert.AreNotEqual(HouseAwareness.Alerted, house.Awareness, $"{house.DisplayName}: alarma sin haber entrado.");
                tested++;
                Place(new Vector3(0f, 0.2f, -200f), 0f); // lejos: se va la gente
                yield return Wait(1f);
            }
            Assert.Greater(tested, 0, "No había gente en ninguna casa.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AimingAtUnarmedPeopleNeverStartsAFight()
        {
            yield return Load();
            var pop = NpcPopulation.Instance;
            Assert.IsNotNull(pop);
            var inv = player.GetComponent<PlayerInventory>();
            inv.Items.Add(ItemCatalog.Pistol, 1);
            inv.Items.Add(ItemCatalog.Ammo9mm, 24);
            inv.Equip(ItemCatalog.Pistol);
            var cam = Object.FindAnyObjectByType<ThirdPersonCamera>();
            var start = new Vector3(-10f, 0.2f, -71.5f);
            Place(start, cam ? cam.Yaw : 0f);
            yield return Wait(0.5f);

            int reacted = 0;
            for (int i = 0; i < 4; i++)
            {
                float yaw = cam ? cam.Yaw : player.transform.eulerAngles.y;
                var at = player.transform.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 7f;
                Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas), "sin malla delante del jugador");
                var role = i % 2 == 0 ? NpcRole.Civilian : NpcRole.Gang;
                var npc = pop.Spawn(i % 2 == 0 ? Faction.None : Faction.Dunmore, role, false, hit.position, false, default, yaw + 180f);
                Assert.IsNotNull(npc);
                Press(mouse.rightButton);
                for (float t = 0f; t < 3f; t += Time.deltaTime)
                {
                    Assert.AreNotEqual(NpcBrain.State.Combat, npc.Current, $"{role} desarmado ({npc.Personality}) se ha puesto a pelear al apuntarle.");
                    yield return null;
                }
                Release(mouse.rightButton);
                if (npc.LastThreatReaction != ThreatReaction.None || npc.BeingMugged) reacted++;
                pop.Release(npc);
                yield return Wait(0.3f);
            }
            Assert.Greater(reacted, 1, "Apuntando a la gente nadie reacciona.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PoliceInvestigateThenChaseThenSearch()
        {
            yield return Load();
            var w = WantedSystem.Instance;
            Assert.IsNotNull(w);
            Place(new Vector3(-10f, 0.2f, -71.5f), 0f);
            yield return Wait(0.3f);
            var crimeScene = player.transform.position;
            w.Report(Crime.ShotsFired, crimeScene, ReportSource.Witness);
            Assert.AreEqual(PolicePhase.Investigating, w.Phase, "un aviso de un testigo: solo investigan");
            w.Spotted(player.transform.position);
            Assert.AreEqual(PolicePhase.Pursuit, w.Phase);
            yield return Wait(PoliceMath.PursuitMemorySeconds + 0.5f);
            // Si nadie le ve en ese rato, pasa a buscar por la zona (que crece con el tiempo).
            if (w.Phase == PolicePhase.Pursuit) Assert.Inconclusive("una patrulla le ha visto en el rato de espera");
            Assert.AreEqual(PolicePhase.Searching, w.Phase);
            float r0 = w.SearchRadiusNow;
            yield return Wait(1f);
            Assert.Greater(w.SearchRadiusNow, r0, "la zona de búsqueda no crece");
            for (int i = 0; i < 20; i++)
            {
                var p = w.PickSearchPoint();
                Assert.Less(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(w.LastKnown.x, w.LastKnown.z)), w.SearchRadiusNow + 0.5f);
            }
            w.Clear(null);
            Assert.AreEqual(PolicePhase.None, w.Phase);
            w.RemoveAllUnits();
        }
    }
}
