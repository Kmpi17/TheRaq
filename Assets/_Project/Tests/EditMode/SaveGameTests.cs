using NUnit.Framework;

namespace GTAChiraq.Tests
{
    public class SaveGameTests
    {
        [Test]
        public void SaveData_RoundTrips()
        {
            var d = new SaveData { Money = 735, Equipped = ItemCatalog.Pistol, Hour = 22.5f, Armor = 40f, Day = 3 };
            d.Items.Add((ItemCatalog.Pistol, 1));
            d.Items.Add((ItemCatalog.Ammo9mm, 24));
            d.Magazines[ItemCatalog.Pistol] = 7;
            var back = SaveData.Deserialize(d.Serialize());
            Assert.AreEqual(735, back.Money);
            Assert.AreEqual(2, back.Items.Count);
            Assert.AreEqual((ItemCatalog.Ammo9mm, 24), back.Items[1]);
            Assert.AreEqual(7, back.Magazines[ItemCatalog.Pistol]);
            Assert.AreEqual(ItemCatalog.Pistol, back.Equipped);
            Assert.AreEqual(22.5f, back.Hour, 1e-3f);
            Assert.AreEqual(40f, back.Armor, 1e-3f);
            Assert.AreEqual(3, back.Day);
        }

        [TestCase(ItemCatalog.Chicken)]
        [TestCase(ItemCatalog.Pizza)]
        public void SaveData_KeepsTheNewFood(string id)
        {
            var d = new SaveData();
            d.Items.Add((id, 3));
            Assert.AreEqual((id, 3), SaveData.Deserialize(d.Serialize()).Items[0]);
        }

        [Test]
        public void SaveData_IgnoresBrokenText()
        {
            Assert.IsNull(SaveData.Deserialize(""));
            Assert.IsNull(SaveData.Deserialize("basura sin igual"));
            var d = SaveData.Deserialize("dinero=-5\nobjetos=alitas:x,botiquin:2,:3\nhora=abc\narma=\n");
            Assert.AreEqual(0, d.Money, "nunca negativo");
            Assert.AreEqual(1, d.Items.Count);
            Assert.AreEqual(9f, d.Hour, "hora rota: la de por defecto");
            Assert.IsNull(d.Equipped);
        }

        [Test]
        public void Sleeping_EightHours_CanStartANewDay()
        {
            Assert.AreEqual(7f, SaveData.WakeHour(23f, out bool next), 1e-3f);
            Assert.IsTrue(next);
            Assert.AreEqual(18f, SaveData.WakeHour(10f, out next), 1e-3f);
            Assert.IsFalse(next);
        }
    }
}
