using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>IK de brazo con la mano orientada (<see cref="ArmRig"/>) y agarres de las armas.</summary>
    public class ArmRigTests
    {
        static readonly Vector3 Shoulder = new(0.235f, 0.45f, 0f);
        const float Upper = 0.3f, Lower = 0.3f;

        static void Fk(Quaternion sh, Quaternion el, out Vector3 elbow, out Vector3 wrist)
        {
            elbow = Shoulder + sh * Vector3.down * Upper;
            wrist = elbow + sh * el * Vector3.down * Lower;
        }

        [Test]
        public void WristReachesAReachableTarget()
        {
            var target = new Vector3(0.12f, 0.45f, 0.45f);
            ArmRig.Solve(Shoulder, Upper, Lower, 1f, target, null, ArmRig.DefaultPole(1f), out var sh, out var el, out _);
            Fk(sh, el, out _, out var wrist);
            Assert.That(Vector3.Distance(wrist, target), Is.LessThan(1e-3f));
        }

        [Test]
        public void HandEndsWithTheRequestedRotation()
        {
            var target = new Vector3(0.1f, 0.4f, 0.42f);
            var hand = WeaponModels.GripPose(ItemCatalog.Pistol).rotation;
            ArmRig.Solve(Shoulder, Upper, Lower, 1f, target, hand, ArmRig.DefaultPole(1f), out var sh, out var el, out var hl);
            float angle = Quaternion.Angle(sh * el * hl, hand);
            Assert.That(angle, Is.LessThan(0.5f));
        }

        [Test]
        public void ForearmTwistsSoThePalmFacesTheGrip()
        {
            // Con la pistola, la palma de la derecha mira a la izquierda del arma (−X): el antebrazo se gira para eso y a
            // la muñeca le queda solo doblar (poco giro sobre el eje del antebrazo).
            var target = new Vector3(0.1f, 0.4f, 0.42f);
            var hand = WeaponModels.GripPose(ItemCatalog.Pistol).rotation;
            ArmRig.Solve(Shoulder, Upper, Lower, 1f, target, hand, ArmRig.DefaultPole(1f), out var sh, out var el, out var hl);
            var palmForearm = sh * el * ArmRig.RestPalm(1f);
            var palmHand = hand * ArmRig.RestPalm(1f);
            var axis = sh * el * Vector3.down;
            var a = Vector3.ProjectOnPlane(palmForearm, axis).normalized;
            var b = Vector3.ProjectOnPlane(palmHand, axis).normalized;
            Assert.Greater(Vector3.Dot(a, b), 0.99f);
        }

        [Test]
        public void ElbowBendsForwardAndPointsBackAndDown()
        {
            var target = new Vector3(0.15f, 0.35f, 0.35f);
            ArmRig.Solve(Shoulder, Upper, Lower, 1f, target, null, ArmRig.DefaultPole(1f), out var sh, out var el, out _);
            Fk(sh, el, out var elbow, out _);
            var mid = (Shoulder + target) * 0.5f;
            var off = elbow - mid;
            Assert.Less(off.y, 0f, "el codo, abajo");
            Assert.Less(off.z, 0.05f, "y no por delante");
        }

        [Test]
        public void WristIsBehindTheGripByTheHandSocket()
        {
            var grip = new Vector3(0f, 1.4f, 0.6f);
            var rot = Quaternion.identity;
            var wrist = ArmRig.WristFor(grip, rot, HandPoser.DefaultGripCenter);
            Assert.That(Vector3.Distance(wrist + rot * HandPoser.DefaultGripCenter, grip), Is.LessThan(1e-5f));
        }

        [Test]
        public void GunsHaveGripsAndOneHandBladesNoSupport()
        {
            // El eje del mango de la pistola sube (la mano lo rodea con los dedos hacia delante).
            var pistol = WeaponModels.GripPose(ItemCatalog.Pistol);
            Assert.Greater((pistol.rotation * Vector3.forward).y, 0.9f);
            Assert.Greater((pistol.rotation * Vector3.down).z, 0.9f, "los dedos, hacia delante");
            Assert.IsNull(WeaponModels.SupportPose(ItemCatalog.Knife));
            Assert.IsNotNull(WeaponModels.SupportPose(ItemCatalog.AkPistol));
            Assert.IsNotNull(WeaponModels.SupportPose(ItemCatalog.Pistol), "con la pistola, la izquierda envuelve la derecha");
            // Bajo el guardamanos, la palma de la izquierda mira arriba.
            var ak = WeaponModels.SupportPose(ItemCatalog.AkPistol).Value;
            Assert.Greater((ak.rotation * ArmRig.RestPalm(-1f)).y, 0.8f);
        }

        [Test]
        public void FingerPosesBlend()
        {
            var half = FingerPose.Lerp(FingerPose.Relaxed, FingerPose.Fist, 0.5f);
            Assert.AreEqual(0.5f, half.Fingers, 1e-5f);
            Assert.Greater(FingerPose.GunTrigger.Index, FingerPose.GunReady.Index, "apuntando, el índice al gatillo");
        }
    }
}
