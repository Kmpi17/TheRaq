using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Dónde va cada articulación del tronco respecto a su padre (2026-12-16, petición del usuario: «más partes dentro
    /// del cuerpo»). Lo comparten el cuerpo de piezas (<c>BuildPlayerBody</c>), el esqueleto de horneado
    /// (<c>AnimationBaker</c>) y el de Blender (<c>blender/personajes/personaje_base.py</c>, a mano: mismas cifras).
    /// <code>
    /// Cuerpo 0.92 → Columna 0.97 → Pecho 1.22 → Cuello 1.47 → Craneo 1.58
    ///                              Pecho → Clavicula (±0.04, 1.40) → Hombro (±0.235, 1.42)
    /// </code>
    /// La columna se dobla en dos tramos, la cabeza gira sobre el cuello y los hombros suben y bajan con la clavícula.
    /// </summary>
    public static class SkeletonLayout
    {
        public static readonly Vector3 Spine = new(0f, 0.05f, 0f);
        public static readonly Vector3 Chest = new(0f, 0.25f, 0f);
        public static readonly Vector3 Neck = new(0f, 0.25f, 0f);
        public static readonly Vector3 Head = new(0f, 0.11f, 0f);

        /// <summary>La clavícula, desde el pecho (<paramref name="side"/>: −1 izquierda, 1 derecha).</summary>
        public static Vector3 Clavicle(float side) => new(side * 0.04f, 0.18f, 0f);

        /// <summary>El hombro, desde su clavícula.</summary>
        public static Vector3 Shoulder(float side) => new(side * 0.195f, 0.02f, 0f);

        /// <summary>Lo que se lleva el pecho de la inclinación y el giro procedurales del tronco (el resto, la columna).</summary>
        public const float ChestShare = 0.5f;
        /// <summary>Lo que se lleva el cuello de la inclinación y el giro procedurales de la cabeza (el resto, el cráneo).</summary>
        public const float NeckShare = 0.35f;

        /// <summary>
        /// La fracción <paramref name="t"/> de un giro. Repartido entre una articulación y su hija (en reposo, con los mismos
        /// ejes): Part(q, t) * Part(q, 1 − t) = q, así que el total no cambia y la curva sale más suave.
        /// </summary>
        public static Quaternion Part(Quaternion q, float t) => Quaternion.SlerpUnclamped(Quaternion.identity, q, t);
    }
}
