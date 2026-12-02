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
    /// Trap houses en la escena generada (2026-12-01): la escalera se sube andando y la malla llega arriba; al acercarse
    /// sale la gente en sus puestos (también arriba); la puerta atrancada se revienta a patadas y salta la alarma; el
    /// portal de un bloque lleva al pasillo del piso trap y su puerta también se revienta.
    /// </summary>
    public class TrapHousePlayTests
    {
        GameObject player;
        CharacterController controller;
        PlayerInteractor interactor;

        IEnumerator Load()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            Assert.IsNotNull(player);
            controller = player.GetComponent<CharacterController>();
            interactor = player.GetComponent<PlayerInteractor>();
            var health = player.GetComponent<Health>();
            if (health) health.Damaged += _ => health.Heal(1000f); // que no lo maten mientras patea
        }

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

        [UnityTest]
        public IEnumerator HouseStairsAreWalkableAndOnTheNavMesh()
        {
            yield return Load();
            var pop = NpcPopulation.Instance;
            if (pop) Object.Destroy(pop.gameObject); // sin gente: solo la escalera
            var movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.enabled = false;
            yield return null;

            var houses = TrapHouse.All.Where(h => h.Kind == TrapKind.House).ToList();
            Assert.Greater(houses.Count, 3, "Faltan trap houses en la escena.");
            foreach (var house in houses)
            {
                var ramp = house.GetComponentsInChildren<BoxCollider>().First(c => c.name == "RampaEscalera");
                float half = ramp.size.z / 2f;
                Vector3 bottom = ramp.transform.TransformPoint(new Vector3(0f, 0f, -half - 0.7f));
                Vector3 top = ramp.transform.TransformPoint(new Vector3(0f, 0f, half + 0.6f));
                // La malla: desde dentro de la puerta se llega a todo lo que se registra, también arriba (y a la calle).
                Assert.IsTrue(NavMesh.SamplePosition(house.EntrancePosition + (house.Center - house.EntrancePosition).normalized * 2f, out var from, 2f, NavMesh.AllAreas), $"{house.Id}: sin malla en la planta baja");
                Assert.IsTrue(house.Containers.Any(c => c.transform.position.y > 2.6f), $"{house.Id}: nada que registrar arriba");
                if (!house.Door)
                {
                    var path = new NavMeshPath();
                    var outside = house.EntrancePosition - (house.Center - house.EntrancePosition).normalized * 3f;
                    Assert.IsTrue(NavMesh.SamplePosition(outside, out var street, 3f, NavMesh.AllAreas), $"{house.Id}: sin malla delante");
                    NavMesh.CalculatePath(from.position, street.position, NavMesh.AllAreas, path);
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"{house.Id}: de dentro no se sale a la calle");
                }
                AssertContainersReachable(house, from.position);

                // El jugador: al pie de la escalera y arriba andando.
                Place(new Vector3(bottom.x, bottom.y + 0.2f, bottom.z));
                yield return Wait(0.2f);
                yield return WalkTo(controller, ramp.transform.TransformPoint(new Vector3(0f, 0f, -half + 0.2f)), 3f);
                yield return WalkTo(controller, top, 6f);
                Assert.Greater(player.transform.position.y, 2.7f, $"{house.Id}: el jugador no subió (y = {player.transform.position.y:0.00})");
                // Y bajar.
                yield return WalkTo(controller, bottom, 6f);
                Assert.Less(player.transform.position.y, 1.2f, $"{house.Id}: el jugador no bajó");
            }
        }

        [UnityTest]
        public IEnumerator HousePopulatesAndDoorBreaksIntoAlarm()
        {
            yield return Load();
            var house = TrapHouse.All.Where(h => h.Kind == TrapKind.House && h.Door).OrderBy(h => h.Id).First();
            var door = house.Door;
            Place(door.transform.position + Vector3.up * 0.3f);
            yield return Wait(2f);
            Assert.IsTrue(house.Discovered, "No se descubre al llegar a la puerta.");
            Assert.Greater(house.Occupants.Count, 0, "No ha salido nadie.");
            foreach (var o in house.Occupants)
                Assert.IsTrue(o.GetComponent<NavMeshAgent>().isOnNavMesh, $"{o.name} fuera de la malla");
            Assert.IsTrue(house.Occupants.Any(o => o.transform.position.y > 2.6f) || house.Occupants.Count < 4, "Nadie arriba con la casa llena.");

            for (int i = 0; i < door.KicksNeeded && !door.Broken; i++)
            {
                door.Interact(interactor);
                yield return Wait(1.1f);
            }
            Assert.IsTrue(door.Broken, $"La puerta aguanta {door.KicksNeeded} patadas.");
            Assert.IsTrue(house.Alerted, "Reventar la puerta no da la alarma.");
            yield return Wait(0.5f);
            AssertContainersReachable(house, door.transform.position); // desde la calle, con la puerta reventada
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator FlatPortalLeadsToCorridorAndDoorBreaks()
        {
            yield return Load();
            var flat = TrapHouse.All.Where(h => h.Kind == TrapKind.Apartment).OrderBy(h => h.Id).First();
            var portal = Object.FindObjectsByType<Elevator>(FindObjectsSortMode.None)
                .OrderBy(e => (e.transform.position - flat.EntrancePosition).sqrMagnitude).First();
            Place(portal.transform.position + Vector3.up * 0.3f);
            yield return Wait(0.5f);
            Assert.IsTrue(flat.Discovered, "El piso no se descubre en el portal.");
            interactor.Teleport(portal.Destination);
            yield return Wait(2.5f);
            Assert.Less(Vector3.Distance(player.transform.position, portal.Destination.position), 1.5f, "El portal no lleva al pasillo.");
            Assert.Greater(flat.Occupants.Count, 0, "En el piso no hay nadie.");
            Assert.IsFalse(flat.PlayerInside, "El pasillo cuenta como dentro del piso.");

            var door = flat.Door;
            Assert.IsNotNull(door);
            Place(door.transform.position + Vector3.up * 0.1f);
            for (int i = 0; i < door.KicksNeeded && !door.Broken; i++)
            {
                door.Interact(interactor);
                yield return Wait(1.1f);
            }
            Assert.IsTrue(door.Broken);
            Assert.IsTrue(flat.Alerted);
            yield return Wait(0.5f); // la hoja deja de cortar la malla
            AssertContainersReachable(flat, door.transform.position);
            Time.timeScale = 1f;
        }

        /// <summary>Desde <paramref name="from"/> se llega por la malla (a distancia de uso) a todos los sitios que se registran.</summary>
        static void AssertContainersReachable(TrapHouse house, Vector3 from)
        {
            Assert.IsTrue(NavMesh.SamplePosition(from, out var start, 1.5f, NavMesh.AllAreas), $"{house.Id}: sin malla en {from}");
            var path = new NavMeshPath();
            foreach (var c in house.Containers)
            {
                var at = c.transform.position;
                Assert.IsTrue(NavMesh.SamplePosition(at + Vector3.up * 0.2f, out var hit, 1.2f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - at.y) < 0.8f,
                    $"{house.Id}: sin malla junto a {c.name}");
                NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path);
                // Vale con llegar a distancia de uso (el sitio puede quedar en un rincón estrecho entre muebles).
                bool near = path.corners.Length > 0 && Mathf.Abs(path.corners[^1].y - at.y) < 1f
                            && Vector2.Distance(new Vector2(path.corners[^1].x, path.corners[^1].z), new Vector2(at.x, at.z)) < c.Radius;
                if (path.status != NavMeshPathStatus.PathComplete && !near)
                {
                    // Qué hay arriba con collider (para ver qué cierra el paso).
                    var parts = house.GetComponentsInChildren<Collider>()
                        .Where(k => k.bounds.max.y > 3.2f && k.bounds.min.y < 5f && k.bounds.min.y > 2.5f)
                        .Select(k => $"{k.name}[{house.transform.InverseTransformPoint(k.bounds.min):0.0}..{house.transform.InverseTransformPoint(k.bounds.max):0.0}]");
                    Assert.Fail($"{house.Id}: no se llega a {c.name} en {house.transform.InverseTransformPoint(hit.position):0.00} (se corta en {(path.corners.Length > 0 ? house.transform.InverseTransformPoint(path.corners[^1]).ToString("0.00") : "-")}). Arriba: {string.Join(" ", parts)}");
                }
            }
        }

        static IEnumerator WalkTo(CharacterController controller, Vector3 target, float maxSeconds)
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
