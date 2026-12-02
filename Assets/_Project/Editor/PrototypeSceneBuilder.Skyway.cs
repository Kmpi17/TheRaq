using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Variedad en la autopista del este (2026-12-01, petición del usuario: "un desnivel de terreno verde con naturaleza
    /// y una valla que no deje entrar" y "un carril que pase por encima"):
    /// - **Talud verde** (<see cref="BuildExpresswayGreenSlope"/>): entre Quinlan y Kingsley, el lado oeste de la trinchera
    ///   no tiene muro: baja en pendiente de césped (unos 32°) con árboles y maleza, como las autopistas de Chicago con
    ///   terraplén, y arriba lleva una valla de malla de 2.4 m que no se trepa ni se rompe.
    /// - **Viaducto HARBOR SKYWAY** (<see cref="BuildSkyway"/>): ramal elevado de peaje (nombre inventado) que sale del
    ///   carril derecho del sentido norte por una rampa (8.5 %) bajo el puente de Quinlan, sale de la trinchera, sube sobre
    ///   pilares por encima del bulevar, W PRESCOTT ST y el terraplén del tren de mercancías, y acaba cortado por obras
    ///   fuera del mundo (barreras y un límite invisible; el tablero sigue más allá del hueco, sin colisión, con una grúa).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string SkywayName = "HARBOR SKYWAY";
        const float SkywayX0 = 465.5f, SkywayX1 = 474f;     // calzada del ramal (dos carriles) dentro de la trinchera ancha del este
        const float SkywayDivergeZ = 175f;                  // acaba el estrechamiento y empieza el carril de salida llano
        const float SkywayRampZ = 195f;                     // pie de la rampa (y = −7), bajo el puente de Quinlan
        const float SkywayGroundZ = SkywayRampZ + RampRun;  // 277.35: la rampa sale a la superficie
        const float SkywayGrade = RampRise / RampRun;       // 8.5 %
        const float SkywayPierY = 5f;                       // hasta aquí es un terraplén macizo con muros; después, pilares
        const float SkywayTopY = 12.5f;                     // por encima de los vagones del terraplén norte (11 m)
        const float SkywayEndZ = 572f;                      // barreras de las obras
        const float SkywayGapZ0 = 576f, SkywayGapZ1 = 592f; // tramo que falta (el tablero sigue sin colisión hasta SkywayFarZ)
        const float SkywayFarZ = 760f;
        const float SkywayGirder = 0.9f, SkywayCap = 1f;

        static float SkywayCX => (SkywayX0 + SkywayX1) / 2f;
        static float SkywayPierZ => SkywayGroundZ + SkywayPierY / SkywayGrade;   // 336.2
        static float SkywayTopZ => SkywayGroundZ + SkywayTopY / SkywayGrade;     // 424.4

        /// <summary>Altura de la calzada del ramal en z.</summary>
        static float SkywayY(float z) => z <= SkywayRampZ ? ExpwyFloorY : Mathf.Min((z - SkywayGroundZ) * SkywayGrade, SkywayTopY);

        /// <summary>Pilares (z): fuera del bulevar (381…409), de W PRESCOTT ST con sus aceras y de las vías del terraplén.</summary>
        static readonly float[] SkywayPiers = { 350f, 372f, 416f, 444f, 472f, 507f, 532f, 556f };
        static readonly float[] SkywayFarPiers = { 600f, 628f, 656f, 684f, 712f, 740f };

        // ---------- Talud verde ----------

        static void BuildExpresswayGreenSlope(Transform root, Material wallMat, Vector2 wallTile, Material concrete, System.Random rng)
        {
            var group = new GameObject("TaludVerde").transform;
            group.SetParent(root, false);
            float top = ExpwyWideX0, foot = ExpwyX0 + HighwayWall, floorY = ExpwyFloorY;   // de x 430 (y 0) a x 441 (y −7)
            var (z0, z1) = ExpwyGreenSlope;
            float run = foot - top, angle = Mathf.Atan2(HighwayDepth, run) * Mathf.Rad2Deg, slopeLen = Mathf.Sqrt(run * run + HighwayDepth * HighwayDepth);
            float SurfaceY(float x) => -(x - top) * HighwayDepth / run;

            // Césped en pendiente: una losa girada sobre Z (baja hacia el este), de muro a muro.
            var grass = LoadMat("CespedSeco") ?? Mat("CespedTalud", new Color(0.42f, 0.44f, 0.3f));
            var rot = Quaternion.Euler(0f, 0f, -angle);
            var up = rot * Vector3.up;
            var slab = TexturedBox("Talud", group, new Vector3((top + foot) / 2f, floorY / 2f, (z0 + z1) / 2f) - up * 0.3f,
                new Vector3(slopeLen, 0.6f, z1 - z0 - 2f), grass, Vector2.one * ProceduralTextures.GrassTile);
            slab.transform.localRotation = rot;
            // Al pie, una cuneta de hormigón junto al arcén.
            Box("Cuneta", group, new Vector3(foot, floorY + 0.06f, (z0 + z1) / 2f), new Vector3(0.9f, 0.12f, z1 - z0 - 2f), concrete, collider: false);

            // Aletas de hormigón en las dos puntas (junto a los puentes), con pretil y malla encima.
            foreach (float z in new[] { z0 + 0.5f, z1 - 0.5f })
            {
                TexturedBox("Aleta", group, new Vector3((top + foot) / 2f, floorY / 2f, z), new Vector3(foot - top, HighwayDepth, 1f), wallMat, wallTile);
                Box("PretilAleta", group, new Vector3((top + foot) / 2f, 0.45f, z), new Vector3(foot - top, 0.9f, 0.5f), concrete);
                if (chainLink)
                    FenceSegment(group, new Vector3(top + 0.3f, 0.9f, z), new Vector3(foot - 0.3f, 0.9f, z), 1.8f, chainLink,
                        Vector2.one * ProceduralTextures.ChainLinkTile, ironMat, 3f, 0.05f, topRail: true, breakable: false)?.AddComponent<NoClimb>();
            }

            // Arriba, junto a la acera: bordillo y valla de malla de 2.4 m que no se trepa ni la rompe un coche.
            float fenceX = top + 0.2f;
            Box("BordilloValla", group, new Vector3(fenceX, 0.12f, (z0 + z1) / 2f), new Vector3(0.35f, 0.24f, z1 - z0 - 2f), concrete);
            if (chainLink)
                FenceSegment(group, new Vector3(fenceX, 0.24f, z0 + 1f), new Vector3(fenceX, 0.24f, z1 - 1f), 2.4f, chainLink,
                    Vector2.one * ProceduralTextures.ChainLinkTile, ironMat, 3f, 0.06f, topRail: true, breakable: false)?.AddComponent<NoClimb>();
            ColliderBox(group, "LimiteTalud", new Vector3(fenceX, 1.4f, (z0 + z1) / 2f), new Vector3(0.4f, 2.8f, z1 - z0 - 2f));

            // Naturaleza: árboles por la ladera (se ven por encima de la valla desde la acera), maleza y algo de basura.
            var bark = LoadMat("Corteza");
            for (int i = 0; i < 22; i++)
            {
                float x = Range(rng, top + 2.5f, foot - 2f), z = Range(rng, z0 + 4f, z1 - 4f);
                DistrictTree(group, new Vector3(x, SurfaceY(x), z), bark, rng, Range(rng, 0.85f, 1.25f), rng);
            }
            for (int i = 0; i < 90; i++)
            {
                float x = Range(rng, top + 0.8f, foot - 0.6f);
                Clump(group, rng, new Vector3(x, SurfaceY(x) + 0.03f, Range(rng, z0 + 2f, z1 - 2f)), 0.3f, i % 4 == 0 ? 1.5f : 0.9f);
            }
            for (int i = 0; i < 6; i++)
                GarbageBag(group, new Vector3(foot - Range(rng, 0.3f, 1.2f), floorY, Range(rng, z0 + 5f, z1 - 5f)), rng);
            for (int i = 0; i < 8; i++)
                SnowMound(group, new Vector3(foot - 0.3f, floorY, Range(rng, z0 + 5f, z1 - 5f)), new Vector3(0.7f, Range(rng, 0.15f, 0.35f), Range(rng, 3f, 8f)), Range(rng, -2f, 2f));
        }

        // ---------- Viaducto ----------

        /// <summary>Caja alineada con la calzada del ramal entre z0 y z1 (un tramo de pendiente constante), elevada lift sobre ella.</summary>
        static GameObject SkywayAlong(string name, Transform parent, float z0, float z1, float x, float width, float lift, float height, Material mat,
            bool collider, bool textured = false, Vector2 tile = default)
        {
            var a = new Vector3(x, SkywayY(z0), z0);
            var b = new Vector3(x, SkywayY(z1), z1);
            var d = b - a;
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            var center = (a + b) / 2f + rot * Vector3.up * (lift + height / 2f);
            var size = new Vector3(width, height, d.magnitude + 0.05f);
            var go = textured ? TexturedBox(name, parent, center, size, mat, tile, collider) : Box(name, parent, center, size, mat, collider);
            go.transform.localRotation = rot;
            return go;
        }

        static void BuildSkyway(Transform root, Material wallMat, Vector2 wallTile, Material asphalt, Material concrete, System.Random rng)
        {
            var group = new GameObject("Viaducto_Skyway").transform;
            group.SetParent(root, false);
            var steel = Mat("AceroEstructura", new Color(0.32f, 0.36f, 0.33f));
            float cx = SkywayCX, width = SkywayX1 - SkywayX0;
            // Calzada de un sentido con dos carriles (bordes blancos y discontinua en medio), gastada como las del bulevar.
            var roadMat = TexturedMat("CalleSkyway", ProceduralTextures.Road("CalleSkyway", width, 61, oneWay: true));
            float rampZ = SkywayRampZ, groundZ = SkywayGroundZ, pierZ = SkywayPierZ, topZ = SkywayTopZ;
            // Tramos de pendiente constante: dentro de la trinchera, fuera (macizo y sobre pilares) y arriba, llano.
            var segments = new[] { (rampZ, groundZ), (groundZ, topZ), (topZ, SkywayEndZ + 4f) };

            // Dentro de la trinchera: cuña de hormigón como las rampas. Fuera, hasta SkywayPierY: terraplén macizo con muros.
            SkywayAlong("Cuna", group, rampZ, groundZ, cx, width, -8f, 8f, wallMat, true, textured: true, tile: wallTile);
            SkywayAlong("Macizo", group, groundZ, pierZ, cx, width, -7.5f, 7.5f, wallMat, true, textured: true, tile: wallTile);
            // Sobre pilares: losa, dos vigas cajón y, arriba, llano hasta las obras.
            foreach (var (a, b) in new[] { (pierZ, topZ), (topZ, SkywayEndZ + 4f) })
            {
                SkywayAlong("Tablero", group, a, b, cx, width + 0.6f, -HighwayDeck, HighwayDeck, wallMat, true, textured: true, tile: wallTile);
                foreach (float o in new[] { -2.4f, 2.4f })
                    SkywayAlong("VigaCajon", group, a, b, cx + o, 2.2f, -HighwayDeck - SkywayGirder, SkywayGirder, wallMat, false, textured: true, tile: wallTile);
            }

            // Calzada y pretiles.
            foreach (var (a, b) in segments)
            {
                SkywayAlong("Calzada", group, a, b, cx, width, 0f, 0.02f, roadMat, false, textured: true, tile: Vector2.one * width);
                SkywayAlong("Pretil", group, a, b, SkywayX0 + 0.25f, 0.5f, 0f, 1f, wallMat, true, textured: true, tile: wallTile);   // del lado de la calzada / del césped
                if (a >= groundZ - 0.1f)
                    SkywayAlong("Pretil", group, a, b, SkywayX1 - 0.25f, 0.5f, 0f, 1f, wallMat, true, textured: true, tile: wallTile);
            }
            // Arriba (en llano): nieve sucia junto a los pretiles, manchas de aceite y algo de basura.
            var oil = LoadMat("Aceite");
            for (int i = 0; i < 14; i++)
            {
                float z = Range(rng, SkywayTopZ + 3f, SkywayEndZ - 16f);
                bool west = rng.Next(2) == 0;
                SnowMound(group, new Vector3(west ? SkywayX0 + 0.8f : SkywayX1 - 0.8f, SkywayTopY, z), new Vector3(0.6f, Range(rng, 0.12f, 0.3f), Range(rng, 2f, 6f)), Range(rng, -2f, 2f));
                if (oil) Decal(group, new Vector3(Range(rng, SkywayX0 + 1.5f, SkywayX1 - 1.5f), SkywayTopY + 0.025f + i * 0.0002f, z + 5f), Range(rng, 0f, 360f), Vector2.one * Range(rng, 0.8f, 2f), oil);
                if (i % 3 == 0) GarbageBag(group, new Vector3(west ? SkywayX0 + 0.9f : SkywayX1 - 0.9f, SkywayTopY, z + 2f), rng);
            }

            // Pilares con cabecero (hormigón, con colisión) y grafitis en los de abajo.
            foreach (float z in SkywayPiers)
                SkywayPier(group, wallMat, wallTile, z, 0f, true);
            if (graffitiMats != null)
                foreach (float z in new[] { 350f, 372f, 416f, 444f })
                {
                    var g = graffitiMats[rng.Next(graffitiMats.Length)];
                    if (g) WallGraffiti(group, new Vector3(cx - 0.81f, Range(rng, 1.4f, 2.6f), z), Vector3.left, 1.3f, g);
                }

            // Farolas de sodio en el pretil oeste, con el brazo sobre la calzada.
            var pole = Mat("PosteGalvanizado", new Color(0.5f, 0.52f, 0.53f));
            var lamp = Mat("LuzSodio", SodiumLight);
            for (float z = groundZ + 12f; z < SkywayEndZ - 6f; z += 32f)
            {
                var p = new Vector3(SkywayX0 + 0.25f, SkywayY(z) + 1f, z);
                Primitive(PrimitiveType.Cylinder, "PosteSkyway", group, p + Vector3.up * 3.5f, new Vector3(0.22f, 3.5f, 0.22f), pole, keepCollider: false);
                Box("Brazo", group, p + new Vector3(1.6f, 7f, 0f), new Vector3(3.2f, 0.15f, 0.15f), pole, collider: false);
                Box("Lampara", group, p + new Vector3(3.1f, 6.85f, 0f), new Vector3(0.9f, 0.22f, 0.5f), lamp, collider: false);
                var light = new GameObject("Luz").AddComponent<Light>();
                light.transform.SetParent(group, false);
                light.transform.localPosition = p + new Vector3(3f, 6.5f, 0f);
                light.type = LightType.Point;
                light.color = SodiumLight;
                light.range = 20f;
                light.intensity = 3f;
                light.shadows = LightShadows.None;
                light.gameObject.AddComponent<NightLight>();
            }

            // Carteles: el nombre al entrar (sobre el terraplén macizo) y el aviso de obras arriba.
            float Aspect(Material m) => (float)m.mainTexture.width / m.mainTexture.height;
            var green = new Color(0.05f, 0.33f, 0.18f);
            var orange = new Color(0.95f, 0.55f, 0.1f);
            var ink = new Color(0.95f, 0.95f, 0.92f);
            var black = new Color(0.08f, 0.08f, 0.08f);
            var nameSign = SignMat("Letrero_Skyway", SkywayName, green, ink, 401, 0.25f);
            var tollSign = SignMat("Letrero_SkywayPeaje", "TOLL ROAD  CASH ONLY", green, ink, 402, 0.25f);
            var workSign = SignMat("Letrero_SkywayObras", "ROAD CLOSED AHEAD", orange, black, 403, 0.1f);
            var bridgeSign = SignMat("Letrero_SkywayPuente", "BRIDGE WORK", orange, black, 404, 0.1f);
            void Frame(float z, Material upper, Material lower)
            {
                float y = SkywayY(z);
                foreach (float x in new[] { SkywayX0 + 0.25f, SkywayX1 - 0.25f })
                    Box("PieCartel", group, new Vector3(x, y + 1f + 3.2f, z), new Vector3(0.35f, 6.4f, 0.35f), steel, collider: false);
                Box("VigaCartel", group, new Vector3(cx, y + 7f, z), new Vector3(width, 0.45f, 0.45f), steel, collider: false);
                SignQuad(group, new Vector3(cx, y + 6f, z - 0.3f), Vector3.back, 6.5f, Mathf.Min(1.6f, 6.5f / Aspect(upper)), upper);
                SignQuad(group, new Vector3(cx, y + 4.9f, z - 0.31f), Vector3.back, 5f, Mathf.Min(0.9f, 5f / Aspect(lower)), lower);
            }
            Frame(300f, nameSign, tollSign);
            Frame(480f, workSign, bridgeSign);

            BuildSkywayWorks(group, wallMat, wallTile, concrete, steel, orange, rng);
        }

        /// <summary>Pilar de hormigón con cabecero bajo las vigas, desde baseY hasta el tablero.</summary>
        static void SkywayPier(Transform parent, Material wallMat, Vector2 wallTile, float z, float baseY, bool collider)
        {
            float capTop = SkywayY(z) - HighwayDeck - SkywayGirder, capY = capTop - SkywayCap / 2f, colTop = capTop - SkywayCap;
            TexturedBox("Cabecero", parent, new Vector3(SkywayCX, capY, z), new Vector3(SkywayX1 - SkywayX0 + 0.4f, SkywayCap, 2f), wallMat, wallTile, collider);
            TexturedBox("Pilar", parent, new Vector3(SkywayCX, (colTop + baseY) / 2f, z), new Vector3(1.6f, colTop - baseY, 1.6f), wallMat, wallTile, collider);
        }

        /// <summary>
        /// El final: barreras de obra con conos y un límite invisible, el borde roto del tablero con las armaduras al aire, el
        /// tramo que falta y el tablero que sigue al otro lado (sin colisión, se pierde en la niebla) con una grúa torre.
        /// </summary>
        static void BuildSkywayWorks(Transform group, Material wallMat, Vector2 wallTile, Material concrete, Material steel, Color orange, System.Random rng)
        {
            float cx = SkywayCX, width = SkywayX1 - SkywayX0, y = SkywayTopY;
            var orangeMat = Mat("NaranjaObras", orange);
            var white = Mat("BlancoObras", new Color(0.92f, 0.92f, 0.9f));
            var rebar = Mat("Armadura", new Color(0.35f, 0.2f, 0.12f));

            // Barreras de hormigón de lado a lado con tablas a franjas, conos delante y el cartel.
            for (float x = SkywayX0 + 0.6f; x < SkywayX1 - 0.6f; x += 2.6f)
            {
                float len = Mathf.Min(2.5f, SkywayX1 - 0.6f - x);
                Box("BarreraObra", group, new Vector3(x + len / 2f, y + 0.4f, SkywayEndZ), new Vector3(len, 0.8f, 0.6f), concrete);
                Box("TablaNaranja", group, new Vector3(x + len / 2f, y + 1.1f, SkywayEndZ - 0.1f), new Vector3(len - 0.2f, 0.25f, 0.06f), orangeMat, collider: false);
                Box("TablaBlanca", group, new Vector3(x + len / 2f, y + 1.38f, SkywayEndZ - 0.1f), new Vector3(len - 0.2f, 0.25f, 0.06f), white, collider: false);
            }
            for (int i = 0; i < 7; i++)
            {
                var p = new Vector3(Range(rng, SkywayX0 + 1f, SkywayX1 - 1f), y, SkywayEndZ - Range(rng, 3f, 14f));
                Primitive(PrimitiveType.Cylinder, "Cono", group, p + Vector3.up * 0.35f, new Vector3(0.3f, 0.35f, 0.3f), orangeMat, keepCollider: false);
                Box("BaseCono", group, p + Vector3.up * 0.02f, new Vector3(0.45f, 0.04f, 0.45f), Mat("NegroGoma", new Color(0.06f, 0.06f, 0.06f)), collider: false);
            }
            var sign = SignMat("Letrero_CalleCortada", "ROAD CLOSED", orange, new Color(0.08f, 0.08f, 0.08f), 321, 0.1f);
            float aspect = (float)sign.mainTexture.width / sign.mainTexture.height;
            SignQuad(group, new Vector3(cx, y + 2.2f, SkywayEndZ - 0.35f), Vector3.back, 2.6f, 2.6f / aspect, sign);
            ColliderBox(group, "LimiteMundo", new Vector3(cx, y + 3f, SkywayEndZ + 0.6f), new Vector3(width + 1f, 6f, 0.6f));

            // Borde roto: armaduras al aire donde se acaba el tablero.
            for (float x = SkywayX0 + 0.4f; x < SkywayX1; x += 0.7f)
            {
                float stick = Range(rng, 0.6f, 2.2f);
                Box("Armadura", group, new Vector3(x, y - Range(rng, 0.2f, 0.9f), SkywayGapZ0 + stick / 2f), new Vector3(0.05f, 0.05f, stick), rebar, collider: false);
            }
            // El tablero sigue al otro lado del hueco (sin colisión) hasta perderse en la niebla.
            foreach (var (a, b) in new[] { (SkywayGapZ1, SkywayFarZ) })
            {
                Box("TableroLejano", group, new Vector3(cx, y - HighwayDeck / 2f, (a + b) / 2f), new Vector3(width + 0.6f, HighwayDeck, b - a), concrete, collider: false);
                foreach (float o in new[] { -2.4f, 2.4f })
                    Box("VigaLejana", group, new Vector3(cx + o, y - HighwayDeck - SkywayGirder / 2f, (a + b) / 2f), new Vector3(2.2f, SkywayGirder, b - a), concrete, collider: false);
                foreach (float x in new[] { SkywayX0 + 0.25f, SkywayX1 - 0.25f })
                    Box("PretilLejano", group, new Vector3(x, y + 0.5f, (a + b) / 2f), new Vector3(0.5f, 1f, b - a), concrete, collider: false);
                for (float x = SkywayX0 + 0.4f; x < SkywayX1; x += 0.7f)
                {
                    float stick = Range(rng, 0.6f, 2f);
                    Box("Armadura", group, new Vector3(x, y - Range(rng, 0.2f, 0.9f), a - stick / 2f), new Vector3(0.05f, 0.05f, stick), rebar, collider: false);
                }
            }
            foreach (float z in SkywayFarPiers) SkywayPier(group, wallMat, wallTile, z, -4f, false);

            // Grúa torre junto al hueco: un hito que se ve de lejos.
            var crane = Mat("AmarilloGrua", new Color(0.85f, 0.65f, 0.12f));
            var mast = new Vector3(cx + 11f, 0f, (SkywayGapZ0 + SkywayGapZ1) / 2f + 6f);
            const float h = 38f;
            Box("MastilGrua", group, mast + Vector3.up * (h / 2f - 2f), new Vector3(1.6f, h + 4f, 1.6f), crane, collider: false);
            for (float yy = 2f; yy < h; yy += 2.4f)
                Box("Celosia", group, mast + new Vector3(0f, yy, 0f), new Vector3(1.75f, 0.12f, 1.75f), steel, collider: false);
            Box("Pluma", group, mast + new Vector3(-16f, h + 0.6f, 0f), new Vector3(36f, 1.1f, 1.1f), crane, collider: false);
            Box("Contrapluma", group, mast + new Vector3(7f, h + 0.6f, 0f), new Vector3(12f, 1f, 1.4f), crane, collider: false);
            Box("Contrapeso", group, mast + new Vector3(11.5f, h - 0.6f, 0f), new Vector3(2.5f, 2f, 1.8f), concrete, collider: false);
            Box("Cabina", group, mast + new Vector3(-1.4f, h - 1.2f, 0f), new Vector3(1.4f, 1.6f, 1.6f), white, collider: false);
            Box("Torreta", group, mast + new Vector3(0f, h + 3.4f, 0f), new Vector3(0.8f, 5f, 0.8f), crane, collider: false);
            Box("Cable", group, mast + new Vector3(-24f, h - 8f, 0f), new Vector3(0.05f, 17f, 0.05f), Mat("Cable", new Color(0.03f, 0.03f, 0.03f)), collider: false);
            var beacon = new GameObject("LuzGrua").AddComponent<Light>();
            beacon.transform.SetParent(group, false);
            beacon.transform.localPosition = mast + Vector3.up * (h + 6.2f);
            beacon.type = LightType.Point;
            beacon.color = new Color(1f, 0.15f, 0.1f);
            beacon.range = 6f;
            beacon.intensity = 2f;
            beacon.shadows = LightShadows.None;
            beacon.gameObject.AddComponent<NightLight>();
            Box("Baliza", group, mast + Vector3.up * (h + 6f), new Vector3(0.4f, 0.4f, 0.4f), EmissiveMat("BalizaRoja", new Color(1f, 0.15f, 0.1f), 2f), collider: false);
        }
    }
}
