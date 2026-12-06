using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>Datos propios de cada arma (piezas, acabado, suciedad, balas) en el inventario, la caja fuerte y la partida.</summary>
    public class WeaponStateTests
    {
        static ItemStack ModdedPistol() => new ItemStack
        {
            Id = ItemCatalog.Pistol, Count = 1, Rounds = 9, Dirt = 0.4f, Metal = "oro", Tape = "roja",
        }.WithMod(WeaponSlot.Muzzle, "silenciador").WithMod(WeaponSlot.Side, "laser");

        [Test]
        public void TwoWeaponsOfTheSameKind_KeepTheirOwnData()
        {
            var inv = new Inventory(6);
            Assert.AreEqual(1, inv.AddStack(ModdedPistol(), out int a));
            Assert.AreEqual(1, inv.AddStack(new ItemStack { Id = ItemCatalog.Pistol, Count = 1, Rounds = 3 }, out int b));
            Assert.AreNotEqual(a, b, "cada arma en su casilla");
            CollectionAssert.AreEqual(new[] { a, b }, inv.WeaponSlots());

            Assert.AreEqual("silenciador", inv[a].Mod(WeaponSlot.Muzzle));
            Assert.AreEqual("laser", inv[a].Mod(WeaponSlot.Side));
            Assert.IsNull(inv[b].Mod(WeaponSlot.Muzzle), "la otra pistola sigue de serie");
            Assert.AreEqual(9, inv[a].Rounds);
            Assert.AreEqual(3, inv[b].Rounds);
            Assert.AreEqual(0.4f, inv[a].Dirt, 1e-4f);
            Assert.AreEqual(0f, inv[b].Dirt);

            var cleaned = inv[a];
            cleaned.Dirt = 0f;
            inv.SetWeaponState(a, cleaned);
            Assert.AreEqual(0f, inv[a].Dirt);
            Assert.AreEqual("oro", inv[a].Metal, "cambiar un dato no borra los demás");
        }

        [Test]
        public void Mods_OnePiecePerSlot_AndRemovable()
        {
            var s = ModdedPistol().WithMod(WeaponSlot.Muzzle, "otro_silenciador");
            Assert.AreEqual("otro_silenciador", s.Mod(WeaponSlot.Muzzle), "el hueco se sustituye, no se duplica");
            s = s.WithMod(WeaponSlot.Muzzle, null).WithMod(WeaponSlot.Side, null);
            Assert.IsNull(s.Mod(WeaponSlot.Muzzle));
            Assert.IsNull(s.Mods, "sin piezas queda de serie");
        }

        [Test]
        public void Encode_RoundTripsWeapons_AndReadsTheOldFormat()
        {
            var original = ModdedPistol();
            Assert.IsTrue(WeaponState.TryDecode(WeaponState.Encode(original), out var back, out bool fields));
            Assert.IsTrue(fields);
            Assert.AreEqual(original.Id, back.Id);
            Assert.AreEqual(original.Rounds, back.Rounds);
            Assert.AreEqual(original.Dirt, back.Dirt, 1e-3f);
            Assert.AreEqual(original.Metal, back.Metal);
            Assert.AreEqual(original.Tape, back.Tape);
            Assert.AreEqual(original.Mods, back.Mods);

            Assert.IsTrue(WeaponState.TryDecode("pistola:1", out var old, out fields), "formato de antes");
            Assert.IsFalse(fields);
            Assert.AreEqual(0, old.Rounds);
            Assert.IsNull(old.Mods);
            Assert.AreEqual("municion_9mm:36", WeaponState.Encode(new ItemStack { Id = ItemCatalog.Ammo9mm, Count = 36 }), "lo que no es arma, igual que antes");
            Assert.IsFalse(WeaponState.TryDecode("pistola:x", out _, out _));
        }

        [Test]
        public void SaveData_KeepsEachWeapon_AndTheOneInHand()
        {
            var d = new SaveData { Equipped = ItemCatalog.Pistol, EquippedIndex = 1 };
            d.Items.Add((ItemCatalog.Pistol, 1));
            d.Items.Add((ItemCatalog.Pistol, 1));
            d.WeaponStates.Add(ModdedPistol());
            d.WeaponStates.Add(new ItemStack { Id = ItemCatalog.Pistol, Count = 1, Rounds = 2, Dirt = 0.9f });
            var back = SaveData.Deserialize(d.Serialize());
            Assert.AreEqual(2, back.WeaponStates.Count);
            Assert.AreEqual("silenciador", back.WeaponStates[0].Mod(WeaponSlot.Muzzle));
            Assert.AreEqual(9, back.WeaponStates[0].Rounds);
            Assert.AreEqual(2, back.WeaponStates[1].Rounds);
            Assert.AreEqual(0.9f, back.WeaponStates[1].Dirt, 1e-3f);
            Assert.AreEqual(1, back.EquippedIndex);

            var old = SaveData.Deserialize("dinero=10\nobjetos=pistola:1,\ncargadores=pistola:7,\narma=pistola\n");
            Assert.AreEqual(0, old.WeaponStates.Count, "una partida de antes no trae datos de arma");
            Assert.AreEqual(7, old.Magazines[ItemCatalog.Pistol]);
            Assert.AreEqual(0, old.EquippedIndex);
        }

        [Test]
        public void Stash_KeepsWeaponData_WhenStoredAndSaved()
        {
            var from = new Inventory(4);
            from.AddStack(ModdedPistol());
            var safe = new Stash(8);
            Assert.AreEqual(1, Stash.Transfer(from, 0, safe.Items));
            Assert.AreEqual("silenciador", safe.Items[0].Mod(WeaponSlot.Muzzle), "pasa a la caja fuerte con sus piezas");

            var back = Stash.Deserialize(safe.Serialize(), 8);
            Assert.AreEqual("oro", back.Items[0].Metal);
            Assert.AreEqual(0.4f, back.Items[0].Dirt, 1e-3f);
            Assert.AreEqual("laser", back.Items[0].Mod(WeaponSlot.Side));
        }

        [Test]
        public void OldSaveWithTheLongMagPistol_LoadsA9mmWithTheLongMag()
        {
            var d = SaveData.Deserialize("dinero=10\nobjetos=pistola:1,pistola_cargador_largo:1,\ncargadores=pistola:7,pistola_cargador_largo:25,\narma=pistola_cargador_largo\n");
            CollectionAssert.AreEqual(new[] { (ItemCatalog.Pistol, 1), (ItemCatalog.Pistol, 1) }, d.Items);
            Assert.AreEqual(2, d.WeaponStates.Count);
            Assert.IsNull(d.WeaponStates[0].Mods, "la pistola de siempre sigue de serie");
            Assert.AreEqual(7, d.WeaponStates[0].Rounds);
            Assert.AreEqual(ItemCatalog.PartLongMag, d.WeaponStates[1].Mod(WeaponSlot.Magazine), "la vieja pasa a 9 mm con cargador largo");
            Assert.AreEqual(25, d.WeaponStates[1].Rounds, "con sus balas");
            Assert.AreEqual(ItemCatalog.Pistol, d.Equipped);
            Assert.AreEqual(1, d.EquippedIndex, "en la mano, la convertida");

            var safe = Stash.Deserialize("dinero=0;pistola_cargador_largo:1,", 4);
            Assert.AreEqual(ItemCatalog.Pistol, safe.Items[0].Id, "también en la caja fuerte y el almacén");
            Assert.AreEqual(ItemCatalog.PartLongMag, safe.Items[0].Mod(WeaponSlot.Magazine));
        }
    }
}
