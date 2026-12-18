using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    public class ShopAndMapTests
    {
        // ---------- Tiendas ----------

        [Test]
        public void EveryShopSellsSomethingWithAPrice()
        {
            foreach (ShopStock s in System.Enum.GetValues(typeof(ShopStock)))
            {
                var stock = ShopCatalog.Stock(s);
                if (s == ShopStock.None) Assert.IsEmpty(stock);
                else Assert.IsNotEmpty(stock, s.ToString());
                foreach (var item in stock) Assert.Greater(item.Price, 0, $"{s}: {item.Id}");
            }
        }

        [Test]
        public void PricesMakeSense()
        {
            Assert.Less(ShopCatalog.ItemPrice(ItemCatalog.Wings), ShopCatalog.ItemPrice(ItemCatalog.Medkit), "la comida es barata");
            Assert.Greater(ShopCatalog.ItemPrice(ItemCatalog.Pistol), ShopCatalog.ItemPrice(ItemCatalog.Vest), "la pistola es lo más caro");
            Assert.Greater(ShopCatalog.ClothingPrice(ClothingCatalog.Get("cadena_oro")), ShopCatalog.ClothingPrice(ClothingCatalog.Get("cadena_plata")));
            Assert.Greater(ShopCatalog.ClothingPrice(ClothingCatalog.Get("plumifero_naranja")), ShopCatalog.ClothingPrice(ClothingCatalog.Get("camiseta_morada")));
            var ammo = ShopCatalog.Stock(ShopStock.Pawn).First(i => i.Id == ItemCatalog.Ammo9mm);
            Assert.AreEqual(ShopCatalog.AmmoPack * ShopCatalog.ItemPrice(ItemCatalog.Ammo9mm), ammo.Price, "las balas van de cargador en cargador");
        }

        [Test]
        public void PawnShopPaysLessThanItCharges()
        {
            Assert.Less(ShopCatalog.SellPrice(ItemCatalog.Pistol), ShopCatalog.ItemPrice(ItemCatalog.Pistol));
            Assert.Greater(ShopCatalog.SellPrice(ItemCatalog.Pistol), 0);
            Assert.AreEqual(0, ShopCatalog.SellPrice("no_existe"));
        }

        [TestCase(ShopStock.Chicken, ItemCatalog.Chicken, 9)]
        [TestCase(ShopStock.Wings, ItemCatalog.Wings, 8)]
        [TestCase(ShopStock.Pizza, ItemCatalog.Pizza, 7)]
        [TestCase(ShopStock.Bar, ItemCatalog.Wings, 8)]
        public void EachFoodShopSellsItsOwnFoodAndADrink(ShopStock shop, string food, int price)
        {
            var stock = ShopCatalog.Stock(shop);
            CollectionAssert.AreEqual(new[] { food, ItemCatalog.EnergyDrink }, stock.Select(i => i.Id));
            Assert.AreEqual(price, stock[0].Price);
            Assert.Greater(ItemCatalog.Get(food).Heal, 0f, "la comida cura algo");
        }

        [Test]
        public void DollarStoreIsCheaperButNothingResellsAtAProfit()
        {
            var stock = ShopCatalog.Stock(ShopStock.Dollar);
            CollectionAssert.AreEquivalent(
                new[] { ItemCatalog.Bandage, ItemCatalog.EnergyDrink, ItemCatalog.Bottle, ItemCatalog.Knife, ItemCatalog.Bat }, stock.Select(i => i.Id));
            foreach (var item in stock)
            {
                Assert.Less(item.Price, ShopCatalog.ItemPrice(item.Id), $"{item.Id}: más barato que en las demás");
                foreach (BuyerKind buyer in System.Enum.GetValues(typeof(BuyerKind)))
                {
                    // Lo más que se le saca: se pide más mientras quede alguna posibilidad de que acepte, con todo el respeto.
                    float ask = 1f;
                    while (MarketMath.AcceptChance(ask + 0.01f, 0, 1f) > 0f) ask += 0.01f;
                    Assert.LessOrEqual(MarketMath.Offer(buyer, item.Stack) * ask, item.Price, $"{item.Id} a {buyer}");
                }
            }
        }

        [Test]
        public void ClothesShopsSellOnlyTheirPartsAndNoUniforms()
        {
            var clothes = ShopCatalog.Stock(ShopStock.Clothes);
            var acc = ShopCatalog.Stock(ShopStock.Accessories);
            Assert.IsTrue(clothes.All(i => i.Clothing && ClothingCatalog.Get(i.Id).Slot is ClothingSlot.Torso or ClothingSlot.Legs or ClothingSlot.Feet));
            Assert.IsTrue(acc.All(i => i.Clothing && ClothingCatalog.Get(i.Id).Slot is ClothingSlot.Head or ClothingSlot.Face or ClothingSlot.Neck));
            Assert.IsFalse(clothes.Concat(acc).Any(i => ClothingCatalog.Get(i.Id).Uniform), "los uniformes de la policía no se venden");
            // Todo lo que no se tiene al empezar se puede comprar en algún sitio.
            var forSale = clothes.Concat(acc).Select(i => i.Id).ToHashSet();
            foreach (var def in ClothingCatalog.All.Where(d => !d.Uniform))
                Assert.IsTrue(forSale.Contains(def.Id) || ClothingCatalog.StarterWardrobe.Contains(def.Id), def.Id);
        }

        [Test]
        public void CanBuy_ChecksMoneySpaceAndOwnership()
        {
            var wings = new ShopItem(ItemCatalog.Wings, false, 8);
            Assert.IsNull(ShopCatalog.CanBuy(wings, 10, false, 5));
            Assert.AreEqual("Te faltan $3", ShopCatalog.CanBuy(wings, 5, false, 5));
            Assert.AreEqual("No te cabe", ShopCatalog.CanBuy(wings, 10, false, 0));
            var cap = new ShopItem("gorra_morada", true, 18);
            Assert.AreEqual("Ya la tienes", ShopCatalog.CanBuy(cap, 100, true, 0));
            Assert.IsNull(ShopCatalog.CanBuy(cap, 100, false, 0), "la ropa no ocupa inventario");
        }

        [Test]
        public void ShopsCloseAtNightExceptLiquor()
        {
            Assert.IsTrue(NpcMath.ShopOpen(12f, false));
            Assert.IsFalse(NpcMath.ShopOpen(NpcMath.ShopClosesAt + 0.5f, false));
            Assert.IsFalse(NpcMath.ShopOpen(NpcMath.ShopOpensAt - 0.5f, false));
            Assert.IsTrue(NpcMath.ShopOpen(3f, true));
        }

        // ---------- Atraco ----------

        [Test]
        public void Robbery_PaysMoreAtNightAndOnlyWhatIsInTheBag()
        {
            int day = RobberyMath.Take(0.5f, 14f, 1f), night = RobberyMath.Take(0.5f, 2f, 1f);
            Assert.Greater(night, day, "de noche hay más caja");
            Assert.GreaterOrEqual(RobberyMath.Take(0f, 14f, 1f), 180);
            Assert.LessOrEqual(RobberyMath.Take(1f, 2f, 1f), 600);
            Assert.AreEqual(0, RobberyMath.Take(0.5f, 14f, 0f), "cortado al empezar: nada");
            Assert.Less(RobberyMath.Take(0.5f, 14f, 0.5f), day, "a medias, la mitad");
            Assert.AreEqual(0, RobberyMath.Take(0.7f, 14f, 1f) % 5, "en billetes redondos");
            Assert.AreEqual(2, PoliceMath.LevelFor(Crime.Robbery), "atraco a mano armada: nivel 2");
        }

        [Test]
        public void Robbery_AimMustPointAtTheClerk()
        {
            var eye = new Vector3(0f, 1.6f, 0f);
            var clerk = new Vector3(0f, 1.3f, 5f);
            Assert.IsTrue(RobberyMath.AimsAt(eye, Vector3.forward, clerk, 5f));
            Assert.IsFalse(RobberyMath.AimsAt(eye, Vector3.right, clerk, 5f), "apuntando a otro lado");
            Assert.IsFalse(RobberyMath.AimsAt(eye, Vector3.forward, clerk, RobberyMath.AimRange + 1f), "demasiado lejos");
            Assert.Greater(RobberyMath.RefillSeconds, RobberyMath.BannedSeconds);
        }

        // ---------- Mapa ----------

        [Test]
        public void MapFrame_RoundTrips()
        {
            var f = new MapFrame(new Vector2(-310f, -495f), new Vector2(620f, 1005f));
            Assert.That(f.ToUv(new Vector3(-310f, 5f, -495f)), Is.EqualTo(Vector2.zero));
            var uv = f.ToUv(new Vector3(0f, 0f, 7.5f));
            Assert.AreEqual(0.5f, uv.x, 1e-4f);
            Assert.AreEqual(0.5f, uv.y, 1e-4f);
            var back = f.ToWorld(f.ToUv(new Vector3(123f, 0f, -45f)));
            Assert.AreEqual(123f, back.x, 1e-3f);
            Assert.AreEqual(-45f, back.z, 1e-3f);
        }

        [Test]
        public void FullMap_FitsWithoutStretching()
        {
            var f = new MapFrame(Vector2.zero, new Vector2(620f, 1005f));
            var r = MapMath.FitMap(f, new Rect(0f, 0f, 1600f, 900f));
            Assert.AreEqual(620f / 1005f, r.width / r.height, 1e-3f);
            Assert.LessOrEqual(r.height, 900f + 1e-3f);
            Assert.AreEqual(800f, r.center.x, 1e-3f);
            var top = MapMath.ToScreen(new Vector2(0.5f, 1f), r);
            Assert.AreEqual(r.y, top.y, 1e-3f, "el norte arriba");
        }

        [Test]
        public void RightClickPlacesMovesAndClearsTheWaypoint()
        {
            var a = new Vector2(10f, 20f);
            Assert.AreEqual(a, MapMath.ToggleWaypoint(null, a), "sin marca: se pone");
            var far = new Vector2(200f, 20f);
            Assert.AreEqual(far, MapMath.ToggleWaypoint(a, far), "lejos de la que hay: se mueve");
            Assert.IsNull(MapMath.ToggleWaypoint(a, a + new Vector2(3f, 4f)), "encima de la que hay: se quita");
        }

        [Test]
        public void RouteGoesTheShortWayAlongStreetsInEitherDirection()
        {
            // 0 —10— 1 —10— 2, y un atajo aparente 0 —30— 2; el 3 está suelto. Los tramos se dan en un solo sentido.
            var edges = new[] { new RouteMath.Edge(0, 1, 10f), new RouteMath.Edge(1, 2, 10f), new RouteMath.Edge(2, 0, 30f) };
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, RouteMath.ShortestPath(4, edges, 0, 2), "por el camino corto");
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, RouteMath.ShortestPath(4, edges, 2, 0), "al revés también");
            CollectionAssert.AreEqual(new[] { 1 }, RouteMath.ShortestPath(4, edges, 1, 1), "ya estás");
            Assert.IsNull(RouteMath.ShortestPath(4, edges, 0, 3), "sin camino, sin ruta");
            Assert.IsTrue(RouteMath.SkipFirst(new Vector2(6f, 0f), Vector2.zero, new Vector2(10f, 0f)), "ya vas hacia el segundo cruce: no se vuelve");
            Assert.IsFalse(RouteMath.SkipFirst(new Vector2(-3f, 0f), Vector2.zero, new Vector2(10f, 0f)), "antes del primero: se pasa por él");
        }

        [Test]
        public void MapDarkensAtNight()
        {
            Assert.AreEqual(Color.white, MapMath.DaylightTint(1f), "de día, tal cual");
            var night = MapMath.DaylightTint(0f);
            Assert.Less(night.grayscale, 0.6f, "de noche, oscuro");
            Assert.Greater(night.b, night.r, "y azulado");
            Assert.Less(MapMath.DaylightTint(0.3f).grayscale, MapMath.DaylightTint(0.7f).grayscale, "al atardecer, entre medias");
        }

        [Test]
        public void FullMap_ZoomKeepsPointUnderCursorAndNoGaps()
        {
            var view = new Rect(0f, 0f, 1000f, 800f);
            var fit = new Rect(250f, 0f, 500f, 800f);
            // Sin zoom: el mapa entero, centrado.
            var z1 = MapMath.Zoomed(fit, view, 1f, new Vector2(0.9f, 0.1f));
            Assert.AreEqual(fit.x, z1.x, 1e-3f);
            Assert.AreEqual(fit.width, z1.width, 1e-3f);
            // Con zoom 4 en el centro: el punto (0.5, 0.5) queda en el centro de la vista.
            var z4 = MapMath.Zoomed(fit, view, 4f, new Vector2(0.5f, 0.5f));
            var c = MapMath.ToScreen(new Vector2(0.5f, 0.5f), z4);
            Assert.AreEqual(view.center.x, c.x, 1e-3f);
            Assert.AreEqual(view.center.y, c.y, 1e-3f);
            // En una esquina no deja hueco.
            var corner = MapMath.Zoomed(fit, view, 4f, new Vector2(0f, 1f));
            Assert.AreEqual(view.x, corner.x, 1e-3f);
            Assert.AreEqual(view.y, corner.y, 1e-3f);
            // Acercar hacia el ratón: lo que había debajo sigue debajo.
            var mouse = new Vector2(600f, 300f);
            var under = MapMath.FromScreen(mouse, z4);
            var center = MapMath.CenterKeeping(fit, view, 6f, under, mouse);
            var z6 = MapMath.Zoomed(fit, view, 6f, center);
            var back = MapMath.ToScreen(under, z6);
            Assert.AreEqual(mouse.x, back.x, 0.5f);
            Assert.AreEqual(mouse.y, back.y, 0.5f);
        }

        [Test]
        public void EveryGangHasAMapColor()
        {
            foreach (var g in FactionCatalog.Gangs) Assert.Greater(FactionCatalog.MapColor(g).a, 0f, g.ToString());
            Assert.AreEqual(0f, FactionCatalog.MapColor(Faction.None).a);
        }
    }
}
