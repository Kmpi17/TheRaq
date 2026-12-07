using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Ventana falsa de un interior lejos del mapa (pisos trap, 2026-12-07): el cristal y su luz siguen la hora, gris frío
    /// de día y naranja de farola de noche. <see cref="WeatherSystem"/> fija cuánto es de noche con <see cref="SetLevel"/>,
    /// igual que las farolas (<see cref="NightLight"/>).
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class WindowGlow : MonoBehaviour
    {
        /// <summary>Brillo del cristal. Por debajo de 1 en todos los canales: si no, sale blanco quemado.</summary>
        public static readonly Color Day = new(0.6f, 0.64f, 0.7f), Night = new(0.5f, 0.27f, 0.1f);
        const float NightLightFactor = 0.6f; // la farola de la calle da menos luz al cuarto que el cielo

        static readonly List<WindowGlow> active = new();
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static MaterialPropertyBlock block;
        static float level;

        [Tooltip("La luz que entra por la ventana (sin sombras y de alcance corto).")]
        [SerializeField] Light glow;
        [SerializeField] float dayIntensity = 0.8f;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(Light glow)
        {
            this.glow = glow;
            dayIntensity = glow.intensity;
        }

        /// <summary>Color de la ventana según cuánto es de noche (0 de día, 1 de noche).</summary>
        public static Color ColorAt(float night) => Color.Lerp(Day, Night, night);

        void OnEnable()
        {
            active.Add(this);
            Apply(level);
        }

        void OnDisable() => active.Remove(this);

        /// <summary>Pone esta ventana al nivel de noche dado (también en el editor, para las capturas).</summary>
        public void Apply(float night)
        {
            var color = ColorAt(night);
            block ??= new MaterialPropertyBlock();
            block.SetColor(EmissionId, color);
            GetComponent<Renderer>().SetPropertyBlock(block);
            if (!glow) return;
            glow.color = color / color.maxColorComponent;
            glow.intensity = dayIntensity * Mathf.Lerp(1f, NightLightFactor, night);
        }

        public static void SetLevel(float night)
        {
            if (Mathf.Approximately(night, level)) return;
            level = night;
            foreach (var w in active) w.Apply(night);
        }
    }
}
