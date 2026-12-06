using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>El silenciador: el disparo se oye a 12 m en vez de 45 y el detector de disparos no lo coge.</summary>
    public class SuppressorTests
    {
        GameObject shooter;

        [SetUp]
        public void SetUp() => shooter = new GameObject("TiradorDePrueba");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(shooter);

        [Test]
        public void SuppressedShot_HeardAtTenMetres_NotAtTwenty()
        {
            var at = new Vector3(5000f, 0f, 5000f); // lejos de los avisos de otros tests
            NpcAlerts.Gunshot(at, shooter, null, suppressed: true);
            Assert.IsTrue(NpcAlerts.Heard(at + Vector3.right * 10f, 1f, null, out var near), "a 10 m se oye");
            Assert.IsTrue(near.Gunshot && near.Suppressed);
            Assert.IsFalse(NpcAlerts.Heard(at + Vector3.right * 20f, 1f, null, out _), "a 20 m no");

            var loud = new Vector3(-5000f, 0f, 5000f);
            NpcAlerts.Gunshot(loud, shooter, null);
            Assert.IsTrue(NpcAlerts.Heard(loud + Vector3.right * 20f, 1f, null, out var far), "sin silenciador, a 20 m sí");
            Assert.IsFalse(far.Suppressed);
        }

        [Test]
        public void GunshotDetector_IgnoresSuppressedShots()
        {
            var inZone = Vector3.zero; // la manzana central tiene detector
            Assert.IsTrue(PoliceMath.HasGunshotDetector(inZone));
            Assert.IsTrue(PoliceMath.DetectorTriggers(new NpcAlert { Position = inZone, Gunshot = true }), "sin silenciador, avisa");
            Assert.IsFalse(PoliceMath.DetectorTriggers(new NpcAlert { Position = inZone, Gunshot = true, Suppressed = true }), "con silenciador, no");
            Assert.IsFalse(PoliceMath.DetectorTriggers(new NpcAlert { Position = inZone, Radius = 25f }), "un golpe o un ruido no es un disparo");
        }
    }
}
