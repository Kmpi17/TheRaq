using NUnit.Framework;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Para todos los tests PlayMode: no se lee ni se escribe la partida guardada (PlayerPrefs es el registro de Windows
    /// y lo comparte el editor del usuario; un test no puede pisar su partida ni empezar con ella). Tampoco las opciones del juego (<see cref="GameSettings"/>).
    /// </summary>
    [SetUpFixture]
    public class PlayModeSetup
    {
        [OneTimeSetUp]
        public void DisableSaves()
        {
            SaveGame.Disabled = true;
            GameSettings.Disabled = true; // ni las opciones del menú de pausa
            GameSettings.ResetCurrent();
        }

        [OneTimeTearDown]
        public void RestoreSaves()
        {
            SaveGame.Disabled = false;
            GameSettings.Disabled = false;
        }
    }
}
