using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>Los menús paran y devuelven el juego como estaba. Cómo se ven: <see cref="HudCapturePlayTests"/>.</summary>
    public class UiPlayTests
    {
        [TearDown]
        public void TearDown()
        {
            if (PauseMenu.Instance) PauseMenu.Instance.Close();
            Object.Destroy(GameObject.Find("PausaDePrueba"));
            foreach (var menu in Object.FindObjectsByType<MainMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(menu.gameObject);
            Time.timeScale = 1f;
            GameUi.MenuOpen = false;
        }

        [UnityTest]
        public IEnumerator Pause_StopsTheGame_OnEveryPage_AndGivesItBack()
        {
            yield return null;
            var pause = PauseMenu.Instance ? PauseMenu.Instance : new GameObject("PausaDePrueba").AddComponent<PauseMenu>();
            yield return null;
            pause.Open();
            foreach (PausePage page in System.Enum.GetValues(typeof(PausePage)))
            {
                pause.Show(page);
                yield return null;
                Assert.AreEqual(0f, Time.timeScale, $"{page}: el juego sigue parado");
                Assert.IsTrue(GameUi.MenuOpen && GameUi.Covered, $"{page}: ni se juega ni se ve el HUD");
            }
            pause.Close();
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(GameUi.MenuOpen || GameUi.Covered);
        }

        [UnityTest]
        public IEnumerator MainMenu_DoesNotPopUpInTests_AndGivesTheGameBackWhenItGoes()
        {
            yield return null;
            Assert.IsFalse(MainMenu.IsOpen, "los tests empiezan jugando");
            var menu = MainMenu.Open();
            yield return null;
            Assert.IsTrue(MainMenu.IsOpen && GameUi.MenuOpen, "con el menú no se juega");
            Object.Destroy(menu.gameObject);
            yield return null;
            yield return null;
            Assert.IsFalse(MainMenu.IsOpen || GameUi.MenuOpen || GameUi.Covered, "al irse, se juega");
        }
    }
}
