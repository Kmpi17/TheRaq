using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Paso con los clips de Mixamo (<see cref="JointClip"/>), común al jugador y a los NPC. Elige y mezcla según hacia
    /// dónde se mueve el cuerpo: hacia delante, "Walking" y "Running" (o "Pistol Run" con el arma levantada; "Fast Run" al
    /// esprintar si existe); hacia atrás, "Pistol Walk Backward"; de lado, "Pistol Strafe" (que va a la izquierda; a la
    /// derecha se espeja). La fase avanza con la distancia recorrida dividida por la zancada del clip, así que los pies
    /// no patinan a ninguna velocidad. Con una pierna herida (<see cref="Limp"/>) cojea: pasa deprisa por el apoyo de esa
    /// pierna, con la rodilla rígida, la pelvis cae de ese lado y el tronco se echa hacia él.
    /// Si no hay clips (no se han horneado), <see cref="Available"/> es false y el animador sigue con su ciclo procedural.
    /// </summary>
    public sealed class ClipLocomotion
    {
        readonly JointClip walk, run, sprint, back, strafe, pistolRun, limpWalk;
        readonly JointPose fwd = new(), side = new(), tmp = new();

        /// <summary>La pose de este fotograma (la lee el animador y la mezcla con la suya).</summary>
        public readonly JointPose Pose = new();
        /// <summary>Fase del ciclo (0–1): 0 es el apoyo del talón izquierdo.</summary>
        public float Phase01 { get; private set; }
        public bool Available => walk;

        public ClipLocomotion()
        {
            walk = JointClips.Get("Walking");
            run = JointClips.Get("Running");
            sprint = JointClips.First("Fast Run", "Sprint", "Sprinting");
            back = JointClips.Get("Pistol Walk Backward");
            strafe = JointClips.Get("Pistol Strafe");
            pistolRun = JointClips.Get("Pistol Run");
            limpWalk = JointClips.First("Injured Walk", "Limping", "Walking Injured", "Injured Walking");
        }

        /// <summary>
        /// Avanza la fase y calcula <see cref="Pose"/>. <paramref name="moveDir"/>: hacia dónde va respecto al cuerpo (x a la
        /// derecha, z delante, normalizado); <paramref name="jog"/> y <paramref name="sprintBlend"/> (0–1) como en
        /// <see cref="AnimationMath"/>; <paramref name="weaponUp"/>: corre con el arma levantada; <paramref name="limp"/>
        /// (0–1) y <paramref name="limpSide"/> (−1 izquierda, +1 derecha): la pierna herida.
        /// </summary>
        public void Update(Vector3 moveDir, float speed, float jog, float sprintBlend, bool weaponUp, float limp, int limpSide, float dt)
        {
            if (!Available) return;
            float z = moveDir.z, x = moveDir.x;
            float sideW = strafe ? Mathf.Abs(x) / (Mathf.Abs(x) + Mathf.Abs(z) + 1e-4f) : 0f;
            bool backward = z < 0f && back;

            // Hacia delante: andar → trotar (o correr con el arma) → esprintar.
            var runClip = weaponUp && pistolRun ? pistolRun : run;
            var walkClip = limp > 0.35f && limpWalk ? limpWalk : walk;
            float fwdStride = walkClip.Stride;
            if (runClip) fwdStride = Mathf.Lerp(fwdStride, runClip.Stride, jog);
            if (sprint && runClip == run) fwdStride = Mathf.Lerp(fwdStride, sprint.Stride, sprintBlend);
            float mainStride = backward ? back.Stride : fwdStride;
            float stride = Mathf.Max(0.3f, Mathf.Lerp(mainStride, strafe ? strafe.Stride : mainStride, sideW));

            // La fase sigue a la distancia; cojeando, el apoyo de la pierna herida pasa más deprisa (con la duración media
            // del ciclo igual, para que los pies no patinen).
            float rate = speed / stride;
            if (limp > 0.01f && limpSide != 0)
            {
                const float fast = 0.8f, slow = 0.45f;
                bool injuredStance = (limpSide < 0) == (Phase01 < 0.5f);
                float m = injuredStance ? 1f + fast * limp : 1f - slow * limp;
                float norm = 0.5f / (1f + fast * limp) + 0.5f / (1f - slow * limp);
                rate *= m * norm;
            }
            Phase01 = Mathf.Repeat(Phase01 + rate * dt, 1f);

            if (backward) fwd.Sample(back, Phase01 + back.phaseOffset);
            else
            {
                fwd.Sample(walkClip, Phase01 + walkClip.phaseOffset);
                if (runClip && jog > 0.001f)
                {
                    tmp.Sample(runClip, Phase01 + runClip.phaseOffset);
                    fwd.BlendTowards(tmp, jog);
                }
                if (sprint && runClip == run && sprintBlend > 0.001f)
                {
                    tmp.Sample(sprint, Phase01 + sprint.phaseOffset);
                    fwd.BlendTowards(tmp, sprintBlend);
                }
            }
            Pose.CopyFrom(fwd);
            if (sideW > 0.001f)
            {
                // El clip va a la izquierda (−x): a la derecha, espejado (y la fase, del otro pie: medio ciclo).
                bool mirror = x > 0f;
                side.Sample(strafe, Phase01 + strafe.phaseOffset + (mirror ? 0.5f : 0f), mirror);
                Pose.BlendTowards(side, sideW);
            }

            if (limp > 0.01f && limpSide != 0) ApplyLimp(limp, limpSide);
        }

        /// <summary>
        /// Ventanas de "Jumping Down" (salta desde un borde y cae): el fotograma en el aire (donde más deprisa baja la
        /// pelvis), el de tocar el suelo y el de estar ya recuperado (0.6 s después). En tiempo normalizado.
        /// </summary>
        public static void JumpDownWindows(JointClip clip, out float air, out float land, out float landEnd)
        {
            int n = clip.frames;
            float final = clip.pelvis[n - 1].y;
            int fastest = 0;
            float best = float.MinValue;
            for (int i = 0; i < n - 1; i++)
            {
                float fall = clip.pelvis[i].y - clip.pelvis[i + 1].y;
                if (fall > best)
                {
                    best = fall;
                    fastest = i;
                }
            }
            int touch = fastest;
            while (touch < n - 1 && clip.pelvis[touch].y > final + 0.12f) touch++;
            air = (float)fastest / (n - 1);
            land = (float)touch / (n - 1);
            landEnd = Mathf.Min(1f, land + 0.6f / Mathf.Max(0.1f, clip.length));
        }

        /// <summary>Ventana de "Jumping Up": de lo más agachado (al coger impulso) a lo más alto.</summary>
        public static void JumpUpWindow(JointClip clip, out float crouch, out float top)
        {
            int n = clip.frames, hi = 0;
            for (int i = 1; i < n; i++) if (clip.pelvis[i].y > clip.pelvis[hi].y) hi = i;
            int lo = 0;
            for (int i = 1; i < hi; i++) if (clip.pelvis[i].y < clip.pelvis[lo].y) lo = i;
            crouch = (float)lo / (n - 1);
            top = (float)hi / (n - 1);
        }

        /// <summary>Cojera encima de la pose: rodilla herida rígida, la pelvis cae y el tronco se echa hacia ese lado en su apoyo.</summary>
        void ApplyLimp(float limp, int limpSide)
        {
            int knee = limpSide < 0 ? (int)Bone.KneeL : (int)Bone.KneeR;
            Pose.Rot[knee] = Quaternion.Slerp(Pose.Rot[knee], Quaternion.identity, 0.45f * limp);
            bool injuredStance = (limpSide < 0) == (Phase01 < 0.5f);
            float stance = Mathf.Sin(Mathf.Repeat(Phase01 * 2f, 1f) * Mathf.PI); // 0 al cambiar de pie, 1 a mitad del apoyo
            float w = injuredStance ? stance * limp : 0f;
            Pose.Pelvis.y -= 0.035f * w;
            // Girar en +Z echa lo de arriba hacia −X (la izquierda).
            Pose.Rot[(int)Bone.Spine] *= Quaternion.Euler(4f * w, 0f, -limpSide * 9f * w);
            Pose.Rot[(int)Bone.Pelvis] *= Quaternion.Euler(0f, 0f, limpSide * 5f * w);
        }
    }
}
