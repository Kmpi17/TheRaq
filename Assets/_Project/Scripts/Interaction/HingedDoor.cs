using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Puerta que gira sobre sus bisagras (petición del usuario, 2026-12-03: «que no desaparezca ni se desplace»). La hoja
    /// cuelga de un pivote puesto en el canto de las bisagras y abre siempre hacia el mismo lado (hacia dentro), como una
    /// puerta de verdad. F la abre o la cierra: el jugador se para un momento, alarga la mano al tirador y la empuja
    /// (<see cref="PlayerReach"/>, lo pinta <see cref="PlayerAnimator"/>); si está dentro, del lado al que abre, se aparta.
    /// Abierta por el jugador, se cierra sola cuando ha pasado y se ha alejado del vano; los NPC la abren al acercarse y
    /// se cierra cuando se van. La hoja no corta la malla de navegación (queda fuera del bake) y su collider solo está
    /// puesto con la puerta cerrada. Curvas en <see cref="DoorMath"/>.
    /// </summary>
    public sealed class HingedDoor : Interactable
    {
        [SerializeField] Transform hinge;
        [Tooltip("Grados que gira el pivote para abrir (el signo dice hacia qué lado).")]
        [SerializeField] float openAngle = 90f;
        [Tooltip("Dirección de la hoja desde la bisagra, en el espacio del pivote cerrado.")]
        [SerializeField] Vector3 leafDir = Vector3.right;
        [SerializeField] float width = 1f;
        [Tooltip("Hacia dónde abre (dentro), en el mundo.")]
        [SerializeField] Vector3 inward = Vector3.forward;
        [SerializeField] TrapHouse house;

        Quaternion closedRot;
        Collider[] leafColliders;
        float open01, from01, to01, moveStart = -10f, moveSeconds = 1f;
        bool moving;
        // Quién la abrió y cuándo cerrarla.
        bool byPlayer, playerCrossed;
        float playerSideAtOpen, clearSince = -1f, nextNpcCheck, npcSeenAt = -10f;
        static AudioClip latch, creak;
        static readonly Collider[] hits = new Collider[8];

        /// <summary>De 0 (cerrada) a 1 (abierta del todo).</summary>
        public float Open01 => open01;
        public bool IsOpen => to01 > 0.5f;
        public Transform Hinge => hinge;
        public float OpenAngle => openAngle;

        public override string Prompt => IsOpen ? "F: cerrar la puerta" : "F: abrir la puerta";

        /// <summary>Lo usa el generador.</summary>
        public void Configure(Transform hinge, float openAngle, Vector3 leafDirLocal, float width, Vector3 inwardWorld, TrapHouse house, float radius)
        {
            this.hinge = hinge;
            this.openAngle = openAngle;
            leafDir = leafDirLocal.normalized;
            this.width = width;
            inward = inwardWorld.normalized;
            this.house = house;
            this.radius = radius;
        }

        void Awake()
        {
            if (!hinge) return;
            closedRot = hinge.localRotation;
            leafColliders = hinge.GetComponentsInChildren<Collider>(true);
        }

        // ---------- Dónde está cada cosa ----------

        Vector3 LeafDirWorld => hinge.parent ? hinge.parent.rotation * (closedRot * leafDir) : closedRot * leafDir;

        /// <summary>Centro del vano, a ras de suelo.</summary>
        public Vector3 DoorwayCenter => hinge.position + LeafDirWorld * (width / 2f);

        /// <summary>El tirador ahora (en la hoja, cerca del canto, a 1 m del suelo), del lado de <paramref name="from"/>.</summary>
        public Vector3 HandleAt(Vector3 from)
        {
            var dir = hinge.rotation * leafDir;
            var normal = Vector3.Cross(Vector3.up, dir).normalized;
            if (Vector3.Dot(from - hinge.position, normal) < 0f) normal = -normal;
            return hinge.position + dir * (width * 0.86f) + Vector3.up * 1.0f + normal * 0.06f;
        }

        /// <summary>Lado del vano en el que está <paramref name="p"/>: +1 dentro (hacia donde abre), −1 fuera.</summary>
        public float SideOf(Vector3 p) => Mathf.Sign(Vector3.Dot(p - DoorwayCenter, inward));

        // ---------- La mano del jugador ----------

        static HingedDoor reachDoor;
        static float reachUntil;
        static Vector3 reachFrom;

        /// <summary>El jugador está alargando la mano al tirador: dónde (en el mundo). Lo usa el animador.</summary>
        public static bool PlayerReach(out Vector3 handle)
        {
            handle = default;
            if (!reachDoor || Time.time > reachUntil) return false;
            handle = reachDoor.HandleAt(reachFrom);
            return true;
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!hinge) return;
            bool opening = !IsOpen;
            var who = player.transform;
            reachDoor = this;
            reachFrom = who.position;
            reachUntil = Time.time + 0.45f;
            if (!player.TryGetComponent(out DoorNudge nudge)) nudge = player.gameObject.AddComponent<DoorNudge>();
            nudge.Begin(this);
            if (opening)
            {
                byPlayer = true;
                playerCrossed = false;
                playerSideAtOpen = SideOf(who.position);
                clearSince = -1f;
                // Va un instante por detrás de la mano: el empujón.
                Move(1f, DoorMath.OpenSeconds, delay: 0.12f);
                if (house) house.Noise(DoorwayCenter, loud: false);
            }
            else Move(0f, DoorMath.CloseSeconds, delay: 0.12f);
        }

        /// <summary>Donde se aparta el jugador si abre desde el lado al que gira la hoja: junto al marco, del lado del cerrojo.</summary>
        public Vector3 ClearSpot()
        {
            var dir = LeafDirWorld;
            return hinge.position + dir * (width + 0.45f) + inward * 0.5f;
        }

        /// <summary>Si <paramref name="p"/> está en el barrido de la hoja (dentro y a menos de su ancho de la bisagra).</summary>
        public bool InSwing(Vector3 p, float margin = 0.35f)
        {
            var d = p - hinge.position;
            d.y = 0f;
            return Vector3.Dot(d, inward) > -0.1f && d.magnitude < width + margin;
        }

        // ---------- Movimiento ----------

        float delayUntil;

        void Move(float target, float seconds, float delay = 0f)
        {
            if (Mathf.Approximately(target, to01) && moving) return;
            from01 = open01;
            to01 = target;
            moveSeconds = seconds;
            delayUntil = Time.time + delay;
            moveStart = delayUntil;
            moving = true;
            if (target > 0.5f) SetColliders(false);
        }

        void SetColliders(bool on)
        {
            if (leafColliders == null) return;
            foreach (var c in leafColliders)
                if (c) c.enabled = on;
        }

        void Update()
        {
            if (!hinge) return;
            float now = Time.time;
            if (moving && now >= delayUntil)
            {
                float u = Mathf.Clamp01((now - moveStart) / Mathf.Max(0.05f, moveSeconds));
                bool opening = to01 > from01;
                float shape = opening ? DoorMath.Open(u) : DoorMath.Close(u);
                open01 = opening ? Mathf.LerpUnclamped(from01, to01, shape) : from01 * shape;
                if (u <= 0.02f && opening) PlayAt(creak ??= ProceduralSfx.DoorCreak(), 0.35f);
                if (u >= 1f)
                {
                    moving = false;
                    open01 = to01;
                    if (to01 < 0.5f)
                    {
                        SetColliders(true);
                        PlayAt(latch ??= ProceduralSfx.DoorLatch(), 0.6f);
                    }
                }
                hinge.localRotation = closedRot * Quaternion.AngleAxis(openAngle * open01, Vector3.up);
            }
            if (now >= nextNpcCheck)
            {
                nextNpcCheck = now + 0.2f;
                ThinkAboutClosing(now);
            }
        }

        /// <summary>Los NPC la abren al llegar; abierta por el jugador, se cierra cuando ha pasado y se ha ido.</summary>
        void ThinkAboutClosing(float now)
        {
            var center = DoorwayCenter + Vector3.up;
            bool npcNear = Physics.OverlapSphereNonAlloc(center, 0.75f, hits, 1 << GameLayers.Npc, QueryTriggerInteraction.Ignore) > 0;
            if (npcNear)
            {
                npcSeenAt = now;
                if (!IsOpen) Move(1f, DoorMath.OpenSeconds);
                clearSince = -1f;
                return;
            }
            if (!IsOpen || moving) return;
            var player = PlayerInteractor.Instance ? PlayerInteractor.Instance.transform : null;
            bool playerClose = false;
            if (player)
            {
                var d = player.position - DoorwayCenter;
                d.y = 0f;
                playerClose = d.magnitude < 1.7f || InSwing(player.position);
                if (byPlayer && !playerCrossed && SideOf(player.position) != playerSideAtOpen && Mathf.Abs(Vector3.Dot(d, inward)) > 0.4f)
                    playerCrossed = true;
                // Abierta y sin pasar: se queda así hasta que se aleja mucho.
                if (byPlayer && !playerCrossed && d.magnitude < 8f) return;
            }
            if (playerClose || now - npcSeenAt < 1.5f)
            {
                clearSince = -1f;
                return;
            }
            if (clearSince < 0f) clearSince = now;
            if (now - clearSince < 0.6f) return;
            byPlayer = false;
            clearSince = -1f;
            Move(0f, DoorMath.CloseSeconds);
        }

        void PlayAt(AudioClip clip, float volume)
        {
            if (clip && Application.isPlaying) AudioSource.PlayClipAtPoint(clip, DoorwayCenter + Vector3.up, volume);
        }
    }

    /// <summary>
    /// El jugador abriendo o cerrando una <see cref="HingedDoor"/>: se para un momento de cara al tirador y, si estaba en el
    /// barrido de la hoja (dentro, del lado al que gira), da un paso al lado (no la atraviesa ni le golpea). Se añade sola al jugador.
    /// </summary>
    public sealed class DoorNudge : MonoBehaviour
    {
        public const float Seconds = 0.4f;
        PlayerMovement movement;
        CharacterController controller;
        HingedDoor door;
        float until;
        Vector3 clearSpot;
        bool stepAside;

        public bool Active => door && Time.time < until;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
        }

        public void Begin(HingedDoor door)
        {
            this.door = door;
            until = Time.time + Seconds;
            stepAside = door.InSwing(transform.position, 0.25f);
            clearSpot = door.ClearSpot();
            if (movement)
            {
                movement.ResetMotion();
                movement.Locked = true;
            }
        }

        void Update()
        {
            if (!door) return;
            if (Time.time >= until)
            {
                door = null;
                if (movement) movement.Locked = false;
                if (movement) movement.SetPlanarVelocity(Vector3.zero);
                return;
            }
            var handle = door.HandleAt(transform.position);
            var face = handle - transform.position;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 540f * Time.deltaTime);
            if (stepAside && controller && controller.enabled)
            {
                var to = clearSpot - transform.position;
                to.y = 0f;
                var step = Vector3.ClampMagnitude(to, 3.2f * Time.deltaTime);
                controller.Move(step + Vector3.down * 0.02f);
                // El animador da los pasos con esta velocidad.
                if (movement) movement.SetPlanarVelocity(step / Mathf.Max(Time.deltaTime, 1e-4f));
            }
        }
    }
}
