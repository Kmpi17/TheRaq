using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Vuelca a texto los .raw del Profiler que graba <c>PerformancePlayTests.ProfileHotspots</c>: por cada marca del hilo
    /// principal, el tiempo propio y total medio por fotograma, las llamadas y la basura (GC) que genera. Se lanza en
    /// batchmode: <c>-executeMethod GTAChiraq.Editor.ProfileDump.Dump -perfiles &lt;carpeta&gt;</c>; escribe
    /// &lt;nombre&gt;.txt al lado de cada .raw.
    /// </summary>
    public static class ProfileDump
    {
        class Stat { public double self, total, gc, calls; }

        public static void Dump()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-perfiles");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "rendimiento", "ultima");
            foreach (var raw in Directory.GetFiles(dir, "*.raw"))
                DumpFile(raw);
        }

        static void DumpFile(string raw)
        {
            ProfilerDriver.ClearAllFrames();
            if (!ProfilerDriver.LoadProfile(raw, false))
            {
                Debug.LogError($"[ProfileDump] No se pudo cargar {raw}");
                return;
            }
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
            var stats = new Dictionary<string, Stat>();
            var children = new List<int>();
            var frameMs = new List<float>();
            // Por fotograma: su tiempo y lo que más se llevó (marcas de scripts y de instanciar), para los picos.
            var frameTop = new List<(float ms, string top)>();
            var perFrame = new Dictionary<string, float>();
            int frames = 0;
            for (int f = first + 1; f <= last; f++)
            {
                using var view = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                    HierarchyFrameDataView.columnTotalTime, false);
                if (view == null || !view.valid) continue;
                frames++;
                frameMs.Add(view.frameTimeMs);
                perFrame.Clear();
                var stack = new Stack<(int id, int depth)>();
                stack.Push((view.GetRootItemID(), 0));
                while (stack.Count > 0)
                {
                    var (id, depth) = stack.Pop();
                    if (depth > 0)
                    {
                        string name = view.GetItemName(id);
                        if (!stats.TryGetValue(name, out var s)) stats[name] = s = new Stat();
                        s.self += view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime);
                        s.total += view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);
                        s.gc += view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnGcMemory);
                        s.calls += view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnCalls);
                        if (name.Contains("[Invoke]") || name.StartsWith("Instantiate") || name.StartsWith("GC.Collect") || name.Contains("Awake"))
                        {
                            perFrame.TryGetValue(name, out var t);
                            perFrame[name] = t + view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);
                        }
                    }
                    view.GetItemChildren(id, children);
                    foreach (var c in children) stack.Push((c, depth + 1));
                }
                frameTop.Add((view.frameTimeMs, string.Join(", ", perFrame.OrderByDescending(k => k.Value).Take(4).Select(k => $"{k.Key} {k.Value:F2}"))));
            }
            int n = Mathf.Max(1, frames);
            var sb = new StringBuilder();
            sb.AppendLine($"{Path.GetFileName(raw)}: {frames} fotogramas, media {(frameMs.Count > 0 ? frameMs.Average() : 0):F1} ms");
            if (frameMs.Count > 0)
            {
                var sorted = frameMs.OrderBy(x => x).ToList();
                sb.AppendLine($"Percentil 99: {sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * 0.99f))]:F1} ms · peor: {sorted[^1]:F1} ms");
                sb.AppendLine();
                sb.AppendLine("## Los 5 peores fotogramas (ms) y lo que más tardó en ellos");
                foreach (var (ms, top) in frameTop.OrderByDescending(x => x.ms).Take(5))
                    sb.AppendLine($"  {ms,7:F1}  {top}");
            }
            sb.AppendLine();
            sb.AppendLine("## Tiempo propio (ms/fotograma)");
            foreach (var kv in stats.OrderByDescending(k => k.Value.self).Take(60))
                sb.AppendLine($"  {kv.Value.self / n,7:F3}  total {kv.Value.total / n,7:F3}  llamadas {kv.Value.calls / n,7:F1}  {kv.Key}");
            sb.AppendLine();
            sb.AppendLine("## Tiempo total (ms/fotograma), marcas de scripts y del bucle");
            foreach (var kv in stats.Where(k => k.Key.Contains("[Invoke]") || k.Key.Contains("Update") || k.Key.Contains("OnGUI") || k.Key.Contains("Coroutine"))
                         .OrderByDescending(k => k.Value.total).Take(60))
                sb.AppendLine($"  {kv.Value.total / n,7:F3}  llamadas {kv.Value.calls / n,7:F1}  {kv.Key}");
            sb.AppendLine();
            sb.AppendLine("## Basura (KB/fotograma, la marca que la genera y las de encima)");
            foreach (var kv in stats.Where(k => k.Value.gc > 0).OrderByDescending(k => k.Value.gc).Take(60))
                sb.AppendLine($"  {kv.Value.gc / n / 1024,8:F2}  {kv.Key}");
            File.WriteAllText(Path.ChangeExtension(raw, ".txt"), sb.ToString());
            Debug.Log($"[ProfileDump] {raw}: {frames} fotogramas");
        }
    }
}
