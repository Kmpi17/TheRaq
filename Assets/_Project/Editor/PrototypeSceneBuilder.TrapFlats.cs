using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Variedad en los pisos trap (2026-12-02, petición del usuario: «apartamentos con distribuciones interiores diferentes
    /// … diferentes estados de conservación … decoración que refleje la personalidad de sus ocupantes … que no parezcan
    /// copias»). Cada piso tiene:
    /// <list type="bullet">
    /// <item>una <b>distribución</b>: la de siempre (salón, cocina abierta, dormitorio y baño; en espejo según la variante)
    /// o la de <b>pasillo</b> (<see cref="RailroadFlat"/>: pasillo central de 2 m con seis cuartos a los lados: salón,
    /// cocina, trastero, baño, dormitorio y el cuarto del jefe);</item>
    /// <item>un <b>estilo</b> según quién lo usa (<see cref="TrapFlatStyle"/>): almacén de la banda, piso donde vive gente,
    /// laboratorio o piso okupa medio abandonado. Cambia la pintura y el suelo, lo que hay colgado en las paredes, unos
    /// cuantos muebles en sitios libres de cada distribución (<c>slots</c>, siempre contra la pared para no cortar la malla)
    /// y la luz.</item>
    /// </list>
    /// Diseño en <c>Editor/Docs/trap-houses.md</c>.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Quién usa el piso y cómo está.</summary>
        enum TrapFlatStyle
        {
            /// <summary>Almacén de la banda: cajas apiladas, bolsas de deporte, palés; paredes sucias.</summary>
            Stash,
            /// <summary>Vive gente: pintura limpia, alfombra, lámpara, fotos, zapatillas; la trap es un cuarto.</summary>
            LivedIn,
            /// <summary>Laboratorio: plásticos en las paredes, ventanas tapadas con papel de plata, mesas, ventiladores.</summary>
            Lab,
            /// <summary>Okupa, medio abandonado: ladrillo a la vista, manchas de humedad, techo caído, velas.</summary>
            Squat,
        }

        /// <summary>El estilo de cada piso (por orden): los tres primeros, distintos; la variante desempata.</summary>
        static TrapFlatStyle FlatStyleFor(int flatIndex, int variant)
        {
            int i = Mathf.Max(0, flatIndex - 1);
            return (TrapFlatStyle)((i + (i >= 2 && variant == 1 ? 1 : 0)) % 4);
        }

        /// <summary>El segundo piso de la lista va con la distribución de pasillo; los demás, con la de siempre.</summary>
        static bool FlatIsRailroad(int flatIndex) => flatIndex % 3 == 2;

        /// <summary>Pintura y suelo del piso según su estilo.</summary>
        static (Material wall, Material floor) FlatStyleMats(TrapMats m, TrapFlatStyle style, int index)
        {
            return style switch
            {
                TrapFlatStyle.LivedIn => (Mat("ParedPisoHabitado", index % 2 == 0 ? new Color(0.74f, 0.68f, 0.56f) : new Color(0.6f, 0.68f, 0.72f)),
                    TexturedMat("TarimaTrap", ProceduralTextures.FloorTiles("TarimaTrap", new Color(0.42f, 0.3f, 0.2f), new Color(0.36f, 0.26f, 0.17f), 919))),
                TrapFlatStyle.Lab => (Mat("ParedLab", new Color(0.78f, 0.79f, 0.76f)), m.Floor),
                TrapFlatStyle.Squat => (m.Dirty, TexturedMat("SueloLevantado", ProceduralTextures.FloorTiles("SueloLevantado", new Color(0.3f, 0.27f, 0.23f), new Color(0.22f, 0.2f, 0.17f), 931))),
                _ => TrapRoomMats(m, index % 4, index % 3, true),
            };
        }

        // ---------- Distribución de pasillo ----------

        /// <summary>
        /// Piso de pasillo (13.6 × 12 m, 3 m de alto): pasillo central de 2 m desde la puerta hasta la fachada y seis cuartos
        /// con vanos de 1.8 m (reglas de la malla). Oeste: salón, trastero y baño; este: cocina, dormitorio y el cuarto del
        /// jefe con la caja fuerte. Apunta en <paramref name="floorSlots"/> y <paramref name="wallSpots"/> los sitios libres para el estilo.
        /// </summary>
        static void RailroadFlat(Transform flat, TrapMats m, TrapHouse house, List<NpcSpot> posts, List<OccupantRole> roles, List<LootContainer> loot,
            int tier, float sx, Material wall, System.Random rng, List<(Vector3 pos, float yaw)> floorSlots, List<(Vector3 pos, Vector3 normal)> wallSpots)
        {
            const float H = 3f, FX = 6.8f, FZ0 = 2.0f, FZ1 = 13.8f, HW = 1.0f, T = 0.12f;
            Vector3 Q(float x, float y, float z) => new(x * sx, y, z);
            float Yw(float yaw) => sx > 0f ? yaw : 360f - yaw;

            // Paredes: a lo largo de z en x (con huecos) y a lo largo de x en z.
            void WallZ(float x, float z0, float z1)
            {
                if (z1 - z0 < 0.05f) return;
                Box("Tabique", flat, Q(x, H / 2f, (z0 + z1) / 2f), new Vector3(T, H, z1 - z0), wall);
            }
            void LintelZ(float x, float z0, float z1) => Box("Dintel", flat, Q(x, (TrapLintel + H) / 2f, (z0 + z1) / 2f), new Vector3(T, H - TrapLintel, z1 - z0), wall);
            void WallX(float z, float x0, float x1)
            {
                float a = Mathf.Min(x0, x1), b = Mathf.Max(x0, x1);
                Box("Tabique", flat, Q((a + b) / 2f, H / 2f, z), new Vector3(b - a, H, T), wall);
            }
            // Pasillo: paredes en x = ±1 con los vanos de cada cuarto.
            void HallSide(float x, (float a, float b)[] gaps)
            {
                float z = FZ0;
                foreach (var (a, b) in gaps)
                {
                    WallZ(x, z, a);
                    LintelZ(x, a, b);
                    z = b;
                }
                WallZ(x, z, FZ1);
            }
            HallSide(-HW, new[] { (3.4f, 5.2f), (8.3f, 10.1f), (10.75f, 12.55f) }); // salón, trastero, baño
            HallSide(HW, new[] { (2.6f, 4.8f), (7.4f, 9.2f), (11.0f, 12.8f) });  // cocina (más ancha), dormitorio, jefe
            WallX(7.8f, -FX, -HW);
            WallX(10.6f, -FX, -HW);
            WallX(6.4f, HW, FX);
            WallX(10.2f, HW, FX);
            Box("AlfombraPasillo", flat, Q(0f, 0.006f, (FZ0 + FZ1) / 2f), new Vector3(1.2f, 0.01f, FZ1 - FZ0 - 0.6f), m.Carpet, collider: false);

            // Salón (x −6.8…−1, z 2…7.8): sofá contra la pared de la entrada, mesa en medio, tele al fondo.
            OldCouch(flat, m, Q(-4.2f, 0f, 2.5f), Yw(0f), 2.4f);
            LootAt(flat, house, loot, "Sofa", Q(-4.2f, 0f, 3.5f), Q(-4.2f, 0.4f, 2.5f), LootSpot.Couch, tier);
            CountingTable(flat, m, Q(-4.2f, 0f, 5.0f), Yw(0f), true, rng);
            LootAt(flat, house, loot, "Mesa", Q(-4.2f, 0f, 6.1f), Q(-4.2f, 0.75f, 5.0f), LootSpot.Table, tier);
            TvCorner(flat, m, Q(-4.2f, 0f, 7.5f), Yw(180f));
            floorSlots.Add((Q(-6.45f, 0f, 4.2f), Yw(90f)));
            wallSpots.Add((Q(-FX, 1.7f, 3.4f), new Vector3(sx, 0f, 0f)));

            // Cocina (x 1…6.8, z 2…6.4): encimera y nevera en la pared este, mesa con silla.
            Box("Encimera", flat, Q(6.5f, 0.45f, 3.8f), new Vector3(0.6f, 0.9f, 3.4f), m.Wood);
            Box("EncimeraTapa", flat, Q(6.49f, 0.92f, 3.8f), new Vector3(0.62f, 0.04f, 3.4f), m.Steel, collider: false);
            TrapKitchenTop(flat, m, Q(6.5f, 0.94f, 2.9f), new Vector3(0f, 0f, 1f), 2, rng);
            Box("Nevera", flat, Q(6.4f, 0.88f, 5.95f), new Vector3(0.75f, 1.75f, 0.7f), m.White);
            LootAt(flat, house, loot, "Nevera", Q(5.2f, 0f, 5.7f), Q(6.0f, 1f, 5.9f), LootSpot.Fridge, tier);
            LootAt(flat, house, loot, "Cajon", Q(5.4f, 0f, 3.4f), Q(6.2f, 0.75f, 3.4f), LootSpot.Drawer, tier);
            Box("MesaCocina", flat, Q(3.6f, 0.38f, 3.4f), new Vector3(1.1f, 0.76f, 0.8f), m.DarkWood);
            Chair(flat, Q(3.6f, 0f, 2.6f), Yw(0f), m.DarkWood);
            floorSlots.Add((Q(1.6f, 0f, 5.6f), Yw(90f)));
            wallSpots.Add((Q(FX, 1.7f, 3.8f), new Vector3(-sx, 0f, 0f)));

            // Trastero (x −6.8…−1, z 7.8…10.6): lo que sea según el estilo (cajas de género o trastos); aquí, estanterías.
            Box("Estanteria", flat, Q(-6.5f, 1.0f, 9.2f), new Vector3(0.5f, 2.0f, 2.2f), m.Steel);
            for (int i = 0; i < 4; i++)
                Box("CajaEstante", flat, Q(-6.5f, 0.35f + (i % 2) * 0.9f, 8.5f + (i / 2) * 1.3f), new Vector3(0.45f, 0.4f, 0.55f), m.Cardboard, collider: false);
            LootAt(flat, house, loot, "Estanteria", Q(-4.9f, 0f, 9.2f), Q(-6.1f, 1.0f, 9.2f), LootSpot.Closet, tier);
            floorSlots.Add((Q(-3.2f, 0f, 10.25f), Yw(180f)));

            // Baño (x −6.8…−1, z 10.6…13.8).
            Box("SueloBano", flat, Q(-3.9f, 0.01f, 12.2f), new Vector3(5.7f, 0.02f, 3.1f), m.Tile, collider: false);
            Box("Vater", flat, Q(-6.45f, 0.22f, 13.2f), new Vector3(0.45f, 0.44f, 0.6f), m.White);
            Box("Cisterna", flat, Q(-6.65f, 0.65f, 13.2f), new Vector3(0.18f, 0.4f, 0.5f), m.White, collider: false);
            LootAt(flat, house, loot, "Cisterna", Q(-5.3f, 0f, 12.9f), Q(-6.6f, 0.8f, 13.2f), LootSpot.Stash, tier);
            Box("Lavabo", flat, Q(-4.6f, 0.8f, 13.6f), new Vector3(0.5f, 0.15f, 0.4f), m.White, collider: false);
            Box("Banera", flat, Q(-2.2f, 0.28f, 13.1f), new Vector3(1.7f, 0.56f, 0.75f), m.White);

            // Dormitorio (x 1…6.8, z 6.4…10.2).
            FloorMattress(flat, m, Q(4.2f, 0f, 8.0f), Yw(0f), rng);
            LootAt(flat, house, loot, "Colchon", Q(2.7f, 0f, 8.0f), Q(4.2f, 0.2f, 8.0f), LootSpot.Mattress, tier);
            Box("Armario", flat, Q(6.45f, 1.0f, 9.4f), new Vector3(0.6f, 2f, 1.2f), m.DarkWood);
            LootAt(flat, house, loot, "Armario", Q(5.4f, 0f, 9.4f), Q(6.1f, 1.1f, 9.4f), LootSpot.Closet, tier);
            wallSpots.Add((Q(FX, 1.6f, 8.0f), new Vector3(-sx, 0f, 0f)));

            // Cuarto del jefe (x 1…6.8, z 10.2…13.8): caja fuerte, mesa y su silla.
            FloorSafe(flat, m, Q(5.0f, 0f, 13.45f), Yw(180f));
            LootAt(flat, house, loot, "CajaFuerte", Q(5.0f, 0f, 12.3f), Q(5.0f, 0.5f, 12.9f), LootSpot.Safe, tier);
            Box("MesaJefe", flat, Q(3.2f, 0.38f, 13.2f), new Vector3(1.2f, 0.76f, 0.6f), m.DarkWood);
            Chair(flat, Q(3.2f, 0f, 12.4f), Yw(0f), m.DarkWood);
            wallSpots.Add((Q(FX, 1.6f, 12.0f), new Vector3(-sx, 0f, 0f)));

            // Ventanas falsas en la fachada (pared del fondo y los lados), tapadas.
            var windowGlow = EmissiveMat("VentanaPisoTrap", new Color(0.55f, 0.58f, 0.62f), 0.9f);
            foreach (var (pos, n) in new[] { (Q(-3.9f, 1.55f, FZ1 - 0.01f), Vector3.back), (Q(3.9f, 1.55f, FZ1 - 0.01f), Vector3.back),
                         (Q(-FX + 0.01f, 1.55f, 6.6f), new Vector3(sx, 0f, 0f)) })
            {
                var w = Box("Ventana", flat, pos, Vector3.one, windowGlow, collider: false);
                w.transform.localRotation = Quaternion.LookRotation(n);
                w.transform.localScale = new Vector3(1.3f, 1.1f, 0.02f);
                WindowBlanket(flat, m, pos, n, 1.0f, 1.0f, rng);
            }

            // Luces: fluorescente en el pasillo, bombillas en los cuartos.
            Box("Fluorescente", flat, Q(0f, H - 0.04f, 7.5f), new Vector3(0.18f, 0.06f, 1.2f), EmissiveMat("Fluorescente", new Color(0.92f, 0.97f, 1f), 2.2f), collider: false);
            PointLight(flat, Q(0f, H - 0.9f, 7.5f), new Color(0.9f, 0.96f, 1f), 7f, 0.9f);
            BareBulb(flat, m, Q(-4.0f, H, 4.4f), 1.3f, new Color(1f, 0.78f, 0.5f));
            BareBulb(flat, m, Q(3.8f, H, 4.0f), 1.0f, new Color(0.85f, 0.95f, 1f));
            BareBulb(flat, m, Q(-4.0f, H, 9.2f), 0.7f, new Color(1f, 0.78f, 0.5f));
            BareBulb(flat, m, Q(-4.0f, H, 12.2f), 0.5f, new Color(0.9f, 0.95f, 1f));
            BareBulb(flat, m, Q(3.8f, H, 8.3f), 0.8f, new Color(1f, 0.7f, 0.4f));
            BareBulb(flat, m, Q(3.8f, H, 12.0f), 0.9f, new Color(1f, 0.75f, 0.45f));
            TrapLitter(flat, m, rng, -0.5f, 0.5f, 3f, 12f, 0f, 5);

            // Gente (por orden: los primeros son los que salen en las casas pequeñas).
            PostAt(flat, posts, roles, OccupantRole.Guard, Q(0f, 0f, 3.2f), Yw(180f), NpcActivity.Hangout);          // mirando la puerta
            PostAt(flat, posts, roles, OccupantRole.Seller, Q(-2.0f, 0f, 4.3f), Yw(90f), NpcActivity.Sell);          // junto al vano del salón
            PostAt(flat, posts, roles, OccupantRole.Lounger, Q(-4.8f, 0f, 2.6f), Yw(0f), NpcActivity.Sit);           // en el sofá
            PostAt(flat, posts, roles, OccupantRole.Boss, Q(3.2f, 0f, 12.4f), Yw(0f), NpcActivity.Sit);              // en su cuarto
            PostAt(flat, posts, roles, OccupantRole.Guard, Q(0f, 0f, 12.6f), Yw(180f), NpcActivity.Hangout);         // al fondo del pasillo
            PostAt(flat, posts, roles, OccupantRole.Sleeper, Q(4.2f, 0f, 8.0f), Yw(0f), NpcActivity.Sit);           // durmiendo
            PostAt(flat, posts, roles, OccupantRole.Lounger, Q(3.6f, 0f, 2.6f), Yw(0f), NpcActivity.Sit);            // en la cocina
            PostAt(flat, posts, roles, OccupantRole.Guard, Q(-2.4f, 0f, 9.2f), Yw(90f), NpcActivity.Hangout);       // en el trastero
        }

        // ---------- Estilos ----------

        /// <summary>
        /// Lo que distingue a cada piso según quién lo usa (<see cref="TrapFlatStyle"/>): cosas en las paredes
        /// (<paramref name="wallSpots"/>: punto de la pared y su normal hacia dentro) y muebles en los sitios libres
        /// (<paramref name="floorSlots"/>: contra la pared, mirando hacia el cuarto), más el ambiente (luz y suciedad).
        /// </summary>
        static void DecorateFlat(Transform flat, TrapMats m, TrapFlatStyle style, List<(Vector3 pos, float yaw)> floorSlots,
            List<(Vector3 pos, Vector3 normal)> wallSpots, System.Random rng, float xMin, float xMax, float zMin, float zMax)
        {
            var deco = new GameObject("Estilo_" + style).transform;
            deco.SetParent(flat, false);
            switch (style)
            {
                case TrapFlatStyle.Stash:
                    foreach (var (p, yaw) in floorSlots) CrateStack(deco, m, p, yaw, rng);
                    foreach (var (p, n) in wallSpots) Poster(deco, p, n, Mat("CalendarioTaller", new Color(0.8f, 0.78f, 0.7f)), 0.5f, 0.7f, rng);
                    for (int i = 0; i < 3; i++)
                        Box("BolsaDeporte", deco, RandomFloor(rng, xMin, xMax, zMin, zMax) + Vector3.up * 0.15f, new Vector3(0.7f, 0.3f, 0.32f), Mat("BolsaDeporte", new Color(0.1f, 0.1f, 0.14f)), collider: false)
                            .transform.localRotation = Quaternion.Euler(0f, Range(rng, 0f, 180f), 0f);
                    break;
                case TrapFlatStyle.LivedIn:
                    var rug = Mat("AlfombraSalon", new Color(0.45f, 0.18f, 0.16f));
                    foreach (var (p, yaw) in floorSlots)
                    {
                        var t = Node(deco, "Rincon", p, yaw);
                        // Zapatero con zapatillas, una planta y una lámpara de pie (luz cálida).
                        Box("Zapatero", t, new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.35f), m.DarkWood);
                        for (int i = 0; i < 3; i++)
                            Box("Zapatilla", t, new Vector3(-0.3f + i * 0.3f, 0.65f, 0f), new Vector3(0.12f, 0.1f, 0.28f), i % 2 == 0 ? m.White : Mat("ZapatillaRoja", new Color(0.7f, 0.1f, 0.12f)), collider: false);
                        Primitive(PrimitiveType.Cylinder, "Maceta", t, new Vector3(0.7f, 0.2f, 0f), new Vector3(0.3f, 0.2f, 0.3f), Mat("MacetaBarro", new Color(0.55f, 0.3f, 0.2f)), keepCollider: false);
                        Primitive(PrimitiveType.Sphere, "Planta", t, new Vector3(0.7f, 0.6f, 0f), new Vector3(0.5f, 0.55f, 0.5f), Mat("PlantaInterior", new Color(0.2f, 0.42f, 0.18f)), keepCollider: false);
                        Strut("PieLampara", t, new Vector3(-0.75f, 0f, 0f), new Vector3(-0.75f, 1.5f, 0f), 0.03f, m.Steel);
                        Primitive(PrimitiveType.Cylinder, "Pantalla", t, new Vector3(-0.75f, 1.55f, 0f), new Vector3(0.35f, 0.12f, 0.35f), EmissiveMat("PantallaLampara", new Color(1f, 0.85f, 0.6f), 1.2f), keepCollider: false);
                        PointLight(t, new Vector3(-0.75f, 1.4f, 0.4f), new Color(1f, 0.8f, 0.55f), 4.5f, 0.7f);
                    }
                    foreach (var (p, n) in wallSpots)
                    {
                        // Cada pared, una cosa: fotos de familia, un póster, un espejo o un reloj (que no se repita igual en cada cuarto).
                        var along = Vector3.Cross(Vector3.up, n);
                        switch (rng.Next(4))
                        {
                            case 0:
                                int photos = 2 + rng.Next(3);
                                for (int i = 0; i < photos; i++)
                                    Poster(deco, p + along * (-0.45f * (photos - 1) / 2f + i * 0.45f) + Vector3.up * Range(rng, -0.15f, 0.15f), n, Mat("MarcoFoto", new Color(0.15f, 0.12f, 0.1f)), Range(rng, 0.25f, 0.35f), Range(rng, 0.3f, 0.42f), rng);
                                break;
                            case 1:
                                var posterColors = new[] { new Color(0.82f, 0.45f, 0.15f), new Color(0.15f, 0.25f, 0.55f), new Color(0.6f, 0.12f, 0.15f), new Color(0.12f, 0.12f, 0.12f) };
                                int pc = rng.Next(posterColors.Length);
                                Poster(deco, p + along * Range(rng, -0.6f, 0.6f), n, Mat($"PosterHabitado_{pc}", posterColors[pc]), 0.6f, 0.85f, rng);
                                break;
                            case 2:
                                Poster(deco, p + along * Range(rng, -0.5f, 0.5f), n, Mat("Espejo", new Color(0.7f, 0.75f, 0.78f)), 0.5f, 1.0f, rng);
                                break;
                            default:
                                Primitive(PrimitiveType.Cylinder, "Reloj", deco, p + n * 0.03f + Vector3.up * 0.3f, new Vector3(0.32f, 0.02f, 0.32f), m.White, keepCollider: false)
                                    .transform.localRotation = Quaternion.LookRotation(n) * Quaternion.Euler(90f, 0f, 0f);
                                break;
                        }
                    }
                    Box("Alfombra", deco, RandomFloor(rng, xMin, xMax, zMin, zMax) + Vector3.up * 0.008f, new Vector3(2.2f, 0.012f, 1.5f), rug, collider: false)
                        .transform.localRotation = Quaternion.Euler(0f, Range(rng, -10f, 10f), 0f);
                    for (int i = 0; i < 2; i++)
                        Box("RopaSuelo", deco, RandomFloor(rng, xMin, xMax, zMin, zMax) + Vector3.up * 0.05f, new Vector3(0.5f, 0.1f, 0.4f), rng.NextDouble() < 0.5 ? m.Sheet : m.Blanket, collider: false)
                            .transform.localRotation = Quaternion.Euler(0f, Range(rng, 0f, 180f), 0f);
                    break;
                case TrapFlatStyle.Lab:
                    var foil = Mat("PapelPlata", new Color(0.78f, 0.8f, 0.82f));
                    var sheet = Mat("PlasticoPared", new Color(0.84f, 0.86f, 0.84f));
                    foreach (var (p, yaw) in floorSlots)
                    {
                        // Mesa plegable con cubetas de plástico y un ventilador de caja.
                        var t = Node(deco, "MesaLab", p, yaw);
                        Box("Tablero", t, new Vector3(0f, 0.74f, 0.05f), new Vector3(1.1f, 0.04f, 0.55f), m.Plastic);
                        foreach (float e in new[] { -0.48f, 0.48f })
                            Box("Patas", t, new Vector3(e, 0.37f, 0.05f), new Vector3(0.04f, 0.74f, 0.45f), m.Steel, collider: false);
                        for (int i = 0; i < 3; i++)
                            Box("Cubeta", t, new Vector3(-0.35f + i * 0.35f, 0.82f, 0.05f), new Vector3(0.28f, 0.12f, 0.36f), Mat("CubetaAzul", new Color(0.25f, 0.45f, 0.7f)), collider: false);
                        Box("Ventilador", t, new Vector3(0.75f, 0.3f, 0.1f), new Vector3(0.5f, 0.5f, 0.15f), m.Black, collider: false);
                    }
                    foreach (var (p, n) in wallSpots)
                    {
                        // Plásticos clavados en la pared y una mascarilla colgada.
                        var s = Box("PlasticoPared", deco, p + n * 0.02f + Vector3.down * 0.2f, Vector3.one, sheet, collider: false);
                        s.transform.localRotation = Quaternion.LookRotation(n);
                        s.transform.localScale = new Vector3(2.2f, 2.4f, 0.01f);
                        Box("Mascarilla", deco, p + n * 0.06f + Vector3.up * 0.3f, new Vector3(0.2f, 0.22f, 0.1f), m.Black, collider: false);
                    }
                    // Luz fría y fuerte de trabajo.
                    PointLight(deco, new Vector3((xMin + xMax) / 2f, 2.3f, (zMin + zMax) / 2f), new Color(0.85f, 0.95f, 1f), 9f, 1.1f);
                    foreach (var (p, n) in wallSpots)
                        Box("PapelPlata", deco, p + n * 0.025f + Vector3.down * 0.15f, new Vector3(0.6f, 0.6f, 0.01f), foil, collider: false)
                            .transform.localRotation = Quaternion.LookRotation(n);
                    break;
                case TrapFlatStyle.Squat:
                    var brick = Mat("LadrilloVisto", new Color(0.48f, 0.26f, 0.2f));
                    var stain = Mat("ManchaHumedad", new Color(0.33f, 0.31f, 0.25f));
                    foreach (var (p, n) in wallSpots)
                    {
                        var b = Box("LadrilloVisto", deco, p + n * 0.012f + Vector3.down * Range(rng, 0.2f, 0.6f), Vector3.one, brick, collider: false);
                        b.transform.localRotation = Quaternion.LookRotation(n) * Quaternion.Euler(0f, 0f, Range(rng, -6f, 6f));
                        b.transform.localScale = new Vector3(Range(rng, 0.6f, 1.2f), Range(rng, 0.4f, 0.8f), 0.01f);
                        var s = Box("Humedad", deco, p + n * 0.01f + Vector3.up * 0.9f, Vector3.one, stain, collider: false);
                        s.transform.localRotation = Quaternion.LookRotation(n);
                        s.transform.localScale = new Vector3(Range(rng, 0.8f, 1.6f), 0.5f, 0.01f);
                    }
                    foreach (var (p, yaw) in floorSlots)
                    {
                        // Saco de dormir, velas y una silla rota.
                        var t = Node(deco, "RinconOkupa", p, yaw);
                        Box("SacoDormir", t, new Vector3(0f, 0.08f, 0.15f), new Vector3(0.75f, 0.16f, 1.9f), Mat("SacoDormir", new Color(0.22f, 0.3f, 0.2f)), collider: false)
                            .transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                        for (int i = 0; i < 2; i++)
                        {
                            Primitive(PrimitiveType.Cylinder, "Vela", t, new Vector3(0.8f + i * 0.12f, 0.06f, -0.1f), new Vector3(0.05f, 0.06f, 0.05f), m.White, keepCollider: false);
                            Primitive(PrimitiveType.Sphere, "Llama", t, new Vector3(0.8f + i * 0.12f, 0.15f, -0.1f), Vector3.one * 0.025f, m.Bulb, keepCollider: false);
                        }
                        PointLight(t, new Vector3(0.85f, 0.4f, 0f), new Color(1f, 0.65f, 0.3f), 3f, 0.6f);
                    }
                    // Trozos del techo caídos y más basura.
                    for (int i = 0; i < 5; i++)
                        Box("Escombro", deco, RandomFloor(rng, xMin, xMax, zMin, zMax) + Vector3.up * 0.03f, new Vector3(Range(rng, 0.2f, 0.5f), 0.05f, Range(rng, 0.2f, 0.5f)), m.Ceiling, collider: false)
                            .transform.localRotation = Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 180f), 0f);
                    TrapLitter(deco, m, rng, xMin + 0.5f, xMax - 0.5f, zMin + 0.5f, zMax - 0.5f, 0f, 12);
                    break;
            }
        }

        /// <summary>Pila de cajas de género contra la pared (con collider: sirve de cobertura).</summary>
        static void CrateStack(Transform parent, TrapMats m, Vector3 floor, float yaw, System.Random rng)
        {
            var t = Node(parent, "PilaCajas", floor, yaw);
            for (int i = 0; i < 3; i++)
                Box("CajaGenero", t, new Vector3(-0.32f + (i == 2 ? 0.3f : i * 0.62f), 0.28f + (i == 2 ? 0.56f : 0f), 0f), new Vector3(0.6f, 0.56f, 0.5f), m.Cardboard)
                    .transform.localRotation = Quaternion.Euler(0f, Range(rng, -6f, 6f), 0f);
        }

        /// <summary>Algo plano colgado en la pared (póster, foto, calendario).</summary>
        static void Poster(Transform parent, Vector3 wallPoint, Vector3 normal, Material mat, float w, float h, System.Random rng)
        {
            var p = Box("Poster", parent, wallPoint + normal * 0.015f, Vector3.one, mat, collider: false);
            p.transform.localRotation = Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, Range(rng, -4f, 4f));
            p.transform.localScale = new Vector3(w, h, 0.01f);
        }

        static Vector3 RandomFloor(System.Random rng, float x0, float x1, float z0, float z1)
            => new(Range(rng, x0 + 0.8f, x1 - 0.8f), 0f, Range(rng, z0 + 0.8f, z1 - 0.8f));
    }
}
