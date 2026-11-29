using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>La cama del piso (dormir 8 h, curarse, guardar) y cargar una partida en la escena real.</summary>
    [Explicit("Escena real: se lanza a mano")]
    public class SaveGamePlayTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator BedSleepsHealsAndLoadRestoresThePlayer()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var player = GameObject.FindWithTag("Player");
            var bed = Object.FindAnyObjectByType<Bed>();
            Assert.IsNotNull(bed, "hay cama en el piso (regenera la escena)");
            var weather = WeatherSystem.Instance;
            weather.SetHour(23f);
            var health = player.GetComponent<Health>();
            health.TakeDamage(new DamageInfo { Amount = 40f, Point = player.transform.position + Vector3.up });
            Assert.Less(health.Pool.Current, health.Pool.Max);
            int day = Bed.Day;

            Assert.IsFalse(bed.SleepNow(player), "en los tests no se guarda");
            Assert.AreEqual(7f, weather.Hour, 0.01f, "8 h después");
            Assert.AreEqual(day + 1, Bed.Day, "nuevo día");
            Assert.AreEqual(health.Pool.Max, health.Pool.Current, 0.01f, "curado");

            var data = new SaveData { Money = 999, Hour = 15f, Day = 5, Equipped = ItemCatalog.Pistol };
            data.Items.Add((ItemCatalog.Pistol, 1));
            data.Items.Add((ItemCatalog.Wings, 3));
            data.Magazines[ItemCatalog.Pistol] = 4;
            Bed.Apply(data, player);
            var inv = player.GetComponent<PlayerInventory>();
            Assert.AreEqual(999, inv.Money);
            Assert.AreEqual(3, inv.Items.Count(ItemCatalog.Wings));
            Assert.AreEqual(4, inv.Magazine(ItemCatalog.Pistol));
            Assert.AreEqual(ItemCatalog.Pistol, inv.EquippedId);
            Assert.AreEqual(15f, weather.Hour, 0.01f);
            Assert.AreEqual(5, Bed.Day);
        }
    }
}
