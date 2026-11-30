using System;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Va en el contenedor del personaje de Blender ("CuerpoPS2"); lo rellena el generador
    /// (<c>PrototypeSceneBuilder.SkinnedBody.cs</c>). Dice qué materiales de cada malla se tiñen con el color de la prenda
    /// (los demás van tal cual: suelas, cristales, la camiseta de debajo del chaleco…), cuál es la cara y qué peinados y
    /// caras hay. <see cref="PlayerOutfit"/> lo usa para vestir y para elegir el aspecto de cada NPC.
    /// </summary>
    public sealed class SkinnedLooks : MonoBehaviour
    {
        [Serializable]
        public sealed class Piece
        {
            public Renderer renderer;
            /// <summary>Por material: ¿se tiñe con el color de la prenda?</summary>
            public bool[] tinted = new bool[0];
            /// <summary>Material de la cara (se le cambia la textura), o −1.</summary>
            public int face = -1;
        }

        public Piece[] pieces = new Piece[0];
        /// <summary>Texturas de cara; la 0 es la del jugador.</summary>
        public Texture2D[] faces = new Texture2D[0];
        /// <summary>Peinados (mallas Pelo_&lt;id&gt;); "" es la cabeza rapada. El 0 es el del jugador (trenzas).</summary>
        public string[] hairs = new string[0];

        /// <summary>Peinados que se ven con el uniforme de policía: cortos.</summary>
        public static readonly string[] ShortHairs = { "Degradado", "" };

        /// <summary>Peinado y cara de un aspecto (un número cualquiera; 0 = el del jugador).</summary>
        public (string hair, int face) Look(int look, bool shortHair)
        {
            look = look == int.MinValue ? 0 : Mathf.Abs(look);
            int n = Mathf.Max(1, hairs.Length);
            string hair = hairs.Length == 0 ? "" : hairs[look % n];
            if (shortHair) hair = ShortHairs[look % ShortHairs.Length];
            int face = faces.Length == 0 ? 0 : look / n % faces.Length;
            return (hair, face);
        }
    }
}
