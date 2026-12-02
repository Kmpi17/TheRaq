using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Autopista hundida del este, S KINCAID EXPWY (2026-11-30): la misma sección que la del oeste (trinchera de 7 m,
    /// dos calzadas de 3 carriles, mediana New Jersey), de norte a sur en x 440…465, de un túnel (bajo Prescott y el
    /// terraplén) a otro (bajo la vía de mercancías, Dock y el muelle). A diferencia de la del oeste, **se puede entrar**:
    /// rampas de entrada y salida en tres enlaces (medio diamante en W KINGSLEY BLVD y diamantes completos en W KESSLER CT
    /// y W GANTRY ST). Donde hay rampas la trinchera se ensancha (x 430…475): cada rampa es una cuña de hormigón con
    /// pendiente del 8.5 % que sube de la calzada a la calle junto al puente, con un tramo llano para incorporarse y un
    /// estrechamiento de 15 m. El carril derecho y las rampas van en la red del tráfico (Traffic.cs,
    /// <see cref="AddExpresswayStations"/> y <see cref="AddExpresswayLinks"/>); los otros dos carriles llevan coches
    /// decorativos (<see cref="HighwayCar"/>) que frenan si hay algo delante.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string ExpresswayName = "S KINCAID EXPWY";
        const float ExpwyX0 = 440f, ExpwyX1 = 465f;              // caras exteriores de la trinchera estrecha
        const float ExpwyWideX0 = 430f, ExpwyWideX1 = 475f;      // y de la ancha, donde hay rampas
        const float ExpwyMedianX = 452.5f;
        const float ExpwySouthPortalZ = -452f, ExpwySouthEndZ = -480f;   // boca sur y fondo oscuro (bajo la vía y Dock)
        const float ExpwyNorthPortalZ = 483.5f, ExpwyNorthEndZ = 540f;   // boca norte (acera sur de Prescott) y fondo
        const float ExpwyRoofSouthZ = SouthQuayZ, ExpwyRoofNorthZ = 545f;
        const float RampRise = 7f, RampRun = 82.35f, RampFlat = 20f, RampTaper = 15f; // 8.5 %
        const float RampWestX = 436f, RampEastX = 469f;           // eje de las rampas
        const float ExpwySpeed = 20f, RampSpeed = 11f;

        static float ExpwyFloorY => -HighwayDepth;
        static float ExpwyLaneX(bool north, int lane) =>
            ExpwyMedianX + (north ? 1f : -1f) * (HighwayMedianWidth / 2f + ProceduralTextures.HighwayShoulderLeft + (lane + 0.5f) * ProceduralTextures.HighwayLane);

        /// <summary>
        /// Rampas por enlace: el borde de la calle donde llega la rampa (zTop, acera incluida), hacia dónde baja
        /// (dir: +1 hacia +Z, −1 hacia −Z) y el eje del carril de la calle que cruza (donde está el nodo del tráfico). Al
        /// oeste va la calzada hacia el sur y al este la de hacia el norte, así que en las que bajan hacia +Z la del oeste es
        /// de salida y la del este de entrada, y al revés. Desde 2026-12-01 solo hay dos enlaces (el usuario veía demasiadas
        /// entradas y salidas): diamante completo en Kessler y medio diamante al norte de Gantry. Kingsley ya no tiene.
        /// </summary>
        static readonly (string street, float zTop, float dir, float laneZ)[] ExpwyRamps =
        {
            ("W KESSLER CT", 9f, 1f, 0f),
            ("W KESSLER CT", -9f, -1f, 0f),
            ("W GANTRY ST", -311.5f, 1f, -319f),   // medio diamante: salida del sentido sur y entrada al norte
        };

        /// <summary>Zonas anchas de las rampas (a los dos lados) y si se estrechan en diagonal por el sur y por el norte.</summary>
        static readonly (float z0, float z1, bool taperSouth, bool taperNorth)[] ExpwyWideZones =
        {
            (-9f - RampRun - RampFlat, 9f + RampRun + RampFlat, true, true),
            (-326.5f, -311.5f + RampRun + RampFlat, false, true),   // Gantry: por el sur, escalón bajo el tablero
        };

        /// <summary>
        /// Todas las zonas anchas, con el lado que se ensancha: las de las rampas (los dos) y la de la rampa del viaducto
        /// HARBOR SKYWAY (solo el este, Skyway.cs), que acaba en un escalón donde la rampa sale a la superficie.
        /// </summary>
        static IEnumerable<(float z0, float z1, bool taperSouth, bool taperNorth, bool west, bool east)> ExpwyWideAll()
        {
            foreach (var w in ExpwyWideZones) yield return (w.z0, w.z1, w.taperSouth, w.taperNorth, true, true);
            yield return (SkywayDivergeZ, SkywayGroundZ, true, false, false, true);
        }

        /// <summary>Talud de césped del oeste (Skyway.cs): ahí no hay muro, la trinchera se abre en pendiente hasta x 430.</summary>
        static readonly (float z0, float z1) ExpwyGreenSlope = (208f, 380f);

        /// <summary>Puentes de las calles que cruzan (z de acera a acera).</summary>
        static readonly (string name, float z0, float z1)[] ExpwyBridges =
        {
            ("Kingsley", 381f, 409f), ("Quinlan", 192.5f, 207.5f), ("Kessler", -9f, 9f), ("Osgood", -152.5f, -137.5f), ("Gantry", -326.5f, -311.5f),
        };

        static bool ExpwyRampIsOff(float dir, bool west) => west ? dir > 0f : dir < 0f;

        static (float z0, float z1) ExpwyZoneWithTapers(float z0, float z1, bool taperSouth, bool taperNorth) =>
            (z0 - (taperSouth ? RampTaper : 0f), z1 + (taperNorth ? RampTaper : 0f));

        /// <summary>¿Está el tramo z0…z1 entero dentro de una zona ancha por ese lado (sin contar los estrechamientos)?</summary>
        static bool ExpwyIsWide(bool west, float z0, float z1)
        {
            foreach (var w in ExpwyWideAll())
                if ((west ? w.west : w.east) && z0 >= w.z0 - 0.01f && z1 <= w.z1 + 0.01f) return true;
            return false;
        }

        static float ExpwyOuterX(bool west, bool wide) => west ? (wide ? ExpwyWideX0 : ExpwyX0) : (wide ? ExpwyWideX1 : ExpwyX1);

        /// <summary>Huecos del "Suelo" (BuildStreets): la trinchera entera (también bajo los techos de los túneles), las zonas anchas y el talud.</summary>
        static List<Rect> ExpresswayGroundHoles()
        {
            var holes = new List<Rect> { Rect.MinMaxRect(ExpwyX0, SouthQuayZ, ExpwyX1, WorldNorthZ) };
            foreach (var w in ExpwyWideAll())
            {
                var (z0, z1) = ExpwyZoneWithTapers(w.z0, w.z1, w.taperSouth, w.taperNorth);
                holes.Add(Rect.MinMaxRect(ExpwyOuterX(true, w.west), z0, ExpwyOuterX(false, w.east), z1));
            }
            holes.Add(Rect.MinMaxRect(ExpwyWideX0, ExpwyGreenSlope.z0, ExpwyX0, ExpwyGreenSlope.z1));
            return holes;
        }

        /// <summary>Tramos de z por donde se ve el cielo (sin puentes ni túneles).</summary>
        static List<(float, float)> ExpwyOpenStretches()
        {
            var open = new List<(float, float)>();
            float z = ExpwySouthPortalZ;
            var bridges = new List<(string name, float z0, float z1)>(ExpwyBridges);
            bridges.Sort((a, b) => a.z0.CompareTo(b.z0));
            foreach (var b in bridges) { open.Add((z, b.z0)); z = b.z1; }
            open.Add((z, ExpwyNorthPortalZ));
            return open;
        }

        static List<(float, float)> Intersect(List<(float, float)> a, List<(float, float)> b)
        {
            var result = new List<(float, float)>();
            foreach (var (a0, a1) in a)
                foreach (var (b0, b1) in b)
                {
                    float lo = Mathf.Max(a0, b0), hi = Mathf.Min(a1, b1);
                    if (hi - lo > 0.05f) result.Add((lo, hi));
                }
            return result;
        }

        /// <summary>
        /// Tramos de z de un lado con muro estrecho (fuera de las zonas anchas de ese lado, sus estrechamientos y, al
        /// oeste, el talud), de punta a punta.
        /// </summary>
        static List<(float, float)> ExpwyNarrowStretches(bool west, float from, float to)
        {
            var zones = new List<(float, float)>();
            foreach (var w in ExpwyWideAll())
                if (west ? w.west : w.east) zones.Add(ExpwyZoneWithTapers(w.z0, w.z1, w.taperSouth, w.taperNorth));
            if (west) zones.Add(ExpwyGreenSlope);
            zones.Sort((p, q) => p.Item1.CompareTo(q.Item1));
            var list = new List<(float, float)>();
            float z = from;
            foreach (var (z0, z1) in zones) { if (z0 > z) list.Add((z, z0)); z = Mathf.Max(z, z1); }
            if (to > z) list.Add((z, to));
            return list;
        }

        static List<(float, float)> ExpwyWideStretches(bool west)
        {
            var list = new List<(float, float)>();
            foreach (var w in ExpwyWideAll()) if (west ? w.west : w.east) list.Add((w.z0, w.z1));
            return list;
        }

        // ---------- Construcción ----------

        static void BuildExpressway(Transform world)
        {
            var root = new GameObject("Autopista_Este").transform;
            root.SetParent(world, false);
            var rng = new System.Random(2030);

            var wallMat = LoadMat("MuroContencion") ?? TexturedMat("MuroContencion", ProceduralTextures.RetainingWall("MuroContencion", 41));
            var roadMat = LoadMat("Autopista") ?? TexturedMat("Autopista", ProceduralTextures.Highway("Autopista", HighwayCarriageway, 42));
            var concrete = Mat("HormigonPuente", new Color(0.58f, 0.57f, 0.54f));
            var barrier = Mat("BarreraMediana", new Color(0.66f, 0.65f, 0.61f));
            var asphalt = Mat("Asfalto", new Color(0.17f, 0.17f, 0.18f));
            var wallTile = new Vector2(ProceduralTextures.WallTileWidth, ProceduralTextures.WallTileHeight);
            float floorY = ExpwyFloorY;
            float z0 = ExpwyRoofSouthZ, z1 = ExpwyRoofNorthZ, length = z1 - z0, midZ = (z0 + z1) / 2f;
            float inner0 = ExpwyX0 + HighwayWall, inner1 = ExpwyX1 - HighwayWall, cw = HighwayCarriageway;

            // Calzadas: la del oeste (hacia el sur) girada 180° para que la línea amarilla quede junto a la mediana.
            var roadTile = new Vector2(cw, ProceduralTextures.HighwayTile);
            TexturedBox("Calzada_Sur", root, new Vector3(inner0 + cw / 2f, floorY - 0.15f, midZ), new Vector3(cw, 0.3f, length), roadMat, roadTile)
                .transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            TexturedBox("Calzada_Norte", root, new Vector3(inner1 - cw / 2f, floorY - 0.15f, midZ), new Vector3(cw, 0.3f, length), roadMat, roadTile);
            Box("BajoMediana", root, new Vector3(ExpwyMedianX, floorY - 0.15f, midZ), new Vector3(HighwayMedianWidth, 0.3f, length), concrete);
            Box("Mediana", root, new Vector3(ExpwyMedianX, floorY + 0.2f, midZ), new Vector3(HighwayMedianWidth, 0.4f, length), barrier);
            Box("MedianaCuerpo", root, new Vector3(ExpwyMedianX, floorY + 0.7f, midZ), new Vector3(0.35f, 0.6f, length), barrier);

            // Muros de la trinchera estrecha (de punta a punta, también en los túneles), fuera de las zonas anchas.
            foreach (bool west in new[] { true, false })
                foreach (var (a, b) in ExpwyNarrowStretches(west, z0, z1))
                {
                    float x = west ? ExpwyX0 + HighwayWall / 2f : ExpwyX1 - HighwayWall / 2f;
                    TexturedBox("MuroContencion", root, new Vector3(x, floorY / 2f, (a + b) / 2f), new Vector3(HighwayWall, HighwayDepth, b - a), wallMat, wallTile);
                }

            BuildExpresswayWideZones(root, wallMat, wallTile, asphalt, concrete);
            BuildExpresswayRamps(root, wallMat, wallTile, asphalt, concrete);
            BuildExpresswayBridges(root, concrete);
            BuildExpresswayTunnels(root, concrete);
            BuildExpresswayEdges(root, concrete);
            BuildExpresswayFurniture(root, rng);
            BuildExpresswayGreenSlope(root, wallMat, wallTile, concrete, rng);   // Skyway.cs
            BuildSkyway(root, wallMat, wallTile, asphalt, concrete, rng);        // Skyway.cs
            BuildExpresswayTraffic();
        }

        /// <summary>Zonas anchas: muros exteriores, suelo de los carriles de las rampas, estrechamientos en diagonal y escalones (solo en los lados que se ensanchan).</summary>
        static void BuildExpresswayWideZones(Transform root, Material wallMat, Vector2 wallTile, Material asphalt, Material concrete)
        {
            float floorY = ExpwyFloorY;
            foreach (var w in ExpwyWideAll())
            {
                var group = new GameObject("ZonaAncha").transform;
                group.SetParent(root, false);
                var (t0, t1) = ExpwyZoneWithTapers(w.z0, w.z1, w.taperSouth, w.taperNorth);
                float len = w.z1 - w.z0, mid = (w.z0 + w.z1) / 2f;
                var sides = new List<bool>();
                if (w.west) sides.Add(true);
                if (w.east) sides.Add(false);
                foreach (bool west in sides)
                {
                    float x = west ? ExpwyWideX0 + HighwayWall / 2f : ExpwyWideX1 - HighwayWall / 2f;
                    TexturedBox("MuroContencion", group, new Vector3(x, floorY / 2f, mid), new Vector3(HighwayWall, HighwayDepth, len), wallMat, wallTile);
                    // Suelo de los carriles de las rampas (incluido el estrechamiento, que tapa la cuña).
                    float a = west ? ExpwyWideX0 + HighwayWall : ExpwyX1 - HighwayWall, b = west ? ExpwyX0 + HighwayWall : ExpwyWideX1 - HighwayWall;
                    Box("SueloRampa", group, new Vector3((a + b) / 2f, floorY - 0.15f, (t0 + t1) / 2f), new Vector3(b - a, 0.3f, t1 - t0), asphalt);
                }

                // Estrechamientos: muro en diagonal (cuña de tierra con su cara de hormigón) y suelo de calle encima.
                // Sin estrechamiento: escalón de hormigón (bajo un puente, o donde la rampa del viaducto sale a la superficie).
                foreach (var (zEdge, away, taper) in new[] { (w.z0, -1f, w.taperSouth), (w.z1, 1f, w.taperNorth) })
                    foreach (bool west in sides)
                    {
                        float outer = west ? ExpwyWideX0 : ExpwyWideX1, wallIn = west ? ExpwyWideX0 + HighwayWall : ExpwyWideX1 - HighwayWall;
                        float narrowIn = west ? ExpwyX0 + HighwayWall : ExpwyX1 - HighwayWall;
                        if (taper)
                        {
                            var poly = new List<Vector2> { V(outer, zEdge), V(wallIn, zEdge), V(narrowIn, zEdge + away * RampTaper), V(outer, zEdge + away * RampTaper) };
                            Prism("Estrechamiento", group, poly, floorY - 0.3f, -0.2f, wallMat, Vector2.one * 8f, wallTile, top: false);
                            Prism("SueloEstrechamiento", group, poly, -0.2f, 0f, asphalt, Vector2.one * 8f, Vector2.one, sides: false);
                        }
                        else
                        {
                            float a = west ? ExpwyWideX0 : ExpwyX1, b = west ? ExpwyX0 : ExpwyWideX1;
                            Box("Escalon", group, new Vector3((a + b) / 2f, floorY / 2f, zEdge + away * 0.5f), new Vector3(b - a, HighwayDepth, 1f), concrete);
                        }
                    }
            }
        }

        /// <summary>
        /// Rampas: cuña de hormigón de RampRun m de largo que sube del suelo de la trinchera (y = −7) a la calle en zTop,
        /// con asfalto encima, pretil en el lado que da a la calzada y raya de borde.
        /// </summary>
        static void BuildExpresswayRamps(Transform root, Material wallMat, Vector2 wallTile, Material asphalt, Material concrete)
        {
            var group = new GameObject("Rampas").transform;
            group.SetParent(root, false);
            var paint = Mat("PinturaVial", new Color(0.8f, 0.8f, 0.76f));
            var yellow = Mat("LineaAmarillaRampa", new Color(0.85f, 0.68f, 0.15f));
            float floorY = ExpwyFloorY;
            const float thickness = 8f;
            foreach (var (street, zTop, dir, _) in ExpwyRamps)
                foreach (bool west in new[] { true, false })
                {
                    float x0 = west ? ExpwyWideX0 + HighwayWall : ExpwyX1 - HighwayWall;
                    float x1 = west ? ExpwyX0 + HighwayWall : ExpwyWideX1 - HighwayWall;
                    float cx = (x0 + x1) / 2f, width = x1 - x0;
                    var top = new Vector3(cx, 0f, zTop);
                    var low = new Vector3(cx, floorY, zTop + dir * RampRun);
                    var along = (low - top).normalized;
                    var rot = Quaternion.LookRotation(along, Vector3.up);
                    var up = rot * Vector3.up;
                    float len = Vector3.Distance(top, low);
                    var mid = (top + low) / 2f;
                    var ramp = new GameObject($"Rampa_{street}_{(ExpwyRampIsOff(dir, west) ? "Salida" : "Entrada")}").transform;
                    ramp.SetParent(group, false);
                    // Donde iba la acera (el tablero del puente queda a la vista): asfalto hasta la calzada.
                    Box("Enlace", ramp, new Vector3(cx, RoadTop / 2f, zTop - dir * 1.6f), new Vector3(width, RoadTop, 3.2f), asphalt, collider: false);
                    var body = TexturedBox("Cuna", ramp, mid - up * (thickness / 2f), new Vector3(width, thickness, len), wallMat, wallTile);
                    body.transform.localRotation = rot;
                    var surface = Box("Asfalto", ramp, mid + up * 0.01f, new Vector3(width, 0.02f, len), asphalt, collider: false);
                    surface.transform.localRotation = rot;
                    // Pretil del lado de la calzada (la caída hasta los carriles) y rayas de borde.
                    float side = west ? 1f : -1f, edge = west ? x1 : x0;
                    var parapet = Box("Pretil", ramp, mid + up * 0.45f + Vector3.right * (edge - cx - side * 0.25f), new Vector3(0.5f, 0.9f, len), concrete);
                    parapet.transform.localRotation = rot;
                    var white = Box("RayaBorde", ramp, mid + up * 0.025f + Vector3.right * (west ? x0 + 0.5f - cx : x1 - 0.5f - cx), new Vector3(0.15f, 0.01f, len), paint, collider: false);
                    white.transform.localRotation = rot;
                    var amber = Box("RayaAmarilla", ramp, mid + up * 0.025f + Vector3.right * (edge - cx - side * 0.9f), new Vector3(0.15f, 0.01f, len), yellow, collider: false);
                    amber.transform.localRotation = rot;
                }
        }

        /// <summary>Tableros de los puentes de las calles que cruzan, vigas, pila en la mediana y pretiles con malla donde no llega una rampa.</summary>
        static void BuildExpresswayBridges(Transform root, Material concrete)
        {
            var steel = Mat("AceroEstructura", new Color(0.32f, 0.36f, 0.33f));
            float floorY = ExpwyFloorY;
            foreach (var (name, z0, z1) in ExpwyBridges)
            {
                var group = new GameObject($"Puente_{name}").transform;
                group.SetParent(root, false);
                float bx0 = ExpwyOuterX(true, ExpwyIsWide(true, z0, z1)), bx1 = ExpwyOuterX(false, ExpwyIsWide(false, z0, z1));
                float cz = (z0 + z1) / 2f, depth = z1 - z0, span = bx1 - bx0 - 2f * HighwayWall, cx = (bx0 + bx1) / 2f;
                Box("Tablero", group, new Vector3(cx, -HighwayDeck / 2f, cz), new Vector3(bx1 - bx0, HighwayDeck, depth), concrete);
                for (float z = z0 + 1.25f; z < z1; z += 2.5f)
                    Box("Viga", group, new Vector3(cx, -HighwayDeck - 0.4f, z), new Vector3(span, 0.8f, 0.45f), steel, collider: false);
                Box("Cabecera", group, new Vector3(ExpwyMedianX, -HighwayDeck - 1.1f, cz), new Vector3(1.2f, 0.6f, depth - 1f), concrete, collider: false);
                foreach (float t in new[] { -0.35f, 0f, 0.35f })
                {
                    float pierTop = -HighwayDeck - 1.4f;
                    Primitive(PrimitiveType.Cylinder, "Pilar", group, new Vector3(ExpwyMedianX, (pierTop + floorY) / 2f, cz + t * depth),
                        new Vector3(0.75f, (pierTop - floorY) / 2f, 0.75f), concrete, keepCollider: false);
                }
                // Pretiles: sobre la calzada siempre; sobre los carriles anchos solo si no llega una rampa por ese borde y
                // si al otro lado del borde sigue el hueco (si no, hay suelo y escalón).
                foreach (float z in new[] { z0, z1 })
                {
                    float inward = z == z0 ? 0.2f : -0.2f, beyond = z - inward * 2.5f;
                    var ranges = new List<(float, float)>();
                    bool ramp = false;
                    foreach (var r in ExpwyRamps) if (Mathf.Abs(r.zTop - z) < 0.1f) ramp = true;
                    if (ramp) ranges.Add((ExpwyX0 + HighwayWall, ExpwyX1 - HighwayWall));
                    else ranges.Add((ExpwyOuterX(true, bx0 < ExpwyX0 && ExpwyIsWide(true, beyond, beyond)), ExpwyOuterX(false, bx1 > ExpwyX1 && ExpwyIsWide(false, beyond, beyond))));
                    foreach (var (a, b) in ranges)
                    {
                        Box("Pretil", group, new Vector3((a + b) / 2f, 0.45f, z + inward), new Vector3(b - a, 0.9f, 0.4f), concrete);
                        if (chainLink)
                            FenceSegment(group, new Vector3(a + 0.3f, 0.9f, z + inward), new Vector3(b - 0.3f, 0.9f, z + inward), 1.8f, chainLink,
                                Vector2.one * ProceduralTextures.ChainLinkTile, ironMat, 2.5f, 0.05f, topRail: true);
                    }
                    Box("Cara", group, new Vector3(cx, -HighwayDeck / 2f - 0.2f, z), new Vector3(bx1 - bx0, HighwayDeck + 0.4f, 0.1f), concrete, collider: false);
                }
            }
        }

        /// <summary>Túneles: el norte bajo Prescott y el terraplén, el sur bajo la vía de mercancías, Dock y el muelle.</summary>
        static void BuildExpresswayTunnels(Transform root, Material concrete)
        {
            ExpresswayTunnel(root, concrete, "Tunel_Norte", ExpwyNorthPortalZ, ExpwyNorthEndZ, ExpwyNorthPortalZ, ExpwyRoofNorthZ);
            ExpresswayTunnel(root, concrete, "Tunel_Sur", ExpwySouthPortalZ, ExpwySouthEndZ, ExpwyRoofSouthZ, ExpwySouthPortalZ);
            float inner0 = ExpwyX0 + HighwayWall, inner1 = ExpwyX1 - HighwayWall;
            foreach (var (z, inward) in new[] { (ExpwyNorthPortalZ, -0.2f), (ExpwySouthPortalZ, 0.2f) })
            {
                Box("PretilBoca", root, new Vector3(ExpwyMedianX, 0.45f, z + inward), new Vector3(inner1 - inner0 + 2f, 0.9f, 0.4f), concrete);
                if (chainLink)
                    FenceSegment(root, new Vector3(inner0, 0.9f, z + inward), new Vector3(inner1, 0.9f, z + inward), 1.8f, chainLink,
                        Vector2.one * ProceduralTextures.ChainLinkTile, ironMat, 2.5f, 0.05f, topRail: true);
            }
        }

        static void ExpresswayTunnel(Transform root, Material concrete, string name, float mouthZ, float endZ, float roofZ0, float roofZ1)
        {
            var group = new GameObject(name).transform;
            group.SetParent(root, false);
            float inward = Mathf.Sign(endZ - mouthZ);
            float inner0 = ExpwyX0 + HighwayWall, inner1 = ExpwyX1 - HighwayWall, span = inner1 - inner0, cx = (inner0 + inner1) / 2f;
            Box("Techo", group, new Vector3((ExpwyX0 + ExpwyX1) / 2f, -HighwayDeck / 2f, (roofZ0 + roofZ1) / 2f), new Vector3(ExpwyX1 - ExpwyX0, HighwayDeck, roofZ1 - roofZ0), concrete);
            var dark = Mat("HormigonOscuro", new Color(0.3f, 0.3f, 0.29f));
            Box("Dintel", group, new Vector3(cx, -HighwayDeck - 0.6f, mouthZ + inward * 0.5f), new Vector3(span, 1.2f, 1f), concrete, collider: false);
            Box("TechoInterior", group, new Vector3(cx, -HighwayDeck - 0.02f, (mouthZ + endZ) / 2f), new Vector3(span, 0.04f, Mathf.Abs(endZ - mouthZ)), dark, collider: false);
            Box("Fondo", group, new Vector3(cx, -(HighwayDeck + HighwayDepth) / 2f, endZ - inward * 0.5f), new Vector3(span, HighwayDepth - HighwayDeck, 1f),
                Mat("FondoTunel", new Color(0.015f, 0.015f, 0.018f)));
            var lamp = EmissiveMat("LuzTunel", new Color(1f, 0.85f, 0.6f), 2.2f);
            float length = Mathf.Abs(endZ - mouthZ);
            foreach (float x in new[] { inner0 + HighwayCarriageway / 2f, inner1 - HighwayCarriageway / 2f })
                for (float d = 3f; d < length - 2f; d += 6f)
                    Box("Fluorescente", group, new Vector3(x, -HighwayDeck - 0.08f, mouthZ + inward * d), new Vector3(0.35f, 0.1f, 2.4f), lamp, collider: false);
            var light = new GameObject("LuzTunel").AddComponent<Light>();
            light.transform.SetParent(group, false);
            light.transform.localPosition = new Vector3(cx, -HighwayDeck - 1.5f, mouthZ + inward * 12f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.8f, 0.55f);
            light.range = 18f;
            light.intensity = 2f;
            light.shadows = LightShadows.None;
        }

        /// <summary>Pretil y malla sobre los muros exteriores donde la trinchera está al aire (también en los estrechamientos).</summary>
        static void BuildExpresswayEdges(Transform root, Material concrete)
        {
            var group = new GameObject("Bordes").transform;
            group.SetParent(root, false);
            var open = ExpwyOpenStretches();
            void Edge(float x, float a, float b)
            {
                Box("Pretil", group, new Vector3(x, 0.45f, (a + b) / 2f), new Vector3(HighwayWall, 0.9f, b - a), concrete);
                if (chainLink)
                    FenceSegment(group, new Vector3(x, 0.9f, a), new Vector3(x, 0.9f, b), 1.8f, chainLink, Vector2.one * ProceduralTextures.ChainLinkTile, ironMat, 3f, 0.05f, topRail: true);
            }
            foreach (bool west in new[] { true, false })
            {
                foreach (var (a, b) in Intersect(ExpwyNarrowStretches(west, ExpwySouthPortalZ, ExpwyNorthPortalZ), open))
                    Edge(west ? ExpwyX0 + HighwayWall / 2f : ExpwyX1 - HighwayWall / 2f, a, b);
                foreach (var (a, b) in Intersect(ExpwyWideStretches(west), open))
                    Edge(west ? ExpwyWideX0 + HighwayWall / 2f : ExpwyWideX1 - HighwayWall / 2f, a, b);
            }
            // En diagonal por los estrechamientos.
            foreach (var w in ExpwyWideAll())
                foreach (var (zEdge, away, has) in new[] { (w.z0, -1f, w.taperSouth), (w.z1, 1f, w.taperNorth) })
                {
                    if (!has) continue;
                    foreach (bool west in new[] { true, false })
                    {
                        if (!(west ? w.west : w.east)) continue;
                        float xa = west ? ExpwyWideX0 + HighwayWall / 2f : ExpwyWideX1 - HighwayWall / 2f;
                        float xb = west ? ExpwyX0 + HighwayWall / 2f : ExpwyX1 - HighwayWall / 2f;
                        var a = new Vector3(xa, 0f, zEdge);
                        var b = new Vector3(xb, 0f, zEdge + away * RampTaper);
                        var d = b - a;
                        var p = Box("Pretil", group, (a + b) / 2f + Vector3.up * 0.45f, new Vector3(HighwayWall, 0.9f, d.magnitude), concrete);
                        p.transform.localRotation = Quaternion.LookRotation(d);
                        if (chainLink)
                            FenceSegment(group, a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, 1.8f, chainLink, Vector2.one * ProceduralTextures.ChainLinkTile, ironMat, 3f, 0.05f, topRail: true);
                    }
                }
        }

        /// <summary>Farolas en la mediana, pórticos con carteles de salida, grafitis, basura y nieve en los arcenes.</summary>
        static void BuildExpresswayFurniture(Transform root, System.Random rng)
        {
            var group = new GameObject("Detalle").transform;
            group.SetParent(root, false);
            float floorY = ExpwyFloorY;
            float inner0 = ExpwyX0 + HighwayWall, inner1 = ExpwyX1 - HighwayWall;
            var pole = Mat("PosteGalvanizado", new Color(0.5f, 0.52f, 0.53f));
            var lamp = Mat("LuzSodio", SodiumLight);
            var open = ExpwyOpenStretches();
            foreach (var (a, b) in open)
                for (float z = a + 12f; z < b - 6f; z += 40f)
                {
                    var p = new Vector3(ExpwyMedianX, floorY + 1f, z);
                    Primitive(PrimitiveType.Cylinder, "PosteAutopista", group, p + Vector3.up * 5.5f, new Vector3(0.25f, 5.5f, 0.25f), pole, keepCollider: false);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Box("Brazo", group, p + new Vector3(side * 1.6f, 11f, 0f), new Vector3(3.2f, 0.15f, 0.15f), pole, collider: false);
                        Box("Lampara", group, p + new Vector3(side * 3.1f, 10.85f, 0f), new Vector3(0.9f, 0.22f, 0.5f), lamp, collider: false);
                    }
                    var light = new GameObject("Luz").AddComponent<Light>();
                    light.transform.SetParent(group, false);
                    light.transform.localPosition = p + Vector3.up * 10f;
                    light.type = LightType.Point;
                    light.color = SodiumLight;
                    light.range = 22f;
                    light.intensity = 3f;
                    light.shadows = LightShadows.None;
                    light.gameObject.AddComponent<NightLight>();
                }

            // Pórticos con los carteles verdes de las salidas (nombres inventados). Cada cartel mira a su sentido.
            var steel = Mat("AceroEstructura", new Color(0.32f, 0.36f, 0.33f));
            var green = new Color(0.05f, 0.33f, 0.18f);
            var ink = new Color(0.95f, 0.95f, 0.92f);
            float Aspect(Material m) => (float)m.mainTexture.width / m.mainTexture.height;
            float southX = inner0 + HighwayCarriageway / 2f, northX = inner1 - HighwayCarriageway / 2f;
            foreach (var (gz, north, south) in new[] { (140f, SkywayName + "  EXIT 3", "KESSLER CT  EXIT 2"), (-175f, "KESSLER CT  EXIT 2", "GANTRY ST  EXIT 1") })
            {
                float gy = floorY + 6f;
                foreach (float x in new[] { inner0 + 0.6f, inner1 - 0.6f })
                    Box("PieGantry", group, new Vector3(x, floorY + 3.5f, gz), new Vector3(0.5f, 7f, 0.5f), steel, collider: false);
                Box("VigaGantry", group, new Vector3(ExpwyMedianX, gy + 0.8f, gz), new Vector3(inner1 - inner0, 0.5f, 0.6f), steel, collider: false);
                var sN = SignMat($"Letrero_Kincaid_{north.Replace(' ', '_')}_N", north, green, ink, 95 + (int)gz % 7, 0.25f);
                var sS = SignMat($"Letrero_Kincaid_{south.Replace(' ', '_')}_S", south, green, ink, 96 + (int)gz % 5, 0.25f);
                var name = SignMat("Letrero_KincaidNombre", "KINCAID EXPWY", green, ink, 97, 0.25f);
                SignQuad(group, new Vector3(northX, gy, gz - 0.35f), Vector3.back, 7.5f, Mathf.Min(1.6f, 7.5f / Aspect(sN)), sN);
                SignQuad(group, new Vector3(southX, gy, gz + 0.35f), Vector3.forward, 7.5f, Mathf.Min(1.6f, 7.5f / Aspect(sS)), sS);
                SignQuad(group, new Vector3(northX, gy - 1.3f, gz - 0.36f), Vector3.back, 4f, 4f / Aspect(name), name);
                SignQuad(group, new Vector3(southX, gy - 1.3f, gz + 0.36f), Vector3.forward, 4f, 4f / Aspect(name), name);
            }

            if (graffitiMats != null)
                for (int i = 0; i < 18; i++)
                {
                    var g = graffitiMats[rng.Next(graffitiMats.Length)];
                    if (!g) continue;
                    var (a, b) = open[rng.Next(open.Count)];
                    float z = Range(rng, a + 3f, b - 3f);
                    bool westWall = rng.Next(2) == 0;
                    if (westWall && z > ExpwyGreenSlope.z0 && z < ExpwyGreenSlope.z1) continue; // el talud no tiene muro
                    bool wide = ExpwyIsWide(westWall, z, z);
                    float x = westWall ? (wide ? ExpwyWideX0 + HighwayWall : inner0) : (wide ? ExpwyWideX1 - HighwayWall : inner1);
                    WallGraffiti(group, new Vector3(x, floorY + Range(rng, 1.6f, 3.5f), z), westWall ? Vector3.right : Vector3.left, Range(rng, 3f, 6f), g);
                }

            var paper = (name: "Papel", material: Mat("BasuraPapel", new Color(0.82f, 0.82f, 0.78f)), shape: PrimitiveType.Cube, size: new Vector3(0.22f, 0.01f, 0.3f));
            var can = (name: "Lata", material: Mat("BasuraLata", new Color(0.62f, 0.62f, 0.65f)), shape: PrimitiveType.Cylinder, size: new Vector3(0.07f, 0.06f, 0.07f));
            float[] shoulderX = { inner0 + 0.5f, ExpwyMedianX - HighwayMedianWidth / 2f - 0.4f, ExpwyMedianX + HighwayMedianWidth / 2f + 0.4f, inner1 - 0.5f };
            for (int i = 0; i < 110; i++)
            {
                float x = shoulderX[rng.Next(shoulderX.Length)] + Range(rng, -0.3f, 0.3f);
                var p = new Vector3(x, floorY, Range(rng, ExpwySouthPortalZ + 8f, ExpwyNorthPortalZ - 4f));
                if (i < 50) PlaceLitter(group, rng.Next(2) == 0 ? paper : can, p, rng);
                else if (i < 85) SnowMound(group, p, new Vector3(Range(rng, 0.4f, 0.8f), Range(rng, 0.1f, 0.3f), Range(rng, 2f, 7f)), Range(rng, -2f, 2f));
                else GarbageBag(group, p, rng);
            }
            var oil = LoadMat("Aceite");
            var dirt = LoadMat("Suciedad");
            for (int i = 0; i < 50; i++)
            {
                float x = Range(rng, inner0 + 1f, inner1 - 1f);
                if (Mathf.Abs(x - ExpwyMedianX) < 1f) continue;
                Decal(group, new Vector3(x, floorY + 0.003f + (i % 20) * 0.0002f, Range(rng, ExpwySouthPortalZ + 8f, ExpwyNorthPortalZ)), Range(rng, 0f, 360f),
                    Vector2.one * Range(rng, 0.8f, 2.2f), i % 2 == 0 ? oil : dirt);
            }
        }

        /// <summary>
        /// Coches decorativos en los dos carriles rápidos de cada sentido (el derecho es del tráfico de la ciudad): con
        /// colisión y frenando si tienen algo delante, porque aquí sí puede entrar el jugador.
        /// </summary>
        static void BuildExpresswayTraffic()
        {
            var root = new GameObject("Trafico_AutopistaEste").transform;
            var rng = new System.Random(2031);
            float y = ExpwyFloorY;
            float routeNorth = ExpwyNorthEndZ - 6f, routeSouth = ExpwySouthEndZ + 6f;
            var styles = new[] { CarStyle.Sedan, CarStyle.Sedan, CarStyle.Coupe, CarStyle.Suv, CarStyle.Suv, CarStyle.Van, CarStyle.Pickup };
            for (int lane = 0; lane < 2; lane++)
            {
                float speed = 25f - lane * 3f;
                foreach (var (north, from, to, tag) in new[] { (true, routeSouth, routeNorth, "N"), (false, routeNorth, routeSouth, "S") })
                {
                    float x = ExpwyLaneX(north, lane);
                    float length = Mathf.Abs(to - from);
                    int cars = 4 + rng.Next(2);
                    for (int i = 0; i < cars; i++)
                    {
                        var style = styles[rng.Next(styles.Length)];
                        var spec = Spec(style);
                        var car = CarModel(root, $"Coche_{tag}{lane}_{i}", Vector3.zero, 0f, style, carBodyPaints[rng.Next(carBodyPaints.Length)], rng,
                            weathered: true, lightsOn: true, collider: false);
                        var box = car.gameObject.AddComponent<BoxCollider>();
                        box.center = new Vector3(0f, spec.Roof / 2f + 0.1f, 0f);
                        box.size = new Vector3(spec.Width, spec.Roof - 0.2f, spec.Length);
                        var body = car.gameObject.AddComponent<Rigidbody>();
                        body.isKinematic = true;
                        SetLayerRecursively(car.gameObject, GameLayers.Vehicle);
                        float start = (i + (float)rng.NextDouble() * 0.6f) * length / cars;
                        var hc = car.gameObject.AddComponent<HighwayCar>();
                        hc.Configure(new Vector3(x, y, from), new Vector3(x, y, to), speed + Range(rng, -1.5f, 1.5f), start);
                        hc.SetYields(spec.Length);
                    }
                }
            }
        }

        // ---------- Red del tráfico (la llama BuildCityTraffic) ----------

        /// <summary>
        /// Nodos donde las rampas tocan las calles que cruzan: uno por lado y calle, en el eje del carril (en el bulevar,
        /// la calzada sur, que va hacia el este). Devuelve los nodos por (calle, oeste).
        /// </summary>
        static Dictionary<(string, bool), int> AddExpresswayStations(List<TrafficStreet> streets, System.Func<Vector3, float, int> nodeAt)
        {
            var result = new Dictionary<(string, bool), int>();
            foreach (var (street, _, _, laneZ) in ExpwyRamps)
                foreach (bool west in new[] { true, false })
                {
                    if (result.ContainsKey((street, west))) continue;
                    float x = west ? RampWestX : RampEastX;
                    TrafficStreet s = null;
                    foreach (var c in streets)
                        if (c.AlongX && c.Rect.xMin < x && c.Rect.xMax > x && c.Rect.yMin <= laneZ && c.Rect.yMax >= laneZ) { s = c; break; }
                    if (s == null) { Debug.LogWarning($"[GTAChiraq] Autopista: no encuentro la calle {street} en x = {x}."); continue; }
                    int n = nodeAt(s.Point(x), s.Half + 0.3f);
                    s.Stations.Add((x, n, true));
                    result[(street, west)] = n;
                }
            return result;
        }

        /// <summary>Carril derecho de cada sentido de punta a punta (salidas del mundo en los túneles) y las diez rampas.</summary>
        static void AddExpresswayLinks(List<TrafficLinkData> links, System.Func<Vector3, float, int> nodeAt, List<bool> exits, Dictionary<(string, bool), int> terminals)
        {
            float y = ExpwyFloorY + TrafficY;
            foreach (bool north in new[] { true, false })
            {
                float x = ExpwyLaneX(north, 2);
                float dirZ = north ? 1f : -1f;
                var points = new SortedDictionary<float, int>();
                int Main(float z)
                {
                    if (!points.TryGetValue(z, out int n)) points[z] = n = nodeAt(new Vector3(x, y, z), 0f);
                    return n;
                }
                int startExit = Main(north ? ExpwySouthEndZ + 4f : ExpwyNorthEndZ - 5f);
                int endExit = Main(north ? ExpwyNorthEndZ - 5f : ExpwySouthEndZ + 4f);
                exits[startExit] = true;
                exits[endExit] = true;

                bool west = !north; // la calzada hacia el sur está al oeste
                float rampX = west ? RampWestX : RampEastX;
                foreach (var (street, zTop, dir, _) in ExpwyRamps)
                {
                    if (!terminals.TryGetValue((street, west), out int terminal)) continue;
                    float slopeEnd = zTop + dir * RampRun, join = zTop + dir * (RampRun + RampFlat);
                    int mainNode = Main(join);
                    var up = new[] { new Vector3(rampX, y, slopeEnd), new Vector3(rampX, TrafficY, zTop) };
                    if (ExpwyRampIsOff(dir, west))
                        links.Add(new TrafficLinkData { From = mainNode, To = terminal, Via = up, SpeedLimit = RampSpeed, Gate = TrafficGate.Stop });
                    else
                        links.Add(new TrafficLinkData { From = terminal, To = mainNode, Via = new[] { up[1], up[0] }, SpeedLimit = RampSpeed, Gate = TrafficGate.Free });
                }

                var ordered = new List<int>(points.Values);
                if (!north) ordered.Reverse();
                for (int i = 1; i < ordered.Count; i++)
                    links.Add(new TrafficLinkData { From = ordered[i - 1], To = ordered[i], Via = new Vector3[0], SpeedLimit = ExpwySpeed, Gate = TrafficGate.Free });
            }
        }
    }
}
