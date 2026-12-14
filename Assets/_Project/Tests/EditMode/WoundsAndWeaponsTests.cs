using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Mejoras del combate (2026-11-22): heridas (sangrado, cojera, brazo), armas nuevas (automáticas y perdigones),
    /// puntería de los NPC ajustada a los tiroteos reales, moral, botín y tiendas; y los clips de Mixamo horneados.
    /// </summary>
    public class WoundsAndWeaponsTests
    {
        // ---------- Heridas ----------

        [Test]
        public void TorsoBulletBleedsAndDoesNotStopAlone()
        {
            var w = new WoundState();
            w.Hit(BodyZone.Torso, DamageKind.Bullet, 50f, 1);
            Assert.AreEqual(WoundState.TorsoBleed, w.BleedRate, 1e-4f);
            float lost = 0f;
            for (int i = 0; i < 600; i++) lost += w.Tick(0.1f); // 60 s
            Assert.AreEqual(60f, lost, 0.5f, "una bala en el tronco: 1 de vida por segundo, sin cortarse");
            Assert.IsTrue(w.Bleeding);
        }

        [Test]
        public void LimbBulletIsAGrazeThatClotsAlone()
        {
            var w = new WoundState();
            w.Hit(BodyZone.Arm, DamageKind.Bullet, 17f, -1);
            float lost = 0f;
            for (int i = 0; i < 600; i++) lost += w.Tick(0.1f);
            Assert.IsFalse(w.Bleeding, "el sangrado de un brazo se corta solo");
            Assert.Less(lost, 8f, "y sangra poco");
        }

        [Test]
        public void PunchesAndFallsDoNotBleed()
        {
            var w = new WoundState();
            w.Hit(BodyZone.Torso, DamageKind.Melee, 12f, 1);
            w.Hit(BodyZone.Leg, DamageKind.Fall, 30f, 1);
            Assert.IsFalse(w.Bleeding);
            Assert.AreEqual(0f, w.Limp, "una caída no cuenta como herida de pierna");
        }

        [Test]
        public void TwoLegShotsMakeHimLimpBadlyOnThatSide()
        {
            var w = new WoundState();
            w.Hit(BodyZone.Leg, DamageKind.Bullet, 17f, -1);
            Assert.That(w.Limp, Is.InRange(0.35f, 0.5f), "una bala de 9 mm en la pierna: cojera ~0.4");
            Assert.IsTrue(w.CanSprint);
            w.Hit(BodyZone.Leg, DamageKind.Bullet, 17f, -1);
            Assert.GreaterOrEqual(w.Limp, 0.84f);
            Assert.IsFalse(w.CanSprint, "con la pierna destrozada no se esprinta");
            Assert.AreEqual(-1, w.LimpSide, "cojea de la izquierda");
            Assert.Less(w.SpeedFactor, 0.65f);
        }

        [Test]
        public void ArmWoundWorsensAim()
        {
            var w = new WoundState();
            Assert.AreEqual(1f, w.SpreadFactor);
            w.Hit(BodyZone.Arm, DamageKind.Bullet, 40f, 1);
            Assert.AreEqual(2.5f, w.SpreadFactor, 1e-4f);
        }

        [Test]
        public void BandageStopsBleedingAndMedkitAlsoTreatsLimbs()
        {
            var w = new WoundState();
            w.Hit(BodyZone.Torso, DamageKind.Bullet, 50f, 1);
            w.Hit(BodyZone.Leg, DamageKind.Bullet, 34f, 1);
            w.StopBleeding();
            Assert.IsFalse(w.Bleeding);
            Assert.Greater(w.Limp, 0.8f, "la venda no quita la cojera");
            w.Treat();
            Assert.AreEqual(0.425f, w.Limp, 1e-3f, "el botiquín la deja a la mitad");
            w.Clear();
            Assert.AreEqual(0f, w.Limp);
            Assert.AreEqual(0, w.LimpSide);
        }

        [Test]
        public void BandageAndMedkitAreUsableItems()
        {
            Assert.IsTrue(ItemCatalog.Get(ItemCatalog.Bandage).StopsBleeding);
            Assert.IsFalse(ItemCatalog.Get(ItemCatalog.Bandage).TreatsWounds);
            Assert.IsTrue(ItemCatalog.Get(ItemCatalog.Medkit).StopsBleeding);
            Assert.IsTrue(ItemCatalog.Get(ItemCatalog.Medkit).TreatsWounds);
            Assert.Contains(ItemCatalog.Bandage, ShopCatalog.Stock(ShopStock.Market).Select(i => i.Id).ToList());
        }

        // ---------- Armas ----------

        [Test]
        public void NewWeaponsAreGenericAndConsistent()
        {
            foreach (var id in new[] { ItemCatalog.AutoPistol, ItemCatalog.Smg, ItemCatalog.Shotgun })
            {
                var w = ItemCatalog.Get(id);
                Assert.NotNull(w, id);
                Assert.AreEqual(ItemKind.Weapon, w.Kind);
                Assert.NotNull(ItemCatalog.Get(w.AmmoId), id + ": munición");
                Assert.Greater(w.MagazineSize, 0);
                Assert.Greater(ShopCatalog.ItemPrice(id), ShopCatalog.ItemPrice(ItemCatalog.Pistol) - 1, id + ": no más barata que la pistola");
                Assert.Contains(id, ShopCatalog.Stock(ShopStock.Pawn).Select(i => i.Id).ToList());
            }
            Assert.IsTrue(ItemCatalog.Get(ItemCatalog.AutoPistol).Automatic);
            Assert.IsTrue(ItemCatalog.Get(ItemCatalog.Smg).Automatic);
            Assert.IsFalse(ItemCatalog.Get(ItemCatalog.Pistol).Automatic);
            Assert.AreEqual(ItemCatalog.Shells, ItemCatalog.Get(ItemCatalog.Shotgun).AmmoId);
            Assert.AreEqual(ShopCatalog.ShellPack, ShopCatalog.UnitsPerPurchase(ItemCatalog.Shells));
        }

        [Test]
        public void ShotgunKillsUpCloseButAPelletIsWeak()
        {
            var w = ItemCatalog.Get(ItemCatalog.Shotgun);
            Assert.GreaterOrEqual(w.Pellets * w.Damage, 100f, "todos los perdigones en el pecho matan");
            Assert.Greater(DamageModel.ShotsToKill(w.Damage, BodyZone.Torso), 4, "uno solo no hace casi nada");
        }

        [Test]
        public void TwoHandedWeaponsHaveASupportHand()
        {
            Assert.IsTrue(WeaponModels.SupportLocal(ItemCatalog.Smg).HasValue);
            Assert.IsTrue(WeaponModels.SupportLocal(ItemCatalog.Shotgun).HasValue);
            Assert.IsFalse(WeaponModels.SupportLocal(ItemCatalog.Pistol).HasValue);
            Assert.Greater(WeaponModels.MuzzleLocal(ItemCatalog.Shotgun).z, WeaponModels.MuzzleLocal(ItemCatalog.Pistol).z);
        }

        [Test]
        public void ArmedNpcCarriesMostlyPistols()
        {
            Assert.AreEqual(ItemCatalog.Pistol, NpcMath.RollWeapon(0f, false));
            Assert.AreEqual(ItemCatalog.Pistol, NpcMath.RollWeapon(0.41f, false));
            Assert.AreEqual(ItemCatalog.Pistol, NpcMath.RollWeapon(0.45f, false), "la pistola con cargador largo");
            Assert.AreEqual(ItemCatalog.PartLongMag, NpcMath.RollWeaponStack(0.45f, false).Mod(WeaponSlot.Magazine), "lleva el cargador largo puesto");
            Assert.IsNull(NpcMath.RollWeaponStack(0.41f, false).Mods, "la de siempre, de serie");
            Assert.AreEqual(ItemCatalog.Revolver, NpcMath.RollWeapon(0.55f, false));
            Assert.AreEqual(ItemCatalog.AutoPistol, NpcMath.RollWeapon(0.65f, false));
            Assert.AreEqual(ItemCatalog.Shotgun, NpcMath.RollWeapon(0.9f, false));
            Assert.AreEqual(ItemCatalog.AkPistol, NpcMath.RollWeapon(0.99f, false));
            Assert.AreEqual(ItemCatalog.AutoPistol, NpcMath.RollWeapon(0.5f, true), "en incursión, más automáticas");
            Assert.AreEqual(ItemCatalog.AkPistol, NpcMath.RollWeapon(0.92f, true), "y más AK");
        }

        [Test]
        public void CorpseCarriesItsWeaponAndAmmo()
        {
            var s = NpcLoot.Roll(NpcRole.Gang, true, false, 1, 0f, new System.Random(3), ItemCatalog.Shotgun);
            Assert.IsTrue(s.Items.Has(ItemCatalog.Shotgun));
            Assert.IsTrue(s.Items.Has(ItemCatalog.Shells));
            Assert.IsFalse(s.Items.Has(ItemCatalog.Pistol));
        }

        // ---------- Puntería y moral de los NPC ----------

        /// <summary>Parte de las balas que dan en un cuerpo (rectángulo de 0.45 × 1 m centrado en el pecho), por Monte Carlo.</summary>
        static float HitRate(float distance, bool moving, float skill)
        {
            var rng = new System.Random(7);
            int hits = 0, n = 20000;
            float angle = NpcMath.ShotSpread(distance, moving, skill);
            for (int i = 0; i < n; i++)
            {
                // Un punto uniforme en el disco unidad, como Random.insideUnitCircle.
                double r = System.Math.Sqrt(rng.NextDouble()), a = rng.NextDouble() * System.Math.PI * 2;
                var disc = new Vector2((float)(r * System.Math.Cos(a)), (float)(r * System.Math.Sin(a)));
                var dir = CombatMath.Scatter(Vector3.forward, angle, disc);
                var p = dir * (distance / dir.z);
                if (Mathf.Abs(p.x) < 0.225f && Mathf.Abs(p.y) < 0.5f) hits++;
            }
            return (float)hits / n;
        }

        [Test]
        public void NpcAccuracyMatchesRealStreetShootings()
        {
            Assert.That(HitRate(5f, false, 0.5f), Is.InRange(0.25f, 0.5f), "~35 % a 5 m");
            Assert.That(HitRate(10f, false, 0.5f), Is.InRange(0.14f, 0.32f), "~22 % a 10 m");
            Assert.That(HitRate(20f, false, 0.5f), Is.InRange(0.05f, 0.17f), "~10 % a 20 m");
            Assert.Less(HitRate(10f, true, 0.5f), HitRate(10f, false, 0.5f), "moviéndose, peor");
            Assert.Less(HitRate(10f, false, 0f), HitRate(10f, false, 1f), "los malos tiradores fallan más");
        }

        [Test]
        public void PoliceHoldOnLongerThanGangs()
        {
            Assert.Greater(NpcMath.StartMorale(NpcRole.Police, 0.5f, false), NpcMath.StartMorale(NpcRole.Gang, 1f, false));
            Assert.Less(NpcMath.FleeMorale(NpcRole.Police), NpcMath.FleeMorale(NpcRole.Gang));
            Assert.Greater(NpcMath.StartMorale(NpcRole.Gang, 0.5f, true), NpcMath.StartMorale(NpcRole.Gang, 0.5f, false), "la incursión viene con más ánimo");
        }

        // ---------- Clips horneados ----------

        [Test]
        public void MirrorSwapsSidesAndIsItsOwnInverse()
        {
            Assert.AreEqual((int)Bone.ShoulderR, JointClip.MirrorBone((int)Bone.ShoulderL));
            Assert.AreEqual((int)Bone.AnkleL, JointClip.MirrorBone((int)Bone.AnkleR));
            Assert.AreEqual((int)Bone.Spine, JointClip.MirrorBone((int)Bone.Spine));
            var q = Quaternion.Euler(20f, 35f, -50f);
            var back = JointClip.MirrorRotation(JointClip.MirrorRotation(q));
            Assert.Less(Quaternion.Angle(q, back), 0.01f);
            // Girar 30° a la derecha (y) espejado es girar 30° a la izquierda.
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, -30f, 0f), JointClip.MirrorRotation(Quaternion.Euler(0f, 30f, 0f))), 0.01f);
        }

        [Test]
        public void SampleInterpolatesAndLoops()
        {
            var clip = ScriptableObject.CreateInstance<JointClip>();
            clip.frames = 2;
            clip.loop = true;
            clip.rotations = new Quaternion[2 * JointClip.BoneCount];
            for (int i = 0; i < clip.rotations.Length; i++) clip.rotations[i] = Quaternion.identity;
            clip.rotations[1 * JointClip.BoneCount + (int)Bone.KneeL] = Quaternion.Euler(60f, 0f, 0f);
            clip.pelvis = new[] { new Vector3(0f, 0.9f, 0f), new Vector3(0f, 0.8f, 0f) };
            var pose = new JointPose();
            pose.Sample(clip, 0.25f); // a medio camino del fotograma 0 al 1
            Assert.AreEqual(30f, Quaternion.Angle(Quaternion.identity, pose.Rot[(int)Bone.KneeL]), 0.1f);
            Assert.AreEqual(0.85f, pose.Pelvis.y, 1e-4f);
            pose.Sample(clip, 1.0f); // da la vuelta
            Assert.Less(Quaternion.Angle(Quaternion.identity, pose.Rot[(int)Bone.KneeL]), 0.1f);
            pose.Sample(clip, 0.5f, mirror: true); // la rodilla izquierda pasa a la derecha
            Assert.AreEqual(60f, Quaternion.Angle(Quaternion.identity, pose.Rot[(int)Bone.KneeR]), 0.1f);
            Object.DestroyImmediate(clip);
        }

        [Test]
        public void BakedMixamoClipsHaveSensibleStridesAndHeights()
        {
            JointClips.Reload();
            var walk = JointClips.Get("Walking");
            var run = JointClips.Get("Running");
            if (!walk || !run) Assert.Ignore("No hay clips horneados (GTAChiraq > Hornear animaciones).");
            Assert.IsTrue(walk.loop && run.loop);
            Assert.That(walk.Stride, Is.InRange(1.3f, 2.1f), "zancada doble al andar");
            Assert.That(run.Stride, Is.InRange(2.6f, 4.4f), "zancada doble al correr");
            Assert.That(walk.Stride / walk.length, Is.InRange(1.2f, 2.0f), "andar a ~1.5 m/s");
            Assert.That(walk.pelvis[0].y, Is.InRange(0.8f, 0.97f), "la pelvis a la altura de la del cuerpo de piezas (0.92)");
            var strafe = JointClips.Get("Pistol Strafe");
            if (strafe) Assert.Greater(Mathf.Abs(strafe.cycleMotion.x), Mathf.Abs(strafe.cycleMotion.z), "de lado");
            var back = JointClips.Get("Pistol Walk Backward");
            if (back) Assert.Less(back.cycleMotion.z, 0f, "hacia atrás");
            var die = JointClips.Get("Dying");
            if (die)
            {
                Assert.IsFalse(die.loop);
                Assert.Less(die.pelvis[die.frames - 1].y, 0.35f, "acaba tumbado en el suelo");
            }
        }

        [Test]
        public void ClipPhaseFollowsDistanceSoFeetDoNotSlide()
        {
            JointClips.Reload();
            var loco = new ClipLocomotion();
            var walk = JointClips.Get("Walking");
            if (!loco.Available || !walk) Assert.Ignore("No hay clips horneados.");
            float start = loco.Phase01;
            // Recorrer exactamente una zancada doble andando hacia delante: una vuelta del ciclo.
            int steps = 100;
            float speed = 1.5f, dt = walk.Stride / speed / steps;
            for (int i = 0; i < steps; i++) loco.Update(Vector3.forward, speed, 0f, 0f, false, 0f, 0, dt);
            float diff = Mathf.Abs(Mathf.DeltaAngle(start * 360f, loco.Phase01 * 360f));
            Assert.Less(diff, 2f, "una zancada doble = un ciclo");
        }

        [Test]
        public void LimpingKeepsTheSameCycleLength()
        {
            JointClips.Reload();
            var loco = new ClipLocomotion();
            var walk = JointClips.Get("Walking");
            if (!loco.Available || !walk) Assert.Ignore("No hay clips horneados.");
            // Cojeando, una zancada sigue siendo (casi) un ciclo. La zancada es la del clip de cojera, si está horneado.
            var limp = JointClips.Get("Injured Walk");
            int steps = 400;
            float speed = 1.2f, dt = (limp ? limp.Stride : walk.Stride) / speed / steps;
            for (int i = 0; i < steps; i++) loco.Update(Vector3.forward, speed, 0f, 0f, false, 1f, -1, dt); // que entre la cojera
            float total = 0f, last = loco.Phase01;
            for (int i = 0; i < steps; i++)
            {
                loco.Update(Vector3.forward, speed, 0f, 0f, false, 1f, -1, dt);
                total += Mathf.Repeat(loco.Phase01 - last, 1f);
                last = loco.Phase01;
            }
            Assert.AreEqual(1f, total, 0.08f);
        }
    }
}
