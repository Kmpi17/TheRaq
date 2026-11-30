using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// IK de brazo con orientación de la mano (2026-11-30; antes, <c>SolveArm</c> de cada animador). Lo comparten
    /// <c>PlayerAnimator</c> y <c>NpcAnimator</c>. Lo que arregla, frente al IK de antes:
    /// <list type="bullet">
    /// <item>La mano se orienta al agarre (antes iba recta con el antebrazo) y es la palma, no la muñeca, la que va al
    /// mango: <see cref="WristFor"/> resta el centro del mango en la mano (<see cref="HandPoser.GripCenter"/>).</item>
    /// <item>El giro del brazo sobre su eje está controlado: el brazo dobla hacia donde está el codo (con el codo por
    /// detrás, como la malla) y el antebrazo se gira (pronación) para que la palma mire hacia donde tiene que mirar; la
    /// muñeca solo dobla. Antes era <c>FromToRotation</c>, que dejaba el giro al azar y retorcía la mano.</item>
    /// </list>
    /// En reposo todas las articulaciones tienen rotación local identidad: el brazo cuelga (−Y), el codo dobla hacia
    /// delante (+Z) y la palma mira al cuerpo (−X en la derecha, +X en la izquierda).
    /// </summary>
    public static class ArmRig
    {
        static readonly Quaternion RestUpper = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.forward));

        /// <summary>Normal de la palma en reposo (en el espacio de la mano) de la mano del lado <paramref name="side"/> (−1 izquierda, 1 derecha).</summary>
        public static Vector3 RestPalm(float side) => new(-side, 0f, 0f);

        /// <summary>Dónde tiene que ir la muñeca (el hueso Mano) para que el centro del mango quede en <paramref name="gripWorld"/> con la mano girada así.</summary>
        public static Vector3 WristFor(Vector3 gripWorld, Quaternion handWorld, Vector3 gripCenterInHand)
            => gripWorld - handWorld * gripCenterInHand;

        /// <summary>
        /// Resuelve el brazo: <paramref name="wristParent"/> es dónde va la muñeca, en el espacio del padre del hombro.
        /// <paramref name="handParent"/>, si se da, es la rotación que debe acabar teniendo la mano (en el mismo espacio).
        /// Devuelve las rotaciones locales del hombro, el codo y la mano.
        /// </summary>
        public static void Solve(Vector3 shoulderPos, float upper, float lower, float side, Vector3 wristParent, Quaternion? handParent,
            Vector3 pole, out Quaternion shoulderLocal, out Quaternion elbowLocal, out Quaternion handLocal)
        {
            AnimationMath.SolveTwoBone(shoulderPos, wristParent, upper, lower, pole, out var up, out var low);
            // El brazo dobla hacia el antebrazo; estirado, hacia el polo (el codo queda al otro lado).
            var bend = low - up * Vector3.Dot(low, up);
            if (bend.sqrMagnitude < 1e-4f)
            {
                bend = -(pole - up * Vector3.Dot(pole, up));
                if (bend.sqrMagnitude < 1e-6f) bend = Vector3.Cross(up, Vector3.right);
            }
            shoulderLocal = Quaternion.LookRotation(up, bend.normalized) * RestUpper;

            var lowLocal = Quaternion.Inverse(shoulderLocal) * low;
            var restPalm = RestPalm(side);
            // La palma que se quiere, en el espacio del brazo; sin mano que orientar, la de reposo (sin giro).
            var palm = handParent.HasValue ? Quaternion.Inverse(shoulderLocal) * (handParent.Value * restPalm) : restPalm;
            palm -= lowLocal * Vector3.Dot(palm, lowLocal);
            if (palm.sqrMagnitude < 1e-4f) palm = restPalm - lowLocal * Vector3.Dot(restPalm, lowLocal);
            elbowLocal = Quaternion.LookRotation(lowLocal, palm.normalized) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, restPalm));
            handLocal = handParent.HasValue ? Quaternion.Inverse(shoulderLocal * elbowLocal) * handParent.Value : Quaternion.identity;
        }

        /// <summary>
        /// Lo mismo con las articulaciones de verdad: <paramref name="wristWorld"/> y <paramref name="handWorld"/> en el
        /// mundo. El padre del hombro (la columna) ya tiene que estar en su pose de este fotograma.
        /// </summary>
        public static void Solve(Transform shoulder, Transform elbow, Transform hand, float side, Vector3 wristWorld, Quaternion? handWorld,
            Vector3 pole, out Quaternion shoulderLocal, out Quaternion elbowLocal, out Quaternion handLocal)
        {
            var parent = shoulder.parent;
            float upper = elbow ? elbow.localPosition.magnitude : 0.3f;
            float lower = hand ? hand.localPosition.magnitude : 0.3f;
            Quaternion? handParent = handWorld.HasValue ? Quaternion.Inverse(parent.rotation) * handWorld.Value : null;
            Solve(shoulder.localPosition, upper, lower, side, parent.InverseTransformPoint(wristWorld), handParent, pole,
                out shoulderLocal, out elbowLocal, out handLocal);
        }

        /// <summary>Polo del codo por defecto (abajo, atrás y hacia fuera), en el espacio de la columna.</summary>
        public static Vector3 DefaultPole(float side) => new(side * 0.5f, -0.6f, -1f);
    }
}
