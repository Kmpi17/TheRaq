using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTAChiraq.Editor;
using NUnit.Framework;
using UnityEngine;
using ShopKind = GTAChiraq.Editor.PrototypeSceneBuilder.ShopKind;

namespace GTAChiraq.Tests
{
    /// <summary>Salas de tienda de Blender (blender/tiendas → Models/Tiendas → PrototypeSceneBuilder.ShopRooms).</summary>
    public class ShopRoomTests
    {
        const float TestWidth = 10f, TestDepth = 7.5f, TestHeight = 4.6f, TestDoorX = TestWidth / 2f - 1.4f;

        [Serializable]
        class Sheets
        {
            public Sheet[] fichas;
        }

        [Serializable]
        class Sheet
        {
            public string id, tipo, puerta;
        }

        GameObject shop;

        [TearDown]
        public void TearDown()
        {
            if (shop) UnityEngine.Object.DestroyImmediate(shop);
        }

        static PrototypeSceneBuilder.ShopRoomData TestRoom()
        {
            var room = PrototypeSceneBuilder.LoadShopRoom("prueba");
            Assert.That(room, Is.Not.Null, "falta Models/Tiendas/prueba.json (blender/tiendas/tiendas.py)");
            return room;
        }

        static string Problem(PrototypeSceneBuilder.ShopRoomData room, float width = TestWidth, bool doorLeft = false) =>
            PrototypeSceneBuilder.ShopRoomProblem(room, ShopKind.Market, width, doorLeft);

        [Test]
        public void LocalesDelGenerador_SonLosDeLasFichas()
        {
            string path = Path.Combine(Application.dataPath, "../docs/estructuras/fichas-tiendas/fichas.json");
            var sheets = JsonUtility.FromJson<Sheets>(File.ReadAllText(path)).fichas;
            CollectionAssert.AreEquivalent(sheets.Select(f => $"{f.id} {f.puerta}"),
                PrototypeSceneBuilder.ShopLocals.Select(l => $"{l.Id} {(l.DoorLeft ? "izq" : "der")}"));
        }

