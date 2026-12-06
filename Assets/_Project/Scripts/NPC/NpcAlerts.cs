using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Un disparo o una agresión: dónde, quién y a quién.</summary>
    public struct NpcAlert
    {
        public Vector3 Position;
        public GameObject Source;
        public GameObject Target;
        public float Time;
        public float Radius;
        /// <summary>Es un disparo (no un golpe).</summary>
        public bool Gunshot;
        /// <summary>Disparo con silenciador: se oye poco y el detector de disparos no lo coge.</summary>
        public bool Suppressed;
    }

    /// <summary>
    /// Lo que oyen los NPC: disparos y golpes recientes. Los avisa el combate del jugador y el de los NPC; cada NPC
    /// mira los últimos para huir (civiles), defender (aliados) o responder (enemigos). Solo guarda unos segundos.
    /// </summary>
    public static class NpcAlerts
    {
        const float KeepSeconds = 3f;
        static readonly List<NpcAlert> recent = new();

        public static IReadOnlyList<NpcAlert> Recent => recent;

        /// <summary>Hasta dónde se oye un disparo, uno con silenciador (2026-12-06) y un golpe (m).</summary>
        public const float GunshotRadius = 45f, SuppressedGunshotRadius = 12f, HitRadius = 12f;

        /// <summary>Un disparo se oye a 45 m; con silenciador, a 12 m. Un golpe, a 12 m.</summary>
        public static void Gunshot(Vector3 position, GameObject source, GameObject target, bool suppressed = false) =>
            Report(position, source, target, suppressed ? SuppressedGunshotRadius : GunshotRadius, true, suppressed);

        public static void Hit(Vector3 position, GameObject source, GameObject target) => Report(position, source, target, HitRadius);

        public static void Report(Vector3 position, GameObject source, GameObject target, float radius, bool gunshot = false, bool suppressed = false)
        {
            Prune();
            recent.Add(new NpcAlert
            {
                Position = position, Source = source, Target = target, Time = UnityEngine.Time.time, Radius = radius,
                Gunshot = gunshot, Suppressed = suppressed,
            });
        }

        /// <summary>El aviso más reciente que se oye desde <paramref name="listener"/> y no tiene más de <paramref name="maxAge"/> s.</summary>
        public static bool Heard(Vector3 listener, float maxAge, GameObject ignore, out NpcAlert alert)
        {
            float now = UnityEngine.Time.time;
            for (int i = recent.Count - 1; i >= 0; i--)
            {
                var a = recent[i];
                if (now - a.Time > maxAge) break;
                if (a.Source == ignore) continue;
                if ((a.Position - listener).sqrMagnitude <= a.Radius * a.Radius)
                {
                    alert = a;
                    return true;
                }
            }
            alert = default;
            return false;
        }

        // ---------- Balas que pasan cerca y caídos (supresión y moral, 2026-11-22) ----------

        /// <summary>El recorrido de una bala (de la boca del cañón a donde dio o se perdió).</summary>
        public struct BulletPath
        {
            public Vector3 From, To;
            public GameObject Source;
            public float Time;
        }

        /// <summary>Alguien ha caído (muerto o derribado).</summary>
        public struct Casualty
        {
            public Vector3 Position;
            public GameObject Who;
            public float Time;
        }

        static readonly List<BulletPath> bullets = new();
        static readonly List<Casualty> casualties = new();

        /// <summary>Lo avisa todo disparo (del jugador y de los NPC), además de <see cref="Gunshot"/>.</summary>
        public static void Bullet(Vector3 from, Vector3 to, GameObject source)
        {
            PruneBullets();
            bullets.Add(new BulletPath { From = from, To = to, Source = source, Time = UnityEngine.Time.time });
        }

        public static void Fell(Vector3 position, GameObject who)
        {
            float now = UnityEngine.Time.time;
            casualties.RemoveAll(c => now - c.Time > KeepSeconds);
            casualties.Add(new Casualty { Position = position, Who = who, Time = now });
        }

        public static IReadOnlyList<Casualty> Casualties => casualties;

        /// <summary>
        /// Cuántas balas de otros han pasado a menos de <paramref name="radius"/> m de <paramref name="point"/> desde
        /// <paramref name="since"/> (sin contar las que le dieron: esas ya las cuenta el daño). Devuelve el último tirador.
        /// </summary>
        public static int NearMisses(Vector3 point, float since, GameObject self, float radius, out GameObject shooter)
        {
            shooter = null;
            int n = 0;
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                var b = bullets[i];
                if (b.Time < since) break;
                if (b.Source == self) continue;
                if (HitZoneMath.SegmentDistance(point, b.From, b.To) > radius) continue;
                n++;
                shooter ??= b.Source;
            }
            return n;
        }

        public static void Clear()
        {
            recent.Clear();
            bullets.Clear();
            casualties.Clear();
        }

        static void PruneBullets()
        {
            float now = UnityEngine.Time.time;
            int drop = 0;
            while (drop < bullets.Count && now - bullets[drop].Time > KeepSeconds) drop++;
            if (drop > 0) bullets.RemoveRange(0, drop);
        }

        static void Prune()
        {
            float now = UnityEngine.Time.time;
            int drop = 0;
            while (drop < recent.Count && now - recent[drop].Time > KeepSeconds) drop++;
            if (drop > 0) recent.RemoveRange(0, drop);
        }
    }
}
