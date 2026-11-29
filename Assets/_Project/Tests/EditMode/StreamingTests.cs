using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    public class StreamingTests
    {
        [Test]
        public void RadiiFollowTheFog()
        {
            var (detail, far) = StreamingMath.Radii(260f);
            Assert.That(detail, Is.InRange(120f, 160f), "lo pequeño, hasta algo más de media niebla");
            Assert.Greater(far, 260f, "lo grande, hasta pasada la niebla (allí ya no se ve)");
            var (nightDetail, nightFar) = StreamingMath.Radii(190f);
            Assert.Less(nightFar, far, "de noche la niebla está más cerca: se carga menos");
            Assert.Less(nightDetail, detail);
            Assert.Greater(StreamingMath.Radii(30f).far, StreamingMath.Radii(30f).detail);
            Assert.AreEqual(290f, StreamingMath.FarClip(260f), 1e-3f);
            Assert.AreEqual(400f, StreamingMath.FarClip(1000f), 1e-3f);
        }

        [Test]
        public void LevelsByDistance()
        {
            Assert.AreEqual(StreamingMath.Level.Full, StreamingMath.LevelFor(50f, 140f, 285f));
            Assert.AreEqual(StreamingMath.Level.Big, StreamingMath.LevelFor(200f, 140f, 285f));
            Assert.AreEqual(StreamingMath.Level.Off, StreamingMath.LevelFor(300f, 140f, 285f));
            Assert.AreEqual(0f, StreamingMath.DistanceToRect(new Vector2(5f, 5f), Vector2.zero, new Vector2(10f, 10f)));
            Assert.AreEqual(5f, StreamingMath.DistanceToRect(new Vector2(13f, 14f), Vector2.zero, new Vector2(10f, 10f)), 1e-4f);
        }

        [Test]
        public void SpawnRingMovesAheadOfTheCar()
        {
            Assert.AreEqual(Vector3.zero, NpcMath.SpawnLead(Vector3.zero));
            var lead = NpcMath.SpawnLead(new Vector3(0f, 0f, 10f));
            Assert.AreEqual(40f, lead.z, 1e-3f);
            Assert.AreEqual(70f, NpcMath.SpawnLead(new Vector3(30f, 0f, 0f)).magnitude, 1e-3f, "como mucho 70 m");
            Assert.Greater(NpcMath.Civilians(1f, 0f, 0f), 30, "de día, más gente que antes");
        }
    }
}
