using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>Las piezas de las armas de fuego: qué arma acepta cada una, qué cambian al disparar y cómo se compran y venden.</summary>
    public class WeaponPartsTests
    {
        static ItemStack Weapon(string id) => new ItemStack { Id = id, Count = 1 };

        [Test]
        public void MountingAPieceTheWeaponDoesNotAccept_Fails()
        {
            var revolver = Weapon(ItemCatalog.Revolver);
            Assert.IsFalse(WeaponParts.TryMount(ref revolver, ItemCatalog.PartSuppressor), "el revólver no se silencia");
            Assert.IsNull(revolver.Mod(WeaponSlot.Muzzle));
            var shotgun = Weapon(ItemCatalog.Shotgun);
            Assert.IsFalse(WeaponParts.TryMount(ref shotgun, ItemCatalog.PartLongMag), "dos cañones, sin cargador");
            Assert.IsFalse(WeaponParts.TryMount(ref shotgun, ItemCatalog.Ammo9mm), "lo que no es una pieza no se monta");

            var pistol = Weapon(ItemCatalog.Pistol);
            Assert.IsTrue(WeaponParts.TryMount(ref pistol, ItemCatalog.PartSuppressor));
            Assert.AreEqual(ItemCatalog.PartSuppressor, pistol.Mod(WeaponSlot.Muzzle), "va en su hueco");
            Assert.IsFalse(WeaponParts.CanMount(ItemCatalog.Pistol, ItemCatalog.PartStock), "la pistola no tiene culata");
            Assert.IsTrue(WeaponParts.CanMount(ItemCatalog.Smg, ItemCatalog.PartStock));
        }

        [Test]
        public void EachPiece_ImprovesOneThing_AndWorsensAnother()
        {
            var smg = ItemCatalog.Get(ItemCatalog.Smg);
            ItemDef With(string part)
            {
                var s = Weapon(ItemCatalog.Smg);
                Assert.IsTrue(WeaponParts.TryMount(ref s, part), part);
                var e = WeaponParts.Effective(s);
                Assert.AreEqual(smg.Id, e.Id, "sigue siendo la misma arma");
                return e;
            }

            var longMag = With(ItemCatalog.PartLongMag);
            Assert.Greater(longMag.MagazineSize, smg.MagazineSize, "cargador largo: más balas");
            Assert.Greater(longMag.ReloadSeconds, smg.ReloadSeconds, "pero recarga más lenta");

            var suppressor = With(ItemCatalog.PartSuppressor);
            Assert.IsTrue(suppressor.Suppressed, "silenciador: se oye menos");
            Assert.Less(suppressor.Range, smg.Range, "pero menos alcance");

            var laser = With(ItemCatalog.PartLaser);
            Assert.Less(laser.HipSpreadScale, 1f, "láser: menos dispersión sin apuntar");
            Assert.IsTrue(laser.Laser, "pero de noche se ve el haz");

            var dot = With(ItemCatalog.PartRedDot);
            Assert.Less(dot.AimSpreadScale, 1f, "mira: más precisión apuntando");
            Assert.Less(dot.AimFovScale, 1f, "y la cámara se acerca");
            Assert.Greater(dot.AimSeconds, smg.AimSeconds, "pero tarda más en apuntar");

            var stock = With(ItemCatalog.PartStock);
            Assert.Less(stock.Recoil, smg.Recoil, "culata: menos retroceso");
            Assert.Less(stock.Bloom, smg.Bloom, "también en ráfaga");
            Assert.Greater(stock.DrawSeconds, smg.DrawSeconds, "pero tarda más en sacarla");

            Assert.AreEqual(30, smg.MagazineSize, "la definición de siempre no cambia");
            Assert.AreSame(smg, WeaponParts.Effective(Weapon(ItemCatalog.Smg)), "sin piezas, el arma de siempre");

            var pistol = Weapon(ItemCatalog.Pistol);
            WeaponParts.TryMount(ref pistol, ItemCatalog.PartLongMag);
            Assert.AreEqual(30, WeaponParts.Effective(pistol).MagazineSize, "la 9 mm con cargador largo lleva 30");
        }

        [Test]
        public void SpreadWithParts_LaserHelpsTheHip_RedDotNeedsToSettle()
        {
            var plain = ItemCatalog.Get(ItemCatalog.Pistol);
            var s = Weapon(ItemCatalog.Pistol);
            WeaponParts.TryMount(ref s, ItemCatalog.PartLaser);
            WeaponParts.TryMount(ref s, ItemCatalog.PartRedDot);
            var modded = WeaponParts.Effective(s);

            float hipPlain = CombatMath.PartSpread(plain, false, false, 0f, 0f);
            Assert.Less(CombatMath.PartSpread(modded, false, false, 0f, 0f), hipPlain, "sin apuntar, el láser cierra");
            float aimPlain = CombatMath.PartSpread(plain, true, true, 0f, 0f);
            Assert.Less(CombatMath.PartSpread(modded, true, true, 0f, 0f), aimPlain, "apuntando y asentado, la mira cierra");
            Assert.Greater(CombatMath.PartSpread(modded, true, false, 0f, 0f), aimPlain, "recién apuntada, todavía no");
        }

        [Test]
        public void LoosePieces_AreBoughtStoredAndSoldLikeItems()
        {
            Assert.AreEqual(100, ShopCatalog.ItemPrice(ItemCatalog.PartLaser));
            Assert.AreEqual(150, ShopCatalog.ItemPrice(ItemCatalog.PartLongMag));
            Assert.AreEqual(200, ShopCatalog.ItemPrice(ItemCatalog.PartRedDot));
            Assert.AreEqual(200, ShopCatalog.ItemPrice(ItemCatalog.PartStock));
            Assert.AreEqual(400, ShopCatalog.ItemPrice(ItemCatalog.PartSuppressor));
            Assert.AreEqual(20, ShopCatalog.FinishPrice(WeaponParts.TapeRed));
            Assert.AreEqual(300, ShopCatalog.FinishPrice(WeaponParts.Chrome));
            Assert.AreEqual(1000, ShopCatalog.FinishPrice(WeaponParts.Gold));

            var buy = new ShopItem(ItemCatalog.PartSuppressor, false, ShopCatalog.ItemPrice(ItemCatalog.PartSuppressor));
            Assert.IsNull(ShopCatalog.CanBuy(buy, 400, false, 1));
            Assert.IsNotNull(ShopCatalog.CanBuy(buy, 399, false, 1));

            var safe = new Stash(4);
            Assert.AreEqual(1, safe.Items.Add(ItemCatalog.PartSuppressor, 1));
            var back = Stash.Deserialize(safe.Serialize(), 4);
            Assert.AreEqual(1, back.Items.Count(ItemCatalog.PartSuppressor), "se guarda en la caja fuerte");

            var def = ItemCatalog.Get(ItemCatalog.PartSuppressor);
            Assert.AreEqual(ItemCategory.Weapons, def.Category);
            Assert.AreEqual(140, ShopCatalog.SellPrice(ItemCatalog.PartSuppressor), "la casa de empeños paga el 35 %");
            Assert.AreEqual(180, MarketMath.Offer(BuyerKind.Fence, def), "el perista, el 45 %, como por un arma");
        }
    }
}
