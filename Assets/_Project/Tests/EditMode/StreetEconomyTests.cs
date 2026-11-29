using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// La calle (2026-11-29): esquinas, venta y crew (<see cref="StreetMath"/>, <see cref="TurfSystem"/>), el sonido de
    /// cada arma, las armas de mano de los NPC y la espera en el semáforo.
    /// </summary>
    public class StreetEconomyTests
    {
        [TearDown]
        public void TearDown() => TurfSystem.Restore("");

        [Test]
        public void CaptureNeedsPresenceAndNoDefenders()
        {
            Assert.AreEqual(1f, StreetMath.CaptureProgress(0f, 1f, true, true));
            Assert.AreEqual(0f, StreetMath.CaptureProgress(0f, 1f, true, false), "con defensores no avanza");
            Assert.AreEqual(9f, StreetMath.CaptureProgress(10f, 2f, false, true), "sin ti baja a la mitad de ritmo");
            Assert.AreEqual(StreetMath.CaptureSeconds, StreetMath.CaptureProgress(StreetMath.CaptureSeconds, 5f, true, true));
        }

        [Test]
        public void AttacksComeSoonerWithMoreCorners()
        {
            Assert.AreEqual(360f, StreetMath.NextAttackDelay(0f, 1), 0.01f);
            Assert.AreEqual(600f, StreetMath.NextAttackDelay(1f, 1), 0.01f);
            Assert.Less(StreetMath.NextAttackDelay(0.5f, 4), StreetMath.NextAttackDelay(0.5f, 1));
            Assert.That(StreetMath.AttackersFor(0f), Is.EqualTo(3));
            Assert.That(StreetMath.AttackersFor(0.9f), Is.EqualTo(4));
        }

        [Test]
        public void CornerNamesAreReadable()
        {
            Assert.AreEqual("Aparcamiento P2", StreetMath.PrettyName("AparcamientoP2"));
            Assert.AreEqual("Esquina Licores", StreetMath.PrettyName("EsquinaLicores"));
            Assert.AreEqual("", StreetMath.PrettyName(null));
        }

        [Test]
        public void DealingPaysMoreThanItCostsAndMoreAtNight()
        {
            foreach (var id in new[] { ItemCatalog.Weed, ItemCatalog.Pills })
            {
                Assert.IsNotNull(ItemCatalog.Get(id));
                Assert.AreEqual(ItemKind.Goods, ItemCatalog.Get(id).Kind);
                int cost = StreetMath.SupplierPrice(id);
                Assert.Greater(StreetMath.SalePrice(id, false, 0f) * StreetMath.SupplierLot, cost, $"{id}: vender el lote deja beneficio");
                Assert.Greater(StreetMath.SalePrice(id, true, 0.5f), StreetMath.SalePrice(id, false, 0.5f));
            }
            Assert.AreEqual(20, StreetMath.SalePrice(ItemCatalog.Weed, false, 0f));
            Assert.AreEqual(60, StreetMath.SalePrice(ItemCatalog.Pills, false, 1f));
            Assert.Less(StreetMath.BuyerInterval(true, 3, 0.5f), StreetMath.BuyerInterval(false, 0, 0.5f));
            Assert.Greater(StreetMath.RivalHeatChance(true), StreetMath.RivalHeatChance(false));
        }

        [Test]
        public void CrewSlotsFollowRank()
        {
            Assert.AreEqual(0, StreetMath.CrewSlots(0));
            Assert.AreEqual(1, StreetMath.CrewSlots(1), "«Del bloque»: uno");
            Assert.AreEqual(2, StreetMath.CrewSlots(2), "«Conocido en el barrio»: dos");
            Assert.AreEqual(3, StreetMath.CrewSlots(5));
            Assert.AreNotEqual(StreetMath.CrewName(0), StreetMath.CrewName(1));
        }

        [Test]
        public void CornerOwnersRoundTrip()
        {
            TurfSystem.Restore("EsquinaLicores:1,AparcamientoP2:4,");
            Assert.AreEqual(Faction.AshBlock, TurfSystem.Overrides["EsquinaLicores"]);
            Assert.AreEqual(Faction.Dunmore, TurfSystem.Overrides["AparcamientoP2"]);
            string text = TurfSystem.Serialize();
            TurfSystem.Restore(text);
            Assert.AreEqual(2, TurfSystem.Overrides.Count);
            TurfSystem.Restore("basura,:,x:y,");
            Assert.AreEqual(0, TurfSystem.Overrides.Count, "lo que no se entiende se ignora");
        }

        [Test]
        public void SaveKeepsCorners()
        {
            var d = new SaveData { Corners = "EsquinaLicores:1," };
            var back = SaveData.Deserialize(d.Serialize());
            Assert.AreEqual("EsquinaLicores:1,", back.Corners);
        }

        [Test]
        public void EachGunSoundsDifferent()
        {
            var ids = new[] { ItemCatalog.Pistol, ItemCatalog.Revolver, ItemCatalog.AkPistol, ItemCatalog.Shotgun };
            for (int i = 0; i < ids.Length; i++)
                for (int j = i + 1; j < ids.Length; j++)
                    Assert.AreNotEqual(GunshotSound.For(ids[i]).Seed, GunshotSound.For(ids[j]).Seed, $"{ids[i]} y {ids[j]}");
        }

        [Test]
        public void NpcMeleeAndCrossing()
        {
            Assert.AreEqual(ItemCatalog.Bat, NpcMath.RollMelee(0.1f));
            Assert.AreEqual(ItemCatalog.Knife, NpcMath.RollMelee(0.3f));
            Assert.AreEqual(ItemCatalog.Bottle, NpcMath.RollMelee(0.5f));
            Assert.IsNull(NpcMath.RollMelee(0.9f), "muchos van sin nada");
            Assert.IsTrue(NpcMath.CrossesAlongX(new Vector3(3f, 0f, 1f)));
            Assert.IsFalse(NpcMath.CrossesAlongX(new Vector3(0.5f, 0f, -2f)));
        }
    }
}
