using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Clips hechos a mano en Blender (fase 3 del plan de animaciones, 2026-12-14): la cojera carga menos rato en la pierna
    /// herida, la derecha cojea como la izquierda espejada, y los que usa el juego por su nombre están horneados.
    /// </summary>
    public class HandmadeClipTests
    {
        [TestCase("Injured Walk", true)]
        [TestCase("Injured Run", true)]
        [TestCase("Car Door Pull", false)]
        [TestCase("Smoking", false)]
        [TestCase("Leaning Wall", true)]
        [TestCase("Talking", true)]
        [TestCase("Talking (1)", true)]
        public void ClipIsBakedWithItsLoopMode(string name, bool loop)
        {
            var clip = JointClips.Get(name);
            Assert.IsNotNull(clip, $"Falta {name}: hornear animaciones.");
            Assert.AreEqual(loop, clip.loop);
        }

        [Test]
        public void DoorPullLastsWhatOpeningTheDoorTakes()
            => Assert.AreEqual(VehicleEntry.OpenSeconds, JointClips.Get("Car Door Pull").length, 0.02f);

        [Test]
        public void LimpClipTakesOverWithTheWound()
        {
            Assert.AreEqual(0f, ClipLocomotion.LimpClipWeight(0.1f), 1e-4f, "un rasguño no cojea");
            Assert.AreEqual(1f, ClipLocomotion.LimpClipWeight(0.8f), 1e-4f, "con la pierna destrozada, entero");
        }

        [TestCase(-1, 1f)]
        [TestCase(1, 1f)]
        [TestCase(1, 2.4f)]
        public void TrunkLeansOverTheInjuredLeg(int side, float speed)
        {
            var clips = new ClipLocomotion();
            float lean = 0f;
            for (int i = 0; i < 300; i++)
            {
                clips.Update(Vector3.forward, speed, 0f, 0f, false, 0.9f, side, 1f / 60f);
                if (i < 100) continue; // ya mezclado
                var up = clips.Pose.Rot[(int)Bone.Pelvis] * clips.Pose.Rot[(int)Bone.Spine] * Vector3.up;
                if (Mathf.Abs(up.x) > Mathf.Abs(lean)) lean = up.x;
            }
            Assert.Greater(lean * side, 0.1f, "el tronco se echa hacia la pierna herida");
        }
    }
}
