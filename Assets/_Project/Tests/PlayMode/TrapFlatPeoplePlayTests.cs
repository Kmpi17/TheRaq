using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// La gente de los pisos trap (2026-12-07) en la escena generada, con puestos de prueba: cuántos salen por tipo y al
    /// rehacerse (sin jefe), y que los que trabajan hacen su recorrido, reaccionan a la alarma, pelean o se esconden sin
    /// salir del piso y vuelven a su puesto.
    /// </summary>
    [Category("Escena")]
    public class TrapFlatPeoplePlayTests
    {
        static readonly OccupantRole[] Workers = { OccupantRole.Grower, OccupantRole.Packer, OccupantRole.Hauler, OccupantRole.Loader, OccupantRole.Prepper };
        static readonly Vector3 FarAway = new(0f, 0.2f, -200f);

        GameObject player;
        CharacterController controller;
        Health health;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            TrapHouse.Restore("");
        }

        IEnumerator Load()
        {
            Time.captureFramerate = 30;
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            controller = player.GetComponent<CharacterController>();
            health = player.GetComponent<Health>();
            health.Damaged += _ => health.Heal(1000f);
            NpcPopulation.Instance.AutoSpawn = false;
            WantedSystem.Instance.Frisks = false;
        }

        static List<TrapHouse> Flats() => Object.FindObjectsByType<TrapFlat>(FindObjectsSortMode.None).OrderBy(f => f.Kind).Select(f => f.GetComponent<TrapHouse>()).ToList();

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

        /// <summary>Delante de la puerta, en el pasillo del edificio.</summary>
        static Vector3 Outside(TrapHouse house) => house.transform.TransformPoint(new Vector3(0f, 0.05f, 0f));

        /// <summary>Le pone al piso un puesto por papel, repartidos por los cuartos; el que mueve cajas y el cultivador, con dos paradas.</summary>
        static void UsePosts(TrapHouse house, params OccupantRole[] roles)
        {
            var flat = house.GetComponent<TrapFlat>();
            var posts = new NpcSpot[roles.Length];
            for (int i = 0; i < roles.Length; i++)
            {
                var room = flat.Rooms[i % 6];
                float z = i < 6 ? -1f : 1f;
                var node = Floor(house, room.center + new Vector2(0f, z), "Puesto_" + roles[i]);
                posts[i] = node.gameObject.AddComponent<NpcSpot>();
                posts[i].Configure(NpcActivity.Hangout, 1, 0.3f, true, false, false);
                if (roles[i] is not (OccupantRole.Grower or OccupantRole.Hauler)) continue;
                node.gameObject.AddComponent<WorkRound>().Configure(
                    Floor(house, room.center + new Vector2(-2.5f, 1f), "Parada_1"), Floor(house, room.center + new Vector2(2.5f, 1f), "Parada_2"));
            }
            house.Configure(house.Id, house.DisplayName, house.Kind, house.Tier, house.Owner, house.transform.InverseTransformPoint(house.Center), house.Size,
                null, posts, roles, house.Containers.ToArray(), house.Door);
        }

        static Transform Floor(TrapHouse house, Vector2 plan, string name)
        {
            var at = house.transform.TransformPoint(new Vector3(plan.x, 0f, plan.y));
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas), $"{house.Id}: sin malla en {plan}");
            var t = new GameObject(name).transform;
            t.SetParent(house.transform, false);
            t.position = hit.position;
            return t;
        }

        static void SetState(IEnumerable<TrapHouse> houses, TrapState state)
            => TrapHouse.Restore(string.Concat(houses.Select(h => $"{h.Id}:{(int)state}:600|")));

        [UnityTest, Timeout(300000)]
        public IEnumerator PeoplePerKindAndHalfWithoutBossWhileRecovering()
        {
            yield return Load();
            var flats = Flats();
            foreach (var f in flats)
                UsePosts(f, OccupantRole.Guard, OccupantRole.Boss, OccupantRole.Grower, OccupantRole.Packer, OccupantRole.Hauler, OccupantRole.Loader, OccupantRole.Prepper, OccupantRole.Lounger);

            foreach (var (state, counts) in new[] { (TrapState.Recovering, new[] { 2, 3, 3, 4 }), (TrapState.Discovered, new[] { 4, 5, 6, 7 }) })
            {
                SetState(flats, state);
                foreach (var f in flats)
                {
                    Place(Outside(f));
                    yield return Wait(1f);
                    var kind = f.GetComponent<TrapFlat>().Kind;
                    int want = counts[Array.IndexOf(new[] { TrapFlatKind.Home, TrapFlatKind.Grow, TrapFlatKind.Warehouse, TrapFlatKind.Activity }, kind)];
                    Assert.AreEqual(want, f.Occupants.Count, $"{kind}, {state}");
                    Assert.AreEqual(state != TrapState.Recovering, f.Occupants.Any(o => o.HouseRole == OccupantRole.Boss), $"{kind}, {state}: jefe");
                    foreach (var o in f.Occupants) Assert.AreEqual(1f, o.transform.lossyScale.y, 0.01f, $"{kind}: {o.HouseRole} no tiene talla de adulto");
                }
                Place(FarAway);
                yield return Wait(1f);
                Assert.IsTrue(flats.All(f => f.Occupants.Count == 0), "lejos, la gente se quita");
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WorkersWalkTheirRoundAndGoBackToTheirPostAfterAnAlarm()
        {
            yield return Load();
            var house = Flats().Single(f => f.GetComponent<TrapFlat>().Kind == TrapFlatKind.Warehouse);
            UsePosts(house, Workers);
            SetState(new[] { house }, TrapState.Discovered);
            Place(Outside(house));
            yield return Wait(1f);
            Assert.AreEqual(Workers.Length, house.Occupants.Count);

            foreach (var o in house.Occupants.Where(o => o.HouseRole is OccupantRole.Grower or OccupantRole.Hauler))
            {
                var post = PostOf(house, o);
                foreach (var target in post.GetComponent<WorkRound>().Stops.Append(post.transform))
                {
                    // En la parada y mirando hacia donde mira ella.
                    yield return Until(() => Near(o, target) && Vector3.Angle(o.transform.forward, target.forward) < 10f, 90f);
                    Assert.IsTrue(ok, $"{o.HouseRole} no llega a {target.name} ({o.Current})");
                }
            }

            house.Alert("Prueba", house.Center);
            yield return Until(() => house.Occupants.All(o => o.Current is NpcBrain.State.Hold or NpcBrain.State.Investigate), 15f);
            Assert.IsTrue(ok, "no reaccionan a la alarma: " + States(house));
            Assert.AreEqual(NpcBrain.State.Hold, house.Occupants.Single(o => o.HouseRole == OccupantRole.Grower).Current, "el cultivador aguanta");
            Assert.IsTrue(house.Occupants.Any(o => o.Current == NpcBrain.State.Investigate), "nadie va a mirar");

            yield return Until(() => !house.Alerted, TrapHouseMath.AlertSeconds + 5f);
            foreach (var o in house.Occupants)
            {
                yield return Until(() => o.Current == NpcBrain.State.AtSpot && Near(o, PostOf(house, o).transform), 90f);
                Assert.IsTrue(ok, $"{o.HouseRole} no vuelve a su puesto ({o.Current})");
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WorkersFightOrHideWithoutLeavingTheFlat()
        {
            yield return Load();
            var house = Flats().Single(f => f.GetComponent<TrapFlat>().Kind == TrapFlatKind.Warehouse);
            UsePosts(house, Workers);
            SetState(new[] { house }, TrapState.Discovered);
            bool fought = false, hid = false;
            house.Door.Impact(player); // abierta: podrían salir
            // Quién va armado es al azar: se repite hasta ver a uno pelear y a otro esconderse.
            for (int round = 0; round < 8 && !(fought && hid); round++)
            {
                Place(FarAway);
                yield return Until(() => !house.Alerted && house.Occupants.Count == 0, 60f);
                Assert.IsTrue(ok, "la gente no se quita");
                Place(Outside(house));
                yield return Wait(1f);
                foreach (var o in house.Occupants.ToList())
                {
                    if (health.IsDead) break; // un tiro en la cabeza: reaparece lejos y se vuelve a empezar
                    if (!o) continue; // ya lo han quitado (al reaparecer lejos, la casa se vacía)
                    // Delante de él, dentro del piso (o pegado a él, si tiene una pared delante).
                    var ahead = o.transform.position + o.transform.forward * 3f;
                    bool room = NavMesh.SamplePosition(ahead, out var hit, 2f, NavMesh.AllAreas) && house.Contains(hit.position + Vector3.up);
                    Place((room ? hit.position : o.transform.position + o.transform.forward * 0.6f) + Vector3.up * 0.05f);
                    for (float t = 0f; t < 8f && !health.IsDead; t += Time.deltaTime)
                    {
                        foreach (var each in house.Occupants)
                        {
                            Assert.IsTrue(house.Near(each.transform.position, TrapHouseMath.LeashMargin), $"{each.HouseRole} ha salido del piso ({each.Current})");
                            fought |= each.Armed && each.Current == NpcBrain.State.Combat;
                            hid |= each.Current == NpcBrain.State.Cower && house.Contains(each.transform.position);
                        }
                        yield return null;
                    }
                }
            }
            Assert.IsTrue(fought, "ningún trabajador armado pelea");
            Assert.IsTrue(hid, "ningún trabajador desarmado se esconde en el piso");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HatchCustomersQueueBuyAndLeave_RunFromShots_AndStayAwayFromALootedFlat()
        {
            yield return Load();
            var house = Flats().Single(f => f.GetComponent<TrapFlat>().Kind == TrapFlatKind.Activity);
            var queue = house.GetComponent<TrapCustomers>();
            SetState(new[] { house }, TrapState.Discovered);
            // Al fondo del pasillo del edificio, lejos de la escalera: ni estorba ni se mete en la cola.
            Place(house.transform.TransformPoint(new Vector3(11.5f, 0.05f, 0f)));

            yield return Until(() => queue.Customers.Any(c => c.BuyingAtHatch), 40f);
            Assert.IsTrue(ok, "nadie llega a comprar");
            var first = queue.Customers.First(c => c.BuyingAtHatch);
            yield return Until(() => !first, 40f);
            Assert.IsTrue(ok, "el primero no se va por la escalera");

            yield return Until(() => queue.Customers.Any(c => c.InTrapQueue), 45f);
            Assert.IsTrue(ok, "no llega otro");
            Assert.LessOrEqual(queue.Customers.Count, 3);
            var scared = queue.Customers.ToList();
            NpcAlerts.Gunshot(player.transform.position, player, null);
            yield return Wait(1.5f);
            foreach (var c in scared) Assert.IsTrue(!c || c.Current is NpcBrain.State.Flee or NpcBrain.State.Cower, $"con un tiro: {(c ? c.Current : default)}");
            for (float t = 0f; t < 35f; t += Time.deltaTime)
            {
                Assert.IsTrue(queue.Customers.All(scared.Contains), "llega gente con la alarma");
                yield return null;
            }

            yield return Until(() => !house.Alerted && queue.Customers.Count == 0, 60f);
            Assert.IsTrue(ok, "tras la alarma, los agachados no se van");
            SetState(new[] { house }, TrapState.Looted);
            for (float t = 0f; t < 45f; t += Time.deltaTime)
            {
                Assert.AreEqual(0, queue.Customers.Count, "llega gente a un piso saqueado");
                yield return null;
            }
        }

        static NpcSpot PostOf(TrapHouse house, NpcBrain o) => house.Posts.Single(p => p.name == "Puesto_" + o.HouseRole);

        static bool Near(NpcBrain o, Transform t)
        {
            var d = o.transform.position - t.position;
            d.y = 0f;
            return d.magnitude < 0.7f;
        }

        static string States(TrapHouse house) => string.Join(", ", house.Occupants.Select(o => $"{o.HouseRole} {o.Current}"));

        bool ok;

        IEnumerator Until(Func<bool> condition, float maxSeconds)
        {
            ok = condition();
            for (float t = 0f; t < maxSeconds && !ok; t += Time.deltaTime)
            {
                yield return null;
                ok = condition();
            }
        }
    }
}
