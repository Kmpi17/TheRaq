using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Aspecto del personaje de Blender: peinado y cara según el número de aspecto (<see cref="SkinnedLooks.Look"/>).</summary>
    public class SkinnedLooksTests
    {
        SkinnedLooks looks;

        [SetUp]
        public void SetUp()
        {
            looks = new GameObject("Aspecto").AddComponent<SkinnedLooks>();
            looks.hairs = new[] { "Trenzas", "Degradado", "Rastas", "Twists", "" };
            looks.faces = new[] { Texture2D.whiteTexture, Texture2D.blackTexture, Texture2D.grayTexture, Texture2D.redTexture };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(looks.gameObject);

        [Test]
        public void LookZeroIsThePlayers()
        {
            var (hair, face) = looks.Look(0, false);
            Assert.AreEqual("Trenzas", hair);
            Assert.AreEqual(0, face);
        }

        [Test]
        public void EveryHairAndFaceComesOut()
        {
            var hairs = new System.Collections.Generic.HashSet<string>();
            var faces = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 40; i++)
            {
                var (hair, face) = looks.Look(i, false);
                hairs.Add(hair);
                faces.Add(face);
            }
            Assert.AreEqual(5, hairs.Count);
            Assert.AreEqual(4, faces.Count);
        }

        [Test]
        public void UniformOnlyShortHair()
        {
            for (int i = 0; i < 20; i++)
                CollectionAssert.Contains(SkinnedLooks.ShortHairs, looks.Look(i, true).hair);
        }

        [Test]
        public void NegativeLookIsValid()
        {
            var (hair, face) = looks.Look(int.MinValue + 1, false);
            CollectionAssert.Contains(looks.hairs, hair);
            Assert.That(face, Is.InRange(0, 3));
        }

        [Test]
        public void EveryCatalogStyleHasAPrice()
        {
            foreach (var def in ClothingCatalog.All)
                Assert.Greater(ShopCatalog.ClothingPrice(def), 0, def.Id);
        }
    }
}
