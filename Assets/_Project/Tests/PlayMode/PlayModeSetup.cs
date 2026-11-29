using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Para todos los tests PlayMode: no se lee ni se escribe la partida guardada (PlayerPrefs es el registro de Windows
    /// y lo comparte el editor del usuario; un test no puede pisar su partida ni empezar con ella).
    /// </summary>
    [SetUpFixture]
    public class PlayModeSetup
    {
        [OneTimeSetUp]
        public void DisableSaves() => SaveGame.Disabled = true;

        [OneTimeTearDown]
        public void RestoreSaves() => SaveGame.Disabled = false;
    }
}
