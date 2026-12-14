using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap almacén (2026-12-14) sobre la planta común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>): sala de
    /// estanterías con paquetes prensados (2+3), empaquetado (5), carga (4), el jefe contando (6) y descanso (1). Va en
    /// espejo. Ningún mueble de aquí sale en otro tipo de piso.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static readonly Color StoreTube = new(0.86f, 0.93f, 1f), StoreBulb = new(1f, 0.78f, 0.45f);

        static FlatLayout WarehouseFlatLayout(TrapMats m) => new()
        {
            Mirror = true,
            Joined = new[] { 2 },
            Passes = new[] { (1, 6f), (4, 6f), (5, 3f) },
            DoorShift = new[] { 0f, -1f, 1f, 0f, 1f, 0f },
            Wall = m.Dirty,
            Floor = TexturedMat("SueloAlmacenTrap", ProceduralTextures.FloorTiles("SueloAlmacenTrap", new Color(0.42f, 0.42f, 0.41f), new Color(0.38f, 0.38f, 0.37f), 937)),
            WindowCover = m.Cardboard,
        };

        sealed class StoreMats
        {
            public Material Upright, Shelf, Wrap, WrapDark, Tape, Carton, CartonDark, Pallet, Film, Table, Scale, Digits, Sealer, Roll, Tub,
                Duffel, DuffelGreen, Strap, Red, Rubber, Leather, Fridge, Spool, Crate, SafeBody, SafeDoor, Desk, Counter, Cabinet, Paper, TvGlow;
        }

        static StoreMats PrepareStoreMats() => new()
        {
            Upright = Mat("MontanteAlmacen", new Color(0.16f, 0.27f, 0.42f)),
            Shelf = Mat("BaldaAlmacen", new Color(0.5f, 0.51f, 0.52f)),
            Wrap = Mat("PaquetePrensado", new Color(0.66f, 0.56f, 0.34f)),
            WrapDark = Mat("PaquetePrensadoOscuro", new Color(0.4f, 0.31f, 0.19f)),
            Tape = Mat("CintaPaquete", new Color(0.72f, 0.62f, 0.42f)),
            Carton = Mat("CajaAlmacen", new Color(0.56f, 0.43f, 0.29f)),
            CartonDark = Mat("CajaAlmacenOscura", new Color(0.44f, 0.33f, 0.22f)),
            Pallet = Mat("PaletCarga", new Color(0.5f, 0.39f, 0.26f)),
            Film = Mat("FilmPalet", new Color(0.62f, 0.65f, 0.68f)),
            Table = Mat("MesaEmpaquetar", new Color(0.63f, 0.65f, 0.67f)),
            Scale = Mat("BasculaAlmacen", new Color(0.24f, 0.25f, 0.27f)),
            Digits = GlowMat("DigitosAlmacen", new Color(0.16f, 0.6f, 0.3f)),
            Sealer = Mat("SelladoraVacio", new Color(0.78f, 0.78f, 0.75f)),
            Roll = Mat("RolloVacio", new Color(0.74f, 0.79f, 0.83f)),
            Tub = Mat("BotePastillas", new Color(0.8f, 0.42f, 0.12f)),
            Duffel = Mat("BolsaDeporte", new Color(0.1f, 0.1f, 0.14f)),
            DuffelGreen = Mat("BolsaDeporteVerde", new Color(0.2f, 0.24f, 0.16f)),
            Strap = Mat("AsaBolsa", new Color(0.34f, 0.34f, 0.36f)),
            Red = Mat("CarretillaRoja", new Color(0.55f, 0.13f, 0.1f)),
            Rubber = Mat("RuedaCarretilla", new Color(0.07f, 0.07f, 0.07f)),
            Leather = Mat("SofaCuero", new Color(0.3f, 0.17f, 0.11f)),
            Fridge = Mat("NeveraAlmacen", new Color(0.74f, 0.72f, 0.62f)),
            Spool = Mat("BobinaCable", new Color(0.6f, 0.48f, 0.32f)),
            Crate = Mat("CajaLeche", new Color(0.15f, 0.3f, 0.6f)),
            SafeBody = Mat("CajaFuerteJefe", new Color(0.15f, 0.18f, 0.17f)),
            SafeDoor = Mat("PuertaCajaJefe", new Color(0.22f, 0.26f, 0.25f)),
            Desk = Mat("EscritorioJefe", new Color(0.33f, 0.21f, 0.13f)),
            Counter = Mat("ContadoraBilletes", new Color(0.7f, 0.71f, 0.7f)),
            Cabinet = Mat("ArchivadorJefe", new Color(0.38f, 0.42f, 0.36f)),
            Paper = Mat("PapelAlmacen", new Color(0.86f, 0.84f, 0.77f)),
            TvGlow = GlowMat("TeleAlmacen", new Color(0.3f, 0.45f, 0.62f)),
        };

        static void FurnishWarehouseFlat(FlatBuild f)
        {
            var s = PrepareStoreMats();
            FlatHallLights(f, FlatLamp.Tube, StoreTube);
            StoreRacks(f, s);
            StorePacking(f, s);
            StoreLoading(f, s);
            StoreBossRoom(f, s);
            StoreBreakRoom(f, s);

            // Por orden: los tres primeros son los que quedan con el piso rehaciéndose (sin jefe).
            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.Post(OccupantRole.Packer, 8.2f, 9.95f, 0f, NpcActivity.Warm);
            f.WorkPost(OccupantRole.Hauler, -5.2f, 12.8f, 180f, NpcActivity.Warm, (-9.7f, 10.5f, 0f), (-6.4f, 15.2f, 0f), (-5.2f, 17.7f, 180f));
            f.Post(OccupantRole.Packer, 8.6f, 12.05f, 180f, NpcActivity.Warm);
            f.WorkPost(OccupantRole.Loader, 8.9f, 4.6f, 90f, NpcActivity.Warm, (5.2f, 4.4f, 180f), (7.9f, 6.4f, 0f));
            f.Post(OccupantRole.Boss, 9.75f, 17.2f, 270f, NpcActivity.Warm);
        }

        // ---------- Estanterías ----------

        /// <summary>
        /// Sala 2+3 (x −11…−1.9, z 8.1…20): tres filas de estanterías a lo ancho. La del medio va corrida, así que no hay
        /// una línea de tiro de punta a punta y cada pasillo tiene dos salidas por donde flanquear.
        /// </summary>
        static void StoreRacks(FlatBuild f, StoreMats s)
        {
            foreach (float z in new[] { 11.6f, 16.4f })
            foreach (float x in new[] { -9.7f, -5.2f })
                StoreRack(f, s, x, z, 2.6f);
            StoreRack(f, s, -6.45f, 14f, 5.2f);

            // Las principales, en las dos zonas abiertas; sobre los pasillos, tubos con luz pequeña.
            foreach (float z in new[] { 9.6f, 18.3f }) FlatCeilingLight(f, -6.45f, z, FlatLamp.Tube, StoreTube, 2.8f);
            foreach (float z in new[] { 12.8f, 15.2f })
            foreach (float x in new[] { -8.6f, -4.6f })
            {
                FlatLampBody(f, Node(f.Content, "TuboPasillo", f.P(x, 0f, z), 90f), FlatLamp.Tube, StoreTube);
                FlatSmallLight(f, f.P(x, FlatLampY, z), StoreTube, 0.8f);
            }

            f.Search("EstanteriaNorte", -9.7f, 10.55f, new Vector3(-9.7f, 1.1f, 11.4f), LootSpot.PackageRack);
            f.Search("EstanteriaFondo", -5.2f, 17.45f, new Vector3(-5.2f, 1.1f, 16.6f), LootSpot.PackageRack);

            StoreCartons(f, s, -10.45f, 19.4f, 4);
            StoreCartons(f, s, -2.5f, 14.1f, 3);
        }

        /// <summary>
        /// Estantería metálica a lo ancho, centrada en (x, z): montantes, cuatro baldas y lo que lleva, paquetes prensados
        /// y cajas. Un solo collider la hace cobertura entera; no se escala (<see cref="NoClimb"/>).
        /// </summary>
        static void StoreRack(FlatBuild f, StoreMats s, float x, float z, float length)
        {
            const float depth = 0.6f, height = 2.05f;
            var rack = Node(f.Content, "EstanteriaMetalica", f.P(x, 0f, z));
            int bays = Mathf.RoundToInt(length / 1.3f);
            for (int i = 0; i <= bays; i++)
            foreach (float e in new[] { -1f, 1f })
                Box("Montante", rack, new Vector3(Mathf.Lerp(-length / 2f + 0.03f, length / 2f - 0.03f, (float)i / bays), height / 2f, e * (depth / 2f - 0.03f)), new Vector3(0.05f, height, 0.05f), s.Upright, collider: false);
            foreach (float e in new[] { -1f, 1f })
                Strut("Tirante", rack, new Vector3(e * (length / 2f - 0.03f), 0.2f, -depth / 2f + 0.05f), new Vector3(e * (length / 2f - 0.03f), 1.8f, depth / 2f - 0.05f), 0.02f, s.Upright);
            float[] shelves = { 0.12f, 0.68f, 1.24f, 1.8f };
            for (int n = 0; n < shelves.Length; n++)
            {
                float top = shelves[n] + 0.02f;
                Box("Balda", rack, new Vector3(0f, shelves[n], 0f), new Vector3(length, 0.04f, depth), s.Shelf, collider: false);
                for (int b = 0; b < bays; b++)
                {
                    float bx = -length / 2f + (b + 0.5f) * length / bays;
                    bool packages = f.Rng.NextDouble() < (n is 1 or 2 ? 0.7 : 0.2);
                    if (packages)
                    {
                        StorePackages(f, s, rack, new Vector3(bx, top, 0f), n == 3 ? 1 : 3);
                        continue;
                    }
                    foreach (float e in new[] { -0.29f, 0.29f })
                    {
                        float h = n == 3 ? 0.2f : Range(f.Rng, 0.3f, 0.46f);
                        Box("CajaEstanteria", rack, new Vector3(bx + e, top + h / 2f, 0f), new Vector3(Range(f.Rng, 0.44f, 0.54f), h, 0.48f), f.Rng.Next(3) == 0 ? s.CartonDark : s.Carton, collider: false)
                            .transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, -4f, 4f), 0f);
                        Box("CintaCaja", rack, new Vector3(bx + e, top + h + 0.003f, 0f), new Vector3(0.06f, 0.006f, 0.46f), s.Tape, collider: false);
                    }
                }
            }
            ColliderBox(rack, "EstanteriaCollider", new Vector3(0f, height / 2f, 0f), new Vector3(length, height, depth)).AddComponent<NoClimb>();
        }

        /// <summary>Paquetes prensados apilados en dos fondos, con su cinta cruzada.</summary>
        static void StorePackages(FlatBuild f, StoreMats s, Transform parent, Vector3 at, int layers)
        {
            for (int y = 0; y < layers; y++)
            for (int i = 0; i < 4; i++)
            foreach (float e in new[] { -0.14f, 0.14f })
            {
                if (y == layers - 1 && layers > 1 && f.Rng.NextDouble() < 0.4) continue; // la capa de arriba, a medias
                var p = at + new Vector3(-0.42f + i * 0.28f, 0.06f + y * 0.12f, e);
                var turn = Quaternion.Euler(0f, Range(f.Rng, -4f, 4f), 0f);
                Box("Paquete", parent, p, new Vector3(0.25f, 0.11f, 0.25f), f.Rng.Next(4) == 0 ? s.WrapDark : s.Wrap, collider: false).transform.localRotation = turn;
                Box("CintaPaquete", parent, p, new Vector3(0.05f, 0.114f, 0.254f), s.Tape, collider: false).transform.localRotation = turn;
            }
        }

        /// <summary>Pila de cajas cerradas en el suelo: cobertura baja.</summary>
        static void StoreCartons(FlatBuild f, StoreMats s, float x, float z, int count)
        {
            float y = 0f;
            for (int i = 0; i < count; i++)
            {
                float h = Range(f.Rng, 0.3f, 0.4f);
                var pile = Node(f.Content, "CajaApilada", f.P(x, y, z), Range(f.Rng, -8f, 8f));
                Box("CajaCerrada", pile, new Vector3(0f, h / 2f, 0f), new Vector3(0.66f, h, 0.56f), i % 2 == 0 ? s.Carton : s.CartonDark, collider: false);
                Box("CintaCaja", pile, new Vector3(0f, h / 2f, 0f), new Vector3(0.07f, h + 0.008f, 0.566f), s.Tape, collider: false);
                y += h;
            }
            ColliderBox(f.Content, "CajasCollider", f.P(x, y / 2f, z), new Vector3(0.7f, y, 0.62f));
        }

        // ---------- Empaquetado ----------

        /// <summary>Cuarto 5 (x 1.9…11, z 8.1…13.9): la mesa larga con básculas y selladora, y los rollos de bolsa de vacío.</summary>
        static void StorePacking(FlatBuild f, StoreMats s)
        {
            FlatRoomLight(f, 5, FlatLamp.Tube, StoreTube);
            const float x0 = 7.3f, x1 = 10.95f, z = 11f, top = 0.9f;
            float mid = (x0 + x1) / 2f, length = x1 - x0;
            Box("TableroEmpaquetar", f.Content, f.P(mid, top - 0.025f, z), new Vector3(length, 0.05f, 0.85f), s.Table, collider: false);
            Box("BaldaEmpaquetar", f.Content, f.P(mid, 0.25f, z), new Vector3(length - 0.15f, 0.04f, 0.7f), s.Shelf, collider: false);
            foreach (float x in new[] { x0 + 0.08f, mid, x1 - 0.08f })
            foreach (float e in new[] { -0.36f, 0.36f })
                Box("PataEmpaquetar", f.Content, f.P(x, top / 2f - 0.025f, z + e), new Vector3(0.06f, top - 0.05f, 0.06f), s.Shelf, collider: false);
            ColliderBox(f.Content, "MesaLargaCollider", f.P(mid, top / 2f, z), new Vector3(length, top, 0.85f));
            foreach (float x in new[] { 7.9f, 8.6f, 9.8f })
                Box("CajaBajoMesa", f.Content, f.P(x, 0.42f, z), new Vector3(0.5f, 0.3f, 0.42f), s.Carton, collider: false);

            foreach (var (x, dz) in new[] { (8.25f, -0.2f), (9.6f, 0.18f) })
            {
                Box("Bascula", f.Content, f.P(x, top + 0.035f, z + dz), new Vector3(0.32f, 0.07f, 0.3f), s.Scale, collider: false);
                Box("PlatoBascula", f.Content, f.P(x, top + 0.077f, z + dz), new Vector3(0.28f, 0.015f, 0.22f), s.Shelf, collider: false);
                Box("DigitosBascula", f.Content, f.P(x, top + 0.035f, z + dz + Mathf.Sign(dz) * 0.152f), new Vector3(0.12f, 0.035f, 0.006f), s.Digits, collider: false);
                Box("PaquetePesado", f.Content, f.P(x, top + 0.135f, z + dz), new Vector3(0.25f, 0.1f, 0.18f), s.WrapDark, collider: false);
            }
            // Selladora al vacío con una bolsa a medio cerrar.
            Box("Selladora", f.Content, f.P(8.95f, top + 0.06f, z - 0.15f), new Vector3(0.46f, 0.12f, 0.26f), s.Sealer, collider: false);
            Box("TapaSelladora", f.Content, f.P(8.95f, top + 0.19f, z - 0.06f), new Vector3(0.46f, 0.03f, 0.24f), s.Scale, collider: false)
                .transform.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            Box("BolsaVacio", f.Content, f.P(8.95f, top + 0.03f, z - 0.34f), new Vector3(0.28f, 0.05f, 0.14f), s.Roll, collider: false);
            for (int i = 0; i < 6; i++)
                Box("PaqueteMesa", f.Content, f.P(10.15f + i % 3 * 0.27f, top + 0.05f + i / 3 * 0.1f, z + 0.15f), new Vector3(0.24f, 0.1f, 0.2f), i % 4 == 0 ? s.WrapDark : s.Wrap, collider: false);
            for (int i = 0; i < 5; i++)
            {
                var at = f.P(7.5f + i % 3 * 0.15f, top + 0.07f, z + 0.1f + i / 3 * 0.16f);
                Primitive(PrimitiveType.Cylinder, "BotePastillas", f.Content, at, new Vector3(0.11f, 0.07f, 0.11f), s.Tub, keepCollider: false);
                Primitive(PrimitiveType.Cylinder, "TapaBote", f.Content, at + Vector3.up * 0.075f, new Vector3(0.115f, 0.012f, 0.115f), s.Paper, keepCollider: false);
            }
            f.Search("MesaLarga", 9.6f, 9.95f, new Vector3(9.6f, 0.95f, 10.7f), LootSpot.PackingTable);

            // Banco de los rollos, contra la pared del jefe, y la hoja de pesos encima.
            const float benchX = 9.2f, benchZ = 13.6f;
            Box("BancoRollos", f.Content, f.P(benchX, 0.35f, benchZ), new Vector3(2.2f, 0.7f, 0.5f), s.Shelf);
            for (int i = 0; i < 5; i++)
            {
                var at = f.P(benchX - 0.85f + i * 0.42f, 0.83f, benchZ);
                Strut("RolloVacio", f.Content, at + Vector3.back * 0.2f, at + Vector3.forward * 0.2f, 0.25f, s.Roll, cylinder: true);
                Strut("TuboRollo", f.Content, at + Vector3.back * 0.205f, at + Vector3.forward * 0.205f, 0.07f, s.Carton, cylinder: true);
            }
            Box("HojaPesos", f.Content, f.P(benchX, 1.6f, 13.915f), new Vector3(0.5f, 0.7f, 0.01f), s.Paper, collider: false);
            for (int i = 0; i < 6; i++)
                Box("RenglonPesos", f.Content, f.P(benchX, 1.83f - i * 0.09f, 13.908f), new Vector3(0.38f, 0.015f, 0.004f), f.M.Black, collider: false);
            StoreCartons(f, s, 2.4f, 8.5f, 3);
            StoreCartons(f, s, 2.4f, 13.45f, 2);
        }

        // ---------- Carga ----------

        /// <summary>Cuarto 4 (x 1.9…11, z 2…7.9): palets con film, la carretilla y las bolsas listas para salir.</summary>
        static void StoreLoading(FlatBuild f, StoreMats s)
        {
            FlatRoomLight(f, 4, FlatLamp.Tube, StoreTube);
            foreach (var (x, layers) in new[] { (3.2f, 3), (5.2f, 2) })
            {
                float height = 0.13f + layers * 0.39f;
                var pallet = Node(f.Content, "PaletCargado", f.P(x, 0f, 2.75f), Range(f.Rng, -3f, 3f));
                StorePallet(s, pallet, 0f);
                for (int y = 0; y < layers; y++)
                for (int i = 0; i < 4; i++)
                    Box("CajaPalet", pallet, new Vector3(i % 2 == 0 ? -0.29f : 0.29f, 0.32f + y * 0.39f, i < 2 ? -0.27f : 0.27f), new Vector3(0.56f, 0.38f, 0.52f), (i + y) % 3 == 0 ? s.CartonDark : s.Carton, collider: false);
                for (float y = 0.3f; y < height - 0.06f; y += 0.32f)
                    Box("FilmPalet", pallet, new Vector3(0f, y, 0f), new Vector3(1.16f, 0.12f, 1.08f), s.Film, collider: false);
                ColliderBox(pallet, "PaletCollider", new Vector3(0f, height / 2f, 0f), new Vector3(1.2f, height, 1.1f));
            }
            // Palets vacíos apilados junto al vano.
            var empty = Node(f.Content, "PaletsVacios", f.P(2.65f, 0f, 7.25f));
            for (int i = 0; i < 4; i++) StorePallet(s, empty, i * 0.13f);
            ColliderBox(empty, "PaletsCollider", new Vector3(0f, 0.26f, 0f), new Vector3(1.2f, 0.52f, 1.1f));

            // Carretilla de mano con dos cajas, contra la pared del fondo.
            var truck = Node(f.Content, "Carretilla", f.P(10.5f, 0f, 7.2f), f.Yaw(270f));
            foreach (float e in new[] { -0.2f, 0.2f })
            {
                Strut("LargueroCarretilla", truck, new Vector3(e, 0.1f, -0.1f), new Vector3(e, 1.25f, -0.28f), 0.035f, s.Red);
                Strut("RuedaCarretilla", truck, new Vector3(e * 1.25f - 0.03f, 0.11f, -0.16f), new Vector3(e * 1.25f + 0.03f, 0.11f, -0.16f), 0.22f, s.Rubber, cylinder: true);
            }
            foreach (float y in new[] { 0.35f, 0.7f, 1.05f, 1.25f })
                Strut("TravesanoCarretilla", truck, new Vector3(-0.2f, y, -0.1f - (y - 0.1f) * 0.157f), new Vector3(0.2f, y, -0.1f - (y - 0.1f) * 0.157f), 0.03f, s.Red);
            Box("PalaCarretilla", truck, new Vector3(0f, 0.04f, 0.1f), new Vector3(0.46f, 0.02f, 0.36f), s.Red, collider: false);
            Box("CajaCarretilla", truck, new Vector3(0f, 0.25f, 0.12f), new Vector3(0.5f, 0.38f, 0.36f), s.Carton, collider: false);
            Box("CajaCarretilla", truck, new Vector3(0.02f, 0.59f, 0.1f), new Vector3(0.44f, 0.3f, 0.34f), s.CartonDark, collider: false);
            ColliderBox(truck, "CarretillaCollider", new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 1.1f, 0.7f));

            // Las bolsas, sobre un palet largo: una abierta, con los paquetes a la vista.
            var low = Node(f.Content, "PaletBolsas", f.P(10.45f, 0f, 3.14f), f.Yaw(90f));
            StorePallet(s, low, 0f, 2.2f);
            ColliderBox(low, "BolsasCollider", new Vector3(0f, 0.25f, 0f), new Vector3(2.2f, 0.5f, 1f));
            for (int i = 0; i < 3; i++) StoreDuffel(f, s, low, new Vector3(-0.72f + i * 0.72f, 0.13f, 0f), i == 1);
            f.Search("Bolsas", 9.2f, 3.1f, new Vector3(10.1f, 0.45f, 3.1f), LootSpot.DuffelBags);

            for (int i = 0; i < 5; i++)
                Box("CartonPlegado", f.Content, f.P(7.6f + i * 0.02f, 0.55f, 2.12f + i * 0.03f), new Vector3(1.1f, 1.1f, 0.02f), i % 2 == 0 ? s.Carton : s.CartonDark, collider: false)
                    .transform.localRotation = Quaternion.Euler(-4f, 0f, 0f);
        }

        /// <summary>Un palet de madera a la altura dada; de 1.2 m si no se dice otra cosa.</summary>
        static void StorePallet(StoreMats s, Transform parent, float y, float width = 1.2f)
        {
            foreach (float e in new[] { -0.45f, 0f, 0.45f }) Box("TacoPalet", parent, new Vector3(0f, y + 0.05f, e), new Vector3(width, 0.1f, 0.09f), s.Pallet, collider: false);
            int boards = Mathf.RoundToInt(width / 0.2f);
            for (int i = 0; i < boards; i++)
                Box("TablaPalet", parent, new Vector3(-width / 2f + (i + 0.5f) * width / boards, y + 0.113f, 0f), new Vector3(0.14f, 0.025f, 1f), s.Pallet, collider: false);
        }

        /// <summary>Bolsa de deporte a lo largo de Z; <paramref name="open"/>, con paquetes asomando.</summary>
        static void StoreDuffel(FlatBuild f, StoreMats s, Transform parent, Vector3 at, bool open)
        {
            var bag = Node(parent, "BolsaDeporte", at, Range(f.Rng, -7f, 7f));
            var cloth = open ? s.DuffelGreen : s.Duffel;
            if (open)
            {
                Box("FondoBolsa", bag, new Vector3(0f, 0.11f, 0f), new Vector3(0.4f, 0.22f, 0.82f), cloth, collider: false);
                foreach (float e in new[] { -1f, 1f })
                    Box("LadoBolsa", bag, new Vector3(e * 0.22f, 0.25f, 0f), new Vector3(0.03f, 0.14f, 0.8f), cloth, collider: false).transform.localRotation = Quaternion.Euler(0f, 0f, e * -24f);
                for (int i = 0; i < 3; i++) Box("PaqueteBolsa", bag, new Vector3(0f, 0.25f, -0.26f + i * 0.26f), new Vector3(0.26f, 0.1f, 0.23f), i == 1 ? s.WrapDark : s.Wrap, collider: false);
            }
            else
            {
                Box("CuerpoBolsa", bag, new Vector3(0f, 0.13f, 0f), new Vector3(0.42f, 0.26f, 0.82f), cloth, collider: false);
                Box("LomoBolsa", bag, new Vector3(0f, 0.29f, 0f), new Vector3(0.3f, 0.08f, 0.76f), cloth, collider: false);
                Box("CremalleraBolsa", bag, new Vector3(0f, 0.333f, 0f), new Vector3(0.025f, 0.01f, 0.66f), s.Strap, collider: false);
            }
            foreach (float e in new[] { -0.2f, 0.2f })
                Box("CinchaBolsa", bag, new Vector3(0f, 0.13f, e), new Vector3(0.43f, 0.264f, 0.045f), s.Strap, collider: false);
            foreach (float e in new[] { -1f, 1f }) // las asas, caídas a los lados
            {
                Strut("AsaBolsa", bag, new Vector3(e * 0.21f, 0.26f, -0.2f), new Vector3(e * 0.25f, 0.16f, 0f), 0.025f, s.Strap);
                Strut("AsaBolsa", bag, new Vector3(e * 0.25f, 0.16f, 0f), new Vector3(e * 0.21f, 0.26f, 0.2f), 0.025f, s.Strap);
            }
        }

        // ---------- Jefe ----------

        /// <summary>Cuarto 6 (x 1.9…11, z 14.1…20): escritorio con la contadora de billetes, caja fuerte grande y archivadores.</summary>
        static void StoreBossRoom(FlatBuild f, StoreMats s)
        {
            FlatRoomLight(f, 6, FlatLamp.Bulb, StoreBulb);
            const float x = 8.6f, z = 17.2f, top = 0.8f;
            Box("TableroEscritorio", f.Content, f.P(x, top - 0.03f, z), new Vector3(0.85f, 0.06f, 1.8f), s.Desk, collider: false);
            foreach (float e in new[] { -0.65f, 0.65f }) Box("CajoneraEscritorio", f.Content, f.P(x, 0.37f, z + e), new Vector3(0.75f, 0.74f, 0.45f), s.Desk, collider: false);
            ColliderBox(f.Content, "EscritorioCollider", f.P(x, top / 2f, z), new Vector3(0.85f, top, 1.8f));
            // La contadora mira al jefe, que está al fondo (+x).
            Box("Contadora", f.Content, f.P(x, top + 0.1f, z), new Vector3(0.28f, 0.2f, 0.32f), s.Counter, collider: false);
            Box("TolvaContadora", f.Content, f.P(x - 0.06f, top + 0.24f, z), new Vector3(0.1f, 0.12f, 0.26f), s.Scale, collider: false);
            Box("BilletesContadora", f.Content, f.P(x - 0.06f, top + 0.31f, z), new Vector3(0.05f, 0.08f, 0.2f), f.M.Cash, collider: false);
            Box("DigitosContadora", f.Content, f.P(x + 0.143f, top + 0.14f, z), new Vector3(0.006f, 0.04f, 0.12f), s.Digits, collider: false);
            for (int i = 0; i < 12; i++)
            {
                var at = f.P(x - 0.2f + i % 2 * 0.2f, top + 0.02f + i / 6 * 0.042f, z + 0.38f + i % 6 / 2 * 0.12f);
                Box("FajoBilletes", f.Content, at, new Vector3(0.17f, 0.04f, 0.09f), f.M.Cash, collider: false);
                Box("GomaFajo", f.Content, at, new Vector3(0.025f, 0.043f, 0.093f), s.Paper, collider: false);
            }
            Box("LibroCuentas", f.Content, f.P(x + 0.1f, top + 0.015f, z - 0.5f), new Vector3(0.24f, 0.03f, 0.32f), s.Paper, collider: false).transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            f.Search("Contadora", 7.6f, 17.2f, new Vector3(8.4f, 0.95f, 17.2f), LootSpot.BillCounter);

            var safe = Node(f.Content, "CajaFuerteGrande", f.P(10.6f, 0f, 19.3f), f.Yaw(270f)); // el frente, hacia el cuarto
            Box("CuerpoCaja", safe, new Vector3(0f, 0.7f, 0f), new Vector3(0.9f, 1.4f, 0.75f), s.SafeBody).AddComponent<NoClimb>();
            Box("PuertaCaja", safe, new Vector3(0f, 0.72f, 0.385f), new Vector3(0.78f, 1.22f, 0.03f), s.SafeDoor, collider: false);
            Strut("DialCaja", safe, new Vector3(-0.1f, 0.85f, 0.39f), new Vector3(-0.1f, 0.85f, 0.44f), 0.16f, s.Counter, cylinder: true);
            foreach (float a in new[] { 0f, 60f, 120f })
            {
                var spoke = Quaternion.Euler(0f, 0f, a) * Vector3.right * 0.13f;
                Strut("VolanteCaja", safe, new Vector3(0.18f, 0.7f, 0.43f) - spoke, new Vector3(0.18f, 0.7f, 0.43f) + spoke, 0.025f, s.Counter);
            }
            f.Search("CajaFuerte", 9.5f, 19.2f, new Vector3(10.2f, 0.8f, 19.3f), LootSpot.Safe);

            foreach (float cx in new[] { 2.3f, 2.85f })
            {
                Box("Archivador", f.Content, f.P(cx, 0.66f, 19.65f), new Vector3(0.5f, 1.32f, 0.6f), s.Cabinet).AddComponent<NoClimb>();
                for (int i = 0; i < 4; i++)
                {
                    Box("CajonArchivador", f.Content, f.P(cx, 0.18f + i * 0.32f, 19.34f), new Vector3(0.44f, 0.29f, 0.02f), s.Cabinet, collider: false);
                    Box("TiradorArchivador", f.Content, f.P(cx, 0.22f + i * 0.32f, 19.32f), new Vector3(0.14f, 0.025f, 0.02f), s.Counter, collider: false);
                }
            }
            // Plano de reparto en la pared del fondo, detrás del jefe: calles y tres chinchetas.
            Box("PlanoReparto", f.Content, f.P(10.99f, 1.65f, z), new Vector3(0.012f, 0.9f, 1.3f), s.Paper, collider: false);
            foreach (var (y, dz, h, w) in new[] { (1.65f, -0.2f, 0.8f, 0.015f), (1.65f, 0.25f, 0.8f, 0.015f), (1.8f, 0f, 0.015f, 1.2f), (1.45f, 0f, 0.015f, 1.2f) })
                Box("CallePlano", f.Content, f.P(10.98f, y, z + dz), new Vector3(0.01f, h, w), s.Shelf, collider: false);
            foreach (var (y, dz) in new[] { (1.8f, -0.2f), (1.45f, 0.25f), (1.8f, 0.45f) })
                Box("ChinchetaPlano", f.Content, f.P(10.972f, y, z + dz), new Vector3(0.012f, 0.05f, 0.05f), s.Red, collider: false);
        }

        // ---------- Descanso ----------

        /// <summary>Cuarto 1 (x −11…−1.9, z 2…7.9): sofá viejo de cuero, tele sobre cajas de leche, nevera y una bobina de cable de mesa.</summary>
        static void StoreBreakRoom(FlatBuild f, StoreMats s)
        {
            FlatRoomLight(f, 1, FlatLamp.Bulb, StoreBulb);
            var sofa = Node(f.Content, "SofaViejo", f.P(-5.2f, 0f, 2.55f));
            Box("BaseSofa", sofa, new Vector3(0f, 0.2f, 0f), new Vector3(2.1f, 0.32f, 0.85f), s.Leather, collider: false);
            Box("RespaldoSofa", sofa, new Vector3(0f, 0.6f, -0.35f), new Vector3(2.1f, 0.6f, 0.2f), s.Leather, collider: false);
            foreach (float e in new[] { -0.46f, 0.46f })
                Box("CojinSofa", sofa, new Vector3(e, 0.41f, 0.08f), new Vector3(0.88f, 0.14f, 0.66f), s.Leather, collider: false).transform.localRotation = Quaternion.Euler(0f, 0f, e * 5f);
            foreach (float e in new[] { -1f, 1f }) Box("BrazoSofa", sofa, new Vector3(e * 1.05f, 0.36f, 0f), new Vector3(0.2f, 0.6f, 0.85f), s.Leather, collider: false);
            Box("ParcheSofa", sofa, new Vector3(0.5f, 0.487f, 0.2f), new Vector3(0.3f, 0.006f, 0.12f), s.Film, collider: false).transform.localRotation = Quaternion.Euler(0f, 24f, 2.3f);
            ColliderBox(sofa, "SofaCollider", new Vector3(0f, 0.35f, 0f), new Vector3(2.3f, 0.7f, 0.9f));

            // Tele de tubo en la pared de enfrente.
            var tv = Node(f.Content, "TeleVieja", f.P(-5.2f, 0f, 7.45f), 180f);
            foreach (float e in new[] { -0.2f, 0.2f }) Box("CajaLeche", tv, new Vector3(e, 0.17f, 0f), new Vector3(0.36f, 0.34f, 0.36f), s.Crate, collider: false);
            Box("CuerpoTele", tv, new Vector3(0f, 0.63f, -0.02f), new Vector3(0.75f, 0.58f, 0.5f), s.Scale, collider: false);
            Box("PantallaTele", tv, new Vector3(-0.06f, 0.65f, 0.235f), new Vector3(0.54f, 0.42f, 0.02f), s.TvGlow, collider: false);
            foreach (float y in new[] { 0.55f, 0.72f }) Box("MandoTele", tv, new Vector3(0.3f, y, 0.24f), new Vector3(0.05f, 0.05f, 0.02f), s.Counter, collider: false);
            foreach (float e in new[] { -0.22f, 0.22f }) Strut("AntenaTele", tv, new Vector3(0f, 0.92f, 0f), new Vector3(e, 1.35f, 0f), 0.012f, s.Counter);
            ColliderBox(tv, "TeleCollider", new Vector3(0f, 0.46f, 0f), new Vector3(0.78f, 0.92f, 0.52f));
            FlatSmallLight(f, f.P(-5.2f, 0.7f, 6.9f), new Color(0.55f, 0.72f, 1f), 0.5f, 2.5f);

            var fridge = Node(f.Content, "NeveraAlmacen", f.P(-10.6f, 0f, 2.45f));
            Box("CuerpoNevera", fridge, new Vector3(0f, 0.85f, 0f), new Vector3(0.7f, 1.7f, 0.65f), s.Fridge).AddComponent<NoClimb>();
            foreach (var (y, h) in new[] { (0.6f, 1.1f), (1.43f, 0.46f) })
            {
                Box("PuertaNevera", fridge, new Vector3(0f, y, 0.335f), new Vector3(0.66f, h, 0.03f), s.Fridge, collider: false);
                Box("TiradorNevera", fridge, new Vector3(-0.27f, y + h * 0.2f, 0.365f), new Vector3(0.03f, 0.24f, 0.03f), s.Counter, collider: false);
            }
            foreach (var (x, y) in new[] { (0.1f, 1.45f), (0.22f, 1.33f), (0.05f, 0.95f) })
                Box("NotaNevera", fridge, new Vector3(x, y, 0.353f), new Vector3(0.1f, 0.1f, 0.006f), s.Paper, collider: false);

            // Bobina de cable tumbada de mesa, con cajas de leche de asiento.
            var spool = Node(f.Content, "MesaBobina", f.P(-9.6f, 0f, 5f));
            foreach (float y in new[] { 0.04f, 0.62f }) Primitive(PrimitiveType.Cylinder, "DiscoBobina", spool, new Vector3(0f, y, 0f), new Vector3(1f, 0.03f, 1f), s.Spool, keepCollider: false);
            Primitive(PrimitiveType.Cylinder, "NucleoBobina", spool, new Vector3(0f, 0.33f, 0f), new Vector3(0.5f, 0.28f, 0.5f), s.Spool, keepCollider: false);
            ColliderBox(spool, "BobinaCollider", new Vector3(0f, 0.33f, 0f), new Vector3(0.95f, 0.66f, 0.95f));
            for (int i = 0; i < 7; i++)
                Box("Naipe", spool, new Vector3(Range(f.Rng, -0.28f, 0.28f), 0.653f + i * 0.001f, Range(f.Rng, -0.28f, 0.28f)), new Vector3(0.065f, 0.002f, 0.09f), s.Paper, collider: false)
                    .transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, 0f, 180f), 0f);
            Primitive(PrimitiveType.Cylinder, "VasoCafe", spool, new Vector3(0.36f, 0.71f, 0.1f), new Vector3(0.08f, 0.06f, 0.08f), s.Paper, keepCollider: false);
            foreach (var (x, z) in new[] { (-9.6f, 4.15f), (-10.45f, 5.1f) })
                Box("AsientoCajaLeche", f.Content, f.P(x, 0.17f, z), new Vector3(0.36f, 0.34f, 0.36f), s.Crate).transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, -20f, 20f), 0f);
        }
    }
}
