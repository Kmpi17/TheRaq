using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Grabador de animaciones del personaje (no es un test de verdad: es explícito y no comprueba nada). Carga la
    /// escena generada, monta un plató despejado en el aire (suelo, muro alto, muro bajo y una valla), maneja al jugador
    /// con teclado y ratón simulados (quieto, andar apuntando, correr, esprintar, agachado quieto, andando y apuntando, apuntar y moverse de lado y hacia
    /// atrás, disparar, puñetazos, cubrirse en muro alto y bajo moviéndose de lado y asomándose, y escalar) y guarda
    /// fotogramas de cada acción desde un lado, desde 3/4 por delante y con la cámara del juego.
    /// Salida: &lt;proyecto&gt;/ingame/animaciones/&lt;carpeta&gt;/&lt;acción&gt;_&lt;vista&gt;_NN.ppm (se pasan a PNG fuera), con la carpeta en la
    /// variable de entorno GTACHIRAQ_CAPTURA (por defecto "ultima"). Se lanza con
    /// <c>-runTests -testPlatform PlayMode -testFilter GTAChiraq.Tests.AnimationCapturePlayTests</c>.
    /// </summary>
    [Explicit("Grabador de animaciones: se lanza a mano")]
    [Category("Capturas")]
    public class AnimationCapturePlayTests : InputTestFixture
    {
        const int Size = 360;
        static readonly Vector3 Stage = new(0f, 400f, 0f);

        Keyboard keyboard;
        Mouse mouse;
        GameObject player;
        CharacterController controller;
        PlayerInventory inventory;
        ThirdPersonCamera followCamera;
        Camera shotCamera;
        Texture2D readback;
        string outDir;

        public override void Setup()
        {
            base.Setup();
            currentTime = TestScenes.InputClockStart;
            GameInput.Reset();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            GameInput.Reset();
            base.TearDown();
        }

        IEnumerator Begin()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "animaciones", folder);
            Directory.CreateDirectory(outDir);
            Time.captureFramerate = 60; // pasos de tiempo fijos: misma animación en cada grabación

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            Assert.IsNotNull(player, "La escena no tiene jugador.");
            controller = player.GetComponent<CharacterController>();
            inventory = player.GetComponent<PlayerInventory>();
            followCamera = Object.FindAnyObjectByType<ThirdPersonCamera>();
            BuildStage();
            shotCamera = new GameObject("CamaraGrabador").AddComponent<Camera>();
            shotCamera.enabled = false;
            shotCamera.fieldOfView = 38f;
            shotCamera.nearClipPlane = 0.05f;
            shotCamera.clearFlags = CameraClearFlags.SolidColor;
            shotCamera.backgroundColor = new Color(0.55f, 0.57f, 0.6f);
            readback = new Texture2D(Size, Size, TextureFormat.RGB24, false);
        }

        /// <summary>
        /// NPC quietos en su sitio (2026-11-30, fase 5): un corro de tres y dos esperando en una parada contra la pared
        /// del plató, con la malla de navegación hecha en el momento. Se fuerza que dos fumen (si no, es al azar).
        /// <c>-testFilter ...RecordNpcs</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordNpcs()
        {
            yield return Begin();
            var population = Object.FindAnyObjectByType<NpcPopulation>();
            Assert.IsNotNull(population, "La escena no tiene población de NPC.");
            population.enabled = false; // que no saque ni quite a nadie alrededor del plató
            foreach (var b in Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None)) Object.Destroy(b.gameObject);
            var floor = GameObject.Find("PlatoSuelo");
            var surface = floor.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
            surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children; // solo el suelo del plató (con Volume salía vacía)
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc));
            surface.BuildNavMesh();
            Debug.Log($"[Grabador] malla plato: datos {(surface.navMeshData ? surface.navMeshData.sourceBounds.ToString() : "ninguno")} muestra {UnityEngine.AI.NavMesh.SamplePosition(Stage + new Vector3(0f, 0.1f, 1.5f), out _, 2f, UnityEngine.AI.NavMesh.AllAreas)}");

            NpcSpot Spot(Vector3 local, float yaw, NpcActivity activity, int capacity, float radius)
            {
                var go = new GameObject("SitioPrueba_" + activity);
                go.transform.SetPositionAndRotation(Stage + local, Quaternion.Euler(0f, yaw, 0f));
                var spot = go.AddComponent<NpcSpot>();
                spot.Configure(activity, capacity, radius, false, true, true);
                return spot;
            }
            // Pared alta del plató: cara delantera en z = 5.8. La parada, de espaldas a ella; el corro, delante.
            var wait = Spot(new Vector3(0.6f, 0f, 5.35f), 180f, NpcActivity.Wait, 2, 0.7f);
            var corro = Spot(new Vector3(-2.2f, 0f, 3.2f), 0f, NpcActivity.Hangout, 3, 1f);
            var npcs = new System.Collections.Generic.List<NpcBrain>();
            for (int i = 0; i < 5; i++)
            {
                var brain = population.Spawn(Faction.None, NpcRole.Civilian, false, Stage + new Vector3(-1f + i * 0.6f, 0.05f, 1.5f), false, default, 0f);
                if (!brain) continue;
                npcs.Add(brain);
                var ag = brain.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (ag && UnityEngine.AI.NavMesh.SamplePosition(brain.transform.position, out var navHit, 2f, UnityEngine.AI.NavMesh.AllAreas)) ag.Warp(navHit.position);
            }
            // Dos fuman seguro (uno en la parada, otro en el corro).
            var smokerField = typeof(NpcAnimator).GetField("smoker", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var seedField = typeof(NpcAnimator).GetField("gestureSeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int i = 0; i < npcs.Count; i++)
                if (npcs[i].TryGetComponent(out NpcAnimator anim))
                {
                    smokerField?.SetValue(anim, i == 0 || i == 3);
                    // Una semilla par no, impar sí gesticula al hablar (NpcAnimator.ArmsCrossed): uno cruzado y el resto habla.
                    seedField?.SetValue(anim, (i == 2 ? 0.4f : 1.4f) + 2f * i);
                }
            // El jugador, lejos (a un lado del plató) y quieto.
            yield return Place(new Vector3(14f, 0f, -12f));
            yield return Wait(9f);
            string states = "";
            foreach (var n in npcs)
            {
                var ag = n.GetComponent<UnityEngine.AI.NavMeshAgent>();
                states += $" {n.Current}@{n.transform.position - Stage} malla {ag && ag.isOnNavMesh} activo {n.isActiveAndEnabled} agente {(ag ? ag.enabled : false)}";
            }
            states += $" sitios {NpcSpot.All.Count} triangulos {UnityEngine.AI.NavMesh.CalculateTriangulation().vertices.Length}";
            Debug.Log($"[Grabador] npc:{states}");

            var look = Stage + new Vector3(-0.6f, 1f, 4.4f);
            for (int n = 0; n < 16; n++)
            {
                if (n > 0) yield return Wait(0.6f);
                yield return null;
                Shot("npc_reposo", "frente", n, look + new Vector3(0.8f, 0.6f, -5.2f), look);
                Shot("npc_reposo", "lado", n, look + new Vector3(4.6f, 0.5f, -1.6f), look + new Vector3(0f, 0f, 0.4f));
                Shot("npc_reposo", "parada", n, Stage + new Vector3(2.6f, 1.4f, 1.9f), Stage + new Vector3(0.6f, 0.9f, 5.4f));
            }
            foreach (var n in npcs) if (n) Object.Destroy(n.gameObject);
            Object.Destroy(wait.gameObject);
            Object.Destroy(corro.gameObject);
            Object.Destroy(surface);
        }

        /// <summary>
        /// Pies en el suelo (IK de pies, 2026-11-30): quieto con un pie en un bordillo de 15 cm, cruzándolo andando y
        /// subiendo y bajando unos escalones. <c>-testFilter ...RecordFeet</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordFeet()
        {
            yield return Begin();
            Equip(null);
            var made = new System.Collections.Generic.List<GameObject>();
            GameObject Box(Vector3 center, Vector3 size, Color color)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.position = Stage + center;
                go.transform.localScale = size;
                go.GetComponent<Renderer>().material.color = color;
                made.Add(go);
                return go;
            }
            // Bordillo a lo largo de Z en x = 10.12 (la acera, a la derecha), y tres escalones de 15 cm más adelante.
            Box(new Vector3(11.5f, 0.075f, -8f), new Vector3(2.75f, 0.15f, 6f), new Color(0.62f, 0.62f, 0.6f));
            for (int i = 0; i < 3; i++)
            {
                float start = -6f + 0.35f * i, end = -4f;
                Box(new Vector3(-10f, 0.075f * (i + 1), (start + end) * 0.5f), new Vector3(2f, 0.15f * (i + 1), end - start), new Color(0.6f, 0.58f, 0.55f));
            }
            Physics.SyncTransforms();
            feetShots = true;
            yield return null;

            // Quieto con el pie derecho en el bordillo (el centro, justo en la arista).
            yield return Place(new Vector3(10.05f, 0f, -8f));
            yield return Wait(0.6f);
            yield return Record("bordillo_quieto", 4, 0.25f);
            // Cruzando el bordillo andando (Alt + D: hacia la acera, de lado a la cámara).
            yield return Place(new Vector3(8.6f, 0f, -9f));
            yield return Hold(new ButtonControl[] { keyboard.leftAltKey, keyboard.dKey }, 0.1f);
            yield return Record("bordillo_cruzar", 10, 0.12f);
            yield return Place(new Vector3(-10f, 0f, -8.2f));
            // Subiendo los escalones andando.
            Down(keyboard.leftAltKey);
            yield return null;
            Down(keyboard.wKey);
            yield return Wait(1.2f);
            yield return Record("escalones", 12, 0.12f);
            yield return Place(new Vector3(-10f, 0f, -9f));
            feetShots = false;
            foreach (var go in made) Object.Destroy(go);
        }

        /// <summary>
        /// Coches (2026-11-30; rehecho el 2026-12-03 con la puerta de verdad): saltar por encima de un coche aparcado y,
        /// desde el lado del copiloto con F mantenido, rodearlo hasta la puerta del conductor, forzar la cerradura, abrir,
        /// sentarse y cerrar; luego bajar (F). Usa un coche aparcado de la escena (con su <see cref="CarDoor"/>), copiado al
        /// plató. <c>-testFilter ...RecordCars</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordCars()
        {
            yield return Begin();
            Equip(null);
            // Sedán aparcado de lado (el lateral izquierdo, el del conductor, mirando a −Z), cerrado.
            var root = CopySceneCar(Stage + new Vector3(-4f, 0f, -2f), -90f);
            var car = root.GetComponent<VehicleController>();
            if (!root.TryGetComponent(out VehicleLock carLock)) carLock = root.AddComponent<VehicleLock>();
            carLock.Configure(true, 2.5f, 0f);
            carShots = true;
            yield return null;

            // Saltar el coche: corre hacia el lateral y Espacio.
            yield return Place(new Vector3(-2.9f, 0f, -4.6f));
            yield return Hold(new ButtonControl[] { keyboard.wKey }, 0.2f);
            Down(keyboard.spaceKey);
            yield return null;
            Up(keyboard.spaceKey);
            yield return Record("saltar_coche", 12, 0.07f);
            yield return Place(new Vector3(-2.9f, 0f, -6.5f));

            // Forzar desde el otro lado: F mantenido; rodea el coche, fuerza, abre, se sienta y cierra.
            var entry = player.GetComponent<VehicleEntry>();
            yield return Place(new Vector3(-4.6f, 0f, 0.7f));
            Down(keyboard.fKey);
            yield return Record("forzar_rodear", 14, 0.25f);
            Debug.Log($"[Grabador] forzar: etapa {entry.Current} forzando {entry.Forcing} cerradura {entry.ForceHandle - Stage} jugador {player.transform.position - Stage}");
            yield return Record("forzar", 12, 0.2f);
            Debug.Log($"[Grabador] subir: etapa {entry.Current} puerta {(entry.Door ? entry.Door.Open01 : -1f):0.00} jugador {player.transform.position - Stage}");
            yield return Record("subir", 48, 0.05f);
            Up(keyboard.fKey);
            yield return Wait(0.8f);
            Debug.Log($"[Grabador] conduciendo {entry.IsDriving} etapa {entry.Current}");

            // Bajar: F.
            Down(keyboard.fKey);
            yield return null;
            Up(keyboard.fKey);
            yield return Record("bajar", 18, 0.12f);
            Debug.Log($"[Grabador] bajado: etapa {entry.Current} conduciendo {entry.IsDriving} jugador {player.transform.position - Stage} cápsula {controller.enabled}");
            yield return Wait(0.5f);

            // Subir sin forzar (ya es suyo), desde delante del coche: F una vez.
            yield return Place(new Vector3(-7.4f, 0f, -3.2f));
            Down(keyboard.fKey);
            yield return null;
            Up(keyboard.fKey);
            yield return Record("subir_abierto", 22, 0.12f);
            carShots = false;
            if (entry.IsDriving) entry.ExitVehicle();
            Object.Destroy(root);
        }

        /// <summary>
        /// Copia al plató un coche aparcado de la escena (con su puerta, <see cref="CarDoor"/>), quieto, con el suelo del
        /// coche a ras del plató y girado <paramref name="yaw"/>. Si la escena no tiene, el sedán de prueba.
        /// </summary>
        GameObject CopySceneCar(Vector3 at, float yaw)
        {
            CarDoor source = null;
            foreach (var d in Object.FindObjectsByType<CarDoor>(FindObjectsSortMode.None))
                if (d.HasLeaf && d.GetComponent<VehicleLock>() && !d.GetComponent<TrafficCar>() && (!source || string.CompareOrdinal(d.transform.position.ToString(), source.transform.position.ToString()) < 0))
                    source = d;
            GameObject root;
            if (source)
            {
                root = Object.Instantiate(source.gameObject);
                root.name = "CocheGrabador";
                root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                var door = root.GetComponent<CarDoor>();
                root.transform.position += Vector3.up * (at.y - door.FloorWorldY);
            }
            else
            {
                TestCars.Sedan(at + Vector3.up * 0.105f, out root);
                root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                root.GetComponent<VehicleController>().SetDriver(false);
                root.layer = GameLayers.Vehicle;
                root.AddComponent<SolidVisual>();
                var shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(shell.GetComponent<Collider>());
                shell.transform.SetParent(root.transform, false);
                shell.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                shell.transform.localScale = new Vector3(1.9f, 0.9f, 4.6f);
            }
            var body = root.GetComponent<Rigidbody>();
            if (body) body.isKinematic = true;
            Physics.SyncTransforms();
            Debug.Log($"[Grabador] coche: {(source ? "de la escena" : "de prueba")} puerta {(root.GetComponent<CarDoor>() ? root.GetComponent<CarDoor>().HasLeaf : false)}");
            return root;
        }

        /// <summary>
        /// Puertas con bisagras (2026-12-03): en una trap house de nivel 1 de la escena, abrir con F desde fuera, entrar
        /// andando (se cierra detrás) y abrir desde dentro; luego patear la puerta de una de nivel 2–3 (gira de golpe sobre
        /// las bisagras). <c>-testFilter ...RecordDoors</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordDoors()
        {
            yield return Begin();
            Equip(null);
            var pop = NpcPopulation.Instance;
            if (pop) pop.enabled = false;
            // Sin gente en las trap houses: los de dentro (armados en las de nivel alto) salen a ver la puerta y matan al
            // jugador antes de grabar la patada. Las casas dejan de sacar gente.
            foreach (var house in TrapHouse.All.ToArray())
            {
                foreach (var occupant in house.Occupants)
                    if (occupant) Object.Destroy(occupant.gameObject);
                house.enabled = false;
            }
            foreach (var npc in Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None)) Object.Destroy(npc.gameObject);
            yield return null;
            var hinged = Object.FindObjectsByType<HingedDoor>(FindObjectsSortMode.None);
            Assert.Greater(hinged.Length, 0, "No hay puertas con bisagras en la escena.");
            System.Array.Sort(hinged, (a, b) => string.CompareOrdinal(a.transform.position.ToString(), b.transform.position.ToString()));
            var door = hinged[0];
            var inward = door.transform.TransformDirection(Vector3.forward); // el nodo de la puerta mira hacia dentro
            var outside = door.DoorwayCenter - inward * 1.6f;
            yield return PlaceAt(outside, inward);
            Down(keyboard.fKey);
            yield return null;
            Up(keyboard.fKey);
            yield return Record("puerta_abrir", 10, 0.06f);
            Debug.Log($"[Grabador] puerta: abierta {door.Open01:0.00} jugador {player.transform.position - door.DoorwayCenter}");
            Down(keyboard.wKey);
            yield return Record("puerta_entrar", 10, 0.12f);
            Up(keyboard.wKey);
            yield return Record("puerta_cierra_sola", 12, 0.12f);
            Debug.Log($"[Grabador] puerta tras entrar: abierta {door.Open01:0.00}");
            // Desde dentro: se aparta del barrido al abrir.
            yield return PlaceAt(door.DoorwayCenter + inward * 0.9f, -inward);
            Down(keyboard.fKey);
            yield return null;
            Up(keyboard.fKey);
            yield return Record("puerta_abrir_dentro", 10, 0.06f);

            var breach = Object.FindObjectsByType<BreachDoor>(FindObjectsSortMode.None);
            if (breach.Length > 0)
            {
                System.Array.Sort(breach, (a, b) => string.CompareOrdinal(a.transform.position.ToString(), b.transform.position.ToString()));
                var kick = breach[0];
                // Los de dentro (armados en las de nivel alto) matarían al jugador antes de ver la puerta: fuera.
                // Delante del vano: 1.3 m hacia fuera del centro de la hoja, sobre el suelo (escalón, rellano o acera).
                var hingePos = kick.Hinge.position;
                var leafNode = kick.Hinge.Find("Hoja");
                var center = leafNode ? leafNode.position : hingePos; // el centro de la hoja (cerrada)
                var front = center + kick.Outward * 1.3f;
                if (Physics.Raycast(front + Vector3.up * 1.2f, Vector3.down, out var floor, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore)) front = floor.point + Vector3.up * 0.05f;
                Debug.Log($"[Grabador] patada: puerta {kick.transform.position} bisagra {hingePos} fuera {kick.Outward} jugador en {front} suelo {floor.collider?.name}");
                yield return PlaceAt(front, -kick.Outward);
                for (int i = 0; i < kick.KicksNeeded && !kick.Broken; i++)
                {
                    Down(keyboard.fKey);
                    yield return null;
                    Up(keyboard.fKey);
                    yield return Record($"patada_{i}", 14, 0.06f);
                }
                Time.timeScale = 1f;
                Debug.Log($"[Grabador] patada: rota {kick.Broken} giro {kick.Hinge.localEulerAngles}");
            }
        }

        /// <summary>Pone al jugador en <paramref name="at"/> (mundo) mirando a <paramref name="facing"/>, con la cámara detrás.</summary>
        IEnumerator PlaceAt(Vector3 at, Vector3 facing)
        {
            foreach (var key in new ButtonControl[] { keyboard.wKey, keyboard.fKey })
                if (key.isPressed)
                {
                    Up(key);
                    yield return null;
                }
            facing.y = 0f;
            controller.enabled = false;
            player.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.LookRotation(facing));
            controller.enabled = true;
            var movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.ResetMotion();
            if (followCamera) followCamera.SetYaw(player.transform.eulerAngles.y);
            yield return Wait(0.6f);
        }

        /// <summary>
        /// Solo las armas (2026-11-29): cada una en reposo, corriendo, apuntando quieto y apuntando mientras anda, para
        /// comparar cómo se cogen y se apuntan. Se lanza con <c>-testFilter GTAChiraq.Tests.AnimationCapturePlayTests.RecordWeapons</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordWeapons()
        {
            yield return Begin();
            handShots = true;
            string[] weapons =
            {
                ItemCatalog.Pistol, ItemCatalog.Revolver, ItemCatalog.MachinePistol, ItemCatalog.Smg, ItemCatalog.CheapSmg,
                ItemCatalog.Shotgun, ItemCatalog.AkPistol, ItemCatalog.Bat,
            };
            foreach (var id in weapons)
            {
                inventory.Items.Add(id, 1);
                Equip(id);
                yield return Place(new Vector3(-4f, 0f, -6f));
                yield return Record(id + "_reposo", 2, 0.3f);
                yield return Place(new Vector3(-4f, 0f, -8f));
                Down(keyboard.wKey);
                yield return Wait(0.8f);
                yield return Record(id + "_correr", 6, 0.06f);
                Up(keyboard.wKey);
                yield return Place(new Vector3(-4f, 0f, -6f));
                Down(mouse.rightButton);
                yield return Wait(0.5f);
                yield return Record(id + "_apuntar", 2, 0.3f);
                yield return Place(new Vector3(-4f, 0f, -8f), keepAim: true);
                Down(keyboard.wKey);
                yield return Wait(0.6f);
                yield return Record(id + "_apuntar_andar", 6, 0.08f);
                Up(keyboard.wKey);
                Up(mouse.rightButton);
                yield return Wait(0.5f);
            }
            Equip(null);
        }

        [UnityTest]
        public IEnumerator RecordAnimations()
        {
            yield return Begin();

            // Quieto, andar apuntando (andar es la velocidad al apuntar), correr y esprintar, sin arma.
            Equip(null);
            yield return Place(new Vector3(-4f, 0f, -6f));
            yield return Record("quieto", 6, 0.25f);
            yield return Place(new Vector3(-4f, 0f, -12f));
            yield return Hold(new ButtonControl[] { keyboard.wKey }, 0.8f);
            yield return Record("correr", 10, 0.05f);
            Up(keyboard.wKey);
            yield return Place(new Vector3(-4f, 0f, -14f));
            yield return Hold(new ButtonControl[] { keyboard.wKey, keyboard.leftShiftKey }, 1.2f);
            yield return Record("esprintar", 10, 0.04f);
            Up(keyboard.leftShiftKey);
            yield return null;
            Up(keyboard.wKey);
            yield return Wait(0.6f);
            yield return Record("frenar", 4, 0.1f);

            // 2026-11-30: andar despacio (Alt), parar en seco desde la carrera, media vuelta corriendo.
            yield return Place(new Vector3(-4f, 0f, -12f));
            yield return Hold(new ButtonControl[] { keyboard.leftAltKey, keyboard.wKey }, 1.2f);
            yield return Record("andar", 10, 0.09f);
            yield return Place(new Vector3(-4f, 0f, -12f));
            yield return Hold(new ButtonControl[] { keyboard.wKey }, 1f);
            Up(keyboard.wKey);
            yield return Record("parar_en_seco", 8, 0.08f);
            yield return Place(new Vector3(-4f, 0f, -12f));
            yield return Hold(new ButtonControl[] { keyboard.wKey }, 1f);
            Up(keyboard.wKey);
            yield return null;
            Down(keyboard.sKey);
            yield return Record("media_vuelta", 8, 0.07f);
            Up(keyboard.sKey);
            // Apuntando quieto y girando la cámara: los pies dan pasitos para seguir al cuerpo.
            Equip(ItemCatalog.Pistol);
            yield return Place(new Vector3(-4f, 0f, -6f));
            Down(mouse.rightButton);
            yield return Wait(0.5f);
            var turner = new GameObject("GiraCamara").AddComponent<CameraSpinner>();
            turner.Camera = followCamera;
            turner.Rate = 120f;
            yield return Record("girar_sitio", 8, 0.1f);
            Object.Destroy(turner.gameObject);
            Up(mouse.rightButton);
            Equip(null);
            yield return Wait(0.3f);

            // Quieto un buen rato: carga el peso en una pierna, lo cambia y mira alrededor.
            yield return Place(new Vector3(-4f, 0f, -6f));
            yield return Record("quieto_largo", 12, 0.7f);
            // Corriendo en curva (la cámara gira y el personaje la sigue): se inclina hacia dentro.
            yield return Place(new Vector3(6f, 0f, -12f));
            var spinner = new GameObject("GiraCamara").AddComponent<CameraSpinner>();
            spinner.Camera = followCamera;
            spinner.Rate = 110f;
            Down(keyboard.wKey);
            yield return Wait(0.8f);
            yield return Record("correr_curva", 8, 0.08f);
            Up(keyboard.wKey);
            Object.Destroy(spinner.gameObject);
            yield return Wait(0.6f);

            // Agachado (C): quieto, andando hacia delante y de lado, y apuntando agachado.
            yield return Place(new Vector3(-4f, 0f, -6f));
            yield return TapCrouch();
            yield return Wait(0.5f);
            yield return Record("agachado", 3, 0.25f);
            foreach (var (name, key) in new[] { ("agachado_andar", keyboard.wKey), ("agachado_lado", keyboard.dKey) })
            {
                yield return Place(new Vector3(-4f, 0f, -12f));
                Down(key);
                yield return Wait(0.6f);
                yield return Record(name, 10, 0.06f);
                Up(key);
            }
            Equip("pistola");
            yield return Place(new Vector3(-4f, 0f, -6f));
            Down(mouse.rightButton);
            yield return Wait(0.6f);
            yield return Record("agachado_apuntar", 3, 0.2f);
            Up(mouse.rightButton);
            Equip(null);
            yield return TapCrouch();
            yield return Wait(0.4f);

            // Puñetazos (tres seguidos para ver el combo).
            yield return Place(new Vector3(-4f, 0f, -6f));
            for (int i = 0; i < 3; i++)
            {
                Down(mouse.leftButton);
                yield return Wait(0.05f);
                Up(mouse.leftButton);
                yield return Record("punetazo" + (i + 1), 4, 0.06f);
            }

            // Pistola: en reposo, apuntando, apuntando y andando hacia delante, de lado y hacia atrás, y disparando.
            Equip("pistola");
            yield return Place(new Vector3(-4f, 0f, -6f));
            yield return Record("pistola_reposo", 2, 0.2f);
            Down(mouse.rightButton);
            yield return Wait(0.5f);
            yield return Record("apuntar", 3, 0.2f);
            foreach (var (name, key) in new[] { ("apuntar_adelante", keyboard.wKey), ("apuntar_derecha", keyboard.dKey), ("apuntar_atras", keyboard.sKey) })
            {
                yield return Place(new Vector3(-4f, 0f, -8f), keepAim: true);
                Down(key);
                yield return Wait(0.6f);
                yield return Record(name, 8, 0.06f);
                Up(key);
            }
            yield return Place(new Vector3(-4f, 0f, -6f), keepAim: true);
            Down(mouse.leftButton);
            yield return Wait(0.03f);
            Up(mouse.leftButton);
            yield return Record("disparar", 4, 0.05f);
            Up(mouse.rightButton);
            yield return Wait(0.8f);
            yield return Place(new Vector3(-4f, 0f, -8f));
            Down(keyboard.wKey);
            yield return Wait(0.8f);
            yield return Record("correr_pistola", 8, 0.05f);
            Up(keyboard.wKey);
            Equip(null);

            // Cobertura alta: entrar, moverse de lado, quedarse en la esquina y asomarse apuntando.
            yield return Place(new Vector3(0f, 0f, 4.6f));
            yield return TapCover();
            yield return Wait(0.5f);
            yield return Record("cobertura_alta", 3, 0.2f);
            Down(keyboard.dKey);
            yield return Wait(0.3f);
            yield return Record("cobertura_alta_lado", 8, 0.06f);
            yield return Wait(1.5f); // hasta la esquina
            Up(keyboard.dKey);
            yield return Record("cobertura_alta_esquina", 2, 0.2f);
            Equip("pistola");
            Down(mouse.rightButton);
            yield return Wait(0.6f);
            yield return Record("cobertura_alta_asomarse", 3, 0.2f);
            Up(mouse.rightButton);
            Equip(null);
            yield return Wait(0.3f);
            yield return TapCover();

            // Cobertura baja: agachado, de lado y asomándose por encima.
            yield return Place(new Vector3(-8f, 0f, 4.6f));
            yield return TapCover();
            yield return Wait(0.5f);
            yield return Record("cobertura_baja", 3, 0.2f);
            Down(keyboard.aKey);
            yield return Wait(0.3f);
            yield return Record("cobertura_baja_lado", 8, 0.06f);
            Up(keyboard.aKey);
            Equip("pistola");
            Down(mouse.rightButton);
            yield return Wait(0.6f);
            yield return Record("cobertura_baja_asomarse", 3, 0.2f);
            Up(mouse.rightButton);
            Equip(null);
            yield return TapCover();

            // Escalar la valla y el muro alto.
            yield return Place(new Vector3(8f, 0f, 5f));
            Down(keyboard.spaceKey);
            yield return Wait(0.05f);
            Up(keyboard.spaceKey);
            yield return Record("saltar_valla", 12, 0.07f);
            yield return Place(new Vector3(0f, 0f, 5f));
            Down(keyboard.spaceKey);
            yield return Wait(0.05f);
            Up(keyboard.spaceKey);
            yield return Record("escalar_muro", 14, 0.09f);

            Object.Destroy(readback);
            Debug.Log("Grabador de animaciones: fotogramas en " + outDir);
        }

        // ---------- Plató ----------

        void BuildStage()
        {
            GameObject Block(string name, Vector3 center, Vector3 size, Color color)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.position = Stage + center;
                go.transform.localScale = size;
                var r = go.GetComponent<Renderer>();
                r.material = new Material(r.sharedMaterial) { color = color };
                return go;
            }
            Block("PlatoSuelo", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), new Color(0.42f, 0.42f, 0.4f));
            Block("PlatoMuroAlto", new Vector3(0f, 1.15f, 6f), new Vector3(4f, 2.3f, 0.4f), new Color(0.55f, 0.32f, 0.24f));
            Block("PlatoMuroBajo", new Vector3(-8f, 0.5f, 6f), new Vector3(4f, 1f, 0.4f), new Color(0.6f, 0.6f, 0.58f));
            Block("PlatoValla", new Vector3(8f, 0.6f, 6f), new Vector3(3f, 1.2f, 0.25f), new Color(0.45f, 0.35f, 0.25f));
            var light = new GameObject("PlatoLuz").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
        }

        /// <summary>
        /// Pulsa o suelta avanzando antes el reloj de la entrada simulada: el sistema de entrada descarta los eventos con
        /// una marca de tiempo que no avanza, y sin esto las teclas se quedan pulsadas.
        /// </summary>
        void Down(ButtonControl button)
        {
            currentTime += 0.01;
            Press(button);
        }

        void Up(ButtonControl button)
        {
            if (!button.isPressed) return;
            currentTime += 0.01;
            Release(button);
        }

        /// <summary>Pulsa Q (cubrirse) y apunta en el registro si había cobertura delante.</summary>
        IEnumerator TapCover()
        {
            var cover = player.GetComponent<PlayerCover>();
            Debug.Log($"[Grabador] Q: disponible {(cover && cover.Available)} suelo {controller.isGrounded} en cobertura {(cover && cover.InCover)}");
            Down(keyboard.qKey);
            yield return Wait(0.05f);
            Up(keyboard.qKey);
            yield return null;
            Debug.Log($"[Grabador] Q después: en cobertura {(cover && cover.InCover)} baja {(cover && cover.LowCover)}");
        }

        /// <summary>Pulsa C (agacharse o levantarse) y apunta en el registro cómo queda.</summary>
        IEnumerator TapCrouch()
        {
            Down(keyboard.cKey);
            yield return Wait(0.05f);
            Up(keyboard.cKey);
            yield return null;
            var mv = player.GetComponent<PlayerMovement>();
            Debug.Log($"[Grabador] C: agachado {(mv && mv.Crouching)} alto {controller.height}");
        }

        /// <summary>Gira la cámara del juego a ritmo fijo (para correr en curva).</summary>
        /// <summary>
        /// Giros (2026-12-13, fase 2 de animaciones con Blender): girar en el sitio apuntando y media vuelta corriendo, con
        /// los pies de cerca. Además mide cuánto resbala cada pie mientras pisa (en el mundo, después del animador y del IK
        /// de pies) y lo escribe en el log: <c>[Grabador] resbalón &lt;acción&gt;: izq … der …</c>.
        /// <c>-testFilter ...RecordTurns</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordTurns()
        {
            yield return Begin();
            feetShots = true;

            // Apuntando quieto, la cámara gira y el cuerpo la sigue: "Left Turn 90" / "Turn 90 Right" (solo piernas).
            Equip(ItemCatalog.Pistol);
            foreach (var (name, rate) in new[] { ("girar_derecha", 120f), ("girar_izquierda", -120f) })
            {
                yield return Place(new Vector3(-4f, 0f, -6f));
                Down(mouse.rightButton);
                yield return Wait(0.5f);
                var spinner = new GameObject("GiraCamara").AddComponent<CameraSpinner>();
                spinner.Camera = followCamera;
                spinner.Rate = rate;
                var probe = FootSlideProbe.Attach(player);
                yield return Record(name, 8, 0.1f);
                probe.Log(name);
                Object.Destroy(spinner.gameObject);
                Object.Destroy(probe);
                Up(mouse.rightButton);
                yield return Wait(0.5f);
            }
            Equip(null);

            // Corriendo, pedir lo contrario: "Running Turn 180". Se da la vuelta a la cámara con W pulsada: soltar W y
            // pulsar S deja un fotograma sin dirección y entonces salta "Run To Stop", que no deja empezar el giro.
            yield return Place(new Vector3(-4f, 0f, -12f));
            yield return Hold(new ButtonControl[] { keyboard.wKey }, 1f);
            followCamera.SetYaw(followCamera.Yaw + 180f);
            var turn = FootSlideProbe.Attach(player);
            yield return Record("media_vuelta", 8, 0.07f);
            turn.Log("media_vuelta");
            Object.Destroy(turn);
            Up(keyboard.wKey);
            feetShots = false;
        }

        /// <summary>
        /// Andar despacio, trotar y esprintar recto (2026-12-14, fase 4), un ciclo largo de cada uno, midiendo el resbalón de
        /// los pies. <c>-testFilter ...RecordGaits</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordGaits()
        {
            yield return Begin();
            Equip(null);
            foreach (var (name, key, interval) in new[] { ("andar", keyboard.leftAltKey, 0.09f), ("trotar", null, 0.055f), ("esprintar", keyboard.leftShiftKey, 0.05f) })
            {
                yield return Place(new Vector3(-4f, 0f, -16f));
                yield return Hold(key != null ? new ButtonControl[] { keyboard.wKey, key } : new ButtonControl[] { keyboard.wKey }, 1.2f);
                var probe = FootSlideProbe.Attach(player);
                yield return Record(name, 12, interval);
                probe.Log(name);
                Object.Destroy(probe);
            }
        }

        /// <summary>
        /// Cojear (clip "Injured Walk") con cada pierna herida, al paso y con prisa. <c>-testFilter ...RecordLimp</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator RecordLimp()
        {
            yield return Begin();
            Equip(null);
            var health = player.GetComponent<Health>();
            foreach (var (name, side, slow) in new[] { ("cojear_izquierda", -1, true), ("cojear_derecha", 1, true), ("cojear_prisa", -1, false) })
            {
                health.Wounds.Clear();
                health.Wounds.Hit(BodyZone.Leg, DamageKind.Melee, 200f, side);
                yield return Place(new Vector3(-4f, 0f, -14f));
                yield return Hold(slow ? new ButtonControl[] { keyboard.wKey, keyboard.leftAltKey } : new ButtonControl[] { keyboard.wKey }, 1.5f);
                var probe = FootSlideProbe.Attach(player);
                yield return Record(name, 14, 0.1f);
                probe.Log(name);
                Object.Destroy(probe);
            }
            health.Wounds.Clear();
        }

        sealed class CameraSpinner : MonoBehaviour
        {
            public ThirdPersonCamera Camera;
            public float Rate;
            void Update()
            {
                if (Camera) Camera.SetYaw(Camera.Yaw + Rate * Time.deltaTime);
            }
        }

        void Equip(string id)
        {
            if (inventory) inventory.Equip(id);
        }

        /// <summary>Pone al jugador en el plató mirando a +Z, con la cámara detrás, y espera a que se asiente.</summary>
        IEnumerator Place(Vector3 local, bool keepAim = false)
        {
            // Una tecla por fotograma: dos cambios del mismo dispositivo en un fotograma se pisan.
            foreach (var key in new ButtonControl[] { keyboard.wKey, keyboard.aKey, keyboard.sKey, keyboard.dKey, keyboard.leftShiftKey, keyboard.leftAltKey })
                if (key.isPressed)
                {
                    Up(key);
                    yield return null;
                }
            if (!keepAim && mouse.rightButton.isPressed)
            {
                Up(mouse.rightButton);
                yield return null;
            }
            controller.enabled = false;
            player.transform.SetPositionAndRotation(Stage + local + Vector3.up * 0.05f, Quaternion.identity);
            controller.enabled = true;
            var movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.ResetMotion();
            if (followCamera) followCamera.SetYaw(0f);
            yield return Wait(0.6f);
        }

        IEnumerator Hold(ButtonControl[] keys, float seconds)
        {
            foreach (var key in keys)
            {
                Down(key);
                yield return null; // una tecla por fotograma: dos en el mismo se pisan
            }
            yield return Wait(seconds);
        }

        static IEnumerator Wait(float seconds)
        {
            int frames = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f));
            for (int i = 0; i < frames; i++) yield return null;
        }

        /// <summary>Guarda <paramref name="count"/> fotogramas cada <paramref name="interval"/> s desde las tres vistas.</summary>
        IEnumerator Record(string action, int count, float interval)
        {
            var mv = player.GetComponent<PlayerMovement>();
            var combat = player.GetComponent<PlayerCombat>();
            Debug.Log($"[Grabador] {action}: pos {player.transform.position - Stage} vel {(mv ? mv.PlanarVelocity : Vector3.zero)} " +
                      $"move {GameInput.Actions.Move.ReadValue<Vector2>()} w {keyboard.wKey.isPressed} aim {GameInput.Actions.Aim.IsPressed()} " +
                      $"apuntando {(combat && combat.IsAiming)} arma {(inventory ? inventory.EquippedId : "-")} bloqueado {(mv && mv.Locked)} menu {GameUi.MenuOpen}");
            for (int n = 0; n < count; n++)
            {
                if (n > 0) yield return Wait(interval);
                yield return null;
                var root = player.transform;
                var focus = root.position + Vector3.up * 0.95f;
                if (feetShots)
                {
                    // Los pies de cerca: de frente (fijo, -Z del plató) y de lado (+X), a ras de suelo.
                    var feet = root.position + Vector3.up * 0.3f;
                    Shot(action, "pies", n, feet + new Vector3(0.25f, 0.25f, 1.9f), feet);
                    Shot(action, "pies_lado", n, feet + new Vector3(-2.2f, 0.3f, 0.2f), feet);
                }
                if (carShots)
                {
                    // Con el coche delante: de lado y desde arriba (por encima del techo), y desde detrás en diagonal.
                    Shot(action, "lado", n, focus + carSide * 5.5f + Vector3.up * 1.9f, focus);
                    Shot(action, "frente", n, focus - carAcross * 3.4f + carSide * 1.8f + Vector3.up * 1.5f, focus + carAcross * 0.6f);
                }
                else
                {
                    Shot(action, "lado", n, focus + root.right * 3.6f + Vector3.up * 0.15f, focus);
                    Shot(action, "frente", n, focus + (root.forward * 2.6f + root.right * 1.7f) + Vector3.up * 0.35f, focus);
                }
                if (handShots)
                {
                    // De cerca, las manos (2026-11-30): de delante a la derecha y desde la izquierda.
                    Transform hl = null, hr = null;
                    foreach (var t in player.GetComponentsInChildren<Transform>())
                    {
                        if (t.name == "ManoIzq") hl = t;
                        else if (t.name == "ManoDer") hr = t;
                    }
                    if (hl && hr)
                    {
                        var mid = (hl.position + hr.position) * 0.5f + Vector3.down * 0.04f;
                        Shot(action, "manos", n, mid + root.forward * 0.75f + root.right * 0.55f + Vector3.up * 0.12f, mid);
                        Shot(action, "manos_izq", n, mid + root.forward * 0.45f - root.right * 0.7f + Vector3.up * 0.1f, mid);
                    }
                }
                var main = Camera.main;
                if (main) Save(action, "juego", n, main);
            }
        }

        /// <summary>Además de las vistas de siempre, dos de cerca de las manos.</summary>
        bool handShots;
        /// <summary>Vistas para la escena del coche (fijas respecto al coche: a lo largo y de un lado a otro).</summary>
        bool carShots, feetShots;
        Vector3 carSide = Vector3.right, carAcross = Vector3.forward;

        void Shot(string action, string view, int n, Vector3 from, Vector3 lookAt)
        {
            shotCamera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
            Save(action, view, n, shotCamera);
        }

        /// <summary>
        /// PPM binario (P6): el proyecto no tiene el módulo de conversión de imágenes en tiempo de juego, así que no hay
        /// EncodeToPNG; se pasan a PNG fuera de Unity (Pillow lee PPM).
        /// </summary>
        static byte[] ToPpm(Texture2D texture)
        {
            var pixels = texture.GetPixels32();
            int w = texture.width, h = texture.height;
            var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n");
            var data = new byte[header.Length + w * h * 3];
            header.CopyTo(data, 0);
            int o = header.Length;
            for (int y = h - 1; y >= 0; y--) // PPM va de arriba abajo; las texturas, de abajo arriba
                for (int x = 0; x < w; x++)
                {
                    var c = pixels[y * w + x];
                    data[o++] = c.r;
                    data[o++] = c.g;
                    data[o++] = c.b;
                }
            return data;
        }

        void Save(string action, string view, int n, Camera cam)
        {
            var rt = RenderTexture.GetTemporary(Size, Size, 24);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = previous;
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            readback.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            readback.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(outDir, $"{action}_{view}_{n:00}.ppm"), ToPpm(readback));
        }
    }
}
