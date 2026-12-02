using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>Opciones del juego: se guardan y se leen igual, y lo que venga mal se acota (no toca PlayerPrefs).</summary>
    public class GameSettingsTests
    {
        [Test]
        public void RoundTrip()
        {
            var s = new GameSettings
            {
                Quality = 3, Fullscreen = false, ResolutionW = 1600, ResolutionH = 900, VSync = false, MaxFps = 144,
                RenderScale = 0.75f, Shadows = 1, Msaa = 2, MasterVolume = 0.4f, RadioVolume = 0.3f,
                MouseSensitivity = 1.5f, StickSensitivity = 0.8f, InvertY = true, FovOffset = 8f, HudSize = 1.2f,
            };
            var back = GameSettings.Parse(s.Serialize());
            Assert.AreEqual(s.Serialize(), back.Serialize());
            Assert.IsTrue(back.InvertY);
            Assert.AreEqual(0.75f, back.RenderScale, 1e-4f);
        }

        [Test]
        public void BadValuesAreClampedAndUnknownKeysIgnored()
        {
            var s = GameSettings.Parse("escala=3;sombras=9;fps=77;raton=-5;fov=90;hud=0.1;volumen=abc;otra=1;msaa=7");
            Assert.AreEqual(1f, s.RenderScale);
            Assert.AreEqual(GameSettings.ShadowDistances.Length - 1, s.Shadows);
            Assert.AreEqual(60, s.MaxFps, "un límite que no está en la lista vuelve a 60");
            Assert.AreEqual(0.2f, s.MouseSensitivity, 1e-4f);
            Assert.AreEqual(15f, s.FovOffset);
            Assert.AreEqual(0.75f, s.HudSize, 1e-4f);
            Assert.AreEqual(1f, s.MasterVolume, "lo que no se entiende se queda de fábrica");
            Assert.AreEqual(2, s.Msaa);
        }

        [Test]
        public void EmptyIsFactory()
        {
            Assert.AreEqual(new GameSettings().Serialize(), GameSettings.Parse("").Serialize());
        }
    }
}
