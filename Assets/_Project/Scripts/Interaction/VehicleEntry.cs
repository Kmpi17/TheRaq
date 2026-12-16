using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Va en el jugador. Con Interact (F) sube al coche más cercano o baja del actual, con la puerta del conductor de
    /// verdad (<see cref="CarDoor"/>, rehecho el 2026-12-03 a petición del usuario: antes se teletransportaba a la puerta,
    /// el clip de Mixamo lo elevaba y aparecía sentado). Subir: llega andando junto a la puerta (rodea el coche si está
    /// al otro lado), coge el tirador y abre dando un paso atrás, se mete en el hueco, se sienta girando hacia el volante
    /// y cierra tirando del marco; entonces coge el volante. Bajar es lo mismo al revés: abre empujando, saca las piernas,
    /// se levanta, sale del barrido de la puerta y la cierra de un empujón. Si el coche es ajeno (<see cref="VehicleLock"/>
    /// cerrado), con F mantenido va a la puerta y fuerza la cerradura, agachado sobre ella; al soltar se pierde lo forzado.
    /// Todas las posiciones salen del coche en cada fotograma: el cuerpo nunca flota ni salta. Mientras conduce, el jugador
    /// va emparentado al coche con su control y sus renderers apagados. <see cref="EnterVehicle"/>/<see cref="ExitVehicle"/>
    /// a secas son instantáneos (tests y misiones).
    /// Asaltar un coche del tráfico (2026-12-16): con un coche del tráfico parado o casi al alcance (<see cref="NearbyTraffic"/>),
    /// F lo para (<see cref="TrafficCar.Hijack"/>), va a la puerta, la abre y saca al conductor a tirones
    /// (<see cref="Stage.PullOut"/>: <see cref="NpcPopulation.SpawnDriver"/> y <see cref="NpcBrain.PullFromCar"/>), que cae al
    /// suelo; luego sube como siempre. Los que lo ven pueden llamar a la policía (<see cref="WantedSystem.CarTheftAt"/>).
    /// </summary>
    public sealed class VehicleEntry : MonoBehaviour
    {
        [SerializeField] float enterRange = 3.5f;
        [SerializeField] ThirdPersonCamera followCamera;

        PlayerMovement movement;
        PlayerVitals vitals;
        PlayerInteractor interactor;
        CharacterController controller;

        public VehicleController CurrentVehicle { get; private set; }
        public bool IsDriving => CurrentVehicle != null;
        /// <summary>Coche libre al alcance (para el aviso del HUD), o null.</summary>
        public VehicleController Nearby { get; private set; }
        /// <summary>Coche del tráfico que se puede asaltar al alcance (más cerca que cualquier coche libre), o null.</summary>
        public TrafficCar NearbyTraffic { get; private set; }
        /// <summary>El conductor que acaba de sacar del último coche asaltado (para los tests), o null.</summary>
        public NpcBrain LastJackedDriver { get; private set; }

        // ---------- Etapas ----------

        /// <summary>En qué va el jugador con el coche.</summary>
        public enum Stage
        {
            None,
            /// <summary>Andando hasta la puerta del conductor.</summary>
            Approach,
            /// <summary>Forzando la cerradura (F mantenido).</summary>
            Force,
            /// <summary>Tira del tirador y abre dando un paso atrás.</summary>
            Open,
            /// <summary>Coche asaltado: mete las manos, saca al conductor a tirones y lo tira al suelo.</summary>
            PullOut,
            /// <summary>Se mete en el hueco de la puerta abierta.</summary>
            StepIn,
            /// <summary>Se sienta girando hacia el volante.</summary>
            Sit,
            /// <summary>Cierra la puerta desde dentro.</summary>
            Close,
            /// <summary>Conduciendo (sentado, sin verse).</summary>
            Seated,
            /// <summary>Abre empujando desde el asiento.</summary>
            ExitOpen,
            /// <summary>Saca las piernas, gira y se levanta.</summary>
            ExitOut,
            /// <summary>Sale del barrido de la puerta.</summary>
            ExitStep,
            /// <summary>La cierra de un empujón desde fuera.</summary>
            ExitClose,
        }

        // Duraciones (s). El total para subir sin forzar es ~2 s más lo que ande; para bajar, ~1.9 s.
        public const float OpenSeconds = 0.7f, PullOutSeconds = 0.95f, StepInSeconds = 0.35f, SitSeconds = 0.7f, CloseSeconds = 0.45f;
        public const float ExitOpenSeconds = 0.45f, ExitOutSeconds = 0.7f, ExitStepSeconds = 0.35f, ExitCloseSeconds = 0.45f;
        const float WalkSpeed = 2.3f;

        Stage stage;
        float stageStart, stageSeconds = 1f;
        VehicleController target;
        CarDoor door;
        VehicleLock forcing;
        bool wantsForce;
        // Asalto: el conductor sigue dentro hasta PullOut (los cristales no dejan verlo: sale entonces de la reserva de NPC).
        bool jacking, driverOut;
        // Cuándo se agarra al conductor dentro de PullOut, y con qué fuerza se le tira (m/s hacia fuera, atrás y arriba).
        const float GrabAt = 0.32f, ThrowOut = 2.6f, ThrowBack = 1.1f, ThrowUp = 1.3f;
        readonly List<Vector3> path = new();
        int pathIndex;
        float bestDist, bestAt, approachStart;
        Vector3 moveFrom, moveTo;
        Quaternion rotFrom, rotTo;

        public Stage Current => stage;
        /// <summary>Fase de la etapa actual, de 0 a 1.</summary>
        public float StageT => Mathf.Clamp01((Time.time - stageStart) / Mathf.Max(0.01f, stageSeconds));
        /// <summary>Segundos desde que empezó la etapa actual (el ritmo de forzar va con esto).</summary>
        public float StageTime => Time.time - stageStart;
        /// <summary>Subiendo o bajando (no conduciendo ni a pie).</summary>
        public bool Boarding => stage != Stage.None && stage != Stage.Seated;
        /// <summary>Forzando la cerradura de un coche ajeno.</summary>
        public bool Forcing => stage == Stage.Force;
        /// <summary>De camino a la puerta para forzarla (aún no cuenta).</summary>
        public bool Aligning => stage == Stage.Approach && wantsForce;
        public float ForceProgress => forcing ? forcing.Progress : 0f;
        /// <summary>Subiendo (de abrir a cerrar), antes de tener el volante.</summary>
        public bool Entering => stage is Stage.Open or Stage.PullOut or Stage.StepIn or Stage.Sit or Stage.Close;
        /// <summary>La cerradura del coche que se fuerza, y hacia fuera de la chapa (para el animador y los tests).</summary>
        public Vector3 ForceHandle => door ? door.LockWorld : transform.position;
        public Vector3 ForceNormal => door ? door.Outward : -transform.forward;
        /// <summary>El coche y la puerta con los que está (subiendo, bajando o conduciendo).</summary>
        public CarDoor Door => door;
        /// <summary>Cuánto está sentado (0 de pie, 1 sentado al volante), para el animador.</summary>
        public float SitBlend { get; private set; }
        /// <summary>Altura de la cadera sentado sobre el suelo del coche.</summary>
        public float SeatHeight => door ? door.SeatHeight : 0.55f;
        /// <summary>Hace un momento no había sitio junto a la puerta (para el aviso del HUD).</summary>
        public float BlockedAt { get; private set; } = -10f;

        void Awake()
        {
            if (!followCamera) followCamera = FindAnyObjectByType<ThirdPersonCamera>();
            if (!GetComponent<CarRadio>()) gameObject.AddComponent<CarRadio>(); // la radio con tus temas
            movement = GetComponent<PlayerMovement>();
            vitals = GetComponent<PlayerVitals>();
            interactor = GetComponent<PlayerInteractor>();
            controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            var actions = GameInput.Actions;
            bool dead = vitals && vitals.Dead;
            if (Boarding)
            {
                if (dead || (target && stage <= Stage.Close && target.HasDriver && CurrentVehicle != target) || !target)
                {
                    Abort();
                    return;
                }
                TickStage(actions);
                return;
            }

            Nearby = null;
            NearbyTraffic = null;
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
            NearbyTraffic = FindJackable(transform.position, TrafficCar.Active, enterRange);
            // El más cercano de los dos.
            if (Nearby && NearbyTraffic)
            {
                if ((NearbyTraffic.transform.position - transform.position).sqrMagnitude < (Nearby.transform.position - transform.position).sqrMagnitude)
                    Nearby = null;
                else NearbyTraffic = null;
            }
            if (!actions.Interact.WasPressedThisFrame()) return;
            if (NearbyTraffic)
            {
                Carjack(NearbyTraffic);
                return;
            }
            if (!Nearby) return;
            bool locked = Nearby.TryGetComponent(out VehicleLock carLock) && carLock.Locked;
            BeginBoarding(Nearby, locked ? carLock : null);
        }

        /// <summary>Coche del tráfico que se puede asaltar más cercano dentro de <paramref name="range"/>, o null.</summary>
        public static TrafficCar FindJackable(Vector3 from, IEnumerable<TrafficCar> candidates, float range)
        {
            TrafficCar best = null;
            float bestSqr = range * range;
            foreach (var car in candidates)
            {
                if (!car || !car.CanBeJacked) continue;
                float sqr = (car.transform.position - from).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = car;
                }
            }
            return best;
        }

        /// <summary>
        /// Asalta <paramref name="car"/> con la secuencia entera, como con F: lo para, va a la puerta, saca al conductor y
        /// sube. False si ahora no se puede (va deprisa, es el autobús, ya está subiendo a otro...).
        /// </summary>
        public bool Carjack(TrafficCar car)
        {
            if (!car || IsDriving || Boarding || !car.CanBeJacked) return false;
            var vehicle = car.Hijack();
            if (!vehicle) return false;
            jacking = true;
            driverOut = false;
            LastJackedDriver = null;
            BeginBoarding(vehicle, null);
            return true;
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

        // ---------- Subir ----------

        /// <summary>
        /// Sube a <paramref name="vehicle"/> con la secuencia entera (andar a la puerta, abrir, sentarse, cerrar), como con F.
        /// Si está cerrado con llave no hace nada (forzar es con F mantenido). Lo usan los tests.
        /// </summary>
        public bool BoardAnimated(VehicleController vehicle)
        {
            if (!vehicle || vehicle.HasDriver || IsDriving || Boarding) return false;
            if (vehicle.TryGetComponent(out VehicleLock carLock) && carLock.Locked) return false;
            BeginBoarding(vehicle, null);
            return true;
        }

        void BeginBoarding(VehicleController vehicle, VehicleLock carLock)
        {
            target = vehicle;
            door = CarDoor.For(vehicle);
            forcing = carLock;
            wantsForce = carLock;
            if (carLock) carLock.ResetForce();
            Nearby = null;
            if (movement)
            {
                if (movement.Crouching) movement.ForceStand();
                movement.ResetMotion();
                movement.Locked = true;
            }
            BuildPath();
            approachStart = Time.time;
            SetStage(Stage.Approach, 6f);
        }

        /// <summary>
        /// Camino hasta la puerta del conductor: directo si ya está de ese lado; si no, por la esquina más cercana (y por las
        /// dos si está al otro lado), a 0.75 m de la chapa.
        /// </summary>
        void BuildPath()
        {
            path.Clear();
            pathIndex = 0;
            var local = door.Local(transform.position);
            bool driverSide = local.x < door.SideX - 0.15f;
            if (!driverSide)
            {
                bool front = local.z > 0f;
                bool otherSide = local.x > -door.SideX + 0.15f;
                if (otherSide) path.Add(door.Corner(front, driverSide: false));
                path.Add(door.Corner(front, driverSide: true));
            }
            path.Add(door.StandToOpen);
            bestDist = float.MaxValue;
            bestAt = Time.time;
        }

        void SetStage(Stage next, float seconds)
        {
            stage = next;
            stageStart = Time.time;
            stageSeconds = seconds;
        }

        void TickStage(GameInput actions)
        {
            float u = StageT;
            switch (stage)
            {
                case Stage.Approach:
                    if (wantsForce && !actions.Interact.IsPressed())
                    {
                        Abort();
                        return;
                    }
                    if (TickWalk())
                    {
                        if (forcing && forcing.Locked) SetStage(Stage.Force, forcing.ForceSeconds);
                        else StartOpen();
                    }
                    break;

                case Stage.Force:
                    // Morir, abrir el inventario, soltar F o que alguien se lleve el coche cortan el forcejeo.
                    if (GameUi.MenuOpen || !actions.Interact.IsPressed())
                    {
                        Abort();
                        return;
                    }
                    Hold(door.StandToOpen, Face(-door.Outward));
                    if (forcing.Force(Time.deltaTime)) StartOpen();
                    break;

                case Stage.Open:
                    {
                        // Un paso atrás rápido (fuera del barrido) mientras tira del tirador; la puerta va detrás de la mano.
                        float step = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.45f));
                        var pos = Vector3.Lerp(moveFrom, door.StandAside, step);
                        var face = door.HandleWorld - pos;
                        Glide(pos, Face(face), 900f);
                        door.Open01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u * OpenSeconds - 0.12f) / 0.5f));
                        if (u >= 1f)
                        {
                            moveFrom = transform.position;
                            SetStage(jacking ? Stage.PullOut : Stage.StepIn, jacking ? PullOutSeconds : StepInSeconds);
                        }
                        break;
                    }

                case Stage.PullOut:
                    {
                        // Se echa hacia el hueco y mete las manos; agarra al conductor, lo saca de un tirón echándose atrás
                        // y lo tira al suelo; vuelve fuera del barrido de la puerta para meterse.
                        float lean = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / GrabAt)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - GrabAt) / 0.35f)));
                        var pos = Vector3.Lerp(door.StandAside, OpeningSpot(), 0.45f * lean);
                        Glide(pos, Face(door.SeatHip - pos), 720f, walking: true);
                        if (!driverOut && u >= GrabAt) ThrowDriverOut();
                        if (u >= 1f)
                        {
                            jacking = false;
                            moveFrom = transform.position;
                            SetStage(Stage.StepIn, StepInSeconds);
                        }
                        break;
                    }

                case Stage.StepIn:
                    {
                        float s = Mathf.SmoothStep(0f, 1f, u);
                        var pos = Vector3.Lerp(moveFrom, OpeningSpot(), s);
                        Glide(pos, Face(-door.Outward + door.Forward * 0.3f), 600f, walking: true);
                        if (u >= 1f) StartSit();
                        break;
                    }

                case Stage.Sit:
                    {
                        // Se gira de espaldas al asiento mientras baja la cadera; luego se desliza dentro y mete las piernas.
                        float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.55f));
                        float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.2f) / 0.8f));
                        float turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.85f));
                        SitBlend = down;
                        transform.SetPositionAndRotation(Vector3.Lerp(moveFrom, door.SeatRoot, slide),
                            Quaternion.Slerp(rotFrom, Face(door.Forward), turn));
                        if (u >= 1f)
                        {
                            SitBlend = 1f;
                            SetStage(Stage.Close, CloseSeconds);
                        }
                        break;
                    }

                case Stage.Close:
                    transform.SetPositionAndRotation(door.SeatRoot, Face(door.Forward));
                    door.Open01 = DoorMath.Close(Mathf.Clamp01((u - 0.15f) / 0.85f));
                    if (u >= 1f)
                    {
                        door.Open01 = 0f;
                        var car = target;
                        stage = Stage.None;
                        EnterVehicle(car); // portazo, volante y cámara de coche
                    }
                    break;

                case Stage.ExitOpen:
                    transform.SetPositionAndRotation(door.SeatRoot, Face(door.Forward));
                    door.Open01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.2f) / 0.8f));
                    if (u >= 1f)
                    {
                        rotFrom = transform.rotation;
                        // De pie, la cápsula apoya con su piel por encima del suelo: se levanta hasta ahí poco a poco.
                        moveTo = OpeningSpot() + Vector3.up * (controller ? controller.skinWidth : 0f);
                        SetStage(Stage.ExitOut, ExitOutSeconds);
                    }
                    break;

                case Stage.ExitOut:
                    {
                        // Gira hacia fuera sacando las piernas, se desliza al hueco y se levanta.
                        float turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.6f));
                        float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.15f) / 0.6f));
                        float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.35f) / 0.65f));
                        SitBlend = 1f - up;
                        transform.SetPositionAndRotation(Vector3.Lerp(door.SeatRoot, moveTo, slide),
                            Quaternion.Slerp(rotFrom, Face(door.Outward - door.Forward * 0.3f), turn));
                        if (u >= 1f)
                        {
                            SitBlend = 0f;
                            transform.SetParent(null, true);
                            transform.rotation = Face(transform.forward);
                            if (controller) controller.enabled = true;
                            moveFrom = transform.position;
                            SetStage(Stage.ExitStep, ExitStepSeconds);
                        }
                        break;
                    }

                case Stage.ExitStep:
                    {
                        // Fuera del barrido de la puerta, de cara a ella.
                        float s = Mathf.SmoothStep(0f, 1f, u);
                        var pos = Vector3.Lerp(moveFrom, door.StandToClose, s);
                        Glide(pos, Face(door.OuterPushWorld - pos), 720f, walking: true);
                        if (u >= 1f) SetStage(Stage.ExitClose, ExitCloseSeconds);
                        break;
                    }

                case Stage.ExitClose:
                    Hold(door.StandToClose, Face(door.OuterPushWorld - door.StandToClose));
                    door.Open01 = DoorMath.Close(Mathf.Clamp01((u - 0.1f) / 0.9f));
                    if (u >= 1f)
                    {
                        door.Open01 = 0f;
                        if (target) target.PlayDoorSound();
                        Finish();
                    }
                    break;
            }
        }

        void StartOpen()
        {
            moveFrom = transform.position;
            SetStage(Stage.Open, OpenSeconds);
        }

        void StartSit()
        {
            // Dentro del coche ya no hay cápsula: va pegado a él (si se mueve, se mueve con él).
            if (controller) controller.enabled = false;
            transform.SetParent(target.transform, true);
            rotFrom = transform.rotation;
            moveFrom = transform.position; // de donde esté de verdad (la cápsula puede no haber llegado al hueco)
            SetStage(Stage.Sit, SitSeconds);
        }

        /// <summary>
        /// Un paso del camino hasta la puerta, andando con el controlador (choca con lo que haya). Devuelve true al llegar,
        /// ya de cara al coche. Si no avanza (algo tapa el lado del conductor), lo deja: no atraviesa nada.
        /// </summary>
        bool TickWalk()
        {
            float dt = Time.deltaTime;
            if (path.Count == 0) return true;
            // El coche puede moverse un poco (empujado): el camino se rehace.
            path[^1] = door.StandToOpen;
            var goal = path[pathIndex];
            var to = goal - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            bool last = pathIndex == path.Count - 1;
            if (dist < (last ? 0.06f : 0.25f))
            {
                if (!last)
                {
                    pathIndex++;
                    bestDist = float.MaxValue;
                    return false;
                }
                // Llegado: se encara al coche (con unos grados, no de golpe).
                var want = Face(-door.Outward);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 720f * dt);
                if (movement) movement.SetPlanarVelocity(Vector3.zero);
                return Quaternion.Angle(transform.rotation, want) < 3f;
            }
            if (dist < bestDist - 0.05f)
            {
                bestDist = dist;
                bestAt = Time.time;
            }
            else if (Time.time - bestAt > 0.7f || Time.time - approachStart > 8f)
            {
                BlockedAt = Time.time;
                Abort();
                return false;
            }
            float speed = Mathf.Min(WalkSpeed, dist / Mathf.Max(dt, 1e-4f));
            if (last) speed = Mathf.Min(speed, 0.6f + dist * 3f); // frena al llegar
            var step = to / Mathf.Max(dist, 1e-4f) * speed * dt;
            if (controller && controller.enabled) controller.Move(step + Vector3.down * 2f * dt);
            else transform.position += step;
            if (movement) movement.SetPlanarVelocity(step / Mathf.Max(dt, 1e-4f));
            // Mira hacia donde va; en el último tramo, ya girándose hacia la puerta.
            var faceDir = last && dist < 0.5f ? Vector3.Lerp(-door.Outward, to.normalized, dist / 0.5f) : to;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Face(faceDir), 540f * dt);
            return false;
        }

        /// <summary>Lleva el cuerpo a <paramref name="pos"/> este fotograma (el animador da los pasos si <paramref name="walking"/>).</summary>
        void Glide(Vector3 pos, Quaternion rot, float turnSpeed, bool walking = false)
        {
            var delta = pos - transform.position;
            delta.y = 0f;
            if (controller && controller.enabled) controller.Move(delta + Vector3.down * 2f * Time.deltaTime);
            else transform.position += delta;
            if (movement) movement.SetPlanarVelocity(walking ? delta / Mathf.Max(Time.deltaTime, 1e-4f) : Vector3.zero);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, turnSpeed * Time.deltaTime);
        }

        void Hold(Vector3 pos, Quaternion rot) => Glide(pos, rot, 540f);

        static Quaternion Face(Vector3 dir)
        {
            dir.y = 0f;
            return dir.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(dir) : Quaternion.identity;
        }

        /// <summary>Se corta a medias (muerte, soltar F, no hay sitio): de pie fuera del coche, con la puerta cerrada.</summary>
        void Abort()
        {
            if (forcing) forcing.ResetForce();
            // Asalto a medias: el conductor se baja solo y sale corriendo.
            if (jacking && !driverOut && target) ReleaseDriver();
            jacking = false;
            bool inside = transform.parent && target && transform.parent == target.transform;
            if (inside)
            {
                transform.SetParent(null, true);
                if (door) transform.position = OpeningSpot();
                transform.rotation = Face(transform.forward);
            }
            if (controller && !controller.enabled && !IsDriving) controller.enabled = true;
            if (door && !IsDriving) door.Open01 = 0f;
            SitBlend = 0f;
            Finish();
        }

        void Finish()
        {
            stage = IsDriving ? Stage.Seated : Stage.None;
            forcing = null;
            wantsForce = false;
            path.Clear();
            if (!IsDriving)
            {
                target = null;
                if (movement && !(vitals && vitals.Dead))
                {
                    movement.Locked = false;
                    movement.SetPlanarVelocity(Vector3.zero);
                }
            }
        }

        // ---------- Asalto ----------

        /// <summary>Saca al conductor del asiento a tirones y lo tira al suelo, fuera de la puerta (PullOut).</summary>
        void ThrowDriverOut()
        {
            driverOut = true;
            var driver = SpawnDriver(door.StandInOpening + door.Outward * 0.1f, Face(door.Outward));
            if (driver)
            {
                var velocity = door.Outward * ThrowOut - door.Forward * ThrowBack + Vector3.up * ThrowUp;
                driver.PullFromCar(target, velocity, gameObject);
                NpcAlerts.Hit(door.StandInOpening + Vector3.up, gameObject, driver.gameObject);
            }
            if (WantedSystem.Instance) WantedSystem.Instance.CarTheftAt(target.transform.position);
        }

        /// <summary>El asalto se ha cortado antes de sacarlo: el conductor se baja solo (con su puerta) y huye.</summary>
        void ReleaseDriver()
        {
            driverOut = true;
            var driver = SpawnDriver(door ? door.StandToClose : target.ExitPoint.position, Face(door ? door.Outward : target.transform.right));
            if (door && door.Open01 <= 0f) door.Pulse();
            if (driver) NpcAlerts.Hit(driver.transform.position + Vector3.up, gameObject, driver.gameObject);
            if (WantedSystem.Instance) WantedSystem.Instance.CarTheftAt(target.transform.position);
        }

        NpcBrain SpawnDriver(Vector3 at, Quaternion facing)
        {
            var population = NpcPopulation.Instance;
            var driver = population ? population.SpawnDriver(at, facing.eulerAngles.y) : null;
            if (driver) driver.transform.SetPositionAndRotation(at, facing); // Spawn lo lleva a la malla; aquí va junto a la puerta
            LastJackedDriver = driver;
            return driver;
        }

        // ---------- Bajar ----------

        /// <summary>
        /// Baja por la puerta del conductor con la secuencia entera. Si el coche va deprisa, está volcado o no hay sitio
        /// junto a la puerta, sale de golpe por el punto de salida (como antes).
        /// </summary>
        public void ExitAnimated()
        {
            if (!IsDriving || Boarding) return;
            var vehicle = CurrentVehicle;
            var d = CarDoor.For(vehicle);
            bool fast = vehicle.Velocity.magnitude > 3f;
            bool tipped = Vector3.Dot(vehicle.transform.up, Vector3.up) < 0.6f;
            door = d;
            if (fast || tipped || !d || !Clear(OpeningSpot()) || !Clear(d.StandToClose))
            {
                ExitVehicle();
                return;
            }
            door = d;
            target = vehicle;
            CurrentVehicle = null;
            vehicle.SetDriver(false, doorSound: false);
            // Se ve otra vez, aún sentado y sin cápsula; la cámara vuelve a pie.
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            if (movement)
            {
                movement.enabled = true;
                movement.ResetMotion();
                movement.Locked = true;
            }
            SitBlend = 1f;
            transform.SetPositionAndRotation(d.SeatRoot, Face(d.Forward));
            if (followCamera) followCamera.SetTarget(transform, ThirdPersonCamera.Mode.OnFoot);
            SetStage(Stage.ExitOpen, ExitOpenSeconds);
        }

        /// <summary>
        /// El hueco de la puerta donde cabe la cápsula entera (con su piel): <see cref="CarDoor.StandInOpening"/> o, si roza
        /// la carrocería, algo más fuera. Así la cápsula llega de verdad y al sentarse o levantarse no hay saltos.
        /// </summary>
        Vector3 OpeningSpot()
        {
            var spot = door.StandInOpening;
            for (int i = 0; i < 8 && !Clear(spot, 1f); i++) spot += door.Outward * 0.05f;
            return spot;
        }

        /// <summary>Si cabe el jugador de pie en <paramref name="feet"/>.</summary>
        bool Clear(Vector3 feet, float scale = 0.9f)
        {
            float r = controller ? controller.radius : 0.3f, h = controller ? controller.height : 1.8f;
            if (scale >= 1f && controller) r += controller.skinWidth;
            var a = feet + Vector3.up * (r + 0.15f);
            var b = feet + Vector3.up * (h - r);
            int mask = ~((1 << GameLayers.IgnoreRaycast) | (1 << GameLayers.Npc));
            return !Physics.CheckCapsule(a, b, scale >= 1f ? r : r * scale, mask, QueryTriggerInteraction.Ignore);
        }

        // ---------- Instantáneo ----------

        public void EnterVehicle(VehicleController vehicle)
        {
            if (IsDriving || !vehicle || vehicle.HasDriver) return;

            CurrentVehicle = vehicle;
            Nearby = null;
            vehicle.SetDriver(true);
            SetOnFoot(false);
            transform.SetParent(vehicle.transform, false);
            door = vehicle.GetComponent<CarDoor>();
            // Sentado en su sitio (el animador sigue con la pose de conducir), o en el centro si el coche no tiene puerta.
            if (door) transform.SetPositionAndRotation(door.SeatRoot, Face(door.Forward));
            else transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (door) door.Open01 = 0f;
            SitBlend = 1f;
            stage = Stage.Seated;
            target = vehicle;
            if (movement) movement.Locked = false;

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
            SitBlend = 0f;
            stage = Stage.None;
            target = null;

            if (followCamera) followCamera.SetTarget(transform, ThirdPersonCamera.Mode.OnFoot);
        }

        void SetOnFoot(bool onFoot)
        {
            if (controller || TryGetComponent(out controller)) controller.enabled = onFoot;
            if (movement || TryGetComponent(out movement)) movement.enabled = onFoot;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.enabled = onFoot;
        }

        // ---------- Para el animador ----------

        /// <summary>
        /// Dónde va la muñeca de la mano <paramref name="hand"/> (0 izquierda, 1 derecha) en lo que está haciendo con el
        /// coche, en el mundo; false si esa mano va libre.
        /// </summary>
        public bool HandGoal(int hand, out Vector3 wrist)
        {
            wrist = default;
            if (!door || stage == Stage.None || stage == Stage.Approach) return false;
            float u = StageT, t = Time.time;
            var n = door.Outward;
            var fwd = door.Forward;
            switch (stage)
            {
                case Stage.Force:
                    {
                        // La derecha hurga en la cerradura con el destornillador (a tirones cortos y pausas); la izquierda,
                        // apoyada en la chapa, más adelante.
                        if (hand == 1)
                        {
                            float k = ForceRhythm(t - stageStart, out float probe);
                            wrist = door.LockWorld + n * (0.19f + 0.03f * probe) + fwd * (0.02f * Mathf.Sin(t * 31f) * k)
                                    + Vector3.up * (0.015f * Mathf.Sin(t * 23f + 1f) * k - 0.02f);
                        }
                        else wrist = door.LockWorld + Vector3.up * 0.1f + fwd * 0.48f + n * 0.06f; // palma en la chapa, delante; no tan alta que doble el codo hacia la cabeza
                        return true;
                    }
                case Stage.Open:
                    // La izquierda tira del tirador hasta que la puerta está abierta a medias.
                    if (hand != 0 || u > 0.75f) return false;
                    wrist = door.HandleWorld + door.Outward * 0.07f;
                    return true;
                case Stage.PullOut:
                    {
                        // Las dos manos dentro, al cuello de la ropa del conductor; agarrado, siguen su pecho mientras sale.
                        if (u > GrabAt + 0.3f) return false;
                        var collar = door.SeatHip + Vector3.up * 0.45f + n * 0.05f + door.Right * (hand == 0 ? -0.12f : 0.12f);
                        var driver = LastJackedDriver;
                        if (driver && u > GrabAt)
                            collar = Vector3.Lerp(collar, driver.transform.position + Vector3.up * 1.1f + door.Right * (hand == 0 ? -0.15f : 0.15f),
                                Mathf.Clamp01((u - GrabAt) / 0.15f));
                        wrist = collar;
                        return true;
                    }
                case Stage.Sit:
                    // Se agarra al marco del techo con la izquierda al sentarse.
                    if (hand != 0 || u > 0.7f) return false;
                    wrist = door.SeatHip + Vector3.up * 0.95f - n * 0.05f + fwd * 0.25f;
                    return true;
                case Stage.Close:
                    if (hand == 0 && u < 0.6f)
                    {
                        wrist = door.InnerPullWorld - n * 0.06f;
                        return true;
                    }
                    return WheelHand(hand, out wrist);
                case Stage.Seated:
                    return WheelHand(hand, out wrist);
                case Stage.ExitOpen:
                    if (hand == 0)
                    {
                        wrist = door.InnerPullWorld - n * 0.06f;
                        return true;
                    }
                    return WheelHand(hand, out wrist);
                case Stage.ExitOut:
                    // La izquierda en el marco del techo para levantarse.
                    if (hand != 0 || u < 0.25f || u > 0.85f) return false;
                    wrist = door.SeatHip + Vector3.up * 0.95f + n * 0.02f + fwd * 0.2f;
                    return true;
                case Stage.ExitClose:
                    if (hand != 1 || u > 0.6f) return false;
                    wrist = door.OuterPushWorld + n * 0.05f;
                    return true;
            }
            return false;
        }

        bool WheelHand(int hand, out Vector3 wrist)
        {
            var c = door.WheelCenter;
            float steer = CurrentVehicle ? CurrentVehicle.Steer : 0f;
            // Las manos a las diez y diez, y giran con el volante.
            float a = (hand == 0 ? 60f : -60f) - steer * 40f;
            var right = door.Right;
            var up = Vector3.Cross(door.Forward, right).normalized;
            wrist = c + (right * Mathf.Sin(a * Mathf.Deg2Rad) * -0.17f + up * Mathf.Cos(a * Mathf.Deg2Rad) * 0.17f) - door.Forward * 0.06f;
            return true;
        }

        /// <summary>
        /// Ritmo de forzar la cerradura: rachas de hurgar (1 = moviendo la mano deprisa) con pausas en las que prueba el
        /// tirador (<paramref name="probe"/> sube a 1: la mano sale un poco). Lógica pura.
        /// </summary>
        public static float ForceRhythm(float t, out float probe)
        {
            float cycle = Mathf.Repeat(t, 1.15f) / 1.15f;
            probe = cycle > 0.75f ? Mathf.Sin((cycle - 0.75f) / 0.25f * Mathf.PI) : 0f;
            return cycle < 0.7f ? 1f : 0.2f;
        }

        /// <summary>Mientras fuerza: hacia dónde mira de reojo (grados; mira por encima del hombro de vez en cuando).</summary>
        public float GlanceYaw
        {
            get
            {
                if (stage != Stage.Force) return 0f;
                float t = Time.time - stageStart;
                float w = Mathf.Repeat(t + 0.4f, 2.3f);
                return w > 1.7f ? Mathf.Sin((w - 1.7f) / 0.6f * Mathf.PI) * 55f * (Mathf.Repeat(t, 4.6f) < 2.3f ? 1f : -1f) : 0f;
            }
        }
    }
}
