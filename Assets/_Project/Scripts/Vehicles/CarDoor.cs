using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Puerta del conductor de un coche (2026-12-03, petición del usuario: «abre la puerta, se coloca, se sienta y la
    /// cierra»). La hoja es un objeto aparte del modelo (<c>PuertaConductor</c>, con chapa, ventanilla, tirador y
    /// cerradura) que gira sobre la bisagra de delante; detrás queda el hueco oscuro con el asiento. Además sabe dónde está
    /// cada cosa de ese lado, en el espacio del coche: el tirador y la cerradura, dónde ponerse para abrir y para meterse,
    /// el asiento y el volante. La mueven <see cref="VehicleEntry"/> (subir, bajar, forzar) y la policía o las bandas al
    /// bajarse (<see cref="Pulse"/>). Sin generador (coches de prueba) se estima todo con los colliders y no hay hoja.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarDoor : MonoBehaviour
    {
        [Tooltip("Pivote de la puerta (bisagra delantera) dentro del modelo; null si el coche no tiene puerta aparte.")]
        [SerializeField] Transform hinge;
        [SerializeField] float openAngle = 68f;
        [Tooltip("Espacio del coche: chapa del lado del conductor (x < 0), juntas delantera y trasera de la puerta, cintura y suelo.")]
        [SerializeField] float sideX = -1f, frontZ = 0.9f, rearZ = -0.3f, beltY = 0.9f, floorY = -0.1f, halfLength = 2.5f;
        [Tooltip("Cadera del conductor sentado (espacio del coche).")]
        [SerializeField] Vector3 seat = new(-0.5f, 0.5f, 0f);
        [SerializeField] bool configured;

        float open01;
        Quaternion closedRot = Quaternion.identity;
        bool hasRot;
        float pulseStart = -10f;
        static AudioClip openClip;

        /// <summary>Lo usa el generador (<c>MakeDrivable</c>). Todo en el espacio del coche.</summary>
        public void Configure(Transform hinge, float openAngle, float sideX, float frontZ, float rearZ, float beltY, float floorY, float halfLength, Vector3 seat)
        {
            this.hinge = hinge;
            this.openAngle = openAngle;
            this.sideX = sideX;
            this.frontZ = frontZ;
            this.rearZ = rearZ;
            this.beltY = beltY;
            this.floorY = floorY;
            this.halfLength = halfLength;
            this.seat = seat;
            configured = true;
        }

        /// <summary>La puerta de <paramref name="car"/> (la crea, estimada, si el coche no tiene).</summary>
        public static CarDoor For(VehicleController car)
        {
            if (!car) return null;
            if (car.TryGetComponent(out CarDoor door)) return door;
            door = car.gameObject.AddComponent<CarDoor>();
            door.Guess();
            return door;
        }

        /// <summary>Sin generador: medidas a partir de las cajas de colisión y las ruedas.</summary>
        void Guess()
        {
            if (configured) return;
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            foreach (var box in GetComponentsInChildren<BoxCollider>())
            {
                for (int k = 0; k < 8; k++)
                {
                    var corner = box.center + Vector3.Scale(box.size / 2f, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    var local = transform.InverseTransformPoint(box.transform.TransformPoint(corner));
                    min = Vector3.Min(min, local);
                    max = Vector3.Max(max, local);
                }
            }
            if (float.IsInfinity(min.x))
            {
                min = new Vector3(-0.95f, 0.3f, -2.4f);
                max = new Vector3(0.95f, 1.4f, 2.4f);
            }
            floorY = min.y - 0.35f;
            foreach (var wheel in GetComponentsInChildren<WheelCollider>())
            {
                var p = transform.InverseTransformPoint(wheel.transform.position);
                floorY = p.y - wheel.suspensionDistance * (1f - wheel.suspensionSpring.targetPosition) - wheel.radius;
                break;
            }
            float length = max.z - min.z;
            sideX = min.x;
            halfLength = length / 2f;
            frontZ = (min.z + max.z) / 2f + length * 0.18f;
            rearZ = frontZ - 1.2f;
            beltY = Mathf.Lerp(min.y, max.y, 0.45f);
            seat = new Vector3(sideX + 0.48f, floorY + 0.58f, frontZ - 1.0f);
            configured = true;
        }

        void Awake()
        {
            if (hinge && !hasRot)
            {
                closedRot = hinge.localRotation;
                hasRot = true;
            }
            enabled = false; // solo trabaja por fotograma mientras abre y cierra sola (Pulse): hay cientos de coches
        }

        // ---------- Abrir y cerrar ----------

        /// <summary>De 0 (cerrada) a 1 (abierta del todo, <see cref="OpenAngle"/>°). Lo pone quien la mueve, fotograma a fotograma.</summary>
        public float Open01
        {
            get => open01;
            set
            {
                float v = Mathf.Clamp(value, -0.05f, 1.08f);
                if (v > 0.02f && open01 <= 0.02f && Application.isPlaying)
                {
                    openClip ??= ProceduralSfx.CarDoorOpen();
                    AudioSource.PlayClipAtPoint(openClip, HandleWorld, 0.5f);
                }
                open01 = v;
                if (!hinge) return;
                if (!hasRot)
                {
                    closedRot = hinge.localRotation;
                    hasRot = true;
                }
                hinge.localRotation = closedRot * Quaternion.AngleAxis(openAngle * v, Vector3.up);
            }
        }

        public float OpenAngle => openAngle;
        public bool HasLeaf => hinge;

        /// <summary>Abre y cierra sola (un NPC que baja o sube): 0.4 s abriendo, 0.8 s abierta y 0.35 s cerrando.</summary>
        public void Pulse()
        {
            pulseStart = Time.time;
            enabled = true;
        }

        void Update()
        {
            if (pulseStart < 0f)
            {
                enabled = false;
                return;
            }
            float t = Time.time - pulseStart;
            if (t > 1.6f)
            {
                pulseStart = -10f;
                enabled = false;
                Open01 = 0f;
                var car = GetComponent<VehicleController>();
                if (car) car.PlayDoorSound();
                return;
            }
            Open01 = t < 0.4f ? DoorMath.Open(t / 0.4f) : t < 1.2f ? 1f : DoorMath.Close((t - 1.2f) / 0.4f);
        }

        // ---------- Dónde está cada cosa (en el mundo) ----------

        Vector3 W(Vector3 local) => transform.TransformPoint(local);

        /// <summary>Un punto de la hoja (dado con la puerta cerrada, en el espacio del coche) donde esté ahora.</summary>
        public Vector3 OnLeaf(Vector3 localClosed)
        {
            if (!hinge || Mathf.Abs(open01) < 1e-4f) return W(localClosed);
            var pivot = new Vector3(sideX, localClosed.y, frontZ);
            var rotated = pivot + Quaternion.AngleAxis(openAngle * open01, Vector3.up) * (localClosed - pivot);
            return W(rotated);
        }

        /// <summary>Hacia fuera de la chapa del conductor (en horizontal).</summary>
        public Vector3 Outward
        {
            get
            {
                var o = -transform.right;
                o.y = 0f;
                return o.sqrMagnitude > 1e-4f ? o.normalized : Vector3.left;
            }
        }

        /// <summary>Hacia delante del coche (en horizontal).</summary>
        public Vector3 Forward
        {
            get
            {
                var f = transform.forward;
                f.y = 0f;
                return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
            }
        }

        public float DoorLength => frontZ - rearZ;
        public float HalfLength => halfLength;
        public float SideX => sideX;
        /// <summary>Suelo bajo el coche (y en el mundo).</summary>
        public float FloorWorldY => W(new Vector3(0f, floorY, 0f)).y;

        /// <summary>El tirador de fuera, donde esté la hoja ahora.</summary>
        public Vector3 HandleWorld => OnLeaf(new Vector3(sideX - 0.03f, beltY - 0.12f, rearZ + 0.2f));
        /// <summary>La cerradura (bajo el tirador, más cerca del canto), donde esté la hoja ahora.</summary>
        public Vector3 LockWorld => OnLeaf(new Vector3(sideX - 0.03f, beltY - 0.13f, rearZ + 0.36f));
        /// <summary>El marco de la ventanilla por dentro, cerca del canto: de ahí tira el conductor para cerrar.</summary>
        public Vector3 InnerPullWorld => OnLeaf(new Vector3(sideX + 0.06f, beltY + 0.02f, rearZ + 0.3f));
        /// <summary>El canto de la ventanilla por fuera: de ahí se empuja para cerrar desde la calle.</summary>
        public Vector3 OuterPushWorld => OnLeaf(new Vector3(sideX - 0.04f, beltY + 0.12f, rearZ + 0.15f));

        /// <summary>Dónde se pone para abrir (o forzar): junto al canto de la puerta, fuera de su barrido.</summary>
        public Vector3 StandToOpen => W(new Vector3(sideX - 0.6f, floorY, rearZ + 0.42f));
        /// <summary>Tras abrir, un paso atrás: fuera del barrido de la hoja.</summary>
        public Vector3 StandAside => W(new Vector3(sideX - 0.62f, floorY, rearZ - 0.12f));
        /// <summary>Tras bajar: fuera del barrido de la puerta abierta, detrás de su canto, para cerrarla de un empujón.</summary>
        public Vector3 StandToClose => W(new Vector3(sideX - 0.95f, floorY, rearZ + 0.1f));
        /// <summary>Entre la puerta abierta y el coche, delante del asiento, para meterse.</summary>
        public Vector3 StandInOpening => W(new Vector3(sideX - 0.4f, floorY, seat.z + 0.05f));
        /// <summary>Donde quedan los pies (la raíz del jugador) sentado al volante.</summary>
        public Vector3 SeatRoot => W(new Vector3(seat.x, floorY, seat.z));
        /// <summary>Cadera del conductor sentado.</summary>
        public Vector3 SeatHip => W(seat);
        /// <summary>Altura de la cadera sentado sobre el suelo del coche (para el animador).</summary>
        public float SeatHeight => seat.y - floorY;
        /// <summary>Centro del volante.</summary>
        public Vector3 WheelCenter => W(seat + new Vector3(0f, 0.4f, 0.5f));
        public Vector3 Right => transform.right;

        /// <summary>Esquinas por las que rodear el coche andando hasta el lado del conductor (en el mundo).</summary>
        public Vector3 Corner(bool front, bool driverSide)
            => W(new Vector3(driverSide ? sideX - 0.75f : -sideX + 0.75f, floorY, front ? halfLength + 0.7f : -halfLength - 0.7f));

        /// <summary><paramref name="world"/> en el espacio del coche.</summary>
        public Vector3 Local(Vector3 world) => transform.InverseTransformPoint(world);
    }
}
