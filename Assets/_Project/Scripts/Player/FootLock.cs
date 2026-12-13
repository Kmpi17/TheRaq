using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Bloqueo de un pie (2026-12-13, fase 2b del plan de animaciones con Blender): quieto, el pie que pisa se queda donde
    /// está en el mundo aunque la pose cambie (mezclas entre clips, girar en el sitio, levantar el arma). Si la pose se aleja
    /// más de <see cref="StepAt"/>, da un paso: levanta el pie en arco hasta donde lo quiere la pose, en lugar de
    /// arrastrarlo. Lo que levanta la propia animación lo sigue tal cual. Lo usa <see cref="FootIk"/>; lógica pura.
    /// </summary>
    public sealed class FootLock
    {
        /// <summary>Distancia (m, en horizontal) entre el pie clavado y la pose a la que da un paso.</summary>
        public const float StepAt = 0.12f;
        /// <summary>Más lejos que esto no se camina: se pone directamente (teletransportes, volver de otro estado).</summary>
        public const float SnapAt = 0.6f;
        public const float StepSeconds = 0.22f, StepHeight = 0.07f;

        Vector3 locked, stepFrom;
        bool has;
        float step = -1f;

        public bool Stepping => step >= 0f;

        /// <summary>Lo lejos (m, en horizontal) que está la pose de donde está clavado el pie.</summary>
        public float Error(Vector3 animated) => has ? Flat(animated - locked).magnitude : 0f;

        /// <summary>Suelta el pie: el próximo <see cref="Update"/> lo clava donde esté.</summary>
        public void Reset()
        {
            has = false;
            step = -1f;
        }

        /// <summary>
        /// Dónde va el tobillo (en el mundo) este fotograma. <paramref name="animated"/>: donde lo pone la animación;
        /// <paramref name="planted"/>: si pisa; <paramref name="allowStep"/>: si puede empezar un paso (de uno en uno).
        /// </summary>
        public Vector3 Update(Vector3 animated, bool planted, bool allowStep, float dt)
        {
            if (!has)
            {
                locked = animated;
                has = true;
                return animated;
            }
            if (Stepping)
            {
                step += dt / StepSeconds;
                if (step >= 1f)
                {
                    step = -1f;
                    locked = animated;
                    return animated;
                }
                float s = Mathf.SmoothStep(0f, 1f, step);
                var p = Vector3.Lerp(stepFrom, animated, s);
                p.y = animated.y + StepHeight * Mathf.Sin(Mathf.PI * step);
                return p;
            }
            float error = Error(animated);
            if (!planted || error > SnapAt)
            {
                locked = animated;
                return animated;
            }
            var held = new Vector3(locked.x, animated.y, locked.z);
            if (error > StepAt && allowStep)
            {
                stepFrom = held;
                step = 0f;
            }
            return held;
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
