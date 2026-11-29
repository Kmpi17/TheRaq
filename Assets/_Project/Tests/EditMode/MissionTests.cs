using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    public class MissionTests
    {
        [Test]
        public void Catalog_EveryMissionHasStepsRewardAndPlaces()
        {
            Assert.That(MissionCatalog.All.Count, Is.GreaterThanOrEqualTo(3));
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var m in MissionCatalog.All)
            {
                Assert.IsTrue(ids.Add(m.Id), "id repetido: " + m.Id);
                Assert.That(m.Steps.Count, Is.GreaterThan(0), m.Id);
                Assert.That(m.Reward, Is.GreaterThan(0), m.Id);
                Assert.IsFalse(string.IsNullOrEmpty(m.Briefing), m.Id);
                Assert.That(m.MinRank, Is.InRange(0, MusicCareer.RankNames.Length - 1), m.Id);
                foreach (var s in m.Steps)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(s.Text), m.Id);
                    bool needsPlace = s.Kind == StepKind.GoTo || s.Kind == StepKind.DriveTo || s.Kind == StepKind.Eliminate;
                    Assert.AreEqual(needsPlace, !s.Place.IsNone, $"{m.Id}: {s.Kind}");
                    if (s.Kind == StepKind.Eliminate)
                    {
                        Assert.That(s.Count, Is.GreaterThan(0));
                        Assert.IsTrue(FactionCatalog.Hostile(s.Enemy, FactionCatalog.PlayerFaction), "los enemigos deben ser de un bando enemigo");
                    }
                }
            }
            Assert.IsNull(MissionCatalog.Get(MissionCatalog.All.Count));
        }

        [Test]
        public void Inside_IgnoresHeight_AndRingSpreadsEnemies()
        {
            Assert.IsTrue(MissionMath.Inside(new Vector3(3f, -5f, 0f), Vector3.zero, 4f), "el estudio está en el sótano");
            Assert.IsFalse(MissionMath.Inside(new Vector3(5f, 0f, 0f), Vector3.zero, 4f));
            var a = MissionMath.Ring(Vector3.zero, 0, 3, 3f);
            var b = MissionMath.Ring(Vector3.zero, 1, 3, 3f);
            Assert.AreEqual(3f, a.magnitude, 1e-3f);
            Assert.Greater(Vector3.Distance(a, b), 4f);
            Assert.IsNull(MissionMath.Remaining(0f, 50f));
            Assert.AreEqual(0f, MissionMath.Remaining(10f, 50f).Value);
        }

        [Test]
        public void SaveData_KeepsMissionsDone()
        {
            var back = SaveData.Deserialize(new SaveData { Missions = 2 }.Serialize());
            Assert.AreEqual(2, back.Missions);
        }
    }
}
