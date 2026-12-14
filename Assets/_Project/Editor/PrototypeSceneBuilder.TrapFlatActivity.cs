using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap de actividad (2026-12-14) sobre la planta común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>), en espejo:
    /// puesto de venta detrás de la puerta con ventanilla, preparar (1), sala de estar (2+3), vigilancia (4), colchones (5)
    /// y jefe (6). La hoja reventada se abre hacia x positiva del plano, así que el puesto va en el otro lado del pasillo.
    /// Ningún mueble sale en otro tipo de piso.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static FlatLayout ActivityFlatLayout(TrapMats m) => new()
        {
            Mirror = true,
            Joined = new[] { 2 },
            Passes = new[] { (4, 3f), (5, 6f) },
            DoorShift = new[] { 0.6f, 0f, 0f, 0f, 0f, -1f },
            Wall = Mat("ParedActividad", new Color(0.52f, 0.55f, 0.5f)),
            Floor = TexturedMat("MoquetaTrap", ProceduralTextures.FloorTiles("MoquetaTrap", new Color(0.33f, 0.27f, 0.24f), new Color(0.3f, 0.25f, 0.22f), 917)),
        };

        sealed class ActivityMats
        {
            public Material Leather, Seam, Felt, Rail, Chrome, Glass, Bottle, BottleB, Cup, Screen, Feed, Led, LedB, Bag, Foil, Tray, Air, AirB,
                Gold, Desk, Safe, Cash, Speaker, Cone, Note;
        }

        static ActivityMats PrepareActivityMats() => new()
        {
            Leather = Mat("CueroNegro", new Color(0.11f, 0.11f, 0.13f)),
            Seam = Mat("CueroNegroCosido", new Color(0.19f, 0.19f, 0.22f)),
            Felt = Mat("TapeteBillar", new Color(0.1f, 0.36f, 0.25f)),
            Rail = Mat("BandaBillar", new Color(0.32f, 0.17f, 0.1f)),
            Chrome = Mat("Cromado", new Color(0.8f, 0.8f, 0.82f)),
            Glass = Mat("CristalMesaJefe", new Color(0.2f, 0.27f, 0.29f)),
            Bottle = Mat("BotellaVerde", new Color(0.14f, 0.34f, 0.18f)),
            BottleB = Mat("BotellaAmbar", new Color(0.4f, 0.22f, 0.05f)),
            Cup = Mat("VasoRojo", new Color(0.7f, 0.08f, 0.07f)),
            Screen = GlowMat("TeleSalaActividad", new Color(0.26f, 0.4f, 0.62f)),
            Feed = GlowMat("MonitorCamaras", new Color(0.32f, 0.48f, 0.44f)),
            Led = GlowMat("TiraLedMorada", new Color(0.62f, 0.2f, 0.95f)),
            LedB = GlowMat("TiraLedAzul", new Color(0.16f, 0.4f, 1f)),
            Bag = Mat("BolsitaPlastico", new Color(0.74f, 0.79f, 0.74f)),
            Foil = Mat("PapelPlata", new Color(0.78f, 0.8f, 0.82f)),
            Tray = Mat("CubetaAzul", new Color(0.25f, 0.45f, 0.7f)),
            Air = Mat("ColchonHinchable", new Color(0.16f, 0.24f, 0.4f)),
            AirB = Mat("SacoDormirPiso", new Color(0.36f, 0.4f, 0.22f)),
            Gold = Mat("MarcoDorado", new Color(0.65f, 0.5f, 0.2f)),
            Desk = Mat("LacadoNegro", new Color(0.08f, 0.08f, 0.09f)),
            Safe = Mat("CajaFuertePared", new Color(0.27f, 0.29f, 0.31f)),
            Cash = Mat("FajoBilletes", new Color(0.4f, 0.52f, 0.36f)),
            Speaker = Mat("CajaAltavoz", new Color(0.13f, 0.12f, 0.12f)),
            Cone = Mat("ConoAltavoz", new Color(0.2f, 0.2f, 0.2f)),
            Note = Mat("PapelNota", new Color(0.8f, 0.78f, 0.68f)),
        };

        static void FurnishActivityFlat(FlatBuild f)
        {
            var a = PrepareActivityMats();
            var warm = new Color(1f, 0.75f, 0.45f);
            FlatHallLights(f, FlatLamp.Bulb, warm);
            FlatRoomLight(f, 1, FlatLamp.Tube, new Color(0.86f, 0.93f, 1f));
            foreach (int room in new[] { 2, 3 }) FlatRoomLight(f, room, FlatLamp.Bulb, warm, 1.5f); // floja: manda el LED
            foreach (int room in new[] { 4, 5, 6 }) FlatRoomLight(f, room, FlatLamp.Bulb, warm, room == 4 ? 1.8f : 2.8f);

            ActivityStall(f, a);
            ActivityPrep(f, a);
            ActivityLounge(f, a);
            ActivityWatch(f, a);
            ActivityMattresses(f, a);
            ActivityBoss(f, a);

            // Por orden: los dos primeros son los que quedan con el piso rehaciéndose (sin jefe).
            f.Post(OccupantRole.Seller, -0.85f, 2.95f, 180f, NpcActivity.Sit);
            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.WorkPost(OccupantRole.Prepper, -9.55f, 5f, 270f, NpcActivity.Hangout, (-5.6f, 3.4f, 180f));
            f.Post(OccupantRole.Lounger, -7.4f, 10.3f, 270f, NpcActivity.Sit);
            f.Post(OccupantRole.Lounger, -9.2f, 13.35f, 180f, NpcActivity.Sit);
            f.Post(OccupantRole.Lounger, -4.2f, 17.2f, 270f, NpcActivity.Hangout);
            f.Post(OccupantRole.Boss, 9.6f, 17f, 270f, NpcActivity.Sit);
        }

        // ---------- Puesto de venta ----------

        /// <summary>La ventanilla de la puerta del piso: trampilla por fuera y por dentro, con su repisa. Va en la hoja.</summary>
        static void ActivityHatch(Transform leaf, TrapMats m)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Box("MarcoVentanilla", leaf, new Vector3(0f, 1.2f, side * 0.045f), new Vector3(0.52f, 0.32f, 0.02f), m.Steel, collider: false);
                Box("Ventanilla", leaf, new Vector3(0f, 1.2f, side * 0.057f), new Vector3(0.42f, 0.22f, 0.01f), m.Black, collider: false);
                Box("RepisaVentanilla", leaf, new Vector3(0f, 1.03f, side * 0.09f), new Vector3(0.5f, 0.025f, 0.12f), m.Steel, collider: false);
            }
        }

        /// <summary>Puesto detrás de la puerta: taburete, mesita contra la pared con bolsitas y caja, y el monitor de la cámara del pasillo.</summary>
        static void ActivityStall(FlatBuild f, ActivityMats a)
        {
            var stool = Node(f.Content, "TabureteVenta", f.P(-0.85f, 0f, 2.95f));
            Primitive(PrimitiveType.Cylinder, "AsientoTaburete", stool, new Vector3(0f, 0.43f, 0f), new Vector3(0.36f, 0.03f, 0.36f), a.Leather, keepCollider: false);
            Strut("PieTaburete", stool, Vector3.zero, new Vector3(0f, 0.42f, 0f), 0.05f, a.Chrome);
            Primitive(PrimitiveType.Cylinder, "BaseTaburete", stool, new Vector3(0f, 0.015f, 0f), new Vector3(0.34f, 0.015f, 0.34f), a.Chrome, keepCollider: false);

            const float x = -1.5f, z = 3.2f;
            Box("MesitaVenta", f.Content, f.P(x, 0.72f, z), new Vector3(0.44f, 0.04f, 1.1f), a.Desk, collider: false);
            foreach (float e in new[] { -0.5f, 0.5f }) Box("PataMesita", f.Content, f.P(x, 0.35f, z + e), new Vector3(0.4f, 0.7f, 0.04f), a.Desk, collider: false);
            ColliderBox(f.Content, "MesitaVentaCollider", f.P(x, 0.37f, z), new Vector3(0.44f, 0.74f, 1.1f));
            for (int i = 0; i < 10; i++)
                Box("BolsitaVenta", f.Content, f.P(x + 0.08f - i % 2 * 0.11f, 0.755f, z - 0.45f + i / 2 * 0.09f), new Vector3(0.075f, 0.03f, 0.06f), a.Bag, collider: false);
            Box("CajaDinero", f.Content, f.P(x, 0.8f, z + 0.35f), new Vector3(0.3f, 0.12f, 0.24f), f.M.Steel, collider: false);
            Box("TapaCajaDinero", f.Content, f.P(x - 0.14f, 0.93f, z + 0.35f), new Vector3(0.02f, 0.16f, 0.24f), f.M.Steel, collider: false);
            for (int i = 0; i < 3; i++) Box("FajoCaja", f.Content, f.P(x - 0.08f + i * 0.08f, 0.87f, z + 0.35f), new Vector3(0.065f, 0.03f, 0.15f), a.Cash, collider: false);
            f.Search("CajaVenta", -0.75f, 3.65f, new Vector3(-1.4f, 0.85f, 3.55f), LootSpot.CashBox);

            // Monitor de la cámara de la puerta, en un brazo de la pared.
            Strut("BrazoMonitor", f.Content, f.P(-1.74f, 1.5f, 2.6f), f.P(-1.5f, 1.5f, 2.6f), 0.04f, f.M.Steel);
            Box("MonitorPuerta", f.Content, f.P(-1.47f, 1.5f, 2.6f), new Vector3(0.06f, 0.3f, 0.42f), f.M.Black, collider: false);
            Box("ImagenPuerta", f.Content, f.P(-1.435f, 1.5f, 2.6f), new Vector3(0.01f, 0.24f, 0.36f), a.Feed, collider: false);
            for (int i = 0; i < 3; i++)
                Poster(f.Content, f.P(-1.75f, 1.35f + i % 2 * 0.2f, 3.2f + i * 0.32f), f.Dir(Vector3.right), a.Note, 0.18f, 0.22f, f.Rng); // quién debe qué
        }

        // ---------- Preparar ----------

        /// <summary>Preparar (1; x −11…−1.9, z 2…7.9): mesa larga con báscula y bolsitas, el plástico de la pared y la encimera de cubetas.</summary>
        static void ActivityPrep(FlatBuild f, ActivityMats a)
        {
            const float x = -10.45f, z = 5f;
            Box("MesaPreparar", f.Content, f.P(x, 0.82f, z), new Vector3(0.8f, 0.05f, 2.4f), f.M.Plastic, collider: false);
            foreach (float e in new[] { -1.1f, 0f, 1.1f })
            {
                Strut("PataPreparar", f.Content, f.P(x - 0.34f, 0f, z + e), f.P(x + 0.34f, 0.8f, z + e), 0.035f, f.M.Steel);
                Strut("PataPreparar", f.Content, f.P(x + 0.34f, 0f, z + e), f.P(x - 0.34f, 0.8f, z + e), 0.035f, f.M.Steel);
            }
            ColliderBox(f.Content, "MesaPrepararCollider", f.P(x, 0.42f, z), new Vector3(0.8f, 0.84f, 2.4f));
            Box("BasculaPequena", f.Content, f.P(x + 0.15f, 0.87f, z), new Vector3(0.2f, 0.05f, 0.24f), f.M.Black, collider: false);
            Primitive(PrimitiveType.Cylinder, "PlatoBascula", f.Content, f.P(x + 0.12f, 0.9f, z), new Vector3(0.15f, 0.006f, 0.15f), a.Chrome, keepCollider: false);
            Box("CifrasBascula", f.Content, f.P(x + 0.215f, 0.9f, z), new Vector3(0.03f, 0.005f, 0.09f), a.Feed, collider: false);
            for (int i = 0; i < 24; i++)
                Box("BolsitaLista", f.Content, f.P(x + 0.26f - i % 4 * 0.1f, 0.86f, z + 0.42f + i / 4 * 0.1f), new Vector3(0.075f, 0.03f, 0.065f), a.Bag, collider: false).transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, -20f, 20f), 0f);
            Box("MontonPreparar", f.Content, f.P(x + 0.05f, 0.88f, z - 0.7f), new Vector3(0.42f, 0.07f, 0.5f), a.Foil, collider: false);
            Box("CajaBolsas", f.Content, f.P(x - 0.2f, 0.92f, z - 0.2f), new Vector3(0.14f, 0.15f, 0.22f), f.M.Cardboard, collider: false);
            f.Search("MesaPreparar", -9.3f, 6f, new Vector3(-10.3f, 0.9f, 5.8f), LootSpot.Table);

            var wall = Node(f.Content, "ParedLab", f.P(-11f, 1.5f, 5f));
            wall.localRotation = Quaternion.LookRotation(f.Dir(Vector3.right));
            Box("PlasticoPared", wall, new Vector3(0f, 0.1f, 0.01f), new Vector3(3.4f, 2.4f, 0.01f), Mat("PlasticoPared", new Color(0.84f, 0.86f, 0.84f)), collider: false);
            Box("PapelPlataPared", wall, new Vector3(0f, 0.1f, 0.02f), new Vector3(1.6f, 0.9f, 0.01f), a.Foil, collider: false);
            for (int i = 0; i < 2; i++) Box("Mascarilla", wall, new Vector3(1.1f + i * 0.35f, 0.3f, 0.06f), new Vector3(0.2f, 0.22f, 0.1f), f.M.Black, collider: false);

            // Carro de cubetas contra la pared de la entrada, y el ventilador de caja.
            Box("CarroCubetas", f.Content, f.P(-5.6f, 0.7f, 2.4f), new Vector3(2f, 0.04f, 0.6f), f.M.Steel, collider: false);
            Box("BajoCubetas", f.Content, f.P(-5.6f, 0.2f, 2.4f), new Vector3(2f, 0.04f, 0.6f), f.M.Steel, collider: false);
            foreach (float e in new[] { -0.96f, 0.96f })
            foreach (float d in new[] { -0.26f, 0.26f })
                Strut("MontanteCarro", f.Content, f.P(-5.6f + e, 0f, 2.4f + d), f.P(-5.6f + e, 0.72f, 2.4f + d), 0.04f, f.M.Steel);
            ColliderBox(f.Content, "CarroCubetasCollider", f.P(-5.6f, 0.42f, 2.4f), new Vector3(2f, 0.84f, 0.6f));
            for (int i = 0; i < 7; i++)
                Box("Cubeta", f.Content, f.P(-6.32f + i % 4 * 0.48f, i < 4 ? 0.79f : 0.29f, 2.4f), new Vector3(0.4f, 0.14f, 0.48f), i % 3 == 1 ? f.M.Plastic : a.Tray, collider: false);
            var fan = Node(f.Content, "VentiladorCaja", f.P(-8.3f, 0f, 2.5f));
            Box("MarcoVentilador", fan, new Vector3(0f, 0.29f, 0f), new Vector3(0.56f, 0.56f, 0.16f), f.M.Plastic);
            Strut("AspasVentilador", fan, new Vector3(0f, 0.29f, 0.07f), new Vector3(0f, 0.29f, 0.09f), 0.46f, f.M.Black, cylinder: true);
            foreach (float e in new[] { -0.12f, 0f, 0.12f }) Box("RejillaVentilador", fan, new Vector3(0f, 0.29f + e, 0.1f), new Vector3(0.5f, 0.015f, 0.01f), a.Chrome, collider: false);
            for (int i = 0; i < 4; i++)
                Primitive(PrimitiveType.Cylinder, "BidonPlastico", f.Content, f.P(-7.6f + i % 2 * 0.36f, 0.22f + i / 2 * 0.44f, 7.7f), new Vector3(0.32f, 0.21f, 0.32f), i == 3 ? a.Tray : f.M.Plastic, keepCollider: false);
            ColliderBox(f.Content, "BidonesCollider", f.P(-7.42f, 0.44f, 7.7f), new Vector3(0.7f, 0.88f, 0.34f));
        }

        // ---------- Sala de estar ----------

        /// <summary>Sala (2+3; x −11…−1.9, z 8.1…20): rinconera de cuero ante la tele con LED, billar, barra de botellas y altavoces.</summary>
        static void ActivityLounge(FlatBuild f, ActivityMats a)
        {
            // Rinconera en L: el lado largo mira a la tele y el corto, a la entrada del cuarto.
            ActivityCouch(f, a, -7.4f, 11f, 270f, 2.8f);
            ActivityCouch(f, a, -9.2f, 13.4f, 180f, 1.9f);
            f.Search("SofaLargo", -6.2f, 11.6f, new Vector3(-7.2f, 0.5f, 11.6f), LootSpot.Couch);
            f.Search("SofaCorto", -9.2f, 12.3f, new Vector3(-9.6f, 0.45f, 13.2f), LootSpot.Couch);

            // Tele en la pared con la tira morada detrás, que es la luz de la sala.
            var tv = Node(f.Content, "TeleSala", f.P(-10.94f, 1.55f, 11f));
            tv.localRotation = Quaternion.LookRotation(f.Dir(Vector3.right));
            Box("HaloTele", tv, new Vector3(0f, 0f, 0f), new Vector3(2.16f, 1.26f, 0.02f), a.Led, collider: false);
            Box("MarcoTeleSala", tv, new Vector3(0f, 0f, 0.05f), new Vector3(2.04f, 1.16f, 0.06f), f.M.Black, collider: false);
            Box("PantallaTeleSala", tv, new Vector3(0f, 0f, 0.083f), new Vector3(1.96f, 1.08f, 0.01f), a.Screen, collider: false);
            FlatSmallLight(f, f.P(-10.55f, 1.5f, 11f), new Color(0.66f, 0.3f, 1f), 1.5f, 5f);
            foreach (float z in new[] { 9.2f, 12.8f }) ActivitySpeaker(f, a, -10.65f, z);

            // Tiras por lo alto de la pared lateral y de la fachada.
            NoShadow(Box("TiraLed", f.Content, f.P(-10.97f, 2.88f, 14.05f), new Vector3(0.03f, 0.04f, 11.7f), a.Led, collider: false));
            NoShadow(Box("TiraLed", f.Content, f.P(-6.45f, 2.88f, 19.97f), new Vector3(8.9f, 0.04f, 0.03f), a.LedB, collider: false));
            // Repartida en varias luces flojas: con una sola quemaba un círculo en la pared.
            foreach (float z in new[] { 14.6f, 16.5f, 18.4f }) FlatSmallLight(f, f.P(-10.5f, 2.62f, z), new Color(0.62f, 0.25f, 1f), 0.55f, 5f);
            foreach (float x in new[] { -8.8f, -6.4f, -4f }) FlatSmallLight(f, f.P(x, 2.62f, 19.5f), new Color(0.2f, 0.42f, 1f), 0.6f, 5f);

            // Mesa baja hecha con dos cajas de botellas, llena de vasos y una caja de cartas.
            foreach (float e in new[] { -0.32f, 0.32f }) Box("CajaBotellas", f.Content, f.P(-9.1f, 0.19f, 10.9f + e), new Vector3(0.5f, 0.38f, 0.6f), a.Cup, collider: false);
            ColliderBox(f.Content, "CajasBotellasCollider", f.P(-9.1f, 0.2f, 10.9f), new Vector3(0.5f, 0.4f, 1.24f));
            Box("TableroCajas", f.Content, f.P(-9.1f, 0.4f, 10.9f), new Vector3(0.56f, 0.03f, 1.3f), a.Rail, collider: false);
            for (int i = 0; i < 5; i++) ActivityBottle(f, a, f.P(-9.25f + i % 2 * 0.25f, 0.415f, 10.45f + i * 0.2f), i % 2 == 0 ? a.Cup : a.Bottle, i % 2 == 0);
            for (int i = 0; i < 6; i++) Box("Carta", f.Content, f.P(-9f + Range(f.Rng, -0.1f, 0.1f), 0.42f + i * 0.001f, 10.95f + Range(f.Rng, -0.15f, 0.15f)), new Vector3(0.06f, 0.002f, 0.09f), a.Note, collider: false).transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, 0f, 180f), 0f);

            ActivityPool(f, a, -6.4f, 17.2f);

            // Barra de botellas contra la pared del cuarto 1.
            const float bx = -4.2f, bz = 8.4f;
            Box("BarraBotellas", f.Content, f.P(bx, 0.5f, bz), new Vector3(2f, 1f, 0.5f), a.Desk);
            Box("TapaBarra", f.Content, f.P(bx, 1.02f, bz), new Vector3(2.1f, 0.04f, 0.58f), a.Rail, collider: false);
            Box("BaldaBotellas", f.Content, f.P(bx, 1.62f, 8.24f), new Vector3(1.9f, 0.03f, 0.22f), a.Rail, collider: false);
            for (int i = 0; i < 9; i++) ActivityBottle(f, a, f.P(bx - 0.84f + i * 0.21f, 1.635f, 8.24f), i % 3 == 0 ? a.BottleB : a.Bottle, false);
            for (int i = 0; i < 6; i++) ActivityBottle(f, a, f.P(bx - 0.7f + i * 0.25f, 1.04f, bz + Range(f.Rng, -0.1f, 0.12f)), i % 2 == 0 ? a.Cup : a.BottleB, i % 2 == 0);
            NoShadow(Box("TiraBarra", f.Content, f.P(bx, 1.59f, 8.3f), new Vector3(1.8f, 0.02f, 0.02f), a.LedB, collider: false));

            for (int i = 0; i < 5; i++)
                Poster(f.Content, f.P(-1.9f, 1.6f + i % 2 * 0.15f, 12.9f + i * 0.62f), f.Dir(Vector3.left), i % 2 == 0 ? a.Desk : a.AirB, 0.45f, 0.62f, f.Rng);
            for (int i = 0; i < 12; i++)
            {
                var at = RandomFloor(f, i % 2 == 0 ? 2 : 3);
                Primitive(PrimitiveType.Cylinder, "VasoTirado", f.Content, at + Vector3.up * 0.04f, new Vector3(0.08f, 0.05f, 0.08f), a.Cup, keepCollider: false).transform.localRotation = Quaternion.Euler(90f, Range(f.Rng, 0f, 360f), 0f);
            }
        }

        /// <summary>Sofá bajo de cuero negro. Solo el respaldo corta el paso, para poder sentarse.</summary>
        static void ActivityCouch(FlatBuild f, ActivityMats a, float x, float z, float yaw, float width)
        {
            var t = Node(f.Content, "SofaCuero", f.P(x, 0f, z), f.Yaw(yaw));
            Box("BaseCuero", t, new Vector3(0f, 0.17f, 0.02f), new Vector3(width, 0.26f, 0.9f), a.Leather, collider: false);
            Box("RespaldoCuero", t, new Vector3(0f, 0.45f, -0.52f), new Vector3(width + 0.24f, 0.78f, 0.24f), a.Leather);
            int seats = Mathf.RoundToInt(width / 0.9f);
            for (int i = 0; i < seats; i++)
            {
                float sx = ((i + 0.5f) / seats - 0.5f) * width;
                Box("AsientoCuero", t, new Vector3(sx, 0.38f, 0.05f), new Vector3(width / seats - 0.03f, 0.16f, 0.84f), a.Seam, collider: false);
                Box("CabezalCuero", t, new Vector3(sx, 0.74f, -0.4f), new Vector3(width / seats - 0.06f, 0.26f, 0.12f), a.Seam, collider: false);
            }
            foreach (float e in new[] { -1f, 1f }) Box("BrazoCuero", t, new Vector3(e * (width / 2f + 0.12f), 0.3f, 0f), new Vector3(0.24f, 0.52f, 0.95f), a.Leather, collider: false);
        }

        static void ActivitySpeaker(FlatBuild f, ActivityMats a, float x, float z)
        {
            var t = Node(f.Content, "TorreAltavoz", f.P(x, 0f, z));
            t.localRotation = Quaternion.LookRotation(f.Dir(Vector3.right));
            Box("CajaAltavoz", t, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 1.2f, 0.45f), a.Speaker);
            foreach (var (y, d) in new[] { (0.3f, 0.4f), (0.75f, 0.32f), (1.05f, 0.14f) })
                Strut("ConoAltavoz", t, new Vector3(0f, y, 0.22f), new Vector3(0f, y, 0.24f), d, a.Cone, cylinder: true);
        }

        /// <summary>Botella de pie, o vaso si <paramref name="cup"/>; <paramref name="at"/> es la base (ya en el espejo).</summary>
        static void ActivityBottle(FlatBuild f, ActivityMats a, Vector3 at, Material mat, bool cup)
        {
            if (cup)
            {
                Primitive(PrimitiveType.Cylinder, "Vaso", f.Content, at + Vector3.up * 0.055f, new Vector3(0.085f, 0.055f, 0.085f), mat, keepCollider: false);
                return;
            }
            Primitive(PrimitiveType.Cylinder, "Botella", f.Content, at + Vector3.up * 0.1f, new Vector3(0.08f, 0.1f, 0.08f), mat, keepCollider: false);
            Primitive(PrimitiveType.Cylinder, "CuelloBotella", f.Content, at + Vector3.up * 0.25f, new Vector3(0.03f, 0.05f, 0.03f), mat, keepCollider: false);
        }

        /// <summary>Mesa de billar (largo en z), con sus bolas, un taco encima y otro en la pared.</summary>
        static void ActivityPool(FlatBuild f, ActivityMats a, float x, float z)
        {
            var t = Node(f.Content, "Billar", f.P(x, 0f, z));
            Box("CuerpoBillar", t, new Vector3(0f, 0.66f, 0f), new Vector3(1.3f, 0.22f, 2.4f), a.Rail, collider: false);
            Box("TapeteBillar", t, new Vector3(0f, 0.78f, 0f), new Vector3(1.14f, 0.03f, 2.24f), a.Felt, collider: false);
            foreach (float e in new[] { -0.62f, 0.62f }) Box("BandaLarga", t, new Vector3(e, 0.81f, 0f), new Vector3(0.12f, 0.08f, 2.46f), a.Rail, collider: false);
            foreach (float e in new[] { -1.17f, 1.17f }) Box("BandaCorta", t, new Vector3(0f, 0.81f, e), new Vector3(1.3f, 0.08f, 0.12f), a.Rail, collider: false);
            foreach (float ex in new[] { -0.5f, 0.5f })
            foreach (float ez in new[] { -1f, 1f })
            {
                Box("PataBillar", t, new Vector3(ex, 0.28f, ez), new Vector3(0.16f, 0.56f, 0.16f), a.Rail, collider: false);
                Primitive(PrimitiveType.Cylinder, "Tronera", t, new Vector3(ex * 1.12f, 0.84f, ez * 1.1f), new Vector3(0.11f, 0.012f, 0.11f), f.M.Black, keepCollider: false);
            }
            ColliderBox(t, "BillarCollider", new Vector3(0f, 0.43f, 0f), new Vector3(1.36f, 0.86f, 2.46f));
            var balls = new[] { a.Cup, a.Gold, a.Tray, a.Note, f.M.Black, a.Bottle, a.BottleB };
            for (int i = 0; i < balls.Length; i++)
                Primitive(PrimitiveType.Sphere, "BolaBillar", t, new Vector3(Range(f.Rng, -0.42f, 0.42f), 0.822f, -0.85f + i * 0.28f), Vector3.one * 0.057f, balls[i], keepCollider: false);
            Strut("TacoBillar", t, new Vector3(0.35f, 0.83f, -0.9f), new Vector3(-0.2f, 0.87f, 0.5f), 0.025f, a.Gold);
            foreach (float e in new[] { 0f, 0.14f }) Strut("TacoPared", f.Content, f.P(-1.95f, 0.5f, 19.3f + e), f.P(-1.95f, 1.95f, 19.3f + e), 0.025f, a.Gold);
        }

        // ---------- Vigilancia ----------

        /// <summary>Vigilancia (4; x 1.9…11, z 2…7.9): mesa con seis monitores y silla; sin ventana, porque no da a la fachada. Vacío.</summary>
        static void ActivityWatch(FlatBuild f, ActivityMats a)
        {
            const float x = 7.6f, z = 2.42f;
            Box("MesaMonitores", f.Content, f.P(x, 0.74f, z), new Vector3(2.8f, 0.05f, 0.75f), a.Desk, collider: false);
            foreach (float e in new[] { -1.35f, 1.35f }) Box("LadoMonitores", f.Content, f.P(x + e, 0.36f, z), new Vector3(0.05f, 0.72f, 0.7f), a.Desk, collider: false);
            ColliderBox(f.Content, "MesaMonitoresCollider", f.P(x, 0.38f, z), new Vector3(2.8f, 0.76f, 0.75f));
            for (int i = 0; i < 6; i++)
            {
                var t = Node(f.Content, "Monitor", f.P(x - 0.85f + i % 3 * 0.85f, i < 3 ? 1.06f : 1.58f, 2.3f), f.Yaw((1 - i % 3) * 14f));
                Box("CuerpoMonitor", t, Vector3.zero, new Vector3(0.78f, 0.46f, 0.06f), f.M.Black, collider: false);
                Box("ImagenMonitor", t, new Vector3(0f, 0f, 0.034f), new Vector3(0.71f, 0.39f, 0.01f), i == 4 ? a.Screen : a.Feed, collider: false);
                // Cuatro cámaras por pantalla.
                Box("CruzMonitor", t, new Vector3(0f, 0f, 0.04f), new Vector3(0.012f, 0.39f, 0.004f), f.M.Black, collider: false);
                Box("CruzMonitor", t, new Vector3(0f, 0f, 0.04f), new Vector3(0.71f, 0.012f, 0.004f), f.M.Black, collider: false);
            }
            FlatSmallLight(f, f.P(x, 1.3f, 2.75f), new Color(0.5f, 0.85f, 0.75f), 1.6f, 4f);
            Box("TecladoVigilancia", f.Content, f.P(x, 0.78f, 2.62f), new Vector3(0.44f, 0.025f, 0.15f), f.M.Black, collider: false);
            for (int i = 0; i < 3; i++)
            {
                Box("Walkie", f.Content, f.P(x + 0.75f + i * 0.14f, 0.85f, 2.6f), new Vector3(0.06f, 0.16f, 0.04f), f.M.Black, collider: false);
                Strut("AntenaWalkie", f.Content, f.P(x + 0.77f + i * 0.14f, 0.93f, 2.6f), f.P(x + 0.77f + i * 0.14f, 1.07f, 2.6f), 0.012f, f.M.Black);
            }
            ActivityDeskChair(f, a, x - 0.2f, 3.5f, 160f);

            // Plano de la manzana con notas, y la torre del grabador con sus luces.
            Box("PlanoVigilancia", f.Content, f.P(10.98f, 1.6f, 5f), new Vector3(0.02f, 1.1f, 1.6f), a.Note, collider: false);
            for (int i = 0; i < 4; i++) Box("CallePlano", f.Content, f.P(10.965f, 1.6f, 4.4f + i * 0.4f), new Vector3(0.01f, 1f, 0.03f), f.M.Steel, collider: false);
            for (int i = 0; i < 2; i++) Box("CallePlano", f.Content, f.P(10.965f, 1.4f + i * 0.4f, 5f), new Vector3(0.01f, 0.03f, 1.5f), f.M.Steel, collider: false);
            for (int i = 0; i < 3; i++) Box("MarcaPlano", f.Content, f.P(10.955f, 1.3f + i * 0.28f, 4.6f + i * 0.35f), new Vector3(0.01f, 0.06f, 0.06f), a.Cup, collider: false);
            Box("TorreGrabador", f.Content, f.P(10.55f, 0.55f, 2.4f), new Vector3(0.6f, 1.1f, 0.6f), f.M.Black);
            for (int i = 0; i < 4; i++) Box("PilotoGrabador", f.Content, f.P(10.4f, 0.3f + i * 0.2f, 2.705f), new Vector3(0.12f, 0.02f, 0.01f), a.Feed, collider: false);
        }

        static void ActivityDeskChair(FlatBuild f, ActivityMats a, float x, float z, float yaw)
        {
            var t = Node(f.Content, "SillaRuedas", f.P(x, 0f, z), f.Yaw(yaw));
            Strut("EjeSilla", t, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.42f, 0f), 0.06f, a.Chrome);
            for (int i = 0; i < 5; i++)
                Strut("PataRueda", t, new Vector3(0f, 0.1f, 0f), Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.05f, 0.3f), 0.04f, a.Chrome);
            Box("AsientoRuedas", t, new Vector3(0f, 0.44f, 0.02f), new Vector3(0.52f, 0.09f, 0.5f), a.Leather, collider: false);
            Box("RespaldoRuedas", t, new Vector3(0f, 0.85f, -0.29f), new Vector3(0.5f, 0.75f, 0.1f), a.Leather, collider: false).transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            foreach (float e in new[] { -0.3f, 0.3f }) Box("BrazoRuedas", t, new Vector3(e, 0.64f, 0f), new Vector3(0.06f, 0.05f, 0.36f), a.Chrome, collider: false);
        }

        // ---------- Colchones ----------

        /// <summary>Colchones (5; x 1.9…11, z 8.1…13.9): hinchables con sacos, ropa en una cuerda y mochilas. Vacío.</summary>
        static void ActivityMattresses(FlatBuild f, ActivityMats a)
        {
            foreach (var (x, z, yaw) in new[] { (10f, 8.58f, 90f), (10.53f, 12.9f, 0f), (4.4f, 13.3f, 90f) })
            {
                var t = Node(f.Content, "Hinchable", f.P(x, 0f, z), f.Yaw(yaw));
                Box("CuerpoHinchable", t, new Vector3(0f, 0.11f, 0f), new Vector3(0.85f, 0.2f, 1.9f), a.Air, collider: false);
                for (int i = 0; i < 4; i++) Box("CanalHinchable", t, new Vector3(-0.3f + i * 0.2f, 0.22f, 0f), new Vector3(0.15f, 0.03f, 1.84f), a.Air, collider: false);
                Box("SacoDormir", t, new Vector3(0.03f, 0.28f, 0.18f), new Vector3(0.66f, 0.1f, 1.4f), a.AirB, collider: false).transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, -8f, 8f), 0f);
                Box("CojinSaco", t, new Vector3(0f, 0.28f, -0.74f), new Vector3(0.42f, 0.1f, 0.28f), a.Note, collider: false);
                ColliderBox(t, "HinchableCollider", new Vector3(0f, 0.13f, 0f), new Vector3(0.85f, 0.26f, 1.9f));
                Box("MovilCargando", f.Content, f.P(x, 0.012f, z) + Quaternion.Euler(0f, f.Yaw(yaw), 0f) * new Vector3(0.62f, 0f, -0.6f), new Vector3(0.07f, 0.012f, 0.14f), f.M.Black, collider: false);
            }
            // Ropa tendida de pared a pared, junto a la fachada interior.
            Strut("CuerdaRopa", f.Content, f.P(10.98f, 2f, 9.9f), f.P(10.98f, 2f, 13.4f), 0.012f, a.Note);
            for (int i = 0; i < 5; i++)
                Box("RopaTendida", f.Content, f.P(10.95f, 1.72f, 10.2f + i * 0.68f), new Vector3(0.03f, 0.55f, 0.42f), i % 3 == 0 ? a.AirB : i % 3 == 1 ? a.Cup : a.Seam, collider: false);
            foreach (var (x, z, mat) in new[] { (2.4f, 8.5f, a.Cup), (2.9f, 8.45f, a.Air), (9.7f, 13.65f, a.Leather) })
            {
                Box("Mochila", f.Content, f.P(x, 0.24f, z), new Vector3(0.34f, 0.46f, 0.22f), mat, collider: false).transform.localRotation = Quaternion.Euler(-10f, Range(f.Rng, -20f, 20f), 0f);
                Box("BolsilloMochila", f.Content, f.P(x, 0.16f, z + 0.14f), new Vector3(0.26f, 0.2f, 0.08f), mat, collider: false);
            }
        }

        // ---------- Jefe ----------

        /// <summary>Jefe (6; x 1.9…11, z 14.1…20): mesa de cristal con dinero, sillón y la caja de la pared, detrás de un cuadro abierto.</summary>
        static void ActivityBoss(FlatBuild f, ActivityMats a)
        {
            const float x = 8.5f, z = 17f;
            Box("CristalJefe", f.Content, f.P(x, 0.75f, z), new Vector3(0.95f, 0.04f, 2f), a.Glass, collider: false);
            foreach (float ex in new[] { -0.4f, 0.4f })
            foreach (float ez in new[] { -0.9f, 0.9f })
                Strut("PataCristal", f.Content, f.P(x + ex, 0f, z + ez), f.P(x + ex, 0.74f, z + ez), 0.05f, a.Gold);
            ColliderBox(f.Content, "CristalJefeCollider", f.P(x, 0.39f, z), new Vector3(0.95f, 0.78f, 2f));
            for (int i = 0; i < 12; i++)
                Box("FajoJefe", f.Content, f.P(x - 0.2f + i % 3 * 0.1f, 0.79f + i / 6 * 0.035f, z + 0.35f + i % 6 / 3 * 0.2f), new Vector3(0.07f, 0.03f, 0.16f), a.Cash, collider: false);
            Box("ContadoraJefe", f.Content, f.P(x, 0.88f, z - 0.55f), new Vector3(0.3f, 0.22f, 0.28f), a.Seam, collider: false);
            Box("CifrasContadora", f.Content, f.P(x + 0.155f, 0.92f, z - 0.55f), new Vector3(0.01f, 0.05f, 0.14f), a.Feed, collider: false);
            Primitive(PrimitiveType.Cylinder, "Cenicero", f.Content, f.P(x + 0.25f, 0.785f, z - 0.1f), new Vector3(0.14f, 0.015f, 0.14f), a.Gold, keepCollider: false);

            // Sillón de respaldo alto: sin collider, para poder sentarse.
            var t = Node(f.Content, "SillonJefe", f.P(9.6f, 0f, z), f.Yaw(270f));
            Box("AsientoJefe", t, new Vector3(0f, 0.37f, 0.02f), new Vector3(0.68f, 0.18f, 0.64f), a.Seam, collider: false);
            Box("BaseJefe", t, new Vector3(0f, 0.14f, 0f), new Vector3(0.6f, 0.28f, 0.56f), a.Gold, collider: false);
            Box("RespaldoJefe", t, new Vector3(0f, 0.95f, -0.42f), new Vector3(0.72f, 1.2f, 0.14f), a.Leather, collider: false);
            Box("RemateJefe", t, new Vector3(0f, 1.57f, -0.42f), new Vector3(0.78f, 0.06f, 0.18f), a.Gold, collider: false);
            foreach (float e in new[] { -0.39f, 0.39f }) Box("BrazoJefe", t, new Vector3(e, 0.6f, -0.04f), new Vector3(0.1f, 0.08f, 0.6f), a.Gold, collider: false);

            // Caja empotrada: el cuadro que la tapaba está abierto como una puerta.
            const float sz = 14.95f;
            Box("CajaPared", f.Content, f.P(10.97f, 1.4f, sz), new Vector3(0.06f, 0.62f, 0.62f), f.M.Black, collider: false);
            Box("PuertaCajaPared", f.Content, f.P(10.93f, 1.4f, sz), new Vector3(0.04f, 0.5f, 0.5f), a.Safe, collider: false);
            Strut("RuedaCajaPared", f.Content, f.P(10.91f, 1.42f, sz), f.P(10.87f, 1.42f, sz), 0.13f, a.Chrome, cylinder: true);
            Box("CuadroAbierto", f.Content, f.P(10.62f, 1.4f, sz + 0.4f), new Vector3(0.76f, 0.8f, 0.04f), a.Gold, collider: false);
            Box("LienzoAbierto", f.Content, f.P(10.62f, 1.4f, sz + 0.425f), new Vector3(0.64f, 0.68f, 0.01f), a.Air, collider: false);
            f.Search("CajaPared", 9.9f, sz, new Vector3(10.75f, 1.35f, sz), LootSpot.Safe);

            // Lo que enseña a las visitas: un trofeo en su peana y la alfombra.
            Box("AlfombraJefe", f.Content, f.P(6f, 0.008f, 17f), new Vector3(2.6f, 0.016f, 3f), a.Leather, collider: false);
            Box("PeanaTrofeo", f.Content, f.P(2.5f, 0.45f, 19.4f), new Vector3(0.5f, 0.9f, 0.5f), a.Desk);
            Primitive(PrimitiveType.Cylinder, "CopaTrofeo", f.Content, f.P(2.5f, 1.12f, 19.4f), new Vector3(0.26f, 0.14f, 0.26f), a.Gold, keepCollider: false);
            Primitive(PrimitiveType.Cylinder, "PieTrofeo", f.Content, f.P(2.5f, 0.94f, 19.4f), new Vector3(0.12f, 0.05f, 0.12f), a.Gold, keepCollider: false);
        }
    }
}
