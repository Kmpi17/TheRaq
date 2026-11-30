using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Poses de cada tipo de arma (<see cref="WeaponHold"/>).</summary>
    public class WeaponHoldTests
    {
        [Test]
        public void EachWeaponHasItsStyle()
        {
            Assert.AreEqual(HoldStyle.Handgun, WeaponHold.Style(null));
            Assert.AreEqual(HoldStyle.Handgun, WeaponHold.Style(ItemCatalog.Pistol));
            Assert.AreEqual(HoldStyle.Handgun, WeaponHold.Style(ItemCatalog.Revolver));
            Assert.AreEqual(HoldStyle.Shouldered, WeaponHold.Style(ItemCatalog.Smg));
            Assert.AreEqual(HoldStyle.Stockless, WeaponHold.Style(ItemCatalog.AkPistol));
            Assert.AreEqual(HoldStyle.Stockless, WeaponHold.Style(ItemCatalog.Shotgun));
            Assert.AreEqual(HoldStyle.Compact, WeaponHold.Style(ItemCatalog.MachinePistol));
            Assert.AreEqual(HoldStyle.Melee, WeaponHold.Style(ItemCatalog.Bat));
        }

        [Test]
        public void OnlyLongGunsAreCarriedWithTwoHands()
        {
            Assert.IsTrue(WeaponHold.TwoHandCarry(HoldStyle.Shouldered));
            Assert.IsTrue(WeaponHold.TwoHandCarry(HoldStyle.Stockless));
            Assert.IsFalse(WeaponHold.TwoHandCarry(HoldStyle.Handgun));
            Assert.IsFalse(WeaponHold.TwoHandCarry(HoldStyle.Compact));
            Assert.IsFalse(WeaponHold.TwoHandCarry(HoldStyle.Melee));
            Assert.IsTrue(WeaponHold.ShoulderCarry(ItemCatalog.Bat));
            Assert.IsFalse(WeaponHold.ShoulderCarry(ItemCatalog.Knife));
        }

        [Test]
        public void HandgunIsHeldFurthestAndShoulderedClosest()
        {
            float hand = WeaponHold.AimOffset(HoldStyle.Handgun).z;
            float compact = WeaponHold.AimOffset(HoldStyle.Compact).z;
            float stockless = WeaponHold.AimOffset(HoldStyle.Stockless).z;
            float shouldered = WeaponHold.AimOffset(HoldStyle.Shouldered).z;
            Assert.Greater(hand, compact);
            Assert.Greater(compact, stockless);
            Assert.Greater(stockless, shouldered);
            Assert.Less(WeaponHold.AimOffset(HoldStyle.Stockless).y, WeaponHold.AimOffset(HoldStyle.Handgun).y, "sin culata, más baja");
        }

        [Test]
        public void CarryGoesFromLowReadyToPortWhenRunning()
        {
            WeaponHold.Carry(0f, out var walkPos, out var walkRot);
            WeaponHold.Carry(1f, out var runPos, out var runRot);
            Assert.That(Vector3.Distance(walkPos, WeaponHold.LowReadyPos), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(runPos, WeaponHold.PortPos), Is.LessThan(1e-4f));
            Assert.Less((walkRot * Vector3.forward).y, 0f, "andando, el cañón hacia el suelo");
            // Corriendo, delante del vientre con el cañón adelante y algo abajo (no arriba junto a la cara), más alta que andando.
            var runFwd = runRot * Vector3.forward;
            Assert.That(runFwd.y, Is.InRange(-0.6f, 0f), "corriendo, el cañón adelante y algo abajo");
            Assert.Greater(runFwd.z, 0.5f);
            Assert.Greater(runPos.y, walkPos.y);
            Assert.Less(runPos.y, 0.2f, "no a la altura de la cara");
            WeaponHold.Carry(5f, out var clamped, out _);
            Assert.That(Vector3.Distance(clamped, WeaponHold.PortPos), Is.LessThan(1e-4f));
        }

        [Test]
        public void LoweredGunPointsForwardAndDownWhateverTheArm()
        {
            var gun = WeaponHold.LoweredGun(Quaternion.identity, 1f);
            var fwd = gun * Vector3.forward;
            Assert.Less(fwd.y, -0.4f);
            Assert.Greater(fwd.z, 0.5f);
            // Con el codo doblado 90° (trotando), la mano se dobla para que el arma siga así, hasta el límite de la muñeca.
            var elbow = Quaternion.Euler(-90f, 0f, 0f);
            var grip = WeaponModels.GripPose(ItemCatalog.Pistol).rotation;
            var hand = WeaponHold.LoweredHand(elbow, gun, grip, 180f);
            Assert.Less(Quaternion.Angle(elbow * hand * Quaternion.Inverse(grip), gun), 0.5f);
            Assert.LessOrEqual(Quaternion.Angle(Quaternion.identity, WeaponHold.LoweredHand(elbow, gun, grip)), 75.01f);
        }

        [Test]
        public void BatRestsUpAndBackOverTheRightShoulder()
        {
            var dir = Quaternion.Euler(WeaponHold.ShoulderEuler) * Vector3.forward;
            Assert.Greater(dir.y, 0.5f);
            Assert.Less(dir.z, 0f);
            Assert.Greater(dir.x, 0f);
        }

        [Test]
        public void ShotgunKicksHardestShoulderedLeast()
        {
            var shotgun = WeaponHold.Recoil(HoldStyle.Stockless, ItemCatalog.Shotgun);
            var smg = WeaponHold.Recoil(HoldStyle.Shouldered, ItemCatalog.Smg);
            var pistol = WeaponHold.Recoil(HoldStyle.Handgun, ItemCatalog.Pistol);
            Assert.Greater(shotgun.kick, pistol.kick);
            Assert.Greater(pistol.kick, smg.kick);
            Assert.Greater(WeaponHold.AimBody(HoldStyle.Shouldered).lean, WeaponHold.AimBody(HoldStyle.Handgun).lean);
        }
    }
}
