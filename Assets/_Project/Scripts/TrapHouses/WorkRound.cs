using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Recorrido de trabajo de un puesto de piso trap, junto a su <see cref="NpcSpot"/>: las paradas por las que pasa quien
    /// lo ocupa (filas de plantas, estanterías) antes de volver al puesto. En cada una mira hacia donde mira la parada.
    /// Lo anda <c>NpcBrain.TrapHouse.cs</c>.
    /// </summary>
    public sealed class WorkRound : MonoBehaviour
    {
        [SerializeField] Transform[] stops = new Transform[0];

        public IReadOnlyList<Transform> Stops => stops;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(params Transform[] stops) => this.stops = stops;
    }
}
