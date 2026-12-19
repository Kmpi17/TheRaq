using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Carga por zonas (<see cref="WorldStreaming"/>): reparte lo que se dibuja de <c>Mundo</c> en celdas de
    /// <see cref="StreamingCell"/> m según el centro de su caja, separando lo pequeño (props, menos de
    /// <see cref="StreamingMath.SmallSize"/> m) de lo grande, y las luces (no las direccionales). Lo que es más grande
    /// que una celda y media (suelo, calzadas largas, el terraplén) no entra: siempre se dibuja. Tampoco lo que ya está
    /// apagado en la escena, ni el detalle y las luces de las tiendas, que los apaga <see cref="ShopInterior"/>. Va al final de <c>Build()</c>, cuando ya está todo.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const float StreamingCell = 40f;

        static void BuildStreaming(Transform world)
        {
            var small = new Dictionary<Vector2Int, List<Renderer>>();
            var big = new Dictionary<Vector2Int, List<Renderer>>();
            var lamps = new Dictionary<Vector2Int, List<Light>>();
            Vector2Int Key(Vector3 p) => new(Mathf.FloorToInt(p.x / StreamingCell), Mathf.FloorToInt(p.z / StreamingCell));
            List<T> Bucket<T>(Dictionary<Vector2Int, List<T>> d, Vector2Int k)
            {
                if (!d.TryGetValue(k, out var l)) d[k] = l = new List<T>();
                return l;
            }

            var shopOwned = new HashSet<Component>();
            foreach (var shop in world.GetComponentsInChildren<ShopInterior>(true))
            {
                shopOwned.UnionWith(shop.Detail);
                shopOwned.UnionWith(shop.Lamps);
            }

            int always = 0;
            foreach (var r in world.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || shopOwned.Contains(r)) continue;
                var b = r.bounds;
                float size = Mathf.Max(b.size.x, b.size.z);
                if (size > StreamingCell * 1.5f)
                {
                    always++;
                    continue;
                }
                var k = Key(b.center);
                Bucket(Mathf.Max(size, b.size.y) < StreamingMath.SmallSize ? small : big, k).Add(r);
            }
            foreach (var l in world.GetComponentsInChildren<Light>(true))
                if (l.type != LightType.Directional && !shopOwned.Contains(l)) Bucket(lamps, Key(l.transform.position)).Add(l);

            var keys = new HashSet<Vector2Int>(small.Keys);
            keys.UnionWith(big.Keys);
            keys.UnionWith(lamps.Keys);
            var cells = new List<WorldStreaming.Cell>();
            var renderers = new List<Renderer>();
            var lights = new List<Light>();
            foreach (var k in keys)
            {
                var c = new WorldStreaming.Cell
                {
                    min = new Vector2(k.x * StreamingCell, k.y * StreamingCell),
                    max = new Vector2((k.x + 1) * StreamingCell, (k.y + 1) * StreamingCell),
                };
                // Una caja puede asomar fuera de su celda: la celda se agranda con lo que tiene dentro.
                void Grow(Bounds b)
                {
                    c.min = Vector2.Min(c.min, new Vector2(b.min.x, b.min.z));
                    c.max = Vector2.Max(c.max, new Vector2(b.max.x, b.max.z));
                }
                c.smallStart = renderers.Count;
                if (small.TryGetValue(k, out var s)) foreach (var r in s) { renderers.Add(r); Grow(r.bounds); }
                c.smallCount = renderers.Count - c.smallStart;
                c.bigStart = renderers.Count;
                if (big.TryGetValue(k, out var g)) foreach (var r in g) { renderers.Add(r); Grow(r.bounds); }
                c.bigCount = renderers.Count - c.bigStart;
                c.lightStart = lights.Count;
                if (lamps.TryGetValue(k, out var ls)) lights.AddRange(ls);
                c.lightCount = lights.Count - c.lightStart;
                cells.Add(c);
            }

            var go = new GameObject("CargaPorZonas");
            var streaming = go.AddComponent<WorldStreaming>();
            streaming.Configure(StreamingCell, cells.ToArray(), renderers.ToArray(), lights.ToArray());
            EditorUtility.SetDirty(streaming);
            Debug.Log($"[GTAChiraq] Carga por zonas: {cells.Count} celdas, {renderers.Count} renderers ({always} siempre), {lights.Count} luces.");
        }
    }
}
