using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>El inventario del jugador con dos armas iguales: cada una con su cargador, y la partida que lo devuelve.</summary>
    public class PlayerInventoryPlayTests
    {
        GameObject player;

        [TearDown]
        public void TearDown()
        {
            if (player) Object.Destroy(player);
        }

        PlayerInventory MakeInventory()
        {
            player = new GameObject("JugadorDePrueba");
            return player.AddComponent<PlayerInventory>();
        }

        [UnityTest]
        public IEnumerator TwoPistols_DoNotShareTheirMagazine()
        {
            var inv = MakeInventory();
            yield return null;
            int first = inv.Items.FirstSlotOf(ItemCatalog.Pistol);
            Assert.AreEqual(1, inv.Pickup(new ItemStack { Id = ItemCatalog.Pistol, Count = 1 }, out int second));
            Assert.AreEqual(ItemCatalog.Get(ItemCatalog.Pistol).MagazineSize, inv.MagazineAt(first), "la inicial viene cargada");
            Assert.AreEqual(0, inv.MagazineAt(second), "la recogida, vacía");

            inv.EquipSlot(first);
            inv.SetMagazine(ItemCatalog.Pistol, 5); // dispara con la que lleva en la mano
            Assert.AreEqual(5, inv.MagazineAt(first));
            Assert.AreEqual(0, inv.MagazineAt(second), "disparar una no gasta las balas de la otra");

            inv.Cycle(1);
            Assert.AreEqual(second, inv.EquippedSlot, "la rueda pasa a la otra pistola, no a los puños");
            Assert.AreEqual(0, inv.Magazine(ItemCatalog.Pistol), "y su cargador es el suyo");
            inv.Reload(ItemCatalog.Pistol);
            Assert.AreEqual(ItemCatalog.Get(ItemCatalog.Pistol).MagazineSize, inv.MagazineAt(second));
            Assert.AreEqual(5, inv.MagazineAt(first));
        }

        [UnityTest]
        public IEnumerator TheNewFood_HealsWhenEaten([Values(ItemCatalog.Chicken, ItemCatalog.Pizza)] string food)
        {
            player = new GameObject("JugadorDePrueba");
            var health = player.AddComponent<Health>();
            var inv = player.AddComponent<PlayerInventory>();
            yield return null;
            inv.Pickup(food, 2);
            Assert.IsFalse(inv.Use(inv.Items.FirstSlotOf(food)), "sin hacer falta no se gasta");
            health.Pool.Damage(50f);
            float before = health.Pool.Current;
            Assert.IsTrue(inv.Use(inv.Items.FirstSlotOf(food)));
            Assert.AreEqual(before + ItemCatalog.Get(food).Heal, health.Pool.Current, 1e-3f);
            Assert.AreEqual(1, inv.Items.Count(food));
        }

        [UnityTest]
        public IEnumerator Restore_GivesEachWeaponItsData_AndReadsOldSaves()
        {
            var inv = MakeInventory();
            yield return null;
            var d = new SaveData { Equipped = ItemCatalog.Pistol, EquippedIndex = 1 };
            d.Items.Add((ItemCatalog.Pistol, 1));
            d.Items.Add((ItemCatalog.Pistol, 1));
            d.WeaponStates.Add(new ItemStack { Id = ItemCatalog.Pistol, Count = 1, Rounds = 4, Metal = "cromo" }.WithMod(WeaponSlot.Muzzle, "silenciador"));
            d.WeaponStates.Add(new ItemStack { Id = ItemCatalog.Pistol, Count = 1, Rounds = 11, Dirt = 0.5f });
            inv.Restore(SaveData.Deserialize(d.Serialize()));

            var slots = inv.Items.WeaponSlots();
            Assert.AreEqual(2, slots.Count);
            Assert.AreEqual(4, inv.MagazineAt(slots[0]));
            Assert.AreEqual("silenciador", inv.Items[slots[0]].Mod(WeaponSlot.Muzzle));
            Assert.AreEqual("cromo", inv.Items[slots[0]].Metal);
            Assert.AreEqual(11, inv.MagazineAt(slots[1]));
            Assert.AreEqual(0.5f, inv.Items[slots[1]].Dirt, 1e-3f);
            Assert.AreEqual(slots[1], inv.EquippedSlot, "en la mano, la misma pistola que al guardar");

            var saved = SaveGame.Capture(inv, null, 1);
            Assert.AreEqual(1, saved.EquippedIndex);
            Assert.AreEqual(2, saved.WeaponStates.Count);

            inv.Restore(SaveData.Deserialize("dinero=5\nobjetos=pistola:1,municion_9mm:12,\ncargadores=pistola:7,\narma=pistola\n"));
            int pistol = inv.Items.FirstSlotOf(ItemCatalog.Pistol);
            Assert.AreEqual(7, inv.MagazineAt(pistol), "partida de antes: el cargador por tipo pasa a su pistola");
            Assert.AreEqual(0f, inv.Items[pistol].Dirt);
            Assert.IsNull(inv.Items[pistol].Mods);
            Assert.AreEqual(pistol, inv.EquippedSlot);
            inv.Restore(SaveData.Deserialize("dinero=5\nobjetos=pistola_cargador_largo:1,\ncargadores=pistola_cargador_largo:25,\narma=pistola_cargador_largo\n"));
            int converted = inv.Items.FirstSlotOf(ItemCatalog.Pistol);
            Assert.GreaterOrEqual(converted, 0, "la pistola con cargador largo de antes llega como pistola 9 mm");
            Assert.AreEqual(ItemCatalog.PartLongMag, inv.Items[converted].Mod(WeaponSlot.Magazine));
            Assert.AreEqual(25, inv.MagazineAt(converted), "con sus 25 balas (caben 30)");
            Assert.AreEqual(converted, inv.EquippedSlot);
        }

        [UnityTest]
        public IEnumerator TheSupplier_BuysEveryPackageYouCarry()
        {
            var inv = MakeInventory();
            var phone = player.AddComponent<PlayerPhone>();
            yield return null;
            int money = inv.RealMoney;
            inv.Pickup(ItemCatalog.Package, 1);
            inv.Pickup(ItemCatalog.Package, 1);
            phone.SellPackages();
            Assert.AreEqual(money + 1600, inv.RealMoney);
            Assert.IsFalse(inv.Items.Has(ItemCatalog.Package));
            phone.SellPackages();
            Assert.AreEqual(money + 1600, inv.RealMoney, "sin paquetes no hay dinero");
        }

        [UnityTest]
        public IEnumerator UsingAPackage_OpensIt()
        {
            var inv = MakeInventory();
            yield return null;
            inv.Pickup(ItemCatalog.Package, 1);
            Assert.IsTrue(inv.Use(inv.Items.FirstSlotOf(ItemCatalog.Package)));
            Assert.IsFalse(inv.Items.Has(ItemCatalog.Package));
            Assert.AreEqual(40, inv.Items.Count(ItemCatalog.Weed));
        }

        [UnityTest]
        public IEnumerator StoringOrDroppingAWeapon_KeepsItsPieces_AndReturnsTheRounds()
        {
            var inv = MakeInventory();
            yield return null;
            int slot = inv.Items.FirstSlotOf(ItemCatalog.Pistol);
            inv.Items.SetWeaponState(slot, inv.Items[slot].WithMod(WeaponSlot.Muzzle, "silenciador"));
            inv.EquipSlot(slot);
            int ammo = inv.Items.Count(ItemCatalog.Ammo9mm);
            int rounds = inv.MagazineAt(slot);

            inv.UnloadForStorage(slot);
            Assert.AreEqual(ammo + rounds, inv.Items.Count(ItemCatalog.Ammo9mm), "las balas del cargador se quedan contigo");
            Assert.AreEqual(-1, inv.EquippedSlot);
            Assert.AreEqual("silenciador", inv.Items[slot].Mod(WeaponSlot.Muzzle), "las piezas siguen en el arma");

            var stored = inv.Items[slot];
            inv.Items.RemoveAt(slot, 1);
            Assert.AreEqual(1, inv.Pickup(stored, out int back), "sacarla de la caja fuerte o recogerla del suelo");
            Assert.AreEqual("silenciador", inv.Items[back].Mod(WeaponSlot.Muzzle), "vuelve con sus piezas");

            inv.EquipSlot(back);
            inv.Drop(back);
            Assert.AreEqual(-1, inv.EquippedSlot);
            Assert.IsFalse(inv.Items.Has(ItemCatalog.Pistol));
            var dropped = System.Array.Find(Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None), p => p.ItemId == ItemCatalog.Pistol);
            Assert.IsNotNull(dropped, "la pistola queda en el suelo");
            Object.Destroy(dropped.gameObject);
        }
    }
}
