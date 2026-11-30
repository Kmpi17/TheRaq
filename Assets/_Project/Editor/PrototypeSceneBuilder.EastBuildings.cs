using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piezas de la zona este (East.cs): HALVERSON PARK con el lago helado (en el antiguo descampado del sureste),
    /// el centro comercial EASTGATE CENTER (tienda grande, fila de locales y aparcamiento), la nave logística al sur de
    /// Gantry, la pared antirruido del borde y el horizonte de detrás. Nombres inventados.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static readonly Rect EastParkRect = Rect.MinMaxRect(122f, -309.5f, 297.5f, -110f);
        static readonly Vector2 EastLakeCenter = new(212f, -208f);
        const float EastLakeRx = 50f, EastLakeRz = 36f;

        static readonly Rect EastMallLot = Rect.MinMaxRect(316.5f, -309f, 380f, -152.5f);
        static readonly Rect[] EastMallDriveways =
        {
            Rect.MinMaxRect(CorlissX.x1, -236f, CorlissX.x1 + HousesSidewalk, -224f),   // desde Corliss
            Rect.MinMaxRect(338f, OsgoodZ - 5f - HousesSidewalk, 350f, OsgoodZ - 5f),  // desde Osgood
        };
        static readonly Rect EastDepotLot = Rect.MinMaxRect(316.5f, -452f, 428.5f, -326.5f);
        static readonly Rect EastDepotDriveway = Rect.MinMaxRect(334f, GantryZ - 5f - HousesSidewalk, 348f, GantryZ - 5f);

        static Vector2 LakePoint(float degrees, float grow) =>
            EastLakeCenter + new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad) * (EastLakeRx + grow), Mathf.Sin(degrees * Mathf.Deg2Rad) * (EastLakeRz + grow));

        // ---------- Parque con lago helado ----------

        /// <summary>
        /// HALVERSON PARK: lago helado con orilla de barro y nieve encima, camino alrededor con bancos mirando al hielo y
        /// farolas de globo, entradas desde las esquinas, caseta de calentarse (WARMING HOUSE) con un embarcadero,
        /// columpios, cancha, árboles y valla baja de hierro. Sustituye al descampado del sureste (SouthEastLot).
        /// </summary>
        static void BuildEastPark(Transform parent, System.Random rng)
        {
            var group = new GameObject("Parque_Lago").transform;
            group.SetParent(parent, false);
            var c = EastLakeCenter;
            var mud = Mat("OrillaLago", new Color(0.24f, 0.22f, 0.19f));
            var ice = Mat("HieloLago", new Color(0.74f, 0.8f, 0.84f));
            ice.SetFloat("_Smoothness", 0.75f);
            Primitive(PrimitiveType.Cylinder, "Orilla", group, new Vector3(c.x, LawnTop + 0.01f, c.y), new Vector3(EastLakeRx * 2f + 5f, 0.01f, EastLakeRz * 2f + 5f), mud, keepCollider: false);
            Primitive(PrimitiveType.Cylinder, "Hielo", group, new Vector3(c.x, LawnTop + 0.025f, c.y), new Vector3(EastLakeRx * 2f, 0.01f, EastLakeRz * 2f), ice, keepCollider: false);
            for (int i = 0; i < 14; i++)
            {
                var p = LakePoint(Range(rng, 0f, 360f), -Range(rng, 6f, 30f));
                SnowPatch(group, new Vector3(p.x, LawnTop + 0.045f, p.y), Range(rng, 0f, 180f), new Vector2(Range(rng, 3f, 9f), Range(rng, 2f, 6f)));
            }

            // Camino alrededor (polígono de 20 lados) y las entradas desde las esquinas y los lados.
            const int sides = 20;
            for (int i = 0; i < sides; i++)
                ParkPath(group, LakePoint(i * 360f / sides, 7f), LakePoint((i + 1) * 360f / sides, 7f), 2.4f);
            var entries = new (Vector2 gate, float angle)[]
            {
                (V(124f, -112f), 140f), (V(296f, -95f), 40f), (V(212f, -308f), 270f), (V(296.5f, -208f), 0f), (V(124f, -300f), 220f),
            };
            foreach (var (gate, angle) in entries) ParkPath(group, gate, LakePoint(angle, 7f), 2f);

            // Caseta de calentarse al norte del lago, con su embarcadero de tablas sobre el hielo.
            var hut = Rect.MinMaxRect(c.x - 8f, c.y + EastLakeRz + 12f, c.x + 8f, c.y + EastLakeRz + 21f);
            var facadeTile = new Vector2(ProceduralTextures.FacadeBay, ProceduralTextures.FacadeFloor);
            TexturedBox("Caseta", group, new Vector3(hut.center.x, 2.2f, hut.center.y), new Vector3(hut.width, 4.4f, hut.height), houseFacades[1], facadeTile, sidesOnly: true);
            Box("Tejado", group, new Vector3(hut.center.x, 4.5f, hut.center.y), new Vector3(hut.width + 0.8f, 0.2f, hut.height + 0.8f), tarRoof, collider: false);
            Box("Puerta", group, new Vector3(c.x, 1.2f, hut.yMin - 0.04f), new Vector3(1.4f, 2.4f, 0.06f), doorMat, collider: false);
            var hutSign = SignMat("Letrero_CasetaLago", "WARMING HOUSE", new Color(0.12f, 0.3f, 0.18f), new Color(0.95f, 0.95f, 0.9f), 371, 0.1f);
            float hutAspect = (float)hutSign.mainTexture.width / hutSign.mainTexture.height;
            SignQuad(group, new Vector3(c.x, 3.5f, hut.yMin - 0.05f), Vector3.back, 4.5f, 4.5f / hutAspect, hutSign);
            RecordPolygon("edificio", RectCorners(hut), 4.4f);
            ParkPath(group, V(c.x, hut.yMin), LakePoint(90f, 7f), 2f);
            var planks = Mat("TablasEmbarcadero", new Color(0.42f, 0.33f, 0.24f));
            Box("Embarcadero", group, new Vector3(c.x - 14f, LawnTop + 0.25f, c.y + EastLakeRz - 4f), new Vector3(3f, 0.2f, 12f), planks);
            foreach (float dz in new[] { -5f, 0f, 5f })
                foreach (float dx in new[] { -1.3f, 1.3f })
                    Primitive(PrimitiveType.Cylinder, "PosteEmbarcadero", group, new Vector3(c.x - 14f + dx, LawnTop + 0.4f, c.y + EastLakeRz - 4f + dz), new Vector3(0.2f, 0.4f, 0.2f), planks, keepCollider: false);

            // Bancos en el camino mirando al lago y farolas por fuera.
            var wood = Mat("MaderaBanco", new Color(0.36f, 0.24f, 0.14f));
            var lampPole = Mat("PosteParque", new Color(0.1f, 0.14f, 0.12f));
            var globe = EmissiveMat("GloboParque", new Color(1f, 0.85f, 0.6f), 1.8f);
            for (float a = 10f; a < 360f; a += 24f)
            {
                bool nearEntry = false;
                foreach (var (_, angle) in entries) if (Mathf.Abs(Mathf.DeltaAngle(a, angle)) < 9f) nearEntry = true;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 9f) nearEntry = true;
                var p = LakePoint(a, 4.6f);
                var toLake = (c - p).normalized;
                if (!nearEntry) Bench(group, new Vector3(p.x, LawnTop, p.y), YawOf(new Vector3(-toLake.x, 0f, -toLake.y)), wood, concreteMat);
                var q = LakePoint(a + 12f, 9.6f);
                ParkLamp(group, new Vector3(q.x, LawnTop, q.y), lampPole, globe);
            }
            TrashCan(group, new Vector3(c.x + 6f, LawnTop, hut.yMin - 3f), 0f, false);
            TrashCan(group, new Vector3(LakePoint(200f, 10f).x, LawnTop, LakePoint(200f, 10f).y), 40f, true);

            // Juegos y cancha en las esquinas del sur.
            Playground(group, new Vector3(150f, LawnTop, -282f), 0f);
            Court(group, new Vector3(276f, 0f, -270f), 1f);

            // Árboles lejos del lago, los caminos y lo construido.
            var bark = LoadMat("Corteza");
            var avoid = new List<Rect> { Grow(hut, 3f), RectAround(150f, -282f, 14f, 12f), RectAround(276f, -270f, CourtSize.x + 6f, CourtSize.y + 6f) };
            int trees = 0;
            for (int tries = 0; tries < 600 && trees < 46; tries++)
            {
                var p = V(Range(rng, EastParkRect.xMin + 2f, EastParkRect.xMax - 2f), Range(rng, EastParkRect.yMin + 2f, EastParkRect.yMax - 2f));
                var d = new Vector2((p.x - c.x) / (EastLakeRx + 13f), (p.y - c.y) / (EastLakeRz + 13f));
                if (d.sqrMagnitude < 1f) continue;
                bool blocked = false;
                foreach (var (gate, angle) in entries) if (SegmentDistance(p, gate, LakePoint(angle, 7f)) < 3f) blocked = true;
                foreach (var r in avoid) if (r.Contains(p)) blocked = true;
                if (blocked) continue;
                if (rng.NextDouble() < 0.4) BareTree(group, new Vector3(p.x, LawnTop, p.y), bark, rng, Range(rng, 0.9f, 1.4f));
                else DistrictTree(group, new Vector3(p.x, LawnTop, p.y), bark, rng, Range(rng, 0.9f, 1.35f), rng);
                trees++;
            }
            for (int i = 0; i < 8; i++)
            {
                var p = LakePoint(Range(rng, 0f, 360f), Range(rng, 14f, 30f));
                if (EastParkRect.Contains(p))
                    SnowMound(group, new Vector3(p.x, LawnTop, p.y), new Vector3(Range(rng, 1.5f, 3f), Range(rng, 0.3f, 0.6f), Range(rng, 1.5f, 3f)), Range(rng, 0f, 180f));
            }

            // Valla baja de hierro, abierta en las entradas.
            var fenceTile = new Vector2(ProceduralTextures.IronFenceWidth, 1.2f);
            void Fence(Vector3 p, Vector3 q) => FenceSegment(group, p, q, 1.2f, ironFence, fenceTile, ironMat, 2.5f, 0.05f, topRail: false);
            Fence(new Vector3(121.6f, LawnTop, -296f), new Vector3(121.6f, LawnTop, -116f));
            Fence(new Vector3(128f, LawnTop, -309.6f), new Vector3(208f, LawnTop, -309.6f));
            Fence(new Vector3(216f, LawnTop, -309.6f), new Vector3(297.6f, LawnTop, -309.6f));
            Fence(new Vector3(297.6f, LawnTop, -309.6f), new Vector3(297.6f, LawnTop, -212f));
            Fence(new Vector3(297.6f, LawnTop, -204f), new Vector3(297.6f, LawnTop, -99f));
            Fence(new Vector3(128f, LawnTop, -108.6f), new Vector3(196f, LawnTop, -108.6f));
            Fence(new Vector3(196.4f, LawnTop, -108.6f), new Vector3(196.4f, LawnTop, -90.6f));

            var parkSign = SignMat("Letrero_ParqueLago", "HALVERSON PARK", new Color(0.1f, 0.28f, 0.16f), new Color(0.95f, 0.93f, 0.85f), 372, 0.05f);
            float parkAspect = (float)parkSign.mainTexture.width / parkSign.mainTexture.height;
            var signPos = new Vector3(292f, LawnTop, -101f);
            foreach (float o in new[] { -1.3f, 1.3f })
                Box("PosteCartel", group, signPos + new Vector3(o, 0.6f, 0f) + Vector3.up * 0.6f, new Vector3(0.12f, 1.2f, 0.12f), wood, collider: false);
            SignQuad(group, signPos + Vector3.up * 1.05f + Vector3.forward * 0.05f, Vector3.forward, 3f, 3f / parkAspect, parkSign);
        }

        // ---------- Centro comercial ----------

        /// <summary>
        /// EASTGATE CENTER: tienda grande de descuento (bloque de 43 × 73 m) y fila de locales mirando al aparcamiento,
        /// con acera cubierta; aparcamiento con plazas, isletas con farola, carritos y poste alto con el nombre junto a Corliss.
        /// </summary>
        static void BuildEastMall(Transform parent, System.Random rng)
        {
            var group = new GameObject("CentroComercial_Este").transform;
            group.SetParent(parent, false);
            var lot = EastMallLot;
            TexturedBox("Asfalto", group, new Vector3(lot.center.x, LotTop / 2f, lot.center.y), new Vector3(lot.width, LotTop, lot.height), alleyMat,
                Vector2.one * ProceduralTextures.AlleyTile);
            const float front = 383f;

            // Tienda grande.
            var box = Rect.MinMaxRect(front, -305f, 426f, -232f);
            var block = TexturedMat("BloqueTiendaGrande", ProceduralTextures.RetainingWall("BloqueTiendaGrande", 141), new Color(0.86f, 0.8f, 0.7f));
            Shed(group, "TiendaGrande", box, 9f, block, new Vector2(ProceduralTextures.WallTileWidth, ProceduralTextures.WallTileHeight), tarRoof, "centro");
            Box("Entrada", group, new Vector3(front - 0.05f, 1.6f, -268f), new Vector3(0.1f, 3.2f, 12f), darkGlass, collider: false);
            Box("MarquesinaEntrada", group, new Vector3(front - 1.5f, 3.8f, -268f), new Vector3(3f, 0.3f, 16f), Mat("MarquesinaCentro", new Color(0.78f, 0.76f, 0.7f)), collider: false);
            var big = SignMat("Letrero_TiendaGrande", "DISCOUNT CENTER", new Color(0.12f, 0.25f, 0.55f), new Color(0.98f, 0.92f, 0.35f), 381, 1.2f);
            float bigAspect = (float)big.mainTexture.width / big.mainTexture.height;
            SignQuad(group, new Vector3(front - 0.06f, 6.8f, -268f), Vector3.left, 16f, Mathf.Min(3f, 16f / bigAspect), big);
            var ac = Mat("AireAcondicionado", new Color(0.7f, 0.69f, 0.64f));
            for (int i = 0; i < 8; i++)
                Box("AireTejado", group, new Vector3(Range(rng, 390f, 420f), 9.8f, Range(rng, -300f, -238f)), new Vector3(2.4f, 1.2f, 1.8f), ac, collider: false);

            // Fila de locales mirando al oeste (fachada en x = 383) y su trastienda.
            var units = new (ShopKind? kind, float z0, float z1)[]
            {
                (ShopKind.Dollar, -228f, -214f), (ShopKind.Phones, -214f, -206f), (ShopKind.Pizza, -206f, -196f), (null, -196f, -188f),
                (ShopKind.Tax, -188f, -180f), (ShopKind.Beauty, -180f, -171f), (ShopKind.Wings, -171f, -158f),
            };
            foreach (var (kind, z0, z1) in units)
            {
                var f = V(front, (z0 + z1) / 2f);
                if (kind.HasValue) NorthShop(group, kind.Value, f, Vector2.left, z1 - z0, 1, rng);
                else VacantUnit(group, f, Vector2.left, z1 - z0);
            }
            var facadeTile = new Vector2(ProceduralTextures.FacadeBay, ProceduralTextures.FacadeFloor);
            var back = Rect.MinMaxRect(front + ShopsDepth, -228f, 426f, -158f);
            TexturedBox("Trastienda", group, new Vector3(back.center.x, 2.3f, back.center.y), new Vector3(back.width, 4.6f, back.height), aptFacadeB, facadeTile, sidesOnly: true);
            Box("Tejado", group, new Vector3(back.center.x, 4.65f, back.center.y), new Vector3(back.width, 0.1f, back.height), tarRoof, collider: false);
            RecordPolygon("centro", RectCorners(back), 4.6f);

            // Acera cubierta delante de todo.
            var canopy = Mat("MarquesinaCentro", new Color(0.78f, 0.76f, 0.7f));
            var band = Mat("FranjaCentroEste", new Color(0.12f, 0.25f, 0.5f));
            var steel = Mat("AceroMarquesina", new Color(0.3f, 0.3f, 0.31f));
            var glow = EmissiveMat("LuzMarquesina", new Color(1f, 0.9f, 0.7f), 2f);
            Box("AceraTiendas", group, new Vector3(front - 1.5f, 0.075f, -231.5f), new Vector3(3f, 0.15f, 147f), concreteMat);
            Box("Marquesina", group, new Vector3(front - 1.6f, 4.55f, -193f), new Vector3(3.2f, 0.2f, 70f), canopy, collider: false);
            Box("Franja", group, new Vector3(front - 3.2f, 4.35f, -193f), new Vector3(0.12f, 0.6f, 70f), band, collider: false);
            for (float z = -226f; z <= -160f; z += 7f)
            {
                Box("Pilar", group, new Vector3(front - 2.9f, 2.3f, z), new Vector3(0.2f, 4.1f, 0.2f), steel);
                Box("LuzTecho", group, new Vector3(front - 1.6f, 4.43f, z + 3.5f), new Vector3(0.3f, 0.04f, 0.8f), glow, collider: false);
            }

            // Plazas: filas a lo largo de Z (los coches miran a ±X), con un pasillo frente a la entrada de Corliss.
            var paint = Mat("LineaAparcamiento", new Color(0.82f, 0.82f, 0.78f));
            var oil = LoadMat("Aceite");
            var pole = Mat("Poste", new Color(0.25f, 0.27f, 0.28f));
            var lamp = Mat("LuzSodio", SodiumLight);
            const float stall = 2.7f, depth = 5.5f, firstZ = -306f;
            int n = Mathf.FloorToInt((-156f - firstZ) / stall);
            float lineY = LotTop + 0.005f;
            var rows = new (float x0, float into)[] { (319f, -1f), (331f, 1f), (336.5f, -1f), (349.5f, 1f), (355f, -1f) };
            float[] lampZ = { -280f, -195f };
            int decals = 0;
            for (int r = 0; r < rows.Length; r++)
            {
                var (x0, into) = rows[r];
                float xc = x0 + depth / 2f, backX = into < 0f ? x0 : x0 + depth;
                var used = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    float sz0 = firstZ + i * stall, sz1 = sz0 + stall;
                    if (sz1 > -237f && sz0 < -223f) continue; // pasillo desde Corliss
                    bool island = false;
                    foreach (float lz in lampZ) if (r > 0 && sz0 < lz + 0.7f && sz1 > lz - 0.7f) island = true;
                    if (island) continue;
                    used[i] = true;
                    float zc = (sz0 + sz1) / 2f;
                    Box("Tope", group, new Vector3(backX - into * 0.7f, LotTop + 0.06f, zc), new Vector3(0.22f, 0.12f, 1.8f), concreteMat, collider: false);
                    double roll = rng.NextDouble();
                    if (roll < 0.28)
                        ParkedCar(group, new Vector3(xc, LotTop, zc), (rng.Next(2) == 0 ? 0f : 180f) + Range(rng, -4f, 4f), rng);
                    else if (roll < 0.32)
                        SnowMound(group, new Vector3(xc, LotTop, zc), new Vector3(3.8f, Range(rng, 0.5f, 0.9f), 2.2f), Range(rng, -10f, 10f));
                    if (oil && rng.NextDouble() < 0.3)
                        Decal(group, new Vector3(xc + Range(rng, -1f, 1f), LotTop + 0.002f + (decals++ % 10) * 0.0002f, zc + Range(rng, -0.5f, 0.5f)),
                            Range(rng, 0f, 360f), new Vector2(Range(rng, 0.8f, 1.5f), Range(rng, 0.8f, 1.8f)), oil);
                }
                for (int b = 0; b <= n; b++)
                {
                    bool left = b > 0 && used[b - 1], right = b < n && used[b];
                    if (left || right)
                        Box("Linea", group, new Vector3(xc, lineY, firstZ + b * stall), new Vector3(depth, 0.01f, 0.12f), paint, collider: false);
                }
            }
            foreach (float lx in new[] { 336.5f, 355f })
                foreach (float lz in lampZ)
                {
                    Box("Isleta", group, new Vector3(lx, 0.3f, lz), new Vector3(1.1f, 0.6f, 1.1f), concreteMat);
                    StreetLight(group, new Vector3(lx, 0.45f, lz), Vector3.forward, pole, lamp);
                }
            for (int i = 0; i < 7; i++)
                ShopCart(group, new Vector3(Range(rng, 322f, 378f), LotTop, Range(rng, -300f, -160f)), Range(rng, 0f, 360f), rng.NextDouble() < 0.3);

            // Poste alto con el nombre junto a Corliss.
            var pylon = new Vector3(318.5f, 0f, -246f);
            var pylonMat = Mat("PostePilono", new Color(0.35f, 0.33f, 0.31f));
            foreach (float oz in new[] { -1.3f, 1.3f })
                Box("PostePilono", group, pylon + new Vector3(0f, 4.8f, oz), new Vector3(0.4f, 9.6f, 0.4f), pylonMat);
            Box("CajaPilono", group, pylon + new Vector3(0f, 9.3f, 0f), new Vector3(0.5f, 2.2f, 4.6f), pylonMat, collider: false);
            foreach (float side in new[] { -1f, 1f })
                foreach (var (text, y, w) in new[] { ("EASTGATE", 9.75f, 4.2f), ("CENTER", 8.85f, 2.6f) })
                {
                    var m = SignMat($"Pilono_{text}", text, new Color(0.12f, 0.25f, 0.55f), new Color(1f, 0.95f, 0.85f), 390 + text.Length, 1.2f);
                    float asp = (float)m.mainTexture.width / m.mainTexture.height;
                    SignQuad(group, pylon + new Vector3(side * 0.27f, y, 0f), new Vector3(side, 0f, 0f), w, w / asp, m);
                }

            // Patio de servicio al sur de la tienda grande.
            Dumpster(group, new Vector3(395f, LotTop, -307f), 0f, false);
            Dumpster(group, new Vector3(410f, LotTop, -307f), 0f, true);
            for (int k = 0; k < 4; k++)
                Box("Palet", group, new Vector3(420f, LotTop + 0.08f + k * 0.15f, -307.5f), new Vector3(1.2f, 0.14f, 1f), Mat("Palet", new Color(0.55f, 0.43f, 0.28f)));
            Box("SueloServicio", group, new Vector3(404.5f, LotTop / 2f, -308.5f), new Vector3(43f, LotTop, 6f), alleyMat);
        }

        // ---------- Nave logística ----------

        /// <summary>Nave de chapa con muelles de carga al norte, camiones y remolques, garita en la entrada de Gantry y valla de malla.</summary>
        static void BuildEastDepot(Transform parent, System.Random rng)
        {
            var group = new GameObject("NaveLogistica").transform;
            group.SetParent(parent, false);
            var lot = EastDepotLot;
            TexturedBox("Asfalto", group, new Vector3(lot.center.x, LotTop / 2f, lot.center.y), new Vector3(lot.width, LotTop, lot.height), alleyMat,
                Vector2.one * ProceduralTextures.AlleyTile);
            var r = Rect.MinMaxRect(366f, -446f, 424f, -380f);
            var sheet = SouthSheet("ChapaNaveEste", new Color(0.62f, 0.64f, 0.66f), 521);
            Shed(group, "Nave", r, 10f, sheet, SheetTile, tarRoof, "nave");
            var door = Mat("PortonMuelle", new Color(0.35f, 0.36f, 0.37f));
            int k = 0;
            for (float x = r.xMin + 5f; x < r.xMax - 3f; x += 6f, k++)
            {
                Box("PortonMuelle", group, G(x, r.yMax + 0.03f, 2.8f), new Vector3(3f, 3f, 0.06f), door, collider: false);
                Box("Abrigo", group, G(x, r.yMax + 0.4f, 2.8f), new Vector3(3.6f, 3.6f, 0.8f), Mat("BajosCamion", new Color(0.07f, 0.07f, 0.07f)), collider: false);
                bool tractor = k % 3 == 0;
                if (k % 4 != 1) Semi(group, G(x, r.yMax + (tractor ? 11.5f : 7f), LotTop), 0f, tractor, rng);
            }
            WallSign(group, "Letrero_NaveEste", G(395f, r.yMax + 0.05f, 7.5f), Vector3.forward, new[] { "KINCAID FREIGHT", "DOCKS 1-9" },
                new Color(0.92f, 0.92f, 0.9f), new Color(0.15f, 0.2f, 0.45f), 522, 8f);
            // Remolques sueltos aparcados al oeste.
            for (int i = 0; i < 6; i++) Semi(group, G(326f + (i % 3) * 5f, -440f + (i / 3) * 18f, LotTop), 0f, false, rng);
            // Garita en la entrada y oficina.
            Box("Garita", group, G(352f, -331f, 1.4f), new Vector3(2.6f, 2.8f, 2.6f), Mat("GaritaBlanca", new Color(0.82f, 0.82f, 0.8f)));
            Box("CristalGarita", group, G(350.65f, -331f, 1.8f), new Vector3(0.04f, 1f, 2f), darkGlass, collider: false);
            var office = Rect.MinMaxRect(400f, -360f, 424f, -340f);
            TexturedBox("Oficina", group, new Vector3(office.center.x, 3.6f, office.center.y), new Vector3(office.width, 7.2f, office.height), aptFacadeA,
                new Vector2(ProceduralTextures.FacadeBay, ProceduralTextures.FacadeFloor), sidesOnly: true);
            Box("TejadoOficina", group, new Vector3(office.center.x, 7.25f, office.center.y), new Vector3(office.width, 0.1f, office.height), tarRoof, collider: false);
            RecordPolygon("oficina", RectCorners(office), 7.2f);
            // Valla de malla con la puerta en Gantry.
            ChainFence(group, G(317f, -327f, LotTop), G(333.5f, -327f, LotTop));
            ChainFence(group, G(348.5f, -327f, LotTop), G(428f, -327f, LotTop));
            ChainFence(group, G(317f, -327f, LotTop), G(317f, -451.5f, LotTop));
            ChainFence(group, G(317f, -451.5f, LotTop), G(428f, -451.5f, LotTop));
            ChainFence(group, G(428f, -451.5f, LotTop), G(428f, -327f, LotTop));
            var pole = Mat("PosteGalvanizado", new Color(0.5f, 0.52f, 0.53f));
            var flood = EmissiveMat("Proyector", new Color(1f, 0.95f, 0.85f), 1.5f);
            FloodTower(group, G(330f, -360f), G(370f, -370f), pole, flood);
            for (int i = 0; i < 5; i++) GarbageBag(group, G(Range(rng, 320f, 360f), Range(rng, -448f, -335f), LotTop), rng);
        }

        // ---------- Borde este ----------

        /// <summary>Pared antirruido de hormigón de 5 m en x = 499.5, con grafitis, abierta solo para la vía de mercancías (cerrada con una pared invisible).</summary>
        static void BuildEastWall(Transform parent, System.Random rng)
        {
            var group = new GameObject("ParedAntirruido").transform;
            group.SetParent(parent, false);
            const float h = 5f;
            var wallMat = LoadMat("MuroTerraplen") ?? concreteMat;
            var wallTile = new Vector2(ProceduralTextures.WallTileWidth, ProceduralTextures.WallTileHeight);
            foreach (var (z0, z1) in new[] { (SouthQuayZ, SouthFreightZ - FreightBedHalf - 1f), (SouthFreightZ + FreightBedHalf + 1f, NorthWallZ) })
            {
                var wall = TexturedBox("Pared", group, new Vector3(EastWallX + 0.25f, h / 2f, (z0 + z1) / 2f), new Vector3(0.5f, h, z1 - z0), wallMat, wallTile);
                wall.AddComponent<NoClimb>();
                Box("Albardilla", group, new Vector3(EastWallX + 0.25f, h + 0.1f, (z0 + z1) / 2f), new Vector3(0.8f, 0.2f, z1 - z0), concreteMat, collider: false);
            }
            ColliderBox(group, "LimiteMundo", new Vector3(WorldEastX + 1f, 3f, SouthFreightZ), new Vector3(0.2f, 6f, FreightBedHalf * 2f + 2f));
            if (graffitiMats != null)
                for (int i = 0; i < 26; i++)
                {
                    var g = graffitiMats[rng.Next(graffitiMats.Length)];
                    float z = Range(rng, -440f, 490f);
                    if (g) WallGraffiti(group, new Vector3(EastWallX - 0.01f, Range(rng, 1.3f, 3.4f), z), Vector3.left, Range(rng, 2.5f, 6f), g);
                }
            for (int i = 0; i < 70; i++)
                Clump(group, rng, new Vector3(Range(rng, EastWallX - 1.2f, EastWallX - 0.2f), LawnTop, Range(rng, -450f, 480f)), 0.3f, 1.1f);
        }

        /// <summary>Horizonte del este, sin colisiones: casas y naves con textura (x 512–560) y bloques lisos más lejos.</summary>
        static void BuildEastSkyline(Transform world)
        {
            var group = new GameObject("Horizonte_Este").transform;
            group.SetParent(world, false);
            var rng = new System.Random(5061);
            Box("SueloLejano", group, new Vector3(720f, -0.1f, 0f), new Vector3(440f, 0.2f, 1100f), Mat("SueloLejano", new Color(0.5f, 0.5f, 0.51f)), collider: false);
            var facadeTile = new Vector2(ProceduralTextures.FacadeBay, ProceduralTextures.FacadeFloor);
            var near = new[] { houseFacades[0], houseFacades[1], aptFacadeA, aptFacadeB, greystone };
            for (float z = -470f; z < 520f;)
            {
                float w = Range(rng, 10f, 26f);
                if (rng.NextDouble() < 0.18 || Mathf.Abs(z + w / 2f - SouthFreightZ) < 12f) { z += w; continue; }
                float h = Range(rng, 7f, 16f), d = Range(rng, 10f, 18f), x = Range(rng, 512f, 540f) + d / 2f;
                TexturedBox("Silueta", group, new Vector3(x, h / 2f, z + w / 2f), new Vector3(d, h, w), near[rng.Next(near.Length)], facadeTile, collider: false, sidesOnly: true);
                Box("Tejado", group, new Vector3(x, h + 0.05f, z + w / 2f), new Vector3(d, 0.1f, w), tarRoof, collider: false);
                z += w + Range(rng, 1f, 7f);
            }
            var far = new[] { Mat("SiluetaLadrillo", new Color(0.36f, 0.27f, 0.23f)), Mat("SiluetaGris", new Color(0.42f, 0.42f, 0.43f)), Mat("SiluetaOscura", new Color(0.26f, 0.25f, 0.25f)) };
            for (int i = 0; i < 44; i++)
            {
                float w = Range(rng, 18f, 40f), d = Range(rng, 14f, 30f);
                float h = rng.NextDouble() < 0.12 ? Range(rng, 70f, 110f) : Range(rng, 18f, 55f);
                Box("SiluetaLejana", group, new Vector3(Range(rng, 600f, 820f), h / 2f, Range(rng, -560f, 620f)), new Vector3(d, h, w), far[rng.Next(far.Length)], collider: false);
            }
            // La vía de mercancías sigue hacia el este.
            var rail = Mat("Rail", new Color(0.3f, 0.27f, 0.25f));
            foreach (float z in FreightTracksZ)
                foreach (float o in new[] { -0.72f, 0.72f })
                    Box("Rail", group, new Vector3(560f, 0.12f, z + o), new Vector3(120f, 0.15f, 0.08f), rail, collider: false);
        }
    }
}
