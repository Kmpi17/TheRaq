using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Hasta dónde se oye un sonido del mundo. La caída por defecto de Unity (logarítmica) nunca llega a cero: pasado
    /// <c>maxDistance</c> se queda sonando flojo en todo el mapa. Esta baja igual de natural (min/d) y se apaga del todo
    /// en <c>max</c>.
    /// </summary>
    public static class SpatialSound
    {
        const int CurveKeys = 24;
        static readonly Dictionary<float, AnimationCurve> curves = new();

        /// <summary>Volumen (0–1) a <paramref name="distance"/> m: entero hasta <paramref name="min"/> y cero desde <paramref name="max"/>.</summary>
        public static float Falloff(float distance, float min, float max)
        {
            if (distance <= min) return 1f;
            if (distance >= max) return 0f;
            float k = (distance - min) / (max - min);
            return min / distance * (1f - k * k);
        }

        /// <summary>Pone <paramref name="source"/> en 3D con esta caída.</summary>
        public static void Apply(AudioSource source, float min, float max)
        {
            source.spatialBlend = 1f;
            source.minDistance = min;
            source.maxDistance = max;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, CurveFor(min / max));
        }

        /// <summary>La caída en función de distancia/max, en tramos rectos y más juntos cerca, donde cambia deprisa.</summary>
        static AnimationCurve CurveFor(float ratio)
        {
            if (curves.TryGetValue(ratio, out var cached)) return cached;
            var keys = new Keyframe[CurveKeys];
            for (int i = 0; i < CurveKeys; i++)
            {
                float x = Mathf.Pow(ratio, 1f - i / (CurveKeys - 1f));
                keys[i] = new Keyframe(x, Falloff(x, ratio, 1f));
            }
            for (int i = 0; i < CurveKeys - 1; i++)
            {
                float slope = (keys[i + 1].value - keys[i].value) / (keys[i + 1].time - keys[i].time);
                keys[i].outTangent = slope;
                keys[i + 1].inTangent = slope;
            }
            return curves[ratio] = new AnimationCurve(keys);
        }
    }
}
