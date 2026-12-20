using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Las salas de tienda de Blender en la escena real (#82): vale para todas las que haya, así que una sala nueva entra
    /// sola. Se entra andando, sale el dependiente, se llega a todos sus puntos por la malla y se compra.
    /// </summary>
    [Category("Escena")]
    public class ShopRoomPlayTests
    {
        GameObject player;

        IEnumerator LoadScene()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            if (NpcPopulation.Instance) NpcPopulation.Instance.AutoSpawn = false;
            WeatherSystem.Instance.ForceWeather(Weather.Nublado, 0f, instant: true);
            WeatherSystem.Instance.SetHour(13f);
            if (WantedSystem.Instance) WantedSystem.Instance.Frisks = false;
            player = GameObject.FindWithTag("Player");
            player.GetComponent<PlayerOutfit>().Wear(ClothingCatalog.StarterOutfit);
        }

        static Transform Room(ShopInterior shop) => shop.transform.Find("Interior")?.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Sala_"));

        static Vector3 Doorway(ShopInterior shop)
        {
            var door = shop.transform.Find("Dintel").position;
            door.y = shop.transform.position.y;
            return door;
        }

        void MovePlayer(Vector3 p)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = p;
            cc.enabled = true;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TodaSala_SeEntraSeLlegaYSeCompra()
        {
            yield return LoadScene();
            var shops = Object.FindObjectsByType<ShopInterior>(FindObjectsSortMode.None).Where(s => Room(s)).ToArray();
            Assert.IsNotEmpty(shops, "ninguna sala de Blender en la escena (regenérala)");
            var movement = player.GetComponent<PlayerMovement>();
            var cc = player.GetComponent<CharacterController>();
            foreach (var shop in shops)
            {
                string id = Room(shop).name;
                var root = shop.transform;

                // Entrar andando desde la acera.
                MovePlayer(Doorway(shop) - root.forward * 3f + Vector3.up * 0.2f);
                yield return new WaitForSeconds(0.5f);
                Assert.IsFalse(shop.PlayerInside, $"{id}: empieza fuera");
                movement.enabled = false;
                for (float t = 0f; t < 3f; t += Time.deltaTime)
                {
                    cc.Move((root.forward * 2f + Vector3.down * 2f) * Time.deltaTime);
                    yield return null;
                }
                movement.enabled = true;
                yield return null;
                Assert.IsTrue(shop.PlayerInside, $"{id}: se entra andando");

                // El dependiente, en su sitio.
                for (float t = 0f; t < 5f && !shop.HasClerk; t += Time.deltaTime) yield return null;
                Assert.IsTrue(shop.HasClerk, $"{id}: hay dependiente");
                Assert.Less(Vector3.Distance(shop.Clerk.transform.position, shop.ClerkPost.position), 0.3f, $"{id}: el dependiente, en su puesto");

                // Un NPC llega desde la acera a cada punto de clientes.
                Assert.IsTrue(NavMesh.SamplePosition(Doorway(shop) - root.forward * 2f, out var street, 1.5f, NavMesh.AllAreas), $"{id}: malla en la acera");
                foreach (var point in CustomerPoints(shop))
                {
                    var path = new NavMeshPath();
                    Assert.IsTrue(NavMesh.SamplePosition(point.position, out var near, 0.6f, NavMesh.AllAreas), $"{id}: sin malla en {point.name}");
                    Assert.Less(Mathf.Abs(near.position.y - point.position.y), 0.4f, $"{id}: {point.name} cae encima de un mueble");
                    Assert.IsTrue(NavMesh.CalculatePath(street.position, near.position, NavMesh.AllAreas, path));
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"{id}: no se llega a {point.name}");
                }

                // Y uno de verdad cruza la puerta y llega a donde se paga.
                var pay = CustomerPoints(shop).FirstOrDefault(t => t.name == "Punto_pagar");
                if (pay)
                {
                    MovePlayer(shop.transform.TransformPoint(shop.RoomCenter + Vector3.left * shop.RoomSize.x * 0.3f));
                    var customer = NpcPopulation.Instance.Spawn(Faction.None, NpcRole.Civilian, false, street.position, false, default, 0f);
                    customer.enabled = false; // solo las piernas: que no decida irse
                    var agent = customer.GetComponent<NavMeshAgent>();
                    agent.isStopped = false;
                    agent.speed = 2f;
                    agent.SetDestination(pay.position);
                    float left = 30f;
                    while (left > 0f && Vector3.Distance(customer.transform.position, pay.position) > 0.8f)
                    {
                        left -= Time.deltaTime;
                        yield return null;
                    }
                    Assert.Greater(left, 0f, $"{id}: el cliente se queda en {customer.transform.position} y no llega a {pay.position}");
                    Object.Destroy(customer.gameObject);
                }

                // Comprar, donde se vende.
                var counter = shop.GetComponentInChildren<ShopCounter>();
                if (!counter) continue;
                var item = ShopCatalog.Stock(counter.Stock).FirstOrDefault(i => !i.Clothing);
                if (item.Id == null) continue;
                var inventory = player.GetComponent<PlayerInventory>();
                inventory.AddMoney(item.Price);
                int money = inventory.Money;
                Assert.IsNull(counter.Buy(item, inventory, player.GetComponent<PlayerOutfit>()), $"{id}: se compra");
                Assert.AreEqual(money - item.Price, inventory.Money, $"{id}: cobra");
            }
        }

        static IEnumerable<Transform> CustomerPoints(ShopInterior shop) => Room(shop).Cast<Transform>().Where(t =>
            t.name.StartsWith("SitioDentro_") || new[] { "jugador", "pagar", "cola", "mirar", "espera", "asiento" }.Any(n => t.name.StartsWith("Punto_" + n)));

        /// <summary>
        /// Las 4 capturas de un local que se le enseñan al usuario (#74): desde la puerta, hacia la caja, hacia la puerta y el
        /// objeto único → ingame/tiendas_interiores/&lt;GTACHIRAQ_CAPTURA&gt;/ (PPM). Con GTACHIRAQ_LOCAL="id x z" se elige el
        /// local, también uno que aún sea de cajas (el «antes»; sin objeto único). Vale en batchmode.
        /// </summary>
        [UnityTest, Explicit("Capturas: se lanza a mano"), Category("Capturas"), Timeout(600000)]
        public IEnumerator CaptureRoom()
        {
            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            string place = System.Environment.GetEnvironmentVariable("GTACHIRAQ_LOCAL");
            if (string.IsNullOrEmpty(place)) place = "licores_franja 89 93";
            var parts = place.Split(' ');
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            var front = new Vector3(float.Parse(parts[1], invariant), 0f, float.Parse(parts[2], invariant));
            string outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "tiendas_interiores", folder);
            Directory.CreateDirectory(outDir);

            yield return LoadScene();
            player.GetComponent<PlayerMovement>().enabled = false;
            Object.FindAnyObjectByType<ThirdPersonCamera>().enabled = false;
            var shop = Object.FindObjectsByType<ShopInterior>(FindObjectsSortMode.None).OrderBy(s => Vector3.Distance(s.transform.position, front)).First();
            Assert.Less(Vector3.Distance(shop.transform.position, front), 3f, $"no hay ninguna tienda en {front}");
            var root = shop.transform;
            var service = root.Find("Interior/PuntoMostrador").position;
            var door = Doorway(shop);
            MovePlayer(service);
            for (float t = 0f; t < 5f && !shop.HasClerk; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false; // no tapa la vista
            foreach (var f in Object.FindObjectsByType<LightFlicker>(FindObjectsSortMode.None)) f.enabled = false; // siempre la misma luz

            var eye = Vector3.up * 1.7f;
            var center = root.TransformPoint(shop.RoomCenter);
            center.y = door.y;
            var clerk = shop.ClerkPost.position;
            var views = new List<(string name, Vector3 from, Vector3 at)>
            {
                ("1_desde_la_puerta", door + root.forward * 0.5f + eye, Vector3.Lerp(center, clerk, 0.35f) + Vector3.up * 1.2f),
                ("2_hacia_la_caja", service - root.forward * 1.1f + eye, clerk + Vector3.up * 1.35f),
                ("3_hacia_la_puerta", service - root.forward * 0.9f + Vector3.Project(center - door, root.right).normalized * 2f + eye, door + Vector3.up * 1.2f),
            };
            var unique = Room(shop) ? Room(shop).Find("Punto_objeto") : null;
            if (unique) views.Add(("4_objeto_unico", unique.position - root.forward * 1.9f + root.right * 0.5f + Vector3.up * 0.25f, unique.position));
            foreach (var (name, from, at) in views)
            {
                Camera.main.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                Camera.main.fieldOfView = name[0] == '4' ? 45f : 65f;
                yield return null;
                ShopInteriorPlayTests.Save(Camera.main, Path.Combine(outDir, $"{parts[0]}_{name}.ppm"));
            }
        }
    }
}
