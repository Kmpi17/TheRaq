using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Zona este (x 300…500, z −485…500; 2026-11-30): tercera franja de la ampliación a 1 km. Trazado:
    /// - S CORLISS AVE (x 302…314) y S RENFREW AVE (x 478…488, calle de servicio junto a la autopista), de W DOCK ST a
    ///   W PRESCOTT ST; S VANCE AVE (x 368…378) entre Kessler y el bulevar.
    /// - Siguen hacia el este hasta Renfrew: W PRESCOTT ST, W KINGSLEY BLVD (NorthSpans), W KESSLER CT (sin las pilonas
    ///   del final), W GANTRY ST y W DOCK ST (SouthSpans). Nuevas: W QUINLAN ST (z 195…205) y W OSGOOD ST (z −150…−140).
    /// - La autopista hundida S KINCAID EXPWY (Expressway.cs) en x 440…465, con puentes en todas las calles E–O.
    /// - Manzanas de casas y bloques (parches como los del norte), centro comercial EASTGATE, nave logística al sur de
    ///   Gantry (EastBuildings.cs), parque con lago helado en el antiguo descampado del sureste y franja verde en x 250…300.
    /// - El borde este es una pared antirruido (x 499.5) con hueco para la vía de mercancías; detrás, horizonte.
    /// En coordenadas del mundo.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const float WorldEastX = 500f;
        const float EastRoadEndX = 488f;                 // las calles E–O acaban en S RENFREW AVE
        const float QuinlanZ = 200f, OsgoodZ = -145f;    // ejes (calles de 10 m)
        const float EastWallX = 499.5f;                  // cara de la pared antirruido

        static readonly (float x0, float x1) CorlissX = (302f, 314f), VanceX = (368f, 378f), RenfrewX = (478f, 488f);

        /// <summary>Tramos de las calles norte–sur entre las que cruzan (de la acera de Dock a la de Prescott).</summary>
        static readonly (float z0, float z1)[] EastAvenueSpans =
        {
            (SouthDockZ + 5f, GantryZ - 5f), (GantryZ + 5f, OsgoodZ - 5f), (OsgoodZ + 5f, -6f), (6f, QuinlanZ - 5f),
            (QuinlanZ + 5f, BoulevardZ - BoulevardHalf), (BoulevardZ + BoulevardHalf, PrescottZ0),
        };
        static readonly (float z0, float z1)[] EastVanceSpans = { (6f, QuinlanZ - 5f), (QuinlanZ + 5f, BoulevardZ - BoulevardHalf) };

        static Rect EbQuinlan => Rect.MinMaxRect(CorlissX.x0, QuinlanZ - 5f, EastRoadEndX, QuinlanZ + 5f);
        static Rect EbOsgood => Rect.MinMaxRect(CorlissX.x0, OsgoodZ - 5f, EastRoadEndX, OsgoodZ + 5f);
        static Rect EbKessler => Rect.MinMaxRect(DistrictMaxX, -DistrictRoadWidth / 2f, EastRoadEndX, DistrictRoadWidth / 2f);

        /// <summary>Calles con nombre de la zona este (para NamedStreets).</summary>
        static IEnumerable<(Rect rect, string name, float sidewalk)> EastBandStreets()
        {
            foreach (var (z0, z1) in EastAvenueSpans)
            {
                yield return (Rect.MinMaxRect(CorlissX.x0, z0, CorlissX.x1, z1), "S CORLISS AVE", HousesSidewalk);
                yield return (Rect.MinMaxRect(RenfrewX.x0, z0, RenfrewX.x1, z1), "S RENFREW AVE", HousesSidewalk);
            }
            foreach (var (z0, z1) in EastVanceSpans)
                yield return (Rect.MinMaxRect(VanceX.x0, z0, VanceX.x1, z1), "S VANCE AVE", HousesSidewalk);
            yield return (EbQuinlan, "W QUINLAN ST", HousesSidewalk);
            yield return (EbOsgood, "W OSGOOD ST", HousesSidewalk);
        }

        /// <summary>Tramos solo para el tráfico: Corliss y Renfrew cruzan el bulevar (cada calzada es una calle aparte).</summary>
        static IEnumerable<Rect> EastTrafficConnectors()
        {
            yield return Rect.MinMaxRect(CorlissX.x0, BoulevardZ - BoulevardHalf, CorlissX.x1, BoulevardZ + BoulevardHalf);
            yield return Rect.MinMaxRect(RenfrewX.x0, BoulevardZ - BoulevardHalf, RenfrewX.x1, BoulevardZ + BoulevardHalf);
        }

        // ---------- Construcción ----------

        static void BuildEastBand(Transform world)
        {
            var group = new GameObject("Zona_Este").transform;
            group.SetParent(world, false);

            BuildHousesPatch(group, "Calles", 5001, EastBandRoads(), EastBandAlleys(), EastBandSidewalks(), EastBandLawns(), EastBandRows, EastBandLife);

            var rng = new System.Random(5003);
            BuildEastPark(group, rng);        // EastBuildings.cs: el parque con lago helado del sureste
            BuildEastMall(group, rng);        // EASTGATE CENTER
            BuildEastDepot(group, rng);       // nave logística
            BuildEastWall(group, rng);        // pared antirruido del borde
            BuildEastSkyline(world);
            ExportHousesFootprints();
        }

        static Rect[] EastBandRoads()
        {
            var roads = new List<Rect>();
            foreach (var (r, _, _) in EastBandStreets()) roads.Add(r);
            roads.AddRange(EastMallDriveways);
            roads.Add(EastDepotDriveway);
            return roads.ToArray();
        }

        static Rect[] EastBandAlleys() => new[]
        {
            Rect.MinMaxRect(316.5f, 444f, 428.5f, 449f),                                         // entre el bulevar y Prescott
            Rect.MinMaxRect(338.5f, 207.5f, 343.5f, 381f), Rect.MinMaxRect(402.5f, 207.5f, 407.5f, 381f),
            Rect.MinMaxRect(338.5f, 9f, 343.5f, 192.5f), Rect.MinMaxRect(402.5f, 9f, 407.5f, 192.5f),
            Rect.MinMaxRect(316.5f, -46f, 428.5f, -41f), Rect.MinMaxRect(316.5f, -105.5f, 428.5f, -100.5f),
        };

        /// <summary>Calzadas que pinta otro parche (bulevar, Prescott, Gantry, Dock) o a mano (Kessler): cortan las aceras de este.</summary>
        static List<Rect> EastForeignRoads() => new()
        {
            Rect.MinMaxRect(117f, BoulevardZ - BoulevardHalf, EastRoadEndX, BoulevardZ + BoulevardHalf),
            Rect.MinMaxRect(117f, PrescottZ0, EastRoadEndX, PrescottZ1),
            Rect.MinMaxRect(117f, GantryZ - 5f, EastRoadEndX, GantryZ + 5f),
            Rect.MinMaxRect(117f, SouthDockZ - 5f, EastRoadEndX, SouthDockZ + 5f),
            EbKessler,
        };

        static Rect[] EastBandSidewalks()
        {
            const float w = HousesSidewalk;
            var strips = new List<Rect>
            {
                // Norte–sur.
                Rect.MinMaxRect(CorlissX.x0 - w, SouthDockZ + 5f + w, CorlissX.x0, PrescottZ0 - w),
                Rect.MinMaxRect(CorlissX.x1, SouthDockZ + 5f + w, CorlissX.x1 + w, PrescottZ0 - w),
                Rect.MinMaxRect(RenfrewX.x0 - 3f, SouthDockZ + 5f + w, RenfrewX.x0, PrescottZ0 - w),
                Rect.MinMaxRect(RenfrewX.x1, SouthDockZ + 5f + w, RenfrewX.x1 + w, PrescottZ0 - w),
                Rect.MinMaxRect(VanceX.x0 - w, 9f, VanceX.x0, BoulevardZ - BoulevardHalf - SidewalkWidth),
                Rect.MinMaxRect(VanceX.x1, 9f, VanceX.x1 + w, BoulevardZ - BoulevardHalf - SidewalkWidth),
                Rect.MinMaxRect(428.5f, ExpwySouthPortalZ, ExpwyWideX0, PrescottZ0 - w),           // junto a la trinchera
                // Este–oeste.
                Rect.MinMaxRect(CorlissX.x1, QuinlanZ - 5f - w, RenfrewX.x0, QuinlanZ - 5f),
                Rect.MinMaxRect(CorlissX.x1, QuinlanZ + 5f, RenfrewX.x0, QuinlanZ + 5f + w),
                Rect.MinMaxRect(CorlissX.x1, OsgoodZ - 5f - w, RenfrewX.x0, OsgoodZ - 5f),
                Rect.MinMaxRect(CorlissX.x1, OsgoodZ + 5f, RenfrewX.x0, OsgoodZ + 5f + w),
                Rect.MinMaxRect(DistrictMaxX, -DistrictRoadWidth / 2f - SidewalkWidth, RenfrewX.x0, -DistrictRoadWidth / 2f),
                Rect.MinMaxRect(DistrictMaxX, DistrictRoadWidth / 2f, RenfrewX.x0, DistrictRoadWidth / 2f + SidewalkWidth),
                Rect.MinMaxRect(299.5f, BoulevardZ - BoulevardHalf - SidewalkWidth, RenfrewX.x0, BoulevardZ - BoulevardHalf),
                Rect.MinMaxRect(299.5f, BoulevardZ + BoulevardHalf, RenfrewX.x0, BoulevardZ + BoulevardHalf + SidewalkWidth),
                Rect.MinMaxRect(299.5f, PrescottZ0 - w, RenfrewX.x1 + w, PrescottZ0),
                Rect.MinMaxRect(299.5f, PrescottZ1, EastWallX, PrescottZ1 + w),
                Rect.MinMaxRect(299.5f, GantryZ - 5f - w, RenfrewX.x0, GantryZ - 5f),
                Rect.MinMaxRect(299.5f, GantryZ + 5f, RenfrewX.x0, GantryZ + 5f + w),
                Rect.MinMaxRect(299.5f, SouthDockZ + 5f, RenfrewX.x1 + w, SouthDockZ + 5f + w),
                Rect.MinMaxRect(299.5f, SouthQuayZ, WorldEastX, SouthDockZ - 5f),                   // paseo del muelle
            };
            // Las rampas de la autopista llegan a la calle sin bordillo: fuera la acera sobre sus carriles.
            var cutters = EastForeignRoads();
            foreach (var r in ExpwyRamps)
            {
                cutters.Add(Rect.MinMaxRect(ExpwyWideX0 + HighwayWall, r.zTop - 3.1f, ExpwyX0 + HighwayWall, r.zTop + 3.1f));
                cutters.Add(Rect.MinMaxRect(ExpwyX1 - HighwayWall, r.zTop - 3.1f, ExpwyWideX1 - HighwayWall, r.zTop + 3.1f));
            }
            var result = new List<Rect>();
            foreach (var s in strips) result.AddRange(StripMinus(s, cutters));
            return result.ToArray();
        }

        static Rect[] EastBandLawns()
        {
            var lawns = new List<Rect>
            {
                Rect.MinMaxRect(DistrictMaxX, -90f, 299.5f, -DistrictRoadWidth / 2f - SidewalkWidth),  // franja verde
                Rect.MinMaxRect(DistrictMaxX, DistrictRoadWidth / 2f + SidewalkWidth, 299.5f, 298f),
                Rect.MinMaxRect(316.5f, 409f, 428.5f, 444f), Rect.MinMaxRect(316.5f, 449f, 428.5f, 483.5f),
                Rect.MinMaxRect(316.5f, 207.5f, 338.5f, 381f), Rect.MinMaxRect(343.5f, 207.5f, 365.5f, 381f),
                Rect.MinMaxRect(380.5f, 207.5f, 402.5f, 381f), Rect.MinMaxRect(407.5f, 207.5f, 428.5f, 381f),
                Rect.MinMaxRect(316.5f, 9f, 338.5f, 192.5f), Rect.MinMaxRect(343.5f, 9f, 365.5f, 192.5f),
                Rect.MinMaxRect(380.5f, 9f, 402.5f, 192.5f), Rect.MinMaxRect(407.5f, 9f, 428.5f, 192.5f),
                Rect.MinMaxRect(316.5f, -137.5f, 428.5f, -105.5f), Rect.MinMaxRect(316.5f, -100.5f, 428.5f, -46f), Rect.MinMaxRect(316.5f, -41f, 428.5f, -9f),
                Rect.MinMaxRect(RenfrewX.x1 + HousesSidewalk, SouthFreightZ + FreightBedHalf, EastWallX, PrescottZ0 - HousesSidewalk), // franja del borde
                Rect.MinMaxRect(RenfrewX.x1, PrescottZ0, EastWallX, PrescottZ1),
            };
            // Arcenes de césped entre la acera y la trinchera estrecha (fuera de los puentes).
            foreach (var (a, b) in Intersect(ExpwyNarrowStretches(true, ExpwySouthPortalZ, ExpwyNorthPortalZ), ExpwyOpenStretches()))
                lawns.Add(Rect.MinMaxRect(ExpwyWideX0, a, ExpwyX0, b));
            foreach (var (a, b) in Intersect(ExpwyNarrowStretches(false, ExpwySouthPortalZ, ExpwyNorthPortalZ), ExpwyOpenStretches()))
                lawns.Add(Rect.MinMaxRect(ExpwyX1, a, RenfrewX.x0 - 3f, b));
            return lawns.ToArray();
        }

        // Filas de casas: la fachada en front, el fondo hacia el giro (0: +Z, 90: +X, 180: −Z, 270: −X).
        static readonly (string name, Vector3 front, float yaw, float length, float depth, RowKind kind)[] EastBandRows =
        {
            ("Bulevar_N_Este", new Vector3(382.25f, 0f, 409f), 0f, 92.5f, 35f, RowKind.Houses),          // x 336–428.5 (la esquina es una tienda)
            ("Prescott_S_Este", new Vector3(372.5f, 0f, 483.5f), 180f, 112f, 34.5f, RowKind.Houses),
            ("Corliss_E_2", new Vector3(316.5f, 0f, 294.25f), 90f, 173.5f, 22f, RowKind.Houses),
            ("Vance_O_2", new Vector3(365.5f, 0f, 294.25f), 270f, 173.5f, 22f, RowKind.Houses),
            ("Vance_E_2", new Vector3(380.5f, 0f, 298.5f), 90f, 165f, 22f, RowKind.Apartments),           // z 216–381 (la esquina es una barbería)
            ("Trinchera_2", new Vector3(428.5f, 0f, 294.25f), 270f, 173.5f, 21f, RowKind.Houses),
            ("Corliss_E_3", new Vector3(316.5f, 0f, 100.75f), 90f, 183.5f, 22f, RowKind.Apartments),
            ("Vance_O_3", new Vector3(365.5f, 0f, 100.75f), 270f, 183.5f, 22f, RowKind.Houses),
            ("Vance_E_3", new Vector3(380.5f, 0f, 100.75f), 90f, 183.5f, 22f, RowKind.Houses),
            ("Trinchera_3", new Vector3(428.5f, 0f, 100.75f), 270f, 183.5f, 21f, RowKind.Overgrown),     // solares junto a la autopista
            ("Kessler_S_Este", new Vector3(382.25f, 0f, -9f), 180f, 92.5f, 32f, RowKind.Houses),         // x 336–428.5 (la esquina es una tienda)
            ("Osgood_N_Este", new Vector3(372.5f, 0f, -137.5f), 0f, 112f, 32f, RowKind.Houses),
            ("Corliss_E_4", new Vector3(316.5f, 0f, -73.25f), 90f, 54.5f, 28f, RowKind.Apartments),
            ("Trinchera_4", new Vector3(428.5f, 0f, -73.25f), 270f, 54.5f, 28f, RowKind.Houses),
        };

        /// <summary>¿Cae z en el cruce de una calle este–oeste (con sus aceras) o en la vía de mercancías?</summary>
        static bool EastCrossBand(float z)
        {
            foreach (var (z0, z1) in new[]
            {
                (SouthDockZ - 8f, SouthDockZ + 8f), (SouthFreightZ - FreightBedHalf - 2f, SouthFreightZ + FreightBedHalf + 2f), (GantryZ - 8f, GantryZ + 8f),
                (OsgoodZ - 8f, OsgoodZ + 8f), (-10f, 10f), (QuinlanZ - 8f, QuinlanZ + 8f), (BoulevardZ - BoulevardHalf - 4f, BoulevardZ + BoulevardHalf + 4f),
                (PrescottZ0 - 4f, PrescottZ1 + 4f),
            })
                if (z > z0 && z < z1) return true;
            return false;
        }

        // ---------- Vida de calle ----------

        static void EastBandLife(Transform parent, System.Random rng)
        {
            var group = new GameObject("Calle").transform;
            group.SetParent(parent, false);

            // W KESSLER CT sigue desde el barrio de viviendas hasta Renfrew, con la misma calzada de 12 m.
            var kessler = LoadMat("CalleBarrio");
            if (kessler)
            {
                var r = EbKessler;
                TexturedBox("Calle_Kessler", group, new Vector3(r.center.x, RoadTop / 2f, 0f), new Vector3(DistrictRoadWidth, RoadTop, r.width), kessler,
                    Vector2.one * DistrictRoadWidth, collider: false).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }

            var pole = Mat("Poste", new Color(0.25f, 0.27f, 0.28f));
            var lamp = Mat("LuzSodio", SodiumLight);
            const float w = HousesSidewalk;
            // Farolas alternando aceras en las avenidas y las calles nuevas.
            for (float z = -440f; z < 480f; z += 34f)
            {
                if (!EastCrossBand(z)) StreetLight(group, new Vector3(CorlissX.x1 + 0.6f, 0f, z), Vector3.left, pole, lamp);
                if (!EastCrossBand(z + 17f)) StreetLight(group, new Vector3(RenfrewX.x0 - 0.6f, 0f, z + 17f), Vector3.right, pole, lamp);
            }
            for (float z = 20f; z < 380f; z += 38f) StreetLight(group, new Vector3(VanceX.x0 - 0.6f, 0f, z), Vector3.right, pole, lamp);
            foreach (float zc in new[] { QuinlanZ, OsgoodZ })
                for (float x = 330f; x < 470f; x += 36f)
                    if (x < ExpwyX0 - 4f || x > ExpwyX1 + 4f)
                        StreetLight(group, new Vector3(x, 0f, zc + 5f + w - 0.6f), Vector3.back, pole, lamp);
            foreach (float x in new[] { 265f, 330f, 395f })
            {
                StreetLight(group, new Vector3(x, 0f, DistrictRoadWidth / 2f + SidewalkWidth - 0.6f), Vector3.back, pole, lamp);
                StreetLight(group, new Vector3(x + 30f, 0f, -DistrictRoadWidth / 2f - SidewalkWidth + 0.6f), Vector3.forward, pole, lamp);
            }
            foreach (float x in new[] { 330f, 400f })
            {
                StreetLight(group, new Vector3(x, 0f, GantryZ + 5f + w - 0.6f), Vector3.back, pole, lamp);
                StreetLight(group, new Vector3(x + 30f, 0f, PrescottZ0 - w + 0.6f), Vector3.forward, pole, lamp);
                StreetLight(group, new Vector3(x, 0f, SouthDockZ + 5f + w - 0.6f), Vector3.back, pole, lamp);
            }

            // Postes de madera con cables por los callejones.
            var wood = Mat("MaderaPoste", new Color(0.3f, 0.22f, 0.15f));
            var cable = Mat("Cable", new Color(0.03f, 0.03f, 0.03f));
            PoleLine(group, Points(new Vector3(318f, AlleyTop, 446.5f), new Vector3(427f, AlleyTop, 446.5f), 27f), wood, cable);
            foreach (float x in new[] { 341f, 405f })
            {
                PoleLine(group, Points(new Vector3(x, AlleyTop, 209f), new Vector3(x, AlleyTop, 379f), 28f), wood, cable);
                PoleLine(group, Points(new Vector3(x, AlleyTop, 11f), new Vector3(x, AlleyTop, 191f), 30f), wood, cable);
            }
            PoleLine(group, Points(new Vector3(318f, AlleyTop, -43.5f), new Vector3(427f, AlleyTop, -43.5f), 27f), wood, cable);

            // Tiendas de esquina.
            NorthShop(group, ShopKind.Market, V(326f, 409f), Vector2.down, 16f, 2, rng);          // Corliss con el bulevar
            NorthShop(group, ShopKind.Chicken, V(326f, -9f), Vector2.up, 13f, 1, rng);            // Corliss con Kessler
            NorthShop(group, ShopKind.Barber, V(388f, 207.5f), Vector2.down, 10f, 2, rng);         // Vance con Quinlan
            // Que no les caiga nieve encima (las filas de esas esquinas empiezan más allá).
            housesOccupied.Add(Rect.MinMaxRect(317f, 409f, 335f, 418f));
            housesOccupied.Add(Rect.MinMaxRect(319f, -17f, 333f, -9f));
            housesOccupied.Add(Rect.MinMaxRect(382f, 207.5f, 394f, 216f));

            // Cancha en el patio de la manzana de Kessler sur.
            Court(group, new Vector3(372.5f, 0f, -73.25f), 1f);

            // Vallas publicitarias mirando a la autopista y una en la franja del borde.
            var steel = Mat("AceroValla", new Color(0.2f, 0.21f, 0.22f));
            Billboard(group, new Vector3(424f, LawnTop, 60f), -90f, steel, 0);
            Billboard(group, new Vector3(424f, LawnTop, 150f), -90f, steel, 1);
            Billboard(group, new Vector3(495f, LawnTop, 250f), 90f, steel, 1);
            Billboard(group, new Vector3(495f, LawnTop, -230f), 90f, steel, 0);

            // Franja verde de x 250 a 300: árboles, maleza y nieve.
            var bark = LoadMat("Corteza");
            for (int i = 0; i < 26; i++)
            {
                float z = Range(rng, -86f, 292f);
                if (Mathf.Abs(z) < 14f) continue;
                DistrictTree(group, new Vector3(Range(rng, 254f, 296f), LawnTop, z), bark, rng, Range(rng, 0.9f, 1.3f), rng);
            }
            for (int i = 0; i < 50; i++)
            {
                float z = Range(rng, -86f, 296f);
                if (Mathf.Abs(z) < 11f) continue;
                Clump(group, rng, new Vector3(Range(rng, 251f, 298.5f), LawnTop, z), 0.3f, 1.2f);
            }

            // Coches aparcados (por la derecha, en el sentido de la marcha) y algún camión cerca de la nave.
            // ParkedCar: yaw 0 = morro hacia +X.
            foreach (float z in new[] { -280f, -60f, 60f, 150f, 260f, 330f, 450f })
                ParkedCar(group, new Vector3(CorlissX.x1 - 1.8f, RoadTop, z), 270f, rng);
            foreach (float z in new[] { -200f, 20f, 120f, 300f, 430f })
                ParkedCar(group, new Vector3(CorlissX.x0 + 1.8f, RoadTop, z), 90f, rng);
            foreach (float z in new[] { 40f, 170f, 240f, 340f })
                ParkedCar(group, new Vector3(VanceX.x1 - 1.7f, RoadTop, z), 270f, rng);
            foreach (float x in new[] { 350f, 410f })
                ParkedCar(group, new Vector3(x, RoadTop, QuinlanZ - 3.3f), 0f, rng);
            ParkedCar(group, new Vector3(345f, RoadTop, -DistrictRoadWidth / 2f + 1.9f), 0f, rng);
            ParkedCar(group, new Vector3(400f, RoadTop, DistrictRoadWidth / 2f - 1.9f), 180f, rng);
            foreach (float z in new[] { -380f, -120f, 90f, 320f })
                ParkedCar(group, new Vector3(RenfrewX.x1 - 1.8f, RoadTop, z), 270f, rng);
            Semi(group, new Vector3(RenfrewX.x0 + 1.9f, RoadTop, -400f), 180f, true, rng);

            // El frigorífico del polígono quedaba abierto por el este: valla hacia Corliss.
            ChainFence(group, new Vector3(299.2f, LawnTop, -452.8f), new Vector3(299.2f, LawnTop, -326.8f));
        }
    }
}
