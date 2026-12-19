using System.Collections.Generic;
using System.Linq;
using GTAChiraq.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace GTAChiraq.Tests
{
    /// <summary>CITY FASHIONS en la franja de negocios (#80): con el interruptor apagado no sale; encendido, cabe y se anda.</summary>
    public class ClothingStoreTests
    {
        GameObject strip;
        NavMeshDataInstance navMesh;

        [TearDown]
        public void TearDown()
        {
            navMesh.Remove();
            if (strip) Object.DestroyImmediate(strip);
        }

        Transform Named(string name) => strip.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        [Test]
        public void Apagada_LaCalleSigueComoHoy()
        {
            strip = PrototypeSceneBuilder.BuildShopsStripAlone(false);
            Assert.IsNull(Named("Local_Clothes"));
            Assert.IsNotNull(Named("Local_Checks"), "CHECKS CASHED");
            Assert.IsNotNull(Named("SolarVacio"), "el solar");
            Assert.AreEqual(new Vector3(59f, 0f, 97f), Named("SolarNegocios").position, "los de Dunmore, en el solar");
        }

        [Test]
        public void Encendida_CabeEntreElPolloYLaDeLicores()
        {
            strip = PrototypeSceneBuilder.BuildShopsStripAlone(true);
            Assert.IsNull(Named("Local_Checks"));
            Assert.IsNull(Named("SolarVacio"));
            var store = Named("Local_Clothes");
            var bounds = BoundsOf(store);
            Assert.Less(BoundsOf(Named("Local_Chicken")).max.x + 3f, bounds.min.x, "pasillo con el pollo");
            Assert.Less(bounds.max.x + 3f, BoundsOf(Named("Local_Market")).min.x, "hueco con la de licores");
            Assert.Greater(bounds.min.z, 90f, "no pisa la acera de la calle");
        }

        [Test]
        public void Encendida_ElPasilloSeAndaYCabenLosCuatro()
        {
            strip = PrototypeSceneBuilder.BuildShopsStripAlone(true);
            BakeNavMesh();
            var street = OnMesh(new Vector3(56f, 0f, 91f), "acera");
            var spot = Named("PasilloNegocios").GetComponent<NpcSpot>();
            Assert.AreEqual(4, spot.Capacity);
            Assert.AreEqual(Faction.Dunmore, spot.Faction);
            var people = Enumerable.Range(0, 4).Select(i => new GameObject("Dunmore" + i)).ToList();
            try
            {
                var places = people.Select(p => OnMesh(spot.Claim(p), "plaza del pasillo")).ToList();
                foreach (var p in places) AssertPath(street, p, "de la acera a la plaza");
                for (int i = 0; i < 4; i++)
                    for (int j = i + 1; j < 4; j++)
                        Assert.Greater(Vector3.Distance(places[i], places[j]), 1f, "no se pisan");
            }
            finally
            {
                people.ForEach(Object.DestroyImmediate);
            }
            AssertPath(street, OnMesh(new Vector3(56f, 0f, 101f), "fondo del pasillo"), "hasta el patio de atrás");
        }

        [Test]
        public void ElEscaparateSoloEnsenaLoQueSeVendeDentro()
        {
            strip = PrototypeSceneBuilder.BuildShopsStripAlone(true);
            var store = Named("Local_Clothes");
            var sold = new HashSet<string>(ShopCatalog.Stock(store.GetComponentInChildren<ShopCounter>().Stock).Where(i => i.Clothing).Select(i => i.Id));
            CollectionAssert.IsSubsetOf(PrototypeSceneBuilder.ClothingDisplayItems, sold);

            var mannequins = store.GetComponentsInChildren<LODGroup>().Where(g => g.name == "Maniqui").ToArray();
            Assert.That(mannequins.Length, Is.InRange(4, 6));
            foreach (var m in mannequins)
            {
                var size = m.transform.Find("Cerca").GetComponent<MeshFilter>().sharedMesh.bounds.size;
                Assert.That(size.y, Is.InRange(1.3f, 1.75f), "cuerpo entero, sin cabeza");
            }
            var detail = store.GetComponent<ShopInterior>().Detail;
            Assert.IsFalse(mannequins.SelectMany(m => m.GetComponentsInChildren<Renderer>()).Any(detail.Contains), "no se apagan con la sala");
        }

        [Test]
        public void DeNoche_LasPersianasCierranLaPuertaYQuedaElLetrero()
        {
            strip = PrototypeSceneBuilder.BuildShopsStripAlone(true);
            var store = Named("Local_Clothes");
            var hours = store.GetComponent<ShopHours>();
            float doorX = store.Find("Dintel").localPosition.x;
            // La cápsula del jugador, de la acera al interior.
            bool DoorBlocked()
            {
                Physics.SyncTransforms();
                return Physics.CapsuleCast(store.TransformPoint(new Vector3(doorX, 0.6f, -1.6f)), store.TransformPoint(new Vector3(doorX, 1.5f, -1.6f)),
                    0.35f, store.forward, 3f);
            }

            hours.Show(true);
            Assert.IsFalse(DoorBlocked(), "abierta se entra");
            hours.Show(false);
            Assert.IsTrue(DoorBlocked(), "cerrada no");
            Assert.IsNotEmpty(store.Find("PersianaCerrada").GetComponentsInChildren<Renderer>().Where(r => r.name == "Grafiti"));
            Assert.IsNotNull(store.GetComponentInChildren<NightLight>(), "luz del letrero");
        }

        static Bounds BoundsOf(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Solo la franja, con el agente y el vóxel de la malla del mundo.</summary>
        void BakeNavMesh()
        {
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(strip.transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.2f;
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(new Vector3(60f, 0f, 95f), new Vector3(120f, 30f, 40f)), Vector3.zero, Quaternion.identity);
            navMesh = NavMesh.AddNavMeshData(data);
        }

        static Vector3 OnMesh(Vector3 point, string what)
        {
            Assert.IsTrue(NavMesh.SamplePosition(point, out var hit, 0.5f, NavMesh.AllAreas), $"{what}: fuera de la malla");
            var off = hit.position - point;
            off.y = 0f;
            Assert.Less(off.magnitude, 0.35f, $"{what}: a desmano");
            return hit.position;
        }

        static void AssertPath(Vector3 from, Vector3 to, string what)
        {
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path), what);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, what);
        }
    }
}
