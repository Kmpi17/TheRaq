using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap vivienda (2026-12-14) sobre la planta común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>): salón junto a la
    /// fachada (2+3), cocina (1), baño (4), dormitorio principal (5) y cuarto de los niños (6, siempre vacío: nunca hay
    /// niños). Dos acabados con la misma distribución (<see cref="FlatBuild.Worn"/>): cuidado, con pantallas en las
    /// lámparas, o deteriorado, con bombillas desnudas, humedad y muebles rotos. Ningún mueble sale en otro tipo de piso.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static FlatLayout HomeFlatLayout(TrapMats m, bool worn) => new()
        {
            Joined = new[] { 2 },
            Passes = new[] { (1, 4.5f), (5, 6f) },
            DoorShift = new[] { 0f, 0f, 0f, 0.8f, -0.8f, 0f },
            Wall = worn ? m.Dirty : Mat("ParedPisoHabitado", new Color(0.74f, 0.68f, 0.56f)),
            Floor = worn
                ? TexturedMat("SueloLevantado", ProceduralTextures.FloorTiles("SueloLevantado", new Color(0.3f, 0.27f, 0.23f), new Color(0.22f, 0.2f, 0.17f), 931))
                : TexturedMat("TarimaTrap", ProceduralTextures.FloorTiles("TarimaTrap", new Color(0.42f, 0.3f, 0.2f), new Color(0.36f, 0.26f, 0.17f), 919)),
        };

        sealed class HomeMats
        {
            public Material Fabric, Cushion, Wood, Top, Front, Metal, Enamel, Porcelain, Tile, Curtain, Towel, Bedding, Pillow, Rug, Plant, Clay,
                Shade, Tv, Frame, Toy, ToyB, Book, Mirror, Brick, Damp, Safe;
        }

        static HomeMats PrepareHomeMats(bool worn)
        {
            string tag = worn ? "Vieja" : "";
            Material Two(string name, Color clean, Color old) => Mat(name + tag, worn ? old : clean);
            return new HomeMats
            {
                Fabric = Two("TelaSofaHogar", new Color(0.27f, 0.36f, 0.4f), new Color(0.3f, 0.29f, 0.24f)),
                Cushion = Two("CojinHogar", new Color(0.72f, 0.45f, 0.2f), new Color(0.42f, 0.33f, 0.22f)),
                Wood = Two("MuebleHogar", new Color(0.45f, 0.29f, 0.17f), new Color(0.31f, 0.23f, 0.16f)),
                Top = Two("EncimeraHogar", new Color(0.63f, 0.6f, 0.53f), new Color(0.43f, 0.4f, 0.34f)),
                Front = Two("FrenteCocina", new Color(0.76f, 0.73f, 0.63f), new Color(0.5f, 0.46f, 0.37f)),
                Metal = Mat("MetalHogar", new Color(0.55f, 0.56f, 0.57f)),
                Enamel = Two("EsmalteHogar", new Color(0.84f, 0.84f, 0.8f), new Color(0.6f, 0.57f, 0.48f)),
                Porcelain = Two("LozaBano", new Color(0.86f, 0.87f, 0.86f), new Color(0.63f, 0.61f, 0.53f)),
                Tile = Two("AzulejoBano", new Color(0.55f, 0.68f, 0.68f), new Color(0.42f, 0.47f, 0.44f)),
                Curtain = Two("CortinaBano", new Color(0.75f, 0.62f, 0.4f), new Color(0.5f, 0.47f, 0.38f)),
                Towel = Mat("ToallaHogar", new Color(0.5f, 0.2f, 0.22f)),
                Bedding = Two("ColchaHogar", new Color(0.36f, 0.22f, 0.36f), new Color(0.33f, 0.28f, 0.28f)),
                Pillow = Two("AlmohadaHogar", new Color(0.82f, 0.8f, 0.74f), new Color(0.6f, 0.56f, 0.46f)),
                Rug = Two("AlfombraHogar", new Color(0.46f, 0.17f, 0.14f), new Color(0.28f, 0.17f, 0.14f)),
                Plant = Mat("PlantaInterior", new Color(0.2f, 0.42f, 0.18f)),
                Clay = Mat("MacetaBarro", new Color(0.55f, 0.3f, 0.2f)),
                Shade = GlowMat("PantallaLamparaPiso", new Color(0.75f, 0.5f, 0.26f)),
                Tv = GlowMat("TeleHogar", new Color(0.34f, 0.46f, 0.6f)),
                Frame = Mat("MarcoFoto", new Color(0.15f, 0.12f, 0.1f)),
                Toy = Mat("JugueteRojo", new Color(0.68f, 0.16f, 0.12f)),
                ToyB = Mat("JugueteAzul", new Color(0.16f, 0.36f, 0.66f)),
                Book = Mat("LibroHogar", new Color(0.24f, 0.38f, 0.28f)),
                Mirror = Mat("EspejoHogar", new Color(0.5f, 0.57f, 0.6f)),
                Brick = Mat("LadrilloVisto", new Color(0.48f, 0.26f, 0.2f)),
                Damp = Mat("ManchaHumedad", new Color(0.33f, 0.31f, 0.25f)),
                Safe = Mat("CajaFuerteHogar", new Color(0.2f, 0.21f, 0.24f)),
            };
        }

        static void FurnishHomeFlat(FlatBuild f)
        {
            var h = PrepareHomeMats(f.Worn);
            HomeLights(f, h);
            HomeLiving(f, h);
            HomeKitchen(f, h);
            HomeBathroom(f, h);
            HomeBedroom(f, h);
            HomeKidsRoom(f, h);
            if (f.Worn) HomeDecay(f, h);

            // Por orden: los dos primeros son los que quedan con el piso rehaciéndose (sin jefe).
            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.Post(OccupantRole.Lounger, -7.6f, 3.4f, 180f, NpcActivity.Warm);
            f.Post(OccupantRole.Sleeper, 5.4f, 9.03f, 0f, NpcActivity.Sit);
            f.Post(OccupantRole.Boss, -7.3f, 14f, 270f, NpcActivity.Sit);
        }

        // ---------- Luz ----------

        /// <summary>
        /// Las mismas luces en los dos acabados. Cuidado: pantallas y tubo en la cocina. Deteriorado: bombillas desnudas,
        /// la del baño fundida (queda un aplique flojo) y la del cuarto de los niños, que parpadea (<see cref="LightFlicker"/>).
        /// </summary>
        static void HomeLights(FlatBuild f, HomeMats h)
        {
            var warm = new Color(1f, 0.78f, 0.5f);
            var lamp = f.Worn ? FlatLamp.Bulb : FlatLamp.Shade;
            FlatHallLights(f, lamp, warm);
            foreach (int room in new[] { 2, 3, 5 }) FlatRoomLight(f, room, lamp, warm);
            FlatRoomLight(f, 1, FlatLamp.Tube, new Color(0.95f, 0.96f, 0.9f));
            var kids = FlatRoomLight(f, 6, lamp, warm);
            if (!f.Worn)
            {
                FlatRoomLight(f, 4, lamp, warm);
                return;
            }
            kids.gameObject.AddComponent<LightFlicker>();
            var dead = Node(f.Content, "BombillaFundida", f.P(6.45f, 0f, 5f));
            NoShadow(Strut("Cable", dead, new Vector3(0f, FlatH, 0f), new Vector3(0f, 2.35f, 0f), 0.012f, f.M.Black));
            NoShadow(Primitive(PrimitiveType.Sphere, "Bombilla", dead, new Vector3(0f, 2.3f, 0f), Vector3.one * 0.12f, h.Damp, keepCollider: false));
            // Aplique encima del espejo: la única que queda en el baño.
            FlatMainLight(Node(f.Content, "LuzPrincipal", f.P(5.4f, 0f, 2.5f)), warm, 1.1f);
            NoShadow(Strut("ApliqueBano", f.Content, f.P(5.15f, 2.2f, 2.12f), f.P(5.65f, 2.2f, 2.12f), 0.08f, GlowMat("ApliqueBano", new Color(0.8f, 0.6f, 0.36f)), cylinder: true));
        }

        // ---------- Salón ----------

        /// <summary>Salón 2+3 (x −11…−1.9, z 8.1…20): el sofá del jefe frente a la tele, otro de lado, mesa de comedor y estantería.</summary>
        static void HomeLiving(FlatBuild f, HomeMats h)
        {
            Box("Alfombra", f.Content, f.P(-9.1f, 0.008f, 14f), new Vector3(2.4f, 0.016f, 3f), h.Rug, collider: false);
            HomeSofa(f, h, -7.3f, 14f, 270f, 2.2f, seated: true);
            HomeSofa(f, h, -9.4f, 16.9f, 180f, 1.6f, seated: false);

            var tv = Node(f.Content, "MuebleTele", f.P(-10.72f, 0f, 14f), f.Yaw(90f));
            Box("CuerpoMuebleTele", tv, new Vector3(0f, 0.24f, 0f), new Vector3(2f, 0.44f, 0.45f), h.Wood);
            foreach (float e in new[] { -0.66f, 0f, 0.66f })
                Box("HuecoMuebleTele", tv, new Vector3(e, 0.26f, 0.22f), new Vector3(0.58f, 0.3f, 0.02f), f.M.Black, collider: false);
            Box("Consola", tv, new Vector3(0.66f, 0.2f, 0.235f), new Vector3(0.34f, 0.07f, 0.02f), h.Enamel, collider: false);
            Box("PieTele", tv, new Vector3(0f, 0.5f, -0.02f), new Vector3(0.5f, 0.08f, 0.22f), f.M.Black, collider: false);
            Box("CuerpoTele", tv, new Vector3(0f, 0.92f, -0.04f), new Vector3(1.3f, 0.78f, 0.06f), f.M.Black, collider: false);
            Box("PantallaTele", tv, new Vector3(0f, 0.92f, -0.005f), new Vector3(1.22f, 0.7f, 0.01f), h.Tv, collider: false);
            if (f.Worn) Strut("GrietaTele", tv, new Vector3(-0.5f, 0.64f, 0.003f), new Vector3(0.1f, 1.24f, 0.003f), 0.008f, f.M.Black);
            FlatSmallLight(f, f.P(-10.2f, 0.95f, 14f), new Color(0.55f, 0.7f, 1f), 0.6f, 3f);

            Box("MesaBaja", f.Content, f.P(-8.85f, 0.38f, 14f), new Vector3(0.45f, 0.05f, 1.1f), h.Wood, collider: false);
            foreach (float e in new[] { -0.45f, 0.45f }) Box("PataMesaBaja", f.Content, f.P(-8.85f, 0.18f, 14f + e), new Vector3(0.36f, 0.36f, 0.05f), h.Wood, collider: false);
            ColliderBox(f.Content, "MesaBajaCollider", f.P(-8.85f, 0.2f, 14f), new Vector3(0.45f, 0.4f, 1.1f));
            Box("MandoConsola", f.Content, f.P(-8.8f, 0.425f, 13.75f), new Vector3(0.1f, 0.04f, 0.16f), f.M.Black, collider: false);
            Box("CajaPizza", f.Content, f.P(-8.85f, 0.425f, 14.25f), new Vector3(0.36f, 0.04f, 0.36f), f.M.Pizza, collider: false);

            // Lámpara de pie en la esquina (rota y apagada en la deteriorada).
            var lamp = Node(f.Content, "LamparaPie", f.P(-10.6f, 0f, 11.9f));
            if (f.Worn) lamp.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Primitive(PrimitiveType.Cylinder, "BaseLampara", lamp, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.02f, 0.3f), h.Metal, keepCollider: false);
            Strut("PieLampara", lamp, Vector3.zero, new Vector3(0f, 1.45f, 0f), 0.03f, h.Metal);
            Primitive(PrimitiveType.Cylinder, "Pantalla", lamp, new Vector3(0f, 1.55f, 0f), new Vector3(0.35f, 0.12f, 0.35f), f.Worn ? h.Curtain : h.Shade, keepCollider: false);
            if (!f.Worn) FlatSmallLight(f, f.P(-10.4f, 1.3f, 11.9f), new Color(1f, 0.8f, 0.55f), 0.5f);

            // Estantería con libros, un altavoz y fotos.
            var shelf = Node(f.Content, "EstanteriaSalon", f.P(-10.8f, 0f, 9.6f), f.Yaw(90f));
            Box("FondoEstanteria", shelf, new Vector3(0f, 0.95f, -0.16f), new Vector3(1.4f, 1.9f, 0.03f), h.Wood, collider: false);
            foreach (float e in new[] { -0.69f, 0.69f }) Box("LadoEstanteria", shelf, new Vector3(e, 0.95f, 0f), new Vector3(0.04f, 1.9f, 0.34f), h.Wood, collider: false);
            for (int i = 0; i < 5; i++)
            {
                float y = 0.05f + i * 0.45f;
                bool broken = f.Worn && i == 2;
                Box("BaldaSalon", shelf, new Vector3(0f, y, 0f), new Vector3(1.36f, 0.04f, 0.33f), h.Wood, collider: false).transform.localRotation = Quaternion.Euler(0f, 0f, broken ? 9f : 0f);
                if (i == 4 || broken) continue;
                int books = f.Worn ? 4 : 11;
                for (int b = 0; b < books; b++)
                {
                    float bh = Range(f.Rng, 0.2f, 0.31f);
                    Box("Libro", shelf, new Vector3(-0.6f + b * 0.062f + (i % 2) * 0.3f, y + 0.02f + bh / 2f, 0.02f), new Vector3(0.045f, bh, 0.2f), (b + i) % 4 == 0 ? h.Toy : (b + i) % 3 == 0 ? h.ToyB : h.Book, collider: false);
                }
            }
            ColliderBox(shelf, "EstanteriaSalonCollider", new Vector3(0f, 0.95f, 0f), new Vector3(1.42f, 1.9f, 0.36f)).AddComponent<NoClimb>();
            f.Search("Estanteria", -9.55f, 9.6f, new Vector3(-10.5f, 1.1f, 9.6f), LootSpot.Shelf);

            // Mesa de comedor con cuatro sillas (una caída en la deteriorada).
            const float tx = -5.6f, tz = 17.4f;
            Box("MesaComedor", f.Content, f.P(tx, 0.74f, tz), new Vector3(1.6f, 0.05f, 0.9f), h.Wood, collider: false);
            foreach (float ex in new[] { -0.7f, 0.7f })
            foreach (float ez in new[] { -0.36f, 0.36f })
                Box("PataComedor", f.Content, f.P(tx + ex, 0.36f, tz + ez), new Vector3(0.07f, 0.72f, 0.07f), h.Wood, collider: false);
            ColliderBox(f.Content, "MesaComedorCollider", f.P(tx, 0.38f, tz), new Vector3(1.6f, 0.76f, 0.9f));
            foreach (float ex in new[] { -0.4f, 0.4f })
            foreach (float s in new[] { -1f, 1f })
                HomeChair(f, h, tx + ex, tz + s * 0.65f, s < 0f ? 0f : 180f, f.Worn && ex > 0f && s < 0f);
            for (int i = 0; i < 3; i++)
                Primitive(PrimitiveType.Cylinder, "PlatoComedor", f.Content, f.P(tx - 0.5f + i * 0.45f, 0.775f, tz + (i % 2 - 0.5f) * 0.4f), new Vector3(0.24f, 0.008f, 0.24f), h.Porcelain, keepCollider: false);

            for (int i = 0; i < 4; i++)
                Poster(f.Content, f.P(-1.9f, 1.65f + i % 2 * 0.12f, 12.9f + i * 0.5f), f.Dir(Vector3.left), i % 2 == 0 ? h.Frame : h.Wood, 0.3f, 0.38f, f.Rng);
            HomePlant(f, h, -2.35f, 14.4f);
        }

        /// <summary>Sofá de tela. <paramref name="seated"/>: se usa, y solo el respaldo corta el paso para poder sentarse.</summary>
        static void HomeSofa(FlatBuild f, HomeMats h, float x, float z, float yaw, float width, bool seated)
        {
            var t = Node(f.Content, "SofaHogar", f.P(x, 0f, z), f.Yaw(yaw));
            Box("BaseSofa", t, new Vector3(0f, 0.2f, 0f), new Vector3(width, 0.32f, 0.84f), h.Fabric, collider: false);
            Box("RespaldoSofa", t, new Vector3(0f, 0.52f, -0.5f), new Vector3(width, 0.84f, 0.22f), h.Fabric);
            foreach (float e in new[] { -1f, 1f }) Box("BrazoSofa", t, new Vector3(e * (width / 2f + 0.08f), 0.32f, -0.05f), new Vector3(0.18f, 0.6f, 0.95f), h.Fabric, collider: false);
            int seats = Mathf.RoundToInt(width / 0.75f);
            for (int i = 0; i < seats; i++)
            {
                float sx = ((i + 0.5f) / seats - 0.5f) * width;
                bool missing = f.Worn && i == seats - 1;
                if (!missing) Box("AsientoSofa", t, new Vector3(sx, 0.41f, 0.04f), new Vector3(width / seats - 0.02f, 0.1f, 0.78f), h.Fabric, collider: false);
                if (i != 1) Box("CojinSofa", t, new Vector3(sx, 0.62f, -0.32f), new Vector3(0.4f, 0.36f, 0.12f), h.Cushion, collider: false).transform.localRotation = Quaternion.Euler(-14f, Range(f.Rng, -8f, 8f), Range(f.Rng, -8f, 8f));
            }
            if (!seated) ColliderBox(t, "SofaHogarCollider", new Vector3(0f, 0.23f, 0f), new Vector3(width + 0.3f, 0.46f, 0.9f));
        }

        static void HomeChair(FlatBuild f, HomeMats h, float x, float z, float yaw, bool fallen)
        {
            var t = Node(f.Content, "SillaComedor", f.P(x, 0f, z), f.Yaw(yaw + Range(f.Rng, -8f, 8f)));
            if (fallen)
            {
                t.localPosition += Vector3.back * 0.35f + Vector3.up * 0.2f;
                t.localRotation *= Quaternion.Euler(-90f, 0f, 0f);
            }
            Box("AsientoSilla", t, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.42f), h.Wood, collider: false);
            foreach (float ex in new[] { -0.18f, 0.18f })
            {
                Box("PataSilla", t, new Vector3(ex, 0.22f, 0.18f), new Vector3(0.04f, 0.44f, 0.04f), h.Wood, collider: false);
                Box("MontanteSilla", t, new Vector3(ex, 0.47f, -0.19f), new Vector3(0.04f, 0.94f, 0.04f), h.Wood, collider: false);
            }
            foreach (float y in new[] { 0.66f, 0.86f }) Box("TravesanoSilla", t, new Vector3(0f, y, -0.19f), new Vector3(0.36f, 0.09f, 0.025f), h.Wood, collider: false);
        }

        /// <summary>Planta de maceta; seca y caída en la deteriorada.</summary>
        static void HomePlant(FlatBuild f, HomeMats h, float x, float z)
        {
            Primitive(PrimitiveType.Cylinder, "MacetaSalon", f.Content, f.P(x, 0.2f, z), new Vector3(0.34f, 0.2f, 0.34f), h.Clay, keepCollider: false);
            for (int i = 0; i < 7; i++)
            {
                var turn = Quaternion.Euler(f.Worn ? Range(f.Rng, 60f, 85f) : Range(f.Rng, 12f, 40f), i * 51f, 0f);
                var from = f.P(x, 0.4f, z);
                Strut("TalloSalon", f.Content, from, from + turn * Vector3.up * (f.Worn ? 0.35f : 0.75f), 0.05f, f.Worn ? h.Damp : h.Plant);
            }
            ColliderBox(f.Content, "MacetaSalonCollider", f.P(x, 0.2f, z), new Vector3(0.34f, 0.4f, 0.34f));
        }

        // ---------- Cocina ----------

        /// <summary>Cocina (1; x −11…−1.9, z 2…7.9): encimera contra la pared de la entrada, nevera y mesa redonda.</summary>
        static void HomeKitchen(FlatBuild f, HomeMats h)
        {
            const float z = 2.33f, x0 = -10.95f, x1 = -6.75f;
            float mid = (x0 + x1) / 2f, length = x1 - x0;
            Box("MuebleCocina", f.Content, f.P(mid, 0.44f, z), new Vector3(length, 0.86f, 0.6f), h.Front, collider: false);
            Box("EncimeraCocina", f.Content, f.P(mid, 0.89f, z + 0.01f), new Vector3(length, 0.05f, 0.64f), h.Top, collider: false);
            ColliderBox(f.Content, "CocinaCollider", f.P(mid, 0.46f, z), new Vector3(length, 0.92f, 0.64f));
            for (int i = 0; i < 7; i++)
            {
                float x = x0 + (i + 0.5f) * length / 7f;
                if (i == 5) continue; // la cocina de gas
                bool missing = f.Worn && i == 3;
                Box("PuertaCocina", f.Content, f.P(x, 0.42f, z + 0.305f), new Vector3(0.55f, 0.66f, 0.02f), missing ? f.M.Black : h.Front, collider: false);
                Box("CajonCocina", f.Content, f.P(x, 0.8f, z + 0.305f), new Vector3(0.55f, 0.11f, 0.02f), h.Front, collider: false);
                if (!missing) Box("TiradorCocina", f.Content, f.P(x, 0.8f, z + 0.325f), new Vector3(0.14f, 0.02f, 0.02f), h.Metal, collider: false);
            }
            // Cocina de gas, con una olla puesta.
            float gx = x0 + 5.5f * length / 7f;
            Box("CocinaGas", f.Content, f.P(gx, 0.46f, z + 0.02f), new Vector3(0.6f, 0.92f, 0.64f), h.Enamel, collider: false);
            Box("PuertaHorno", f.Content, f.P(gx, 0.42f, z + 0.345f), new Vector3(0.48f, 0.4f, 0.02f), f.M.Black, collider: false);
            foreach (float ex in new[] { -0.15f, 0.15f })
            foreach (float ez in new[] { -0.14f, 0.16f })
                Primitive(PrimitiveType.Cylinder, "Quemador", f.Content, f.P(gx + ex, 0.925f, z + ez), new Vector3(0.18f, 0.008f, 0.18f), f.M.Black, keepCollider: false);
            for (int i = 0; i < 4; i++) Box("MandoGas", f.Content, f.P(gx - 0.21f + i * 0.14f, 0.83f, z + 0.35f), new Vector3(0.05f, 0.05f, 0.03f), f.M.Black, collider: false);
            Primitive(PrimitiveType.Cylinder, "Olla", f.Content, f.P(gx - 0.15f, 1.01f, z + 0.16f), new Vector3(0.24f, 0.08f, 0.24f), h.Metal, keepCollider: false);
            // Fregadero, armarios altos y cacharros.
            Box("Fregadero", f.Content, f.P(-9.45f, 0.917f, z + 0.02f), new Vector3(0.6f, 0.012f, 0.4f), h.Metal, collider: false);
            Box("SenoFregadero", f.Content, f.P(-9.45f, 0.921f, z + 0.02f), new Vector3(0.48f, 0.01f, 0.3f), f.M.Black, collider: false);
            Strut("Grifo", f.Content, f.P(-9.45f, 0.92f, 2.12f), f.P(-9.45f, 1.18f, 2.2f), 0.03f, h.Metal);
            Strut("CanoGrifo", f.Content, f.P(-9.45f, 1.18f, 2.2f), f.P(-9.45f, 1.15f, 2.36f), 0.025f, h.Metal);
            for (int i = 0; i < 6; i++)
            {
                if (f.Worn && i is 1 or 4) continue;
                Box("ArmarioAlto", f.Content, f.P(x0 + 0.35f + i * 0.7f, 1.85f, 2.2f), new Vector3(0.68f, 0.66f, 0.34f), h.Front, collider: false);
                Box("TiradorAlto", f.Content, f.P(x0 + 0.58f + i * 0.7f, 1.6f, 2.38f), new Vector3(0.02f, 0.12f, 0.02f), h.Metal, collider: false);
            }
            for (int i = 0; i < (f.Worn ? 6 : 3); i++)
                Primitive(PrimitiveType.Cylinder, "PlatoCocina", f.Content, f.P(-8.65f + Range(f.Rng, -0.03f, 0.03f), 0.925f + i * 0.018f, z), new Vector3(0.24f, 0.008f, 0.24f), h.Porcelain, keepCollider: false);
            f.Search("CajonesCocina", -9.6f, 3.4f, new Vector3(-9.6f, 0.8f, 2.65f), LootSpot.Drawer);

            var fridge = Node(f.Content, "NeveraHogar", f.P(-6.3f, 0f, 2.4f));
            Box("CuerpoNevera", fridge, new Vector3(0f, 0.9f, 0f), new Vector3(0.75f, 1.8f, 0.7f), h.Enamel).AddComponent<NoClimb>();
            Box("JuntaNevera", fridge, new Vector3(0f, 1.2f, 0.352f), new Vector3(0.74f, 0.02f, 0.01f), f.M.Black, collider: false);
            foreach (float y in new[] { 0.95f, 1.4f }) Box("TiradorNevera", fridge, new Vector3(-0.31f, y, 0.375f), new Vector3(0.03f, 0.3f, 0.04f), h.Metal, collider: false);
            for (int i = 0; i < 4; i++) Box("ImanNevera", fridge, new Vector3(Range(f.Rng, -0.15f, 0.28f), Range(f.Rng, 1.3f, 1.65f), 0.355f), new Vector3(0.06f, 0.06f, 0.01f), i % 2 == 0 ? h.Toy : h.ToyB, collider: false);

            Primitive(PrimitiveType.Cylinder, "MesaCocina", f.Content, f.P(-9.2f, 0.73f, 5.6f), new Vector3(1.1f, 0.025f, 1.1f), h.Top, keepCollider: false);
            Primitive(PrimitiveType.Cylinder, "PieMesaCocina", f.Content, f.P(-9.2f, 0.36f, 5.6f), new Vector3(0.1f, 0.36f, 0.1f), h.Metal, keepCollider: false);
            ColliderBox(f.Content, "MesaCocinaCollider", f.P(-9.2f, 0.38f, 5.6f), new Vector3(0.95f, 0.76f, 0.95f));
            HomeChair(f, h, -9.2f, 6.35f, 180f, false);
            HomeChair(f, h, -10f, 5.6f, 90f, false);
            Primitive(PrimitiveType.Cylinder, "TazaCocina", f.Content, f.P(-9f, 0.8f, 5.5f), new Vector3(0.09f, 0.05f, 0.09f), h.Toy, keepCollider: false);
        }

        // ---------- Baño ----------

        /// <summary>Baño (4; x 1.9…11, z 2…7.9): azulejo a media altura, bañera con cortina, váter, lavabo y la lavadora.</summary>
        static void HomeBathroom(FlatBuild f, HomeMats h)
        {
            const float tileH = 1.25f;
            foreach (var (pos, size) in new[]
            {
                (new Vector3(6.45f, tileH / 2f, 2.03f), new Vector3(9.1f, tileH, 0.02f)),
                (new Vector3(10.99f, tileH / 2f, 4.95f), new Vector3(0.02f, tileH, 5.85f)),
                (new Vector3(6.45f, tileH / 2f, 7.915f), new Vector3(9.1f, tileH, 0.02f)),
            })
            {
                Box("AzulejoBano", f.Content, f.P(pos.x, pos.y, pos.z), size, h.Tile, collider: false);
                Box("CenefaBano", f.Content, f.P(pos.x, tileH, pos.z), new Vector3(size.x + 0.01f, 0.05f, size.z + 0.01f), h.Porcelain, collider: false);
            }

            // Bañera contra la pared del fondo, con la cortina corrida a un lado.
            var tub = Node(f.Content, "Banera", f.P(10.55f, 0f, 5f));
            Box("FondoBanera", tub, new Vector3(0f, 0.12f, 0f), new Vector3(0.8f, 0.22f, 1.8f), h.Porcelain, collider: false);
            foreach (float e in new[] { -0.37f, 0.37f }) Box("LadoBanera", tub, new Vector3(e, 0.32f, 0f), new Vector3(0.08f, 0.5f, 1.8f), h.Porcelain, collider: false);
            foreach (float e in new[] { -0.86f, 0.86f }) Box("CabeceraBanera", tub, new Vector3(0f, 0.32f, e), new Vector3(0.8f, 0.5f, 0.08f), h.Porcelain, collider: false);
            ColliderBox(tub, "BaneraCollider", new Vector3(0f, 0.29f, 0f), new Vector3(0.84f, 0.58f, 1.84f));
            Strut("BarraCortina", f.Content, f.P(10.12f, 2.05f, 4.05f), f.P(10.12f, 2.05f, 5.95f), 0.025f, h.Metal);
            for (int i = 0; i < (f.Worn ? 3 : 6); i++)
                Box("PliegueCortina", f.Content, f.P(10.12f + (i % 2 - 0.5f) * 0.05f, 1.2f, 4.12f + i * 0.11f), new Vector3(0.03f, 1.66f, 0.12f), h.Curtain, collider: false);
            Strut("Alcachofa", f.Content, f.P(10.97f, 2.05f, 5.6f), f.P(10.75f, 1.95f, 5.6f), 0.03f, h.Metal);

            // Váter: el escondite está en la cisterna.
            var wc = Node(f.Content, "Vater", f.P(8.2f, 0f, 2.4f));
            Box("PieVater", wc, new Vector3(0f, 0.18f, 0.05f), new Vector3(0.26f, 0.36f, 0.4f), h.Porcelain, collider: false);
            Primitive(PrimitiveType.Cylinder, "TazaVater", wc, new Vector3(0f, 0.37f, 0.12f), new Vector3(0.42f, 0.05f, 0.5f), h.Porcelain, keepCollider: false);
            Box("CisternaVater", wc, new Vector3(0f, 0.62f, -0.25f), new Vector3(0.46f, 0.42f, 0.2f), h.Porcelain, collider: false);
            Box("TapaCisterna", wc, new Vector3(f.Worn ? 0.08f : 0f, 0.845f, -0.25f), new Vector3(0.5f, 0.03f, 0.24f), h.Porcelain, collider: false).transform.localRotation = Quaternion.Euler(0f, f.Worn ? 14f : 0f, 0f);
            ColliderBox(wc, "VaterCollider", new Vector3(0f, 0.4f, -0.02f), new Vector3(0.5f, 0.8f, 0.72f));
            Strut("RolloPapel", f.Content, f.P(8.62f, 0.75f, 2.1f), f.P(8.74f, 0.75f, 2.1f), 0.11f, h.Pillow, cylinder: true);
            f.Search("Cisterna", 8.2f, 3.5f, new Vector3(8.2f, 0.8f, 2.5f), LootSpot.Stash);

            // Lavabo con mueble y espejo.
            Box("MuebleLavabo", f.Content, f.P(5.4f, 0.4f, 2.3f), new Vector3(0.9f, 0.8f, 0.5f), h.Wood);
            Box("Lavabo", f.Content, f.P(5.4f, 0.84f, 2.31f), new Vector3(0.94f, 0.08f, 0.54f), h.Porcelain, collider: false);
            Strut("GrifoLavabo", f.Content, f.P(5.4f, 0.88f, 2.12f), f.P(5.4f, 1.02f, 2.24f), 0.03f, h.Metal);
            Box("Espejo", f.Content, f.P(5.4f, 1.6f, 2.05f), new Vector3(0.8f, 0.8f, 0.02f), h.Mirror, collider: false);
            if (f.Worn) foreach (float e in new[] { -0.3f, 0.1f }) Strut("GrietaEspejo", f.Content, f.P(5.4f + e, 1.25f, 2.063f), f.P(5.4f - e * 0.5f, 1.95f, 2.063f), 0.008f, f.M.Black);

            // Lavadora y cesto, en la esquina de la entrada.
            var washer = Node(f.Content, "Lavadora", f.P(2.6f, 0f, 2.38f));
            Box("CuerpoLavadora", washer, new Vector3(0f, 0.45f, 0f), new Vector3(0.62f, 0.9f, 0.62f), h.Enamel);
            Strut("OjoLavadora", washer, new Vector3(0f, 0.45f, 0.31f), new Vector3(0f, 0.45f, 0.335f), 0.4f, f.M.Black, cylinder: true);
            Box("MandosLavadora", washer, new Vector3(0.12f, 0.82f, 0.315f), new Vector3(0.3f, 0.06f, 0.01f), f.M.Black, collider: false);
            Primitive(PrimitiveType.Cylinder, "CestoRopa", f.Content, f.P(3.5f, 0.28f, 2.4f), new Vector3(0.46f, 0.28f, 0.46f), h.Curtain, keepCollider: false);
            ColliderBox(f.Content, "CestoCollider", f.P(3.5f, 0.28f, 2.4f), new Vector3(0.42f, 0.56f, 0.42f));
            Box("RopaCesto", f.Content, f.P(3.5f, 0.6f, 2.4f), new Vector3(0.34f, 0.12f, 0.3f), h.Towel, collider: false).transform.localRotation = Quaternion.Euler(8f, 30f, 6f);
            Strut("Toallero", f.Content, f.P(4.2f, 1.45f, 7.86f), f.P(5.2f, 1.45f, 7.86f), 0.025f, h.Metal);
            Box("Toalla", f.Content, f.P(4.6f, 1.15f, 7.84f), new Vector3(0.45f, 0.62f, 0.03f), h.Towel, collider: false);
            Box("AlfombrillaBano", f.Content, f.P(9.6f, 0.012f, 5f), new Vector3(0.6f, 0.024f, 0.95f), h.Towel, collider: false);
        }

        // ---------- Dormitorio ----------

        /// <summary>Dormitorio principal (5; x 1.9…11, z 8.1…13.9): cama grande, armario, cómoda con la caja fuerte y la butaca del que duerme al lado.</summary>
        static void HomeBedroom(FlatBuild f, HomeMats h)
        {
            var bed = Node(f.Content, "CamaMatrimonio", f.P(9.9f, 0f, 11f), f.Yaw(270f)); // cabecero en la pared del fondo
            Box("SomierCama", bed, new Vector3(0f, 0.17f, 0f), new Vector3(1.7f, 0.26f, 2.05f), h.Wood, collider: false);
            Box("ColchonCama", bed, new Vector3(0f, 0.41f, 0f), new Vector3(1.62f, 0.22f, 2f), h.Pillow, collider: false);
            Box("ColchaCama", bed, new Vector3(0.02f, 0.5f, 0.3f), new Vector3(1.72f, 0.1f, 1.4f), h.Bedding, collider: false).transform.localRotation = Quaternion.Euler(0f, f.Worn ? 9f : 1.5f, 0f);
            Box("CabeceroCama", bed, new Vector3(0f, 0.6f, -1.04f), new Vector3(1.8f, 1.1f, 0.07f), h.Wood, collider: false);
            foreach (float e in new[] { -0.4f, 0.4f }) Box("AlmohadaCama", bed, new Vector3(e, 0.57f, -0.72f), new Vector3(0.66f, 0.14f, 0.4f), h.Pillow, collider: false).transform.localRotation = Quaternion.Euler(-8f, e * 14f, 0f);
            ColliderBox(bed, "CamaMatrimonioCollider", new Vector3(0f, 0.28f, 0f), new Vector3(1.75f, 0.56f, 2.1f));
            foreach (float z in new[] { 9.75f, 12.25f })
            {
                Box("Mesilla", f.Content, f.P(10.68f, 0.26f, z), new Vector3(0.5f, 0.52f, 0.45f), h.Wood);
                Box("CajonMesilla", f.Content, f.P(10.42f, 0.36f, z), new Vector3(0.02f, 0.2f, 0.38f), h.Front, collider: false);
            }
            Primitive(PrimitiveType.Cylinder, "DespertadorMesilla", f.Content, f.P(10.65f, 0.56f, 9.75f), new Vector3(0.12f, 0.04f, 0.12f), h.Toy, keepCollider: false);

            var closet = Node(f.Content, "ArmarioRopero", f.P(3.9f, 0f, 13.6f), 180f);
            Box("CuerpoArmario", closet, new Vector3(0f, 1.05f, 0f), new Vector3(1.8f, 2.1f, 0.58f), h.Wood).AddComponent<NoClimb>();
            foreach (float e in new[] { -0.45f, 0.45f })
            {
                bool open = f.Worn && e > 0f;
                var leaf = Box("HojaArmario", closet, new Vector3(open ? 0.95f : e, 1.05f, open ? 0.62f : 0.305f), new Vector3(0.86f, 1.96f, 0.03f), h.Front, collider: false);
                if (open)
                {
                    leaf.transform.localRotation = Quaternion.Euler(0f, 82f, 0f);
                    Box("HuecoArmario", closet, new Vector3(e, 1.05f, 0.292f), new Vector3(0.84f, 1.94f, 0.01f), f.M.Black, collider: false);
                }
                else Box("TiradorArmario", closet, new Vector3(e > 0f ? 0.08f : -0.08f, 1.05f, 0.335f), new Vector3(0.025f, 0.2f, 0.03f), h.Metal, collider: false);
            }
            f.Search("Armario", 3.9f, 12.4f, new Vector3(3.9f, 1.1f, 13.25f), LootSpot.Closet);

            // Cómoda contra la pared del baño: la puerta de abajo esconde la caja fuerte.
            var chest = Node(f.Content, "ComodaCaja", f.P(7.1f, 0f, 8.35f));
            Box("CuerpoComoda", chest, new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 0.5f), h.Wood);
            for (int i = 0; i < 3; i++) Box("CajonComoda", chest, new Vector3(-0.34f, 0.18f + i * 0.28f, 0.255f), new Vector3(0.56f, 0.24f, 0.02f), h.Front, collider: false);
            Box("HuecoCaja", chest, new Vector3(0.32f, 0.44f, 0.252f), new Vector3(0.58f, 0.78f, 0.01f), f.M.Black, collider: false);
            Box("PuertaCajaHogar", chest, new Vector3(0.32f, 0.42f, 0.265f), new Vector3(0.46f, 0.5f, 0.03f), h.Safe, collider: false);
            Strut("RuedaCajaHogar", chest, new Vector3(0.28f, 0.46f, 0.28f), new Vector3(0.28f, 0.46f, 0.31f), 0.11f, h.Metal, cylinder: true);
            Box("JoyeroComoda", chest, new Vector3(-0.3f, 0.95f, 0f), new Vector3(0.28f, 0.1f, 0.2f), h.Towel, collider: false);
            f.Search("CajaFuerte", 7.2f, 9.5f, new Vector3(7.4f, 0.5f, 8.65f), LootSpot.Safe);

            // Butaca del que duerme: solo el respaldo corta el paso.
            var chair = Node(f.Content, "ButacaDormitorio", f.P(5.4f, 0f, 8.93f));
            Box("BaseButaca", chair, new Vector3(0f, 0.24f, 0.02f), new Vector3(0.7f, 0.4f, 0.72f), h.Bedding, collider: false);
            Box("RespaldoButaca", chair, new Vector3(0f, 0.7f, -0.5f), new Vector3(0.78f, 1.05f, 0.18f), h.Bedding);
            foreach (float e in new[] { -0.41f, 0.41f }) Box("BrazoButaca", chair, new Vector3(e, 0.34f, -0.02f), new Vector3(0.12f, 0.58f, 0.78f), h.Wood, collider: false);
            Box("AlfombraDormitorio", f.Content, f.P(7.6f, 0.008f, 11.2f), new Vector3(1.6f, 0.016f, 2.2f), h.Rug, collider: false);
        }

        // ---------- Cuarto de los niños ----------

        /// <summary>Cuarto 6 (x 1.9…11, z 14.1…20): literas, cajonera y juguetes; en la deteriorada, colchones en el suelo. Siempre vacío.</summary>
        static void HomeKidsRoom(FlatBuild f, HomeMats h)
        {
            if (f.Worn)
            {
                foreach (var (x, z, yaw) in new[] { (9.95f, 19.4f, 2f), (9.97f, 14.68f, -2f) })
                {
                    var t = Node(f.Content, "ColchonSuelo", f.P(x, 0f, z), f.Yaw(90f + yaw));
                    Box("Colchon", t, new Vector3(0f, 0.1f, 0f), new Vector3(0.95f, 0.18f, 1.95f), h.Pillow, collider: false);
                    Box("ManchaColchon", t, new Vector3(0.1f, 0.192f, 0.2f), new Vector3(0.4f, 0.006f, 0.5f), h.Damp, collider: false);
                    Box("MantaColchon", t, new Vector3(-0.05f, 0.22f, 0.4f), new Vector3(1f, 0.06f, 0.95f), h.Bedding, collider: false).transform.localRotation = Quaternion.Euler(0f, 16f, 0f);
                    ColliderBox(t, "ColchonSueloCollider", new Vector3(0f, 0.12f, 0f), new Vector3(0.95f, 0.24f, 1.95f));
                }
            }
            else
            {
                var bunk = Node(f.Content, "Litera", f.P(10.45f, 0f, 18.7f));
                foreach (float ex in new[] { -0.47f, 0.47f })
                foreach (float ez in new[] { -1f, 1f })
                    Box("PosteLitera", bunk, new Vector3(ex, 0.85f, ez), new Vector3(0.07f, 1.7f, 0.07f), h.Wood, collider: false);
                foreach (float y in new[] { 0.3f, 1.25f })
                {
                    Box("SomierLitera", bunk, new Vector3(0f, y, 0f), new Vector3(0.95f, 0.08f, 2f), h.Wood, collider: false);
                    Box("ColchonLitera", bunk, new Vector3(0f, y + 0.12f, 0f), new Vector3(0.86f, 0.16f, 1.92f), h.Pillow, collider: false);
                    Box("ColchaLitera", bunk, new Vector3(0f, y + 0.2f, -0.2f), new Vector3(0.9f, 0.05f, 1.4f), y > 1f ? h.ToyB : h.Toy, collider: false);
                }
                Box("BarandillaLitera", bunk, new Vector3(-0.47f, 1.56f, 0.2f), new Vector3(0.04f, 0.1f, 1.5f), h.Wood, collider: false);
                for (int i = 0; i < 4; i++) Box("PeldanoLitera", bunk, new Vector3(-0.5f, 0.35f + i * 0.28f, -0.78f), new Vector3(0.04f, 0.04f, 0.36f), h.Wood, collider: false);
                ColliderBox(bunk, "LiteraCollider", new Vector3(0f, 0.85f, 0f), new Vector3(1.02f, 1.7f, 2.08f)).AddComponent<NoClimb>();
            }

            var chest = Node(f.Content, "CajoneraNinos", f.P(4.2f, 0f, 14.4f));
            Box("CuerpoCajonera", chest, new Vector3(0f, 0.42f, 0f), new Vector3(1f, 0.84f, 0.48f), h.Front);
            for (int i = 0; i < 3; i++)
            {
                bool pulled = f.Worn && i == 1;
                Box("CajonCajonera", chest, new Vector3(0f, 0.16f + i * 0.26f, pulled ? 0.33f : 0.245f), new Vector3(0.92f, 0.22f, pulled ? 0.18f : 0.02f), i % 2 == 0 ? h.ToyB : h.Toy, collider: false);
            }
            f.Search("Cajonera", 4.2f, 15.55f, new Vector3(4.2f, 0.75f, 14.7f), LootSpot.Drawer);

            // Juguetes: sin collider, no estorban.
            Box("AlfombraJuego", f.Content, f.P(6.3f, 0.008f, 18.2f), new Vector3(2.2f, 0.016f, 1.6f), h.ToyB, collider: false);
            for (int i = 0; i < 9; i++)
                Box("CuboJuego", f.Content, f.P(5.7f + i % 4 * 0.14f + i / 4 * 0.07f, 0.076f + i / 4 * 0.12f, 18.5f), Vector3.one * 0.12f, i % 3 == 0 ? h.Toy : i % 3 == 1 ? h.Cushion : h.Book, collider: false);
            Primitive(PrimitiveType.Sphere, "BalonNino", f.Content, f.P(7.2f, 0.12f, 18.6f), Vector3.one * 0.24f, h.Cushion, keepCollider: false);
            var truck = Node(f.Content, "CamionJuguete", f.P(6.7f, 0f, 17.8f), 35f);
            Box("CajaCamion", truck, new Vector3(0f, 0.12f, -0.06f), new Vector3(0.16f, 0.12f, 0.24f), h.Cushion, collider: false);
            Box("CabinaCamion", truck, new Vector3(0f, 0.11f, 0.13f), new Vector3(0.15f, 0.14f, 0.1f), h.Toy, collider: false);
            foreach (float e in new[] { -0.1f, 0.12f }) Strut("RuedaCamion", truck, new Vector3(-0.09f, 0.04f, e), new Vector3(0.09f, 0.04f, e), 0.08f, f.M.Black, cylinder: true);
            foreach (var (y, z) in new[] { (1.5f, 18.2f), (1.7f, 18.9f), (1.35f, 19.4f) })
                Poster(f.Content, f.P(1.9f, y, z), f.Dir(Vector3.right), h.Pillow, 0.32f, 0.24f, f.Rng); // dibujos
        }

        // ---------- Lo que se cae a trozos ----------

        /// <summary>Solo en la deteriorada: yeso caído, humedad, tablas levantadas y escombro por los rincones.</summary>
        static void HomeDecay(FlatBuild f, HomeMats h)
        {
            foreach (var (x, z, normal) in new[]
            {
                (-11f, 11f, Vector3.right), (-11f, 18.2f, Vector3.right), (11f, 7.2f, Vector3.left), (11f, 14.9f, Vector3.left),
                (-1.9f, 15.2f, Vector3.left), (1.9f, 12.6f, Vector3.right), (-1.75f, 8.2f, Vector3.right), (1.75f, 14f, Vector3.left),
            })
                HomeDampWall(f, h, new Vector3(x, 1.7f, z), normal);
            for (int room = 1; room <= 6; room++)
            for (int i = 0; i < 3; i++)
            {
                var at = RandomFloor(f, room);
                if (i == 0)
                {
                    // Tabla levantada: el hueco oscuro y la tabla al lado.
                    Box("HuecoSuelo", f.Content, at + Vector3.up * 0.004f, new Vector3(0.22f, 0.006f, 1.1f), f.M.Black, collider: false);
                    Box("TablaSuelta", f.Content, at + new Vector3(0.28f, 0.05f, 0.05f), new Vector3(0.2f, 0.02f, 1.05f), h.Wood, collider: false).transform.localRotation = Quaternion.Euler(3f, 11f, 2f);
                }
                else
                    Box("Escombro", f.Content, at + Vector3.up * 0.025f, new Vector3(Range(f.Rng, 0.15f, 0.4f), 0.05f, Range(f.Rng, 0.15f, 0.4f)), f.M.Ceiling, collider: false)
                        .transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, 0f, 180f), 0f);
            }
        }

        /// <summary>Ladrillo a la vista donde se ha caído el yeso y, encima, una mancha de humedad.</summary>
        static void HomeDampWall(FlatBuild f, HomeMats h, Vector3 wall, Vector3 normal)
        {
            var n = f.Dir(normal);
            var p = f.P(wall.x, wall.y, wall.z);
            var brick = Box("LadrilloVisto", f.Content, p + n * 0.012f + Vector3.down * Range(f.Rng, 0.2f, 0.6f), Vector3.one, h.Brick, collider: false);
            brick.transform.localRotation = Quaternion.LookRotation(n) * Quaternion.Euler(0f, 0f, Range(f.Rng, -6f, 6f));
            brick.transform.localScale = new Vector3(Range(f.Rng, 0.6f, 1.2f), Range(f.Rng, 0.4f, 0.8f), 0.01f);
            var stain = Box("Humedad", f.Content, p + n * 0.01f + Vector3.up * 0.9f, Vector3.one, h.Damp, collider: false);
            stain.transform.localRotation = Quaternion.LookRotation(n);
            stain.transform.localScale = new Vector3(Range(f.Rng, 0.8f, 1.6f), 0.5f, 0.01f);
        }
    }
}
