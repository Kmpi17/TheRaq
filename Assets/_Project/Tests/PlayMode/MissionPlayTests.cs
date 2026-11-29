using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>Las misiones de Teddy en la escena real: carteles (ir a tres sitios) y la de Dunmore (enemigos y policía).</summary>
    [Explicit("Escena real: se lanza a mano")]
    public class MissionPlayTests
    {
        GameObject player;

        void MovePlayer(Vector3 to)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = to + Vector3.up * 0.1f;
            Physics.SyncTransforms();
            cc.enabled = true;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PostersThenDunmore()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            player = GameObject.FindWithTag("Player");
            WeatherSystem.Instance.SetHour(12f);
            // Desde 2026-11-29 los encargos se piden en el móvil del jugador (PlayerPhone, T).
            var phone = player.GetComponent<PlayerPhone>();
            Assert.IsNotNull(phone, "el jugador lleva móvil (regenera la escena)");
            Assert.AreEqual(0, MissionRunner.Completed);
            var inv = player.GetComponent<PlayerInventory>();
            int money = inv.Money;

            // 1: carteles.
            Assert.IsTrue(phone.StartNextMission());
            var runner = player.GetComponent<MissionRunner>();
            Assert.IsTrue(runner && runner.Active);
            Assert.AreEqual("carteles", runner.Current.Id);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(runner.Target.HasValue, "el paso tiene sitio en el mapa");
                int step = runner.StepIndex;
                MovePlayer(runner.Target.Value);
                float t = 0f;
                while (runner.Active && runner.StepIndex == step && t < 8f) { t += Time.deltaTime; yield return null; }
                Assert.IsTrue(!runner.Active || runner.StepIndex == step + 1, $"paso {i}: no avanza en el sitio");
            }
            Assert.IsFalse(runner.Active);
            Assert.AreEqual(1, MissionRunner.Completed);
            Assert.AreEqual(money + 250, inv.Money);

            // 3: Dunmore (con rango suficiente).
            MissionRunner.Completed = 2;
            MusicCareer.Shared.AddFame(150);
            Assert.That(phone.TeddySays(out bool canStart), Does.Contain("Dunmore"));
            Assert.IsTrue(canStart);
            Assert.IsTrue(phone.StartNextMission());
            Assert.AreEqual("respuesta", runner.Current.Id);
            var target = runner.Target.Value;
            MovePlayer(target + new Vector3(0f, 0f, -40f));
            float w = 0f;
            while (runner.Enemies.Count == 0 && w < 3f) { w += Time.deltaTime; yield return null; }
            Assert.AreEqual(3, runner.Enemies.Count, "salen al acercarse");
            yield return new WaitForSeconds(1f);
            foreach (var e in runner.Enemies)
            {
                Assert.IsTrue(e && e.Pinned && !e.Dead, "siguen ahí (no los quita la población)");
                var h = e.GetComponent<Health>();
                h.TakeDamage(new DamageInfo(1000f, DamageKind.Bullet, e.transform.position + Vector3.up * 1.6f, Vector3.forward, player));
            }
            yield return null;
            yield return null;
            // Sin policía detrás, el paso de quitársela se cumple solo y la misión acaba ya.
            Assert.IsTrue(!runner.Active || runner.Step.Kind == StepKind.LoseWanted, "tras los tres, solo queda la policía");
            WantedSystem.Instance.Clear("test");
            yield return null;
            yield return null;
            Assert.IsFalse(runner.Active);
            Assert.AreEqual(3, MissionRunner.Completed);
        }
    }
}
