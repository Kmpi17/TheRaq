using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GTAChiraq
{
    /// <summary>
    /// Cámara orbital en tercera persona con colisión. Tiene un perfil a pie y otro en vehículo;
    /// en vehículo se recoloca sola detrás del coche si no se mueve la cámara durante un rato. Al apuntar a pie pasa
    /// suavemente a una vista al hombro (más cerca, desplazada a un lado y con menos campo de visión; X o cruceta abajo la pasa al otro hombro); el combate
    /// le da retroceso con <see cref="AddRecoil"/> y dispara por <see cref="AimRay"/> (el centro de la pantalla).
    /// </summary>
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        public enum Mode { OnFoot, Vehicle }

        [Serializable]
        public struct Profile
        {
            public float distance;
            public float height;
            public float minPitch;
            public float maxPitch;
        }

        [SerializeField] Transform target;
        [SerializeField] Profile onFoot = new() { distance = 4f, height = 1.6f, minPitch = -30f, maxPitch = 70f };
        [SerializeField] Profile vehicle = new() { distance = 7.5f, height = 2f, minPitch = -10f, maxPitch = 60f };
        [SerializeField] Profile aim = new() { distance = 1.9f, height = 1.55f, minPitch = -50f, maxPitch = 60f };
        [SerializeField] float aimShoulder = 0.6f;
        [Tooltip("A pie sin apuntar, la cámara ya va un poco al hombro (m); en el coche, centrada.")]
        [SerializeField] float walkShoulder = 0.35f;
        [Tooltip("Velocidad (por segundo) del paso de un hombro al otro (de -1 a 1 son 2 unidades).")]
        [SerializeField] float shoulderSwapSpeed = 6f;
        [SerializeField] float aimFieldOfView = 46f;
        [SerializeField] float aimBlendSpeed = 7f;
        [SerializeField] float aimSensitivity = 0.6f;
        [SerializeField] float mouseSensitivity = 0.12f;
        [SerializeField] float stickSpeed = 180f;
        [SerializeField] float autoAlignDelay = 1.5f;
        [SerializeField] float autoAlignSpeed = 120f;
        [SerializeField] float collisionRadius = 0.25f;
        [Tooltip("Parte de lo que se encoge el personaje (agachado o en cobertura baja) que baja también la cámara.")]
        [SerializeField] float crouchFollow = 0.6f;
        [Tooltip("Por defecto ignora al jugador (Ignore Raycast) y a los coches (Vehiculo).")]
        [SerializeField] LayerMask collisionMask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Vehicle) | (1 << GameLayers.Npc));

        float yaw;
        float pitch = 15f;
        float lastLookTime = float.NegativeInfinity;
        Mode mode = Mode.OnFoot;
        bool aiming;
        float aimBlend;
        bool leftShoulder;
        float shoulderSide = 1f;        // 1 derecha, -1 izquierda; se mueve suave entre los dos
        float baseFieldOfView = -1f;
        Camera cameraComponent;
        Transform bodyOf;               // el target para el que se buscaron los componentes de abajo
        CharacterController targetBody; // a pie: su alto dice si va agachado
        PlayerMovement targetMovement;
        PlayerCover targetCover;
        int lastEdgeSide;
        float crouchDrop;

        // Sensación (2026-11-30): más campo de visión con la velocidad, vaivén al esprintar y sacudidas (disparos,
        // golpes, choques). La mira (AimRay) va sin la sacudida.
        [Header("Sensación")]
        [Tooltip("Grados de más esprintando a pie / a toda velocidad en el coche.")]
        [SerializeField] float sprintFov = 5f, vehicleFov = 9f;
        [SerializeField] float sprintSway = 0.035f;
        Rigidbody targetRigidbody;
        float speedFov, swayWeight, swayPhase, shake;
        Quaternion steadyRotation = Quaternion.identity;
        static ThirdPersonCamera main;

        /// <summary>
        /// Sacude la cámara (0.1 un disparo de pistola, 0.4 un balazo recibido, 1 un choque fuerte). Se suma y se va
        /// en medio segundo.
        /// </summary>
        public static void Shake(float amount)
        {
            if (main) main.shake = Mathf.Min(1.5f, main.shake + Mathf.Max(0f, amount));
        }

        /// <summary>Cuánto tiembla ahora (para los tests).</summary>
        public float ShakeAmount => shake;

        void OnEnable() => main = this;
        void OnDisable()
        {
            if (main == this) main = null;
        }

        public float Yaw => yaw;
        public float AimBlend => aimBlend;
        /// <summary>La vista al hombro va al izquierdo (la cambia <see cref="GameInput.SwapShoulder"/>).</summary>
        public bool LeftShoulder
        {
            get => leftShoulder;
            set => leftShoulder = value;
        }
        /// <summary>Rayo por el centro de la pantalla (donde está la mira).</summary>
        public Ray AimRay => new(transform.position, steadyRotation * Vector3.forward);

        public void SetAiming(bool on) => SetAiming(on, 1f);

        /// <summary>Apuntar; <paramref name="fovScale"/> acerca la cámara (la mira de punto rojo, menos de 1).</summary>
        public void SetAiming(bool on, float fovScale)
        {
            aiming = on && mode == Mode.OnFoot;
            aimFovScale = Mathf.Clamp(fovScale, 0.5f, 1f);
        }

        float aimFovScale = 1f;

        /// <summary>Campo de visión con la velocidad, vaivén de los pasos al esprintar y sacudida.</summary>
        void Feel(Quaternion rotation, out Vector3 offset, out Quaternion extra)
        {
            float dt = Time.deltaTime;
            bool onFoot = mode == Mode.OnFoot;
            float speed = onFoot
                ? (targetMovement ? targetMovement.PlanarVelocity.magnitude : 0f)
                : (targetRigidbody ? targetRigidbody.linearVelocity.magnitude : 0f);
            float wantFov = onFoot ? Mathf.Clamp01((speed - 4.6f) / 2.6f) * sprintFov : Mathf.Clamp01((speed - 8f) / 30f) * vehicleFov;
            speedFov = Mathf.MoveTowards(speedFov, wantFov, 6f * dt);

            // Esprintando: la cámara se mece con los pasos (de lado en cada zancada, y un poco arriba y abajo).
            bool sprinting = onFoot && targetMovement && targetMovement.IsSprinting && aimBlend < 0.01f;
            swayWeight = Mathf.MoveTowards(swayWeight, sprinting ? 1f : 0f, 3f * dt);
            swayPhase += dt * Mathf.Max(speed, 1f) / 3.1f * Mathf.PI * 2f; // un ciclo por zancada doble (~3 m)
            float s = Mathf.Sin(swayPhase), c = Mathf.Abs(Mathf.Cos(swayPhase));
            offset = rotation * new Vector3(s * sprintSway, (c - 0.5f) * sprintSway * 0.8f, 0f) * swayWeight;
            float roll = s * 0.7f * swayWeight;

            // Sacudida: ruido rápido que se apaga; apuntando, menos (no se pierde la mira).
            shake = Mathf.MoveTowards(shake, 0f, 2.2f * dt) * Mathf.Exp(-3f * dt);
            float amp = shake * Mathf.Lerp(1f, 0.35f, aimBlend);
            float t = Time.time * 28f;
            extra = Quaternion.Euler((Mathf.PerlinNoise(t, 1.3f) - 0.5f) * 5f * amp, (Mathf.PerlinNoise(2.7f, t) - 0.5f) * 5f * amp,
                                     roll + (Mathf.PerlinNoise(t, 7.1f) - 0.5f) * 3f * amp);
        }

        /// <summary>Sube la vista (grados) y la desvía un poco de lado: el retroceso de un disparo.</summary>
        public void AddRecoil(float up, float side)
        {
            pitch -= up;
            yaw += side;
        }

        /// <summary>Coloca la cámara detrás de ese yaw (al salir de un ascensor, por ejemplo).</summary>
        public void SetYaw(float newYaw) => yaw = newYaw;

        /// <summary>En el coche, no vuelve sola detrás (apuntando desde la ventanilla, <c>PlayerCombat</c>).</summary>
        public bool FreeLook { get; set; }

        public void SetTarget(Transform newTarget, Mode newMode)
        {
            target = newTarget;
            mode = newMode;
            lastLookTime = float.NegativeInfinity;
        }

        void Start()
        {
            if (target) yaw = target.eulerAngles.y;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void LateUpdate()
        {
            HandleCursor();
            if (!target) return;

            aimBlend = Mathf.MoveTowards(aimBlend, aiming && mode == Mode.OnFoot ? 1f : 0f, aimBlendSpeed * Time.deltaTime);
            var profile = mode == Mode.Vehicle ? vehicle : Blend(onFoot, aim, Mathf.SmoothStep(0f, 1f, aimBlend));
            var input = GameInput.Actions;
            if (!GameUi.MenuOpen && mode == Mode.OnFoot && input.SwapShoulder.WasPressedThisFrame()) leftShoulder = !leftShoulder;
            shoulderSide = Mathf.MoveTowards(shoulderSide, leftShoulder ? -1f : 1f, shoulderSwapSpeed * Time.deltaTime);
            var options = GameSettings.Current; // sensibilidad, inversión y campo de visión (menú de pausa)
            Vector2 look = GameUi.MenuOpen ? Vector2.zero
                : (input.LookMouse.ReadValue<Vector2>() * (mouseSensitivity * options.MouseSensitivity)
                   + input.LookStick.ReadValue<Vector2>() * (stickSpeed * options.StickSensitivity * Time.deltaTime))
                  * Mathf.Lerp(1f, aimSensitivity, aimBlend);
            if (options.InvertY) look.y = -look.y;
            if (look.sqrMagnitude > 0.0001f) lastLookTime = Time.time;

            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, profile.minPitch, profile.maxPitch);

            if (mode == Mode.Vehicle && !FreeLook && Time.time - lastLookTime > autoAlignDelay)
                yaw = Mathf.MoveTowardsAngle(yaw, target.eulerAngles.y, autoAlignSpeed * Time.deltaTime);

            // Agachado (o en cobertura baja) el CharacterController es más bajo: la cámara baja con él, suavizada.
            if (bodyOf != target)
            {
                bodyOf = target;
                targetBody = target.GetComponent<CharacterController>();
                targetMovement = target.GetComponent<PlayerMovement>();
                targetCover = target.GetComponent<PlayerCover>();
                targetRigidbody = target.GetComponent<Rigidbody>();
            }
            float wantDrop = mode == Mode.OnFoot && targetBody && targetBody.enabled && targetMovement
                ? Mathf.Max(0f, targetMovement.StandHeight - targetBody.height) * crouchFollow : 0f;
            crouchDrop = Mathf.MoveTowards(crouchDrop, wantDrop, 2.5f * Time.deltaTime);

            Vector3 pivot = target.position + Vector3.up * (profile.height - crouchDrop);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Feel(rotation, out var feelOffset, out var feelRotation);
            Vector3 back = rotation * Vector3.back;

            // En el borde de una cobertura, la cámara se pasa sola al hombro de ese lado (para ver lo que hay detrás de
            // la esquina); al cambiar de borde vuelve a decidir. X lo sigue cambiando a mano.
            int edgeSide = 0;
            if (mode == Mode.OnFoot && targetCover && targetCover.InCover && targetCover.EdgeDirection.sqrMagnitude > 0.01f)
                edgeSide = Vector3.Dot(targetCover.EdgeDirection, rotation * Vector3.right) >= 0f ? 1 : -1;
            if (edgeSide != 0 && edgeSide != lastEdgeSide) leftShoulder = edgeSide < 0;
            lastEdgeSide = edgeSide;

            // Al hombro: el pivote se aparta a un lado (derecho o izquierdo, LeftShoulder), sin meterse en una pared. A pie
            // ya va un poco de lado (walkShoulder); apuntando, del todo (aimShoulder).
            float side = Mathf.Lerp(-1f, 1f, Mathf.SmoothStep(0f, 1f, (shoulderSide + 1f) * 0.5f));
            float baseShoulder = mode == Mode.OnFoot ? Mathf.Lerp(walkShoulder, aimShoulder, Mathf.SmoothStep(0f, 1f, aimBlend)) : 0f;
            float shoulder = baseShoulder * Mathf.Abs(side);
            if (shoulder > 0.001f)
            {
                var sideDir = rotation * (side < 0f ? Vector3.left : Vector3.right);
                if (Physics.SphereCast(pivot, collisionRadius, sideDir, out var sideHit, shoulder, collisionMask, QueryTriggerInteraction.Ignore))
                    shoulder = sideHit.distance;
                pivot += sideDir * shoulder;
            }
            if (!cameraComponent) cameraComponent = GetComponent<Camera>();
            if (cameraComponent)
            {
                if (baseFieldOfView < 0f) baseFieldOfView = cameraComponent.fieldOfView;
                cameraComponent.fieldOfView = Mathf.Lerp(baseFieldOfView + options.FovOffset, aimFieldOfView * aimFovScale, Mathf.SmoothStep(0f, 1f, aimBlend))
                                              + speedFov * (1f - aimBlend);
            }

            float distance = profile.distance;
            if (Physics.SphereCast(pivot, collisionRadius, back, out var hit, profile.distance, collisionMask, QueryTriggerInteraction.Ignore))
                distance = hit.distance;

            steadyRotation = rotation;
            transform.SetPositionAndRotation(pivot + back * distance + feelOffset, rotation * feelRotation);
        }

        static Profile Blend(Profile a, Profile b, float t) => new()
        {
            distance = Mathf.Lerp(a.distance, b.distance, t),
            height = Mathf.Lerp(a.height, b.height, t),
            minPitch = Mathf.Lerp(a.minPitch, b.minPitch, t),
            maxPitch = Mathf.Lerp(a.maxPitch, b.maxPitch, t),
        };

        static void HandleCursor()
        {
            if (GameUi.MenuOpen) return; // el inventario abierto libera el cursor
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && GameUi.EscapeHandledFrame != Time.frameCount)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}
