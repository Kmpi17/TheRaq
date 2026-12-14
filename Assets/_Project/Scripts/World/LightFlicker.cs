using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Bombilla con mal contacto: casi siempre bien y, a ratos, parpadea. Solo cambia la intensidad, nunca
    /// <c>enabled</c> (eso es de <see cref="TrapFlat"/>), y no mueve nada: vale dentro de <c>Mundo</c>.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        /// <summary>Lo más floja que se queda: se sigue viendo el cuarto.</summary>
        public const float Lowest = 0.3f;
        Light lamp;
        float full;

        void Awake()
        {
            lamp = GetComponent<Light>();
            full = lamp.intensity;
        }

        void Update()
        {
            if (lamp.enabled) lamp.intensity = full * Level(Time.time);
        }

        /// <summary>Cuánto alumbra (de <see cref="Lowest"/> a 1) en el segundo <paramref name="time"/>: un rato malo de cada pocos.</summary>
        public static float Level(float time)
        {
            if (Mathf.PerlinNoise(time * 0.35f, 7.3f) < 0.52f) return 1f;
            return Mathf.PerlinNoise(time * 11f, 2.1f) < 0.45f ? Lowest : 1f;
        }
    }
}
