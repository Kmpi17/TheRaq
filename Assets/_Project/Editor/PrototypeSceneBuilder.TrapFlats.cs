using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Base común de los pisos trap (2026-12-07, épica «Pisos trap más grandes y por tipos»): la planta de 22 × 18 m con
    /// pasillo central y tres cuartos a cada lado, las ayudas de luz (principal con sombras, pequeñas sin sombras,
    /// ventanas falsas) y el reparto de los cuatro pisos, uno por tipo, entre los bloques de las bandas enemigas.
    /// Lo propio de cada tipo va en su archivo (<c>PrototypeSceneBuilder.TrapFlat&lt;Tipo&gt;.cs</c>): su distribución
    /// (<see cref="FlatLayout"/>) y lo que pone dentro a partir de un <see cref="FlatBuild"/>.
    /// <code>
    ///            fachada (ventanas)
    ///   +----------+-----+----------+  z = 20
    ///   | cuarto 3 ]     [ cuarto 6 |
    ///   +----------+  P  +----------+
    ///   | cuarto 2 ]  A  [ cuarto 5 |
    ///   +----------+  S  +----------+
    ///   | cuarto 1 ]  .  [ cuarto 4 |
    ///   +----------+--O--+----------+  z = 2
    ///  x = −11        puerta        x = 11
    /// </code>
    /// Diseño en <c>Editor/Docs/trap-houses.md</c>.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const float FlatH = 3f;                        // alto del piso
        const float FlatHalfX = 11f;                   // 22 m de ancho
        const float FlatZ0 = 2f, FlatZ1 = 20f;         // 18 m de fondo, detrás del pasillo del edificio
        const float FlatHallHalf = 1.75f;              // pasillo de 3.5 m
        const float FlatWallT = 0.15f;
        const float FlatRoomDepth = (FlatZ1 - FlatZ0) / 3f;
        const float FlatDoorSwing = 118f;              // la hoja reventada acaba contra la pared del pasillo del piso
        const float FlatLampY = 1.95f;                 // altura de la luz principal: más arriba quema el techo
        const int NotWalkableArea = 1;                 // área «Not Walkable» de la malla
        const int MediumShadowTier = 1;                // 512 px por cara en el atlas de sombras

        /// <summary>La distribución que pide cada tipo sobre la planta común.</summary>
        sealed class FlatLayout
        {
            /// <summary>En espejo: los cuartos 1–3 salen al este y los 4–6 al oeste.</summary>
            public bool Mirror;
            /// <summary>Cuartos unidos sin pared con el siguiente (2 = el 2 con el 3). Valen 1, 2, 4 y 5.</summary>
            public int[] Joined = new int[0];
            /// <summary>Pasos de 1.8 m de un cuarto al siguiente, con su distancia (centro) a la pared del pasillo.</summary>
            public (int room, float fromHall)[] Passes = new (int, float)[0];
            /// <summary>Cuánto se corre hacia la fachada el vano al pasillo de cada cuarto (0: centrado).</summary>
            public float[] DoorShift = new float[6];
            public Material Wall, Floor;
            /// <summary>Con qué se tapan las ventanas (papel de plata, cartón); null: dan luz según la hora.</summary>
            public Material WindowCover;
        }

        enum FlatLamp { Bulb, Tube, Shade }

        /// <summary>
        /// Un piso a medio construir: lo que recibe cada tipo para poner sus cuartos. Las coordenadas son las del plano
        /// (cuartos 1–3 en x negativa, 4–6 en x positiva); <see cref="P"/> y <see cref="Yaw"/> las llevan al espejo.
        /// </summary>
        sealed class FlatBuild
        {
            public TrapFlatKind Kind;
            /// <summary>Solo en la vivienda: deteriorada en vez de limpia.</summary>
            public bool Worn;
            public int Tier;
            public FlatLayout Layout;
            public TrapMats M;
            public System.Random Rng;
            public TrapHouse House;
            /// <summary>Aquí van muebles, luces, puestos y sitios: todo collider de aquí corta la malla (<see cref="SealFurniture"/>).</summary>
            public Transform Content;
            /// <summary>Los espacios del piso ya en su sitio (con el espejo): el pasillo, el primero.</summary>
            public Rect[] Spaces;
            public readonly List<NpcSpot> Posts = new();
            public readonly List<OccupantRole> Roles = new();
            public readonly List<LootContainer> Loot = new();

            float Side => Layout.Mirror ? -1f : 1f;

            public Vector3 P(float x, float y, float z) => new(x * Side, y, z);
            public float Yaw(float yaw) => Layout.Mirror ? 360f - yaw : yaw;
            /// <summary>Dirección del plano (la normal de una pared) llevada al espejo.</summary>
            public Vector3 Dir(Vector3 plan) => new(plan.x * Side, plan.y, plan.z);

            public void Post(OccupantRole role, float x, float z, float yaw, NpcActivity activity)
                => PostAt(Content, Posts, Roles, role, P(x, 0f, z), Yaw(yaw), activity);

            /// <summary>Puesto de trabajo con recorrido (<see cref="WorkRound"/>): va a cada parada por orden y vuelve al puesto. De pie, no sentado.</summary>
            public void WorkPost(OccupantRole role, float x, float z, float yaw, NpcActivity activity, params (float x, float z, float yaw)[] stops)
            {
                Post(role, x, z, yaw, activity);
                var nodes = new Transform[stops.Length];
                for (int i = 0; i < stops.Length; i++)
                    nodes[i] = Node(Content, $"Parada_{role}_{i + 1}", P(stops[i].x, 0f, stops[i].z), Yaw(stops[i].yaw));
                Posts[^1].gameObject.AddComponent<WorkRound>().Configure(nodes);
            }

            /// <summary>Sitio que registrar: (x, z) es donde se pone el jugador y <paramref name="hands"/>, el punto de las manos (del plano).</summary>
            public void Search(string name, float x, float z, Vector3 hands, LootSpot spot)
                => LootAt(Content, House, Loot, name, P(x, 0f, z), P(hands.x, hands.y, hands.z), spot, Tier);
        }

        /// <summary>Un cuarto (1–6) en el plano, sin espejo: x, z de pared a pared.</summary>
        static Rect FlatRoom(int room)
        {
            int row = (room - 1) % 3;
            float z0 = FlatZ0 + row * FlatRoomDepth + (row > 0 ? FlatWallT / 2f : 0f);
            float z1 = FlatZ0 + (row + 1) * FlatRoomDepth - (row < 2 ? FlatWallT / 2f : 0f);
            float inner = FlatHallHalf + FlatWallT;
            return room <= 3 ? Rect.MinMaxRect(-FlatHalfX, z0, -inner, z1) : Rect.MinMaxRect(inner, z0, FlatHalfX, z1);
        }

        static Rect MirrorRect(Rect r, bool mirror) => mirror ? Rect.MinMaxRect(-r.xMax, r.yMin, -r.xMin, r.yMax) : r;

        // ---------- Qué piso va en cada bloque ----------

        sealed class FlatCandidate
        {
            public Transform Root;
            public float PortalX, S;
            public Vector3 Position;
            public Faction Gang;
            /// <summary>Le toca por su posición; los demás solo valen si a la banda no le queda otro.</summary>
            public bool Preferred;
        }

        // Por orden de construcción (del barrio de casas hacia el norte): lo más fácil, lo más cerca del inicio.
        static readonly (TrapFlatKind kind, string name, int tier)[] FlatPlans =
        {
            (TrapFlatKind.Home, "Piso 3B", 1),
            (TrapFlatKind.Grow, "Piso 2A", 2),
            (TrapFlatKind.Activity, "Piso 3D", 2),
            (TrapFlatKind.Warehouse, "Piso 2C", 3),
        };

        static readonly List<FlatCandidate> flatCandidates = new();

        /// <summary>Apunta el portal de un bloque de 3 pisos si está en territorio enemigo; los pisos se reparten al final (<see cref="BuildTrapFlats"/>).</summary>
        static void OfferTrapFlat(Transform root, float portalX, float s)
        {
            var p = root.TransformPoint(new Vector3(portalX, 0f, s));
            var gang = FactionCatalog.TerritoryAt(p);
            if (gang == Faction.None || !FactionCatalog.Hostile(gang, FactionCatalog.PlayerFaction)) return;
            flatCandidates.Add(new FlatCandidate
            {
                Root = root, PortalX = portalX, S = s, Position = p, Gang = gang,
                Preferred = new System.Random(PositionHash(p, 131)).NextDouble() <= 0.6,
            });
        }

        /// <summary>Un bloque por banda enemiga; si a alguna le falta bloque, otra tiene dos.</summary>
        static List<FlatCandidate> PickFlatBlocks()
        {
            var byGang = flatCandidates.GroupBy(c => c.Gang).Select(g => g.OrderByDescending(c => c.Preferred).ToList()).ToList(); // orden estable
            var picked = new List<FlatCandidate>();
            for (int round = 0; picked.Count < MaxTrapFlats && byGang.Any(g => g.Count > round); round++)
                picked.AddRange(byGang.Where(g => g.Count > round).Select(g => g[round]).Take(MaxTrapFlats - picked.Count).ToList());
            return picked.OrderBy(c => flatCandidates.IndexOf(c)).ToList();
        }

        static void BuildTrapFlats()
        {
            var blocks = PickFlatBlocks();
            if (blocks.Count < MaxTrapFlats)
                throw new System.InvalidOperationException($"Solo hay {blocks.Count} bloques de bandas enemigas para {MaxTrapFlats} pisos trap.");
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                var (kind, name, tier) = FlatPlans[i];
                var spec = new TrapSpec
                {
                    Id = $"piso_{Mathf.RoundToInt(b.Position.x)}_{Mathf.RoundToInt(b.Position.z)}",
                    Name = name, Faction = b.Gang, Tier = tier, Variant = i % 2, Seed = PositionHash(b.Position, 211),
                };
                trapFlatCount++;
                TrapApartmentEntrance(b.Root, spec, kind, b.PortalX, b.S);
            }
        }

        /// <summary>
        /// ¿Sale deteriorada la vivienda? Mitad y mitad cada vez que se genera la escena; <c>-vivienda limpia</c> o
        /// <c>-vivienda deteriorada</c> en la línea de órdenes la fuerza (capturas y pruebas de los dos acabados).
        /// </summary>
        static bool RollWornHome()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-vivienda");
            if (i < 0 || i + 1 >= args.Length) return new System.Random().NextDouble() < 0.5;
            return args[i + 1] switch
            {
                "limpia" => false,
                "deteriorada" => true,
                _ => throw new System.ArgumentException($"-vivienda {args[i + 1]}: solo vale limpia o deteriorada."),
            };
        }

        // ---------- La planta ----------

        /// <summary>
        /// El piso entero dentro de <paramref name="root"/> (detrás de la puerta del pasillo del edificio): la obra, las
        /// ventanas y lo que ponga su tipo. Devuelve lo construido para configurar la <see cref="TrapHouse"/>.
        /// </summary>
        static FlatBuild BuildFlat(Transform root, TrapHouse house, TrapFlatKind kind, int tier, TrapMats m, System.Random rng)
        {
            bool worn = kind == TrapFlatKind.Home && RollWornHome();
            var layout = kind switch
            {
                TrapFlatKind.Grow => GrowFlatLayout(m),
                TrapFlatKind.Warehouse => WarehouseFlatLayout(m),
                TrapFlatKind.Home => HomeFlatLayout(m, worn),
                _ => ActivityFlatLayout(m),
            };
            var flat = Node(root, $"Piso_{kind}{(worn ? "_Deteriorado" : "")}", Vector3.zero);
            var passages = FlatShell(Node(flat, "Obra", Vector3.zero), layout, m);
            var rooms = Enumerable.Range(1, 6).Select(n => MirrorRect(FlatRoom(n), layout.Mirror)).ToArray();
            var build = new FlatBuild
            {
                Kind = kind, Worn = worn, Tier = tier, Layout = layout, M = m, Rng = rng, House = house,
                Content = Node(flat, "Contenido", Vector3.zero), Spaces = FlatSpaces(layout, rooms),
            };
            FlatFacadeWindows(build);
            switch (kind)
            {
                case TrapFlatKind.Grow: FurnishGrowFlat(build); break;
                case TrapFlatKind.Warehouse: FurnishWarehouseFlat(build); break;
                case TrapFlatKind.Home: FurnishHomeFlat(build); break;
                default: FurnishActivityFlat(build); break;
            }
            SealFurniture(build.Content);
            root.gameObject.AddComponent<TrapFlat>().Configure(kind, worn, rooms, build.Spaces, passages, flat.GetComponentsInChildren<Light>(true));
            return build;
        }

        /// <summary>El pasillo y los cuartos, con los unidos en un solo rectángulo.</summary>
        static Rect[] FlatSpaces(FlatLayout layout, Rect[] rooms)
        {
            var spaces = new List<Rect> { Rect.MinMaxRect(-FlatHallHalf, FlatZ0, FlatHallHalf, FlatZ1) };
            for (int n = 1; n <= 6; n++)
            {
                var r = rooms[n - 1];
                if (n != 1 && n != 4 && layout.Joined.Contains(n - 1))
                    spaces[^1] = Rect.MinMaxRect(r.xMin, spaces[^1].yMin, r.xMax, r.yMax);
                else spaces.Add(r);
            }
            return spaces.ToArray();
        }

        /// <summary>Suelo, techo, paredes, vanos y pasos. Devuelve todos los pasos (la puerta del piso, el primero).</summary>
        static TrapFlat.Passage[] FlatShell(Transform shell, FlatLayout layout, TrapMats m)
        {
            float side = layout.Mirror ? -1f : 1f, depth = FlatZ1 - FlatZ0, midZ = (FlatZ0 + FlatZ1) / 2f;
            // El suelo empieza donde acaba el del pasillo del edificio: si se solapan, parpadean. Con la textura en metros
            // (en una caja normal se estiraba a todo el piso y salían bandas borrosas).
            TexturedBox("Suelo", shell, new Vector3(0f, -0.1f, midZ + 0.1f), new Vector3(2f * FlatHalfX + 0.4f, 0.2f, depth + 0.2f), layout.Floor, Vector2.one * ProceduralTextures.FloorTileSize);
            Box("Techo", shell, new Vector3(0f, FlatH + 0.1f, midZ + 0.1f), new Vector3(2f * FlatHalfX + 0.4f, 0.2f, depth + 0.2f), m.Ceiling);
            foreach (float e in new[] { -1f, 1f })
                Box("ParedLado", shell, new Vector3(e * (FlatHalfX + 0.1f), FlatH / 2f, midZ + 0.1f), new Vector3(0.2f, FlatH, depth + 0.2f), layout.Wall);
            Box("ParedFondo", shell, new Vector3(0f, FlatH / 2f, FlatZ1 + 0.1f), new Vector3(2f * FlatHalfX, FlatH, 0.2f), layout.Wall);
            // La pared de la entrada es la del pasillo del edificio: por dentro, una capa con la pintura del piso.
            const float skin = 0.02f;
            float doorHalf = TrapDoorW / 2f;
            foreach (float e in new[] { -1f, 1f })
                Box("PinturaEntrada", shell, new Vector3(e * (FlatHalfX + doorHalf) / 2f, FlatH / 2f, FlatZ0 + skin / 2f), new Vector3(FlatHalfX - doorHalf, FlatH, skin), layout.Wall, collider: false);
            Box("PinturaEntrada", shell, new Vector3(0f, (TrapLintel + FlatH) / 2f, FlatZ0 + skin / 2f), new Vector3(TrapDoorW, FlatH - TrapLintel, skin), layout.Wall, collider: false);

            var passages = new List<TrapFlat.Passage>
            {
                new() { name = "PuertaPiso", center = new Vector3(0f, 0f, FlatZ0 - 0.1f), direction = Vector3.forward, width = TrapDoorW },
            };

            // Un tabique de a hasta b (a lo largo de x o de z) con vanos de 1.8 × 2.4 m centrados en gaps.
            void Partition(float at, float a, float b, bool alongZ, IEnumerable<(string name, float center)> gaps)
            {
                void Piece(string name, float from, float to, float y0)
                {
                    if (to - from < 0.01f) return;
                    float mid = (from + to) / 2f, y = (y0 + FlatH) / 2f, h = FlatH - y0;
                    Box(name, shell, alongZ ? new Vector3(at, y, mid) : new Vector3(mid, y, at),
                        alongZ ? new Vector3(FlatWallT, h, to - from) : new Vector3(to - from, h, FlatWallT), layout.Wall);
                }
                float done = a;
                foreach (var (name, center) in gaps.OrderBy(g => g.center))
                {
                    float g0 = center - TrapPassW / 2f, g1 = center + TrapPassW / 2f;
                    if (g0 < done || g1 > b) throw new System.InvalidOperationException($"{name}: no cabe en su pared.");
                    Piece("Tabique", done, g0, 0f);
                    Piece("Dintel", g0, g1, TrapLintel);
                    passages.Add(new TrapFlat.Passage
                    {
                        name = name, width = TrapPassW,
                        center = alongZ ? new Vector3(at, 0f, center) : new Vector3(center, 0f, at),
                        direction = alongZ ? Vector3.right : Vector3.forward,
                    });
                    done = g1;
                }
                Piece("Tabique", done, b, 0f);
            }

            foreach (int first in new[] { 1, 4 })
            {
                float e = (first == 1 ? -1f : 1f) * side;
                Partition(e * (FlatHallHalf + FlatWallT / 2f), FlatZ0, FlatZ1, true, Enumerable.Range(first, 3)
                    .Select(n => ($"Vano_{n}", FlatZ0 + ((n - 1) % 3 + 0.5f) * FlatRoomDepth + layout.DoorShift[n - 1])));
                foreach (int n in new[] { first, first + 1 })
                {
                    if (layout.Joined.Contains(n)) continue;
                    float inner = FlatHallHalf + FlatWallT;
                    Partition(FlatZ0 + ((n - 1) % 3 + 1) * FlatRoomDepth, e > 0f ? inner : -FlatHalfX, e > 0f ? FlatHalfX : -inner, false,
                        layout.Passes.Where(p => p.room == n).Select(p => ($"Paso_{n}_{n + 1}", e * (inner + p.fromHall))));
                }
            }
            return passages.ToArray();
        }

        /// <summary>
        /// Los muebles con collider cortan la malla. El agente sube escalones de hasta 0.75 m, así que una mesa o una caja
        /// fuerte eran para él un escalón: el camino pasaba por encima y el jugador y los NPC se atascaban contra el mueble.
        /// </summary>
        static void SealFurniture(Transform content)
        {
            foreach (var c in content.GetComponentsInChildren<Collider>(true))
            {
                if (c.GetComponent<NavMeshModifier>()) continue;
                var modifier = c.gameObject.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = NotWalkableArea;
            }
        }

        // ---------- Luz ----------

        /// <summary>
        /// Pieza que brilla sola (bombilla, tubo, pantalla, cristal): color base negro, para que la luz que tiene al lado
        /// no la queme. Con <paramref name="glow"/> por debajo de 1 se ve su color y no un blanco sin detalle.
        /// </summary>
        static Material GlowMat(string name, Color glow)
        {
            var material = EmissiveMat(name, Color.black, 0f);
            material.SetColor("_EmissionColor", glow);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void NoShadow(GameObject lampPart) => lampPart.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        /// <summary>
        /// Luz principal con sombras y su lámpara a la vista, colgada del techo en (x, z) del plano: bombilla desnuda o
        /// tubo. Las sombras hacen que no atraviese las paredes; la lámpara no da sombra, porque taparía su propia luz.
        /// </summary>
        static Light FlatCeilingLight(FlatBuild f, float x, float z, FlatLamp lamp, Color color, float intensity, bool tubeAlongZ = false)
        {
            var node = Node(f.Content, "LuzPrincipal", f.P(x, 0f, z), tubeAlongZ ? 0f : 90f);
            FlatLampBody(f, node, lamp, color);
            return FlatMainLight(node, color, intensity);
        }

        /// <summary>La lámpara sola (bombilla desnuda, tubo o pantalla de tela), colgada del techo, sin luz y sin dar sombra.</summary>
        static void FlatLampBody(FlatBuild f, Transform node, FlatLamp lamp, Color color)
        {
            string tone = ColorUtility.ToHtmlStringRGB(color);
            if (lamp == FlatLamp.Shade)
            {
                const float shadeY = FlatLampY + 0.4f;
                NoShadow(Strut("Cable", node, new Vector3(0f, FlatH, 0f), new Vector3(0f, shadeY, 0f), 0.02f, f.M.Black));
                NoShadow(Primitive(PrimitiveType.Cylinder, "PantallaTecho", node, new Vector3(0f, shadeY, 0f), new Vector3(0.5f, 0.12f, 0.5f), GlowMat($"PantallaTecho_{tone}", color * 0.75f), keepCollider: false));
            }
            else if (lamp == FlatLamp.Bulb)
            {
                const float bulbY = FlatLampY + 0.35f;
                NoShadow(Strut("Cable", node, new Vector3(0f, FlatH, 0f), new Vector3(0f, bulbY + 0.05f, 0f), 0.012f, f.M.Black));
                NoShadow(Primitive(PrimitiveType.Sphere, "Bombilla", node, new Vector3(0f, bulbY, 0f), Vector3.one * 0.12f, GlowMat($"BombillaPiso_{tone}", color), keepCollider: false));
            }
            else
            {
                const float tubeY = FlatLampY + 0.45f;
                foreach (float e in new[] { -0.5f, 0.5f })
                    NoShadow(Strut("Cadena", node, new Vector3(0f, FlatH, e), new Vector3(0f, tubeY + 0.08f, e), 0.012f, f.M.Steel));
                NoShadow(Box("Regleta", node, new Vector3(0f, tubeY + 0.06f, 0f), new Vector3(0.2f, 0.05f, 1.3f), f.M.Steel, collider: false));
                NoShadow(Box("Tubo", node, new Vector3(0f, tubeY, 0f), new Vector3(0.07f, 0.07f, 1.2f), GlowMat($"TuboPiso_{tone}", color), collider: false));
            }
        }

        /// <summary>
        /// La luz principal sola, con sombras, a <see cref="FlatLampY"/> sobre <paramref name="node"/>. La lámpara la pone
        /// quien llama, justo encima y sin dar sombra (<see cref="NoShadow"/>).
        /// </summary>
        static Light FlatMainLight(Transform node, Color color, float intensity)
        {
            var light = FlatLight(node, new Vector3(0f, FlatLampY, 0f), color, intensity, 11f);
            light.shadows = LightShadows.Hard;
            var data = new SerializedObject(light.gameObject.AddComponent<UniversalAdditionalLightData>());
            data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = MediumShadowTier;
            data.ApplyModifiedPropertiesWithoutUndo();
            return light;
        }

        /// <summary>La luz principal de un cuarto (1–6), en su centro. Un espacio de dos cuartos unidos lleva las dos.</summary>
        static Light FlatRoomLight(FlatBuild f, int room, FlatLamp lamp, Color color, float intensity = 2.8f)
        {
            var c = FlatRoom(room).center;
            return FlatCeilingLight(f, c.x, c.y, lamp, color, intensity);
        }

        /// <summary>Las dos luces del pasillo del piso.</summary>
        static void FlatHallLights(FlatBuild f, FlatLamp lamp, Color color, float intensity = 1.5f)
        {
            foreach (float k in new[] { 0.25f, 0.75f })
                FlatCeilingLight(f, 0f, Mathf.Lerp(FlatZ0, FlatZ1, k), lamp, color, intensity, tubeAlongZ: true);
        }

        /// <summary>
        /// Luz pequeña sin sombras (lámpara de pie, tele, vela, tira LED) en <paramref name="at"/> (local, ya con el
        /// espejo), a menos de 0.6 m de la pieza que la da. El alcance se recorta para que no salga de su espacio.
        /// </summary>
        static Light FlatSmallLight(FlatBuild f, Vector3 at, Color color, float intensity, float range = 3.5f)
        {
            foreach (var s in f.Spaces)
            {
                if (!s.Contains(new Vector2(at.x, at.z))) continue;
                // Solo las paredes que dan a otro sitio: detrás de las laterales y de la fachada no hay nada.
                if (s.xMin > -FlatHalfX + 0.01f) range = Mathf.Min(range, at.x - s.xMin);
                if (s.xMax < FlatHalfX - 0.01f) range = Mathf.Min(range, s.xMax - at.x);
                range = Mathf.Min(range, at.z - s.yMin);
                if (s.yMax < FlatZ1 - 0.01f) range = Mathf.Min(range, s.yMax - at.z);
            }
            return FlatLight(f.Content, at, color, intensity, range);
        }

        static Light FlatLight(Transform parent, Vector3 at, Color color, float intensity, float range)
        {
            PointLight(parent, at, color, range, intensity);
            return parent.GetChild(parent.childCount - 1).GetComponent<Light>();
        }

        // ---------- Ventanas ----------

        /// <summary>Ventanas de la fachada: dos en el cuarto 3, dos en el 6 y una al fondo del pasillo.</summary>
        static void FlatFacadeWindows(FlatBuild f)
        {
            foreach (float x in new[] { -8.6f, -4.3f, 0f, 4.3f, 8.6f })
                FlatWindow(f, new Vector3(x, 1.6f, FlatZ1), Vector3.back);
        }

        /// <summary>
        /// Ventana falsa en el punto <paramref name="wall"/> de una pared del plano, con su marco. Da luz según la hora
        /// (<see cref="WindowGlow"/>) o, si el tipo las lleva tapadas (<see cref="FlatLayout.WindowCover"/>), ninguna.
        /// </summary>
        static void FlatWindow(FlatBuild f, Vector3 wall, Vector3 normal)
        {
            const float w = 1.4f, h = 1.2f, bar = 0.07f;
            var node = Node(f.Content, "Ventana", f.P(wall.x, wall.y, wall.z));
            node.localRotation = Quaternion.LookRotation(f.Dir(normal)); // +Z, hacia dentro del cuarto
            foreach (float e in new[] { -1f, 1f })
            {
                Box("Marco", node, new Vector3(e * (w + bar) / 2f, 0f, 0.03f), new Vector3(bar, h + 2f * bar, 0.06f), f.M.DarkWood, collider: false);
                Box("Marco", node, new Vector3(0f, e * (h + bar) / 2f, 0.03f), new Vector3(w, bar, 0.06f), f.M.DarkWood, collider: false);
            }
            if (f.Layout.WindowCover)
            {
                Box("VentanaTapada", node, new Vector3(0f, 0f, 0.02f), new Vector3(w, h, 0.02f), f.Layout.WindowCover, collider: false);
                return;
            }
            Box("Travesano", node, new Vector3(0f, 0f, 0.03f), new Vector3(w, 0.05f, 0.04f), f.M.DarkWood, collider: false);
            var glass = Box("Cristal", node, new Vector3(0f, 0f, 0.01f), new Vector3(w, h, 0.02f), GlowMat("CristalPisoTrap", WindowGlow.Day), collider: false);
            // Un foco muy abierto hacia dentro: con una luz puntual salía un cerco en la propia pared de la ventana.
            var light = FlatSmallLight(f, f.P(wall.x, wall.y, wall.z) + f.Dir(normal) * 0.1f, WindowGlow.Day / WindowGlow.Day.maxColorComponent, 1.2f);
            light.type = LightType.Spot;
            light.spotAngle = 140f;
            light.innerSpotAngle = 60f;
            light.transform.localRotation = node.localRotation;
            glass.AddComponent<WindowGlow>().Configure(light);
        }

        // ---------- Piezas sueltas ----------

        /// <summary>Algo plano colgado en la pared (póster, foto, calendario).</summary>
        static void Poster(Transform parent, Vector3 wallPoint, Vector3 normal, Material mat, float w, float h, System.Random rng)
        {
            var p = Box("Poster", parent, wallPoint + normal * 0.015f, Vector3.one, mat, collider: false);
            p.transform.localRotation = Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, Range(rng, -4f, 4f));
            p.transform.localScale = new Vector3(w, h, 0.01f);
        }

        /// <summary>Un punto del suelo de un cuarto del plano, a 1 m o más de sus paredes.</summary>
        static Vector3 RandomFloor(FlatBuild f, int room)
        {
            var r = FlatRoom(room);
            return f.P(Range(f.Rng, r.xMin + 1f, r.xMax - 1f), 0f, Range(f.Rng, r.yMin + 1f, r.yMax - 1f));
        }
    }
}
