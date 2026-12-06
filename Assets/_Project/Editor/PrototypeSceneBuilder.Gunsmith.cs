using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// El armero (2026-12-06, épica «Personalizar las armas de fuego»; decidido en el issue «El armero: dónde está y cómo
    /// es»): una casa de ladrillo en el oeste lejano (territorio de Crestline), en la parcela de la calle D entre la cancha
    /// y la esquina con la calle x = −110, con una escalera exterior que baja por el lado este a un sótano con el banco
    /// del armero. Abre de 14:00 a 4:00 (<see cref="ShopHours"/>; cerrado, la puerta de abajo tiene candado). El armero
    /// es un dependiente fijo (<see cref="ShopInterior"/> con <c>defends</c>) que saca la escopeta si le amenazas
    /// (<c>NpcBrain.Gunsmith.cs</c>). F en el banco abre el panel (<see cref="GunsmithBench"/>). Lleva su icono del mapa,
    /// un sitio para un mayor de Crestline en la puerta y <see cref="IndoorVolume"/>. Todo en coordenadas del mundo.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // Parcela (antes el solar D_Norte_Solar): x −148…−134, de la acera de D (z 139) al callejón (z 156.5).
        static readonly Rect GunsmithLot = Rect.MinMaxRect(-148f, 139f, -134f, 156.5f);
        // Casa encima del sótano y hueco de la escalera al este de la casa (se recorta del "Suelo" y del césped).
        static readonly Rect GunsmithHouse = Rect.MinMaxRect(-147f, 142f, -139f, 151.5f);
        static readonly Rect GunsmithStairwell = Rect.MinMaxRect(-138.6f, 142f, -136f, 151.5f);
        static readonly Rect GunsmithRoom = Rect.MinMaxRect(-147.5f, 142f, -138.8f, 151.5f);
        const float GunsmithFloor = -3.2f, GunsmithCeiling = -0.2f;
        // Puerta del sótano en la pared que comparten la sala y el hueco (x = −138.7), sobre el rellano: 1.8 × 2.4 m.
        const float GunsmithDoorZ0 = 148.8f, GunsmithDoorZ1 = 150.6f, GunsmithDoorH = 2.4f;

        static void BuildGunsmith(Transform parent)
        {
            var root = new GameObject("Armero_Sotano").transform;
            root.SetParent(parent, false);
            var concrete = concreteMat ? concreteMat : Mat("Hormigon", new Color(0.6f, 0.59f, 0.56f));
            var paint = Mat("ParedTaller", new Color(0.33f, 0.35f, 0.31f));
            var floorMat = Mat("SueloTaller", new Color(0.27f, 0.27f, 0.26f));
            var wood = Mat("MaderaBanco", new Color(0.36f, 0.24f, 0.14f));
            var peg = Mat("TableroHerramientas", new Color(0.55f, 0.42f, 0.27f));
            var black = Mat("PlasticoNegro", new Color(0.03f, 0.03f, 0.035f));
            var steel = Mat("AceroTaller", new Color(0.45f, 0.46f, 0.48f));
            var bulb = EmissiveMat("BombillaTaller", new Color(1f, 0.85f, 0.6f), 2.5f);
            var rail = ironMat ? ironMat : black;

            GunsmithHouseShell(root);

            // --- Escalera: baja hacia el norte desde el césped hasta el rellano ---
            var s = GunsmithStairwell;
            float cx = s.center.x, w = s.width;
            var top = new Vector3(cx, LawnTop, s.yMin);
            float rise = LawnTop - GunsmithFloor;
            var bottom = new Vector3(cx, GunsmithFloor, s.yMin + rise * StairRunPerRise);
            var along = (bottom - top).normalized;
            var normal = Vector3.Cross(along, Vector3.Cross(Vector3.up, along)).normalized;
            if (normal.y < 0f) normal = -normal;
            float length = Vector3.Distance(top, bottom);
            ColliderBox(root, "RampaEscalera", (top + bottom) / 2f - normal * 0.15f - Vector3.up * 0.1f, new Vector3(w, 0.3f, length + 0.1f))
                .transform.localRotation = Quaternion.LookRotation(along, normal);
            int steps = Mathf.RoundToInt(rise / 0.2f);
            float stepRise = rise / steps, stepRun = stepRise * StairRunPerRise;
            for (int k = 0; k < steps; k++)
            {
                float y = LawnTop - (k + 1) * stepRise;
                Box("Peldano", root, new Vector3(cx, (y + GunsmithFloor - 0.1f) / 2f + stepRise / 2f, top.z + k * stepRun + stepRun / 2f),
                    new Vector3(w, y - GunsmithFloor + 0.1f + stepRise - 0.02f, stepRun), concrete, collider: false);
            }
            Box("Rellano", root, new Vector3(cx, GunsmithFloor - 0.1f, (bottom.z + s.yMax) / 2f), new Vector3(w, 0.2f, s.yMax - bottom.z), concrete);
            float h = GunsmithCeiling - GunsmithFloor;
            float wallH = LawnTop + 0.05f - GunsmithFloor, wallY = GunsmithFloor + wallH / 2f;
            Box("ParedHueco_E", root, new Vector3(s.xMax + 0.1f, wallY, s.center.y), new Vector3(0.2f, wallH, s.height + 0.4f), concrete);
            Box("ParedHueco_N", root, new Vector3(cx, wallY, s.yMax + 0.1f), new Vector3(w + 0.4f, wallH, 0.2f), concrete);
            Box("ParedHueco_S", root, new Vector3(cx, GunsmithFloor + (h + 0.2f) / 2f, s.yMin - 0.1f), new Vector3(w + 0.4f, h + 0.2f, 0.2f), concrete);
            // Pasamanos en la pared este, sobre el borde de los escalones, con un poste arriba y otro abajo.
            var handTop = top + new Vector3(s.xMax - cx - 0.08f, 0.95f, 0.3f);
            var handBottom = bottom + new Vector3(s.xMax - cx - 0.08f, 0.95f, 0f);
            Strut("Pasamanos", root, handTop, handBottom, 0.04f, rail, cylinder: true);
            Strut("PostePasamanos", root, new Vector3(handTop.x, LawnTop - stepRise, handTop.z), handTop, 0.05f, rail, cylinder: true);
            Strut("PostePasamanos", root, new Vector3(handBottom.x, GunsmithFloor, handBottom.z), handBottom, 0.05f, rail, cylinder: true);

            // Barandilla arriba, alrededor del hueco menos por el sur (por donde se baja).
            foreach (var (a, b) in new[]
                     {
                         (new Vector3(s.xMin - 0.1f, LawnTop, s.yMin), new Vector3(s.xMin - 0.1f, LawnTop, s.yMax + 0.1f)),
                         (new Vector3(s.xMax + 0.1f, LawnTop, s.yMin), new Vector3(s.xMax + 0.1f, LawnTop, s.yMax + 0.1f)),
                         (new Vector3(s.xMin - 0.1f, LawnTop, s.yMax + 0.1f), new Vector3(s.xMax + 0.1f, LawnTop, s.yMax + 0.1f)),
                     })
            {
                Strut("BarandillaHueco", root, a + Vector3.up * 1.05f, b + Vector3.up * 1.05f, 0.05f, rail, cylinder: true);
                Strut("BarandillaHueco", root, a + Vector3.up * 0.55f, b + Vector3.up * 0.55f, 0.03f, rail, cylinder: true);
                ColliderBox(root, "LimiteHueco", (a + b) / 2f + Vector3.up * 0.6f, new Vector3(Mathf.Abs(b.x - a.x) + 0.1f, 1.2f, Mathf.Abs(b.z - a.z) + 0.1f));
                int posts = Mathf.CeilToInt(Vector3.Distance(a, b) / 1.5f);
                for (int i = 0; i <= posts; i++)
                    Primitive(PrimitiveType.Cylinder, "PosteBarandilla", root, Vector3.Lerp(a, b, (float)i / posts) + Vector3.up * 0.53f,
                        new Vector3(0.05f, 0.53f, 0.05f), rail, keepCollider: false);
            }
            PointLight(root, new Vector3(cx, LawnTop - 1.2f, bottom.z + 1.5f), new Color(1f, 0.75f, 0.45f), 5f, 1.4f);

            // --- Sala: suelo, techo y paredes; la este es la del hueco, con la puerta ---
            var r = GunsmithRoom;
            float yWall = GunsmithFloor + h / 2f;
            Box("SueloTaller", root, new Vector3(r.center.x, GunsmithFloor - 0.1f, r.center.y), new Vector3(r.width, 0.2f, r.height), floorMat);
            Box("Techo", root, new Vector3(r.center.x, GunsmithCeiling - 0.03f, r.center.y), new Vector3(r.width, 0.06f, r.height), concrete, collider: false);
            Box("Pared_O", root, new Vector3(r.xMin - 0.1f, yWall, r.center.y), new Vector3(0.2f, h, r.height + 0.4f), paint);
            Box("Pared_N", root, new Vector3(r.center.x, yWall, r.yMax + 0.1f), new Vector3(r.width + 0.4f, h, 0.2f), paint);
            Box("Pared_S", root, new Vector3(r.center.x, yWall, r.yMin - 0.1f), new Vector3(r.width + 0.4f, h, 0.2f), paint);
            float wx = r.xMax + 0.1f;
            Box("Pared_E", root, new Vector3(wx, yWall, (r.yMin + GunsmithDoorZ0) / 2f), new Vector3(0.2f, h, GunsmithDoorZ0 - r.yMin), paint);
            Box("Pared_E", root, new Vector3(wx, yWall, (GunsmithDoorZ1 + r.yMax) / 2f), new Vector3(0.2f, h, r.yMax - GunsmithDoorZ1), paint);
            Box("Dintel", root, new Vector3(wx, (GunsmithFloor + GunsmithDoorH + GunsmithCeiling) / 2f, (GunsmithDoorZ0 + GunsmithDoorZ1) / 2f),
                new Vector3(0.2f, GunsmithCeiling - GunsmithFloor - GunsmithDoorH, GunsmithDoorZ1 - GunsmithDoorZ0), paint);

            // Puerta de chapa con bisagras al norte (la pared más cercana) que abre hacia dentro. Abierta de 14:00 a 4:00;
            // cerrada, con candado por fuera (la pone ShopHours, como la persiana de una tienda).
            var doorMetal = Mat("PuertaMetal", new Color(0.3f, 0.31f, 0.32f));
            var doorBase = new Vector3(wx, GunsmithFloor, (GunsmithDoorZ0 + GunsmithDoorZ1) / 2f);
            var frame = Node(root, "Puerta", doorBase, -90f); // local +Z hacia la sala (−X del mundo), local +X hacia el norte
            float leafW = GunsmithDoorZ1 - GunsmithDoorZ0 - 0.06f, leafH = GunsmithDoorH - 0.04f;
            var closed = HingedLeaf(frame, Vector3.zero, leafW, leafH, 0.05f, doorMetal, 1f, obstacle: true, out var closedLeaf);
            closed.name = "PuertaCerrada";
            Box("Pasador", closedLeaf, new Vector3(-leafW / 2f + 0.15f, 1.1f, -0.05f), new Vector3(0.2f, 0.05f, 0.04f), steel, collider: false);
            Box("Candado", closedLeaf, new Vector3(-leafW / 2f + 0.15f, 1.0f, -0.07f), new Vector3(0.07f, 0.09f, 0.03f), Mat("Laton", new Color(0.7f, 0.55f, 0.2f)), collider: false);
            var open = HingedLeaf(frame, Vector3.zero, leafW, leafH, 0.05f, doorMetal, 1f, obstacle: false, out _);
            open.name = "PuertaAbierta";
            open.localRotation = Quaternion.Euler(0f, InwardSwing(1f, 95f), 0f);

            var hours = root.gameObject.AddComponent<ShopHours>();
            hours.Configure(false, open.gameObject, closed.gameObject);
            hours.SetHours(GunsmithMath.OpensAt, GunsmithMath.ClosesAt);

            // Luces: dos bombillas colgadas a 1 m del techo y un flexo en el banco.
            foreach (float z in new[] { 144.8f, 149f })
            {
                var at = new Vector3(-143.2f, GunsmithCeiling - 1f, z);
                Strut("Cable", root, at, new Vector3(at.x, GunsmithCeiling, at.z), 0.01f, black);
                Primitive(PrimitiveType.Sphere, "Bombilla", root, at, Vector3.one * 0.12f, bulb, keepCollider: false);
                PointLight(root, at, new Color(1f, 0.82f, 0.6f), 7f, 1.6f);
            }

            // --- Mostrador, armero y banco ---
            // Mostrador N–S: el cliente a su este, el armero al oeste; por el norte queda paso (2.6 m) para salir de detrás.
            Box("Mostrador", root, new Vector3(-144.5f, GunsmithFloor + 0.5f, 145.75f), new Vector3(0.7f, 1f, 4.5f), wood);
            Box("Encimera", root, new Vector3(-144.5f, GunsmithFloor + 1.02f, 145.75f), new Vector3(0.85f, 0.05f, 4.6f), steel, collider: false);
            Box("Alfombrilla", root, new Vector3(-144.5f, GunsmithFloor + 1.05f, 145.6f), new Vector3(0.5f, 0.01f, 0.8f), Mat("GomaVerde", new Color(0.1f, 0.25f, 0.15f)), collider: false);
            var post = Node(root, "PuestoArmero", new Vector3(-146f, GunsmithFloor, 145.75f), 90f); // mira al este, a la puerta
            var interior = root.gameObject.AddComponent<ShopInterior>();
            interior.Configure(hours, new Vector3(r.center.x, GunsmithFloor + h / 2f, r.center.y), new Vector3(r.width, h, r.height), post, defends: true);
            var benchGo = new GameObject("BancoArmero");
            benchGo.transform.SetParent(root, false);
            benchGo.transform.localPosition = new Vector3(-143.4f, GunsmithFloor + 0.2f, 145.75f);
            benchGo.AddComponent<GunsmithBench>().Configure(GunsmithMode.Gunsmith, hours, interior);

            // Banco de trabajo contra la pared norte, detrás del mostrador: tornillo, herramientas, flexo, un arma abierta.
            Box("BancoTrabajo", root, new Vector3(-145.3f, GunsmithFloor + 0.45f, 151.05f), new Vector3(4f, 0.9f, 0.8f), wood);
            Box("Tornillo", root, new Vector3(-146.5f, GunsmithFloor + 1.0f, 150.9f), new Vector3(0.18f, 0.18f, 0.3f), steel, collider: false);
            Box("Corredera", root, new Vector3(-145f, GunsmithFloor + 0.93f, 150.9f), new Vector3(0.05f, 0.05f, 0.2f), black, collider: false);
            Box("Cargador", root, new Vector3(-144.8f, GunsmithFloor + 0.93f, 150.85f), new Vector3(0.04f, 0.03f, 0.14f), black, collider: false);
            Strut("Flexo", root, new Vector3(-144f, GunsmithFloor + 0.9f, 151.3f), new Vector3(-144.2f, GunsmithFloor + 1.5f, 151f), 0.02f, black);
            Box("Pantalla", root, new Vector3(-144.2f, GunsmithFloor + 1.48f, 150.9f), new Vector3(0.16f, 0.08f, 0.16f), bulb, collider: false);
            // Tablero de herramientas y armas colgadas en la pared oeste, detrás del armero.
            Box("Tablero", root, new Vector3(r.xMin + 0.03f, GunsmithFloor + 1.7f, 145.75f), new Vector3(0.04f, 1.4f, 4.4f), peg, collider: false);
            for (int i = 0; i < 5; i++)
            {
                float z = 144f + i * 0.9f;
                Box("ArmaColgada", root, new Vector3(r.xMin + 0.08f, GunsmithFloor + 1.9f - (i % 2) * 0.5f, z), new Vector3(0.05f, 0.12f, 0.55f - (i % 3) * 0.1f), black, collider: false);
                Box("Herramienta", root, new Vector3(r.xMin + 0.07f, GunsmithFloor + 1.2f, z + 0.3f), new Vector3(0.03f, 0.25f, 0.04f), steel, collider: false);
            }
            // Estantería baja con cajas de munición y trapos en la pared sur, del lado del cliente.
            Box("Estanteria", root, new Vector3(-141.5f, GunsmithFloor + 0.6f, r.yMin + 0.3f), new Vector3(3f, 1.2f, 0.5f), steel);
            for (int i = 0; i < 6; i++)
                Box("CajaMunicion", root, new Vector3(-142.7f + i * 0.45f, GunsmithFloor + 1.28f, r.yMin + 0.3f), new Vector3(0.3f, 0.16f, 0.22f),
                    Mat(i % 2 == 0 ? "CajaVerde" : "CajaMarron", i % 2 == 0 ? new Color(0.2f, 0.3f, 0.18f) : new Color(0.4f, 0.28f, 0.16f)), collider: false);
            Box("Taburete", root, new Vector3(-146.6f, GunsmithFloor + 0.35f, 148.6f), new Vector3(0.4f, 0.7f, 0.4f), black);
            Box("Radio", root, new Vector3(-147.2f, GunsmithFloor + 1.0f, 151.2f), new Vector3(0.35f, 0.2f, 0.15f), black, collider: false);

            var indoor = Node(root, "Interior", Vector3.zero);
            indoor.gameObject.AddComponent<IndoorVolume>().Configure(new Vector3(r.center.x, GunsmithFloor + h / 2f, r.center.y), new Vector3(r.width, h, r.height));

            // En el mapa, y un mayor de Crestline en la puerta, arriba (dentro no: cerrado, el sitio quedaría tras el candado).
            var blip = Node(root, "Armero", new Vector3(cx, 0f, s.yMin));
            blip.gameObject.AddComponent<MapBlip>().Configure(MapIcon.Gunsmith, "Armero");
            Spot(root, "PuertaArmero", new Vector3(-135f, LawnTop, 141.5f), 180f, NpcActivity.Hangout, 2, 1.2f,
                civilians: false, gang: true, habitual: true, faction: Faction.Crestline);
        }

        /// <summary>
        /// La casa de ladrillo de dos plantas encima del sótano (sin interior), con la entrada por la esquina oeste, el
        /// patio trasero vallado y los cubos en el callejón. Se registra para el plano.
        /// </summary>
        static void GunsmithHouseShell(Transform root)
        {
            var frame = Node(root, "Fila_Armero", new Vector3(GunsmithLot.center.x, 0f, GunsmithLot.yMin));
            var house = Node(frame, "CasaArmero", Vector3.zero);
            float cx = GunsmithHouse.center.x - GunsmithLot.center.x, w = GunsmithHouse.width;
            float sb = GunsmithHouse.yMin - GunsmithLot.yMin, hd = GunsmithHouse.height, depth = GunsmithLot.height;
            float lotX0 = GunsmithLot.xMin - GunsmithLot.center.x, lotX1 = GunsmithLot.xMax - GunsmithLot.center.x;
            float h = 2 * ProceduralTextures.FacadeFloor;
            var facade = houseFacades[1 % houseFacades.Length];
            TexturedBox("Muros", house, new Vector3(cx, h / 2f, sb + hd / 2f), new Vector3(w, h, hd), facade,
                new Vector2(ProceduralTextures.FacadeBay, ProceduralTextures.FacadeFloor), sidesOnly: true);
            float roofRise = w * 0.42f;
            GableRoof(house, new Vector3(cx, h, sb + hd / 2f), w, hd, roofRise, 0.45f, shingles, facade);

            const float landing = 0.45f;
            float doorX = FacadeBayCenter(cx, w, cx - w / 2f, 0.9f);
            Box("Rellano", house, new Vector3(doorX, landing / 2f + 0.05f, sb - 0.55f), new Vector3(1.8f, landing, 1.1f), concreteMat);
            int steps = Mathf.RoundToInt(landing / 0.15f) - 1;
            for (int k = 1; k <= steps; k++)
                Box("Escalon", house, new Vector3(doorX, (landing - 0.15f * k) / 2f + 0.05f, sb - 1.1f - 0.3f * (k - 0.5f)), new Vector3(1.4f, landing - 0.15f * k, 0.3f), concreteMat);
            FacadeDoor(house, doorX, landing, sb, -1f, BayWidth(w), 1.05f, 2.15f, doorMat, stoneTrim, 2.9f);
            float stairsEnd = sb - 1.1f - 0.3f * steps;
            if (stairsEnd > 0.3f)
                TexturedBox("Camino", house, new Vector3(doorX, 0.06f, stairsEnd / 2f), new Vector3(1.2f, 0.12f, stairsEnd), sidewalkMat, Vector2.one * ProceduralTextures.SidewalkTile, collider: false);
            // Camino de losas de la acera a la escalera del sótano.
            float stairX = GunsmithStairwell.center.x - GunsmithLot.center.x;
            TexturedBox("CaminoSotano", house, new Vector3(stairX, 0.06f, sb / 2f), new Vector3(1.4f, 0.12f, sb), sidewalkMat, Vector2.one * ProceduralTextures.SidewalkTile, collider: false);

            // Patio trasero: valla hacia el callejón con su puerta, valla al oeste y cubos.
            float fenceZ = depth - 0.25f;
            WoodFenceLine(house, new Vector3(lotX0, LawnTop, fenceZ), new Vector3(2f, LawnTop, fenceZ));
            WoodFenceLine(house, new Vector3(3f, LawnTop, fenceZ), new Vector3(lotX1, LawnTop, fenceZ));
            WoodFenceLine(house, new Vector3(lotX0, LawnTop, sb + hd + 0.3f), new Vector3(lotX0, LawnTop, fenceZ));
            TrashCart(house, new Vector3(0.5f, AlleyTop, depth + 0.5f), 180f, binColors[0], false);
            TrashCart(house, new Vector3(-0.3f, AlleyTop, depth + 0.5f), 175f, binColors[1 % binColors.Length], false);

            RecordFootprint(frame, "casa", cx - w / 2f, sb, cx + w / 2f, sb + hd, h + roofRise);
        }
    }
}
