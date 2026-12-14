using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Huesos auxiliares del cuerpo de Blender (2026-12-14). No están en los clips: salen de la pose ya puesta por
    /// <see cref="PlayerAnimator"/> o <see cref="NpcAnimator"/>, así que valen para cualquier animación.
    /// <list type="bullet">
    /// <item><c>Rotula</c>, <c>Codillo</c>, <c>Hombrera</c> y <c>Cintura</c> giran la mitad que su articulación (rodilla,
    /// codo, hombro y columna): la ropa dobla en ángulo sin aplastarse ni pellizcarse.</item>
    /// <item><c>GiroBrazo</c> se lleva la mitad de lo que se retuerce la muñeca.</item>
    /// <item><c>Punta</c> son los dedos del pie: al levantar el talón se quedan planos en el suelo.</item>
    /// </list>
    /// Los pone <c>PrototypeSceneBuilder.SkinnedBody</c>.
    /// </summary>
    [DefaultExecutionOrder(100)] // después de los animadores
    public sealed class BodyHelpers : MonoBehaviour
    {
        /// <summary>Altura de la bola del pie pisando plano, y cuánto tiene que subir para que los dedos se estiren.</summary>
        public const float BallRest = 0.02f, BallLift = 0.07f;
        /// <summary>Lo más que doblan los dedos (grados).</summary>
        public const float MaxToe = 55f;

        [SerializeField] Transform[] joint, half, hand, forearm, foot, toe;

        /// <summary>Cada lista va por parejas: la articulación que manda y el auxiliar que la sigue.</summary>
        public void Setup(Transform[] joints, Transform[] halves, Transform[] hands, Transform[] forearms, Transform[] feet, Transform[] toes)
        {
            joint = joints;
            half = halves;
            hand = hands;
            forearm = forearms;
            foot = feet;
            toe = toes;
        }

        void LateUpdate()
        {
            if (joint == null) return;
            for (int i = 0; i < joint.Length; i++)
                half[i].localRotation = Quaternion.Slerp(Quaternion.identity, joint[i].localRotation, 0.5f);
            for (int i = 0; i < hand.Length; i++)
                forearm[i].localRotation = HalfTwist(hand[i].localRotation);
            for (int i = 0; i < foot.Length; i++)
            {
                // En el espacio del cuerpo: vale tumbado, en una cuesta o dentro de un coche.
                float down = -transform.InverseTransformDirection(foot[i].forward).y;
                float pitch = Mathf.Asin(Mathf.Clamp(down, -1f, 1f)) * Mathf.Rad2Deg;
                toe[i].localRotation = Quaternion.Euler(-ToeBend(pitch, transform.InverseTransformPoint(toe[i].position).y), 0f, 0f);
            }
        }

        /// <summary>
        /// Cuánto suben los dedos respecto al pie (grados). <paramref name="pitch"/>: inclinación del pie, puntas abajo
        /// positivo; <paramref name="ballHeight"/>: altura de la bola del pie. En el aire, nada.
        /// </summary>
        public static float ToeBend(float pitch, float ballHeight)
        {
            float contact = 1f - Mathf.Clamp01((ballHeight - BallRest) / BallLift);
            return Mathf.Clamp(pitch, 0f, MaxToe) * contact;
        }

        /// <summary>La mitad de lo que gira la mano sobre el eje del antebrazo (Y), sin lo que dobla la muñeca.</summary>
        public static Quaternion HalfTwist(Quaternion handLocal)
        {
            float twist = 2f * Mathf.Atan2(handLocal.y, handLocal.w) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, 0.5f * Mathf.DeltaAngle(0f, twist), 0f);
        }
    }
}
