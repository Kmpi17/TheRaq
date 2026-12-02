using System;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Patada frontal del jugador (2026-12-01, para tirar puertas: <see cref="BreachDoor"/>). No hay clip de Mixamo: la
    /// pose la pinta <see cref="PlayerAnimator"/> con <see cref="Phase"/> (recoger la rodilla, estirar la pierna con el
    /// cuerpo echado atrás y volver). Mientras dura, el jugador no se mueve. En <see cref="ImpactAt"/> llama al golpe.
    /// </summary>
    public sealed class PlayerKick : MonoBehaviour
    {
        public const float Seconds = 0.8f, ImpactAt = 0.36f;

        PlayerMovement movement;
        PlayerVitals vitals;
        Action onImpact;
        float start = -10f;
        bool hit;

        public bool Kicking => Time.time - start < Seconds;
        /// <summary>Del 0 al 1 a lo largo de la patada.</summary>
        public float Phase => Mathf.Clamp01((Time.time - start) / Seconds);

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            vitals = GetComponent<PlayerVitals>();
        }

        /// <summary>Da una patada hacia <paramref name="facing"/>; <paramref name="impact"/> se llama cuando la pierna llega.</summary>
        public bool Kick(Vector3 facing, Action impact)
        {
            if (Kicking || (vitals && vitals.Dead)) return false;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(facing);
            if (movement)
            {
                movement.ForceStand();
                movement.ResetMotion();
                movement.Locked = true;
            }
            onImpact = impact;
            start = Time.time;
            hit = false;
            return true;
        }

        void Update()
        {
            if (start < 0f) return;
            float p = (Time.time - start) / Seconds;
            if (!hit && p >= ImpactAt / Seconds)
            {
                hit = true;
                onImpact?.Invoke();
                onImpact = null;
            }
            if (p >= 1f)
            {
                start = -10f;
                if (movement && !(vitals && vitals.Dead)) movement.Locked = false;
            }
        }

        /// <summary>
        /// Ángulos de la pierna derecha (cadera, rodilla) y del cuerpo (inclinación) en la fase <paramref name="p"/>:
        /// recoge la rodilla (0–0.3), la estira de golpe (0.3–0.5) y vuelve (0.5–1). Lógica pura.
        /// </summary>
        public static void Pose(float p, out float hip, out float knee, out float lean)
        {
            if (p < 0.3f)
            {
                float k = Mathf.SmoothStep(0f, 1f, p / 0.3f);
                hip = -75f * k;
                knee = 105f * k;
                lean = -6f * k;
            }
            else if (p < 0.5f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (p - 0.3f) / 0.2f);
                hip = Mathf.Lerp(-75f, -82f, k);
                knee = Mathf.Lerp(105f, 6f, k);
                lean = Mathf.Lerp(-6f, -16f, k);
            }
            else
            {
                float k = Mathf.SmoothStep(0f, 1f, (p - 0.5f) / 0.5f);
                hip = Mathf.Lerp(-82f, 0f, k);
                knee = Mathf.Lerp(6f, 0f, k) + Mathf.Sin(k * Mathf.PI) * 40f;
                lean = Mathf.Lerp(-16f, 0f, k);
            }
        }
    }
}
