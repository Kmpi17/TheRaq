using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Las articulaciones del cuerpo de piezas (<c>BuildPlayerBody</c>) en el orden en que las guarda un
    /// <see cref="JointClip"/>. Izq/Der van seguidas (desde las clavículas: Izq primero, Der después) para poder espejar cambiando el índice.
    /// </summary>
    public enum Bone
    {
        Pelvis, Spine, Chest, Neck, Head,
        ClavicleL, ClavicleR,
        ShoulderL, ShoulderR, ElbowL, ElbowR, HandL, HandR,
        HipL, HipR, KneeL, KneeR, AnkleL, AnkleR,
    }

    /// <summary>
    /// Un clip de animación de Mixamo (FBX de <c>Assets/animations</c>) ya pasado al cuerpo de piezas: la rotación
    /// local de cada articulación (<see cref="Bone"/>) y la posición de la pelvis, fotograma a fotograma. Lo hornea en el
    /// editor <c>AnimationBaker</c> (retargeting humanoide de Unity sobre un esqueleto con los mismos nombres y
    /// medidas) y lo usan <see cref="PlayerAnimator"/> y <see cref="NpcAnimator"/> sin Animator: así la animación
    /// procedural (apuntar, cobertura, escalar, IK) sigue mandando encima.
    /// </summary>
    public sealed class JointClip : ScriptableObject
    {
        public const int BoneCount = 19;

        public static readonly string[] BoneNames =
        {
            "Cuerpo", "Columna", "Pecho", "Cuello", "Craneo",
            "ClaviculaIzq", "ClaviculaDer",
            "HombroIzq", "HombroDer", "CodoIzq", "CodoDer", "ManoIzq", "ManoDer",
            "CaderaIzq", "CaderaDer", "RodillaIzq", "RodillaDer", "TobilloIzq", "TobilloDer",
        };

        [Tooltip("Duración en segundos.")]
        public float length = 1f;
        public int frames;
        public bool loop;
        [Tooltip("Lo que avanza el cuerpo en un ciclo, en el espacio del modelo (x derecha, z delante). Cero si no se mueve.")]
        public Vector3 cycleMotion;
        [Tooltip("Fase (0–1, de un ciclo) en la que el pie izquierdo está más adelantado en la dirección de la marcha (apoyo del talón).")]
        public float phaseOffset;
        [Tooltip("Ciclos de paso que trae el clip (Mixamo \"Jogging\" trae 3). cycleMotion y phaseOffset son de un ciclo.")]
        public int cycles = 1;

        /// <summary>
        /// Instante normalizado del clip para la fase <paramref name="phase01"/> de la vuelta <paramref name="lap"/> (los
        /// clips con varios ciclos los recorren todos, uno por vuelta, sin saltos al pasar de uno a otro).
        /// </summary>
        public float LoopTime(float phase01, int lap = 0) => Mathf.Repeat((lap + phase01 + phaseOffset) / Mathf.Max(1, cycles), 1f);
        [Tooltip("Rotaciones locales: frames × BoneCount.")]
        public Quaternion[] rotations = new Quaternion[0];
        [Tooltip("Posición local de la pelvis (Cuerpo) en cada fotograma.")]
        public Vector3[] pelvis = new Vector3[0];

        /// <summary>Posición de la pelvis en el instante normalizado <paramref name="t01"/> (sin bucle: se queda en los extremos).</summary>
        public Vector3 PelvisAt(float t01)
        {
            if (!Valid) return Vector3.zero;
            float f = Mathf.Clamp01(t01) * (frames - 1);
            int a = Mathf.FloorToInt(f);
            int b = Mathf.Min(a + 1, frames - 1);
            return Vector3.Lerp(pelvis[a], pelvis[b], f - a);
        }

        /// <summary>Metros por ciclo (zancada doble). Cero si es un clip sin desplazamiento.</summary>
        public float Stride => new Vector2(cycleMotion.x, cycleMotion.z).magnitude;

        public bool Valid => frames > 0 && rotations != null && rotations.Length >= frames * BoneCount && pelvis != null && pelvis.Length >= frames;

        /// <summary>
        /// Pose en el instante normalizado <paramref name="t01"/> (0–1; en los clips en bucle da la vuelta, en los otros se
        /// queda en el último fotograma). Con <paramref name="mirror"/>, la pose espejada (izquierda por derecha), para
        /// usar un clip de ir a un lado también para el otro.
        /// </summary>
        public void Sample(float t01, Quaternion[] outRot, out Vector3 outPelvis, bool mirror = false)
        {
            outPelvis = Vector3.zero;
            if (!Valid)
            {
                for (int b = 0; b < BoneCount; b++) outRot[b] = Quaternion.identity;
                return;
            }
            float f = loop ? Mathf.Repeat(t01, 1f) * frames : Mathf.Clamp01(t01) * (frames - 1);
            int a = Mathf.FloorToInt(f);
            float w = f - a;
            int b2 = loop ? (a + 1) % frames : Mathf.Min(a + 1, frames - 1);
            a = loop ? a % frames : Mathf.Min(a, frames - 1);
            for (int i = 0; i < BoneCount; i++)
            {
                int src = mirror ? MirrorBone(i) : i;
                var q = Quaternion.Slerp(rotations[a * BoneCount + src], rotations[b2 * BoneCount + src], w);
                outRot[i] = mirror ? MirrorRotation(q) : q;
            }
            outPelvis = Vector3.Lerp(pelvis[a], pelvis[b2], w);
            if (mirror) outPelvis.x = -outPelvis.x;
        }

        /// <summary>El hueso del otro lado (los centrales se quedan).</summary>
        public static int MirrorBone(int i) => i < (int)Bone.ClavicleL ? i : ((i - (int)Bone.ClavicleL) ^ 1) + (int)Bone.ClavicleL;

        /// <summary>Rotación reflejada en el plano YZ (el plano medio del cuerpo).</summary>
        public static Quaternion MirrorRotation(Quaternion q) => new(q.x, -q.y, -q.z, q.w);
    }

    /// <summary>
    /// Los clips horneados (<c>Resources/Animaciones</c>), por nombre del FBX ("Walking", "Pistol Run"…). Si falta uno,
    /// <see cref="Get"/> da null y el animador sigue con la animación procedural.
    /// </summary>
    public static class JointClips
    {
        static Dictionary<string, JointClip> byName;

        public static JointClip Get(string name)
        {
            if (byName == null)
            {
                byName = new Dictionary<string, JointClip>();
                foreach (var c in Resources.LoadAll<JointClip>("Animaciones"))
                    if (c && c.Valid) byName[c.name] = c;
            }
            return byName.TryGetValue(name, out var clip) ? clip : null;
        }

        /// <summary>El primero que exista de la lista (para clips opcionales con varios nombres posibles en Mixamo).</summary>
        public static JointClip First(params string[] names)
        {
            foreach (var n in names)
            {
                var c = Get(n);
                if (c) return c;
            }
            return null;
        }

        /// <summary>Vuelve a leer la carpeta (tras hornear en el editor).</summary>
        public static void Reload() => byName = null;
    }

    /// <summary>
    /// Una pose completa (rotación de cada <see cref="Bone"/> y posición de la pelvis) y las mezclas entre poses que
    /// usan los animadores. Lógica pura.
    /// </summary>
    public sealed class JointPose
    {
        public readonly Quaternion[] Rot = new Quaternion[JointClip.BoneCount];
        public Vector3 Pelvis;

        public JointPose()
        {
            for (int i = 0; i < Rot.Length; i++) Rot[i] = Quaternion.identity;
        }

        public void Sample(JointClip clip, float t01, bool mirror = false) => clip.Sample(t01, Rot, out Pelvis, mirror);

        public void CopyFrom(JointPose other)
        {
            System.Array.Copy(other.Rot, Rot, Rot.Length);
            Pelvis = other.Pelvis;
        }

        /// <summary>Copia solo el tronco, la cabeza y los brazos de <paramref name="other"/> (las piernas y la pelvis se quedan).</summary>
        public void CopyUpperFrom(JointPose other)
        {
            for (int i = (int)Bone.Spine; i <= (int)Bone.HandR; i++) Rot[i] = other.Rot[i];
        }

        /// <summary>Esta pose va hacia <paramref name="other"/> en <paramref name="w"/> (0 se queda, 1 la copia).</summary>
        public void BlendTowards(JointPose other, float w)
        {
            if (w <= 0f) return;
            if (w >= 1f)
            {
                CopyFrom(other);
                return;
            }
            for (int i = 0; i < Rot.Length; i++) Rot[i] = Quaternion.Slerp(Rot[i], other.Rot[i], w);
            Pelvis = Vector3.Lerp(Pelvis, other.Pelvis, w);
        }
    }

    /// <summary>
    /// Los golpes de los clips de boxeo de Mixamo ("Boxing", "Boxing (1)"…, 2026-11-28): cada clip es una combinación de
    /// ~2 s; aquí se buscan los instantes en que un brazo se estira (el codo baja mucho de la guardia,
    /// <see cref="FindStrikes"/>) y cada puñetazo del juego usa uno de esos golpes, alrededor del impacto
    /// (<see cref="Sample"/>). Lo usan <see cref="PlayerAnimator"/> y <see cref="NpcAnimator"/> en el tronco y los brazos.
    /// </summary>
    public static class BoxingStrikes
    {
        /// <summary>Cuánto del clip (s) se usa por golpe y en qué parte de ese tramo está el impacto.</summary>
        public const float WindowSeconds = 0.5f, HitAt = 0.45f;
        /// <summary>Un golpe: el codo baja al menos esto (grados) de su guardia y queda por debajo de <see cref="MaxBend"/>.</summary>
        public const float MinDrop = 35f, MaxBend = 95f;

        public readonly struct Strike
        {
            public readonly JointClip Clip;
            public readonly float Peak; // segundos
            public readonly int Side;   // 0 izquierda, 1 derecha
            public Strike(JointClip clip, float peak, int side) { Clip = clip; Peak = peak; Side = side; }
        }

        static List<Strike> all;

        public static IReadOnlyList<Strike> All
        {
            get
            {
                if (all != null) return all;
                all = new List<Strike>();
                foreach (var n in new[] { "Boxing", "Boxing (1)", "Boxing (2)", "Boxing (3)" })
                {
                    var c = JointClips.Get(n);
                    if (c) all.AddRange(FindStrikes(c));
                }
                return all;
            }
        }

        public static void Reload() => all = null;

        /// <summary>Flexión del codo (grados) en un fotograma: el ángulo de su rotación local (0 = estirado).</summary>
        public static float ElbowBend(JointClip clip, int frame, int side)
            => Quaternion.Angle(Quaternion.identity, clip.rotations[frame * JointClip.BoneCount + (int)Bone.ElbowL + side]);

        /// <summary>Los golpes de un clip: mínimos de la flexión del codo muy por debajo de su mediana (la guardia).</summary>
        public static List<Strike> FindStrikes(JointClip clip)
        {
            var list = new List<Strike>();
            if (!clip || !clip.Valid || clip.frames < 5) return list;
            float dtFrame = clip.length / Mathf.Max(1, clip.frames - 1);
            int gap = Mathf.Max(3, Mathf.RoundToInt(0.25f / Mathf.Max(1e-3f, dtFrame)));
            for (int side = 0; side < 2; side++)
            {
                var bend = new float[clip.frames];
                for (int f = 0; f < clip.frames; f++) bend[f] = ElbowBend(clip, f, side);
                var sorted = (float[])bend.Clone();
                System.Array.Sort(sorted);
                float guard = sorted[sorted.Length / 2];
                int last = -1000;
                for (int f = 1; f < clip.frames - 1; f++)
                {
                    if (bend[f] > bend[f - 1] || bend[f] > bend[f + 1]) continue; // mínimo local
                    if (bend[f] > MaxBend || guard - bend[f] < MinDrop) continue;
                    if (f - last < gap) continue;
                    last = f;
                    list.Add(new Strike(clip, f * dtFrame, side));
                }
            }
            return list;
        }

        /// <summary>
        /// Pose del golpe número <paramref name="pick"/> con la mano <paramref name="side"/> (0 izq, 1 der) en
        /// <paramref name="progress"/> (0–1 del puñetazo; el impacto en <see cref="HitAt"/>). Si no hay golpes de esa mano,
        /// usa uno de la otra espejado. False si no hay clips de boxeo.
        /// </summary>
        public static bool Sample(JointPose pose, int side, int pick, float progress)
        {
            var strikes = All;
            if (strikes.Count == 0) return false;
            int same = 0;
            foreach (var s in strikes) if (s.Side == side) same++;
            bool mirror = same == 0;
            int want = mirror ? 1 - side : side, count = mirror ? strikes.Count : same, k = Mathf.Abs(pick) % count, seen = 0;
            Strike chosen = strikes[0];
            foreach (var s in strikes)
            {
                if (s.Side != want) continue;
                if (seen++ == k)
                {
                    chosen = s;
                    break;
                }
            }
            float t = chosen.Peak + (Mathf.Clamp01(progress) - HitAt) * WindowSeconds;
            pose.Sample(chosen.Clip, Mathf.Clamp01(t / Mathf.Max(0.01f, chosen.Clip.length)), mirror);
            return true;
        }
    }
}
