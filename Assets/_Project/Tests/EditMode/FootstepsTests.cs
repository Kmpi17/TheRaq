using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>Sonido de los pasos (<see cref="Footsteps"/>): superficie por material y tiempo, y los clips generados.</summary>
    public class FootstepsTests
    {
        [TestCase("Asfalto", StepSurface.Concrete)]
        [TestCase("AceraBarrio", StepSurface.Concrete)]
        [TestCase("CespedHelado", StepSurface.Grass)]
        [TestCase("Barro", StepSurface.Grass)]
        [TestCase("ChapaAlmacen", StepSurface.Metal)]
        [TestCase("AceroPuente", StepSurface.Metal)]
        [TestCase("BarandaPorche", StepSurface.Wood)]
        [TestCase("Balasto", StepSurface.Gravel)]
        [TestCase("AlfombraPiso", StepSurface.Soft)]
        [TestCase("Charco", StepSurface.Wet)]
        [TestCase("Alfombra_0 (Instance)", StepSurface.Soft)]
        [TestCase("", StepSurface.Concrete)]
        public void SurfaceFromMaterialName(string material, StepSurface expected)
            => Assert.AreEqual(expected, Footsteps.SurfaceFor(material));

        [Test]
        public void WeatherChangesOutdoorGround()
        {
            Assert.AreEqual(StepSurface.Wet, Footsteps.WithWeather(StepSurface.Concrete, 0.8f, 0f), "con lluvia, la acera moja");
            Assert.AreEqual(StepSurface.Grass, Footsteps.WithWeather(StepSurface.Grass, 0.8f, 0f), "el césped sigue sonando a césped");
            Assert.AreEqual(StepSurface.Snow, Footsteps.WithWeather(StepSurface.Concrete, 0f, 0.9f), "con nieve, cruje");
            Assert.AreEqual(StepSurface.Metal, Footsteps.WithWeather(StepSurface.Metal, 0f, 0.9f), "la chapa sigue siendo chapa");
            Assert.AreEqual(StepSurface.Concrete, Footsteps.WithWeather(StepSurface.Concrete, 0.1f, 0.1f));
        }

        [Test]
        public void EveryStepClipIsGeneratedAndAudible()
        {
            foreach (StepSurface s in System.Enum.GetValues(typeof(StepSurface)))
                for (int v = 0; v < ProceduralSfx.StepVariants; v++)
                {
                    var clip = ProceduralSfx.Step(s, v);
                    Assert.IsNotNull(clip, s.ToString());
                    var data = new float[clip.samples];
                    clip.GetData(data, 0);
                    float peak = 0f;
                    foreach (var x in data) peak = System.Math.Max(peak, System.Math.Abs(x));
                    Assert.Greater(peak, 0.1f, $"{s} {v} suena");
                }
            Assert.IsNotNull(ProceduralSfx.ClothSwish(1));
        }
    }
}
