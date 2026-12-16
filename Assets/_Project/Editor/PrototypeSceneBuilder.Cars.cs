using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Coches low-poly genéricos (sin marcas ni logotipos), de finales de los 90 y los 2000: sedán grande, coupé,
    /// todoterreno, furgoneta y pickup (2026-11-28). La silueta sale de una malla extruida desde el perfil lateral (carrocería y
    /// habitáculo con los cristales inclinados); encima van paragolpes, calandra, faros, pilotos, matrículas en blanco,
    /// retrovisores, juntas de puertas, tiradores, montantes y ruedas con llanta. Los aparcados pueden llevar nieve,
    /// óxido, una puerta en imprimación o una ventana tapada con plástico. Referencias: coches de
    /// img/estructures/apartaments.jfif y trainavenue.avif.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        enum CarStyle { Sedan, Coupe, Suv, Van, Pickup }

        /// <summary>Medidas de un modelo. Z hacia delante, Y arriba, suelo en y = 0.</summary>
        sealed class CarSpec
        {
            public float Length, Width, Clearance, WheelRadius, Wheelbase;
            public float Belt, Roof, Deck, HoodFront;                                     // línea de cintura, techo, maletero, morro
            public float CabinRearBase, CabinRearTop, CabinFrontTop, CabinFrontBase;      // habitáculo (z)
            public float FrontSeam = float.NaN;                                           // junta delantera de la puerta (NaN: justo detrás del paso de rueda)
            public float[] Pillars = new float[0], DoorSeams = new float[0];
            public bool Chrome;                                                            // paragolpes y calandra cromados
        }

        static CarSpec Spec(CarStyle style) => style switch
        {
            CarStyle.Coupe => new CarSpec
            {
                Length = 4.95f, Width = 1.95f, Clearance = 0.2f, WheelRadius = 0.38f, Wheelbase = 2.8f,
                Belt = 0.98f, Roof = 1.38f, Deck = 0.98f, HoodFront = 0.92f,
                CabinRearBase = -1.7f, CabinRearTop = -0.85f, CabinFrontTop = 0.2f, CabinFrontBase = 0.85f,
                DoorSeams = new[] { -1f }, Chrome = true,
            },
            CarStyle.Suv => new CarSpec
            {
                Length = 4.9f, Width = 2f, Clearance = 0.36f, WheelRadius = 0.42f, Wheelbase = 2.9f,
                Belt = 1.22f, Roof = 1.86f, Deck = 1.2f, HoodFront = 1.12f,
                CabinRearBase = -2.3f, CabinRearTop = -2.22f, CabinFrontTop = 0.6f, CabinFrontBase = 1.15f,
                Pillars = new[] { -0.4f, -1.5f }, DoorSeams = new[] { -0.4f, -0.93f },
            },
            CarStyle.Van => new CarSpec
            {
                Length = 5.4f, Width = 2f, Clearance = 0.28f, WheelRadius = 0.4f, Wheelbase = 3.3f,
                Belt = 1.15f, Roof = 2.05f, Deck = 1.15f, HoodFront = 1.05f,
                CabinRearBase = -2.62f, CabinRearTop = -2.62f, CabinFrontTop = 1.25f, CabinFrontBase = 1.85f,
                FrontSeam = 1.8f, Pillars = new[] { 0.95f, -0.6f, -1.9f }, DoorSeams = new[] { 0.95f, -0.6f },
            },
            // Pickup de cabina sencilla con caja detrás (la caja: la carrocería hasta la cintura, con el fondo oscuro encima).
            CarStyle.Pickup => new CarSpec
            {
                Length = 5.35f, Width = 2f, Clearance = 0.36f, WheelRadius = 0.42f, Wheelbase = 3.25f,
                Belt = 1.2f, Roof = 1.86f, Deck = 1.2f, HoodFront = 1.12f,
                CabinRearBase = -0.5f, CabinRearTop = -0.45f, CabinFrontTop = 0.7f, CabinFrontBase = 1.25f,
                DoorSeams = new[] { -0.42f },
            },
            _ => new CarSpec // sedán grande de tracción trasera
            {
                Length = 5.1f, Width = 1.95f, Clearance = 0.22f, WheelRadius = 0.38f, Wheelbase = 2.9f,
                Belt = 1.02f, Roof = 1.45f, Deck = 1f, HoodFront = 0.95f,
                CabinRearBase = -1.55f, CabinRearTop = -1.05f, CabinFrontTop = 0.45f, CabinFrontBase = 1.05f,
                Pillars = new[] { -0.3f }, DoorSeams = new[] { -0.3f, -0.93f }, Chrome = true,
            },
        };

        static Material[] carBodyPaints;
        static Material carPlayerPaint, carGlass, carChrome, carPlastic, carTire, carWell, carRimGrey, carHeadlight, carHeadlightOn,
            carTaillight, carPlate, carPrimer, carRust, carSnow, carBagPlastic, carSeat;
        static readonly Dictionary<CarStyle, (Mesh body, Mesh cabin, Mesh cabinInside)> carMeshes = new();
        static readonly Dictionary<string, Mesh> driverWindowMeshes = new();

        /// <summary>Materiales de los coches. Se llama al principio de Build(): los usan todas las zonas.</summary>
        static void PrepareCars()
        {
            Material Glossy(string name, Color color, float smoothness, float metallic = 0f)
            {
                var m = Mat(name, color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
                EditorUtility.SetDirty(m);
                return m;
            }

            carBodyPaints = new[]
            {
                Glossy("CarroceriaNegra", new Color(0.04f, 0.04f, 0.05f), 0.6f, 0.2f),
                Glossy("CarroceriaBlanca", new Color(0.78f, 0.78f, 0.76f), 0.55f, 0.1f),
                Glossy("CarroceriaGranate", new Color(0.33f, 0.05f, 0.07f), 0.6f, 0.3f),
                Glossy("CarroceriaAzul", new Color(0.08f, 0.12f, 0.26f), 0.6f, 0.3f),
                Glossy("CarroceriaPlata", new Color(0.55f, 0.56f, 0.58f), 0.6f, 0.6f),
                Glossy("CarroceriaVerde", new Color(0.07f, 0.17f, 0.12f), 0.55f, 0.3f),
                Glossy("CarroceriaBeige", new Color(0.6f, 0.54f, 0.43f), 0.45f, 0.1f),
                Glossy("CarroceriaGris", new Color(0.32f, 0.33f, 0.35f), 0.5f, 0.4f),
            };
            carPlayerPaint = Glossy("CarroceriaJugador", new Color(0.1f, 0.13f, 0.24f), 0.65f, 0.35f);
            carGlass = Glossy("CristalCoche", new Color(0.04f, 0.05f, 0.06f), 0.85f, 0.2f);
            carChrome = Glossy("CromoCoche", new Color(0.75f, 0.75f, 0.78f), 0.8f, 1f);
            carPlastic = Glossy("PlasticoNegro", new Color(0.07f, 0.07f, 0.08f), 0.2f);
            carTire = Mat("Neumatico", new Color(0.06f, 0.06f, 0.06f));
            carWell = Mat("PasoRueda", new Color(0.03f, 0.03f, 0.03f));
            carRimGrey = Glossy("LlantaGris", new Color(0.45f, 0.46f, 0.48f), 0.5f, 0.6f);
            carHeadlight = Glossy("FaroCoche", new Color(0.82f, 0.82f, 0.76f), 0.9f);
            carHeadlightOn = EmissiveMat("FaroCocheEncendido", new Color(1f, 0.95f, 0.8f), 2f);
            carTaillight = Glossy("PilotoTrasero", new Color(0.55f, 0.04f, 0.04f), 0.8f);
            carPlate = Mat("Matricula", new Color(0.85f, 0.84f, 0.78f));
            carPrimer = Mat("Imprimacion", new Color(0.45f, 0.46f, 0.44f));
            carRust = Mat("PinturaOxido", new Color(0.38f, 0.2f, 0.12f));
            carSnow = Glossy("NieveCoche", new Color(0.88f, 0.9f, 0.93f), 0.3f);
            carBagPlastic = Glossy("PlasticoVentana", new Color(0.15f, 0.15f, 0.16f), 0.6f);
            carSeat = Mat("AsientoCoche", new Color(0.16f, 0.14f, 0.12f));
            carMeshes.Clear();
            driverWindowMeshes.Clear();
            parkedCars.Clear();
        }

        // Coches aparcados que se van creando por las zonas. Al final (BuildDrivableParkedCars) se sacan de "Mundo"
        // (que es estático) y se convierten en coches de verdad, cerrados: el jugador los puede robar forzando la puerta.
        static readonly List<(Transform model, CarStyle style)> parkedCars = new();

        // Ruedas de todos los coches que se conducen: centro del WheelCollider, recorrido y punto de reposo del muelle.
        const float CarWheelY = 0.4f, CarSuspension = 0.25f, CarSpringTarget = 0.5f;

        /// <summary>Altura del suelo del modelo respecto al coche: donde apoyan las ruedas en reposo.</summary>
        static float CarGroundY(CarSpec s) => CarWheelY - CarSuspension * (1f - CarSpringTarget) - s.WheelRadius;

        static float CarMass(CarStyle style) => style switch
        {
            CarStyle.Coupe => 1350f,
            CarStyle.Suv => 1900f,
            CarStyle.Van => 2000f,
            CarStyle.Pickup => 2000f,
            _ => 1400f,
        };

        /// <summary>
        /// Convierte un modelo de <see cref="CarModel"/> (con sus pivotes "Rueda") en un coche que se conduce: un objeto
        /// nuevo con Rigidbody, <see cref="VehicleController"/>, un WheelCollider por rueda, punto de salida a la izquierda
        /// y <see cref="SolidVisual"/> (sus colliders están en el modelo, sin Renderer). El modelo queda dentro, con su
        /// suelo donde apoyan las ruedas. Todo va a la capa Vehiculo: la cámara no choca con él, pero se escala, se cubre
        /// y recibe balas.
        /// </summary>
        static GameObject MakeDrivable(Transform model, CarStyle style, string name, Transform parent)
        {
            var spec = Spec(style);
            float groundY = CarGroundY(spec);
            var car = new GameObject(name);
            car.transform.SetParent(parent, false);
            car.transform.SetPositionAndRotation(model.position - Vector3.up * groundY, Quaternion.Euler(0f, model.eulerAngles.y, 0f));
            var pivots = new List<Transform>();
            foreach (Transform child in model)
                if (child.name == "Rueda") pivots.Add(child);
            model.SetParent(car.transform, true);
            model.name = "Modelo";

            var body = car.AddComponent<Rigidbody>();
            body.mass = CarMass(style);
            body.linearDamping = 0.05f;
            body.angularDamping = 0.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var vehicle = car.AddComponent<VehicleController>();
            car.AddComponent<SolidVisual>();

            var wheels = new List<VehicleController.Wheel>();
            for (int i = 0; i < pivots.Count; i++)
            {
                var pivot = pivots[i];
                var local = car.transform.InverseTransformPoint(pivot.position);
                local.y = CarWheelY;
                bool front = local.z > 0f;
                pivot.SetParent(car.transform, true);
                pivot.name = $"Rueda_{(front ? "Del" : "Tras")}{(local.x < 0f ? "Izq" : "Der")}";

                var colliderObject = new GameObject($"WheelCollider_{pivot.name.Substring(6)}");
                colliderObject.transform.SetParent(car.transform, false);
                colliderObject.transform.localPosition = local;
                var wheelCollider = colliderObject.AddComponent<WheelCollider>();
                wheelCollider.radius = spec.WheelRadius;
                wheelCollider.mass = 20f;
                wheelCollider.suspensionDistance = CarSuspension;
                wheelCollider.suspensionSpring = new JointSpring { spring = 35000f, damper = 4500f, targetPosition = CarSpringTarget };

                // Tracción trasera, como un coche americano antiguo.
                wheels.Add(new VehicleController.Wheel { collider = wheelCollider, visual = pivot, steer = front, drive = !front, handbrake = !front });
            }

            var exit = new GameObject("PuntoSalida").transform;
            exit.SetParent(car.transform, false);
            exit.localPosition = new Vector3(-(spec.Width / 2f + 1.05f), 0.1f, 0.3f);

            vehicle.Configure(wheels.ToArray(), exit);
            EditorUtility.SetDirty(vehicle);

            // La puerta del conductor (CarDoor): en el espacio del coche, con el suelo del modelo en groundY.
            var (zf, zr) = DriverDoorSeams(spec);
            float hwCar = spec.Width / 2f;
            var seat = new Vector3(-(hwCar - 0.48f), groundY + spec.Clearance + 0.36f, SeatZ(zf, zr));
            car.AddComponent<CarDoor>().Configure(model.Find(DriverDoorName), DriverDoorAngle, -(hwCar + 0.004f), zf - 0.01f, zr, groundY + spec.Belt,
                groundY, spec.Length / 2f, seat);
            SetLayerRecursively(car, GameLayers.Vehicle);
            return car;
        }

        /// <summary>
        /// Saca de "Mundo" los coches aparcados de todas las zonas y los hace conducibles y cerrados (<see cref="VehicleLock"/>).
        /// Se llama después de construir todas las zonas (las posiciones ya son las finales) y antes de marcar "Mundo"
        /// como estático.
        /// </summary>
        static void BuildDrivableParkedCars()
        {
            var root = new GameObject("CochesAparcados").transform;
            foreach (var (model, style) in parkedCars)
            {
                if (!model) continue;
                var car = MakeDrivable(model, style, "CocheAparcado", root);
                car.AddComponent<VehicleLock>().Configure(isLocked: true, seconds: 2.5f, chanceOfAlarm: 0.35f);
            }
            parkedCars.Clear();
        }

        /// <summary>
        /// Coche aparcado: modelo al azar, con el largo a lo largo de X local antes de girar (como antes). Se apunta en
        /// <see cref="parkedCars"/> y al final pasa a ser un coche conducible y cerrado que se puede robar.
        /// </summary>
        static void ParkedCar(Transform parent, Vector3 ground, float yaw, System.Random rng)
        {
            double roll = rng.NextDouble();
            var style = roll < 0.36 ? CarStyle.Sedan : roll < 0.5 ? CarStyle.Coupe : roll < 0.75 ? CarStyle.Suv : roll < 0.88 ? CarStyle.Pickup : CarStyle.Van;
            var model = CarModel(parent, "CocheAparcado", ground, yaw + 90f, style, carBodyPaints[rng.Next(carBodyPaints.Length)], rng);
            parkedCars.Add((model, style));
        }

        /// <summary>
        /// Crea un coche con el suelo en <paramref name="position"/> y el morro hacia +Z local girado <paramref name="yaw"/>.
        /// Sin <paramref name="wheels"/> no pone ruedas (el coche que se conduce pone las suyas, que mueve su WheelCollider).
        /// </summary>
        static Transform CarModel(Transform parent, string name, Vector3 position, float yaw, CarStyle style, Material paint, System.Random rng,
            bool wheels = true, bool weathered = true, bool lightsOn = false, bool collider = true)
        {
            var s = Spec(style);
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float hl = s.Length / 2f, hw = s.Width / 2f, r = s.WheelRadius, clr = s.Clearance;
            float archTop = 2f * r + 0.02f, archHalf = r + 0.1f;
            float wf = s.Wheelbase / 2f, wr = -s.Wheelbase / 2f;
            float CabinHalfWidth(float y) => Mathf.Lerp(hw - 0.06f, hw - 0.22f, Mathf.InverseLerp(s.Belt, s.Roof, y));
            bool InWell(float z) => Mathf.Abs(z - wf) < archHalf || Mathf.Abs(z - wr) < archHalf;
            var trim = s.Chrome ? carChrome : carPlastic;

            // Vano de la puerta del conductor (2026-12-03): la carrocería y el habitáculo llevan ahí un hueco de verdad, para
            // que con la puerta abierta se vea dentro al que se sienta (antes era una placa oscura por fuera que lo tapaba).
            var opening = DriverDoorOpening(s);

            // Carrocería (malla con el perfil del capó y el maletero) y habitáculo (cristales; el techo en el color de la pintura).
            if (!carMeshes.TryGetValue(style, out var meshes))
            {
                meshes = BuildCarMeshes(style, s, archTop, CabinHalfWidth, opening);
                carMeshes[style] = meshes;
            }
            MeshPart("Carroceria", root, meshes.body, paint);
            MeshPart("Habitaculo", root, meshes.cabin, carGlass, paint);
            // Por dentro (2026-12-16): sin esto, por el vano de la puerta abierta se veía la calle a través del coche y,
            // flotando, el montante del otro lado ("una raya dentro").
            if (opening.has) MeshPart("HabitaculoDentro", root, meshes.cabinInside, carGlass, carSeat);

            // Faldones entre los pasos de rueda y paso de rueda oscuro (para no ver a través).
            void Skirt(float z0, float z1)
            {
                if (z1 - z0 > 0.05f)
                    Box("Faldon", root, new Vector3(0f, (clr + archTop) / 2f, (z0 + z1) / 2f), new Vector3(s.Width, archTop - clr, z1 - z0), paint, collider: false);
            }
            Skirt(-hl, wr - archHalf);
            if (opening.has)
            {
                // Entre las ruedas, en el vano de la puerta: a la izquierda solo el umbral; el resto, entero (es el fondo del interior).
                Skirt(wr + archHalf, opening.zLow);
                Skirt(opening.zf, wf - archHalf);
                float dz = opening.zf - opening.zLow, inner = DoorInteriorDepth;
                Box("Faldon", root, new Vector3(inner / 2f, (clr + archTop) / 2f, (opening.zLow + opening.zf) / 2f), new Vector3(s.Width - inner, archTop - clr, dz), paint, collider: false);
                Box("Faldon", root, new Vector3(-hw + inner / 2f, (clr + opening.yb) / 2f, (opening.zLow + opening.zf) / 2f), new Vector3(inner, opening.yb - clr, dz), paint, collider: false);
            }
            else Skirt(wr + archHalf, wf - archHalf);
            Skirt(wf + archHalf, hl);
            foreach (float wz in new[] { wf, wr })
                Box("PasoRueda", root, new Vector3(0f, (clr + archTop) / 2f + 0.02f, wz), new Vector3(s.Width - 0.06f, archTop - clr - 0.04f, archHalf * 2f - 0.02f), carWell, collider: false);
            if (wheels)
                foreach (float wz in new[] { wf, wr })
                foreach (float side in new[] { -1f, 1f })
                    CarWheel(root, "Rueda", new Vector3(side * (hw - 0.12f), r, wz), r, side, PickRim(style, rng));

            // Montantes del habitáculo y moldura de cintura.
            void Pillar(float zBottom, float zTop)
            {
                foreach (float side in new[] { -1f, 1f })
                    Strut("Montante", root, new Vector3(side * (CabinHalfWidth(s.Belt) + 0.012f), s.Belt, zBottom),
                        new Vector3(side * (CabinHalfWidth(s.Roof) + 0.012f), s.Roof, zTop), 0.08f, paint);
            }
            Pillar(s.CabinFrontBase - 0.03f, s.CabinFrontTop + 0.02f);
            Pillar(s.CabinRearBase + 0.03f, s.CabinRearTop - 0.02f);
            foreach (float z in s.Pillars) Pillar(z, z - 0.04f);
            // Una tira a lo largo del lateral; en el lado del conductor, cortada en el vano de la puerta (la puerta lleva la suya).
            void Strip(string what, float side, float x, float y, float z0, float z1, Vector2 size, Material m)
            {
                if (side < 0f && opening.has)
                {
                    float a = Mathf.Min(z1, opening.zLow - 0.01f), b = Mathf.Max(z0, opening.zf + 0.01f);
                    if (a - z0 > 0.02f) Box(what, root, new Vector3(x, y, (z0 + a) / 2f), new Vector3(size.x, size.y, a - z0), m, collider: false);
                    if (z1 - b > 0.02f) Box(what, root, new Vector3(x, y, (b + z1) / 2f), new Vector3(size.x, size.y, z1 - b), m, collider: false);
                }
                else Box(what, root, new Vector3(x, y, (z0 + z1) / 2f), new Vector3(size.x, size.y, z1 - z0), m, collider: false);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Strip("MolduraCintura", side, side * (CabinHalfWidth(s.Belt) + 0.012f), s.Belt + 0.01f, s.CabinRearBase, s.CabinFrontBase, new Vector2(0.02f, 0.03f), trim);
                Strip("MolduraLateral", side, side * (hw + 0.01f), archTop + 0.06f, -(s.Length - 0.6f) / 2f, (s.Length - 0.6f) / 2f, new Vector2(0.02f, 0.05f), carPlastic);
                Box("Retrovisor", root, new Vector3(side * (hw + 0.1f), s.Belt + 0.08f, s.CabinFrontBase - 0.15f), new Vector3(0.18f, 0.12f, 0.1f), paint, collider: false);
            }

            // Juntas de las puertas y tiradores.
            var seams = new List<float> { float.IsNaN(s.FrontSeam) ? wf - archHalf - 0.04f : s.FrontSeam };
            seams.AddRange(s.DoorSeams);
            seams.Sort((a, b) => b.CompareTo(a));
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in seams)
                {
                    float y0 = InWell(z) ? archTop + 0.02f : clr + 0.06f, y1 = s.Belt - 0.04f;
                    Box("Junta", root, new Vector3(side * (hw + 0.004f), (y0 + y1) / 2f, z), new Vector3(0.012f, y1 - y0, 0.025f), carWell, collider: false);
                }
                // El de la puerta del conductor va en la propia puerta (DriverDoor).
                for (int i = side < 0f ? 1 : 0; i + 1 < seams.Count; i++)
                    Box("Tirador", root, new Vector3(side * (hw + 0.01f), s.Belt - 0.12f, seams[i + 1] + 0.22f), new Vector3(0.02f, 0.04f, 0.2f), trim, collider: false);
            }
            if (seams.Count >= 2) DriverDoor(root, s, paint, trim, seams[0], seams[1], archTop, archHalf, wr, CabinHalfWidth);

            // Delante: paragolpes, calandra, faros y matrícula (en blanco).
            bool boxy = style == CarStyle.Suv || style == CarStyle.Van || style == CarStyle.Pickup;
            foreach (float end in new[] { -1f, 1f })
                Box("Paragolpes", root, new Vector3(0f, clr + 0.2f, end * hl), new Vector3(s.Width + 0.04f, 0.22f, 0.2f), trim, collider: false);
            float lightY = archTop + 0.04f;
            Box("Calandra", root, new Vector3(0f, lightY, hl + 0.012f), new Vector3(s.Width - 1.25f, boxy ? 0.2f : 0.16f, 0.03f), trim, collider: false);
            foreach (float side in new[] { -1f, 1f })
                Box("Faro", root, new Vector3(side * (hw - 0.32f), lightY, hl + 0.015f), new Vector3(0.42f, 0.16f, 0.03f), lightsOn ? carHeadlightOn : carHeadlight, collider: false);
            Box("Matricula", root, new Vector3(0f, clr + 0.2f, hl + 0.11f), new Vector3(0.5f, 0.14f, 0.02f), carPlate, collider: false);

            // Detrás: pilotos (verticales en el todoterreno y la furgoneta) y matrícula.
            foreach (float side in new[] { -1f, 1f })
            {
                var size = boxy ? new Vector3(0.18f, 0.4f, 0.03f) : new Vector3(0.42f, 0.18f, 0.03f);
                float y = boxy ? s.Belt - 0.22f : archTop + 0.02f;
                Box("Piloto", root, new Vector3(side * (hw - (boxy ? 0.1f : 0.3f)), y, -hl - 0.015f), size, carTaillight, collider: false);
            }
            Box("Matricula", root, new Vector3(0f, archTop - 0.12f, -hl - 0.012f), new Vector3(0.5f, 0.14f, 0.02f), carPlate, collider: false);
            if (style == CarStyle.Sedan)
                Strut("Antena", root, new Vector3(hw - 0.25f, s.Deck, -hl + 0.5f), new Vector3(hw - 0.25f, s.Deck + 0.75f, -hl + 0.42f), 0.012f, carPlastic);
            if (style == CarStyle.Pickup)
            {
                // La caja abierta: el fondo oscuro un poco por debajo del borde y el portón trasero marcado.
                float bedFront = s.CabinRearBase - 0.08f, bedBack = -hl + 0.12f;
                Box("FondoCaja", root, new Vector3(0f, s.Deck + 0.005f, (bedFront + bedBack) / 2f), new Vector3(s.Width - 0.2f, 0.01f, bedFront - bedBack), carWell, collider: false);
                Box("Porton", root, new Vector3(0f, s.Deck - 0.25f, -hl - 0.008f), new Vector3(s.Width - 0.3f, 0.02f, 0.016f), carPlastic, collider: false);
            }
            if (style == CarStyle.Suv)
                foreach (float side in new[] { -1f, 1f })
                    Box("BarraTecho", root, new Vector3(side * (CabinHalfWidth(s.Roof) - 0.08f), s.Roof + 0.06f, (s.CabinFrontTop + s.CabinRearTop) / 2f),
                        new Vector3(0.05f, 0.06f, (s.CabinFrontTop - s.CabinRearTop) * 0.85f), carPlastic, collider: false);

            // Desgaste de invierno (solo aparcados): nieve, óxido, puerta en imprimación, ventana con plástico.
            if (weathered)
            {
                if (rng.NextDouble() < 0.35)
                {
                    Box("NieveTecho", root, new Vector3(0f, s.Roof + 0.04f, (s.CabinFrontTop + s.CabinRearTop) / 2f),
                        new Vector3(2f * CabinHalfWidth(s.Roof) - 0.1f, 0.08f, s.CabinFrontTop - s.CabinRearTop - 0.15f), carSnow, collider: false);
                    if (rng.NextDouble() < 0.5)
                        Slab(root, new Vector3(0f, s.Belt + 0.03f, s.CabinFrontBase - 0.1f), new Vector3(0f, s.HoodFront + 0.03f, hl - 0.4f), s.Width - 0.25f, 0.05f, carSnow);
                }
                if (rng.NextDouble() < 0.15)
                    for (int i = 0; i < 1 + rng.Next(3); i++)
                    {
                        float side = rng.Next(2) == 0 ? -1f : 1f, wz = rng.Next(2) == 0 ? wf : wr;
                        var at = new Vector3(side * (hw + 0.005f), Range(rng, clr + 0.12f, archTop - 0.1f), wz + (rng.Next(2) == 0 ? -1f : 1f) * (archHalf + Range(rng, 0.15f, 0.35f)));
                        var size = new Vector3(0.012f, Range(rng, 0.12f, 0.26f), Range(rng, 0.25f, 0.5f));
                        // En la puerta del conductor va pegado a ella (si no, quedaría flotando en el vano al abrirla).
                        var doorLeaf = side < 0f && opening.has && at.z > opening.zLow - 0.2f && at.z < opening.zf + 0.2f ? root.Find(DriverDoorName) : null;
                        if (doorLeaf) Box("Oxido", doorLeaf, new Vector3(-0.037f, at.y, at.z - doorLeaf.localPosition.z), size, carRust, collider: false);
                        else Box("Oxido", root, at, size, carRust, collider: false);
                    }
                if (seams.Count >= 2 && rng.NextDouble() < 0.1)
                {
                    float side = rng.Next(2) == 0 ? -1f : 1f, z0 = seams[0], z1 = seams[1];
                    // La del conductor va pegada a la puerta (gira con ella).
                    var door = side < 0f ? root.Find(DriverDoorName) : null;
                    if (door)
                        Box("PuertaImprimacion", door, new Vector3(-0.037f, (clr + s.Belt) / 2f, (z0 + z1) / 2f - z0),
                            new Vector3(0.01f, s.Belt - clr - 0.18f, z0 - z1 - 0.03f), carPrimer, collider: false);
                    else
                        Box("PuertaImprimacion", root, new Vector3(side * (hw + 0.006f), (clr + s.Belt) / 2f, (z0 + z1) / 2f),
                            new Vector3(0.01f, s.Belt - clr - 0.18f, z0 - z1 - 0.03f), carPrimer, collider: false);
                }
                if (rng.NextDouble() < 0.06)
                {
                    float side = rng.Next(2) == 0 ? -1f : 1f, y = (s.Belt + s.Roof) / 2f, pz = Mathf.Lerp(s.CabinRearBase, s.CabinFrontBase, 0.3f);
                    if (opening.has && pz > opening.zr - 0.3f) side = 1f; // la ventanilla del conductor va en su puerta
                    Box("PlasticoVentana", root, new Vector3(side * (CabinHalfWidth(y) + 0.015f), y, pz),
                        new Vector3(0.01f, (s.Roof - s.Belt) * 0.7f, 0.6f), carBagPlastic, collider: false);
                }
            }

            if (collider)
            {
                var lower = root.gameObject.AddComponent<BoxCollider>();
                lower.center = new Vector3(0f, (clr + s.Belt) / 2f, 0f);
                lower.size = new Vector3(s.Width, s.Belt - clr, s.Length);
                var cabin = root.gameObject.AddComponent<BoxCollider>();
                cabin.center = new Vector3(0f, (s.Belt + s.Roof) / 2f, (s.CabinFrontBase + s.CabinRearBase) / 2f);
                cabin.size = new Vector3(s.Width - 0.2f, s.Roof - s.Belt, s.CabinFrontBase - s.CabinRearBase);
            }
            return root;
        }

        const string DriverDoorName = "PuertaConductor";
        /// <summary>Grados que se abre la puerta del conductor.</summary>
        const float DriverDoorAngle = 68f;

        /// <summary>
        /// Puerta del conductor como pieza aparte (2026-12-03): un pivote en la bisagra (junta delantera, lado izquierdo)
        /// con la chapa (encima de la carrocería, 3 cm), la moldura, el tirador, la cerradura y la ventanilla (trapecio
        /// entre el montante y la junta de atrás). Detrás, pegado a la carrocería, el hueco oscuro con el lateral del
        /// asiento, que solo se ve con la puerta abierta. La mueve <see cref="CarDoor"/>.
        /// </summary>
        static void DriverDoor(Transform root, CarSpec s, Material paint, Material trim, float zf, float zr, float archTop, float archHalf, float wr,
            System.Func<float, float> cabinHalfWidth)
        {
            float hw = s.Width / 2f, clr = s.Clearance;
            var hinge = new GameObject(DriverDoorName).transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(-(hw + 0.004f), 0f, zf - 0.01f);
            float len = zf - zr - 0.02f;
            // Por detrás del paso de rueda trasero (cupé) la chapa empieza por encima del arco.
            float zLow = Mathf.Max(zr + 0.01f, wr + archHalf + 0.02f);
            float yb = clr + 0.08f;
            Box("ChapaPuerta", hinge, new Vector3(-0.018f, (yb + s.Belt) / 2f, (zLow - zf) / 2f), new Vector3(0.03f, s.Belt - yb, zf - zLow), paint, collider: false);
            if (zLow > zr + 0.02f)
                Box("ChapaPuerta", hinge, new Vector3(-0.018f, (archTop + 0.04f + s.Belt) / 2f, (zr + zLow) / 2f - zf), new Vector3(0.03f, s.Belt - archTop - 0.04f, zLow - zr), paint, collider: false);
            Box("MolduraPuerta", hinge, new Vector3(-0.036f, archTop + 0.06f, -len / 2f), new Vector3(0.012f, 0.05f, len - 0.04f), carPlastic, collider: false);
            Box("Tirador", hinge, new Vector3(-0.04f, s.Belt - 0.12f, zr + 0.2f - zf), new Vector3(0.02f, 0.04f, 0.2f), trim, collider: false);
            Box("Cerradura", hinge, new Vector3(-0.038f, s.Belt - 0.13f, zr + 0.36f - zf), new Vector3(0.014f, 0.03f, 0.03f), carChrome, collider: false);
            // Ventanilla: del borde de la cintura a casi el techo, entre el montante delantero y la junta de atrás.
            float y0 = s.Belt + 0.02f, y1 = s.Roof - 0.07f;
            float FrontAt(float y) => Mathf.Lerp(s.CabinFrontBase, s.CabinFrontTop, Mathf.InverseLerp(s.Belt, s.Roof, y)) - 0.05f;
            float RearAt(float y) => Mathf.Lerp(s.CabinRearBase, s.CabinRearTop, Mathf.InverseLerp(s.Belt, s.Roof, y)) + 0.05f;
            float f0 = Mathf.Min(zf - 0.03f, FrontAt(y0)), f1 = Mathf.Min(zf - 0.03f, FrontAt(y1));
            float r0 = Mathf.Max(zr + 0.03f, RearAt(y0)), r1 = Mathf.Max(zr + 0.03f, RearAt(y1));
            if (f0 > r0 + 0.1f && f1 > r1 + 0.05f)
            {
                // En el espacio del pivote: x es lo que el cristal está más dentro que la chapa.
                float x0 = -(cabinHalfWidth(y0) + 0.016f) + hw + 0.004f, x1 = -(cabinHalfWidth(y1) + 0.016f) + hw + 0.004f;
                var quad = new[]
                {
                    new Vector3(x0, y0, r0 - zf), new Vector3(x0, y0, f0 - zf), new Vector3(x1, y1, f1 - zf), new Vector3(x1, y1, r1 - zf),
                };
                // Una malla por modelo (las medidas dependen solo de él).
                string key = $"{s.Length}_{s.Width}_{s.Belt}_{s.Roof}_{zf}";
                if (!driverWindowMeshes.TryGetValue(key, out var mesh) || !mesh)
                {
                    mesh = new Mesh { name = "VentanillaConductor" };
                    mesh.SetVertices(new[] { quad[0], quad[1], quad[2], quad[3], quad[0], quad[1], quad[2], quad[3] });
                    mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 }, 0);
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    driverWindowMeshes[key] = mesh;
                }
                MeshPart("Ventanilla", hinge, mesh, carGlass);
                // Marco de la ventanilla arriba y detrás (pintura).
                Strut("MarcoVentanilla", hinge, new Vector3(x1, y1 + 0.02f, r1 - zf), new Vector3(x1, y1 + 0.02f, f1 - zf), 0.03f, paint);
                Strut("MarcoVentanilla", hinge, new Vector3(x0, y0, r0 - zf - 0.015f), new Vector3(x1, y1 + 0.02f, r1 - zf - 0.015f), 0.03f, paint);
            }
            // Detrás, el interior que se ve por el vano (la carrocería y el habitáculo tienen ahí un hueco): suelo, paneles
            // oscuros delante, detrás y al fondo, el asiento y el volante (el techo y los cristales por dentro son el
            // "HabitaculoDentro"). Tapado por la puerta cerrada.
            float inner = DoorInteriorDepth, dz = zf - zLow, xc = -hw + inner / 2f, zc = (zLow + zf) / 2f;
            Box("SueloInterior", root, new Vector3(xc, yb + 0.01f, zc), new Vector3(inner, 0.02f, dz), carWell, collider: false);
            Box("FondoInterior", root, new Vector3(-hw + inner + 0.01f, (yb + s.Belt) / 2f, zc), new Vector3(0.02f, s.Belt - yb, dz), carWell, collider: false);
            Box("PanelInterior", root, new Vector3(xc, (yb + s.Belt) / 2f, zf + 0.01f), new Vector3(inner, s.Belt - yb, 0.02f), carWell, collider: false);
            Box("PanelInterior", root, new Vector3(xc, (yb + s.Belt) / 2f, zLow - 0.01f), new Vector3(inner, s.Belt - yb, 0.02f), carWell, collider: false);
            // La carrocería es maciza: su cara de arriba (la cintura) se vería blanca por la ventanilla abierta. Encima, el
            // interior oscuro (asientos, consola y salpicadero) de lado a lado bajo los cristales.
            Box("InteriorCintura", root, new Vector3(0f, s.Belt + 0.012f, (s.CabinFrontBase + s.CabinRearBase) / 2f),
                new Vector3(2f * cabinHalfWidth(s.Belt) - 0.04f, 0.02f, s.CabinFrontBase - s.CabinRearBase - 0.06f), carSeat, collider: false);
            float seatZ = SeatZ(zf, zr), seatX = -(hw - 0.48f);
            Box("Asiento", root, new Vector3(seatX, clr + 0.22f, seatZ + 0.05f), new Vector3(0.5f, 0.12f, 0.52f), carSeat, collider: false);
            var back = Box("Respaldo", root, new Vector3(seatX, clr + 0.56f, seatZ - 0.25f), new Vector3(0.5f, 0.62f, 0.12f), carSeat, collider: false);
            back.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            var wheel = Primitive(PrimitiveType.Cylinder, "Volante", root, new Vector3(seatX, clr + 0.76f, seatZ + 0.5f), new Vector3(0.36f, 0.015f, 0.36f), carPlastic, keepCollider: false);
            wheel.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
            Box("Umbral", root, new Vector3(-(hw - 0.02f), yb + 0.01f, zc), new Vector3(0.06f, 0.03f, dz - 0.04f), carChrome, collider: false);
        }

        /// <summary>Hondo del interior que se ve por el vano de la puerta del conductor (desde la chapa hacia dentro).</summary>
        const float DoorInteriorDepth = 0.95f;

        /// <summary>
        /// El vano de la puerta del conductor del modelo: juntas delantera y trasera, dónde empieza la chapa por abajo
        /// (detrás del paso de rueda en el cupé) y la altura del umbral. <c>has</c> es falso si el modelo no tiene puerta aparte.
        /// </summary>
        static (bool has, float zf, float zr, float zLow, float yb) DriverDoorOpening(CarSpec s)
        {
            var seams = new List<float> { float.IsNaN(s.FrontSeam) ? s.Wheelbase / 2f - (s.WheelRadius + 0.1f) - 0.04f : s.FrontSeam };
            seams.AddRange(s.DoorSeams);
            if (seams.Count < 2) return (false, 0f, 0f, 0f, 0f);
            var (zf, zr) = DriverDoorSeams(s);
            float zLow = Mathf.Max(zr + 0.01f, -s.Wheelbase / 2f + s.WheelRadius + 0.1f + 0.02f);
            return (true, zf, zr, zLow, s.Clearance + 0.08f);
        }

        /// <summary>Dónde va la cadera del conductor a lo largo del coche: 1 m detrás de la junta delantera de la puerta.</summary>
        static float SeatZ(float zf, float zr) => Mathf.Clamp(zf - 1.0f, zr + 0.1f, zf - 0.4f);

        /// <summary>Juntas de la puerta del conductor (delante, detrás), como las calcula <see cref="CarModel"/>.</summary>
        static (float front, float rear) DriverDoorSeams(CarSpec s)
        {
            float archHalf = s.WheelRadius + 0.1f, wf = s.Wheelbase / 2f;
            var seams = new List<float> { float.IsNaN(s.FrontSeam) ? wf - archHalf - 0.04f : s.FrontSeam };
            seams.AddRange(s.DoorSeams);
            seams.Sort((a, b) => b.CompareTo(a));
            return seams.Count >= 2 ? (seams[0], seams[1]) : (seams[0], seams[0] - 1.1f);
        }

        static Material PickRim(CarStyle style, System.Random rng)
        {
            double chrome = style == CarStyle.Van ? 0.15 : 0.45; // llantas grandes cromadas, muy de la época
            double roll = rng.NextDouble();
            return roll < chrome ? carChrome : roll < chrome + 0.3 ? carRimGrey : carPlastic;
        }

        /// <summary>
        /// Rueda: neumático, llanta con borde y fondo oscuro, 5 radios y buje. El eje de giro es el X del pivote
        /// (lo que pide VehicleController); <paramref name="side"/> dice hacia qué lado queda la cara exterior.
        /// </summary>
        static Transform CarWheel(Transform parent, string name, Vector3 position, float radius, float side, Material rim)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            var axis = Quaternion.Euler(0f, 0f, 90f);
            Primitive(PrimitiveType.Cylinder, "Neumatico", pivot, Vector3.zero, new Vector3(radius * 2f, 0.12f, radius * 2f), carTire, keepCollider: false).transform.localRotation = axis;
            Primitive(PrimitiveType.Cylinder, "Llanta", pivot, new Vector3(side * 0.105f, 0f, 0f), new Vector3(radius * 1.3f, 0.025f, radius * 1.3f), rim, keepCollider: false).transform.localRotation = axis;
            Primitive(PrimitiveType.Cylinder, "FondoLlanta", pivot, new Vector3(side * 0.12f, 0f, 0f), new Vector3(radius * 1.05f, 0.02f, radius * 1.05f), carWell, keepCollider: false).transform.localRotation = axis;
            for (int k = 0; k < 5; k++)
            {
                float a = k * 72f * Mathf.Deg2Rad;
                var spoke = Box("Radio", pivot, new Vector3(side * 0.135f, Mathf.Sin(a) * radius * 0.33f, Mathf.Cos(a) * radius * 0.33f),
                    new Vector3(0.015f, 0.07f, radius * 0.6f), rim, collider: false);
                spoke.transform.localRotation = Quaternion.Euler(-k * 72f, 0f, 0f);
            }
            Primitive(PrimitiveType.Cylinder, "Buje", pivot, new Vector3(side * 0.14f, 0f, 0f), new Vector3(radius * 0.4f, 0.02f, radius * 0.4f), rim, keepCollider: false).transform.localRotation = axis;
            return pivot;
        }

        /// <summary>Mallas de un modelo: la carrocería (perfil de capó y maletero) y el habitáculo (cristales + techo).</summary>
        static (Mesh body, Mesh cabin, Mesh cabinInside) BuildCarMeshes(CarStyle style, CarSpec s, float archTop, System.Func<float, float> cabinHalfWidth,
            (bool has, float zf, float zr, float zLow, float yb) door)
        {
            float hl = s.Length / 2f, hw = s.Width / 2f;
            var body = new List<Vector2> { new(-hl, archTop) };
            if (s.CabinRearBase > -hl + 0.4f)
            {
                // Maletero: de la trasera sube a la tapa y luego a la base de la luna trasera.
                body.Add(new Vector2(-hl, s.Deck - 0.08f));
                body.Add(new Vector2(-hl + 0.25f, s.Deck));
                body.Add(new Vector2(s.CabinRearBase, s.Belt));
            }
            else body.Add(new Vector2(-hl, s.Belt)); // portón: trasera recta
            body.Add(new Vector2(s.CabinFrontBase, s.Belt));
            body.Add(new Vector2(hl - 0.3f, s.HoodFront));
            body.Add(new Vector2(hl, s.HoodFront - 0.06f));
            body.Add(new Vector2(hl, archTop));
            // Hueco en el lateral izquierdo: en la carrocería, el vano de la chapa de la puerta; en el habitáculo, el de la ventanilla.
            Vector4? bodyHole = door.has ? new Vector4(door.zLow, door.zf, door.yb, s.Belt) : null;
            Vector4? cabinHole = door.has ? new Vector4(door.zr + 0.02f, door.zf - 0.02f, s.Belt - 1f, s.Roof + 1f) : null;
            var bodyMesh = ProfileMesh($"Carroceria_{style}", body, _ => hw, new int[body.Count], 0, 1, bodyHole);

            // Habitáculo: luna trasera, techo, parabrisas y base (oculta). Submalla 0 = cristal, 1 = pintura.
            var cabin = new List<Vector2>
            {
                new(s.CabinRearBase, s.Belt), new(s.CabinRearTop, s.Roof), new(s.CabinFrontTop, s.Roof), new(s.CabinFrontBase, s.Belt),
            };
            var cabinMesh = ProfileMesh($"Habitaculo_{style}", cabin, cabinHalfWidth, new[] { 0, 1, 0, 1 }, 0, 2, cabinHole);
            // La misma forma con las caras hacia dentro: los cristales vistos desde el interior y el techo tapizado.
            var insideMesh = door.has ? ProfileMesh($"HabitaculoDentro_{style}", cabin, cabinHalfWidth, new[] { 0, 1, 0, 1 }, 0, 2, cabinHole, inward: true) : null;
            return (bodyMesh, cabinMesh, insideMesh);
        }

        /// <summary>
        /// Extruye un perfil lateral convexo (z, y) a lo ancho: el semiancho en cada punto lo da <paramref name="halfWidth"/>(y).
        /// Cada tramo del perfil es una banda con su submalla; los dos laterales usan <paramref name="capSub"/>.
        /// Vértices sin compartir (sombreado plano, aire PS2) y caras orientadas hacia fuera desde el centro (con
        /// <paramref name="inward"/>, hacia dentro: la misma forma vista desde el interior).
        /// </summary>
        static Mesh ProfileMesh(string name, List<Vector2> profile, System.Func<float, float> halfWidth, int[] bandSub, int capSub, int subCount,
            Vector4? leftHole = null, bool inward = false)
        {
            var vertices = new List<Vector3>();
            var subs = new List<int>[subCount];
            for (int k = 0; k < subCount; k++) subs[k] = new List<int>();
            var c = Vector2.zero;
            foreach (var p in profile) c += p;
            c /= profile.Count;
            var center = new Vector3(0f, c.y, c.x);

            void Tri(int sub, Vector3 a, Vector3 b, Vector3 d)
            {
                var normal = Vector3.Cross(b - a, d - a);
                if (normal.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(normal, (a + b + d) / 3f - center) < 0f != inward) (b, d) = (d, b);
                int i = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(d);
                subs[sub].Add(i);
                subs[sub].Add(i + 1);
                subs[sub].Add(i + 2);
            }
            Vector3 At(Vector2 p, float side) => new(side * halfWidth(p.y), p.y, p.x);

            int n = profile.Count;
            for (int i = 0; i < n; i++)
            {
                var a = profile[i];
                var b = profile[(i + 1) % n];
                if ((a - b).sqrMagnitude < 1e-6f) continue;
                Tri(bandSub[i], At(a, -1f), At(a, 1f), At(b, 1f));
                Tri(bandSub[i], At(a, -1f), At(b, 1f), At(b, -1f));
            }
            foreach (float side in new[] { -1f, 1f })
            {
                if (side < 0f && leftHole is Vector4 h)
                {
                    // El lateral con un hueco rectangular (z de h.x a h.y, altura de h.z a h.w): el perfil es convexo, así
                    // que se parte en cuatro trozos convexos (delante, detrás, debajo y encima del hueco) y se abanica cada uno.
                    var pieces = new[]
                    {
                        ClipHalf(profile, 0, h.y, true),
                        ClipHalf(profile, 0, h.x, false),
                        ClipHalf(ClipHalf(ClipHalf(profile, 0, h.x, true), 0, h.y, false), 1, h.z, false),
                        ClipHalf(ClipHalf(ClipHalf(profile, 0, h.x, true), 0, h.y, false), 1, h.w, true),
                    };
                    foreach (var piece in pieces)
                        for (int i = 1; i + 1 < piece.Count; i++)
                            Tri(capSub, At(piece[0], side), At(piece[i], side), At(piece[i + 1], side));
                    continue;
                }
                var cap = new Vector3(side * halfWidth(c.y), c.y, c.x);
                for (int i = 0; i < n; i++)
                    Tri(capSub, cap, At(profile[i], side), At(profile[(i + 1) % n], side));
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = subCount;
            for (int k = 0; k < subCount; k++) mesh.SetTriangles(subs[k], k);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Recorta un polígono convexo (z, y) por un semiplano (Sutherland–Hodgman): se queda con lo que tiene la coordenada
        /// <paramref name="axis"/> (0 = z, 1 = y) por encima (<paramref name="keepAbove"/>) o por debajo de <paramref name="value"/>.
        /// </summary>
        static List<Vector2> ClipHalf(List<Vector2> poly, int axis, float value, bool keepAbove)
        {
            var result = new List<Vector2>();
            int n = poly.Count;
            bool Inside(Vector2 p) => keepAbove ? p[axis] >= value : p[axis] <= value;
            for (int i = 0; i < n; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % n];
                bool ina = Inside(a), inb = Inside(b);
                if (ina) result.Add(a);
                if (ina != inb)
                {
                    float t = (value - a[axis]) / (b[axis] - a[axis]);
                    result.Add(Vector2.Lerp(a, b, t));
                }
            }
            return result;
        }

        static GameObject MeshPart(string name, Transform parent, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go;
        }
    }
}
