using GTAChiraq.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Mapa dibujado: qué capa es cada cosa y las sombras y bordes de lo que sobresale (MapStyle).</summary>
    public class MapStyleTests
    {
        static readonly Vector3 Flat = new(14f, 0.2f, 40f), Block = new(20f, 9f, 12f), Post = new(0.3f, 6f, 0.3f);

        [Test]
        public void EachThingGoesToItsLayer()
        {
            var cases = new (string material, Vector3 size, MapLayer expected)[]
            {
                ("Calle_W_DUNMORE_ST", Flat, MapLayer.Road),
                ("Callejon", Flat, MapLayer.Alley),
                ("Autopista", Flat, MapLayer.Highway),
                ("AceraBarrio (Instance)", Flat, MapLayer.Sidewalk),
                ("CespedHelado", Flat, MapLayer.Grass),
                ("AguaCanal", Flat, MapLayer.Water),
                ("HieloLago", Flat, MapLayer.Ice),
                ("Balasto", Flat, MapLayer.Rail),
                ("AceroViaducto", Block, MapLayer.Structure),
                ("CopaInvierno", new Vector3(4f, 4f, 4f), MapLayer.Trees),
                ("ApartamentoLadrillo", Block, MapLayer.Building),       // alto y ancho: edificio, sea cual sea la fachada
                ("TejadoAlquitran", new Vector3(10f, 0.2f, 8f), MapLayer.Building), // el tejado suelto también
                ("CristalSucio", Block, MapLayer.Hidden),                // lo transparente no tapa
                ("LuzSodio", Flat, MapLayer.Hidden),
                ("PosteSenal", Post, MapLayer.Hidden),
                ("MaderaBanco", new Vector3(1.4f, 0.5f, 0.5f), MapLayer.Hidden), // lo pequeño no sale
                ("AguanieveCalzada", Flat, MapLayer.Hidden),             // capa de nieve sobre la calle: se ve la calle de debajo
                ("Hormigon", new Vector3(0.4f, 4f, 30f), MapLayer.Sidewalk),
                ("ChapaCaseta", new Vector3(0.3f, 5f, 3f), MapLayer.Hidden),     // alto y estrecho sin nombre conocido
            };
            foreach (var (material, size, expected) in cases)
                Assert.AreEqual(expected, MapStyle.LayerFor(new[] { material }, size), material);
        }

        [Test]
        public void TallThingsCastShadowSouthEastAndGetAnEdge()
        {
            const int n = 40;
            const float mpp = 0.5f;
            var colors = new Color32[n * n];
            var heights = new float[n * n];
            var ground = MapStyle.ColorOf(MapLayer.Road);
            for (int i = 0; i < colors.Length; i++) colors[i] = ground;
            // Un bloque de 6 m de alto en el centro (x 15..24, y 15..24; fila 0 al sur).
            for (int y = 15; y < 25; y++)
                for (int x = 15; x < 25; x++)
                {
                    heights[y * n + x] = 6f;
                    colors[y * n + x] = MapStyle.ColorOf(MapLayer.Building);
                }

            MapStyle.Shade(colors, heights, n, n, mpp);

            float Lum(int x, int y) => ((Color)colors[y * n + x]).grayscale;
            float plain = ((Color)ground).grayscale;
            Assert.Less(Lum(27, 12), plain * 0.8f, "al sureste del bloque, a 3 m, hay sombra");
            Assert.AreEqual(plain, Lum(12, 27), 0.01f, "al noroeste, no");
            Assert.AreEqual(plain, Lum(5, 5), 0.01f, "lejos, no");
            Assert.Less(Lum(15, 20), Lum(20, 20), "el borde del tejado es más oscuro que el centro");
        }
    }
}
