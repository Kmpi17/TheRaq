using System.Collections.Generic;

namespace GTAChiraq
{
    /// <summary>
    /// Ruta más corta por las calles (la del mapa hasta la marca del jugador). Lógica pura (solo Vector2 de Unity), para testearla en
    /// EditMode. Los tramos se recorren en los dos sentidos: la ruta es para orientarse, a pie o en coche.
    /// </summary>
    public static class RouteMath
    {
        /// <summary>Un tramo de calle entre dos nodos, con su largo en metros.</summary>
        public readonly struct Edge
        {
            public readonly int From, To;
            public readonly float Length;
            public Edge(int from, int to, float length) { From = from; To = to; Length = length; }
        }

        /// <summary>
        /// Si el primer nodo de la ruta queda atrás: el jugador está más cerca del segundo que el primero del segundo
        /// (ya va por el tramo entre los dos), así que la ruta empieza en el segundo.
        /// </summary>
        public static bool SkipFirst(UnityEngine.Vector2 player, UnityEngine.Vector2 first, UnityEngine.Vector2 second) =>
            UnityEngine.Vector2.Distance(player, second) < UnityEngine.Vector2.Distance(first, second);

        /// <summary>
        /// Los nodos de la ruta más corta de <paramref name="start"/> a <paramref name="goal"/> (los dos incluidos), o null si
        /// no hay camino. Dijkstra con búsqueda lineal del siguiente: la red tiene pocos cientos de nodos y la ruta solo se
        /// recalcula cuando cambia el nodo de salida o el de llegada.
        /// </summary>
        public static List<int> ShortestPath(int nodeCount, IReadOnlyList<Edge> edges, int start, int goal)
        {
            if (start < 0 || goal < 0 || start >= nodeCount || goal >= nodeCount) return null;
            var neighbours = new List<(int node, float length)>[nodeCount];
            for (int i = 0; i < nodeCount; i++) neighbours[i] = new List<(int, float)>();
            foreach (var e in edges)
            {
                neighbours[e.From].Add((e.To, e.Length));
                neighbours[e.To].Add((e.From, e.Length));
            }
            var dist = new float[nodeCount];
            var previous = new int[nodeCount];
            var done = new bool[nodeCount];
            for (int i = 0; i < nodeCount; i++) { dist[i] = float.PositiveInfinity; previous[i] = -1; }
            dist[start] = 0f;
            while (true)
            {
                int current = -1;
                for (int i = 0; i < nodeCount; i++)
                    if (!done[i] && !float.IsPositiveInfinity(dist[i]) && (current < 0 || dist[i] < dist[current])) current = i;
                if (current < 0) return null;
                if (current == goal) break;
                done[current] = true;
                foreach (var (next, length) in neighbours[current])
                    if (dist[current] + length < dist[next])
                    {
                        dist[next] = dist[current] + length;
                        previous[next] = current;
                    }
            }
            var path = new List<int>();
            for (int n = goal; n >= 0; n = previous[n]) path.Add(n);
            path.Reverse();
            return path;
        }
    }
}
