using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Tiendas y mapa en la escena real: compra en la de licores, compra y venta en la casa de empeños, ropa en el todo a
    /// un dólar, cerrado de noche y con la policía detrás; y capturas de pantalla (con el HUD, OnGUI incluido) del panel
    /// de la tienda, y del mapa grande. Salida: &lt;proyecto&gt;/ingame/tiendas_mapa/&lt;GTACHIRAQ_CAPTURA&gt;/.
    /// </summary>
    [Explicit("Tiendas y mapa en la escena real: se lanza a mano")]
    [Category("Capturas")]
    public class ShopMapCapturePlayTests
    {
        string outDir;
        GameObject player;
        System.Text.StringBuilder log;

        [UnityTest, Timeout(600000)]
        public IEnumerator ShopsAndMap()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "tiendas_mapa", folder);
            Directory.CreateDirectory(outDir);
            log = new System.Text.StringBuilder();

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            var weather = Object.FindAnyObjectByType<WeatherSystem>();
            var wanted = Object.FindAnyObjectByType<WantedSystem>();
            if (wanted) wanted.Frisks = false;
            var population = Object.FindAnyObjectByType<NpcPopulation>();
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            if (weather) weather.SetHour(13f);
            var inv = player.GetComponent<PlayerInventory>();
            var outfit = player.GetComponent<PlayerOutfit>();
            // Ropa de inicio sin guardar: PlayerPrefs va al registro de Windows y lo comparte el editor del usuario.
            outfit.Wear(ClothingCatalog.StarterOutfit);
            var interactor = player.GetComponent<PlayerInteractor>();
            var minimap = player.GetComponent<Minimap>();
            Assert.IsNotNull(minimap, "El jugador no tiene minimapa (regenera la escena).");

            var counters = Object.FindObjectsByType<ShopCounter>(FindObjectsSortMode.None);
            log.AppendLine($"Mostradores: {counters.Length}");
            foreach (var c in counters.OrderBy(c => c.Stock)) log.AppendLine($"  {c.ShopName} ({c.Stock}) en {c.transform.position:F1}");
            log.AppendLine($"Marcas en el mapa: {MapBlip.All.Count}");
            Assert.IsTrue(counters.Any(c => c.Stock == ShopStock.Market), "hay licorería");
            Assert.IsTrue(counters.Any(c => c.Stock == ShopStock.Pawn), "hay casa de empeños");
            Assert.IsTrue(counters.Any(c => c.Stock == ShopStock.Clothes), "hay tienda de ropa");
            Assert.IsTrue(MapBlip.All.Any(b => b.Icon == MapIcon.Home), "la casa sale en el mapa");

            // 1. Licorería: comprar alitas.
            var market = Nearest(counters, ShopStock.Market);
            yield return GoTo(market);
            inv.AddMoney(1000);
            int money = inv.Money, wings = inv.Items.Count(ItemCatalog.Wings);
            var wingsItem = ShopCatalog.Stock(ShopStock.Market).First(i => i.Id == ItemCatalog.Wings);
            Assert.IsNull(market.Buy(wingsItem, inv, outfit));
            Assert.AreEqual(money - wingsItem.Price, inv.Money, "cobra las alitas");
            Assert.AreEqual(wings + 1, inv.Items.Count(ItemCatalog.Wings));
            log.AppendLine($"Licorería: aviso «{market.Prompt}»; alitas a ${wingsItem.Price}, quedan ${inv.Money}");
            market.Interact(interactor);
            yield return null;
            Assert.IsTrue(market.IsOpen, "se abre el panel");
            yield return Screen("tienda_licores");
            market.Close();

            // 2. Casa de empeños: comprar balas y vender una pistola.
            var pawn = Nearest(counters, ShopStock.Pawn);
            yield return GoTo(pawn);
            var ammo = ShopCatalog.Stock(ShopStock.Pawn).First(i => i.Id == ItemCatalog.Ammo9mm);
            int rounds = inv.Items.Count(ItemCatalog.Ammo9mm);
            Assert.IsNull(pawn.Buy(ammo, inv, outfit));
            Assert.AreEqual(rounds + ShopCatalog.AmmoPack, inv.Items.Count(ItemCatalog.Ammo9mm), "un cargador de balas");
            inv.Pickup(ItemCatalog.Pistol, 1);
            int slot = Enumerable.Range(0, inv.Items.SlotCount).First(i => inv.Items[i].Id == ItemCatalog.Pistol);
            money = inv.Money;
            int got = pawn.SellOne(slot, inv);
            Assert.AreEqual(ShopCatalog.SellPrice(ItemCatalog.Pistol), got, "paga por la pistola");
            Assert.AreEqual(money + got, inv.Money);
            log.AppendLine($"Empeños: balas ×{ShopCatalog.AmmoPack} a ${ammo.Price}; pistola vendida por ${got}");
            pawn.Interact(interactor);
            yield return null;
            yield return Screen("tienda_empenos");
            pawn.Close();

            // 3. Ropa: comprar una prenda que no se tiene y ponérsela.
            var clothes = Nearest(counters, ShopStock.Clothes);
            yield return GoTo(clothes);
            var shirt = ShopCatalog.Stock(ShopStock.Clothes).First(i => !outfit.Outfit.Owns(i.Id));
            Assert.IsNull(clothes.Buy(shirt, inv, outfit));
            Assert.IsTrue(outfit.Outfit.Owns(shirt.Id), "la prenda va al armario");
            Assert.AreEqual(shirt.Id, outfit.Outfit.Equipped(ClothingCatalog.Get(shirt.Id).Slot), "y se la pone");
            Assert.AreEqual("Ya la tienes", clothes.Buy(shirt, inv, outfit));
            log.AppendLine($"Ropa: {shirt.Name} a ${shirt.Price}");
            clothes.Interact(interactor);
            yield return null;
            yield return Screen("tienda_ropa");
            clothes.Close();

            // 4. De noche cierra (menos la de licores) y con la policía detrás no atienden.
            if (weather) weather.SetHour(23.5f);
            yield return null;
            Assert.IsFalse(clothes.IsOpenNow, "la de ropa cierra de noche");
            Assert.IsTrue(market.IsOpenNow, "la de licores, no");
            log.AppendLine($"De noche: «{clothes.Prompt}» / «{market.Prompt}»");
            if (weather) weather.SetHour(13f);
            wanted.Report(Crime.Assault, player.transform.position, ReportSource.Police);
            yield return GoTo(market);
            market.Interact(interactor);
            yield return null;
            Assert.IsFalse(market.IsOpen, "con la policía detrás no atienden");
            log.AppendLine($"Buscado: «{market.Prompt}»");

            // 5. Mapa grande con la búsqueda (se ve la patrulla y la zona).
            if (population) population.Clear();
            for (float t = 0f; t < 12f; t += 0.5f) yield return new WaitForSeconds(0.5f);
            minimap.SetFullMap(true);
            yield return null;
            yield return Screen("mapa_grande_buscado");
            minimap.SetFullMap(false);
            wanted.RemoveAllUnits();
            wanted.Clear(null);

            // 6. Mapa grande desde la manzana central.
            MovePlayer(new Vector3(-10f, 0.2f, -71.5f));
            yield return new WaitForSeconds(1f);
            minimap.SetFullMap(true);
            yield return null;
            yield return Screen("mapa_grande");
            // 7. Con la marca del jugador lejos: la ruta por las calles hasta ella.
            minimap.ClickWaypoint(new Vector3(150f, 0f, 60f));
            minimap.UpdateRoute();
            log.AppendLine($"ruta: {(minimap.Route == null ? "ninguna" : minimap.Route.Count + " nodos")}");
            yield return null;
            yield return Screen("mapa_grande_ruta");
            minimap.ClickWaypoint(new Vector3(150f, 0f, 60f));
            minimap.SetFullMap(false);

            File.WriteAllText(Path.Combine(outDir, "registro.txt"), log.ToString());
            if (minimap) File.WriteAllText(Path.Combine(outDir, "mapa.txt"), $"marco {minimap.Frame.Min} {minimap.Frame.Size}");
        }

        /// <summary>
        /// Interiores y atraco (2026-11-21): se entra andando por la puerta de la de licores, sale el dependiente, se le
        /// atraca (manos arriba, alarma con búsqueda de nivel 2, dinero) y después no te atiende; la persiana no baja con
        /// el jugador dentro; capturas de cada tipo de interior.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator InteriorsAndRobbery()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "tiendas_interiores", folder);
            Directory.CreateDirectory(outDir);
            log = new System.Text.StringBuilder();

            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            var weather = Object.FindAnyObjectByType<WeatherSystem>();
            var wanted = Object.FindAnyObjectByType<WantedSystem>();
            if (wanted) wanted.Frisks = false;
            if (weather) weather.ForceWeather(Weather.Nublado, 0f, instant: true);
            if (weather) weather.SetHour(13f);
            player.GetComponent<PlayerOutfit>().Wear(ClothingCatalog.StarterOutfit);
            var inv = player.GetComponent<PlayerInventory>();
            var cam = Object.FindAnyObjectByType<ThirdPersonCamera>();
            var counters = Object.FindObjectsByType<ShopCounter>(FindObjectsSortMode.None);
            int withInterior = counters.Count(c => c.Interior);
            log.AppendLine($"Tiendas con interior: {withInterior} de {counters.Length}");
            Assert.AreEqual(counters.Length, withInterior, "todas las que venden tienen interior");

            // 1. La de licores: entrar andando por la puerta.
            var market = counters.Where(c => c.Robbery).OrderBy(c => (c.transform.position - player.transform.position).sqrMagnitude).First();
            var root = market.transform.parent;
            var interior = market.Interior;
            var lintel = root.Find("Dintel");
            Assert.IsNotNull(lintel, "hueco de puerta");
            var door = lintel.position;
            door.y = root.position.y + 0.2f;
            MovePlayer(door - root.forward * 3f); // fuera, delante de la puerta (la fachada mira a −Z local)
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(interior.PlayerInside);
            var cc = player.GetComponent<CharacterController>();
            var movement = player.GetComponent<PlayerMovement>();
            if (movement) movement.enabled = false;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                cc.Move(root.forward * 2f * Time.deltaTime + Vector3.down * 2f * Time.deltaTime);
                yield return null;
            }
            if (movement) movement.enabled = true;
            log.AppendLine($"Entrando andando: dentro = {interior.PlayerInside} en {player.transform.position:F2}");
            Assert.IsTrue(interior.PlayerInside, "se entra por la puerta andando");
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(interior.HasClerk, "hay dependiente");
            Assert.Less(Vector3.Distance(interior.Clerk.transform.position, interior.ClerkPost.position), 0.3f, "detrás del mostrador");
            // Delante del mostrador y a un lado, para que se vea al dependiente.
            MovePlayer(market.transform.position - root.forward * 0.9f + root.right * 1.3f);
            if (cam) cam.SetYaw(root.eulerAngles.y - 12f);
            yield return new WaitForSeconds(0.6f);
            log.AppendLine($"Mostrador: «{market.Prompt}»");
            yield return Screen("interior_licores");

            // 2. Atraco.
            var robbery = market.Robbery;
            int money = inv.Money;
            robbery.Step(true, 0.1f);
            Assert.AreEqual(ShopRobbery.Phase.Robbing, robbery.Current);
            Assert.IsTrue(interior.Clerk.HandsUp, "manos arriba");
            Assert.AreEqual(2, wanted.Level, "alarma: búsqueda de nivel 2");
            robbery.Step(true, 3f);
            yield return null;
            yield return Screen("atraco");
            for (int i = 0; i < 6 && robbery.Current == ShopRobbery.Phase.Robbing; i++) robbery.Step(true, 1f);
            Assert.AreEqual(ShopRobbery.Phase.Empty, robbery.Current);
            Assert.Greater(robbery.LastTake, 0);
            Assert.AreEqual(money + robbery.LastTake, inv.Money, "te llevas la caja");
            Assert.IsTrue(robbery.Banned, "después no te atiende");
            log.AppendLine($"Atraco: +${robbery.LastTake}; búsqueda {wanted.Level}; después: «{market.Prompt}»");
            robbery.Step(true, 1f);
            Assert.AreEqual(ShopRobbery.Phase.Empty, robbery.Current, "la caja está vacía: no se atraca otra vez");
            wanted.RemoveAllUnits();
            wanted.Clear(null);

            // 3. El resto de interiores.
            foreach (var (stock, shot) in new[] { (ShopStock.Pawn, "interior_empenos"), (ShopStock.Clothes, "interior_ropa"), (ShopStock.Wings, "interior_comida"), (ShopStock.Accessories, "interior_belleza") })
            {
                var c = Nearest(counters, stock);
                var r = c.transform.parent;
                MovePlayer(c.transform.position - r.forward * 0.9f + r.right * 1.3f);
                if (cam) cam.SetYaw(r.eulerAngles.y - 12f);
                yield return new WaitForSeconds(1.5f);
                log.AppendLine($"{c.ShopName}: dentro = {c.Interior.PlayerInside}, dependiente = {c.Interior.HasClerk}, «{c.Prompt}»");
                Assert.IsTrue(c.Interior.HasClerk, $"{c.ShopName}: dependiente");
                yield return Screen(shot);
            }

            // 4. Cierra con el jugador dentro: no baja la persiana hasta que sale.
            var clothes = Nearest(counters, ShopStock.Clothes);
            var hours = clothes.GetComponentInParent<ShopHours>();
            MovePlayer(clothes.transform.position - clothes.transform.parent.forward * 2f);
            if (weather) weather.SetHour(23f);
            yield return new WaitForSeconds(2.5f);
            var shutter = clothes.transform.parent.Find("PersianaCerrada");
            Assert.IsFalse(shutter.gameObject.activeSelf, "con el jugador dentro no se cierra");
            MovePlayer(clothes.transform.position - clothes.transform.parent.forward * 9f);
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(shutter.gameObject.activeSelf, "al salir, persiana bajada");
            log.AppendLine("Cierre: espera a que salgas y baja la persiana");

            File.WriteAllText(Path.Combine(outDir, "registro.txt"), log.ToString());
        }

        ShopCounter Nearest(ShopCounter[] all, ShopStock stock) =>
            all.Where(c => c.Stock == stock).OrderBy(c => (c.transform.position - player.transform.position).sqrMagnitude).First();

        IEnumerator GoTo(ShopCounter c)
        {
            // Delante del mostrador, dentro de la tienda; espera a que salga el dependiente.
            MovePlayer(c.transform.position + (c.transform.parent.rotation * Vector3.back) * 1f);
            yield return new WaitForSeconds(1.2f);
        }

        void MovePlayer(Vector3 p)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = p;
            cc.enabled = true;
        }

        IEnumerator Screen(string name)
        {
            // En batchmode no hay final de fotograma ni se dibuja OnGUI: sin captura (se lanza con ventana para verla).
            if (Application.isBatchMode)
            {
                log.AppendLine($"Captura {name}: no (batchmode)");
                yield break;
            }
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            // En PPM: el proyecto no tiene el módulo de conversión de imágenes en tiempo de juego (se pasan a PNG fuera).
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
            log.AppendLine($"Captura {name}: {tex.width}×{tex.height}");
            Object.Destroy(tex);
        }
    }
}
