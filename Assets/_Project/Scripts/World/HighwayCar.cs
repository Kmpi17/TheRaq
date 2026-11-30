using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Coche decorativo de la autopista hundida: recorre en línea recta su carril de <see cref="start"/> a
    /// <see cref="end"/> a velocidad constante y, al llegar al final, vuelve a empezar (ver <see cref="HighwayLoop"/>).
    /// Los extremos tienen que quedar fuera de la vista: el sur en la niebla y el norte dentro del túnel.
    /// No tiene colisiones, salvo en la autopista este (<see cref="SetYields"/>), donde frena si tiene algo delante.
    /// </summary>
    public class HighwayCar : MonoBehaviour
    {
        [SerializeField] Vector3 start;
        [SerializeField] Vector3 end;
        [SerializeField] float speed = 22f;
        [Tooltip("Distancia inicial, para que los coches no vayan todos juntos.")]
        [SerializeField] float startDistance;

        [Tooltip("Frena si tiene algo delante (autopista este, donde puede entrar el jugador). Necesita collider.")]
        [SerializeField] bool yields;
        [SerializeField] float carLength = 4.8f;

        float distance, current = -1f, ahead = 99f, nextLook;

        /// <summary>Capas que hacen frenar: coches, el jugador (Ignore Raycast) y los NPC.</summary>
        const int LookMask = (1 << 6) | (1 << 2) | (1 << 7);

        public float Distance => distance;
        public bool Yields => yields;

        /// <summary>Que frene si tiene algo delante (lo usa el generador en la autopista este).</summary>
        public void SetYields(float length)
        {
            yields = true;
            carLength = length;
        }

        /// <summary>Lo usa el generador de la escena para configurar el recorrido.</summary>
        public void Configure(Vector3 from, Vector3 to, float metersPerSecond, float initialDistance)
        {
            start = from;
            end = to;
            speed = metersPerSecond;
            startDistance = initialDistance;
            distance = HighwayLoop.Advance(initialDistance, 0f, Vector3.Distance(from, to));
            Place();
        }

        void OnEnable()
        {
            distance = HighwayLoop.Advance(startDistance, 0f, Vector3.Distance(start, end));
            Place();
        }

        void Update()
        {
            float dt = Time.deltaTime, want = speed;
            if (yields)
            {
                if (Time.time >= nextLook)
                {
                    nextLook = Time.time + 0.15f;
                    ahead = LookAhead();
                }
                want = speed * HighwayLoop.Yield(ahead);
            }
            if (current < 0f) current = want;
            current = Mathf.MoveTowards(current, want, (want < current ? 14f : 4f) * dt);
            distance = HighwayLoop.Advance(distance, current * dt, Vector3.Distance(start, end));
            Place();
        }

        float LookAhead()
        {
            var dir = (end - start).normalized;
            var origin = transform.position + Vector3.up * 0.8f + dir * (carLength / 2f + 1.2f);
            return Physics.SphereCast(origin, 0.9f, dir, out var hit, 30f, LookMask, QueryTriggerInteraction.Ignore) ? hit.distance : 99f;
        }

        void Place()
        {
            var direction = end - start;
            if (direction.sqrMagnitude < 0.01f) return;
            transform.SetPositionAndRotation(start + direction.normalized * distance, Quaternion.LookRotation(direction));
        }
    }

    /// <summary>Recorrido en bucle de los coches de la autopista, sin dependencias de escena para testearlo en EditMode.</summary>
    public static class HighwayLoop
    {
        /// <summary>
        /// Avanza <paramref name="delta"/> metros desde <paramref name="distance"/> en un recorrido de
        /// <paramref name="length"/> metros y vuelve al principio al pasarse del final. Siempre devuelve [0, length).
        /// </summary>
        public static float Advance(float distance, float delta, float length)
        {
            if (length <= 0f) return 0f;
            float d = Mathf.Repeat(distance + delta, length);
            return d >= length ? 0f : d;
        }

        /// <summary>Fracción de su velocidad a la que va con algo a <paramref name="ahead"/> metros: parado a 6 m, entera a 28 m.</summary>
        public static float Yield(float ahead) => Mathf.Clamp01(Mathf.InverseLerp(6f, 28f, ahead));
    }
}
