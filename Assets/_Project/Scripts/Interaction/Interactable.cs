using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Algo con lo que el jugador hace algo pulsando F a pie (ascensor, armario, caja fuerte). <see cref="PlayerInteractor"/>
    /// elige el más cercano dentro de su <see cref="Radius"/>, enseña su <see cref="Prompt"/> en el HUD y llama a
    /// <see cref="Interact"/>. Mientras hay uno a mano, F no sube al coche.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] protected float radius = 1.4f;

        /// <summary>Todos los activos, para buscar el más cercano sin recorrer la escena.</summary>
        public static readonly List<Interactable> All = new();

        public float Radius => radius;

        /// <summary>
        /// Alcance mínimo de lo que está fijo en el mundo (puertas, mostradores, ascensores, sitios que registrar): con los
        /// radios justos de antes costaba encontrar dónde pulsar F (petición del usuario, 2026-12-01).
        /// </summary>
        public const float MinReach = 2.2f;

        /// <summary>Distancia a la que se ofrece. Lo que va pegado a un NPC (atraco, asesinato por la espalda) usa su radio justo.</summary>
        public virtual float UseReach => Mathf.Max(radius, MinReach);
        /// <summary>Texto del aviso, por ejemplo "F: abrir el armario".</summary>
        public abstract string Prompt { get; }
        public abstract void Interact(PlayerInteractor player);
        /// <summary>Si ahora se puede usar (el asesinato por la espalda solo agachado y detrás). Si no, no se ofrece.</summary>
        public virtual bool Available => true;

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        /// <summary>
        /// El mejor a mano desde <paramref name="from"/>: dentro de su <see cref="UseReach"/> (en horizontal y a menos de 2 m de
        /// altura), el más cercano, y si se pasa <paramref name="forward"/>, mejor el que tienes delante que el de detrás.
        /// </summary>
        public static Interactable FindNearest(Vector3 from, IEnumerable<Interactable> candidates, Vector3 forward = default)
        {
            forward.y = 0f;
            bool facing = forward.sqrMagnitude > 0.01f;
            if (facing) forward.Normalize();
            Interactable best = null;
            float bestSqr = float.MaxValue;
            foreach (var c in candidates)
            {
                if (!c) continue;
                var d = c.transform.position - from;
                if (Mathf.Abs(d.y) > 2f) continue;
                d.y = 0f;
                float sqr = d.sqrMagnitude, reach = c.UseReach;
                if (sqr > reach * reach || !c.Available) continue;
                // Lo de detrás cuenta como si estuviera el doble de lejos.
                float score = facing && sqr > 0.01f ? sqr * Mathf.Lerp(4f, 1f, (Vector3.Dot(d.normalized, forward) + 1f) / 2f) : sqr;
                if (score < bestSqr)
                {
                    bestSqr = score;
                    best = c;
                }
            }
            return best;
        }
    }
}
