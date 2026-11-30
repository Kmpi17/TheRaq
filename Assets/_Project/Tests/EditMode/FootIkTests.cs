using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>IK de pies (<see cref="FootIk"/>): la pierna llega al objetivo y la rodilla sigue doblando hacia delante.</summary>
    public class FootIkTests
    {
        Transform hip, knee, ankle;

        [SetUp]
        public void BuildLeg()
        {
            // Como el esqueleto: cadera a 0.9 m, rodilla 0.44 m más abajo (un poco adelantada) y tobillo 0.4 m más abajo.
            hip = new GameObject("Cadera").transform;
            hip.position = new Vector3(0.1f, 0.9f, 0f);
            knee = new GameObject("Rodilla").transform;
            knee.SetParent(hip, false);
            knee.localPosition = new Vector3(0f, -0.44f, 0.03f);
            ankle = new GameObject("Tobillo").transform;
            ankle.SetParent(knee, false);
            ankle.localPosition = new Vector3(0f, -0.4f, -0.03f);
        }

        [TearDown]
        public void Clean() => Object.DestroyImmediate(hip.gameObject);

        [Test]
        public void AnkleReachesARaisedTarget()
        {
            var target = ankle.position + Vector3.up * 0.15f; // un bordillo de 15 cm
            FootIk.SolveLeg(hip, knee, ankle, target);
            Assert.That(Vector3.Distance(ankle.position, target), Is.LessThan(1e-3f));
        }

        [Test]
        public void KneeStillPointsForwardAfterBending()
        {
            var target = ankle.position + Vector3.up * 0.2f;
            FootIk.SolveLeg(hip, knee, ankle, target);
            var mid = (hip.position + ankle.position) * 0.5f;
            Assert.Greater(knee.position.z - mid.z, 0.05f, "la rodilla, por delante de la línea cadera–tobillo");
        }

        [Test]
        public void UnreachableTargetStretchesWithoutBreaking()
        {
            var target = ankle.position + Vector3.down * 0.5f;
            FootIk.SolveLeg(hip, knee, ankle, target);
            Assert.That(Vector3.Distance(hip.position, ankle.position), Is.EqualTo(0.84f).Within(0.01f), "la pierna, estirada");
            Assert.Less(Vector3.Angle(ankle.position - hip.position, target - hip.position), 1f, "y hacia el objetivo");
        }
    }
}
