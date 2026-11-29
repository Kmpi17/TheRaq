using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Reglas de la policía (docs/npcs/policia.md) en <see cref="PoliceMath"/>.</summary>
    public class PoliceTests
    {
        [Test]
        public void CrimesGiveTheirLevelAndNeverLowerIt()
        {
            Assert.AreEqual(1, PoliceMath.Raise(0, Crime.CarTheft));
            Assert.AreEqual(1, PoliceMath.Raise(0, Crime.Assault));
            Assert.AreEqual(2, PoliceMath.Raise(1, Crime.Fleeing));
            Assert.AreEqual(2, PoliceMath.Raise(0, Crime.ShotsFired));
            Assert.AreEqual(3, PoliceMath.Raise(2, Crime.Murder));
            Assert.AreEqual(4, PoliceMath.Raise(1, Crime.AttackPolice));
            Assert.AreEqual(3, PoliceMath.Raise(3, Crime.CarTheft), "un delito menor no baja la búsqueda");
            Assert.AreEqual(PoliceMath.MaxLevel, PoliceMath.Raise(4, Crime.KillPolice));
        }

        [Test]
        public void ArrivalTakesTwentyToFortySecondsSlowerInsideTheBlocks()
        {
            for (float r = 0f; r <= 1f; r += 0.25f)
            {
                float block = PoliceMath.ResponseDelay(Faction.AshBlock, false, r);
                float north = PoliceMath.ResponseDelay(Faction.Holloway, false, r);
                float street = PoliceMath.ResponseDelay(Faction.None, false, r);
                float industrial = PoliceMath.ResponseDelay(Faction.None, true, r);
                Assert.That(block, Is.InRange(30f, 40f));
                Assert.That(industrial, Is.InRange(30f, 40f));
                Assert.That(north, Is.InRange(20f, 25f));
                Assert.That(street, Is.InRange(20f, 25f));
            }
            Assert.That(PoliceMath.ReinforcementDelay(1f), Is.LessThan(PoliceMath.ResponseDelay(Faction.None, false, 0f)));
        }

        [Test]
        public void WitnessesBarelyCallInTheBlockAndMostlyCallInNeutralZones()
        {
            float own = PoliceMath.CallChance(Faction.AshBlock);
            float ally = PoliceMath.CallChance(Faction.Kessler);
            float rival = PoliceMath.CallChance(Faction.Dunmore);
            float neutral = PoliceMath.CallChance(Faction.None);
            Assert.AreEqual(own, ally);
            Assert.Less(own, 0.2f);
            Assert.Less(own, rival);
            Assert.Less(rival, neutral);
            Assert.Greater(neutral, 0.6f);
            Assert.That(PoliceMath.CallSeconds(0f), Is.GreaterThanOrEqualTo(4f));
        }

        [Test]
        public void SearchGrowsWithTheLevel()
        {
            for (int l = 1; l < PoliceMath.MaxLevel; l++)
            {
                Assert.Less(PoliceMath.SearchRadius(l), PoliceMath.SearchRadius(l + 1));
                Assert.Less(PoliceMath.LoseSeconds(l), PoliceMath.LoseSeconds(l + 1));
                Assert.LessOrEqual(PoliceMath.Cars(l), PoliceMath.Cars(l + 1));
            }
            Assert.AreEqual(1, PoliceMath.Cars(1));
            Assert.IsFalse(PoliceMath.Tactical(2));
            Assert.IsTrue(PoliceMath.Tactical(3));
            Assert.IsFalse(PoliceMath.Helicopter(3));
            Assert.IsTrue(PoliceMath.Helicopter(4));
        }

        [Test]
        public void TheyOnlyShootWhenYouAttackThemOrDrawAfterAMurder()
        {
            Assert.IsFalse(PoliceMath.Lethal(1, true));
            Assert.IsFalse(PoliceMath.Lethal(2, true), "disparar al aire no basta: te dan el alto");
            Assert.IsFalse(PoliceMath.Lethal(3, false));
            Assert.IsTrue(PoliceMath.Lethal(3, true));
            Assert.IsTrue(PoliceMath.Lethal(4, false));
        }

        [Test]
        public void PoliceRunFasterThanAJogButSlowerThanASprint()
        {
            Assert.Greater(PoliceMath.RunSpeed, 4.4f);
            Assert.Less(PoliceMath.RunSpeed, 7.2f);
        }

        [Test]
        public void JailTakesThirtyPercentOfTheMoneyOnHand()
        {
            Assert.AreEqual(30, PoliceMath.JailFine(100));
            Assert.AreEqual(0, PoliceMath.JailFine(0));
        }

        [Test]
        public void GunshotDetectorCoversSomeBlocksAndOnlyGivesTheArea()
        {
            Assert.IsTrue(PoliceMath.HasGunshotDetector(new Vector3(0f, 0f, 0f)));
            Assert.IsTrue(PoliceMath.HasGunshotDetector(new Vector3(232f, 0f, 58f)));
            Assert.IsTrue(PoliceMath.HasGunshotDetector(new Vector3(-143f, 0f, 376f)));
            Assert.IsFalse(PoliceMath.HasGunshotDetector(new Vector3(0f, 0f, -300f)), "el polígono no tiene");
            var fix = PoliceMath.DetectorFix(Vector3.zero, new Vector2(0.6f, 0.8f));
            Assert.AreEqual(25f, fix.magnitude, 0.01f);
        }

        [Test]
        public void PoliceUniformsAreNotInThePlayersWardrobe()
        {
            foreach (var id in ClothingCatalog.StarterWardrobe) Assert.IsFalse(ClothingCatalog.Get(id).Uniform, id);
            foreach (var id in FactionCatalog.PoliceOutfit(false, new System.Random(1))) Assert.IsNotNull(ClothingCatalog.Get(id), id);
            foreach (var id in FactionCatalog.PoliceOutfit(true, new System.Random(1))) Assert.IsNotNull(ClothingCatalog.Get(id), id);
        }
    }
}
