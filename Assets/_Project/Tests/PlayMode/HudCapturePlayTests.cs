using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Capturas del HUD en la escena real y los menús (se lanza a mano y **sin -batchmode**: en batchmode no se dibuja la interfaz). Pone al
    /// jugador en varios estados (con pistola y chaleco, con un aviso de F, herido y buscado, con un mensaje del juego) y
    /// guarda una captura de cada uno en &lt;proyecto&gt;/ingame/hud/&lt;GTACHIRAQ_CAPTURA&gt;/ (en PPM; se pasan a PNG fuera).
    /// No guarda nada en PlayerPrefs.
    /// </summary>
    [Explicit("Capturas del HUD: se lanza a mano, sin batchmode")]
    [Category("Capturas")]
    public class HudCapturePlayTests
    {
        string outDir;
        GameObject player;

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureHud()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "hud", folder);
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            var weather = Object.FindAnyObjectByType<WeatherSystem>();
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            if (weather) weather.SetHour(13f);
            var pop = NpcPopulation.Instance;
            if (pop) pop.AutoSpawn = false;
            var inv = player.GetComponent<PlayerInventory>();
            var health = player.GetComponent<Health>();

            // 1. A pie, con la pistola, el chaleco a medias y algo de dinero, en una calle.
            Place(new Vector3(-10f, 0.2f, -71.5f));
            inv.Items.Add(ItemCatalog.Pistol, 1);
            inv.Items.Add(ItemCatalog.Ammo9mm, 36);
            inv.Equip(ItemCatalog.Pistol);
            inv.SetMagazine(ItemCatalog.Pistol, 9);
            inv.AddMoney(1250);
            health.Pool.AddArmor(55f);
            yield return Wait(1.5f);
            yield return Shot("01_a_pie_pistola");

            // 2. Al lado de un coche aparcado: el aviso de F.
            VehicleController near = null;
            float best = float.MaxValue;
            foreach (var v in VehicleController.All)
            {
                float d = (v.transform.position - player.transform.position).sqrMagnitude;
                if (!v.HasDriver && d < best) { best = d; near = v; }
            }
            if (near)
            {
                Place(near.transform.position - near.transform.right * 2.2f + Vector3.up * 0.2f);
                player.transform.rotation = Quaternion.LookRotation(near.transform.right);
                yield return Wait(1f);
                yield return Shot("02_aviso_coche");
            }

            // 3. Herido (sangra y cojea) y buscado por la policía, con un mensaje del juego arriba.
            Place(new Vector3(110f, 0.2f, 0f));
            yield return Wait(0.5f);
            var p = player.transform.position;
            health.TakeDamage(new DamageInfo(20f, DamageKind.Bullet, p + Vector3.up * 0.5f + player.transform.right * 0.15f, player.transform.forward, null));
            health.TakeDamage(new DamageInfo(15f, DamageKind.Bullet, p + Vector3.up * 1.3f, player.transform.forward, null));
            var wanted = WantedSystem.Instance;
            if (wanted)
            {
                wanted.Report(Crime.ShotsFired, p, ReportSource.Police);
                wanted.Report(Crime.ShotsFired, p, ReportSource.Police);
            }
            pop?.Toast("Los de Dunmore te han reconocido: «tú no eres de aquí»", 6f);
            yield return Wait(0.6f);
            yield return Shot("03_herido_buscado");

            // 4. De noche, en la misma calle (que se lea sobre lo oscuro).
            if (wanted) wanted.Clear(null);
            if (weather) weather.SetHour(23f);
            yield return Wait(1.5f);
            yield return Shot("04_noche");
            if (weather) weather.SetHour(13f);

            // 5. El mapa grande (M): al abrirlo, cerca y centrado en el jugador; y entero.
            var map = player.GetComponent<Minimap>();
            if (map)
            {
                map.SetFullMap(true);
                yield return Wait(0.5f);
                yield return Shot("05_mapa_cerca");
                typeof(Minimap).GetField("zoom", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(map, 1f);
                yield return Wait(0.3f);
                yield return Shot("06_mapa_entero");
                typeof(Minimap).GetField("zoom", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(map, 6f);
                yield return Wait(0.3f);
                yield return Shot("07_mapa_zoom_max");
                map.SetFullMap(false);
            }

            // 6. La pausa, página por página (las opciones no se guardan: GameSettings.Disabled).
            var pause = PauseMenu.Instance;
            Assert.IsNotNull(pause, "el menú de pausa se crea solo");
            pause.Open();
            int shot = 8;
            foreach (PausePage page in System.Enum.GetValues(typeof(PausePage)))
            {
                pause.Show(page);
                yield return Wait(0.4f);
                yield return Shot($"{shot++:00}_pausa_{page}".ToLowerInvariant());
            }
            pause.Close();
            Assert.AreEqual(1f, Time.timeScale, "al cerrar la pausa vuelve el tiempo");

            // 7. El inventario.
            inv.Items.Add(ItemCatalog.Shotgun, 1);
            inv.Items.Add(ItemCatalog.Weed, 12);
            inv.Items.Add(ItemCatalog.Bandage, 2);
            inv.Items.Add(ItemCatalog.Watch, 1);
            inv.Items.Add(ItemCatalog.Knife, 1);
            inv.SetOpen(true);
            yield return Wait(0.5f);
            yield return Shot("20_inventario");
            inv.SetOpen(false);

            WantedSystem.Instance?.Clear(null);
            // 8. Una tienda de cada tipo: comprar y vender.
            var interactor = player.GetComponent<PlayerInteractor>();
            int n = 21;
            foreach (var stock in new[] { ShopStock.Pawn, ShopStock.Wings, ShopStock.Clothes, ShopStock.Chicken, ShopStock.Pizza })
            {
                ShopCounter counter = null;
                foreach (var c in Object.FindObjectsByType<ShopCounter>(FindObjectsSortMode.None)) if (c.Stock == stock) counter = c;
                if (!counter) continue;
                yield return PanelShot(counter, interactor, $"{n++}_tienda_{stock}".ToLowerInvariant());
            }

            // 9. Los paneles que siguen en OnGUI, con la misma letra y la misma chapa.
            foreach (var panel in Object.FindObjectsByType<MenuInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (panel is SafeBox or Warehouse or Wardrobe or GunsmithBench) yield return PanelShot(panel, interactor, $"{n++}_{panel.GetType().Name}".ToLowerInvariant());
            var phone = player.GetComponent<PlayerPhone>();
            if (phone)
            {
                typeof(PlayerPhone).GetMethod("SetOpen")?.Invoke(phone, new object[] { true });
                yield return Wait(0.4f);
                yield return Shot($"{n++}_movil");
                typeof(PlayerPhone).GetMethod("SetOpen")?.Invoke(phone, new object[] { false });
            }

            // 10. Hospitalizado.
            health.TakeDamage(new DamageInfo(500f, DamageKind.Bullet, player.transform.position + Vector3.up * 1.7f, Vector3.forward, null));
            yield return Wait(1f);
            yield return Shot($"{n++}_hospital");

            // 11. El menú principal.
            var menu = MainMenu.Open();
            yield return Wait(3f);
            yield return Shot("00_menu_principal");
            pause.Open(PausePage.Graphics);
            yield return Wait(0.5f);
            yield return Shot("00_menu_opciones");
            pause.Close();
            Object.Destroy(menu.gameObject);
        }

        /// <summary>El panel de la ropa y el de los accesorios (<see cref="ClothesView"/>), junto al prototipo de docs/ux → ingame/hud/.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureClothesPanel()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "hud", folder);
            Directory.CreateDirectory(outDir);
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            if (NpcPopulation.Instance) NpcPopulation.Instance.AutoSpawn = false;
            WeatherSystem.Instance.ForceWeather(Weather.Nublado, 0f, instant: true);
            WeatherSystem.Instance.SetHour(13f);
            var wearer = player.GetComponent<PlayerOutfit>();
            wearer.Wear(ClothingCatalog.StarterOutfit); // sin guardar
            var inv = player.GetComponent<PlayerInventory>();
            inv.AddMoney(240 - inv.Money);
            var interactor = player.GetComponent<PlayerInteractor>();
            int n = 1;
            foreach (var counter in Object.FindObjectsByType<ShopCounter>(FindObjectsSortMode.None))
            {
                if (counter.Stock != ShopStock.Clothes && counter.Stock != ShopStock.Accessories) continue;
                Place(counter.transform.position + Vector3.up * 0.1f);
                player.transform.rotation = counter.transform.parent.rotation; // mirando al mostrador
                yield return Wait(2f);
                counter.Interact(interactor);
                Assert.IsTrue(counter.IsOpen, counter.Prompt);
                var view = counter.Clothes;
                string shop = counter.Stock.ToString().ToLowerInvariant();
                yield return Wait(1f);
                yield return Shot($"{n++:00}_{shop}_abrir");
                foreach (var id in new[] { "camiseta_estampada", "camiseta_blanca", "chaqueta_cuero", "cargo_camuflaje", "altas_rojas", "gorra_pegatina", "pasamontanas", "gafas_doradas", "cadena_colgante" })
                {
                    var section = ClothingSections.Of(ClothingCatalog.Get(id).Style);
                    if (ClothingSections.IsAccessory(section) != (counter.Stock == ShopStock.Accessories)) continue;
                    view.Show(section);
                    foreach (var item in view.Shown)
                        if (item.Id == id)
                        {
                            view.Choose(item);
                            break;
                        }
                    yield return Wait(1f);
                    yield return Shot($"{n++:00}_{shop}_{id}");
                }
                Object.FindAnyObjectByType<FittingCamera>().Turn(135f);
                yield return Wait(1f);
                yield return Shot($"{n++:00}_{shop}_girado");
                view.Buy();
                yield return Wait(0.5f);
                yield return Shot($"{n++:00}_{shop}_comprar");
                counter.Close();
                yield return Wait(0.5f);
                yield return Shot($"{n++:00}_{shop}_cerrado");
            }
        }

        IEnumerator PanelShot(MenuInteractable panel, PlayerInteractor interactor, string name)
        {
            Place(panel.transform.position + Vector3.up * 0.1f);
            yield return Wait(1.5f); // que salga el dependiente
            GameUi.MenuOpen = false;
            panel.Interact(interactor);
            yield return Wait(0.5f);
            if (!panel.IsOpen) Debug.LogWarning($"[HudCapture] {name}: el panel no se ha abierto");
            else yield return Shot(name);
            panel.Close();
        }

        void Place(Vector3 p)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.transform.position = p;
            Physics.SyncTransforms();
            if (cc) cc.enabled = true;
        }

        static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        IEnumerator Shot(string name)
        {
            if (Application.isBatchMode)
            {
                Debug.Log($"[HudCapture] {name}: sin captura (batchmode)");
                yield break;
            }
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var px = tex.GetPixels32();
            using (var f = File.Create(Path.Combine(outDir, name + ".ppm")))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{tex.width} {tex.height}\n255\n");
                f.Write(header, 0, header.Length);
                var row = new byte[tex.width * 3];
                for (int y = tex.height - 1; y >= 0; y--)
                {
                    for (int x = 0; x < tex.width; x++)
                    {
                        var c = px[y * tex.width + x];
                        row[x * 3] = c.r;
                        row[x * 3 + 1] = c.g;
                        row[x * 3 + 2] = c.b;
                    }
                    f.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(tex);
        }
    }
}
