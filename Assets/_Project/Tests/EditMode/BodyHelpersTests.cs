using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Los huesos auxiliares (<see cref="BodyHelpers"/>): dedos del pie y antebrazo.</summary>
    public class BodyHelpersTests
    {
        [TestCase(40f, 0.02f, 40f, TestName = "Al empujar, los dedos se quedan en el suelo")]
        [TestCase(40f, 0.30f, 0f, TestName = "En el aire, rectos")]
        [TestCase(-20f, 0.05f, 0f, TestName = "Al apoyar el talón, rectos")]
        [TestCase(80f, 0.02f, BodyHelpers.MaxToe, TestName = "No doblan más de lo que da un pie")]
        public void ToesStayFlatOnlyWhilePushing(float pitch, float ballHeight, float expected) =>
            Assert.AreEqual(expected, BodyHelpers.ToeBend(pitch, ballHeight), 0.01f);

        [TestCase(0f, 80f, 40f, TestName = "El antebrazo se lleva la mitad del giro de la mano")]
        [TestCase(60f, 0f, 0f, TestName = "Doblar la muñeca no retuerce el antebrazo")]
        [TestCase(0f, 350f, -5f, TestName = "Por el camino corto")]
        public void ForearmTakesHalfTheTwist(float bend, float twist, float expected)
        {
            var half = BodyHelpers.HalfTwist(Quaternion.Euler(bend, 0f, 0f) * Quaternion.Euler(0f, twist, 0f));
            Assert.AreEqual(expected, Mathf.DeltaAngle(0f, half.eulerAngles.y), 0.01f);
        }
    }
}
