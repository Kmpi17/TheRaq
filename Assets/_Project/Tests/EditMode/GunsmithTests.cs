using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>El armero y la mesa de trabajo: qué se cobra, qué se gasta y qué no se puede en la mesa.</summary>
    public class GunsmithTests
    {
        static Inventory WithPistol(out int slot)
        {
            var items = new Inventory();
            items.Add(ItemCatalog.Pistol, 1);
            slot = items.WeaponSlots()[0];
            return items;
        }

        static ItemStack Draft(Inventory items, int slot, string part)
        {
            var d = items[slot];
            Assert.IsTrue(WeaponParts.TryMount(ref d, part), part);
            return d;
        }

        [Test]
        public void Gunsmith_ChargesForPiecesAndFinishes_ButNotForPiecesYouCarry()
        {
            var items = WithPistol(out int slot);
            int paid = 0;
            bool Pay(int amount) { paid += amount; return true; }

            var draft = Draft(items, slot, ItemCatalog.PartSuppressor);
            draft.Metal = WeaponParts.Gold;
            var quote = GunsmithMath.Quote(items[slot], draft, items, GunsmithMode.Gunsmith);
            Assert.IsTrue(quote.Ok);
            Assert.AreEqual(ShopCatalog.ItemPrice(ItemCatalog.PartSuppressor) + ShopCatalog.FinishPrice(WeaponParts.Gold), quote.Cost);
            Assert.IsNull(GunsmithMath.Apply(items, slot, draft, GunsmithMode.Gunsmith, Pay));
            Assert.AreEqual(quote.Cost, paid);
            Assert.AreEqual(ItemCatalog.PartSuppressor, items[slot].Mod(WeaponSlot.Muzzle));
            Assert.AreEqual(WeaponParts.Gold, items[slot].Metal);

            // Una pieza que llevas suelta no se cobra: se gasta.
            items.Add(ItemCatalog.PartLaser, 1);
            paid = 0;
            var laser = Draft(items, slot, ItemCatalog.PartLaser);
            Assert.AreEqual(0, GunsmithMath.Quote(items[slot], laser, items, GunsmithMode.Gunsmith).Cost);
            Assert.IsNull(GunsmithMath.Apply(items, slot, laser, GunsmithMode.Gunsmith, Pay));
            Assert.AreEqual(0, paid);
            Assert.AreEqual(0, items.Count(ItemCatalog.PartLaser), "la pieza suelta pasa al arma");

            // Quitar una pieza la devuelve al inventario.
            var bare = items[slot].WithMod(WeaponSlot.Muzzle, null);
            Assert.IsNull(GunsmithMath.Apply(items, slot, bare, GunsmithMode.Gunsmith, Pay));
            Assert.AreEqual(1, items.Count(ItemCatalog.PartSuppressor));
            Assert.AreEqual(0, paid);

            // Sin dinero no se monta.
            var stock = items[slot];
            stock.Tape = WeaponParts.TapeRed;
            Assert.IsNotNull(GunsmithMath.Apply(items, slot, stock, GunsmithMode.Gunsmith, _ => false));
            Assert.IsNull(items[slot].Tape);
        }

        [Test]
        public void Workbench_OnlyMountsPiecesYouHave_NoFinishes_AndIsFree()
        {
            var items = WithPistol(out int slot);
            var suppressed = Draft(items, slot, ItemCatalog.PartSuppressor);
            Assert.IsFalse(GunsmithMath.Quote(items[slot], suppressed, items, GunsmithMode.Workbench).Ok, "no la tienes");

            items.Add(ItemCatalog.PartSuppressor, 1);
            bool charged = false;
            Assert.IsNull(GunsmithMath.Apply(items, slot, suppressed, GunsmithMode.Workbench, _ => charged = true));
            Assert.IsFalse(charged, "la mesa no cobra");
            Assert.AreEqual(ItemCatalog.PartSuppressor, items[slot].Mod(WeaponSlot.Muzzle));

            var gold = items[slot];
            gold.Metal = WeaponParts.Gold;
            Assert.IsFalse(GunsmithMath.Quote(items[slot], gold, items, GunsmithMode.Workbench).Ok, "los acabados, solo en el armero");
        }

        [Test]
        public void Cleaning_Costs25AtTheGunsmith_AndNothingAtTheWorkbench()
        {
            foreach (var mode in new[] { GunsmithMode.Gunsmith, GunsmithMode.Workbench })
            {
                var items = WithPistol(out int slot);
                var dirty = items[slot];
                dirty.Dirt = 0.8f;
                items.SetWeaponState(slot, dirty);
                int paid = 0;
                Assert.IsNull(GunsmithMath.Clean(items, slot, mode, a => { paid += a; return true; }), mode.ToString());
                Assert.AreEqual(0f, items[slot].Dirt);
                Assert.AreEqual(mode == GunsmithMode.Gunsmith ? WeaponParts.CleanPrice : 0, paid, mode.ToString());
            }
        }

        [Test]
        public void TakingOffTheLongMag_PocketsTheRoundsThatNoLongerFit()
        {
            var items = WithPistol(out int slot);
            var full = Draft(items, slot, ItemCatalog.PartLongMag);
            full.Rounds = WeaponParts.PistolLongMagSize;
            items.SetWeaponState(slot, full);
            var plain = items[slot].WithMod(WeaponSlot.Magazine, null);
            Assert.IsNull(GunsmithMath.Apply(items, slot, plain, GunsmithMode.Gunsmith, _ => true));
            int size = ItemCatalog.Get(ItemCatalog.Pistol).MagazineSize;
            Assert.AreEqual(size, items[slot].Rounds);
            Assert.AreEqual(WeaponParts.PistolLongMagSize - size, items.Count(ItemCatalog.Ammo9mm));
            Assert.AreEqual(1, items.Count(ItemCatalog.PartLongMag));
        }
    }
}
