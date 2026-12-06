using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Mecánicas de la calle (2026-11-28): atropellos y esquivar coches, armas callejeras y blancas, asesinato por la
    /// espalda, tácticas de grupo de los NPC, daños del coche y radio.
    /// </summary>
    public class StreetMechanicsTests
    {
        // ---------- Atropellos ----------

        [Test]
        public void RunOverDamageGrowsWithSpeed()
        {
            Assert.AreEqual(0f, NpcMath.RunOverDamage(NpcMath.RunOverMinSpeed), 1e-4f);
            float slow = NpcMath.RunOverDamage(4f), city = NpcMath.RunOverDamage(8f), fast = NpcMath.RunOverDamage(14f);
            Assert.Less(slow, 15f, "a 15 km/h te tira, poco más");
            Assert.That(city, Is.InRange(25f, 60f), "a 30 km/h hace daño de verdad");
            Assert.Greater(fast, 100f, "a 50 km/h mata sin chaleco");
        }

        [Test]
        public void KnockVelocityFollowsTheCarAndLiftsMoreWhenFaster()
        {
            var slow = NpcMath.KnockVelocity(new Vector3(0f, 0f, 5f), Vector3.right, 1f);
            var fast = NpcMath.KnockVelocity(new Vector3(0f, 0f, 20f), Vector3.right, 1f);
            Assert.Greater(fast.z, slow.z);
            Assert.Greater(fast.y, slow.y);
            Assert.Greater(slow.x, 0f, "sale hacia el lado en el que estaba");
            Assert.Less(NpcMath.KnockVelocity(new Vector3(0f, 0f, 10f), Vector3.right, -1f).x, 0f);
        }

        [Test]
        public void TimeToImpactSeesACarComingStraightAtYou()
        {
            var npc = new Vector3(0f, 0f, 15f);
            float t = NpcMath.TimeToImpact(npc, Vector3.zero, new Vector3(0f, 0f, 15f), 2f, 1.5f, out var away);
            Assert.AreEqual(1f, t, 1e-3f);
            Assert.AreEqual(0f, away.y, 1e-4f);
            Assert.AreEqual(1f, away.magnitude, 1e-3f);
            // A un lado, lejos de su trayectoria: no.
            Assert.IsTrue(float.IsInfinity(NpcMath.TimeToImpact(new Vector3(5f, 0f, 15f), Vector3.zero, new Vector3(0f, 0f, 15f), 2f, 1.5f, out _)));
            // Detrás del coche: no.
            Assert.IsTrue(float.IsInfinity(NpcMath.TimeToImpact(new Vector3(0f, 0f, -5f), Vector3.zero, new Vector3(0f, 0f, 15f), 2f, 1.5f, out _)));
            // Despacio: nadie se tira.
            Assert.IsTrue(float.IsInfinity(NpcMath.TimeToImpact(new Vector3(0f, 0f, 3f), Vector3.zero, new Vector3(0f, 0f, 3f), 2f, 1.5f, out _)));
            // Le va a rozar por la derecha: se aparta a su derecha (lejos de la línea del coche).
            NpcMath.TimeToImpact(new Vector3(1f, 0f, 10f), Vector3.zero, new Vector3(0f, 0f, 15f), 2f, 1.5f, out away);
            Assert.Greater(away.x, 0f);
        }

        [Test]
        public void DodgeChanceIsBetterWithSkillAndDaylight()
        {
            Assert.Greater(NpcMath.DodgeChance(1f, 1f, false), NpcMath.DodgeChance(0f, 1f, false));
            Assert.Greater(NpcMath.DodgeChance(0.5f, 1f, false), NpcMath.DodgeChance(0.5f, 0f, false));
            Assert.Greater(NpcMath.DodgeChance(0.5f, 1f, false), NpcMath.DodgeChance(0.5f, 1f, true), "sentado, distraído, peor");
            Assert.LessOrEqual(NpcMath.DodgeChance(1f, 1f, false), 1f);
        }

        [Test]
        public void LongerOnTheGroundWhenBadlyHurt()
        {
            Assert.Greater(NpcMath.KnockLieSeconds(0.1f), NpcMath.KnockLieSeconds(0.9f));
        }

        // ---------- Armas ----------

        [Test]
        public void StreetWeaponsAreDefinedAndUseTheirAmmo()
        {
            foreach (var id in new[] { ItemCatalog.Revolver, ItemCatalog.AkPistol, ItemCatalog.CheapSmg, ItemCatalog.MachinePistol })
            {
                var w = ItemCatalog.Get(id);
                Assert.IsNotNull(w, id);
                Assert.AreEqual(ItemKind.Weapon, w.Kind);
                Assert.IsTrue(w.UsesAmmo, id);
                Assert.IsNotNull(ItemCatalog.Get(w.AmmoId), $"{id}: su munición existe");
                Assert.Greater(ShopCatalog.ItemPrice(id), 0, $"{id} se vende en la casa de empeños");
            }
            Assert.AreEqual(6, ItemCatalog.Get(ItemCatalog.Revolver).MagazineSize);
            Assert.AreEqual(ItemCatalog.Ammo762, ItemCatalog.Get(ItemCatalog.AkPistol).AmmoId);
            Assert.Greater(ItemCatalog.Get(ItemCatalog.AkPistol).Damage, ItemCatalog.Get(ItemCatalog.Pistol).Damage);
            Assert.Greater(ItemCatalog.Get(ItemCatalog.CheapSmg).JamChance, 0f, "las baratas se encasquillan");
            Assert.AreEqual(0f, ItemCatalog.Get(ItemCatalog.Revolver).JamChance, "el revólver no");
            // La «pistola con cargador largo» es ahora la 9 mm con la pieza: semiautomática, 30 balas y a la venta.
            var longMag = new ItemStack { Id = ItemCatalog.Pistol, Count = 1 }.WithMod(WeaponSlot.Magazine, ItemCatalog.PartLongMag);
            Assert.IsFalse(WeaponParts.Effective(longMag).Automatic);
            Assert.AreEqual(30, WeaponParts.Effective(longMag).MagazineSize);
            Assert.IsTrue(ShopCatalog.Stock(ShopStock.Pawn).Exists(i => i.Mods == longMag.Mods && i.Price > 0), "se vende en la casa de empeños");
            Assert.IsNull(ItemCatalog.Get(WeaponState.LegacyLongMagPistol), "ya no es un arma aparte");
            Assert.IsTrue(WeaponModels.SupportLocal(ItemCatalog.AkPistol).HasValue, "la AK va a dos manos");
        }

        [Test]
        public void MeleeWeaponsHaveNoAmmoAndTheBottleBreaks()
        {
            foreach (var id in new[] { ItemCatalog.Bat, ItemCatalog.Knife, ItemCatalog.Bottle, ItemCatalog.BrokenBottle })
            {
                var w = ItemCatalog.Get(id);
                Assert.IsTrue(w.Melee, id);
                Assert.IsFalse(w.UsesAmmo, id);
                Assert.Greater(w.Damage, 12f, $"{id} pega más que un puñetazo");
            }
            Assert.IsTrue(ItemCatalog.Get(ItemCatalog.Knife).Cuts);
            Assert.AreEqual(ItemCatalog.BrokenBottle, ItemCatalog.Get(ItemCatalog.Bottle).BreaksInto);
            Assert.IsTrue(ItemCatalog.Get(ItemCatalog.Bottle).Throwable);
        }

        [Test]
        public void CutsBleedButPunchesDoNot()
        {
            var cut = new WoundState();
            cut.Hit(BodyZone.Arm, DamageKind.Cut, 15f, 1);
            Assert.Greater(cut.BleedRate, 0f);
            var punch = new WoundState();
            punch.Hit(BodyZone.Arm, DamageKind.Melee, 15f, 1);
            Assert.AreEqual(0f, punch.BleedRate, 1e-5f);
        }

        [Test]
        public void ThrowVelocityReachesTheTarget()
        {
            var from = new Vector3(0f, 1.6f, 0f);
            var target = new Vector3(0f, 1f, 12f);
            var v = CombatMath.ThrowVelocity(from, target, 17f);
            // Simulación sencilla: a la distancia del blanco, la altura es la del blanco.
            float t = 12f / new Vector2(v.x, v.z).magnitude;
            float y = from.y + v.y * t + 0.5f * Physics.gravity.y * t * t;
            Assert.AreEqual(target.y, y, 0.05f);
        }

        [Test]
        public void BlindFireIsMuchWorseAndDisarmingAnAimingManIsHarder()
        {
            Assert.Greater(CombatMath.BlindFireSpread(1f), 4f);
            Assert.Greater(CombatMath.DisarmChance(false, 1f), CombatMath.DisarmChance(true, 1f));
            Assert.Greater(CombatMath.DisarmChance(false, 1f), CombatMath.DisarmChance(false, 0f), "cansado, peor");
        }

        // ---------- Asesinato por la espalda ----------

        [Test]
        public void TakedownOnlyFromBehind()
        {
            var victim = Vector3.zero;
            var forward = Vector3.forward;
            Assert.IsTrue(TakedownMath.IsBehind(victim, forward, new Vector3(0f, 0f, -1f), StealthTakedown.BehindAngle));
            Assert.IsTrue(TakedownMath.IsBehind(victim, forward, new Vector3(0.4f, 0f, -1f), StealthTakedown.BehindAngle));
            Assert.IsFalse(TakedownMath.IsBehind(victim, forward, new Vector3(0f, 0f, 1f), StealthTakedown.BehindAngle), "de frente no");
            Assert.IsFalse(TakedownMath.IsBehind(victim, forward, new Vector3(1f, 0f, 0f), StealthTakedown.BehindAngle), "de lado tampoco");
        }

        // ---------- En grupo ----------

        [Test]
        public void OneInThreeFlanks()
        {
            Assert.IsFalse(SquadMath.IsFlanker(0));
            Assert.IsTrue(SquadMath.IsFlanker(1));
            Assert.IsFalse(SquadMath.IsFlanker(2));
            Assert.IsTrue(SquadMath.IsFlanker(4));
        }

        [Test]
        public void FlankPointGoesToTheSideOfTheTarget()
        {
            var target = Vector3.zero;
            var group = new Vector3(0f, 0f, -20f); // el grupo, al sur
            var left = SquadMath.FlankPoint(target, group, 12f, 1);
            var right = SquadMath.FlankPoint(target, group, 12f, -1);
            Assert.AreEqual(12f, new Vector2(left.x, left.z).magnitude, 1e-3f);
            Assert.Greater(Mathf.Abs(left.x), 10f, "casi de lado (75°)");
            Assert.AreEqual(-Mathf.Sign(right.x), Mathf.Sign(left.x), "uno a cada lado");
        }

        [Test]
        public void SurroundSpreadsAttackers()
        {
            Assert.AreEqual(0f, SquadMath.SurroundAngle(0, 3), 1e-4f);
            Assert.AreEqual(-SquadMath.SurroundAngle(1, 3), SquadMath.SurroundAngle(2, 3), 1e-4f);
            Assert.Greater(Mathf.Abs(SquadMath.SurroundAngle(3, 4)), Mathf.Abs(SquadMath.SurroundAngle(1, 4)));
        }

        [Test]
        public void ShelterAwayFromDangerIsBetter()
        {
            var away = Vector3.forward;
            Assert.Less(SquadMath.ShelterScore(away, Vector3.back * 10f, 5f), 0f, "hacia el peligro, no");
            Assert.Greater(SquadMath.ShelterScore(away, Vector3.forward * 10f, 20f), SquadMath.ShelterScore(away, (Vector3.forward + Vector3.right * 2f) * 5f, 20f));
        }

        [Test]
        public void GangsRememberThePlayerForAWhile()
        {
            NpcMemory.Clear();
            Assert.IsFalse(NpcMemory.Remembers(Faction.None));
            NpcMemory.Remember(Faction.None, 100f);
            Assert.IsFalse(NpcMemory.Remembers(Faction.None), "sin banda no hay memoria");
            Assert.Greater(NpcMemory.KillSeconds, NpcMemory.HitSeconds);
            NpcMemory.Clear();
        }

        [Test]
        public void BackupIsRateLimited()
        {
            Assert.Greater(NpcMath.BackupCooldown, SquadMath.BackupAfterSeconds);
            Assert.Greater(NpcMath.GangCarCooldown, 60f);
        }

        // ---------- Coche ----------

        [Test]
        public void DentsGrowWithSpeedAndGlassBreaksInBigCrashes()
        {
            Assert.AreEqual(0f, CarDamageMath.DentDepth(CarDamageMath.MinDentSpeed), 1e-5f);
            Assert.Greater(CarDamageMath.DentDepth(15f), CarDamageMath.DentDepth(6f));
            Assert.LessOrEqual(CarDamageMath.DentDepth(100f), 0.18f);
            Assert.Greater(CarDamageMath.DentRadius(20f), CarDamageMath.DentRadius(5f));
            Assert.AreEqual(1f, CarDamageMath.Falloff(0f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, CarDamageMath.Falloff(0.5f, 0.5f), 1e-5f);
            Assert.Greater(CarDamageMath.GlassBreakSpeed, CarDamageMath.MinDentSpeed);
        }

        [Test]
        public void CarDamageAccumulatesAndShows()
        {
            // 2026-12-02: daño progresivo. Unos cuantos golpes fuertes dejan el coche echando humo; uno leve, no.
            Assert.AreEqual(0, CarDamageMath.SmokeLevel(CarDamageMath.DamageFrom(8f)));
            float d = 0f;
            for (int i = 0; i < 3; i++) d = Mathf.Min(1f, d + CarDamageMath.DamageFrom(14f));
            Assert.GreaterOrEqual(CarDamageMath.SmokeLevel(d), 1, "tres golpes a 50 km/h: humo");
            Assert.AreEqual(2, CarDamageMath.SmokeLevel(1f));
            Assert.Greater(CarDamageMath.DamageFrom(28f), CarDamageMath.DamageFrom(14f));
            Assert.Less(CarDamageMath.LampBreakSpeed, CarDamageMath.GlassBreakSpeed, "los faros se rompen antes que los cristales");
            Assert.Greater(CarDamageMath.MaxVertexDent, CarDamageMath.DentDepth(100f), "el tope deja sumar varios golpes");
        }

        [Test]
        public void RadioCyclesStationsAndTracksChangeTempo()
        {
            Assert.AreEqual(CarRadio.Station.Block, RadioMath.Next(CarRadio.Station.YourTracks));
            Assert.AreEqual(CarRadio.Station.Off, RadioMath.Next(CarRadio.Station.Block));
            Assert.AreEqual(CarRadio.Station.YourTracks, RadioMath.Next(CarRadio.Station.Off));
            Assert.AreNotEqual(RadioMath.TrackBpm(0), RadioMath.TrackBpm(1));
            for (int i = 0; i < 50; i++) Assert.That(RadioMath.TrackBpm(i), Is.InRange(128f, 158f));
        }

        // ---------- Pasos de cebra ----------

        [Test]
        public void CrosswalkAreaWinsOverTheRoad()
        {
            Assert.Greater(NpcMath.CrosswalkArea, NpcMath.RoadArea, "en la malla gana el área de índice mayor");
            Assert.Greater(NpcMath.RoadCost, 1f);
        }
    }
}
