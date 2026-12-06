using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>Puertas con bisagras y puerta del coche (2026-12-03): curvas, sentido de giro y ritmo de forzar.</summary>
    public class DoorTests
    {
        [Test]
        public void OpenCurve_StartsClosedEndsOpenAndOvershootsALittle()
        {
            Assert.AreEqual(0f, DoorMath.Open(0f), 1e-4f);
            Assert.AreEqual(1f, DoorMath.Open(1f), 1e-4f);
            float max = 0f;
            for (float u = 0f; u <= 1f; u += 0.01f) max = Mathf.Max(max, DoorMath.Open(u));
            Assert.Greater(max, 1.01f, "abrir de un empujón se pasa un poco del tope");
            Assert.Less(max, 1.12f, "pero poco");
            Assert.Greater(DoorMath.Open(0.3f), 0.6f, "sale deprisa");
        }

        [Test]
        public void CloseCurve_GoesFromOpenToShutWithASmallBounce()
        {
            Assert.AreEqual(1f, DoorMath.Close(0f), 1e-4f);
            Assert.AreEqual(0f, DoorMath.Close(1f), 1e-4f);
            Assert.Greater(DoorMath.Close(0.2f), DoorMath.Close(0.6f), "va cerrándose");
            Assert.Greater(DoorMath.Close(0.9f), 0f, "rebota contra el marco");
            Assert.Less(DoorMath.Close(0.9f), 0.05f);
        }

        [Test]
        public void SlamCurve_HitsTheStopFastAndSettlesOpen()
        {
            Assert.AreEqual(0f, DoorMath.Slam(0f), 1e-4f);
            Assert.AreEqual(1f, DoorMath.Slam(0.22f), 1e-3f, "al tope casi de golpe");
            Assert.AreEqual(1f, DoorMath.Slam(1f), 1e-3f, "se queda abierta");
            float min = 1f;
            for (float u = 0.25f; u < 1f; u += 0.01f) min = Mathf.Min(min, DoorMath.Slam(u));
            Assert.Less(min, 0.95f, "rebota");
        }

        [TestCase(1f, 0f, 0f, 0f, 0f, 1f)]   // hoja hacia +x (bisagra a la izquierda), abre hacia +z
        [TestCase(-1f, 0f, 0f, 0f, 0f, 1f)]  // hoja hacia −x (bisagra a la derecha), abre hacia +z
        [TestCase(0f, 0f, -1f, -1f, 0f, 0f)] // puerta de coche: hoja hacia atrás, abre hacia fuera (−x)
        public void SignedOpenAngle_TurnsTheLeafTowardTheOpenSide(float lx, float ly, float lz, float tx, float ty, float tz)
        {
            var leaf = new Vector3(lx, ly, lz);
            var toward = new Vector3(tx, ty, tz);
            float angle = DoorMath.SignedOpenAngle(leaf, toward, 90f);
            var opened = Quaternion.AngleAxis(angle, Vector3.up) * leaf;
            Assert.Greater(Vector3.Dot(opened, toward), 0.99f, $"girando {angle}° la hoja va a {opened}");
        }

        [Test]
        public void ForceRhythm_AlternatesWorkingAndTestingTheHandle()
        {
            bool sawWork = false, sawProbe = false;
            for (float t = 0f; t < 3f; t += 0.02f)
            {
                float busy = VehicleEntry.ForceRhythm(t, out float probe);
                Assert.That(busy, Is.InRange(0f, 1f));
                Assert.That(probe, Is.InRange(0f, 1f));
                if (busy > 0.9f) sawWork = true;
                if (probe > 0.9f) sawProbe = true;
                Assert.IsFalse(busy > 0.9f && probe > 0.1f, "no prueba el tirador mientras hurga");
            }
            Assert.IsTrue(sawWork && sawProbe);
        }

        [Test]
        public void CarDoor_GuessedFromCollidersPutsStandPointsOutsideTheDoorSwing()
        {
            var car = new GameObject("Coche");
            try
            {
                var box = car.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.95f, 0f);
                box.size = new Vector3(1.9f, 0.9f, 4.6f);
                var vehicle = car.AddComponent<VehicleController>();
                var door = CarDoor.For(vehicle);
                Assert.IsNotNull(door);
                float len = door.DoorLength;
                foreach (var p in new[] { door.StandAside, door.StandToClose })
                {
                    var local = door.Local(p);
                    var hingeLocal = new Vector3(door.SideX, local.y, door.Local(door.SeatRoot).z + 1f); // la bisagra, 1 m por delante del asiento
                    Assert.Less(local.x, door.SideX - 0.3f, "fuera de la chapa");
                    Assert.Greater(Vector3.Distance(local, hingeLocal), len - 0.05f, $"{local} queda en el barrido de la puerta");
                }
                Assert.Less(door.Local(door.StandInOpening).x, door.SideX - 0.2f, "para meterse se pone fuera de la chapa");
                Assert.Greater(door.SeatHeight, 0.4f);
                Assert.Less(door.SeatHeight, 0.8f);
            }
            finally
            {
                Object.DestroyImmediate(car);
            }
        }
    }
}
