using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap plantación (2026-12-07) sobre la planta común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>): dos naves de
    /// cultivo con LED morado (2+3, plantas grandes en macetas en el suelo; 5+6, plantas jóvenes en bancadas), secado con
    /// el jefe recortando (1) y el cuarto de los que cuidan (4). Las plantas son decorado: lo que se coge está en el
    /// secado. Ningún mueble de aquí sale en otro tipo de piso.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const float GrowRowWidth = 0.9f;      // entre filas quedan 1.9 m o más: pasa el agente de la malla
        const float GrowPanelY = 2.4f;        // paneles colgados sobre las filas, nunca sobre los pasos
        static readonly Color GrowLed = new(0.8f, 0.42f, 1f);

        static FlatLayout GrowFlatLayout(TrapMats m) => new()
        {
            Joined = new[] { 2, 5 },
            Passes = new[] { (1, 3f), (4, 6f) },
            Wall = Mat("ParedPlantacion", new Color(0.66f, 0.68f, 0.62f)),
            Floor = m.Floor,
            WindowCover = Mat("PapelPlata", new Color(0.78f, 0.8f, 0.82f)),
        };

        sealed class GrowMats
        {
            public Material Leaf, YoungLeaf, Bud, Dried, DriedBud, Pot, Soil, Tray, Bench, Panel, Mylar, Tape, Duct, Filter, Barrel, Hose,
                Rope, Jar, Scale, Digits, Sack, Label, Pallet, Quilt, Armchair, Boot;
            public Mesh Big, Young, Hanging;
        }

        static GrowMats PrepareGrowMats() => new()
        {
            Leaf = LeafMat("HojaPlantacion", new Color(0.34f, 0.5f, 0.24f)),
            YoungLeaf = LeafMat("HojaJoven", new Color(0.46f, 0.66f, 0.3f)),
            Bud = LeafMat("CogolloPlantacion", new Color(0.66f, 0.68f, 0.46f)),
            Dried = LeafMat("HojaSeca", new Color(0.38f, 0.42f, 0.2f)),
            DriedBud = LeafMat("CogolloSeco", new Color(0.52f, 0.5f, 0.26f)),
            Pot = Mat("MacetaTela", new Color(0.13f, 0.13f, 0.14f)),
            Soil = Mat("TierraMaceta", new Color(0.2f, 0.14f, 0.1f)),
            Tray = Mat("BandejaRiego", new Color(0.3f, 0.31f, 0.33f)),
            Bench = Mat("BancadaCultivo", new Color(0.72f, 0.73f, 0.75f)),
            Panel = Mat("CarcasaLed", new Color(0.82f, 0.82f, 0.84f)),
            Mylar = Mat("PlasticoReflectante", new Color(0.84f, 0.86f, 0.9f)),
            Tape = Mat("CintaAmericana", new Color(0.42f, 0.43f, 0.45f)),
            Duct = Mat("TuboAluminio", new Color(0.7f, 0.72f, 0.74f)),
            Filter = Mat("FiltroCarbon", new Color(0.24f, 0.25f, 0.27f)),
            Barrel = Mat("BidonAgua", new Color(0.12f, 0.27f, 0.5f)),
            Hose = Mat("MangueraRiego", new Color(0.14f, 0.36f, 0.2f)),
            Rope = Mat("CuerdaSecado", new Color(0.75f, 0.7f, 0.58f)),
            Jar = Mat("TarroHierba", new Color(0.4f, 0.5f, 0.34f)),
            Scale = Mat("BasculaAcero", new Color(0.62f, 0.64f, 0.66f)),
            Digits = GlowMat("DigitosBascula", new Color(0.7f, 0.16f, 0.1f)),
            Sack = Mat("SacoAbono", new Color(0.74f, 0.72f, 0.64f)),
            Label = TexturedMat("EtiquetaAbono", ProceduralTextures.Placard("EtiquetaAbono", new[] { "POTTING", "SOIL", "50 LB" }, new Color(0.2f, 0.42f, 0.2f), new Color(0.92f, 0.9f, 0.8f), 941)),
            Pallet = Mat("PaletCama", new Color(0.56f, 0.43f, 0.28f)),
            Quilt = Mat("EdredonCuidador", new Color(0.36f, 0.16f, 0.16f)),
            Armchair = Mat("SillonReclinable", new Color(0.34f, 0.36f, 0.24f)),
            Boot = Mat("BotaGoma", new Color(0.2f, 0.26f, 0.14f)),
            Big = GrowPlantMesh("PlantaGrande", 1.1f, 0.44f, 7, true, 943),
            Young = GrowPlantMesh("PlantaJoven", 0.55f, 0.3f, 4, false, 947),
            Hanging = GrowPlantMesh("PlantaColgada", 0.75f, 0.2f, 5, true, 953),
        };

        /// <summary>Hoja de una sola cara que se ve por los dos lados.</summary>
        static Material LeafMat(string name, Color color)
        {
            var material = Mat(name, color);
            material.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void FurnishGrowFlat(FlatBuild f)
        {
            var g = PrepareGrowMats();
            GrowHallway(f, g);
            GrowHallWest(f, g);
            GrowHallEast(f, g);
            GrowDryingRoom(f, g);
            GrowCarersRoom(f, g);

            // Por orden: los tres primeros son los que quedan con el piso rehaciéndose (sin jefe).
            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.WorkPost(OccupantRole.Grower, -6.2f, 11.6f, 270f, NpcActivity.Warm, (-9.1f, 12f, 270f), (-9.1f, 16.6f, 90f), (-6.2f, 16.6f, 90f));
            f.WorkPost(OccupantRole.Grower, 6f, 12f, 180f, NpcActivity.Warm, (7.8f, 14.8f, 0f), (5.2f, 17.8f, 0f));
            f.Post(OccupantRole.Boss, -9.9f, 6.3f, 90f, NpcActivity.Warm);
            f.Post(OccupantRole.Sleeper, 4.6f, 2.95f, 0f, NpcActivity.Sit);
        }

        // ---------- Pasillo ----------

        /// <summary>Fluorescentes, el enganche de la luz con sus cables y macetas vacías apiladas.</summary>
        static void GrowHallway(FlatBuild f, GrowMats g)
        {
            FlatHallLights(f, FlatLamp.Tube, new Color(0.86f, 0.93f, 1f));
            var m = f.M;
            const float wall = FlatHallHalf;
            Box("CuadroLuz", f.Content, f.P(wall - 0.06f, 1.5f, 14f), new Vector3(0.12f, 0.8f, 0.6f), m.Steel, collider: false);
            for (int i = 0; i < 5; i++)
            {
                float z = 13.8f + i * 0.1f;
                Strut("CableEnganche", f.Content, f.P(wall - 0.04f, 1.9f, z), f.P(wall - 0.04f, 2.75f, z + Range(f.Rng, -0.15f, 0.15f)), 0.025f, i % 2 == 0 ? m.Black : g.Hose);
            }
            Box("Canaleta", f.Content, f.P(wall - 0.04f, 2.78f, 14f), new Vector3(0.08f, 0.06f, 8f), m.Black, collider: false);
            foreach (var (x, z, count) in new[] { (-1.45f, 13.7f, 5), (-1.45f, 14.2f, 3) })
            {
                for (int i = 0; i < count; i++)
                    Primitive(PrimitiveType.Cylinder, "MacetaVacia", f.Content, f.P(x, 0.16f + i * 0.14f, z), new Vector3(0.42f - i % 2 * 0.03f, 0.16f, 0.42f - i % 2 * 0.03f), g.Pot, keepCollider: false);
                ColliderBox(f.Content, "MacetasVaciasCollider", f.P(x, 0.45f, z), new Vector3(0.42f, 0.9f, 0.42f));
            }
        }

        // ---------- Naves ----------

        /// <summary>Nave 2+3 (x −11…−1.9, z 8.1…20): plantas grandes en el suelo, en tres filas a lo largo con un paso en medio.</summary>
        static void GrowHallWest(FlatBuild f, GrowMats g)
        {
            foreach (float z in new[] { 11.6f, 16.5f })
            {
                foreach (float x in new[] { -10.5f, -7.65f, -4.8f }) GrowRow(f, g, x, z, 3f, true, false);
                GrowMainPanel(f, g, -7.65f, z, 2.6f, true);
                GrowSmallPanel(f, g, -10.5f, z, 2.6f, true);
                GrowSmallPanel(f, g, -4.8f, z, 2.6f, true);
            }
            GrowDuct(f, g, new Vector3(-6.2f, 2.72f, 9.6f), new Vector3(-6.2f, 2.72f, 20f));
            GrowWallFan(f, g, new Vector3(-11f, 2.1f, 14.05f), Vector3.right);

            // Riego: bidón contra la pared del pasillo, entre los dos vanos, y la manguera hasta las filas.
            Primitive(PrimitiveType.Cylinder, "Bidon", f.Content, f.P(-2.3f, 0.45f, 14f), new Vector3(0.6f, 0.45f, 0.6f), g.Barrel, keepCollider: false);
            ColliderBox(f.Content, "BidonCollider", f.P(-2.3f, 0.45f, 14f), new Vector3(0.55f, 0.9f, 0.55f));
            foreach (float y in new[] { 0.3f, 0.6f })
                Primitive(PrimitiveType.Cylinder, "AroBidon", f.Content, f.P(-2.3f, y, 14f), new Vector3(0.63f, 0.015f, 0.63f), g.Barrel, keepCollider: false);
            GrowHose(f, g, (-2.6f, 14f), (-4.2f, 14.2f), (-7.6f, 13.9f), (-10.4f, 14.1f));

            GrowMylar(f, g, 8.1f, 20f, -11f, true, Vector3.right);
            foreach (var (a, b) in new[] { (8.1f, 10.05f), (11.95f, 16.05f), (17.95f, 20f) }) GrowMylar(f, g, a, b, -1.9f, true, Vector3.left);
            foreach (var (a, b) in new[] { (-11f, -5.85f), (-3.95f, -1.9f) }) GrowMylar(f, g, a, b, 8.075f, false, Vector3.forward);
            foreach (var (a, b) in new[] { (-11f, -9.45f), (-7.75f, -5.15f), (-3.45f, -1.9f) }) GrowMylar(f, g, a, b, 20f, false, Vector3.back);
        }

        /// <summary>Nave 5+6 (x 1.9…11, z 8.1…20): plantas jóvenes en bancadas, en filas a lo ancho y otra bajo las ventanas.</summary>
        static void GrowHallEast(FlatBuild f, GrowMats g)
        {
            float[] rows = { 10.55f, 13.4f, 16.25f, FlatZ1 - GrowRowWidth / 2f - 0.05f };
            for (int i = 0; i < rows.Length; i++)
            {
                GrowRow(f, g, 6.5f, rows[i], 5f, false, true);
                if (i % 2 == 0) GrowMainPanel(f, g, 6.5f, rows[i], 4.4f, false);
                else
                    foreach (float x in new[] { 5.2f, 7.8f }) GrowSmallPanel(f, g, x, rows[i], 2.2f, false);
            }
            GrowDuct(f, g, new Vector3(10.2f, 2.72f, 9.6f), new Vector3(10.2f, 2.72f, 20f));
            GrowWallFan(f, g, new Vector3(11f, 2f, 12f), Vector3.left);
            GrowWallFan(f, g, new Vector3(11f, 2f, 16.6f), Vector3.left);

            // Garrafas de abono líquido en la esquina.
            for (int i = 0; i < 4; i++)
            {
                var at = f.P(10.75f - i % 2 * 0.32f, 0.17f, 8.35f + i / 2 * 0.32f);
                Box("Garrafa", f.Content, at, new Vector3(0.24f, 0.34f, 0.24f), i % 3 == 0 ? g.Barrel : g.Bench, collider: false);
                Primitive(PrimitiveType.Cylinder, "TaponGarrafa", f.Content, at + Vector3.up * 0.2f, new Vector3(0.08f, 0.03f, 0.08f), g.Pot, keepCollider: false);
            }
            ColliderBox(f.Content, "GarrafasCollider", f.P(10.6f, 0.25f, 8.5f), new Vector3(0.6f, 0.5f, 0.6f));
            GrowHose(f, g, (10.4f, 8.8f), (9.6f, 10.2f), (9.5f, 13.4f), (9.6f, 16.2f));

            GrowMylar(f, g, 8.1f, 20f, 11f, true, Vector3.left);
            foreach (var (a, b) in new[] { (8.1f, 10.05f), (11.95f, 16.05f), (17.95f, 20f) }) GrowMylar(f, g, a, b, 1.9f, true, Vector3.right);
            foreach (var (a, b) in new[] { (1.9f, 6.95f), (8.85f, 11f) }) GrowMylar(f, g, a, b, 8.075f, false, Vector3.forward);
            foreach (var (a, b) in new[] { (1.9f, 3.45f), (5.15f, 7.75f), (9.45f, 11f) }) GrowMylar(f, g, a, b, 20f, false, Vector3.back);
        }

        /// <summary>
        /// Una fila de macetas centrada en (x, z), sobre una bandeja en el suelo o una bancada. La bandeja y las macetas
        /// cortan el paso; las hojas, no: se dispara y se ve a través.
        /// </summary>
        static void GrowRow(FlatBuild f, GrowMats g, float x, float z, float length, bool alongZ, bool bench)
        {
            var row = Node(f.Content, "FilaPlantas", f.P(x, 0f, z), f.Yaw(alongZ ? 0f : 90f)); // la fila va por su Z
            float top = bench ? 0.6f : 0.1f, pot = bench ? 0.24f : 0.42f, width = bench ? 0.28f : 0.44f;
            Box("Bandeja", row, new Vector3(0f, top - 0.05f, 0f), new Vector3(GrowRowWidth, 0.1f, length), g.Tray, collider: false);
            if (bench)
                foreach (float lz in new[] { -length / 2f + 0.1f, 0f, length / 2f - 0.1f })
                foreach (float e in new[] { -0.38f, 0.38f })
                    Box("PataBancada", row, new Vector3(e, (top - 0.1f) / 2f, lz), new Vector3(0.06f, top - 0.1f, 0.06f), g.Bench, collider: false);
            ColliderBox(row, "FilaCollider", new Vector3(0f, (top + pot) / 2f, 0f), new Vector3(GrowRowWidth, top + pot, length));

            int lines = bench ? 2 : 1, count = Mathf.FloorToInt(length / (bench ? 0.6f : 0.75f));
            for (int line = 0; line < lines; line++)
            for (int i = 0; i < count; i++)
            {
                float lx = lines == 1 ? Range(f.Rng, -0.06f, 0.06f) : (line - 0.5f) * 0.44f;
                var at = new Vector3(lx, top, ((i + 0.5f) / count - 0.5f) * length);
                Primitive(PrimitiveType.Cylinder, "Maceta", row, at + Vector3.up * pot / 2f, new Vector3(width, pot / 2f, width), g.Pot, keepCollider: false);
                Primitive(PrimitiveType.Cylinder, "Tierra", row, at + Vector3.up * pot, new Vector3(width * 0.88f, 0.008f, width * 0.88f), g.Soil, keepCollider: false);
                GrowPlant(row, at + Vector3.up * pot, Quaternion.Euler(0f, Range(f.Rng, 0f, 360f), 0f), Range(f.Rng, 0.85f, 1.08f),
                    bench ? g.Young : g.Big, bench ? g.YoungLeaf : g.Leaf, g.Bud);
            }
        }

        static void GrowPlant(Transform parent, Vector3 at, Quaternion rotation, float scale, Mesh mesh, Material leaf, Material bud)
        {
            var go = new GameObject("PlantaCultivo");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = rotation;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mesh.subMeshCount > 1 ? new[] { leaf, bud } : new[] { leaf };
        }

        /// <summary>
        /// Planta low-poly: pisos de hojas de cinco puntas alrededor del tallo, más cortas hacia arriba y algo caídas, y
        /// cogollos (segunda submalla) si <paramref name="buds"/>. La base del tallo, en el origen.
        /// </summary>
        static Mesh GrowPlantMesh(string name, float height, float radius, int tiers, bool buds, int seed)
        {
            const int fans = 5;
            var rng = new System.Random(seed);
            var vertices = new List<Vector3>();
            var leaves = new List<int>();
            var flowers = new List<int>();

            void Quad(List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            void Bud(Vector3 at, float r, float h)
            {
                Vector3 Around(int n) => at + Quaternion.Euler(0f, n * 90f, 0f) * Vector3.forward * r + Vector3.up * h * 0.4f;
                for (int k = 0; k < 4; k++) Quad(flowers, at, Around(k + 1), at + Vector3.up * h, Around(k));
            }

            foreach (float yaw in new[] { 0f, 90f })
            {
                var side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 0.012f;
                Quad(leaves, -side, side, side * 0.5f + Vector3.up * height * 0.95f, -side * 0.5f + Vector3.up * height * 0.95f);
            }
            for (int t = 0; t < tiers; t++)
            {
                float k = (float)t / (tiers - 1), y = Mathf.Lerp(0.16f, 0.9f, k) * height, reach = radius * Mathf.Lerp(1f, 0.4f, k);
                for (int n = 0; n < fans; n++)
                {
                    float yaw = (n + t * 0.5f) * 360f / fans + Range(rng, -14f, 14f);
                    var root = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, reach * 0.4f) + Vector3.up * (y + reach * 0.25f);
                    for (int p = -2; p <= 2; p++)
                    {
                        float length = reach * (0.72f - 0.14f * Mathf.Abs(p)) * Range(rng, 0.9f, 1.1f);
                        var turn = Quaternion.Euler(Range(rng, 8f, 34f), yaw + p * 32f, 0f);
                        var half = turn * Vector3.right * length * 0.15f;
                        var middle = root + turn * Vector3.forward * length * 0.45f;
                        Quad(leaves, root, middle - half, root + turn * new Vector3(0f, -0.05f * length, length), middle + half);
                    }
                    if (buds && t > 0 && n % 2 == 0) Bud(root, 0.028f, 0.11f);
                }
            }
            if (buds) Bud(Vector3.up * height * 0.84f, 0.045f, height * 0.2f);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = buds ? 2 : 1;
            mesh.SetTriangles(leaves, 0);
            if (buds) mesh.SetTriangles(flowers, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Panel LED colgado sobre una fila: carcasa clara y la cara de abajo morada.</summary>
        static void GrowPanel(FlatBuild f, GrowMats g, float x, float z, float length, bool alongZ)
        {
            var node = Node(f.Content, "PanelLed", f.P(x, 0f, z), f.Yaw(alongZ ? 0f : 90f));
            foreach (float e in new[] { -1f, 1f })
            {
                float end = e * (length / 2f - 0.15f);
                NoShadow(Strut("CableLed", node, new Vector3(0f, FlatH, end), new Vector3(0f, GrowPanelY + 0.06f, end), 0.012f, f.M.Black));
            }
            NoShadow(Box("CarcasaLed", node, new Vector3(0f, GrowPanelY + 0.04f, 0f), new Vector3(0.5f, 0.05f, length), g.Panel, collider: false));
            var glow = GlowMat("LedCultivo", new Color(0.62f, 0.22f, 0.95f));
            foreach (float e in new[] { -0.16f, 0f, 0.16f })
                NoShadow(Box("TiraLed", node, new Vector3(e, GrowPanelY, 0f), new Vector3(0.09f, 0.03f, length - 0.1f), glow, collider: false));
        }

        /// <summary>Panel con la luz principal (con sombras) de su cuarto.</summary>
        static void GrowMainPanel(FlatBuild f, GrowMats g, float x, float z, float length, bool alongZ)
        {
            GrowPanel(f, g, x, z, length, alongZ);
            FlatMainLight(Node(f.Content, "LuzPrincipal", f.P(x, 0f, z)), GrowLed, 3.4f);
        }

        /// <summary>Panel con una luz pequeña, sin sombras y que no sale de la nave.</summary>
        static void GrowSmallPanel(FlatBuild f, GrowMats g, float x, float z, float length, bool alongZ)
        {
            GrowPanel(f, g, x, z, length, alongZ);
            FlatSmallLight(f, f.P(x, FlatLampY, z), GrowLed, 0.9f);
        }

        /// <summary>Tubo de aluminio por el techo hasta la fachada, con sus anillos, y el filtro de carbón en la otra punta.</summary>
        static void GrowDuct(FlatBuild f, GrowMats g, Vector3 from, Vector3 to)
        {
            Vector3 a = f.P(from.x, from.y, from.z), b = f.P(to.x, to.y, to.z), dir = (b - a).normalized;
            float length = Vector3.Distance(a, b);
            Strut("TuboVentilacion", f.Content, a, b, 0.26f, g.Duct, cylinder: true);
            for (float d = 0.4f; d < length; d += 0.4f)
                Strut("AnilloTubo", f.Content, a + dir * d, a + dir * (d + 0.05f), 0.3f, g.Duct, cylinder: true);
            for (float d = 1f; d < length; d += 2.5f)
                Strut("FlejeTubo", f.Content, a + dir * d + Vector3.down * 0.15f, a + dir * d + Vector3.up * (FlatH - a.y), 0.02f, g.Tape);
            Strut("FiltroCarbon", f.Content, a - dir * 0.9f, a, 0.44f, g.Filter, cylinder: true);
            Strut("ExtractorTubo", f.Content, a + dir * 0.05f, a + dir * 0.35f, 0.38f, f.M.Black, cylinder: true);
        }

        /// <summary>Ventilador redondo de pared.</summary>
        static void GrowWallFan(FlatBuild f, GrowMats g, Vector3 wall, Vector3 normal)
        {
            Vector3 p = f.P(wall.x, wall.y, wall.z), n = f.Dir(normal);
            Strut("BrazoVentilador", f.Content, p, p + n * 0.25f, 0.06f, f.M.Black);
            Strut("AroVentilador", f.Content, p + n * 0.25f, p + n * 0.36f, 0.5f, f.M.Black, cylinder: true);
            Strut("RejillaVentilador", f.Content, p + n * 0.36f, p + n * 0.37f, 0.44f, g.Tape, cylinder: true);
            Strut("EjeVentilador", f.Content, p + n * 0.37f, p + n * 0.4f, 0.12f, f.M.Black, cylinder: true);
        }

        static void GrowHose(FlatBuild f, GrowMats g, params (float x, float z)[] points)
        {
            for (int i = 1; i < points.Length; i++)
                Strut("Manguera", f.Content, f.P(points[i - 1].x, 0.02f, points[i - 1].z), f.P(points[i].x, 0.02f, points[i].z), 0.035f, g.Hose);
        }

        /// <summary>
        /// Plástico reflectante en láminas pegadas con cinta, de <paramref name="a"/> a <paramref name="b"/> de la pared que
        /// está en x = <paramref name="at"/> (<paramref name="alongZ"/>) o en z = <paramref name="at"/>.
        /// </summary>
        static void GrowMylar(FlatBuild f, GrowMats g, float a, float b, float at, bool alongZ, Vector3 normal)
        {
            int sheets = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.4f));
            float width = (b - a) / sheets;
            Vector3 Point(float along, float y, float off)
                => f.P(alongZ ? at + normal.x * off : along, y, alongZ ? along : at + normal.z * off);
            Vector3 Size(float along, float y) => alongZ ? new Vector3(0.01f, y, along) : new Vector3(along, y, 0.01f);
            for (int i = 0; i < sheets; i++)
            {
                float top = Range(f.Rng, 2.45f, 2.6f);
                Box("PlasticoReflectante", f.Content, Point(a + (i + 0.5f) * width, top / 2f + 0.02f, 0.01f + i % 2 * 0.006f), Size(width, top), g.Mylar, collider: false);
                if (i > 0) Box("CintaPlastico", f.Content, Point(a + i * width, 1.25f, 0.024f), Size(0.06f, 2.4f), g.Tape, collider: false);
            }
        }

        // ---------- Secado ----------

        /// <summary>Cuarto 1 (x −11…−1.9, z 2…7.9): bastidor con cuerdas y plantas colgadas, y la mesa de recortar del jefe.</summary>
        static void GrowDryingRoom(FlatBuild f, GrowMats g)
        {
            FlatRoomLight(f, 1, FlatLamp.Bulb, new Color(1f, 0.78f, 0.45f));

            // Bastidor de madera contra la pared de la entrada; abajo, una rejilla con lo ya recortado.
            const float x0 = -10.8f, x1 = -5.4f, z0 = 2.15f, z1 = 3.65f, ropeY = 2.3f;
            const float midX = (x0 + x1) / 2f, midZ = (z0 + z1) / 2f;
            foreach (float x in new[] { x0, midX, x1 })
            {
                foreach (float z in new[] { z0, z1 }) Box("PosteSecado", f.Content, f.P(x, 1.18f, z), new Vector3(0.07f, 2.36f, 0.07f), g.Pallet, collider: false);
                Box("TravesanoSecado", f.Content, f.P(x, ropeY, midZ), new Vector3(0.07f, 0.07f, z1 - z0), g.Pallet, collider: false);
            }
            foreach (float z in new[] { z0 + 0.25f, midZ, z1 - 0.25f })
            {
                Strut("CuerdaSecado", f.Content, f.P(x0, ropeY, z), f.P(x1, ropeY, z), 0.02f, g.Rope);
                for (float x = x0 + 0.3f; x < x1 - 0.2f; x += 0.36f)
                    GrowPlant(f.Content, f.P(x + Range(f.Rng, -0.05f, 0.05f), ropeY, z), Quaternion.Euler(180f + Range(f.Rng, -5f, 5f), Range(f.Rng, 0f, 360f), 0f),
                        Range(f.Rng, 0.85f, 1.1f), g.Hanging, g.Dried, g.DriedBud);
            }
            Box("RejillaSecado", f.Content, f.P(midX, 0.6f, midZ), new Vector3(x1 - x0, 0.05f, z1 - z0), g.Bench, collider: false);
            for (int i = 0; i < 26; i++)
                Box("CogolloRejilla", f.Content, f.P(Range(f.Rng, x0 + 0.2f, x1 - 0.2f), 0.65f, Range(f.Rng, z0 + 0.15f, z1 - 0.15f)), new Vector3(0.12f, 0.06f, 0.07f), i % 3 == 0 ? g.Dried : g.DriedBud, collider: false)
                    .transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, 0f, 180f), 0f);
            ColliderBox(f.Content, "BastidorCollider", f.P(midX, 0.325f, midZ), new Vector3(x1 - x0, 0.65f, z1 - z0));
            f.Search("Cuerdas", -7.2f, 4.4f, new Vector3(-7.2f, 1.6f, 3.5f), LootSpot.DryingLines);

            GrowTrimTable(f, g, -8.8f, 6.3f);
            f.Search("MesaRecortar", -7.7f, 6.3f, new Vector3(-8.6f, 0.9f, 6.3f), LootSpot.TrimTable);

            // Deshumidificador y sacos con los restos, en las esquinas del lado del pasillo.
            Box("Deshumidificador", f.Content, f.P(-2.4f, 0.42f, 7.55f), new Vector3(0.55f, 0.84f, 0.45f), g.Panel);
            Box("RejillaDeshumidificador", f.Content, f.P(-2.4f, 0.55f, 7.32f), new Vector3(0.42f, 0.4f, 0.02f), f.M.Black, collider: false);
            foreach (var (x, z, s) in new[] { (-2.5f, 2.6f, 0.75f), (-3.2f, 2.5f, 0.62f) })
            {
                Primitive(PrimitiveType.Sphere, "SacoRestos", f.Content, f.P(x, s * 0.42f, z), new Vector3(s, s * 0.95f, s), g.Pot, keepCollider: false);
                Box("NudoSaco", f.Content, f.P(x, s * 0.92f, z), new Vector3(0.08f, 0.14f, 0.08f), g.Pot, collider: false);
                ColliderBox(f.Content, "SacoRestosCollider", f.P(x, 0.3f, z), new Vector3(s * 0.8f, 0.6f, s * 0.8f));
            }
        }

        /// <summary>Mesa de recortar de tablero sobre caballetes: montón de hierba, tijeras, báscula de acero y tarros.</summary>
        static void GrowTrimTable(FlatBuild f, GrowMats g, float x, float z)
        {
            var t = Node(f.Content, "MesaRecortar", f.P(x, 0f, z)); // larga en Z; el jefe, en su lado −X
            Box("TableroRecortar", t, new Vector3(0f, 0.82f, 0f), new Vector3(0.8f, 0.05f, 1.6f), g.Pallet, collider: false);
            foreach (float e in new[] { -0.6f, 0.6f })
            foreach (float s in new[] { -1f, 1f })
                Strut("Caballete", t, new Vector3(s * 0.34f, 0f, e), new Vector3(s * 0.08f, 0.8f, e), 0.05f, g.Pallet);
            ColliderBox(t, "MesaCollider", new Vector3(0f, 0.42f, 0f), new Vector3(0.8f, 0.84f, 1.6f));
            const float top = 0.845f;
            Box("BandejaRecorte", t, new Vector3(-0.1f, top + 0.015f, 0.05f), new Vector3(0.45f, 0.03f, 0.6f), g.Tray, collider: false);
            for (int i = 0; i < 16; i++)
                Box("CogolloMesa", t, new Vector3(-0.1f + Range(f.Rng, -0.17f, 0.17f), top + Range(f.Rng, 0.05f, 0.1f), 0.05f + Range(f.Rng, -0.24f, 0.24f)), new Vector3(0.1f, 0.06f, 0.06f), i % 3 == 0 ? g.Dried : g.DriedBud, collider: false)
                    .transform.localRotation = Quaternion.Euler(Range(f.Rng, -20f, 20f), Range(f.Rng, 0f, 180f), 0f);
            foreach (float yaw in new[] { 12f, 28f })
                Box("Tijeras", t, new Vector3(-0.28f, top + 0.01f, -0.36f), new Vector3(0.2f, 0.012f, 0.025f), f.M.Steel, collider: false).transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box("BasculaBase", t, new Vector3(0.05f, top + 0.04f, -0.56f), new Vector3(0.3f, 0.08f, 0.28f), g.Scale, collider: false);
            Primitive(PrimitiveType.Cylinder, "BasculaPlato", t, new Vector3(0.05f, top + 0.1f, -0.56f), new Vector3(0.26f, 0.01f, 0.26f), g.Panel, keepCollider: false);
            Box("BasculaDigitos", t, new Vector3(-0.105f, top + 0.04f, -0.56f), new Vector3(0.01f, 0.035f, 0.12f), g.Digits, collider: false);
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(0.25f - i % 2 * 0.16f, top + 0.09f, 0.42f + i / 2 * 0.15f);
                Primitive(PrimitiveType.Cylinder, "Tarro", t, at, new Vector3(0.13f, 0.09f, 0.13f), g.Jar, keepCollider: false);
                Primitive(PrimitiveType.Cylinder, "TapaTarro", t, at + Vector3.up * 0.1f, new Vector3(0.135f, 0.012f, 0.135f), g.Scale, keepCollider: false);
            }
        }

        // ---------- Los que cuidan ----------

        /// <summary>Cuarto 4 (x 1.9…11, z 2…7.9): cama de palets, caja fuerte pequeña, sillón, nevera pequeña y sacos de abono.</summary>
        static void GrowCarersRoom(FlatBuild f, GrowMats g)
        {
            FlatRoomLight(f, 4, FlatLamp.Bulb, new Color(1f, 0.78f, 0.45f));

            var bed = Node(f.Content, "CamaPalets", f.P(10.35f, 0f, 3.15f));
            foreach (float y in new[] { 0.07f, 0.21f })
            {
                foreach (float e in new[] { -0.5f, 0f, 0.5f }) Box("TacoPalet", bed, new Vector3(e, y - 0.02f, 0f), new Vector3(0.1f, 0.1f, 2f), g.Pallet, collider: false);
                for (int i = 0; i < 8; i++) Box("TablaPalet", bed, new Vector3(0f, y + 0.05f, -0.92f + i * 0.263f), new Vector3(1.15f, 0.025f, 0.16f), g.Pallet, collider: false);
            }
            Box("ColchonPalets", bed, new Vector3(0f, 0.38f, 0f), new Vector3(1f, 0.2f, 1.95f), f.M.Mattress, collider: false);
            Box("Edredon", bed, new Vector3(-0.03f, 0.49f, 0.25f), new Vector3(1.08f, 0.07f, 1.2f), g.Quilt, collider: false).transform.localRotation = Quaternion.Euler(0f, 5f, 0f);
            Box("AlmohadaPalets", bed, new Vector3(0f, 0.52f, -0.75f), new Vector3(0.6f, 0.1f, 0.34f), g.Bench, collider: false).transform.localRotation = Quaternion.Euler(0f, -7f, 0f);
            ColliderBox(bed, "CamaCollider", new Vector3(0f, 0.25f, 0f), new Vector3(1.15f, 0.5f, 2f));
            f.Search("Colchon", 9.1f, 3.2f, new Vector3(9.95f, 0.4f, 3.2f), LootSpot.Mattress);

            var safe = Node(f.Content, "CajaFuertePequena", f.P(10.72f, 0f, 6.3f), f.Yaw(270f));
            Box("CuerpoCaja", safe, new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.45f), g.Boot);
            Box("PuertaCaja", safe, new Vector3(0f, 0.25f, 0.23f), new Vector3(0.42f, 0.42f, 0.02f), g.Filter, collider: false);
            Box("TecladoCaja", safe, new Vector3(-0.1f, 0.32f, 0.245f), new Vector3(0.1f, 0.12f, 0.015f), f.M.Black, collider: false);
            Box("TiradorCaja", safe, new Vector3(0.1f, 0.27f, 0.26f), new Vector3(0.03f, 0.16f, 0.04f), g.Scale, collider: false);
            f.Search("CajaFuerte", 9.7f, 6.3f, new Vector3(10.4f, 0.3f, 6.3f), LootSpot.Safe);

            // Sillón reclinable contra la pared de la entrada: solo el respaldo corta el paso, para poder sentarse.
            var chair = Node(f.Content, "Sillon", f.P(4.6f, 0f, 2.85f));
            Box("BaseSillon", chair, new Vector3(0f, 0.2f, 0f), new Vector3(0.7f, 0.36f, 0.8f), g.Armchair, collider: false);
            Box("AsientoSillon", chair, new Vector3(0f, 0.41f, 0.05f), new Vector3(0.6f, 0.1f, 0.78f), g.Armchair, collider: false);
            Box("RespaldoSillon", chair, new Vector3(0f, 0.68f, -0.5f), new Vector3(0.72f, 1f, 0.22f), g.Armchair);
            Box("CabeceroSillon", chair, new Vector3(0f, 1.08f, -0.36f), new Vector3(0.5f, 0.22f, 0.1f), g.Armchair, collider: false);
            foreach (float e in new[] { -0.43f, 0.43f })
                Box("BrazoSillon", chair, new Vector3(e, 0.32f, -0.02f), new Vector3(0.18f, 0.62f, 0.82f), g.Armchair, collider: false);

            var fridge = Node(f.Content, "NeveraPequena", f.P(6.3f, 0f, 2.35f));
            Box("CuerpoNevera", fridge, new Vector3(0f, 0.43f, 0f), new Vector3(0.55f, 0.86f, 0.52f), g.Filter);
            Box("PuertaNevera", fridge, new Vector3(0f, 0.45f, 0.27f), new Vector3(0.52f, 0.78f, 0.03f), g.Pot, collider: false);
            Box("TiradorNevera", fridge, new Vector3(-0.2f, 0.6f, 0.3f), new Vector3(0.025f, 0.25f, 0.03f), g.Scale, collider: false);
            Box("Hornillo", fridge, new Vector3(0f, 0.89f, 0f), new Vector3(0.4f, 0.06f, 0.32f), g.Panel, collider: false);
            Primitive(PrimitiveType.Cylinder, "Cazo", fridge, new Vector3(0f, 0.98f, 0f), new Vector3(0.22f, 0.06f, 0.22f), g.Scale, keepCollider: false);

            // Sacos de abono en dos pilas, entre el vano del pasillo y el paso a la nave.
            foreach (var (x, count) in new[] { (2.75f, 5), (3.75f, 3) })
            {
                for (int i = 0; i < count; i++)
                {
                    var sack = Node(f.Content, "SacoAbono", f.P(x + Range(f.Rng, -0.05f, 0.05f), 0.09f + i * 0.17f, 7.5f), Range(f.Rng, -6f, 6f));
                    Box("Saco", sack, Vector3.zero, new Vector3(0.88f, 0.16f, 0.56f), g.Sack, collider: false);
                    Box("CosturaSaco", sack, Vector3.zero, new Vector3(0.98f, 0.04f, 0.5f), g.Sack, collider: false);
                    if (i == count - 1) Box("EtiquetaSaco", sack, new Vector3(0f, 0.083f, 0f), new Vector3(0.5f, 0.006f, 0.36f), g.Label, collider: false);
                }
                ColliderBox(f.Content, "SacosCollider", f.P(x, count * 0.085f, 7.5f), new Vector3(0.95f, count * 0.17f, 0.6f));
            }
            foreach (float x in new[] { 5.2f, 5.42f })
            {
                Box("CanaBota", f.Content, f.P(x, 0.2f, 7.72f), new Vector3(0.14f, 0.36f, 0.16f), g.Boot, collider: false);
                Box("PieBota", f.Content, f.P(x, 0.05f, 7.62f), new Vector3(0.13f, 0.1f, 0.3f), g.Boot, collider: false);
            }
        }
    }
}
