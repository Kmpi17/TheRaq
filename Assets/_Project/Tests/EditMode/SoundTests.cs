using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Sonido del mundo: hasta dónde se oye cada cosa (<see cref="SpatialSound"/>) y el peso de los clips.</summary>
    public class SoundTests
    {
        static float[] Data(AudioClip clip)
        {
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            return data;
        }

        static float Rms(float[] data, int from, int to)
        {
            double sum = 0;
            for (int i = from; i < to; i++) sum += data[i] * data[i];
            return Mathf.Sqrt((float)(sum / (to - from)));
        }

        [Test]
        public void SoundFadesWithDistanceAndIsSilentPastItsRange()
        {
            Assert.AreEqual(1f, SpatialSound.Falloff(3f, 8f, 90f), 1e-4f, "pegado suena entero");
            float last = 1f;
            for (float d = 8f; d <= 90f; d += 2f)
            {
                float v = SpatialSound.Falloff(d, 8f, 90f);
                Assert.LessOrEqual(v, last, $"a {d} m no suena más que más cerca");
                last = v;
            }
            Assert.AreEqual(0f, SpatialSound.Falloff(90f, 8f, 90f), 1e-4f);
            Assert.AreEqual(0f, SpatialSound.Falloff(400f, 8f, 90f), 1e-4f, "desde la otra punta del mapa no se oye");
        }

        [Test]
        public void AppliedSourceFollowsTheFalloff()
        {
            var go = new GameObject("Sonido");
            try
            {
                var source = go.AddComponent<AudioSource>();
                SpatialSound.Apply(source, 8f, 90f);
                Assert.AreEqual(AudioRolloffMode.Custom, source.rolloffMode);
                Assert.AreEqual(1f, source.spatialBlend);
                var curve = source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                foreach (float d in new[] { 8f, 15f, 40f, 90f })
                    Assert.AreEqual(SpatialSound.Falloff(d, 8f, 90f), curve.Evaluate(d / 90f), 0.04f, $"a {d} m");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(ItemCatalog.Pistol)]
        [TestCase(ItemCatalog.Revolver)]
        [TestCase(ItemCatalog.AkPistol)]
        [TestCase(ItemCatalog.Shotgun)]
        [TestCase(ItemCatalog.Smg)]
        public void GunshotHitsHardAndRingsOut(string weapon)
        {
            var clip = ProceduralSfx.GunshotFor(weapon);
            var data = Data(clip);
            int rate = clip.frequency;
            Assert.Greater(Rms(data, 0, rate / 20), 0.45f, "el estampido llena los primeros 50 ms");
            Assert.Greater(Rms(data, rate / 5, rate * 3 / 10), 0.015f, "a los 0.2 s aún se oye el eco");
            Assert.Less(Mathf.Abs(data[data.Length - 1]), 0.01f, "acaba en silencio, sin chasquido");
        }

        [Test]
        public void EngineLoopJoinsWithoutAClick()
        {
            var data = Data(ProceduralSfx.EngineLoop());
            float step = 0f;
            for (int i = 1; i < data.Length; i++) step = Mathf.Max(step, Mathf.Abs(data[i] - data[i - 1]));
            Assert.LessOrEqual(Mathf.Abs(data[0] - data[data.Length - 1]), step, "el empalme no salta más que el propio motor");
            Assert.Greater(Rms(data, 0, data.Length), 0.1f, "suena");
        }

        [Test]
        public void HardCrashIsHeavierAndLongerThanABump()
        {
            var hard = ProceduralSfx.Crash(true, 0);
            var bump = ProceduralSfx.Crash(false, 0);
            Assert.Greater(hard.length, bump.length);
            var h = Data(hard);
            var b = Data(bump);
            Assert.Greater(Rms(h, 0, hard.frequency / 5), Rms(b, 0, bump.frequency / 5));
        }
    }
}