        [Test]
        public void SalaDePrueba_SeMontaConTodoLoSuyo()
        {
            var data = TestRoom();
            shop = new GameObject("Local");
            var interior = PrototypeSceneBuilder.BuildShopRoom(shop.transform, data, TestWidth, TestDepth, TestHeight, TestDoorX);
            Physics.SyncTransforms();

            // Se entra por la puerta, se pisa suelo y las paredes y el mostrador paran.
            var half = new Vector3(0.4f, 0.85f, 0.2f);
            Assert.IsFalse(Physics.CheckBox(new Vector3(TestDoorX, 1.1f, 0.1f), half), "hueco de la puerta libre");
            Assert.IsTrue(Physics.CheckBox(new Vector3(0f, 1.1f, 0.1f), half), "pared del frente");
            Assert.IsTrue(Physics.Raycast(new Vector3(TestDoorX, 1.5f, 1f), Vector3.down, out var floor, 2f));
            Assert.AreEqual(0.17f, floor.point.y, 0.01f, "altura del suelo");
            Assert.IsTrue(Physics.Raycast(new Vector3(TestDoorX, 0.8f, 1f), Vector3.forward, out var counter, 6f));
            Assert.AreEqual("Mostrador", counter.collider.name);

            // Reglas de cada mueble: visible, y escalar o cubrirse según su ficha.
            var solids = shop.GetComponentsInChildren<BoxCollider>().GroupBy(c => c.name).ToDictionary(g => g.Key, g => g.First());
            Assert.IsTrue(SolidVisual.IsVisible(solids["Gondola"]));
            Assert.IsFalse(solids["Gondola"].GetComponent<NoClimb>(), "la góndola se salta");
            Assert.IsTrue(solids["Estanteria"].GetComponent<NoClimb>(), "la estantería no se escala");
            Assert.IsTrue(SolidVisual.IsSeeThrough(solids["Cristal"]), "tras el cristal no se cubre");
            Assert.IsFalse(SolidVisual.IsSeeThrough(solids["Mostrador"]));

            var lights = shop.GetComponentsInChildren<Light>();
            Assert.AreEqual(data.lamps.Length, lights.Length);
            Assert.AreEqual(1, lights.Count(l => l.shadows != LightShadows.None), "solo la del techo da sombra");

            // Dependiente detrás del mostrador y mirando a la tienda; el punto de F, delante.
            Assert.IsTrue(interior.Contains(interior.ClerkPost.position));
            Assert.Less(Vector3.Dot(interior.ClerkPost.forward, Vector3.forward), -0.9f);
            var service = shop.transform.Find("Interior/PuntoMostrador");
            Assert.Less(service.position.z, counter.point.z);
            Assert.Greater(interior.ClerkPost.position.z, counter.point.z);
            Assert.AreEqual(1, shop.GetComponentsInChildren<NpcSpot>().Count(s => s.name.StartsWith("SitioDentro")));
            Assert.IsTrue(shop.GetComponentInChildren<IndoorVolume>().Contains(new Vector3(0f, 1.7f, 3f)), "dentro no llueve");

            // Los dos grupos, con sus materiales, y las caras mirando hacia donde dicen sus normales.
            var filters = shop.GetComponentsInChildren<MeshFilter>().Where(f => f.name is "Fijo" or "Detalle").ToArray();
            Assert.AreEqual(2, filters.Length);
            foreach (var f in filters)
            {
                Assert.AreEqual(f.sharedMesh.subMeshCount, f.GetComponent<Renderer>().sharedMaterials.Length);
                CollectionAssert.AllItemsAreNotNull(f.GetComponent<Renderer>().sharedMaterials);
                var v = f.sharedMesh.vertices;
                var n = f.sharedMesh.normals;
                var t = f.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                    Assert.Greater(Vector3.Dot(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]), n[t[i]]), 0f, $"{f.name}: cara al revés");
            }
        }

        [Test]
        public void DeLejos_SeApaganDetalleYLuces_YNuncaLosColliders()
        {
            var data = TestRoom();
            shop = new GameObject("Local");
            var interior = PrototypeSceneBuilder.BuildShopRoom(shop.transform, data, TestWidth, TestDepth, TestHeight, TestDoorX);
            var lights = shop.GetComponentsInChildren<Light>();
            var ceiling = lights.Single(l => l.shadows != LightShadows.None);
            var colliders = shop.GetComponentsInChildren<Collider>();
            bool Drawn(string name) => shop.GetComponentsInChildren<Renderer>().Single(r => r.name == name).enabled;
            void Check(float z, bool near, bool shadow, string where)
            {
                interior.ShowFor(new Vector3(TestDoorX, 0f, z));
                Assert.IsTrue(Drawn("Fijo"), $"{where}: paredes, suelo y mostrador siempre");
                Assert.AreEqual(near, Drawn("Detalle"), $"{where}: detalle");
                Assert.IsTrue(lights.All(l => l.enabled == near), $"{where}: luces");
                Assert.AreEqual(shadow, ceiling.shadows != LightShadows.None, $"{where}: sombra");
                Assert.IsTrue(colliders.All(c => c.enabled), $"{where}: colliders");
            }

            Check(-80f, near: false, shadow: false, "lejos");
            Check(-20f, near: true, shadow: false, "acera de enfrente");
            Check(-1f, near: true, shadow: true, "en la puerta");
            Check(3f, near: true, shadow: true, "dentro");
            Check(-20f, near: true, shadow: false, "al salir");
            Check(-80f, near: false, shadow: false, "otra vez lejos");
        }

        [Test]
        public void LuzQueParpadea_LlevaSuTubo()
        {
            var data = TestRoom();
            var tube = data.materials.First(m => m.glow > 0f).name;
            data.lamps.Single(l => !l.shadows).flicker = tube;
            shop = new GameObject("Local");
            PrototypeSceneBuilder.BuildShopRoom(shop.transform, data, TestWidth, TestDepth, TestHeight, TestDoorX);

            var flicker = shop.GetComponentsInChildren<LightFlicker>().Single();
            Assert.AreEqual(LightShadows.None, flicker.GetComponent<Light>().shadows, "la luz que se pidió");
            var fields = new UnityEditor.SerializedObject(flicker);
            var renderer = (Renderer)fields.FindProperty("tube").objectReferenceValue;
            Assert.AreEqual(tube, renderer.sharedMaterials[fields.FindProperty("tubeMaterial").intValue].name);
        }

        [Test]
        public void UnaSalaQueNoEncaja_NoVale()
        {
            Assert.IsNull(Problem(TestRoom()));
            StringAssert.Contains("ancho", Problem(TestRoom(), width: 12f));
            StringAssert.Contains("puerta", Problem(TestRoom(), doorLeft: true));
            var room = TestRoom();
            room.points = room.points.Where(p => p.name != "pagar").ToArray();
            StringAssert.Contains("pagar", Problem(room));
            Assert.IsNull(PrototypeSceneBuilder.LoadShopRoom("no_existe"));
        }

        static IEnumerable<string> ExportedRooms() =>
            Directory.GetFiles(PrototypeSceneBuilder.ShopRoomsDir, "*.json").Select(Path.GetFileNameWithoutExtension);

        [TestCaseSource(nameof(ExportedRooms))]
        public void TodaSalaExportada_TieneSusPuntosYTexturas(string id)
        {
            var room = PrototypeSceneBuilder.LoadShopRoom(id);
            var local = PrototypeSceneBuilder.ShopLocals.FirstOrDefault(l => l.Id == id);
            Assert.IsTrue(local != null || id == "prueba", $"{id} no es de ningún local");
            foreach (var name in PrototypeSceneBuilder.RequiredShopPoints(local?.Kind ?? ShopKind.Market))
                Assert.IsNotNull(room.Point(name), $"falta el punto {name}");
            foreach (var m in room.materials) FileAssert.Exists($"{PrototypeSceneBuilder.ShopRoomsDir}/{m.texture}.png");
        }
    }
}
