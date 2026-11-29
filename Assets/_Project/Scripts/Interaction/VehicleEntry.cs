using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Va en el jugador. Con Interact (F) entra al coche más cercano o sale del actual.
    /// Si el coche no es suyo (<see cref="VehicleLock"/> cerrado) hay que forzar la puerta manteniendo F; al soltar se
    /// pierde lo forzado. Al conducir, el jugador se emparenta al coche y se desactivan su control y sus renderers.
    /// </summary>
    public sealed class VehicleEntry : MonoBehaviour
    {
        [SerializeField] float enterRange = 3.5f;
        [SerializeField] ThirdPersonCamera followCamera;

        PlayerMovement movement;
        PlayerVitals vitals;
        PlayerInteractor interactor;
        VehicleLock forcing;

        public VehicleController CurrentVehicle { get; private set; }
        public bool IsDriving => CurrentVehicle != null;
        /// <summary>Coche libre al alcance (para el aviso del HUD), o null.</summary>
        public VehicleController Nearby { get; private set; }
        /// <summary>Forzando la puerta de un coche ajeno.</summary>
        public bool Forcing => forcing != null;
        public float ForceProgress => forcing ? forcing.Progress : 0f;

        void Awake()
        {
            if (!followCamera) followCamera = FindAnyObjectByType<ThirdPersonCamera>();
            if (!GetComponent<CarRadio>()) gameObject.AddComponent<CarRadio>(); // la radio con tus temas
            movement = GetComponent<PlayerMovement>();
            vitals = GetComponent<PlayerVitals>();
            interactor = GetComponent<PlayerInteractor>();
        }

        // Subir y bajar con los clips de Mixamo "Entering Car" / "Exiting Car" (2026-11-28): solo el tramo de sentarse y el
        // de levantarse para salir, deprisa; mientras, no se anda. Con F; EnterVehicle/ExitVehicle a secas son instantáneos
        // (los usan los tests y las misiones).
        public const float EnterSeconds = 0.85f, ExitSeconds = 0.75f;
        const float EnterFrom = 0.42f, EnterTo = 0.6f, ExitFrom = 0.3f, ExitTo = 0.6f;
        VehicleController entering;
        float enterAt, exitLockUntil = -1f;
        PlayerAnimator animator;

        /// <summary>Subiéndose (el clip de sentarse), antes de tener el volante.</summary>
        public bool Entering => entering;

        void Update()
        {
            var actions = GameInput.Actions;
            if (forcing)
            {
                TickForcing();
                return;
            }
            if (entering)
            {
                TickEntering();
                return;
            }
            if (exitLockUntil > 0f && Time.time >= exitLockUntil)
            {
                exitLockUntil = -1f;
                if (movement && !(vitals && vitals.Dead)) movement.Locked = false;
            }

            Nearby = null;
            if (GameUi.MenuOpen) return;
            if (IsDriving)
            {
                if (actions.Interact.WasPressedThisFrame()) ExitAnimated();
                return;
            }
            // Escalando, en cobertura o muerto no se sube al coche.
            if (movement && movement.Locked) return;
            // Con un ascensor, armario o caja fuerte a mano, F es para eso.
            if (interactor && (interactor.Focused || interactor.Teleporting || interactor.UsedFrame == Time.frameCount)) return;
            if (MenuInteractable.LastClosedFrame == Time.frameCount) return;

            Nearby = FindNearest(transform.position, VehicleController.All, enterRange);
            if (!Nearby || !actions.Interact.WasPressedThisFrame()) return;
            if (Nearby.TryGetComponent(out VehicleLock carLock) && carLock.Locked) StartForcing(carLock);
            else EnterAnimated(Nearby);
        }

        void StartForcing(VehicleLock carLock)
        {
            forcing = carLock;
            carLock.ResetForce();
            if (movement)
            {
                movement.Locked = true;
                movement.ResetMotion();
            }
            var toCar = carLock.transform.position - transform.position;
            toCar.y = 0f;
            if (toCar.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toCar);
        }

        void TickForcing()
        {
            // Morir, abrir el inventario, soltar F o que alguien se lleve el coche cortan el forcejeo.
            bool dead = vitals && vitals.Dead;
            var car = forcing.GetComponent<VehicleController>();
            if (dead || GameUi.MenuOpen || !GameInput.Actions.Interact.IsPressed() || !car || car.HasDriver)
            {
                StopForcing(unlockMovement: !dead);
                return;
            }
            if (!forcing.Force(Time.deltaTime)) return;
            StopForcing(unlockMovement: true);
            EnterAnimated(car);
        }

        void StopForcing(bool unlockMovement)
        {
            if (forcing) forcing.ResetForce();
            forcing = null;
            if (unlockMovement && movement) movement.Locked = false;
        }

        /// <summary>Vehículo libre más cercano dentro de <paramref name="range"/>, o null.</summary>
        public static VehicleController FindNearest(Vector3 from, IEnumerable<VehicleController> candidates, float range)
        {
            VehicleController best = null;
            float bestSqr = range * range;
            foreach (var vehicle in candidates)
            {
                if (!vehicle || vehicle.HasDriver) continue;
                float sqr = (vehicle.transform.position - from).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = vehicle;
                }
            }
            return best;
        }

        PlayerAnimator Animator => animator ? animator : animator = GetComponentInChildren<PlayerAnimator>();

        /// <summary>Se pone en la puerta, de cara al coche, hace el tramo de sentarse y entonces coge el volante.</summary>
        void EnterAnimated(VehicleController vehicle)
        {
            var clip = JointClips.Get("Entering Car");
            if (!clip || !Animator || !vehicle || vehicle.HasDriver)
            {
                EnterVehicle(vehicle);
                return;
            }
            entering = vehicle;
            enterAt = Time.time + EnterSeconds;
            Nearby = null;
            if (movement)
            {
                movement.Locked = true;
                movement.ResetMotion();
            }
            if (movement && movement.Crouching) movement.ForceStand();
            var door = vehicle.ExitPoint.position;
            var toCar = vehicle.transform.position - door;
            toCar.y = 0f;
            var cc = GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            transform.SetPositionAndRotation(new Vector3(door.x, transform.position.y, door.z),
                toCar.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toCar) : transform.rotation);
            if (cc) cc.enabled = true;
            Animator.PlayAction(clip, EnterSeconds, EnterFrom, EnterTo);
        }

        void TickEntering()
        {
            bool dead = vitals && vitals.Dead;
            if (dead || !entering || entering.HasDriver)
            {
                entering = null;
                if (movement && !dead) movement.Locked = false;
                return;
            }
            if (Time.time < enterAt) return;
            var car = entering;
            entering = null;
            if (movement) movement.Locked = false;
            EnterVehicle(car);
        }

        /// <summary>Baja por la puerta del conductor con el tramo de levantarse del clip; un momento sin andar.</summary>
        void ExitAnimated()
        {
            ExitVehicle();
            var clip = JointClips.Get("Exiting Car");
            if (!clip || !Animator || IsDriving) return;
            Animator.PlayAction(clip, ExitSeconds, ExitFrom, ExitTo);
            if (movement)
            {
                movement.Locked = true;
                movement.ResetMotion();
            }
            exitLockUntil = Time.time + ExitSeconds;
        }

        public void EnterVehicle(VehicleController vehicle)
        {
            if (IsDriving || !vehicle || vehicle.HasDriver) return;

            CurrentVehicle = vehicle;
            Nearby = null;
            vehicle.SetDriver(true);
            SetOnFoot(false);
            transform.SetParent(vehicle.transform, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            if (followCamera) followCamera.SetTarget(vehicle.transform, ThirdPersonCamera.Mode.Vehicle);
        }

        public void ExitVehicle()
        {
            if (!IsDriving) return;

            var vehicle = CurrentVehicle;
            CurrentVehicle = null;
            vehicle.SetDriver(false);

            transform.SetParent(null);
            var exit = vehicle.ExitPoint;
            transform.SetPositionAndRotation(exit.position, Quaternion.Euler(0f, exit.eulerAngles.y, 0f));
            SetOnFoot(true);

            if (followCamera) followCamera.SetTarget(transform, ThirdPersonCamera.Mode.OnFoot);
        }

        void SetOnFoot(bool onFoot)
        {
            if (TryGetComponent(out CharacterController controller)) controller.enabled = onFoot;
            if (movement || TryGetComponent(out movement)) movement.enabled = onFoot;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.enabled = onFoot;
        }
    }
}
