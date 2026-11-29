using NUnit.Framework;

namespace GTAChiraq.Tests
{
    public class MusicCareerTests
    {
        [Test]
        public void TapOnTheBeatCountsAsHit()
        {
            var s = new StudioSession(60f, 4, 0.15f);
            Assert.That(s.Tap(s.BeatTime(0) + 0.1f), Is.True);
            Assert.That(s.Hits, Is.EqualTo(1));
        }

        [Test]
        public void TapOutsideTheWindowOrDuringCountInIsAMiss()
        {
            var s = new StudioSession(60f, 4, 0.15f);
            Assert.That(s.Tap(s.BeatTime(0) - 2f), Is.False);   // cuenta de entrada
            Assert.That(s.Tap(s.BeatTime(1) + 0.4f), Is.False); // tarde
            Assert.That(s.Misses, Is.EqualTo(2));
        }

        [Test]
        public void SameBeatCannotBeHitTwice()
        {
            var s = new StudioSession(60f, 4, 0.15f);
            s.Tap(s.BeatTime(2));
            Assert.That(s.Tap(s.BeatTime(2) + 0.05f), Is.False);
            Assert.That(s.Hits, Is.EqualTo(1));
        }

        [Test]
        public void PerfectSessionScoresOneAndMissesLowerIt()
        {
            var s = new StudioSession(72f, 8, 0.16f);
            for (int i = 0; i < 8; i++) s.Tap(s.BeatTime(i));
            Assert.That(s.Score, Is.EqualTo(1f));
            s.Tap(0.01f);
            s.Tap(0.02f);
            Assert.That(s.Score, Is.EqualTo((8f - 1f) / 8f).Within(1e-5f));
            Assert.That(s.Finished(s.Duration), Is.True);
        }

        [Test]
        public void FameGrowsWithScoreAndRanksGoUp()
        {
            Assert.That(MusicCareer.FameFor(0f), Is.EqualTo(5));
            Assert.That(MusicCareer.FameFor(1f), Is.EqualTo(125));
            var c = new MusicCareer();
            Assert.That(c.Rank, Is.EqualTo(MusicCareer.RankNames[0]));
            c.RecordTrack(1f);
            Assert.That(c.Tracks, Is.EqualTo(1));
            Assert.That(c.RankIndex, Is.EqualTo(1));
            Assert.That(c.ProgressToNext, Is.EqualTo((125f - 100f) / 200f).Within(1e-5f));
        }

        [Test]
        public void LastRankHasFullProgress()
        {
            var c = new MusicCareer(50, 5000);
            Assert.That(c.Rank, Is.EqualTo(MusicCareer.RankNames[^1]));
            Assert.That(c.ProgressToNext, Is.EqualTo(1f));
        }
    
        [Test]
        public void Royalties_GrowWithTracksAndRank_AndAreCapped()
        {
            Assert.That(new MusicCareer(0, 0).DailyRoyalties, Is.EqualTo(0));
            Assert.That(new MusicCareer(3, 0).DailyRoyalties, Is.EqualTo(3 * MusicCareer.RoyaltyPerTrack[0]));
            Assert.That(new MusicCareer(3, 300).DailyRoyalties, Is.EqualTo(3 * MusicCareer.RoyaltyPerTrack[2]));
            Assert.That(new MusicCareer(500, 5000).DailyRoyalties, Is.EqualTo(MusicCareer.MaxDailyRoyalties));
        }

        [Test]
        public void StreetFame_NobodyKnowsYouUntilTheBlockDoes()
        {
            Assert.That(StreetFame.Chance(0), Is.EqualTo(0f));
            Assert.That(StreetFame.Line(0, 0.5f), Is.Null);
            Assert.That(StreetFame.Chance(4), Is.GreaterThan(StreetFame.Chance(1)));
            for (int r = 1; r < MusicCareer.RankNames.Length; r++)
            {
                Assert.That(StreetFame.Line(r, 0f), Is.Not.Null);
                Assert.That(StreetFame.Line(r, 0.999f), Is.Not.Null);
            }
        }

        [Test]
        public void DrillBeat_LoopIsEightQuartersSoTapsLandOnTheDrums()
        {
            var clip = ProceduralSfx.DrillBeat(144f);
            Assert.That(clip.length, Is.EqualTo(8f * 60f / 144f).Within(0.01f));
            // La cuenta de entrada del estudio (4 golpes a 72) dura exactamente un bucle.
            var session = new StudioSession(72f, 16, 0.16f);
            Assert.That(session.BeatTime(0), Is.EqualTo(clip.length).Within(0.01f));
            UnityEngine.Object.DestroyImmediate(clip);
        }
}
}
