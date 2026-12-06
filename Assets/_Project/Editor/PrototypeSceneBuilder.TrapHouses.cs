using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Trap houses, pisos trap, trasteros y perista (petición del usuario, 2026-12-01). Diseño en
    /// <c>Editor/Docs/trap-houses.md</c>; la lógica de juego en <c>Scripts/TrapHouses/</c>, <c>Loot/</c> y <c>Economy/</c>.
    /// <list type="bullet">
    /// <item><b>Casas trap</b>: algunas casas tapiadas de territorio rival (<see cref="TrapHouseHere"/>) se dejan huecas, con
    /// dos plantas, escalera (rampa invisible para el jugador y la malla), gente en sus puestos, sitios que registrar y, a
    /// partir de dificultad 2, la puerta atrancada que hay que patear. Tres decorados: punto de venta, cocina y okupas.</item>
    /// <item><b>Pisos trap</b>: el portal de algunos bloques de 3 pisos lleva (fundido) a un pasillo lejos del mapa con
    /// varias puertas; la del piso trap se revienta a patadas y dentro hay salón, cocina, dormitorio y baño. Dos plantas
    /// distintas (una es la otra en espejo con otro reparto).</item>
    /// <item><b>Trasteros</b>: puerta en el vestíbulo de T2 con el almacén del jugador (<see cref="Warehouse"/>).</item>
    /// <item><b>Perista</b>: en la entrada del desguace (<see cref="BuyerCounter"/>).</item>
    /// </list>
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // Anchos pensados para la malla (radio 0.5 y celdas de 0.2 m: recorta 0.6 m por cada lado). Con 1.3 m no pasaba
        // nadie y con 1.5 m dependía de cómo cayera la rejilla en cada casa; con 1.7–1.8 m pasa siempre.
        const float TrapDoorW = 1.7f;
        const float TrapStairW = 1.8f, TrapStairRun = 3.6f;
        const float TrapPassW = 1.8f; // paso del tabique de arriba
        const float TrapLintel = 2.4f; // altura libre de los pasos interiores (el agente de la malla mide 2 m; con 2.1 no pasaba)
        const int MaxTrapHouses = 9, MaxTrapHousesPerGang = 3, MaxTrapFlats = 3;
        static readonly Vector3 FarInteriorsOrigin = new(0f, 0f, -1100f); // al sur del mundo (z −500), tapado por la niebla y más allá de las siluetas lejanas (z −800…−610: en −800 una atravesaba el primer piso)

        static readonly string[] TrapHouseNames =
        {
            "El Horno", "La Cueva", "El Búnker", "La Ratonera", "Casa del Perro", "La Nevera", "El Garito", "El Agujero", "La Fábrica",
        };
        static readonly string[] TrapFlatNames = { "Piso 3B", "Piso 2A", "Piso 3D" };

        static int trapHouseCount, trapFlatCount;
        static readonly Dictionary<Faction, int> trapHousesPerGang = new();
        static readonly HashSet<Faction> trapFlatGangs = new();
        static Transform farInteriors;

        sealed class TrapSpec
        {
            public string Id, Name;
            public Faction Faction;
            public int Tier, Variant, Seed;
        }

        static void ResetTrapHouses()
        {
            trapHouseCount = trapFlatCount = 0;
            trapHousesPerGang.Clear();
            trapFlatGangs.Clear();
            farInteriors = null;
        }

        static int PositionHash(Vector3 p, int salt) => Mathf.RoundToInt(p.x * 3.7f) * 7919 + Mathf.RoundToInt(p.z * 2.3f) * 104729 + salt;

        /// <summary>
        /// ¿Es trap house esta casa tapiada? Solo en territorio de un grupo enemigo del jugador, con sitio para la escalera,
        /// por posición (sin tocar el azar del barrio) y con tope por grupo y en total.
        /// </summary>
        static TrapSpec TrapHouseHere(Transform row, float cx, float s, float w, float hd)
        {
            if (trapHouseCount >= MaxTrapHouses || w < 6.4f || hd < 8.2f) return null; // escalera de 3.6 m y rellano de 1.8 m
            var p = row.TransformPoint(new Vector3(cx, 0f, s + hd / 2f));
            var gang = FactionCatalog.TerritoryAt(p);
            if (gang == Faction.None || !FactionCatalog.Hostile(gang, FactionCatalog.PlayerFaction)) return null;
            trapHousesPerGang.TryGetValue(gang, out int n);
            if (n >= MaxTrapHousesPerGang) return null;
            var r = new System.Random(PositionHash(p, 61));
            if (r.NextDouble() > 0.7) return null;
            trapHousesPerGang[gang] = n + 1;
            var spec = new TrapSpec
            {
                Id = $"casa_{Mathf.RoundToInt(p.x)}_{Mathf.RoundToInt(p.z)}",
                Name = TrapHouseNames[trapHouseCount % TrapHouseNames.Length],
                Faction = gang,
                Tier = 1 + trapHouseCount % 3, // 1, 2, 3, 1… así hay de todas
                Variant = r.Next(3),
                Seed = PositionHash(p, 97),
            };
            trapHouseCount++;
            return spec;
        }

        static TrapSpec TrapApartmentHere(Transform row, float portalX, float s)
        {
            if (trapFlatCount >= MaxTrapFlats) return null;
            var p = row.TransformPoint(new Vector3(portalX, 0f, s));
            var gang = FactionCatalog.TerritoryAt(p);
            if (gang == Faction.None || !FactionCatalog.Hostile(gang, FactionCatalog.PlayerFaction) || trapFlatGangs.Contains(gang)) return null;
            var r = new System.Random(PositionHash(p, 131));
            if (r.NextDouble() > 0.6) return null;
            trapFlatGangs.Add(gang);
            var spec = new TrapSpec
            {
                Id = $"piso_{Mathf.RoundToInt(p.x)}_{Mathf.RoundToInt(p.z)}",
                Name = TrapFlatNames[trapFlatCount % TrapFlatNames.Length],
                Faction = gang,
                Tier = 2 + trapFlatCount % 2,
                Variant = trapFlatCount % 2,
                Seed = PositionHash(p, 211),
            };
            trapFlatCount++;
            return spec;
        }

        // ---------- Materiales ----------

        static Material TrapMat(string name, Color c) => Mat(name, c);

        sealed class TrapMats
        {
            public Material Plaster, Dirty, Floor, Ceiling, Wood, DarkWood, Mattress, Sheet, Couch, Black, Screen, Steel, White, Cardboard,
                Blanket, Hole, RedCup, Bottle, Bag, Cash, Powder, Bulb, Pizza, Heater, Carpet, DoorFlat, Tile, Plastic, Green;
        }

        static TrapMats trapMats;

        static TrapMats PrepareTrapMats()
        {
            if (trapMats != null && trapMats.Plaster) return trapMats;
            trapMats = new TrapMats
            {
                Plaster = TrapMat("ParedTrap", new Color(0.62f, 0.6f, 0.52f)),
                Dirty = TrapMat("ParedTrapSucia", new Color(0.45f, 0.43f, 0.37f)),
                Floor = TexturedMat("SueloTrap", ProceduralTextures.FloorTiles("SueloTrap", new Color(0.36f, 0.33f, 0.28f), new Color(0.3f, 0.28f, 0.24f), 909)),
                Ceiling = TrapMat("TechoTrap", new Color(0.55f, 0.54f, 0.5f)),
                Wood = TrapMat("MaderaTrap", new Color(0.42f, 0.32f, 0.22f)),
                DarkWood = Mat("MaderaOscura", new Color(0.25f, 0.16f, 0.1f)),
                Mattress = TrapMat("ColchonManchado", new Color(0.68f, 0.64f, 0.52f)),
                Sheet = TrapMat("SabanaGris", new Color(0.4f, 0.42f, 0.45f)),
                Couch = TrapMat("SofaRoto", new Color(0.28f, 0.22f, 0.18f)),
                Black = Mat("NegroAparatos", new Color(0.04f, 0.04f, 0.045f)),
                Screen = EmissiveMat("PantallaTele", new Color(0.35f, 0.5f, 0.7f), 1.2f),
                Steel = Mat("AceroOscuro", new Color(0.32f, 0.33f, 0.35f)),
                White = Mat("NeveraBlanca", new Color(0.9f, 0.9f, 0.88f)),
                Cardboard = LoadMat("Carton") ?? TrapMat("Carton", new Color(0.55f, 0.42f, 0.27f)),
                Blanket = TrapMat("MantaVentana", new Color(0.2f, 0.16f, 0.24f)),
                Hole = TrapMat("AgujeroPared", new Color(0.12f, 0.1f, 0.08f)),
                RedCup = Mat("VasoRojoPiso", new Color(0.75f, 0.08f, 0.08f)),
                Bottle = LoadMat("BasuraBotella") ?? TrapMat("BasuraBotella", new Color(0.2f, 0.35f, 0.15f)),
                Bag = TrapMat("BolsitaTrap", new Color(0.85f, 0.88f, 0.9f)),
                Cash = TrapMat("BilletesTrap", new Color(0.42f, 0.55f, 0.36f)),
                Powder = TrapMat("CajaBlancaTrap", new Color(0.92f, 0.9f, 0.84f)),
                Bulb = EmissiveMat("BombillaTrap", new Color(1f, 0.78f, 0.45f), 2.2f),
                Pizza = Mat("CajaPizza", new Color(0.78f, 0.66f, 0.45f)),
                Heater = EmissiveMat("EstufaTrap", new Color(1f, 0.35f, 0.08f), 2.5f),
                Carpet = TrapMat("MoquetaPasillo", new Color(0.3f, 0.12f, 0.12f)),
                DoorFlat = TrapMat("PuertaPiso", new Color(0.36f, 0.24f, 0.16f)),
                Tile = TexturedMat("AzulejoBanoTrap", ProceduralTextures.FloorTiles("AzulejoBanoTrap", new Color(0.75f, 0.78f, 0.76f), new Color(0.62f, 0.66f, 0.64f), 913)),
                Plastic = Mat("SillaPlastico", new Color(0.82f, 0.8f, 0.74f)),
                Green = TrapMat("BasculaVerde", new Color(0.2f, 0.75f, 0.35f)),
            };
            return trapMats;
        }

        // ---------- Piezas comunes ----------

        static Transform Node(Transform parent, string name, Vector3 local, float yaw = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        /// <summary>Un sitio que se registra (<see cref="LootContainer"/>): el objeto en el suelo de su planta y el punto donde van las manos.</summary>
        static void LootAt(Transform parent, TrapHouse house, List<LootContainer> list, string name, Vector3 floor, Vector3 hands, LootSpot kind, int tier, float radius = 1.35f)
        {
            var go = Node(parent, "Registrar_" + name, floor);
            var point = Node(go, "Manos", hands - floor);
            var c = go.gameObject.AddComponent<LootContainer>();
            c.Configure(kind, tier, radius, point, house);
            list.Add(c);
        }

        /// <summary>
        /// Puerta con bisagras (2026-12-03): un pivote en el canto de las bisagras (<c>Bisagras</c>, a un lado del vano según
        /// <paramref name="hingeSide"/>: −1 izquierda, +1 derecha, en el espacio de <paramref name="parent"/>) con la hoja
        /// (<c>Hoja</c>: la tabla con collider y lo que lleve pegado como hijos) y tres pernios a la vista. Abre girando
        /// el pivote (<see cref="HingedDoor"/>, <see cref="BreachDoor"/>), nunca desplazándose. No entra en el horneado de
        /// la malla (<see cref="NavMeshModifier"/>); con <paramref name="obstacle"/>, la corta mientras está cerrada
        /// (<see cref="NavMeshObstacle"/>: las que se patean). <paramref name="localBase"/> es el centro de la hoja a ras de
        /// suelo. Devuelve el pivote; la hoja sale en <paramref name="leaf"/>.
        /// </summary>
        static Transform HingedLeaf(Transform parent, Vector3 localBase, float width, float height, float thickness, Material material,
            float hingeSide, bool obstacle, out Transform leaf)
        {
            var hinge = Node(parent, "Bisagras", localBase + new Vector3(hingeSide * width / 2f, 0f, 0f));
            leaf = Node(hinge, "Hoja", new Vector3(-hingeSide * width / 2f, 0f, 0f));
            Box("Tabla", leaf, new Vector3(0f, height / 2f, 0f), new Vector3(width, height, thickness), material);
            var steel = PrepareTrapMats().Steel;
            foreach (float y in new[] { 0.25f, height / 2f, height - 0.25f })
                Box("Pernio", hinge, new Vector3(0f, y, 0f), new Vector3(0.03f, 0.1f, thickness + 0.02f), steel, collider: false);
            if (obstacle)
            {
                var block = leaf.gameObject.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box;
                block.center = new Vector3(0f, height / 2f, 0f);
                block.size = new Vector3(width, height, Mathf.Max(0.2f, thickness));
                block.carving = true;
            }
            hinge.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            return hinge;
        }

        /// <summary>Grados para que una hoja con la bisagra en <paramref name="hingeSide"/> abra hacia +Z local (dentro).</summary>
        static float InwardSwing(float hingeSide, float degrees) => DoorMath.SignedOpenAngle(new Vector3(-hingeSide, 0f, 0f), Vector3.forward, degrees);

        /// <summary>Puesto de un ocupante: sitio que la población no usa (<see cref="NpcSpot"/> sin civiles ni grupos).</summary>
        static void PostAt(Transform parent, List<NpcSpot> posts, List<OccupantRole> roles, OccupantRole role, Vector3 at, float yaw, NpcActivity activity)
        {
            posts.Add(Spot(parent, "Puesto_" + role, at, yaw, activity, 1, 0.3f, civilians: false, gang: false));
            roles.Add(role);
        }

        static void PointLight(Transform parent, Vector3 at, Color color, float range, float intensity)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        /// <summary>Bombilla desnuda colgando del techo, con su luz.</summary>
        static void BareBulb(Transform parent, TrapMats m, Vector3 ceilingPoint, float intensity, Color color)
        {
            Strut("Cable", parent, ceilingPoint, ceilingPoint + Vector3.down * 0.35f, 0.012f, m.Black);
            Primitive(PrimitiveType.Sphere, "Bombilla", parent, ceilingPoint + Vector3.down * 0.42f, Vector3.one * 0.1f, m.Bulb, keepCollider: false);
            PointLight(parent, ceilingPoint + Vector3.down * 1.0f, color, 6.5f, intensity); // bajo: si no, quema el techo
        }

        /// <summary>Colchón en el suelo con sábana arrugada (y a veces una almohada).</summary>
        static void FloorMattress(Transform parent, TrapMats m, Vector3 floor, float yaw, System.Random rng)
        {
            var t = Node(parent, "Colchon", floor, yaw);
            Box("Colchon", t, new Vector3(0f, 0.1f, 0f), new Vector3(0.95f, 0.2f, 1.95f), m.Mattress, collider: false);
            Box("Sabana", t, new Vector3(Range(rng, -0.1f, 0.1f), 0.215f, Range(rng, -0.3f, 0.3f)), new Vector3(0.85f, 0.04f, 1.1f), m.Sheet, collider: false)
                .transform.localRotation = Quaternion.Euler(0f, Range(rng, -15f, 15f), 0f);
            if (rng.NextDouble() < 0.7)
                Box("Almohada", t, new Vector3(0f, 0.25f, 0.75f), new Vector3(0.55f, 0.1f, 0.32f), m.Sheet, collider: false);
        }

        /// <summary>Manta clavada sobre una ventana (por dentro) o tablón: aquí no entra la luz.</summary>
        static void WindowBlanket(Transform parent, TrapMats m, Vector3 wallPoint, Vector3 normal, float width, float height, System.Random rng)
        {
            var go = Box("MantaVentana", parent, wallPoint + normal * 0.015f, Vector3.one, rng.NextDouble() < 0.5 ? m.Blanket : m.Sheet, collider: false);
            go.transform.localRotation = Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, Range(rng, -3f, 3f));
            go.transform.localScale = new Vector3(width, height, 0.02f);
        }

        /// <summary>Agujero en el pladur (mancha oscura irregular).</summary>
        static void WallHole(Transform parent, TrapMats m, Vector3 wallPoint, Vector3 normal, float size, System.Random rng)
        {
            var go = Box("AgujeroPared", parent, wallPoint + normal * 0.012f, Vector3.one, m.Hole, collider: false);
            // Poco girado: a 45° parecía un rombo negro flotando delante de la pared.
            go.transform.localRotation = Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, Range(rng, -12f, 12f));
            go.transform.localScale = new Vector3(size, size * Range(rng, 0.6f, 1f), 0.01f);
        }

        /// <summary>Mesa plegable de contar: báscula, bolsitas, fajos y una calculadora.</summary>
        static void CountingTable(Transform parent, TrapMats m, Vector3 floor, float yaw, bool cash, System.Random rng)
        {
            var t = Node(parent, "MesaContar", floor, yaw);
            Box("Tablero", t, new Vector3(0f, 0.72f, 0f), new Vector3(1.2f, 0.04f, 0.65f), m.Plastic);
            foreach (float sx in new[] { -0.52f, 0.52f })
                Box("Patas", t, new Vector3(sx, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.55f), m.Steel, collider: false);
            Box("Bascula", t, new Vector3(-0.35f, 0.76f, 0.05f), new Vector3(0.18f, 0.04f, 0.22f), m.Black, collider: false);
            Box("PantallaBascula", t, new Vector3(-0.35f, 0.785f, -0.04f), new Vector3(0.1f, 0.01f, 0.04f), m.Green, collider: false);
            for (int i = 0; i < 7; i++)
                Box("Bolsita", t, new Vector3(Range(rng, -0.1f, 0.3f), 0.75f, Range(rng, -0.2f, 0.2f)), new Vector3(0.06f, 0.015f, 0.08f), m.Bag, collider: false)
                    .transform.localRotation = Quaternion.Euler(0f, Range(rng, 0f, 90f), 0f);
            if (cash)
                for (int i = 0; i < 4; i++)
                    Box("Fajo", t, new Vector3(0.42f, 0.755f + i * 0.025f, Range(rng, -0.15f, 0.15f)), new Vector3(0.16f, 0.025f, 0.07f), m.Cash, collider: false)
                        .transform.localRotation = Quaternion.Euler(0f, Range(rng, -10f, 10f), 0f);
            Primitive(PrimitiveType.Cylinder, "Vaso", t, new Vector3(0.5f, 0.8f, 0.22f), new Vector3(0.08f, 0.06f, 0.08f), m.RedCup, keepCollider: false);
        }

        /// <summary>Tele vieja en una caja de leche o un mueble bajo, con la consola y los mandos.</summary>
        static void TvCorner(Transform parent, TrapMats m, Vector3 floor, float yaw)
        {
            var t = Node(parent, "Tele", floor, yaw);
            Box("Mueble", t, new Vector3(0f, 0.22f, 0f), new Vector3(1.1f, 0.44f, 0.42f), m.DarkWood);
            Box("Tele", t, new Vector3(0f, 0.78f, -0.02f), new Vector3(1.0f, 0.62f, 0.12f), m.Black, collider: false);
            Box("Pantalla", t, new Vector3(0f, 0.78f, 0.045f), new Vector3(0.9f, 0.52f, 0.01f), m.Screen, collider: false);
            Box("Consola", t, new Vector3(0.3f, 0.47f, 0.05f), new Vector3(0.3f, 0.06f, 0.24f), m.Black, collider: false);
            Box("Mando", t, new Vector3(-0.3f, 0.455f, 0.12f), new Vector3(0.14f, 0.03f, 0.09f), m.Black, collider: false);
        }

        /// <summary>Sofá viejo de tres plazas (con un cojín de menos); mira a +Z local.</summary>
        static void OldCouch(Transform parent, TrapMats m, Vector3 floor, float yaw, float length)
        {
            var t = Node(parent, "Sofa", floor, yaw);
            Box("Asiento", t, new Vector3(0f, 0.22f, 0f), new Vector3(length, 0.42f, 0.85f), m.Couch, collider: false);
            Box("Respaldo", t, new Vector3(0f, 0.45f, -0.35f), new Vector3(length, 0.88f, 0.2f), m.Couch);
            foreach (float e in new[] { -1f, 1f })
                Box("Brazo", t, new Vector3(e * (length / 2f - 0.1f), 0.32f, 0f), new Vector3(0.2f, 0.62f, 0.85f), m.Couch, collider: false);
            Box("Cojin", t, new Vector3(-length / 4f, 0.46f, 0.05f), new Vector3(length / 2f - 0.15f, 0.1f, 0.65f), m.Couch, collider: false);
            Box("Manta", t, new Vector3(length / 4f, 0.45f, 0.1f), new Vector3(0.6f, 0.04f, 0.5f), m.Blanket, collider: false)
                .transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
        }

        /// <summary>Caja fuerte en el suelo (el jefe duerme al lado).</summary>
        static void FloorSafe(Transform parent, TrapMats m, Vector3 floor, float yaw)
        {
            var t = Node(parent, "CajaFuerte", floor, yaw);
            Box("Caja", t, new Vector3(0f, 0.35f, 0f), new Vector3(0.6f, 0.7f, 0.6f), m.Steel);
            Box("Puerta", t, new Vector3(0f, 0.36f, 0.305f), new Vector3(0.5f, 0.58f, 0.02f), m.Black, collider: false);
            Primitive(PrimitiveType.Cylinder, "Dial", t, new Vector3(0.08f, 0.42f, 0.32f), new Vector3(0.12f, 0.015f, 0.12f), m.White, keepCollider: false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        /// <summary>Bolsas de basura, cajas de pizza, botellas y vasos rojos por el suelo.</summary>
        static void TrapLitter(Transform parent, TrapMats m, System.Random rng, float x0, float x1, float z0, float z1, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(Range(rng, x0, x1), y, Range(rng, z0, z1));
                switch (rng.Next(4))
                {
                    case 0:
                        Box("CajaPizza", parent, p + Vector3.up * 0.02f, new Vector3(0.4f, 0.04f, 0.4f), m.Pizza, collider: false)
                            .transform.localRotation = Quaternion.Euler(0f, Range(rng, 0f, 90f), 0f);
                        break;
                    case 1:
                        Primitive(PrimitiveType.Cylinder, "Botella", parent, p + Vector3.up * 0.04f, new Vector3(0.07f, 0.13f, 0.07f), m.Bottle, keepCollider: false)
                            .transform.localRotation = Quaternion.Euler(90f, Range(rng, 0f, 180f), 0f);
                        break;
                    case 2:
                        Primitive(PrimitiveType.Cylinder, "Vaso", parent, p + Vector3.up * 0.04f, new Vector3(0.08f, 0.06f, 0.08f), m.RedCup, keepCollider: false)
                            .transform.localRotation = Quaternion.Euler(90f, Range(rng, 0f, 180f), 0f);
                        break;
                    default:
                        Box("Papel", parent, p + Vector3.up * 0.005f, new Vector3(0.22f, 0.01f, 0.3f), m.Powder, collider: false)
                            .transform.localRotation = Quaternion.Euler(0f, Range(rng, 0f, 180f), 0f);
                        break;
                }
            }
        }

        /// <summary>Cocina de trap: ollas en los fuegos, microondas, cajas blancas sin marca, báscula y bolsitas.</summary>
        static void TrapKitchenTop(Transform parent, TrapMats m, Vector3 counterTop, Vector3 along, int pots, System.Random rng)
        {
            for (int i = 0; i < pots; i++)
                Primitive(PrimitiveType.Cylinder, "Olla", parent, counterTop + along * (-0.5f + i * 0.35f) + Vector3.up * 0.09f, new Vector3(0.26f, 0.09f, 0.26f), m.Steel, keepCollider: false);
            var mw = Box("Microondas", parent, counterTop + along * 0.55f + Vector3.up * 0.15f, new Vector3(0.5f, 0.3f, 0.36f), m.Black, collider: false);
            mw.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, along));
            for (int i = 0; i < 3; i++)
                Box("CajaBlanca", parent, counterTop + along * (1.0f + i * 0.16f) + Vector3.up * 0.09f, new Vector3(0.12f, 0.18f, 0.08f), m.Powder, collider: false)
                    .transform.localRotation = Quaternion.Euler(0f, Range(rng, -20f, 20f), 0f);
            Box("Bascula", parent, counterTop + along * 1.6f + Vector3.up * 0.02f, new Vector3(0.18f, 0.04f, 0.22f), m.Black, collider: false);
        }

        // ---------- Casa trap (dos plantas) ----------

        /// <summary>
        /// Interior de una casa trap. La casa está en <paramref name="root"/> (coordenadas de su fila): fachada en z = s,
        /// fondo en z = s + hd. Planta baja: el que vende junto a la puerta, el guardia, el sofá con la tele, la cocina
        /// al fondo y la escalera pegada a la pared del lado contrario a la puerta. Arriba: delante, el cuarto del jefe con
        /// la caja fuerte; detrás, colchones en el suelo y el que duerme.
        /// </summary>
        static void TrapHouseInterior(Transform root, TrapSpec spec, float cx, float w, float s, float hd, float h, float doorX, float landing,
            float doorW, float doorH, float frameW, float frameTop)
        {
            var m = PrepareTrapMats();
            var g = Node(root, "TrapInterior", Vector3.zero);
            var rng = new System.Random(spec.Seed);
            var posts = new List<NpcSpot>();
            var roles = new List<OccupantRole>();
            var loot = new List<LootContainer>();
            int tier = spec.Tier, v = spec.Variant;
            var house = root.gameObject.AddComponent<TrapHouse>();

            OpenDoorFrame(root, doorX, landing, s, doorW, doorH, frameW, frameTop);

            // ---- Caja: paredes con collider hasta arriba, suelo, forjado con el hueco de la escalera y techo ----
            const float t = 0.2f;
            float up = ProceduralTextures.FacadeFloor;            // suelo de arriba (3 m)
            float wallTop = Mathf.Min(h, 2f * ProceduralTextures.FacadeFloor);
            float topCeil = wallTop - 0.2f;
            float hw = w / 2f;
            float ix0 = cx - hw + 0.02f + t, ix1 = cx + hw - 0.02f - t, iz0 = s + 0.02f + t, iz1 = s + hd - 0.02f - t;
            // Cada casa con su pared y su suelo (que no parezcan la misma): pintura vieja de cuatro colores y suelo de
            // baldosa, moqueta manchada o tarima.
            var (wall, floorMat) = TrapRoomMats(m, rng.Next(4), rng.Next(3), v == 2);
            Box("ParedIzq", g, new Vector3(cx - hw + 0.02f + t / 2f, wallTop / 2f, s + hd / 2f), new Vector3(t, wallTop, hd - 0.04f), wall);
            Box("ParedDer", g, new Vector3(cx + hw - 0.02f - t / 2f, wallTop / 2f, s + hd / 2f), new Vector3(t, wallTop, hd - 0.04f), wall);
            Box("ParedFondo", g, new Vector3(cx, wallTop / 2f, s + hd - 0.02f - t / 2f), new Vector3(w - 0.04f, wallTop, t), wall);
            float fz = s + 0.02f + t / 2f, dl = doorX - doorW / 2f, dr = doorX + doorW / 2f;
            Box("ParedFrente", g, new Vector3((cx - hw + 0.02f + dl) / 2f, wallTop / 2f, fz), new Vector3(dl - (cx - hw + 0.02f), wallTop, t), wall);
            Box("ParedFrente", g, new Vector3((dr + cx + hw - 0.02f) / 2f, wallTop / 2f, fz), new Vector3(cx + hw - 0.02f - dr, wallTop, t), wall);
            Box("ParedFrente", g, new Vector3(doorX, (landing + doorH + wallTop) / 2f, fz), new Vector3(doorW, wallTop - landing - doorH, t), wall);
            if (h > wallTop + 0.05f) ColliderBox(g, "PlantaAltaCollider", new Vector3(cx, (wallTop + h) / 2f, s + hd / 2f), new Vector3(w, h - wallTop, hd));
            TexturedBox("SueloCasa", g, new Vector3(cx, landing / 2f, s + hd / 2f), new Vector3(w - 0.04f, landing, hd - 0.04f), floorMat, Vector2.one * 1.2f);
            Box("TechoArriba", g, new Vector3(cx, topCeil + 0.05f, s + hd / 2f), new Vector3(ix1 - ix0, 0.1f, iz1 - iz0), m.Ceiling); // con collider: la cámara no sale por el tejado

            // La escalera va pegada a la pared del lado contrario a la puerta y sube hacia el fondo.
            float far = doorX > cx ? -1f : 1f;
            float farWallX = far < 0f ? ix0 : ix1, nearWallX = far < 0f ? ix1 : ix0;
            float stairInnerX = farWallX - far * TrapStairW, stairX = (farWallX + stairInnerX) / 2f;
            float zt = iz1 - 1.8f, zs = zt - TrapStairRun, rise = up - landing;
            float X(float f) => Mathf.Lerp(nearWallX, stairInnerX, f); // 0 = pared de la puerta, 1 = la escalera

            // Forjado en tres trozos alrededor del hueco (suelo de arriba encima, techo de abajo debajo).
            void Slab(float x0, float x1, float z0, float z1)
            {
                if (Mathf.Abs(x1 - x0) < 0.05f || z1 - z0 < 0.05f) return;
                float mx = (x0 + x1) / 2f, sx = Mathf.Abs(x1 - x0);
                TexturedBox("Forjado", g, new Vector3(mx, up - 0.06f, (z0 + z1) / 2f), new Vector3(sx, 0.12f, z1 - z0), floorMat, Vector2.one * 1.2f);
                Box("TechoAbajo", g, new Vector3(mx, up - 0.15f, (z0 + z1) / 2f), new Vector3(sx, 0.06f, z1 - z0), m.Ceiling, collider: false);
            }
            Slab(nearWallX, stairInnerX, iz0, iz1);
            Slab(stairInnerX, farWallX, iz0, zs);
            Slab(stairInnerX, farWallX, zt, iz1);

            // Escalera: peldaños macizos que se ven (sin collider) y una rampa invisible para el jugador y la malla.
            int steps = Mathf.Max(8, Mathf.RoundToInt(rise / 0.19f));
            for (int k = 0; k < steps; k++)
            {
                float top = landing + rise * (k + 1) / steps, z0 = zs + TrapStairRun * k / steps;
                Box("Peldano", g, new Vector3(stairX, (landing + top) / 2f, z0 + TrapStairRun / steps / 2f), new Vector3(TrapStairW, top - landing, TrapStairRun / steps), m.Wood, collider: false);
            }
            float slope = Mathf.Atan2(rise, TrapStairRun) * Mathf.Rad2Deg, len = Mathf.Sqrt(rise * rise + TrapStairRun * TrapStairRun);
            var ramp = ColliderBox(g, "RampaEscalera", new Vector3(stairX, (landing + up) / 2f - 0.06f, zs + TrapStairRun / 2f), new Vector3(TrapStairW, 0.1f, len + 0.1f));
            ramp.transform.localRotation = Quaternion.Euler(-slope, 0f, 0f);
            // Debajo de la rampa, macizo por tramos (que nadie se meta por debajo desde el lado).
            for (int k = 1; k < 4; k++)
            {
                float z0 = zs + TrapStairRun * k / 4f, z1 = zs + TrapStairRun * (k + 1) / 4f, top = landing + rise * k / 4f - 0.08f;
                ColliderBox(g, "BajoEscalera", new Vector3(stairX, (landing + top) / 2f, (z0 + z1) / 2f), new Vector3(TrapStairW, top - landing, z1 - z0));
            }
            // Barandilla arriba alrededor del hueco (pared baja de pladur, con collider).
            Box("Baranda", g, new Vector3(stairInnerX - far * 0.05f, up + 0.5f, (zs + zt) / 2f), new Vector3(0.1f, 1f, zt - zs), wall); // fuera del hueco: no estrecha la rampa
            Box("Baranda", g, new Vector3(stairX, up + 0.5f, zs + 0.05f), new Vector3(TrapStairW, 1f, 0.1f), wall);
            // Puertita del hueco de debajo de la escalera (se registra).
            Box("PuertaBajoEscalera", g, new Vector3(stairInnerX - far * 0.01f, landing + 0.6f, zt - 0.7f), new Vector3(0.03f, 1.1f, 0.7f), m.Wood, collider: false);
            LootAt(g, house, loot, "BajoEscalera", new Vector3(stairInnerX - far * 0.5f, landing, zt - 0.7f), new Vector3(stairInnerX, landing + 0.6f, zt - 0.7f), LootSpot.Closet, tier);

            // ---- Puerta: cerrada sin llave (dificultad 1) o atrancada, que se patea ----
            // Las dos giran sobre bisagras hacia dentro (2026-12-03). Las bisagras van del lado de la pared cercana, para que
            // la hoja abierta quede contra la pared de la fachada y no barra el puesto del vendedor ni la escalera.
            float hingeSide = far > 0f ? -1f : 1f;
            BreachDoor breach = null;
            if (tier >= 2)
            {
                var doorGo = Node(root, "PuertaReventable", new Vector3(doorX, landing, s - 0.75f));
                var leafMat = v == 1 ? m.Steel : plywood;
                var hinge = HingedLeaf(doorGo, new Vector3(0f, 0.01f, 0.82f), doorW - 0.04f, doorH - 0.02f, 0.07f, leafMat, hingeSide, true, out var leaf);
                // Ventanilla para vender (por fuera), cerrojo (del lado del canto) y la barra de 2×4 atravesada por dentro:
                // el cerrojo y la barra saltan al reventarla.
                Box("Ventanilla", leaf, new Vector3(0f, 1.3f, -0.04f), new Vector3(0.35f, 0.08f, 0.02f), m.Black, collider: false);
                Box("Cerrojo", leaf, new Vector3(-hingeSide * (doorW / 2f - 0.15f), 1.05f, -0.045f), new Vector3(0.06f, 0.05f, 0.03f), m.Steel, collider: false);
                Box("Barra2x4", leaf, new Vector3(0f, 1.0f, 0.065f), new Vector3(doorW + 0.2f, 0.09f, 0.05f), m.Wood, collider: false);
                breach = doorGo.gameObject.AddComponent<BreachDoor>();
                breach.Configure(hinge, InwardSwing(hingeSide, 95f), house, TrapHouseMath.DoorKicks(tier), root.TransformDirection(Vector3.back), 2.2f);
                // Cámara de vigilancia sobre la puerta.
                Primitive(PrimitiveType.Sphere, "CamaraPuerta", root, new Vector3(doorX + 0.7f, frameTop + 0.25f, s - 0.12f), new Vector3(0.18f, 0.12f, 0.18f), m.Black, keepCollider: false);
            }
            else
            {
                // Sin llave: F la abre (o se abre sola al pasar un NPC) y se cierra detrás.
                var doorGo = Node(root, "PuertaCasa", new Vector3(doorX, landing, s + 0.12f));
                var hinge = HingedLeaf(doorGo, new Vector3(0f, 0.01f, -0.05f), doorW - 0.04f, doorH - 0.02f, 0.05f, plywood, hingeSide, false, out var leaf);
                Primitive(PrimitiveType.Sphere, "Pomo", leaf, new Vector3(-hingeSide * (doorW / 2f - 0.14f), 1.0f, -0.045f), new Vector3(0.06f, 0.06f, 0.06f), m.Steel, keepCollider: false);
                Primitive(PrimitiveType.Sphere, "Pomo", leaf, new Vector3(-hingeSide * (doorW / 2f - 0.14f), 1.0f, 0.045f), new Vector3(0.06f, 0.06f, 0.06f), m.Steel, keepCollider: false);
                Box("ParcheContrachapado", leaf, new Vector3(0f, 0.55f, -0.03f), new Vector3(doorW * 0.6f, 0.5f, 0.01f), m.Wood, collider: false);
                doorGo.gameObject.AddComponent<HingedDoor>().Configure(hinge, InwardSwing(hingeSide, 92f), new Vector3(-hingeSide, 0f, 0f), doorW - 0.04f,
                    root.TransformDirection(Vector3.forward), house, 1.6f);
            }

            float y = landing;
            float faceFar = far > 0f ? 90f : 270f, faceNear = far > 0f ? 270f : 90f;

            // ---- Planta baja, delante: el que vende junto a la puerta y el guardia mirándola ----
            float sellX = Mathf.Clamp(doorX + far * 0.9f, Mathf.Min(nearWallX, stairInnerX) + 0.5f, Mathf.Max(nearWallX, stairInnerX) - 0.5f);
            PostAt(g, posts, roles, OccupantRole.Guard, new Vector3(X(0.62f), y, iz0 + 1.5f), 180f - far * 25f, NpcActivity.Hangout);
            PostAt(g, posts, roles, OccupantRole.Seller, new Vector3(sellX, y, iz0 + 0.8f), 180f + far * 30f, NpcActivity.Sell);

            // Sofá contra la pared de la puerta y la tele delante de la escalera. La mesa va pegada al sofá: entre ella y la
            // tele tiene que quedar paso (1.8 m) a la cocina, o la planta baja queda partida en dos para la malla.
            float couchZ = iz0 + 2.7f;
            OldCouch(g, m, new Vector3(nearWallX + far * 0.48f, y, couchZ), faceFar, 1.9f);
            PostAt(g, posts, roles, OccupantRole.Lounger, new Vector3(nearWallX + far * 0.6f, y, couchZ - 0.45f), faceFar, NpcActivity.Sit);
            LootAt(g, house, loot, "Sofa", new Vector3(nearWallX + far * 1.2f, y, couchZ), new Vector3(nearWallX + far * 0.5f, y + 0.4f, couchZ), LootSpot.Couch, tier);
            TvCorner(g, m, new Vector3(stairInnerX - far * 0.3f, y, couchZ), faceNear);
            float midX = X(0.55f);
            if (v == 0)
            {
                // Punto de venta: la mesa de contar delante del sofá, con la báscula y las bolsitas.
                CountingTable(g, m, new Vector3(X(0.3f), y, couchZ), 90f, tier >= 2, rng);
                LootAt(g, house, loot, "Mesa", new Vector3(X(0.5f), y, couchZ), new Vector3(X(0.3f), y + 0.75f, couchZ), LootSpot.Table, tier);
            }
            else
            {
                Box("MesaBaja", g, new Vector3(X(0.3f), y + 0.2f, couchZ), new Vector3(0.55f, 0.4f, 1f), m.DarkWood);
                TrapLitter(g, m, rng, Mathf.Min(X(0.27f), X(0.33f)), Mathf.Max(X(0.27f), X(0.33f)), couchZ - 0.4f, couchZ + 0.4f, y + 0.4f, 3);
            }
            if (v == 2)
            {
                // Okupas: altavoz y estufa (y un colchón en la cocina, más abajo).
                Box("Altavoz", g, new Vector3(stairInnerX - far * 0.3f, y + 0.35f, couchZ + 0.9f), new Vector3(0.35f, 0.7f, 0.35f), m.Black);
                Box("Estufa", g, new Vector3(X(0.2f), y + 0.25f, iz0 + 0.4f), new Vector3(0.4f, 0.5f, 0.2f), m.Steel, collider: false);
                Box("Resistencia", g, new Vector3(X(0.2f), y + 0.3f, iz0 + 0.51f), new Vector3(0.3f, 0.25f, 0.01f), m.Heater, collider: false);
            }

            // ---- Planta baja, detrás: la cocina ----
            // La mesa, a 2.6 m del fondo: entre ella y la encimera queda paso para la malla (con 1.75 no se llegaba al cajón).
            float kitchenZ = iz1 - 2.6f;
            float counterX0 = nearWallX + far * 0.9f, counterX1 = stairInnerX - far * 0.15f;
            float counterLen = Mathf.Abs(counterX1 - counterX0), counterX = (counterX0 + counterX1) / 2f;
            Box("Encimera", g, new Vector3(counterX, y + 0.45f, iz1 - 0.3f), new Vector3(counterLen, 0.9f, 0.6f), m.Wood);
            Box("EncimeraTapa", g, new Vector3(counterX, y + 0.92f, iz1 - 0.31f), new Vector3(counterLen, 0.04f, 0.62f), m.Steel, collider: false);
            Box("Nevera", g, new Vector3(nearWallX + far * 0.42f, y + 0.88f, iz1 - 0.38f), new Vector3(0.75f, 1.75f, 0.7f), m.White);
            LootAt(g, house, loot, "Nevera", new Vector3(nearWallX + far * 0.42f, y, iz1 - 1.2f), new Vector3(nearWallX + far * 0.42f, y + 1.0f, iz1 - 0.75f), LootSpot.Fridge, tier);
            LootAt(g, house, loot, "Cajon", new Vector3(counterX, y, iz1 - 1.1f), new Vector3(counterX, y + 0.75f, iz1 - 0.6f), LootSpot.Drawer, tier);
            TrapKitchenTop(g, m, new Vector3(counterX0 + far * 0.35f, y + 0.94f, iz1 - 0.32f), new Vector3(far, 0f, 0f), v == 1 ? 3 : 1, rng);
            if (v == 1)
            {
                // Cocina de verdad: mesa con báscula y bolsitas y el que cocina.
                CountingTable(g, m, new Vector3(midX, y, kitchenZ), 0f, tier >= 2, rng);
                LootAt(g, house, loot, "Mesa", new Vector3(midX, y, kitchenZ - 0.9f), new Vector3(midX, y + 0.75f, kitchenZ), LootSpot.Table, tier);
                PostAt(g, posts, roles, OccupantRole.Boss, new Vector3(midX, y, kitchenZ + 0.6f), 180f, NpcActivity.Hangout);
            }
            else if (v == 2)
                FloorMattress(g, m, new Vector3(midX, y, kitchenZ), 90f, rng);
            else
            {
                Box("MesaCocina", g, new Vector3(midX, y + 0.38f, kitchenZ), new Vector3(0.9f, 0.76f, 0.7f), m.DarkWood);
                Chair(g, new Vector3(midX + far * 0.75f, y, kitchenZ), faceNear, m.DarkWood);
            }
            GarbageBag(g, new Vector3(stairX, y, iz1 - 0.5f), rng);
            GarbageBag(g, new Vector3(stairX + far * 0.2f, y, iz1 - 0.9f), rng);
            BareBulb(g, m, new Vector3(X(0.5f), up - 0.18f, couchZ - 0.3f), 1.2f, new Color(1f, 0.78f, 0.5f));
            BareBulb(g, m, new Vector3(X(0.5f), up - 0.18f, iz1 - 1.6f), v == 1 ? 1.4f : 0.9f, v == 1 ? new Color(0.85f, 0.95f, 1f) : new Color(1f, 0.78f, 0.5f));

            // ---- Arriba ----
            float yu = up;
            float zu = iz0 + (iz1 - iz0) * 0.5f;
            // Tabique entre el cuarto del jefe (delante) y el de los colchones (detrás), con un paso de 1.3 m.
            // El paso va del lado de la puerta y la mesa del jefe del otro: si quedaban enfrente, la malla no pasaba entre los dos.
            float gapC = X(0.25f), gl = gapC - TrapPassW / 2f, gr = gapC + TrapPassW / 2f;
            float px0 = Mathf.Min(nearWallX, zu < zs - 0.1f ? farWallX : stairInnerX), px1 = Mathf.Max(nearWallX, zu < zs - 0.1f ? farWallX : stairInnerX);
            if (gl - px0 > 0.05f) Box("Tabique", g, new Vector3((px0 + gl) / 2f, yu + (topCeil - yu) / 2f, zu), new Vector3(gl - px0, topCeil - yu, 0.12f), wall);
            if (px1 - gr > 0.05f) Box("Tabique", g, new Vector3((gr + px1) / 2f, yu + (topCeil - yu) / 2f, zu), new Vector3(px1 - gr, topCeil - yu, 0.12f), wall);
            Box("Tabique", g, new Vector3(gapC, yu + TrapLintel + (topCeil - yu - TrapLintel) / 2f, zu), new Vector3(TrapPassW, topCeil - yu - TrapLintel, 0.12f), wall);

            // Cuarto del jefe: caja fuerte (o una cómoda), su silla, la mesa del dinero y, en las duras, la caja de armas.
            float safeX = nearWallX + far * 0.45f;
            if (tier >= 2)
            {
                FloorSafe(g, m, new Vector3(safeX, yu, iz0 + 0.4f), 0f);
                LootAt(g, house, loot, "CajaFuerte", new Vector3(safeX, yu, iz0 + 1.2f), new Vector3(safeX, yu + 0.5f, iz0 + 0.7f), LootSpot.Safe, tier);
            }
            else
            {
                Box("Comoda", g, new Vector3(safeX + far * 0.2f, yu + 0.45f, iz0 + 0.3f), new Vector3(1.1f, 0.9f, 0.45f), m.DarkWood);
                LootAt(g, house, loot, "Comoda", new Vector3(safeX + far * 0.2f, yu, iz0 + 1.1f), new Vector3(safeX + far * 0.2f, yu + 0.7f, iz0 + 0.55f), LootSpot.Drawer, tier);
            }
            if (v != 1) // en la cocina el jefe está abajo
            {
                Chair(g, new Vector3(X(0.6f), yu, iz0 + 1.4f), 0f, m.DarkWood);
                PostAt(g, posts, roles, OccupantRole.Boss, new Vector3(X(0.6f), yu, iz0 + 1.4f), 0f, NpcActivity.Sit);
            }
            if (tier >= 2 && v != 0) CountingTable(g, m, new Vector3(X(0.62f), yu, iz0 + 2.2f), 0f, true, rng);
            if (tier >= 3)
            {
                Box("CajaArmas", g, new Vector3(X(0.85f), yu + 0.25f, iz0 + 0.45f), new Vector3(1.1f, 0.5f, 0.5f), m.DarkWood);
                LootAt(g, house, loot, "CajaArmas", new Vector3(X(0.85f), yu, iz0 + 1.2f), new Vector3(X(0.85f), yu + 0.5f, iz0 + 0.5f), LootSpot.Box, tier);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    Box("CajaCarton", g, new Vector3(X(0.8f) + Range(rng, -0.2f, 0.2f), yu + 0.2f + i * 0.4f, iz0 + 0.4f), new Vector3(0.5f, 0.4f, 0.45f), m.Cardboard)
                        .transform.localRotation = Quaternion.Euler(0f, Range(rng, -12f, 12f), 0f);
                LootAt(g, house, loot, "Cajas", new Vector3(X(0.8f), yu, iz0 + 1.2f), new Vector3(X(0.8f), yu + 0.6f, iz0 + 0.5f), LootSpot.Box, tier);
            }
            BareBulb(g, m, new Vector3(X(0.5f), topCeil - 0.02f, (iz0 + zu) / 2f), 1.0f, new Color(1f, 0.75f, 0.45f));

            // Detrás: el guardia arriba de la escalera, colchones en el suelo con el que duerme y el escondite en la pared.
            PostAt(g, posts, roles, OccupantRole.Guard, new Vector3(stairInnerX - far * 0.6f, yu, zt + 0.35f), 180f, NpcActivity.Hangout);
            FloorMattress(g, m, new Vector3(nearWallX + far * 0.55f, yu, iz1 - 1.05f), 0f, rng);
            if (Mathf.Abs(X(0.62f) - nearWallX) > 1.6f) FloorMattress(g, m, new Vector3(X(0.62f), yu, iz1 - 1.05f), 0f, rng);
            PostAt(g, posts, roles, OccupantRole.Sleeper, new Vector3(nearWallX + far * 0.55f, yu, iz1 - 1.1f), 180f, NpcActivity.Sit);
            LootAt(g, house, loot, "Colchon", new Vector3(nearWallX + far * 1.2f, yu, iz1 - 1.6f), new Vector3(nearWallX + far * 0.55f, yu + 0.2f, iz1 - 1.1f), LootSpot.Mattress, tier);
            var hideAt = new Vector3(X(0.35f), yu + 0.35f, iz1 - 0.01f);
            WallHole(g, m, hideAt, Vector3.back, 0.45f, rng);
            LootAt(g, house, loot, "Escondite", new Vector3(X(0.35f), yu, iz1 - 0.8f), hideAt, LootSpot.Stash, tier);
            BareBulb(g, m, new Vector3(X(0.5f), topCeil - 0.02f, (zu + iz1) / 2f), 0.6f, new Color(1f, 0.7f, 0.4f));

            // Los dos que sobran en las casas grandes: el de la cocina y el de abajo de la escalera.
            PostAt(g, posts, roles, OccupantRole.Lounger, new Vector3(midX + far * 0.75f, y, kitchenZ), faceNear, v == 1 ? NpcActivity.Hangout : NpcActivity.Sit);
            PostAt(g, posts, roles, OccupantRole.Guard, new Vector3(stairX, y, zs - 0.6f), 180f, NpcActivity.Hangout);

            // ---- Decorado: mantas en las ventanas, agujeros, grafitis, basura ----
            for (float x = Mathf.Min(ix0, ix1) + 1.2f; x < Mathf.Max(ix0, ix1) - 0.8f; x += 2.4f)
            {
                if (Mathf.Abs(x - doorX) > 1.2f) WindowBlanket(g, m, new Vector3(x, y + 1.5f, iz0), Vector3.forward, 1.1f, 1.3f, rng);
                WindowBlanket(g, m, new Vector3(x, yu + 1.5f, iz0), Vector3.forward, 1.1f, 1.3f, rng);
            }
            // Ventanas de atrás: arriba siempre tapadas; abajo, por encima de la encimera.
            for (float x = X(0.25f); Mathf.Abs(x - nearWallX) < Mathf.Abs(stairInnerX - nearWallX) - 0.6f; x += far * 2.2f)
            {
                WindowBlanket(g, m, new Vector3(x, y + 1.75f, iz1), Vector3.back, 1.0f, 0.9f, rng);
                WindowBlanket(g, m, new Vector3(x, yu + 1.5f, iz1), Vector3.back, 1.1f, 1.3f, rng);
            }
            for (int i = 0; i < 2 + v; i++)
            {
                bool upper = rng.NextDouble() < 0.5;
                WallHole(g, m, new Vector3(nearWallX, (upper ? yu : y) + Range(rng, 0.4f, 1.6f), Range(rng, iz0 + 0.6f, iz1 - 0.6f)), new Vector3(far, 0f, 0f), Range(rng, 0.25f, 0.5f), rng);
            }
            if (graffitiMats != null && graffitiMats.Length > 0)
            {
                int tags = v == 2 ? 3 : 1;
                for (int i = 0; i < tags; i++)
                {
                    var gm = graffitiMats[rng.Next(graffitiMats.Length)];
                    if (!gm) continue;
                    bool upper = i % 2 == 1;
                    WallGraffiti(g, new Vector3(farWallX - far * 0.01f, (upper ? yu : y) + 1.6f, Range(rng, iz0 + 1.2f, zs - 0.2f)), new Vector3(-far, 0f, 0f), Range(rng, 1.2f, 2f), gm);
                }
                // Arriba, en la pared de la puerta del cuarto de los colchones.
                var gu = graffitiMats[rng.Next(graffitiMats.Length)];
                if (gu) WallGraffiti(g, new Vector3(nearWallX + far * 0.01f, yu + 1.7f, (zu + iz1) / 2f), new Vector3(far, 0f, 0f), 1.6f, gu);
            }
            TrapLitter(g, m, rng, Mathf.Min(X(0.1f), X(0.9f)), Mathf.Max(X(0.1f), X(0.9f)), iz0 + 0.5f, iz1 - 1f, y, 4 + 2 * v);
            TrapLitter(g, m, rng, Mathf.Min(X(0.1f), X(0.9f)), Mathf.Max(X(0.1f), X(0.9f)), zu + 0.4f, iz1 - 0.4f, yu, 3 + v);

            // Fuera: los que vienen a comprar (civiles) y la entrada.
            Spot(root, "SitioTrap_Clientes", new Vector3(doorX + far * 1.6f, LawnTop, s - 2.2f), 0f, NpcActivity.Hangout, 2, 0.9f, civilians: true, gang: false);
            var entrance = Node(root, "EntradaTrap", new Vector3(doorX, landing, s - 1.4f));
            float wallsH = wallTop + 0.4f;
            house.Configure(spec.Id, spec.Name, TrapKind.House, tier, spec.Faction, new Vector3(cx, wallsH / 2f, s + hd / 2f), new Vector3(w - 0.3f, wallsH, hd - 0.3f),
                entrance, posts.ToArray(), roles.ToArray(), loot.ToArray(), breach);
            root.gameObject.AddComponent<IndoorVolume>().Configure(new Vector3(cx, wallTop / 2f, s + hd / 2f), new Vector3(w - 0.5f, wallTop, hd - 0.5f));
        }

        // ---------- Piso trap: pasillo lejos del mapa ----------

        /// <summary>
        /// Portal de un bloque de 3 pisos que lleva al pasillo de un piso trap: el aviso en la puerta, la entrada (para
        /// descubrirlo) y el ascensor de fundido (<see cref="Elevator"/>) en los dos sentidos.
        /// </summary>
        static void TrapApartmentEntrance(Transform root, TrapSpec spec, float portalX, float s)
        {
            var outside = Node(root, "SalidaPisoTrap", new Vector3(portalX, 0.2f, s - 2.4f), 180f); // de cara a la calle
            var entrance = Node(root, "EntradaPisoTrap", new Vector3(portalX, 0.3f, s - 1.2f));
            var corridorArrival = BuildTrapFlat(spec, outside, entrance);
            var portal = Node(root, "PortalPisoTrap", new Vector3(portalX, 0.3f, s - 0.9f)).gameObject.AddComponent<Elevator>();
            portal.Configure(corridorArrival, "F: entrar en el bloque", 2.6f); // amplio: costaba encontrar dónde pulsar
            // Algo que se ve desde la calle: el telefonillo arrancado y una bolsa de basura al lado del portal.
            Box("TelefonilloRoto", root, new Vector3(portalX + 1.0f, 1.3f, s - 0.32f), new Vector3(0.2f, 0.3f, 0.05f), Mat("AceroOscuro", new Color(0.32f, 0.33f, 0.35f)), collider: false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
        }

        static Transform FarInteriors()
        {
            if (farInteriors) return farInteriors;
            farInteriors = new GameObject("InterioresLejos").transform; // fuera de "Mundo": no entra en la carga por zonas
            farInteriors.position = FarInteriorsOrigin;
            return farInteriors;
        }

        /// <summary>Pintura vieja (cuatro colores, o sucia) y suelo (baldosa, moqueta manchada o tarima) de un interior trap.</summary>
        static (Material wall, Material floor) TrapRoomMats(TrapMats m, int wk, int fk, bool dirty)
        {
            var wall = dirty ? m.Dirty : Mat($"ParedTrap_{wk}", wk switch
            {
                0 => new Color(0.62f, 0.6f, 0.52f),
                1 => new Color(0.55f, 0.62f, 0.58f),
                2 => new Color(0.7f, 0.6f, 0.5f),
                _ => new Color(0.52f, 0.55f, 0.66f),
            });
            var floor = fk switch
            {
                0 => m.Floor,
                1 => TexturedMat("MoquetaTrap", ProceduralTextures.FloorTiles("MoquetaTrap", new Color(0.33f, 0.27f, 0.24f), new Color(0.3f, 0.25f, 0.22f), 917)),
                _ => TexturedMat("TarimaTrap", ProceduralTextures.FloorTiles("TarimaTrap", new Color(0.42f, 0.3f, 0.2f), new Color(0.36f, 0.26f, 0.17f), 919)),
            };
            return (wall, floor);
        }

        /// <summary>
        /// Pasillo ancho (26 × 3.6 m) con puertas a los dos lados y, en el centro del lado norte, la del piso trap, que se
        /// patea. El piso (13.6 × 12 m, 3 m de alto): salón con el sofá y la mesa de contar, cocina abierta, dormitorio con
        /// la caja fuerte y baño con el escondite en la cisterna. La variante 1 es la 0 en espejo, con otro reparto.
        /// 2026-12-01: más grandes (antes 16 × 2 m y 9 × 8 m): en un tiroteo no había sitio para moverse ni cubrirse.
        /// La distribución se escribe en las medidas viejas (x −4.6…4.6, z 1…9) y <c>P</c> la lleva a las nuevas: lo que
        /// está a menos de 1 m de una pared sigue a la misma distancia de ella y lo de en medio se reparte.
        /// </summary>
        static Transform BuildTrapFlat(TrapSpec spec, Transform streetExit, Transform streetEntrance)
        {
            var m = PrepareTrapMats();
            var rng = new System.Random(spec.Seed);
            var root = Node(FarInteriors(), "PisoTrap_" + spec.Id, new Vector3((trapFlatCount - 1) * 40f, 0f, 0f));
            var house = root.gameObject.AddComponent<TrapHouse>();
            var posts = new List<NpcSpot>();
            var roles = new List<OccupantRole>();
            var loot = new List<LootContainer>();
            int tier = spec.Tier;
            float sx = spec.Variant == 1 ? -1f : 1f; // espejo
            const float H = 3f, CL = 13f, CW = 1.8f;         // pasillo: x −13…13, z −1.8…1.8
            const float FX = 6.8f, FZ0 = CW, FZ1 = CW + 12f; // piso: x −6.8…6.8, z 1.8…13.8
            const float OX = 4.6f, OZ0 = 1f, OZ1 = 9f;       // medidas viejas en que está escrita la distribución

            // De las medidas viejas a las nuevas (ver el resumen).
            static float Map(float v, float a, float b, float A, float B)
            {
                if (v <= a + 1f) return A + (v - a);
                if (v >= b - 1f) return B - (b - v);
                return A + 1f + (v - (a + 1f)) * ((B - 1f) - (A + 1f)) / ((b - 1f) - (a + 1f));
            }
            float MX(float x) => Map(x, -OX, OX, -FX, FX);
            float MZ(float z) => Map(z, OZ0, OZ1, FZ0, FZ1);
            Vector3 P(float x, float y, float z) => new(MX(x) * sx, y, MZ(z));
            float Yaw(float yaw) => sx > 0f ? yaw : 360f - yaw;

            // ---- Pasillo ----
            var corridor = Node(root, "Pasillo", Vector3.zero);
            Box("Suelo", corridor, new Vector3(0f, -0.1f, 0f), new Vector3(2f * CL + 0.4f, 0.2f, 2f * CW + 0.4f), m.Floor);
            Box("Moqueta", corridor, new Vector3(0f, 0.005f, 0f), new Vector3(2f * CL - 0.4f, 0.01f, 2f * CW - 1.2f), m.Carpet, collider: false);
            Box("Techo", corridor, new Vector3(0f, H + 0.1f, 0f), new Vector3(2f * CL + 0.4f, 0.2f, 2f * CW + 0.4f), m.Ceiling);
            Box("ParedSur", corridor, new Vector3(0f, H / 2f, -CW - 0.1f), new Vector3(2f * CL + 0.4f, H, 0.2f), m.Plaster);
            foreach (float e in new[] { -1f, 1f })
                Box("ParedFinal", corridor, new Vector3(e * (CL + 0.1f), H / 2f, 0f), new Vector3(0.2f, H, 2f * CW + 0.4f), m.Plaster);
            // Pared norte en trozos alrededor de la puerta del piso (x −0.85…0.85).
            Box("ParedNorte", corridor, new Vector3(-(CL + 0.2f + 0.85f) / 2f, H / 2f, CW + 0.1f), new Vector3(CL - 0.85f + 0.2f, H, 0.2f), m.Plaster);
            Box("ParedNorte", corridor, new Vector3((CL + 0.2f + 0.85f) / 2f, H / 2f, CW + 0.1f), new Vector3(CL - 0.85f + 0.2f, H, 0.2f), m.Plaster);
            Box("ParedNorte", corridor, new Vector3(0f, (TrapLintel + H) / 2f, CW + 0.1f), new Vector3(1.7f, H - TrapLintel, 0.2f), m.Plaster);
            Box("Zocalo", corridor, new Vector3(0f, 0.5f, -CW + 0.005f), new Vector3(2f * CL, 1f, 0.01f), m.Dirty, collider: false);

            // Puertas de los vecinos (decorado, con su número).
            foreach (var (x, north) in new[] { (-8.5f, false), (-3f, false), (3f, false), (8.5f, false), (-9f, true), (-4.5f, true), (4.5f, true), (9f, true) })
            {
                float z = north ? CW : -CW;
                float n = north ? -1f : 1f; // normal hacia el pasillo
                Box("PuertaVecino", corridor, new Vector3(x, 1.05f, z + n * 0.03f), new Vector3(0.95f, 2.1f, 0.05f), m.DoorFlat, collider: false);
                Box("Pomo", corridor, new Vector3(x + 0.35f, 1.0f, z + n * 0.07f), new Vector3(0.06f, 0.06f, 0.05f), m.Steel, collider: false);
                Box("Numero", corridor, new Vector3(x, 1.75f, z + n * 0.06f), new Vector3(0.18f, 0.12f, 0.01f), m.White, collider: false);
                Box("Felpudo", corridor, new Vector3(x, 0.012f, z + n * 0.45f), new Vector3(0.8f, 0.02f, 0.5f), m.Cardboard, collider: false);
            }
            // Trastos que sirven de cobertura: la bici, cajas de una mudanza, un carro y bolsas.
            GarbageBag(corridor, new Vector3(9.6f, 0f, -CW + 0.5f), rng);
            GarbageBag(corridor, new Vector3(-6.2f, 0f, -CW + 0.45f), rng);
            var bike = Node(corridor, "Bici", new Vector3(-6.5f, 0f, CW - 0.35f));
            foreach (float bz in new[] { -0.5f, 0.5f })
                Primitive(PrimitiveType.Cylinder, "Rueda", bike, new Vector3(bz, 0.33f, 0f), new Vector3(0.66f, 0.02f, 0.66f), m.Black, keepCollider: false)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Strut("Cuadro", bike, new Vector3(-0.5f, 0.33f, 0f), new Vector3(0.3f, 0.75f, 0f), 0.04f, m.Steel);
            Strut("Cuadro", bike, new Vector3(0.5f, 0.33f, 0f), new Vector3(0.3f, 0.75f, 0f), 0.04f, m.Steel);
            for (int i = 0; i < 3; i++)
                Box("CajaMudanza", corridor, new Vector3(5.8f + (i == 2 ? 0.25f : i * 0.6f), 0.25f + (i == 2 ? 0.5f : 0f), -CW + 0.4f), new Vector3(0.55f, 0.5f, 0.5f), m.Cardboard)
                    .transform.localRotation = Quaternion.Euler(0f, Range(rng, -10f, 10f), 0f);
            Box("CarroCompra", corridor, new Vector3(-2.2f, 0.5f, -CW + 0.45f), new Vector3(0.9f, 1.0f, 0.55f), m.Steel);
            if (graffitiMats != null && graffitiMats.Length > 1 && graffitiMats[1])
                WallGraffiti(corridor, new Vector3(-0.6f, 1.6f, -CW + 0.01f), Vector3.forward, 1.8f, graffitiMats[1]);

            // Salida: puerta de la escalera al oeste, con la luz verde. Llegas delante de ella mirando al pasillo.
            Box("PuertaEscalera", corridor, new Vector3(-CL + 0.03f, 1.05f, 0f), new Vector3(0.05f, 2.1f, 1f), Mat("PuertaEscaleraVerde", new Color(0.2f, 0.28f, 0.24f)), collider: false);
            Box("LuzSalida", corridor, new Vector3(-CL + 0.05f, 2.35f, 0f), new Vector3(0.05f, 0.14f, 0.35f), EmissiveMat("LuzSalida", new Color(0.2f, 0.9f, 0.4f), 2f), collider: false);
            var arrival = Node(corridor, "LlegadaPasillo", new Vector3(-CL + 1.8f, 0.05f, 0f), 90f);
            var exit = Node(corridor, "SalidaPasillo", new Vector3(-CL + 0.6f, 0f, 0f)).gameObject.AddComponent<Elevator>();
            exit.Configure(streetExit, "F: bajar a la calle", 2.2f);

            // Fluorescentes (uno casi fundido).
            foreach (var (x, lit) in new[] { (-9f, true), (-3.5f, true), (1.5f, false), (6f, true), (10.5f, true) })
            {
                Box("Fluorescente", corridor, new Vector3(x, H - 0.04f, 0f), new Vector3(1.2f, 0.06f, 0.18f),
                    lit ? EmissiveMat("Fluorescente", new Color(0.92f, 0.97f, 1f), 2.2f) : EmissiveMat("FluorescenteFundido", new Color(0.6f, 0.65f, 0.62f), 0.4f), collider: false);
                PointLight(corridor, new Vector3(x, H - 0.9f, 0f), new Color(0.9f, 0.96f, 1f), 7f, lit ? 1.1f : 0.35f);
            }

            // La puerta del piso trap: cerrojos de más, mirilla, cámara y la luz por debajo.
            var doorGo = Node(corridor, "PuertaReventable", new Vector3(0f, 0f, CW - 0.8f));
            // Bisagras del lado donde la hoja abierta no tapa nada: en la distribución de pasillo, contra la pared oeste
            // del pasillo (donde el primer vano empieza más lejos); en la otra, del lado de la cocina, no del guardia.
            float flatHinge = FlatIsRailroad(trapFlatCount) ? -sx : sx;
            var flatHingeT = HingedLeaf(doorGo, new Vector3(0f, 0.01f, 0.9f), 1.66f, TrapLintel - 0.03f, 0.08f, spec.Variant == 1 ? m.Steel : m.DoorFlat, flatHinge, true, out var leaf);
            for (int i = 0; i < 3; i++)
                Box("Cerrojo", leaf, new Vector3(-flatHinge * 0.45f, 1.3f - i * 0.15f, -0.05f), new Vector3(0.07f, 0.04f, 0.03f), m.Steel, collider: false);
            Primitive(PrimitiveType.Cylinder, "Mirilla", leaf, new Vector3(0f, 1.55f, -0.05f), new Vector3(0.03f, 0.02f, 0.03f), m.Steel, keepCollider: false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var breach = doorGo.gameObject.AddComponent<BreachDoor>();
            breach.Configure(flatHingeT, InwardSwing(flatHinge, 90f), house, TrapHouseMath.DoorKicks(tier), root.TransformDirection(Vector3.back), 2.2f);
            Box("LuzBajoPuerta", corridor, new Vector3(0f, 0.01f, CW - 0.02f), new Vector3(1.1f, 0.015f, 0.04f), EmissiveMat("LuzBajoPuerta", new Color(0.6f, 0.3f, 1f), 3f), collider: false);
            Primitive(PrimitiveType.Sphere, "CamaraPuerta", corridor, new Vector3(0.9f, H - 0.12f, CW - 0.12f), new Vector3(0.18f, 0.12f, 0.18f), m.Black, keepCollider: false);
            GarbageBag(corridor, new Vector3(-1.3f, 0f, CW - 0.45f), rng);

            // ---- Piso ----
            // Cada piso con su pintura y su suelo (los tres seguidos, distintos).
            // 2026-12-02: según quién lo usa (almacén, habitado, laboratorio, okupa) y con dos distribuciones (PrototypeSceneBuilder.TrapFlats.cs).
            var style = FlatStyleFor(trapFlatCount, spec.Variant);
            bool railroad = FlatIsRailroad(trapFlatCount);
            var (fwall, ffloor) = FlatStyleMats(m, style, trapFlatCount);
            var floorSlots = new List<(Vector3 pos, float yaw)>();
            var wallSpots = new List<(Vector3 pos, Vector3 normal)>();
            var flat = Node(root, "Piso", Vector3.zero);
            // El suelo empieza donde acaba el del pasillo (z = CW + 0.2): si se solapan, parpadean (se veía una mancha gris).
            float floorZ0 = CW + 0.2f;
            Box("Suelo", flat, new Vector3(0f, -0.1f, (floorZ0 + FZ1 + 0.2f) / 2f), new Vector3(2f * FX + 0.4f, 0.2f, FZ1 + 0.2f - floorZ0), ffloor);
            Box("Techo", flat, new Vector3(0f, H + 0.1f, (floorZ0 + FZ1 + 0.2f) / 2f), new Vector3(2f * FX + 0.4f, 0.2f, FZ1 + 0.2f - floorZ0), m.Ceiling);
            foreach (float e in new[] { -1f, 1f })
                Box("ParedLado", flat, new Vector3(e * (FX + 0.1f), H / 2f, (FZ0 + FZ1) / 2f + 0.1f), new Vector3(0.2f, H, FZ1 - FZ0 + 0.2f), fwall);
            Box("ParedFondo", flat, new Vector3(0f, H / 2f, FZ1 + 0.1f), new Vector3(2f * FX + 0.4f, H, 0.2f), fwall);

            if (railroad) RailroadFlat(flat, m, house, posts, roles, loot, tier, sx, fwall, rng, floorSlots, wallSpots);
            else
            {
            // Tabiques (en espejo con sx): la cocina abierta al este delante, el dormitorio al este detrás, el baño en el rincón oeste del fondo.
            void Wall(float x0, float x1, float z0, float z1)
            {
                float a = Mathf.Min(MX(x0) * sx, MX(x1) * sx), b = Mathf.Max(MX(x0) * sx, MX(x1) * sx), c = MZ(z0), d = MZ(z1);
                Box("Tabique", flat, new Vector3((a + b) / 2f, H / 2f, (c + d) / 2f), new Vector3(Mathf.Max(0.12f, b - a), H, Mathf.Max(0.12f, d - c)), fwall);
            }
            void Lintel(float x0, float x1, float z0, float z1)
            {
                float a = Mathf.Min(MX(x0) * sx, MX(x1) * sx), b = Mathf.Max(MX(x0) * sx, MX(x1) * sx), c = MZ(z0), d = MZ(z1);
                Box("Dintel", flat, new Vector3((a + b) / 2f, (TrapLintel + H) / 2f, (c + d) / 2f), new Vector3(Mathf.Max(0.12f, b - a), H - TrapLintel, Mathf.Max(0.12f, d - c)), fwall);
            }
            // Dormitorio x 1…4.6, z 5…9: pared z = 5 con puerta en x 1.06…2.86, pared x = 1 de z 5 a 9.
            Wall(2.86f, OX, 4.94f, 5.06f);
            Lintel(1.06f, 2.86f, 4.94f, 5.06f);
            Wall(0.94f, 1.06f, 5f, OZ1);
            // Barra baja entre la cocina y el salón: por detrás queda paso.
            Box("BarraCocina", flat, P(1.05f, 0.5f, 2.5f), new Vector3(0.5f, 1f, 1.4f), m.Wood);
            // Baño x −4.6…−2.6, z 7…9: pared z = 7 y pared x = −2.6 con puerta en z 7.06…8.86.
            Wall(-OX, -2.6f, 6.94f, 7.06f);
            Wall(-2.66f, -2.54f, 8.86f, OZ1);
            Lintel(-2.66f, -2.54f, 7.06f, 8.86f);

            // Ventanas falsas en la fachada (pared del fondo): luz gris detrás de una sábana o persiana rota.
            var windowGlow = EmissiveMat("VentanaPisoTrap", new Color(0.55f, 0.58f, 0.62f), 0.9f);
            foreach (float x in new[] { -1.9f, 0.1f, 3f })
            {
                Box("Ventana", flat, P(x, 1.55f, OZ1 - 0.01f), new Vector3(1.3f, 1.1f, 0.02f), windowGlow, collider: false);
                WindowBlanket(flat, m, P(x + 0.15f, 1.5f, OZ1 - 0.02f), Vector3.back, 1.0f, 1.0f, rng);
            }

            // Salón (x −4.6…1, z 1…7): sofá contra la pared oeste, tele, mesa de contar, colchón al fondo.
            OldCouch(flat, m, P(-4.1f, 0f, 4.2f), Yaw(90f), 2.2f);
            LootAt(flat, house, loot, "Sofa", P(-3.2f, 0f, 4.2f), P(-4.0f, 0.4f, 4.2f), LootSpot.Couch, tier);
            TvCorner(flat, m, P(-1.2f, 0f, 4.2f), Yaw(270f));
            CountingTable(flat, m, P(-2.2f, 0f, 2.2f), Yaw(0f), true, rng);
            LootAt(flat, house, loot, "Mesa", P(-2.2f, 0f, 1.6f), P(-2.2f, 0.75f, 2.2f), LootSpot.Table, tier);
            FloorMattress(flat, m, P(-1.2f, 0f, 6.1f), Yaw(90f), rng);
            Box("Altavoz", flat, P(-4.3f, 0.35f, 6.4f), new Vector3(0.35f, 0.7f, 0.35f), m.Black);
            // Cobertura en el salón: una pila de cajas de género y un sillón volcado.
            for (int i = 0; i < 3; i++)
                Box("CajaGenero", flat, P(-3.3f, 0f, 1.6f) + new Vector3((i == 2 ? 0.3f : i * 0.62f) * sx, 0.28f + (i == 2 ? 0.56f : 0f), 0f), new Vector3(0.6f, 0.56f, 0.55f), m.Cardboard)
                    .transform.localRotation = Quaternion.Euler(0f, Range(rng, -8f, 8f), 0f);
            Box("SillonVolcado", flat, P(-0.4f, 0.45f, 5.6f), new Vector3(0.9f, 0.9f, 0.8f), m.Couch)
                .transform.localRotation = Quaternion.Euler(0f, Yaw(30f), 0f);
            // Cocina (x 1…4.6, z 1…4.6): encimera contra la pared este, nevera en la esquina.
            Box("Encimera", flat, P(4.3f, 0.45f, 2.7f), new Vector3(0.6f, 0.9f, 3.2f), m.Wood);
            Box("EncimeraTapa", flat, P(4.29f, 0.92f, 2.7f), new Vector3(0.62f, 0.04f, 3.2f), m.Steel, collider: false);
            TrapKitchenTop(flat, m, P(4.3f, 0.94f, 1.8f), new Vector3(0f, 0f, 1f), 2 + spec.Variant, rng);
            Box("Nevera", flat, P(4.2f, 0.88f, 4.4f), new Vector3(0.75f, 1.75f, 0.7f), m.White);
            LootAt(flat, house, loot, "Nevera", P(3.3f, 0f, 4.3f), P(3.9f, 1f, 4.3f), LootSpot.Fridge, tier);
            LootAt(flat, house, loot, "Cajon", P(3.4f, 0f, 2.7f), P(4.0f, 0.75f, 2.7f), LootSpot.Drawer, tier);
            Box("MesaCocina", flat, P(2.6f, 0.38f, 3.0f), new Vector3(1.1f, 0.76f, 0.8f), m.DarkWood);
            Chair(flat, P(2.6f, 0f, 2.2f), Yaw(0f), m.DarkWood);
            // Dormitorio: colchón, caja fuerte, armario y la silla del jefe.
            FloorMattress(flat, m, P(3.7f, 0f, 7.6f), Yaw(0f), rng);
            LootAt(flat, house, loot, "Colchon", P(2.8f, 0f, 7.6f), P(3.7f, 0.2f, 7.6f), LootSpot.Mattress, tier);
            FloorSafe(flat, m, P(1.5f, 0f, 8.55f), Yaw(180f));
            LootAt(flat, house, loot, "CajaFuerte", P(1.5f, 0f, 7.7f), P(1.5f, 0.5f, 8.2f), LootSpot.Safe, tier);
            Box("Armario", flat, P(4.3f, 1.0f, 5.7f), new Vector3(0.6f, 2f, 1.2f), m.DarkWood);
            LootAt(flat, house, loot, "Armario", P(3.5f, 0f, 5.7f), P(4.0f, 1.1f, 5.7f), LootSpot.Closet, tier);
            Chair(flat, P(2.3f, 0f, 7.0f), Yaw(spec.Variant == 1 ? 90f : 180f), m.DarkWood);
            // Baño: váter con el escondite en la cisterna y el lavabo.
            var bathA = P(-OX, 0f, 7.06f);
            var bathB = P(-2.6f, 0f, OZ1);
            Box("Suelo", flat, new Vector3((bathA.x + bathB.x) / 2f, 0.01f, (bathA.z + bathB.z) / 2f), new Vector3(Mathf.Abs(bathB.x - bathA.x) - 0.1f, 0.02f, Mathf.Abs(bathB.z - bathA.z) - 0.1f), m.Tile, collider: false);
            Box("Vater", flat, P(-4.25f, 0.22f, 8.3f), new Vector3(0.45f, 0.44f, 0.6f), m.White);
            Box("Cisterna", flat, P(-4.45f, 0.65f, 8.3f), new Vector3(0.18f, 0.4f, 0.5f), m.White, collider: false);
            LootAt(flat, house, loot, "Cisterna", P(-3.5f, 0f, 8.3f), P(-4.4f, 0.8f, 8.3f), LootSpot.Stash, tier);
            Box("Lavabo", flat, P(-3.3f, 0.8f, 8.75f), new Vector3(0.5f, 0.15f, 0.4f), m.White, collider: false);

            // Gente: el de la puerta, el de la mesa, los del sofá, el jefe en el dormitorio, el de la cocina y el que duerme.
            bool alt = spec.Variant == 1;
            PostAt(flat, posts, roles, OccupantRole.Guard, P(-0.8f, 0f, 2.0f), Yaw(160f), NpcActivity.Hangout);
            PostAt(flat, posts, roles, OccupantRole.Seller, P(-2.2f, 0f, 2.85f), Yaw(180f), NpcActivity.Sell);
            PostAt(flat, posts, roles, OccupantRole.Lounger, P(-3.95f, 0f, 3.7f), Yaw(90f), NpcActivity.Sit);
            PostAt(flat, posts, roles, OccupantRole.Boss, P(2.3f, 0f, 7.0f), Yaw(alt ? 90f : 180f), NpcActivity.Sit);
            PostAt(flat, posts, roles, OccupantRole.Guard, P(alt ? 2.0f : 3.2f, 0f, alt ? 4.2f : 3.8f), Yaw(alt ? 200f : 250f), NpcActivity.Hangout);
            PostAt(flat, posts, roles, OccupantRole.Sleeper, P(-1.2f, 0f, 6.1f), Yaw(90f), NpcActivity.Sit);
            PostAt(flat, posts, roles, OccupantRole.Lounger, P(-3.95f, 0f, 4.7f), Yaw(90f), NpcActivity.Sit);
            PostAt(flat, posts, roles, OccupantRole.Guard, P(1.9f, 0f, 5.8f), Yaw(200f), NpcActivity.Hangout);

            // Decorado: agujeros, basura, bombillas.
            for (int i = 0; i < 3; i++) WallHole(flat, m, P(Range(rng, -2.4f, 0.5f), Range(rng, 0.4f, 1.7f), OZ1 - 0.01f), Vector3.back, Range(rng, 0.25f, 0.45f), rng);
            Vector3 l0 = P(-4f, 0f, 1.5f), l1 = P(0.6f, 0f, 6.6f), l2 = P(1.4f, 0f, 5.4f), l3 = P(4f, 0f, 8.5f);
            TrapLitter(flat, m, rng, Mathf.Min(l0.x, l1.x), Mathf.Max(l0.x, l1.x), l0.z, l1.z, 0f, 10);
            TrapLitter(flat, m, rng, Mathf.Min(l2.x, l3.x), Mathf.Max(l2.x, l3.x), l2.z, l3.z, 0f, 4);
            BareBulb(flat, m, P(-2.4f, H, 2.8f), 1.3f, new Color(1f, 0.78f, 0.5f));
            BareBulb(flat, m, P(-1.6f, H, 5.6f), 1.0f, new Color(1f, 0.78f, 0.5f));
            BareBulb(flat, m, P(3f, H, 2.8f), 1.0f, new Color(0.85f, 0.95f, 1f));
            BareBulb(flat, m, P(2.8f, H, 7f), 0.8f, new Color(1f, 0.7f, 0.4f));
            BareBulb(flat, m, P(-3.6f, H, 8f), 0.5f, new Color(0.9f, 0.95f, 1f));
            Box("LuzVioleta", flat, P(-4.48f, 2.2f, 5.5f), new Vector3(0.04f, 0.04f, 1.6f), EmissiveMat("LuzBajoPuerta", new Color(0.6f, 0.3f, 1f), 3f), collider: false);
            PointLight(flat, P(-4f, 2.1f, 5.5f), new Color(0.6f, 0.35f, 1f), 5f, 0.8f);

            // Sitios libres para el estilo: contra la pared del fondo del salón, delante de la cocina y en el dormitorio.
            floorSlots.Add((P(-0.9f, 0f, 8.75f), Yaw(180f)));
            floorSlots.Add((P(2.9f, 0f, 1.45f), Yaw(0f)));
            floorSlots.Add((P(1.25f, 0f, 6.0f), Yaw(90f)));
            wallSpots.Add((P(-OX, 1.7f, 4.0f), new Vector3(sx, 0f, 0f)));
            wallSpots.Add((P(OX, 1.7f, 2.7f), new Vector3(-sx, 0f, 0f)));
            wallSpots.Add((P(OX, 1.6f, 7.6f), new Vector3(-sx, 0f, 0f)));
            }
            DecorateFlat(flat, m, style, floorSlots, wallSpots, rng, -FX, FX, FZ0 + 0.4f, FZ1);
            flat.name = $"Piso_{style}{(railroad ? "_Pasillo" : "")}";

            house.Configure(spec.Id, spec.Name, TrapKind.Apartment, tier, spec.Faction, new Vector3(0f, H / 2f, (FZ0 + FZ1) / 2f + 0.1f), new Vector3(2f * FX, H + 0.3f, FZ1 - FZ0),
                streetEntrance, posts.ToArray(), roles.ToArray(), loot.ToArray(), breach);
            root.gameObject.AddComponent<IndoorVolume>().Configure(new Vector3(0f, H / 2f, (FZ1 - CW) / 2f), new Vector3(2f * CL + 0.4f, H + 0.6f, FZ1 + CW + 0.4f));
            return arrival;
        }

        // ---------- Trasteros y perista ----------

        /// <summary>Puerta de los trasteros en la pared oeste del vestíbulo de T2: el almacén del jugador (<see cref="Warehouse"/>).</summary>
        static void LobbyStorage(Transform lobby)
        {
            float x = -4.98f, z = -1.6f;
            var steel = Mat("AceroOscuro", new Color(0.32f, 0.33f, 0.35f));
            Box("PuertaTrasteros", lobby, new Vector3(x + 0.03f, LobbyFloor + 1.05f, z), new Vector3(0.05f, 2.1f, 0.95f), Mat("PuertaTrasteros", new Color(0.45f, 0.47f, 0.5f)), collider: false);
            Box("RejillaTrasteros", lobby, new Vector3(x + 0.06f, LobbyFloor + 1.7f, z), new Vector3(0.01f, 0.35f, 0.6f), steel, collider: false);
            Box("Cerradura", lobby, new Vector3(x + 0.07f, LobbyFloor + 1.0f, z + 0.35f), new Vector3(0.03f, 0.12f, 0.06f), steel, collider: false);
            WallSign(lobby, "CartelTrasteros", new[] { "TRASTEROS" }, new Vector3(x + 0.03f, LobbyFloor + 2.35f, z), Vector3.right, 0.9f, maxHeight: 0.22f);
            var go = Node(lobby, "Trastero_Jugador", new Vector3(x + 0.7f, LobbyFloor, z));
            go.gameObject.AddComponent<Warehouse>();
            go.gameObject.AddComponent<MapBlip>().Configure(MapIcon.Warehouse, "Trastero");
        }

        /// <summary>El perista en la entrada del desguace: compra lo robado, armas y mercancía.</summary>
        static void BuildUnderworld(Transform world)
        {
            var root = Node(world, "Perista_Desguace", new Vector3(-181f, 0f, -334.6f));
            var post = Node(root, "PuestoPerista", Vector3.zero, 0f);
            var counter = Node(root, "Mostrador", Vector3.zero).gameObject.AddComponent<BuyerCounter>();
            counter.Configure(BuyerKind.Fence, "Perista", post, 2.2f);
            counter.gameObject.AddComponent<MapBlip>().Configure(MapIcon.Fence, "Perista");
            // Su rincón: una mesa plegable con una caja y una silla de camping, a la sombra de la caseta.
            var m = PrepareTrapMats();
            Box("MesaPerista", root, new Vector3(1.1f, 0.36f, -0.3f), new Vector3(1.1f, 0.72f, 0.6f), m.Plastic);
            Box("CajaPerista", root, new Vector3(1.0f, 0.86f, -0.3f), new Vector3(0.45f, 0.28f, 0.35f), m.Cardboard, collider: false);
            if (farInteriors)
            {
                // Sin sol (ver GameLayers.FarInterior): solo sus bombillas y la luz ambiente.
                foreach (var t in farInteriors.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = GameLayers.FarInterior;
                MarkStatic(farInteriors); // los pisos trap (fuera de "Mundo") también van al static batching
            }
            Debug.Log($"[GTAChiraq] Trap houses: {trapHouseCount} casas y {trapFlatCount} pisos.");
        }
    }
}
