using System.Threading.Tasks;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>Qué es cada cosa en el mapa dibujado del juego.</summary>
    public enum MapLayer { Hidden, Ground, Road, Highway, Alley, Sidewalk, Grass, Trees, Water, Ice, Rail, Structure, Building, Line }

    /// <summary>
    /// Mapa dibujado (petición del usuario, 2026-12-16: «que se vea mejor y no sea una captura cenital sin más»). El
    /// generador pinta cada objeto del mundo con el color plano de su capa (<see cref="LayerFor"/>) y luego
    /// <see cref="Shade"/> añade, con la altura de cada píxel, las sombras y los bordes de lo que sobresale. Colores de la
    /// interfaz «Bajo las vías» (UiKit): fondo de túnel, calles grises claras, tejados con nieve. Lógica pura, testeada en
    /// <c>MapStyleTests</c>.
    /// </summary>
    public static class MapStyle
    {
        /// <summary>Lo que tiene que medir algo como mínimo, de alto y de planta, para ser un edificio aunque su material no lo diga.</summary>
        public const float BuildingMinHeight = 2.5f, BuildingMinSide = 2.5f;

        /// <summary>Lo que mide de planta lo más pequeño que se dibuja (farolas, bancos y bocas de incendio no salen).</summary>
        public const float SmallestProp = 2f;

        /// <summary>Sol alto del noroeste: la sombra cae al sureste la mitad de lo alto que es lo que la hace (hasta 12 m).</summary>
        public const float ShadowStrength = 0.66f, MaxShadowMeters = 12f;

        /// <summary>Salto de altura (m) que dibuja borde: el tejado contra la calle, la copa del árbol contra el suelo.</summary>
        public const float EdgeStep = 1.2f;

        /// <summary>Metros que baja la sombra por cada metro que se aleja (2: la sombra mide la mitad de la altura).</summary>
        const float SunSlope = 2f;

        static readonly Color32 Outline = Hex(0x0E1213);

        public static Color32 ColorOf(MapLayer layer) => layer switch
        {
            MapLayer.Road => Hex(0x5E6765),
            MapLayer.Highway => Hex(0x76807C),
            MapLayer.Alley => Hex(0x434C4A),
            MapLayer.Sidewalk => Hex(0x323B3A),
            MapLayer.Grass => Hex(0x2F3F36),
            MapLayer.Trees => Hex(0x1F3327),
            MapLayer.Water => Hex(0x1C3A52),
            MapLayer.Ice => Hex(0x48697A),
            MapLayer.Rail => Hex(0x463F39),
            MapLayer.Structure => Hex(0x6B5B4C),
            MapLayer.Building => Hex(0x99A19C),
            MapLayer.Line => Hex(0x1A2022),
            _ => Hex(0x252D2D),
        };

        // Por orden: lo primero que encaja manda. Los nombres van en minúsculas y sin «(Instance)».
        static readonly string[] HiddenWords =
        {
            "cristal", "luz", "neon", "letrero", "cartel", "senal", "copo", "lluvia", "vapor", "humo", "cable", "grafiti", "bombilla",
            "fluorescente", "faro", "lente", "intermitente", "peaton", "anuncio", "matricula", "linea", "flecha", "pasocebra",
            "pinturavial", "franja", "charco", "suciedad", "mancha", "nieve", "monton", "corteza", "tallo", "sal", "pilono", "poste", "pilona",
        };
        static readonly string[] WaterWords = { "aguacanal", "fondocanal" };
        static readonly string[] IceWords = { "hielo" };
        static readonly string[] StructureWords = { "acerotren", "aceroviaducto", "aceropuente", "hormigonpuente", "tableropuente", "viaducto", "andenhormigon", "bordeanden" };
        static readonly string[] HighwayWords = { "autopista", "calleskyway", "barreramediana" };
        static readonly string[] RailWords = { "rail", "balasto", "traviesa", "tercercarril", "cubiertatercercarril" };
        static readonly string[] TreeWords = { "copa", "hoja", "arbusto" };
        static readonly string[] BuildingWords = { "tejado", "tejas", "techocasa", "techotienda", "techotrap", "cornisa" };
        static readonly string[] AlleyWords = { "callejon" };
        static readonly string[] RoadWords = { "calle", "pasonivel" };
        static readonly string[] GrassWords = { "cesped", "hierba", "maleza", "campofutbol" };
        static readonly string[] SidewalkWords = { "acera", "hormigon", "losa", "baldosa", "islahormigon", "anden" };
        static readonly string[] LineWords = { "muro", "valla" };

        /// <summary>
        /// La capa de un objeto por sus materiales y su tamaño (en metros, de su caja). Lo transparente, las luces, los
        /// rótulos y lo pequeño no salen; lo alto y ancho es edificio aunque su material sea de fachada.
        /// </summary>
        public static MapLayer LayerFor(string[] materials, Vector3 size)
        {
            string names = Normalize(materials);
            if (Has(names, WaterWords)) return MapLayer.Water;
            if (Has(names, IceWords)) return MapLayer.Ice;
            if (Has(names, StructureWords)) return MapLayer.Structure;
            if (Has(names, HighwayWords)) return MapLayer.Highway;
            if (Has(names, RailWords)) return MapLayer.Rail;
            if (Has(names, TreeWords)) return MapLayer.Trees;
            if (Has(names, HiddenWords)) return MapLayer.Hidden;
            float footprint = Mathf.Max(size.x, size.z);
            if (footprint < SmallestProp) return MapLayer.Hidden;
            if (Has(names, BuildingWords)) return MapLayer.Building;
            if (size.y >= BuildingMinHeight && Mathf.Min(size.x, size.z) >= BuildingMinSide) return MapLayer.Building;
            if (Has(names, AlleyWords)) return MapLayer.Alley;
            if (Has(names, RoadWords)) return MapLayer.Road;
            if (Has(names, GrassWords)) return MapLayer.Grass;
            if (Has(names, SidewalkWords)) return MapLayer.Sidewalk;
            if (Has(names, LineWords)) return MapLayer.Line;
            return size.y >= BuildingMinHeight ? MapLayer.Hidden : MapLayer.Ground; // lo alto y estrecho (postes, carteles) no sale
        }

        /// <summary>
        /// Sombras y bordes sobre la imagen de colores planos (<paramref name="colors"/>, fila 0 al sur), con la altura de
        /// cada píxel (<paramref name="heights"/>, en metros). Lo que sobresale proyecta sombra al sureste, lleva un borde
        /// oscuro donde cae y los tejados se aclaran con la altura (los altos casi blancos, como la nieve).
        /// </summary>
        public static void Shade(Color32[] colors, float[] heights, int width, int height, float metersPerPixel)
        {
            int reach = Mathf.Max(1, Mathf.CeilToInt(MaxShadowMeters / metersPerPixel));
            var result = new Color32[colors.Length];
            Parallel.For(0, height, y =>
            {
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    float h = heights[i];
                    Color c = colors[i];

                    // Tejados: más claros cuanto más altos (12 m ya se nota; 45 m, casi nieve).
                    if (h > BuildingMinHeight) c = Color.Lerp(c, new Color(0.9f, 0.89f, 0.85f), Mathf.Clamp01(h / 45f) * 0.55f);

                    // Sombra: algo al noroeste (x menor, y mayor) más alto que este píxel por más de lo que ha bajado el sol.
                    for (int k = 1; k <= reach; k++)
                    {
                        int sx = x - k, sy = y + k;
                        if (sx < 0 || sy >= height) break;
                        if (heights[sy * width + sx] - h > k * metersPerPixel * 1.41421f * SunSlope)
                        {
                            c *= ShadowStrength;
                            break;
                        }
                    }

                    // Borde: el lado alto de un salto de altura.
                    if (IsEdge(heights, width, height, x, y, h)) c = Color.Lerp(c, Outline, 0.75f);

                    c.a = 1f;
                    result[i] = c;
                }
            });
            System.Array.Copy(result, colors, colors.Length);
        }

        static bool IsEdge(float[] heights, int width, int height, int x, int y, float h)
        {
            if (x > 0 && h - heights[y * width + x - 1] > EdgeStep) return true;
            if (x < width - 1 && h - heights[y * width + x + 1] > EdgeStep) return true;
            if (y > 0 && h - heights[(y - 1) * width + x] > EdgeStep) return true;
            return y < height - 1 && h - heights[(y + 1) * width + x] > EdgeStep;
        }

        static string Normalize(string[] materials)
        {
            if (materials == null) return "";
            return string.Join("|", materials).Replace(" (Instance)", "").Replace("_", "").ToLowerInvariant();
        }

        static bool Has(string names, string[] words)
        {
            foreach (var w in words)
                if (names.Contains(w)) return true;
            return false;
        }

        static Color32 Hex(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
