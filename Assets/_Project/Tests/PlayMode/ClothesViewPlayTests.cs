using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// El panel de la ropa (<see cref="ClothesView"/>): lo probado se quita siempre, lo comprado y lo tuyo se queda, y la
    /// cámara y la ropa vuelven al cerrar. La ropa no se guarda (<see cref="PlayerOutfit.Wear"/>).
    /// </summary>
    public class ClothesViewPlayTests : InputTestFixture
    {
        const string Mine = "sudadera_negra", Tried = "plumifero_beige";

        Keyboard keyboard;
        GameObject player, police;
        ShopCounter shop;
        Outfit outfit;
        PlayerInventory inventory;
        ThirdPersonCamera follow;

        public override void Setup()
        {
            base.Setup();
            currentTime = TestScenes.InputClockStart;
            GameInput.Reset();
            GameUi.MenuOpen = false;
            Time.timeScale = 1f;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnitySetUp]
        public IEnumerator Build()
        {
            yield return TestScenes.Fresh();
            player = new GameObject("Player") { tag = "Player", layer = 2 };
            var wearer = player.AddComponent<PlayerOutfit>();
            wearer.Wear(ClothingCatalog.StarterOutfit); // sin guardar: PlayerPrefs lo comparte el editor del usuario
            outfit = wearer.Outfit;
            outfit.Give(Mine);
            player.AddComponent<Health>();
            inventory = player.AddComponent<PlayerInventory>();
            inventory.AddMoney(1000 - inventory.Money);
            player.AddComponent<PlayerInteractor>();
            var cam = new GameObject("Camara", typeof(Camera)) { tag = "MainCamera" };
            follow = cam.AddComponent<ThirdPersonCamera>();
            follow.SetTarget(player.transform, ThirdPersonCamera.Mode.OnFoot);
            yield return null;
        }

        public override void TearDown()
        {
            if (shop) Object.DestroyImmediate(shop.gameObject);
            if (police) Object.DestroyImmediate(police);
            Object.DestroyImmediate(player);
            GameInput.Reset();
            base.TearDown();
        }

        ClothesView Open(ShopStock stock, ClothingSection start = ClothingSection.None)
        {
            shop = new GameObject("Mostrador").AddComponent<ShopCounter>();
            shop.Configure(stock, "PRUEBA", null);
            shop.StartSection = start;
            shop.Interact(player.GetComponent<PlayerInteractor>());
            Assert.IsNotNull(shop.Clothes, "abre el panel de la ropa");
            return shop.Clothes;
        }

        static ShopItem Item(ClothesView view, string id) => view.Shown.First(i => i.Id == id);

        IEnumerator Tap(ButtonControl key)
        {
            currentTime = System.Math.Max(currentTime, keyboard.lastUpdateTime) + 0.01;
            Press(key, queueEventOnly: true);
            yield return null;
            yield return null;
            currentTime = System.Math.Max(currentTime, keyboard.lastUpdateTime) + 0.01;
            Release(key, queueEventOnly: true);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TriedButNotBought_ComesOff([Values("pestaña", "cerrar", "daño", "muerte", "policía", "destruido")] string how)
        {
            string saved = outfit.Serialize();
            var view = Open(ShopStock.Clothes, ClothingSection.Coats);
            Assert.AreEqual(ClothingSection.Coats, view.Section, "se abre en la pestaña pedida");
            view.Choose(Item(view, Tried));
            yield return null;
            Assert.AreEqual(Tried, outfit.Shown(ClothingSlot.Torso), "la lleva puesta para verse");
            Assert.AreEqual(saved, outfit.Serialize(), "pero no se guarda");

            var health = player.GetComponent<Health>();
            switch (how)
            {
                case "pestaña": view.Show(ClothingSection.Pants); break;
                case "cerrar": shop.Close(); break;
                case "daño": health.TakeDamage(new DamageInfo(5f, DamageKind.Melee, Vector3.up, Vector3.forward, null)); break;
                case "muerte": health.TakeDamage(new DamageInfo(1000f, DamageKind.Fall, Vector3.zero, Vector3.down, null)); break;
                case "destruido": Object.Destroy(shop.gameObject); break;
                case "policía":
                    police = new GameObject("Policia");
                    var wanted = police.AddComponent<WantedSystem>();
                    yield return null;
                    wanted.Report(Crime.ShotsFired, Vector3.zero, ReportSource.Police);
                    Assert.Greater(wanted.Level, 0);
                    break;
            }
            yield return null;
            yield return null;
            Assert.AreEqual("camiseta_blanca", outfit.Shown(ClothingSlot.Torso));
            Assert.AreEqual(saved, outfit.Serialize());
            if (how == "pestaña") yield break;
            Assert.IsFalse(GameUi.MenuOpen, "el panel se ha cerrado");
            Assert.IsTrue(follow.enabled, "y la cámara vuelve");
            Assert.IsNull(Object.FindAnyObjectByType<FittingCamera>());
        }

        [UnityTest]
        public IEnumerator YourOwnClothes_StayOn()
        {
            var view = Open(ShopStock.Clothes, ClothingSection.Sweatshirts);
            view.Choose(Item(view, Mine));
            shop.Close();
            yield return null;
            Assert.AreEqual(Mine, outfit.Equipped(ClothingSlot.Torso));
        }

        [UnityTest]
        public IEnumerator ArrowsTryAndEnterBuys_AndItStaysOn()
        {
            var view = Open(ShopStock.Accessories);
            Assert.AreEqual(ClothingSection.Caps, view.Section, "sin pestaña pedida, la primera");
            yield return null;
            yield return Tap(keyboard.downArrowKey);
            var first = view.Shown[0];
            Assert.AreEqual(first.Id, view.Chosen);
            Assert.IsFalse(outfit.Owns(first.Id));

            yield return Tap(keyboard.enterKey);
            yield return Tap(keyboard.enterKey); // la segunda vez ya es suya: no se cobra otra vez
            Assert.AreEqual(1000 - first.Price, inventory.Money);
            shop.Close();
            yield return null;
            Assert.AreEqual(first.Id, outfit.Equipped(ClothingSlot.Head));
        }

        [UnityTest]
        public IEnumerator WithoutTheMoney_NothingIsBought()
        {
            inventory.SpendMoney(inventory.Money);
            var view = Open(ShopStock.Accessories, ClothingSection.Chains);
            var chain = view.Shown[0];
            view.Choose(chain);
            view.Buy();
            Assert.IsFalse(outfit.Owns(chain.Id));
            shop.Close();
            yield return null;
            Assert.IsNull(outfit.Shown(ClothingSlot.Neck), "vuelve a nada");
        }
    }
}
