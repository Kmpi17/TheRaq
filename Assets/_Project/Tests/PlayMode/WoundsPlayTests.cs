using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Heridas y sangre en juego (2026-11-22), con un cuerpo mínimo que tiene los huesos de <c>BuildPlayerBody</c> por
    /// nombre: un tiro en el pecho sangra y baja la vida con el tiempo, deja sangre en el suelo y en la ropa; el chaleco
    /// se ve mientras quede; al revivir se quitan las manchas.
    /// </summary>
    public class WoundsPlayTests
    {
        GameObject ground, body;

        [TearDown]
        public void TearDown()
        {
            if (ground) Object.Destroy(ground);
            if (body) Object.Destroy(body);
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name is "SangreSuelo" or "SangreParticulas") Object.Destroy(go);
        }

        Health MakeBody()
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = Vector3.one * 3f;
            body = new GameObject("Cuerpo de prueba");
            body.transform.position = new Vector3(0f, 0f, 0f);
            var model = new GameObject("Modelo").transform;
            model.SetParent(body.transform, false);
            Transform J(string name, Transform parent, Vector3 pos)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.localPosition = pos;
                return t;
            }
            var pelvis = J("Cuerpo", model, new Vector3(0f, 0.92f, 0f));
            var spine = J("Columna", pelvis, new Vector3(0f, 0.05f, 0f));
            J("Craneo", spine, new Vector3(0f, 0.61f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "Izq" : "Der";
                var sh = J("Hombro" + s, spine, new Vector3(side * 0.235f, 0.45f, 0f));
                var el = J("Codo" + s, sh, new Vector3(0f, -0.3f, 0f));
                J("Mano" + s, el, new Vector3(0f, -0.3f, 0f));
                var hip = J("Cadera" + s, pelvis, new Vector3(side * 0.1f, -0.02f, 0f));
                var knee = J("Rodilla" + s, hip, new Vector3(0f, -0.44f, 0f));
                J("Tobillo" + s, knee, new Vector3(0f, -0.4f, 0f));
            }
            body.layer = 7; // como los NPC: la sangre no se pega a ellos
            var col = body.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.height = 1.6f;
            return body.AddComponent<Health>();
        }

        [UnityTest]
        public IEnumerator ChestShotBleedsAndLeavesBlood()
        {
            var h = MakeBody();
            yield return null;
            var chest = new Vector3(0f, 1.3f, 0.15f);
            h.TakeDamage(new DamageInfo(30f, DamageKind.Bullet, chest, Vector3.back, null));
            Assert.AreEqual(BodyZone.Torso, h.LastHitZone);
            Assert.IsTrue(h.Wounds.Bleeding, "una bala en el pecho sangra");
            float before = h.Pool.Current;
            yield return new WaitForSeconds(2f);
            Assert.Less(h.Pool.Current, before - 1f, "y baja la vida");
            Assert.IsTrue(GameObject.Find("SangreSuelo"), "sangre en el suelo");
            bool stain = false;
            foreach (var t in body.GetComponentsInChildren<Transform>()) stain |= t.name == BloodFx.StainName;
            Assert.IsTrue(stain, "mancha en la ropa");

            h.Revive();
            yield return null;
            stain = false;
            foreach (var t in body.GetComponentsInChildren<Transform>()) stain |= t.name == BloodFx.StainName;
            Assert.IsFalse(stain, "al revivir se quitan las manchas");
            Assert.IsFalse(h.Wounds.Bleeding);
        }

        [UnityTest]
        public IEnumerator LegShotsMakeHimLimpOnTheRightSide()
        {
            var h = MakeBody();
            yield return null;
            // Muslo izquierdo (x negativa).
            var thigh = new Vector3(-0.1f, 0.65f, 0.1f);
            h.TakeDamage(new DamageInfo(50f, DamageKind.Bullet, thigh, Vector3.back, null));
            h.TakeDamage(new DamageInfo(50f, DamageKind.Bullet, thigh, Vector3.back, null));
            Assert.AreEqual(BodyZone.Leg, h.LastHitZone);
            Assert.AreEqual(-1, h.Wounds.LimpSide);
            Assert.GreaterOrEqual(h.Wounds.Limp, 0.84f);
        }

        [UnityTest]
        public IEnumerator VestShowsWhileThereIsArmor()
        {
            var h = MakeBody();
            h.AddArmor(50f);
            yield return null;
            yield return new WaitForSeconds(0.4f);
            var vest = body.transform.Find("Modelo/Cuerpo/Columna/ChalecoAntibalasVisible");
            Assert.IsTrue(vest && vest.gameObject.activeSelf, "el chaleco se ve");
            h.TakeDamage(new DamageInfo(200f, DamageKind.Bullet, new Vector3(0f, 1.3f, 0.15f), Vector3.back, null)); // gasta el chaleco (y mata)
            Assert.AreEqual(0f, h.Pool.Armor, 0.01f);
        }
    }
}
