using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Caja de interior cerrado (2026-12-01): los pisos trap y los trasteros, que están lejos del mapa y se llega con un
    /// fundido. Dentro no llueve ni nieva (<see cref="WeatherSystem"/> apaga las partículas si la cámara está en una).
    /// </summary>
    public sealed class IndoorVolume : MonoBehaviour
    {
        [SerializeField] Vector3 center, size = Vector3.one;

        static readonly List<IndoorVolume> all = new();

        public void Configure(Vector3 localCenter, Vector3 localSize)
        {
            center = localCenter;
            size = localSize;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public bool Contains(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world) - center;
            return Mathf.Abs(p.x) <= size.x / 2f && Mathf.Abs(p.y) <= size.y / 2f && Mathf.Abs(p.z) <= size.z / 2f;
        }

        /// <summary>¿Está el punto dentro de algún interior cerrado?</summary>
        public static bool Inside(Vector3 world)
        {
            foreach (var v in all)
                if (v && v.Contains(world)) return true;
            return false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
