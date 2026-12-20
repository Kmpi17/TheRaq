using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Bombilla con mal contacto: casi siempre bien y, a ratos, parpadea. Solo cambia la intensidad, nunca
    /// <c>enabled</c> (eso es de <see cref="TrapFlat"/> y <see cref="ShopInterior"/>), y no mueve nada: vale dentro de
    /// <c>Mundo</c>. Si se le da el tubo (<see cref="Configure"/>), su brillo baja a la vez que la luz.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        /// <summary>Lo más floja que se queda: se sigue viendo el cuarto.</summary>
        public const float Lowest = 0.3f;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer tube;
        [SerializeField] int tubeMaterial;
        Light lamp;
        float full, shown = 1f;
        MaterialPropertyBlock block;

        /// <summary>El tubo que parpadea con la luz: su renderer y cuál de sus materiales es (lo usa el generador).</summary>
        public void Configure(Renderer tube, int tubeMaterial)
        {
            this.tube = tube;
            this.tubeMaterial = tubeMaterial;
        }

        void Awake()
        {
            lamp = GetComponent<Light>();
            full = lamp.intensity;
        }

        void Update()
        {
            if (!lamp.enabled) return;
            float level = Level(Time.time);
            lamp.intensity = full * level;
            if (!tube || Mathf.Approximately(level, shown)) return;
            shown = level;
            block ??= new MaterialPropertyBlock();
            block.SetColor(EmissionColor, tube.sharedMaterials[tubeMaterial].GetColor(EmissionColor) * level);
            tube.SetPropertyBlock(block, tubeMaterial);
        }

        /// <summary>Cuánto alumbra (de <see cref="Lowest"/> a 1) en el segundo <paramref name="time"/>: un rato malo de cada pocos.</summary>
        public static float Level(float time)
        {
            if (Mathf.PerlinNoise(time * 0.35f, 7.3f) < 0.52f) return 1f;
            return Mathf.PerlinNoise(time * 11f, 2.1f) < 0.45f ? Lowest : 1f;
        }
    }
}
