using System.Linq;
using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>Las secciones del panel de la ropa y probarse prendas sin comprarlas (#81).</summary>
    public class ClothingSectionTests
    {
        [TestCase(ShopStock.Clothes, "CAMISETAS,SUDADERAS,ABRIGOS,PANTALONES,CALZADO")]
        [TestCase(ShopStock.Accessories, "GORRAS,GORROS,GAFAS,CADENAS")]
        public void EverythingSoldFallsInOneTab(ShopStock stock, string labels)
        {
            var goods = ShopCatalog.Stock(stock);
            var sections = ClothingSections.In(goods);
            Assert.AreEqual(labels, string.Join(",", sections.Select(ClothingSections.Label)));
            foreach (var item in goods)
                Assert.AreEqual(1, sections.Count(s => ClothingSections.Of(item) == s), $"{item.Name}: su estilo no está en ClothingSections");
            Assert.IsTrue(sections.All(s => ClothingSections.IsAccessory(s) == (stock == ShopStock.Accessories)), "cada tienda, con su encuadre");
        }

        [Test]
        public void TryingOn_ShowsButIsNeverWornNorSaved()
        {
            var o = Outfit.Starter();
            string saved = o.Serialize();
            int changes = 0, painted = 0;
            o.Changed += () => changes++;
            o.TryingChanged += () => painted++;

            Assert.IsTrue(o.TryOn("plumifero_beige"));
            Assert.AreEqual("plumifero_beige", o.Shown(ClothingSlot.Torso));
            Assert.AreEqual("vaqueros_claros", o.Shown(ClothingSlot.Legs), "lo demás no cambia");
            Assert.IsTrue(o.TryOn("gafas_negras"));
            Assert.AreEqual("camiseta_blanca", o.Shown(ClothingSlot.Torso), "una prenda cada vez");
            Assert.AreEqual(saved, o.Serialize(), "lo probado no se guarda");
            Assert.IsFalse(o.Owns("gafas_negras"));

            o.StopTrying();
            Assert.IsNull(o.Shown(ClothingSlot.Face), "si no llevaba nada, vuelve a nada");
            Assert.AreEqual(0, changes, "nada que guardar");
            Assert.AreEqual(3, painted);
        }

        [Test]
        public void WearingSomethingForReal_EndsTheTry()
        {
            var o = Outfit.Starter();
            o.TryOn("plumifero_beige");
            o.Equip("sudadera_negra");
            Assert.IsNull(o.Trying);
            Assert.AreEqual("sudadera_negra", o.Shown(ClothingSlot.Torso));
        }
    }
}
