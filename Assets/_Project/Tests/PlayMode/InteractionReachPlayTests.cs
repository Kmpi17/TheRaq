using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Repaso de todo lo que se usa con F en la escena real (petición del usuario, 2026-12-01: «mira bien el área de
    /// interacción en general»). Para cada <see cref="Interactable"/> fijo (no los de los NPC ni los del jugador):
    /// <list type="bullet">
    /// <item>hay suelo libre para el jugador (cápsula de 0.3 × 1.8 m) dentro de su alcance;</item>
    /// <item>desde algún sitio así, mirándolo, el aviso que sale es el suyo y no el de otro que esté al lado;</item>
    /// <item>se apuntan las parejas cuyos alcances se pisan (no es fallo: se mira cuál gana).</item>
    /// </list>
    /// Escribe el informe en &lt;proyecto&gt;/ingame/interaccion/&lt;GTACHIRAQ_CAPTURA&gt;/informe.txt.
    /// </summary>
    [Category("Escena")]
    public class InteractionReachPlayTests
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryInteractableCanBeUsed()
        {
            SceneManager.LoadScene("Prototype");
            yield return null;
            yield return null;
            var pop = NpcPopulation.Instance;
            if (pop) pop.AutoSpawn = false;
            yield return null;
            Physics.SyncTransforms();

            var player = GameObject.FindWithTag("Player");
            var list = new List<Interactable>();
            foreach (var i in Interactable.All)
            {
                if (!i || i.GetComponentInParent<NpcBrain>() || player && i.transform.IsChildOf(player.transform)) continue;
                if (i is StealthTakedown || i is MugTarget) continue;
                list.Add(i);
            }
            Assert.Greater(list.Count, 20, "hay cosas que usar con F en la escena");

            var log = new StringBuilder();
            var bad = new List<string>();
            log.AppendLine($"Interactuables fijos: {list.Count} (MinReach {Interactable.MinReach} m)");
            log.AppendLine();
            int checkedCount = 0;
            foreach (var it in list)
            {
                string name = Describe(it);
                bool standable = false, wins = false;
                string lastBlocker = null;
                Interactable winner = null;
                float bestDist = 0f;
                var c = it.transform.position;
                float reach = it.UseReach;
                // Anillos de puntos alrededor, de cerca a lejos.
                for (float r = 0.5f; r <= reach - 0.05f && !wins; r += 0.35f)
                for (int k = 0; k < 16 && !wins; k++)
                {
                    float a = k * Mathf.PI * 2f / 16f;
                    var p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (!Floor(p, c.y, out var feet)) continue;
                    if (!Free(feet, out var blocker))
                    {
                        lastBlocker = blocker;
                        continue;
                    }
                    // El jugador está de pie y le alcanza en horizontal (y menos de 2 m de alto).
                    if (Mathf.Abs(c.y - feet.y) > 2f) continue;
                    standable = true;
                    var toward = c - feet;
                    var got = Interactable.FindNearest(feet, list, toward);
                    if (got == it)
                    {
                        wins = true;
                        bestDist = r;
                    }
                    else if (got) winner = got;
                }
                checkedCount++;
                if (!standable)
                {
                    bad.Add($"{name}: no hay suelo libre a su alcance ({reach:0.0} m; estorba {lastBlocker})");
                    log.AppendLine($"MAL  {name}: no hay suelo libre a su alcance (estorba {lastBlocker})");
                }
                else if (!wins)
                {
                    bad.Add($"{name}: siempre gana {Describe(winner)}");
                    log.AppendLine($"MAL  {name}: tapado por {Describe(winner)}");
                }
                else log.AppendLine($"bien {name}: se usa desde {bestDist:0.0} m (alcance {reach:0.0})");
            }

            // Parejas que se pisan.
            log.AppendLine();
            log.AppendLine("Alcances que se pisan (gana el más cercano y el que tienes delante):");
            for (int i = 0; i < list.Count; i++)
            for (int j = i + 1; j < list.Count; j++)
            {
                var d = list[i].transform.position - list[j].transform.position;
                if (Mathf.Abs(d.y) > 2f) continue;
                d.y = 0f;
                if (d.magnitude < Mathf.Min(list[i].UseReach, list[j].UseReach))
                    log.AppendLine($"  {Describe(list[i])}  ↔  {Describe(list[j])}  a {d.magnitude:0.0} m");
            }

            string folder = System.Environment.GetEnvironmentVariable("GTACHIRAQ_CAPTURA");
            if (string.IsNullOrEmpty(folder)) folder = "ultima";
            var dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ingame", "interaccion", folder);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "informe.txt"), log.ToString(), Encoding.UTF8);
            Debug.Log("[Interaccion]\n" + log);
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        static string Describe(Interactable i)
        {
            if (!i) return "(nada)";
            var t = i.transform;
            string path = t.name;
            if (t.parent) path = t.parent.name + "/" + path;
            var p = t.position;
            return $"{i.GetType().Name} «{path}» ({p.x:0},{p.y:0.0},{p.z:0})";
        }

        /// <summary>Suelo bajo el punto, cerca de la altura del interactuable.</summary>
        static bool Floor(Vector3 p, float y, out Vector3 feet)
        {
            feet = default;
            var hits = Physics.RaycastAll(new Vector3(p.x, y + 1.6f, p.z), Vector3.down, 4.5f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.normal.y < 0.7f || h.collider.GetComponentInParent<CharacterController>()) continue;
                if (h.collider.attachedRigidbody && h.collider.attachedRigidbody.GetComponent<VehicleController>()) continue;
                // La superficie pisable más alta por debajo del aviso (la losa de la tienda, no el terreno de debajo).
                if (h.point.y > y + 1f) continue;
                if (best == float.MaxValue || h.point.y > feet.y)
                {
                    best = 0f;
                    feet = h.point;
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>Cabe el jugador de pie (sin contarlo a él ni los disparadores).</summary>
        static bool Free(Vector3 feet, out string blocker)
        {
            blocker = null;
            const float r = 0.3f;
            var a = feet + Vector3.up * (r + 0.05f);
            var b = feet + Vector3.up * (1.8f - r);
            foreach (var col in Physics.OverlapCapsule(a, b, r, ~0, QueryTriggerInteraction.Ignore))
                if (!col.GetComponentInParent<CharacterController>())
                {
                    blocker = col.transform.parent ? col.transform.parent.name + "/" + col.name : col.name;
                    return false;
                }
            return true;
        }
    }
}
