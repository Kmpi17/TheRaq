using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Mide, cada fotograma después del animador, cuánto se mueve en horizontal cada tobillo del jugador mientras pisa (a
    /// menos de 3 cm de lo más bajo que ha estado). Lo máximo de un apoyo es el resbalón. Lo usan el grabador
    /// (<c>AnimationCapturePlayTests.RecordTurns</c>) y <see cref="TurnInPlacePlayTests"/>.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class FootSlideProbe : MonoBehaviour
    {
        const float ContactHeight = 0.03f;
        Transform left, right, ballLeft, ballRight;
        readonly List<Vector3> l = new(), r = new(), bl = new(), br = new(); // tobillos y bolas del pie (BodyHelpers)

        public static FootSlideProbe Attach(GameObject player)
        {
            var p = player.AddComponent<FootSlideProbe>();
            foreach (var t in player.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "TobilloIzq") p.left = t;
                else if (t.name == "TobilloDer") p.right = t;
                else if (t.name == "PuntaIzq") p.ballLeft = t;
                else if (t.name == "PuntaDer") p.ballRight = t;
            }
            return p;
        }

        public float Left => Slide(l);
        public float Right => Slide(r);
        public int Frames => l.Count;

        void LateUpdate()
        {
            if (!left || !right) return;
            l.Add(left.position);
            r.Add(right.position);
            if (!ballLeft || !ballRight) return;
            bl.Add(ballLeft.position);
            br.Add(ballRight.position);
        }

        static float Slide(List<Vector3> track)
        {
            if (track.Count == 0) return 0f;
            float floor = float.MaxValue;
            foreach (var p in track) floor = Mathf.Min(floor, p.y);
            float worst = 0f;
            Vector3? start = null;
            foreach (var p in track)
            {
                if (p.y < floor + ContactHeight)
                {
                    start ??= p;
                    var d = p - start.Value;
                    worst = Mathf.Max(worst, new Vector2(d.x, d.z).magnitude);
                }
                else start = null;
            }
            return worst;
        }

        public void Log(string action) => Debug.Log($"[Grabador] resbalón {action}: izq {Left:0.000} m, der {Right:0.000} m; bola del pie: izq {Slide(bl):0.000} m, der {Slide(br):0.000} m ({Frames} fotogramas)");
    }
}
