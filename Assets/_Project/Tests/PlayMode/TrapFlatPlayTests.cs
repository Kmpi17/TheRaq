using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Los pisos trap de la escena generada (2026-12-07): uno por tipo con la planta de 22 × 18 m y sus medidas, cada luz
    /// con su lámpara, y la prueba de recorrido: la malla llega a todo el suelo libre, a los puestos y a los sitios que
    /// registrar, y el jugador, movido con el mando por el <see cref="PlayerMovement"/> de verdad, llega a cada uno y cruza
    /// la puerta reventada y cada vano por el centro y desviado.
    /// </summary>
    public class TrapFlatPlayTests : InputTestFixture
    {
        const float Width = 22f, Depth = 18f, Hall = 3.5f, MinRoom = 5f, PassWidth = 1.8f, PassHeight = 2.4f;
        const float LampReach = 0.6f;   // de una luz a la pieza que la da
        const float AboveDoors = 2.7f;  // por encima de los vanos (dinteles) y de los muebles: solo hay paredes
        const float MeshMargin = 0.9f;  // la malla se queda a 0.6 m de las paredes, más una celda
        static readonly float[] Offsets = { 0f, 0.25f, -0.25f, 0.5f, -0.5f };

        Gamepad pad;
        GameObject player;
        CharacterController controller;

        public override void Setup()
        {
            base.Setup();
            currentTime = TestScenes.InputClockStart;
            GameInput.Reset();
            pad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            GameInput.Reset();
            base.TearDown();
        }

        static List<TrapFlat> Flats() => Object.FindObjectsByType<TrapFlat>(FindObjectsSortMode.None).OrderBy(f => f.Kind).ToList();

        static IEnumerator LoadScene()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator OneFlatPerKindWithTheSharedPlan()
        {
            yield return LoadScene();
            var flats = Flats();
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(TrapFlatKind)), flats.Select(f => f.Kind).ToArray(), "un piso de cada tipo");
            Physics.SyncTransforms();

            foreach (var flat in flats)
            {
                var house = flat.GetComponent<TrapHouse>();
                string id = $"{house.Id} ({flat.Kind})";
                Assert.AreEqual(Width, house.Size.x, 0.01f, id);
                Assert.AreEqual(Depth, house.Size.z, 0.01f, id);
                foreach (var other in flats.Where(o => o != flat))
                    Assert.IsFalse(Solid(flat).Intersects(Solid(other)), $"{id} se pisa con {other.name}");

                // Las medidas, de pared a pared en la escena.
                Assert.AreEqual(Hall, Clear(flat, flat.Spaces[0].center, Vector3.right), 0.02f, $"{id}: ancho del pasillo");
                Assert.AreEqual(Depth, Clear(flat, flat.Spaces[0].center, Vector3.forward), 0.05f, $"{id}: fondo del pasillo");
                Assert.AreEqual(6, flat.Rooms.Count, id);
                for (int n = 1; n <= 6; n++)
                {
                    var c = flat.Rooms[n - 1].center;
                    Assert.GreaterOrEqual(Clear(flat, c, Vector3.right), MinRoom, $"{id}: ancho del cuarto {n}");
                    Assert.GreaterOrEqual(Clear(flat, c, Vector3.forward), MinRoom, $"{id}: fondo del cuarto {n}");
                }
                Assert.GreaterOrEqual(flat.Passages.Count, 1 + 6 + 1, $"{id}: la puerta, los seis vanos y algún paso entre cuartos");
                foreach (var p in flat.Passages.Skip(1))
                {
                    var across = Vector3.Cross(Vector3.up, p.direction);
                    Assert.AreEqual(PassWidth, ClearAt(flat, p.center + Vector3.up, across), 0.02f, $"{id}: ancho de {p.name}");
                    Assert.AreEqual(PassHeight, ClearAt(flat, p.center + Vector3.up, Vector3.up), 0.02f, $"{id}: alto de {p.name}");
                }
            }
        }

        /// <summary>Los pisos ya amueblados: un puesto por persona y los sitios con los que sale su valor. Cada tipo entra al montarlo.</summary>
        [UnityTest]
        public IEnumerator FurnishedFlatHasAPostPerPersonAndItsLootSpots([Values(TrapFlatKind.Grow)] TrapFlatKind kind)
        {
            yield return LoadScene();
            var flat = Flats().Single(f => f.Kind == kind);
            var house = flat.GetComponent<TrapHouse>();
            Assert.AreEqual(TrapHouseMath.Occupants(kind, TrapState.Discovered), house.Posts.Length, "puestos");
            CollectionAssert.AreEquivalent(LootTables.FlatSpots(kind), house.Containers.Select(c => c.Kind).ToArray(), "sitios que registrar");
        }

        static Bounds Solid(TrapFlat flat)
        {
            var parts = flat.GetComponentsInChildren<Collider>();
            var b = parts[0].bounds;
            foreach (var c in parts) b.Encapsulate(c.bounds);
            return b;
        }

        static float Clear(TrapFlat flat, Vector2 at, Vector3 axis) => ClearAt(flat, new Vector3(at.x, AboveDoors, at.y), axis);

        /// <summary>Hueco libre por un punto local en los dos sentidos de un eje.</summary>
        static float ClearAt(TrapFlat flat, Vector3 local, Vector3 axis)
        {
            var from = flat.transform.TransformPoint(local);
            var dir = flat.transform.TransformDirection(axis);
            Assert.IsTrue(Physics.Raycast(from, dir, out var a, 30f), $"{flat.name}: sin pared desde {local} hacia {axis}");
            Assert.IsTrue(Physics.Raycast(from, -dir, out var b, 30f), $"{flat.name}: sin pared desde {local} hacia {-axis}");
            return a.distance + b.distance;
        }

        [UnityTest]
        public IEnumerator EveryLightHasItsLampAndStaysInItsRoom()
        {
            yield return LoadScene();
            foreach (var flat in Flats())
            {
                var root = flat.transform.Cast<Transform>().Single(t => t.name.StartsWith("Piso_"));
                var lights = root.GetComponentsInChildren<Light>(true);
                var lamps = root.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial.IsKeywordEnabled("_EMISSION")).ToList();
                foreach (var l in lights)
                {
                    var p = l.transform.position;
                    float nearest = lamps.Min(r => Mathf.Sqrt(r.bounds.SqrDistance(p)));
                    Assert.Less(nearest, LampReach, $"{flat.name}: luz sin lámpara en {flat.transform.InverseTransformPoint(p)}");
                }
                for (int n = 1; n <= 6; n++)
                    Assert.IsTrue(lights.Any(l => l.shadows != LightShadows.None && flat.Rooms[n - 1].Contains(Plan(flat, l))), $"{flat.name}: el cuarto {n} no tiene luz principal con sombras");
                Assert.IsTrue(lights.Any(l => l.shadows != LightShadows.None && flat.Spaces[0].Contains(Plan(flat, l))), $"{flat.name}: el pasillo no tiene luz principal con sombras");

                // Las que no dan sombras atraviesan las paredes: su alcance no llega al espacio de al lado.
                foreach (var l in lights.Where(l => l.shadows == LightShadows.None))
                {
                    var p = Plan(flat, l);
                    foreach (var s in flat.Spaces.Where(s => !s.Contains(p)))
                    {
                        var closest = new Vector2(Mathf.Clamp(p.x, s.xMin, s.xMax), Mathf.Clamp(p.y, s.yMin, s.yMax));
                        Assert.LessOrEqual(l.range, Vector2.Distance(p, closest) + 0.01f, $"{flat.name}: la luz pequeña de {p} sale de su cuarto");
                    }
                }
            }
        }

        static Vector2 Plan(TrapFlat flat, Component c)
        {
            var p = flat.transform.InverseTransformPoint(c.transform.position);
            return new Vector2(p.x, p.z);
        }

        // ---------- Recorrido ----------

        [UnityTest, Timeout(900000)]
        public IEnumerator EverythingIsWalkable([Values] TrapFlatKind kind)
        {
            Time.captureFramerate = 60; // pasos fijos: el mismo recorrido en cada pasada
            yield return LoadScene();
            player = GameObject.FindWithTag("Player");
            controller = player.GetComponent<CharacterController>();
            if (NpcPopulation.Instance) Object.Destroy(NpcPopulation.Instance.gameObject); // sin gente: solo el piso
            // La cámara, quieta y mirando al norte: el mando mueve en los ejes del piso.
            Object.FindAnyObjectByType<ThirdPersonCamera>().enabled = false;
            Camera.main.transform.rotation = Quaternion.identity;

            var flat = Flats().Single(f => f.Kind == kind);
            var house = flat.GetComponent<TrapHouse>();
            house.Door.Impact(player);
            yield return Wait(3f); // la hoja acaba de girar, se acaba la cámara lenta y la malla se abre
            Assert.IsTrue(house.Door.Broken);

            var problems = new List<string>();
            CheckMesh(flat, house, problems);
            foreach (var p in flat.Passages)
            foreach (float offset in Offsets)
                yield return Cross(flat, p, offset, problems);
            foreach (var post in house.Posts) yield return WalkFromDoor(flat, post.transform.position, 0.4f, post.name, problems);
            foreach (var stop in WorkStops(flat)) yield return WalkFromDoor(flat, stop.position, 0.4f, stop.name, problems);
            foreach (var c in house.Containers) yield return WalkFromDoor(flat, c.transform.position, 0.4f, c.name, problems);
            Assert.IsEmpty(problems, $"{house.Id} ({kind}):\n" + string.Join("\n", problems));
        }

        /// <summary>Las paradas de los que trabajan con recorrido.</summary>
        static IEnumerable<Transform> WorkStops(TrapFlat flat) => flat.GetComponentsInChildren<WorkRound>().SelectMany(r => r.Stops);

        /// <summary>Delante de la puerta, en el pasillo del edificio.</summary>
        static Vector3 Outside(TrapFlat flat) => flat.transform.TransformPoint(new Vector3(0f, 0.05f, 0.4f));

        /// <summary>Rejilla de 0.5 m: donde cabe el jugador hay malla al lado y se llega desde fuera de la puerta.</summary>
        void CheckMesh(TrapFlat flat, TrapHouse house, List<string> problems)
        {
            Assert.IsTrue(NavMesh.SamplePosition(Outside(flat), out var start, 1f, NavMesh.AllAreas), "sin malla delante de la puerta");
            var path = new NavMeshPath();
            void Reach(Vector3 world, float margin, string what)
            {
                var local = flat.transform.InverseTransformPoint(world);
                if (!NavMesh.SamplePosition(world, out var hit, margin, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - world.y) > 0.3f)
                    problems.Add($"sin malla en {what} {local:0.0}");
                else if (!NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    problems.Add($"la malla no llega a {what} {local:0.0}");
            }
            int free = 0;
            float r = controller.radius;
            foreach (var s in flat.Spaces)
            for (float x = s.xMin + 0.4f; x < s.xMax - 0.35f; x += 0.5f)
            for (float z = s.yMin + 0.4f; z < s.yMax - 0.35f; z += 0.5f)
            {
                var at = flat.transform.TransformPoint(new Vector3(x, 0f, z));
                if (Physics.CheckCapsule(at + Vector3.up * (r + 0.05f), at + Vector3.up * (controller.height - r), r, ~(1 << GameLayers.IgnoreRaycast), QueryTriggerInteraction.Ignore)) continue;
                free++;
                Reach(at, MeshMargin, "suelo");
            }
            Assert.Greater(free, 800, $"{flat.name}: casi no hay suelo libre");
            foreach (var p in house.Posts) Reach(p.transform.position, MeshMargin, p.name);
            foreach (var s in WorkStops(flat)) Reach(s.position, MeshMargin, s.name);
            foreach (var c in house.Containers) Reach(c.transform.position, MeshMargin, c.name);
        }

        IEnumerator Cross(TrapFlat flat, TrapFlat.Passage p, float offset, List<string> problems)
        {
            var across = Vector3.Cross(Vector3.up, p.direction) * offset;
            var a = flat.transform.TransformPoint(p.center + across - p.direction * 1.1f);
            var b = flat.transform.TransformPoint(p.center + across + p.direction * 1.1f);
            Place(a);
            yield return Wait(0.1f);
            foreach (var target in new[] { b, a })
            {
                yield return Walk(target, 0.2f, 3f);
                if (!arrived) problems.Add($"atascado en {p.name} desviado {offset:0.00}: {Where(flat)}");
            }
        }

        /// <summary>Desde fuera de la puerta hasta un sitio, siguiendo el camino de la malla.</summary>
        IEnumerator WalkFromDoor(TrapFlat flat, Vector3 target, float near, string what, List<string> problems)
        {
            Place(Outside(flat));
            yield return Wait(0.1f);
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(target, out var end, MeshMargin, NavMesh.AllAreas) || !NavMesh.SamplePosition(Outside(flat), out var start, 1f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)) yield break; // ya lo apunta CheckMesh
            foreach (var corner in path.corners.Append(target))
            {
                yield return Walk(corner, near, 10f);
                if (arrived) continue;
                problems.Add($"el jugador no llega a {what}: atascado en {Where(flat)}");
                yield break;
            }
        }

        /// <summary>Dónde se ha quedado el jugador y qué toca, para el mensaje del fallo.</summary>
        string Where(TrapFlat flat)
        {
            var feet = player.transform.position;
            float r = controller.radius + 0.1f;
            var touching = Physics.OverlapCapsule(feet + Vector3.up * r, feet + Vector3.up * (controller.height - r), r, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !c.transform.IsChildOf(player.transform)).Select(c => c.name);
            var move = player.GetComponent<PlayerMovement>();
            return $"{flat.transform.InverseTransformPoint(feet):0.00}, suelo {controller.isGrounded}, velocidad {move.PlanarVelocity:0.0}, bloqueado {move.Locked}, mando {move.InputDirection:0.0}, toca [{string.Join(", ", touching)}]";
        }

        bool arrived;

        IEnumerator Walk(Vector3 target, float near, float maxSeconds)
        {
            arrived = false;
            for (float t = 0f; t < maxSeconds && !arrived; t += Time.deltaTime)
            {
                var to = target - player.transform.position;
                var stick = new Vector2(to.x, to.z);
                arrived = stick.magnitude < near;
                Stick(arrived ? Vector2.zero : stick.normalized);
                yield return null;
            }
            Stick(Vector2.zero);
            yield return null;
        }

        /// <summary>
        /// El stick, escrito directamente en el estado del mando. Con <c>Set(…, queueEventOnly: true)</c> la cola de eventos se
        /// paraba a veces un par de segundos y el jugador seguía corriendo con la última orden (parecía un atasco).
        /// </summary>
        void Stick(Vector2 value) => InputState.Change(pad.leftStick, value);

        void Place(Vector3 at)
        {
            controller.enabled = false;
            player.transform.position = at;
            controller.enabled = true;
            player.GetComponent<PlayerMovement>().ResetMotion();
            Physics.SyncTransforms();
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }
    }
}
