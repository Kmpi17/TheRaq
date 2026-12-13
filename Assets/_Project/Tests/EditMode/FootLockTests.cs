using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Bloqueo de pies (2026-12-13): quieto, el pie que pisa no se mueve aunque la pose cambie un poco; si la pose se va
    /// lejos, da un paso (levanta el pie) en lugar de arrastrarlo; si la animación lo levanta, lo sigue.
    /// </summary>
    public class FootLockTests
    {
        const float Dt = 1f / 60f;

        static Vector3 Run(FootLock foot, Vector3 animated, bool planted, float seconds, out float maxLift, bool allowStep = true)
        {
            var target = animated;
            maxLift = 0f;
            for (float t = 0f; t < seconds; t += Dt)
            {
                target = foot.Update(animated, planted, allowStep, Dt);
                maxLift = Mathf.Max(maxLift, target.y - animated.y);
            }
            return target;
        }

        [Test]
        public void PlantedFoot_StaysPut_WhenThePoseShiftsALittle()
        {
            var foot = new FootLock();
            Run(foot, new Vector3(0.2f, 0f, 0f), true, 0.1f, out _);
            var target = Run(foot, new Vector3(0.2f + FootLock.StepAt * 0.8f, 0f, 0.02f), true, 0.5f, out float lift);
            Assert.AreEqual(0.2f, target.x, 1e-4f);
            Assert.AreEqual(0f, target.z, 1e-4f);
            Assert.AreEqual(0f, lift, 1e-4f);
        }

        [Test]
        public void PlantedFoot_StepsWithALift_WhenThePoseMovesAway()
        {
            var foot = new FootLock();
            Run(foot, new Vector3(0.2f, 0f, 0f), true, 0.1f, out _);
            var far = new Vector3(0.2f, 0f, FootLock.StepAt * 1.5f);
            var target = Run(foot, far, true, FootLock.StepSeconds + 0.1f, out float lift);
            Assert.Less(Vector3.Distance(target, far), 1e-3f, "acaba donde la pose");
            Assert.Greater(lift, FootLock.StepHeight * 0.8f, "levanta el pie");
            Assert.IsFalse(foot.Stepping);
        }

        [Test]
        public void Foot_WaitsItsTurn_WhenTheOtherIsStepping()
        {
            var foot = new FootLock();
            Run(foot, Vector3.zero, true, 0.1f, out _);
            var far = new Vector3(0f, 0f, FootLock.StepAt * 1.5f);
            var target = Run(foot, far, true, 0.3f, out _, allowStep: false);
            Assert.AreEqual(0f, target.z, 1e-4f, "no se mueve hasta que le toca");
        }

        [Test]
        public void LiftedOrFarFoot_FollowsTheAnimation()
        {
            var foot = new FootLock();
            Run(foot, Vector3.zero, true, 0.1f, out _);
            var swing = new Vector3(0.05f, 0.1f, 0.1f);
            Assert.AreEqual(swing, foot.Update(swing, false, true, Dt), "en el aire lo lleva la animación");
            var teleported = new Vector3(5f, 0f, 5f);
            foot.Update(Vector3.zero, true, true, Dt);
            Assert.AreEqual(teleported, foot.Update(teleported, true, true, Dt), "un salto grande (teletransporte) no se camina");
        }
    }
}
