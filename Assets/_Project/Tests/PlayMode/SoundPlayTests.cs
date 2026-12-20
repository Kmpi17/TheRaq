using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>Sonido en juego: los golpes del coche se oyen y la bocina del tren sale de la locomotora de cabeza.</summary>
    public class SoundPlayTests
    {
        GameObject made;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return TestScenes.Fresh();
        }

        [TearDown]
        public void TearDown()
        {
            if (made) Object.Destroy(made);
        }

        [UnityTest]
        public IEnumerator CarDoorAndCrashSourceIsAudible()
        {
            var car = TestCars.Sedan(new Vector3(0f, 0.3f, 0f), out made);
            yield return null;
            car.PlayDoorSound();
            yield return null;
            AudioSource impacts = null;
            foreach (var s in made.GetComponents<AudioSource>()) if (!s.clip) impacts = s;
            Assert.IsNotNull(impacts, "la fuente de golpes es la que no tiene bucle");
            Assert.Greater(impacts.volume, 0.5f, "con volumen 0, PlayOneShot no suena");
        }

        [UnityTest]
        public IEnumerator TrainHornSoundsFromTheLeadingLocomotiveBothWays()
        {
            made = new GameObject("TrenPrueba");
            made.SetActive(false);
            var train = made.AddComponent<FreightTrain>();
            made.GetComponent<Rigidbody>().useGravity = false;
            train.Configure(-60f, 60f, 0f, 0f, 40f, 40f, new[] { 0f });
            made.SetActive(true);
            var horn = made.GetComponentInChildren<AudioSource>();
            Assert.LessOrEqual(horn.maxDistance, 200f, "no se oye en todo el mapa");

            Time.timeScale = 20f;
            try
            {
                foreach (int way in new[] { 1, -1 })
                {
                    float limit = Time.time + 200f;
                    while (!(train.Running && train.Direction == way && Mathf.Abs(train.Center) < 30f) && Time.time < limit)
                        yield return new WaitForFixedUpdate();
                    Assert.AreEqual(way, train.Direction);
                    Assert.Greater((horn.transform.position.x - made.transform.position.x) * way, 15f, "va en la cabeza del tren");
                }
            }
            finally { Time.timeScale = 1f; }
        }
    }
}
