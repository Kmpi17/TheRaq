using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Girar en el sitio apuntando (2026-12-13, fase 2b del plan de animaciones con Blender): mientras el cuerpo sigue a
    /// la cámara, los pies se quedan donde pisan hasta que dan el paso de giro; no pivotan resbalando con la cápsula.
    /// Escena real, en un suelo en el aire.
    /// </summary>
    [Explicit("Escena real: se lanza a mano")]
    public class TurnInPlacePlayTests : InputTestFixture
    {
        /// <summary>Lo máximo que puede moverse un tobillo mientras pisa (girar sobre la planta lo mueve algo).</summary>
        const float MaxSlide = 0.06f;
        static readonly Vector3 Stage = new(0f, 400f, 0f);

        Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            currentTime = TestScenes.InputClockStart;
            GameInput.Reset();
            InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        public override void TearDown()
        {
            GameInput.Reset();
            base.TearDown();
        }

        sealed class CameraSpinner : MonoBehaviour
        {
            public ThirdPersonCamera Camera;
            public float Rate;
            void Update() => Camera.SetYaw(Camera.Yaw + Rate * Time.deltaTime);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AimingAndTurning_FeetStayPlanted([Values(120f, -120f)] float degreesPerSecond)
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var player = GameObject.FindWithTag("Player");
            var controller = player.GetComponent<CharacterController>();
            var camera = Object.FindAnyObjectByType<ThirdPersonCamera>();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = Stage + Vector3.down * 0.5f;
            ground.transform.localScale = new Vector3(20f, 1f, 20f);
            controller.enabled = false;
            player.transform.SetPositionAndRotation(Stage + Vector3.up * 0.05f, Quaternion.identity);
            controller.enabled = true;
            camera.SetYaw(0f);
            player.GetComponent<PlayerInventory>().Equip(ItemCatalog.Pistol);
            yield return new WaitForSeconds(0.6f);

            currentTime += 0.01;
            Press(mouse.rightButton);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(player.GetComponent<PlayerCombat>().IsAiming, "apunta");

            var spinner = new GameObject("GiraCamara").AddComponent<CameraSpinner>();
            spinner.Camera = camera;
            spinner.Rate = degreesPerSecond;
            var probe = FootSlideProbe.Attach(player);
            float yaw0 = player.transform.eulerAngles.y;
            yield return new WaitForSeconds(1.4f);
            probe.Log($"girar {degreesPerSecond:+0;-0}°/s");

            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw0, player.transform.eulerAngles.y)), 60f, "el cuerpo sigue a la cámara");
            Assert.Less(probe.Left, MaxSlide, "el pie izquierdo no resbala");
            Assert.Less(probe.Right, MaxSlide, "el pie derecho no resbala");

            currentTime += 0.01;
            Release(mouse.rightButton);
            Object.Destroy(spinner.gameObject);
            Object.Destroy(probe);
            Object.Destroy(ground);
        }
    }
}
