using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    public class DriveByTests
    {
        [Test]
        public void DriveBy_OnlyThroughTheWindows()
        {
            var fwd = Vector3.forward;
            Assert.IsFalse(CombatMath.DriveByAllowed(fwd, fwd), "por el parabrisas no");
            Assert.IsFalse(CombatMath.DriveByAllowed(new Vector3(0.3f, 0f, 1f), fwd), "casi de frente tampoco");
            Assert.IsTrue(CombatMath.DriveByAllowed(Vector3.right, fwd), "ventanilla derecha");
            Assert.IsTrue(CombatMath.DriveByAllowed(Vector3.left, fwd), "ventanilla izquierda");
            Assert.IsTrue(CombatMath.DriveByAllowed(Vector3.back, fwd), "hacia atrás");
        }

        [Test]
        public void DriveBy_SpreadGrowsWithSpeedButIsCapped()
        {
            float still = CombatMath.DriveBySpread(1f, 0f, 0f);
            float slow = CombatMath.DriveBySpread(1f, 8f, 0f);
            Assert.Greater(slow, still);
            Assert.AreEqual(CombatMath.DriveBySpread(1f, 20f, 0f), CombatMath.DriveBySpread(1f, 45f, 0f), 1e-4f);
            Assert.Greater(still, CombatMath.Spread(1f, true, 0f, 0f), "algo peor que apuntando a pie quieto");
        }
    }
}
