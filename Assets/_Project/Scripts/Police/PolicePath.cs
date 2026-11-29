using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Camino por la red de calles del tráfico (<see cref="TrafficNetwork"/>) para las patrullas: A* entre cruces por los
    /// carriles (respeta el sentido de cada carril), y devuelve los puntos de los carriles en orden.
    /// </summary>
    public static class PolicePath
    {
        sealed class Graph
        {
            public List<(int to, int lane)>[] Out;
        }

        static readonly Dictionary<TrafficNetwork, Graph> graphs = new();

        static Graph Get(TrafficNetwork net)
        {
            if (graphs.TryGetValue(net, out var g)) return g;
            g = new Graph { Out = new List<(int, int)>[net.NodeCount] };
            for (int i = 0; i < g.Out.Length; i++) g.Out[i] = new List<(int, int)>();
            var lanes = net.Lanes;
            for (int i = 0; i < lanes.Count; i++)
            {
                var d = lanes[i].Data;
                if (d.From >= 0 && d.From < g.Out.Length && d.To >= 0 && d.To < g.Out.Length) g.Out[d.From].Add((d.To, i));
            }
            graphs[net] = g;
            return g;
        }

        /// <summary>
        /// El cruce más cercano a <paramref name="p"/>; con <paramref name="forward"/>, prefiere los que quedan delante
        /// (para no dar media vuelta).
        /// </summary>
        public static int NearestNode(TrafficNetwork net, Vector3 p, Vector3 forward = default)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < net.NodeCount; i++)
            {
                var to = net.Node(i) - p;
                to.y = 0f;
                float score = to.magnitude;
                if (forward != default && to.sqrMagnitude > 1f) score -= Vector3.Dot(to.normalized, forward) * 15f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// Puntos desde <paramref name="from"/> hasta el punto de la red más cercano a <paramref name="to"/>; vacío si no
        /// hay camino. Empieza por el carril en el que va (en su sentido) y acaba a mitad del carril más cercano al
        /// objetivo, no en los cruces (los carriles rectos solo tienen los extremos y un cruce puede quedar muy lejos o detrás).
        /// </summary>
        public static List<Vector3> Find(TrafficNetwork net, Vector3 from, Vector3 forward, Vector3 to)
        {
            var result = new List<Vector3>();
            if (!net || net.NodeCount == 0) return result;
            var g = Get(net);
            var lanes = net.Lanes;
            int startLane = ClosestLane(lanes, from, forward, 15f, out int startSeg, out var startPoint);
            int goalLane = ClosestLane(lanes, to, default, float.MaxValue, out int goalSeg, out var goalPoint);
            if (goalLane < 0) return result;

            // En el mismo carril y el objetivo por delante: recto por él.
            if (startLane == goalLane && (startSeg < goalSeg || startSeg == goalSeg &&
                Vector3.Dot(goalPoint - startPoint, lanes[startLane].Points[startSeg + 1] - lanes[startLane].Points[startSeg]) >= 0f))
            {
                AddPoints(result, startPoint, lanes[startLane].Points, startSeg + 1, goalSeg, goalPoint);
                return result;
            }

            int start = startLane >= 0 ? lanes[startLane].Data.To : NearestNode(net, from, forward);
            int goal = lanes[goalLane].Data.From;
            if (start < 0 || goal < 0) return result;
            var chain = Search(net, g, start, goal);
            if (chain == null) return result;

            // Lo que queda de su carril, los carriles del camino y el principio del carril del objetivo.
            if (startLane >= 0)
            {
                var sp = lanes[startLane].Points;
                AddPoints(result, startPoint, sp, startSeg + 1, sp.Length - 2, sp[sp.Length - 1]);
            }
            var prevLane = startLane >= 0 ? lanes[startLane] : null;
            foreach (int li in chain)
            {
                var pts = lanes[li].Points;
                Turn(result, prevLane, lanes[li]);
                AddPoints(result, pts[0], pts, 1, pts.Length - 2, pts[pts.Length - 1]);
                prevLane = lanes[li];
            }
            var gp = lanes[goalLane].Points;
            Turn(result, prevLane, lanes[goalLane]);
            AddPoints(result, gp[0], gp, 1, goalSeg, goalPoint);
            return result;
        }

        /// <summary>A* entre cruces; devuelve los carriles en orden (vacío si ya está) o null si no hay camino.</summary>
        static List<int> Search(TrafficNetwork net, Graph g, int start, int goal)
        {
            var chain = new List<int>();
            if (start == goal) return chain;
            int n = net.NodeCount;
            var cost = new float[n];
            var cameFrom = new int[n];
            var viaLane = new int[n];
            var closed = new bool[n];
            for (int i = 0; i < n; i++) { cost[i] = float.MaxValue; cameFrom[i] = -1; viaLane[i] = -1; }
            cost[start] = 0f;
            var open = new List<int> { start };
            var goalPos = net.Node(goal);
            var lanes = net.Lanes;
            while (open.Count > 0)
            {
                // Lista abierta pequeña (decenas de cruces): basta buscar el mínimo a mano.
                int bi = 0;
                float bf = float.MaxValue;
                for (int i = 0; i < open.Count; i++)
                {
                    float f = cost[open[i]] + Vector3.Distance(net.Node(open[i]), goalPos);
                    if (f < bf) { bf = f; bi = i; }
                }
                int cur = open[bi];
                open.RemoveAt(bi);
                if (cur == goal) break;
                closed[cur] = true;
                foreach (var (next, lane) in g.Out[cur])
                {
                    if (closed[next]) continue;
                    float c = cost[cur] + lanes[lane].Length;
                    if (c >= cost[next]) continue;
                    cost[next] = c;
                    cameFrom[next] = cur;
                    viaLane[next] = lane;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            if (cameFrom[goal] < 0) return null;
            for (int v = goal; v != start; v = cameFrom[v]) chain.Add(viaLane[v]);
            chain.Reverse();
            return chain;
        }

        /// <summary>
        /// El carril con el punto más cercano a <paramref name="p"/> (a menos de <paramref name="maxDist"/>); con
        /// <paramref name="forward"/>, solo los que van en ese sentido. -1 si no hay.
        /// </summary>
        static int ClosestLane(IReadOnlyList<TrafficNetwork.Lane> lanes, Vector3 p, Vector3 forward, float maxDist, out int seg, out Vector3 point)
        {
            int best = -1;
            seg = 0;
            point = p;
            float bestD = maxDist;
            for (int li = 0; li < lanes.Count; li++)
            {
                var pts = lanes[li].Points;
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    var a = pts[i];
                    var ab = pts[i + 1] - a;
                    ab.y = 0f;
                    float len2 = ab.sqrMagnitude;
                    if (len2 < 0.01f) continue;
                    if (forward != default && Vector3.Dot(ab.normalized, new Vector3(forward.x, 0f, forward.z).normalized) < 0.3f) continue;
                    var ap = p - a;
                    ap.y = 0f;
                    float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / len2);
                    var q = a + (pts[i + 1] - a) * t;
                    float d = Vector2.Distance(new Vector2(q.x, q.z), new Vector2(p.x, p.z));
                    if (d < bestD)
                    {
                        bestD = d;
                        best = li;
                        seg = i;
                        point = q;
                    }
                }
            }
            return best;
        }

        /// <summary>El giro en el cruce, en curva como el tráfico (si no, corta la esquina y se come la farola).</summary>
        static void Turn(List<Vector3> result, TrafficNetwork.Lane from, TrafficNetwork.Lane to)
        {
            if (from == null || result.Count == 0) return;
            var a = from.Points[from.Points.Length - 1];
            var b = to.Points[0];
            var control = TrafficMath.TurnControl(a, from.EndDirection, b, to.StartDirection);
            for (int i = 1; i < 6; i++) result.Add(TrafficMath.Bezier(a, control, b, i / 6f));
        }

        /// <summary>Añade <paramref name="first"/>, pts[fromIndex..toIndex] y <paramref name="last"/>, con puntos cada ~6 m.</summary>
        static void AddPoints(List<Vector3> result, Vector3 first, Vector3[] pts, int fromIndex, int toIndex, Vector3 last)
        {
            var prev = first;
            Add(result, prev, prev);
            for (int i = fromIndex; i <= toIndex; i++)
            {
                Add(result, prev, pts[i]);
                prev = pts[i];
            }
            Add(result, prev, last);
        }

        static void Add(List<Vector3> result, Vector3 from, Vector3 to)
        {
            float len = Vector3.Distance(from, to);
            int steps = Mathf.FloorToInt(len / 6f);
            for (int s = 1; s < steps; s++) result.Add(Vector3.Lerp(from, to, s / (float)steps));
            if (result.Count == 0 || (result[result.Count - 1] - to).sqrMagnitude > 0.25f) result.Add(to);
        }

        /// <summary>Para los tests: olvida los grafos guardados.</summary>
        public static void ClearCache() => graphs.Clear();
    }
}
