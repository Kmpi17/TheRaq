using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Pasa los clips de Mixamo (<c>Assets/animations</c>, importados como humanoides por <see cref="AnimationImport"/>)
    /// al cuerpo de piezas del personaje y los guarda como <see cref="JointClip"/> en
    /// <c>Assets/_Project/Resources/Animaciones</c>. Monta un esqueleto suelto con los nombres y medidas de
    /// <c>BuildPlayerBody</c>, le hace un avatar humanoide (en pose T: los hombros giran 90° hacia fuera), reproduce cada
    /// clip con un PlayableGraph y apunta, fotograma a fotograma, la rotación local de cada articulación y la posición de
    /// la pelvis. Los clips en bucle se alinean por fase (0 = el pie izquierdo más adelantado) y guardan cuánto avanza el
    /// cuerpo por ciclo, para que el juego sincronice el paso con la velocidad y los pies no patinen.
    /// Menú: GTAChiraq &gt; Hornear animaciones. También lo llama el generador de la escena.
    /// </summary>
    public static class AnimationBaker
    {
        public const string OutFolder = "Assets/_Project/Resources/Animaciones";
        const float SampleRate = 30f;

        // Mapa humanoide de Unity → nuestras articulaciones.
        static readonly (string human, string bone)[] HumanMap =
        {
            ("Hips", "Cuerpo"), ("Spine", "Columna"), ("Chest", "Pecho"), ("Neck", "Cuello"), ("Head", "Craneo"),
            ("LeftShoulder", "ClaviculaIzq"), ("RightShoulder", "ClaviculaDer"),
            ("LeftUpperArm", "HombroIzq"), ("LeftLowerArm", "CodoIzq"), ("LeftHand", "ManoIzq"),
            ("RightUpperArm", "HombroDer"), ("RightLowerArm", "CodoDer"), ("RightHand", "ManoDer"),
            ("LeftUpperLeg", "CaderaIzq"), ("LeftLowerLeg", "RodillaIzq"), ("LeftFoot", "TobilloIzq"),
            ("RightUpperLeg", "CaderaDer"), ("RightLowerLeg", "RodillaDer"), ("RightFoot", "TobilloDer"),
            // Puntas de los pies: solo existen en el esqueleto de horneado (no se guardan), para que Unity sepa hacia dónde
            // mira el pie al hacer el avatar.
            ("LeftToes", "PuntaIzq"), ("RightToes", "PuntaDer"),
        };

        [MenuItem("GTAChiraq/Hornear animaciones")]
        public static void BakeMenu()
        {
            int n = BakeAll();
            EditorUtility.DisplayDialog("Animaciones", $"Horneados {n} clips en {OutFolder}.", "Vale");
        }

        /// <summary>Para batchmode: -executeMethod GTAChiraq.Editor.AnimationBaker.BakeBatch</summary>
        public static void BakeBatch()
        {
            int n = BakeAll();
            Debug.Log($"[AnimationBaker] {n} clips horneados.");
        }

        /// <summary>Hornea todos los FBX de la carpeta. Devuelve cuántos clips ha guardado.</summary>
        public static int BakeAll()
        {
            if (!AssetDatabase.IsValidFolder(AnimationImport.Folder)) return 0;
            MixamoTPose.FixAll(); // los FBX de Mixamo sin pose T estropean el retargeting
            EnsureFolder(OutFolder);
            var root = BuildSkeleton(out var bones);
            int count = 0;
            try
            {
                var avatar = BuildAvatar(root);
                if (!avatar || !avatar.isValid || !avatar.isHuman)
                {
                    Debug.LogError("[AnimationBaker] El avatar del cuerpo de piezas no es humanoide válido.");
                    return 0;
                }
                var animator = root.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.applyRootMotion = false;

                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { AnimationImport.Folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
                    // Importado antes de que existiera AnimationImport (genérico): se reimporta como humanoide.
                    if (AssetImporter.GetAtPath(path) is ModelImporter mi && mi.animationType != ModelImporterAnimationType.Human)
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                    if (!clip)
                    {
                        Debug.LogWarning("[AnimationBaker] Sin clip: " + path);
                        continue;
                    }
                    if (!clip.isHumanMotion)
                    {
                        Debug.LogWarning("[AnimationBaker] No es humanoide (¿reimportar?): " + path);
                        continue;
                    }
                    string name = Path.GetFileNameWithoutExtension(path);
                    var baked = Bake(clip, animator, root.transform, bones, AnimationImport.IsLoop(name));
                    baked.name = name;
                    SaveClip(baked, name);
                    count++;
                    Debug.Log($"[AnimationBaker] {name}: {baked.frames} fotogramas, {baked.length:0.00} s, bucle {baked.loop}, ciclo {baked.cycleMotion}, fase {baked.phaseOffset:0.00}, pelvis {baked.pelvis[0]}");
                }
                // Los hechos en Blender van después: con el mismo nombre que un FBX, gana el de Blender.
                foreach (var (name, baked) in BlenderClipImport.ImportFolder(root.transform, bones))
                {
                    SaveClip(baked, name);
                    count++;
                    Debug.Log($"[AnimationBaker] {name} (Blender): {baked.frames} fotogramas, {baked.length:0.00} s, bucle {baked.loop}, ciclo {baked.cycleMotion}, fase {baked.phaseOffset:0.00}");
                }
                AssetDatabase.SaveAssets();
                JointClips.Reload();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            return count;
        }

        // ---------- Esqueleto y avatar ----------

        /// <summary>El esqueleto de horneado con su Animator y avatar (para <see cref="RetargetDiagnostics"/>). Hay que destruirlo.</summary>
        public static Animator BuildDiagnosticRig()
        {
            var root = BuildSkeleton(out _);
            var animator = root.AddComponent<Animator>();
            animator.avatar = BuildAvatar(root);
            animator.applyRootMotion = false;
            return animator;
        }

        /// <summary>Esqueleto suelto con las articulaciones de BuildPlayerBody (mismos nombres y medidas), en reposo.</summary>
        internal static GameObject BuildSkeleton(out Transform[] bones)
        {
            var root = new GameObject("Modelo") { hideFlags = HideFlags.HideAndDontSave };
            Transform J(string name, Transform parent, Vector3 pos)
            {
                var t = new GameObject(name).transform;
                t.gameObject.hideFlags = HideFlags.HideAndDontSave;
                t.SetParent(parent, false);
                t.localPosition = pos;
                return t;
            }
            var pelvis = J("Cuerpo", root.transform, new Vector3(0f, 0.92f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "Izq" : "Der";
                var hip = J("Cadera" + s, pelvis, new Vector3(side * 0.1f, -0.02f, 0f));
                var knee = J("Rodilla" + s, hip, new Vector3(0f, -0.44f, 0f));
                var ankle = J("Tobillo" + s, knee, new Vector3(0f, -0.4f, 0f));
                J("Punta" + s, ankle, new Vector3(0f, -0.05f, 0.14f));
            }
            var spine = J("Columna", pelvis, SkeletonLayout.Spine);
            var chest = J("Pecho", spine, SkeletonLayout.Chest);
            var neck = J("Cuello", chest, SkeletonLayout.Neck);
            J("Craneo", neck, SkeletonLayout.Head);
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "Izq" : "Der";
                var clavicle = J("Clavicula" + s, chest, SkeletonLayout.Clavicle(side));
                var shoulder = J("Hombro" + s, clavicle, SkeletonLayout.Shoulder(side));
                var elbow = J("Codo" + s, shoulder, new Vector3(0f, -0.3f, 0f));
                J("Mano" + s, elbow, new Vector3(0f, -0.3f, 0f));
            }
            bones = new Transform[JointClip.BoneCount];
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < bones.Length; i++) bones[i] = all.First(t => t.name == JointClip.BoneNames[i]);
            return root;
        }

        static Avatar BuildAvatar(GameObject root)
        {
            var human = HumanMap.Select(m => new HumanBone { humanName = m.human, boneName = m.bone, limit = new HumanLimit { useDefaultValues = true } }).ToArray();
            var skeleton = new List<SkeletonBone>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                // Pose T: los brazos (que cuelgan hacia −Y) giran hacia fuera.
                var rot = t.localRotation;
                if (t.name == "HombroIzq") rot = Quaternion.Euler(0f, 0f, -90f);
                else if (t.name == "HombroDer") rot = Quaternion.Euler(0f, 0f, 90f);
                skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = rot, scale = t.localScale });
            }
            var desc = new HumanDescription
            {
                human = human,
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(root, desc);
            avatar.name = "AvatarCuerpoPiezas";
            avatar.hideFlags = HideFlags.HideAndDontSave;
            return avatar;
        }

        // ---------- Horneado ----------

        static JointClip Bake(AnimationClip clip, Animator animator, Transform root, Transform[] bones, bool loop)
        {
            int frames = Mathf.Max(2, Mathf.RoundToInt(clip.length * SampleRate));
            // En bucle, el último fotograma es el primero: no se repite.
            int stored = loop ? frames : frames + 1;
            var result = ScriptableObject.CreateInstance<JointClip>();
            result.length = clip.length;
            result.frames = stored;
            result.loop = loop;
            result.rotations = new Quaternion[stored * JointClip.BoneCount];
            result.pelvis = new Vector3[stored];

            var graph = PlayableGraph.Create("Horneado");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Salida", animator);
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false);
            playable.SetApplyPlayableIK(false);
            output.SetSourcePlayable(playable);
            graph.Play();
            try
            {
                var ankleLocal = new Vector3[stored];
                var feet = new Vector3[stored * 2]; // tobillos izquierdo y derecho en el espacio de la raíz (con la pelvis)
                for (int f = 0; f < stored; f++)
                {
                    double time = loop ? clip.length * f / frames : clip.length * f / (stored - 1);
                    playable.SetTime(time);
                    playable.SetTime(time); // dos veces: así no queda delta del fotograma anterior
                    graph.Evaluate(0f);
                    for (int b = 0; b < JointClip.BoneCount; b++) result.rotations[f * JointClip.BoneCount + b] = bones[b].localRotation;
                    result.pelvis[f] = bones[(int)Bone.Pelvis].localPosition;
                    ankleLocal[f] = root.InverseTransformPoint(bones[(int)Bone.AnkleL].position) - result.pelvis[f];
                    feet[f * 2] = root.InverseTransformPoint(bones[(int)Bone.AnkleL].position);
                    feet[f * 2 + 1] = root.InverseTransformPoint(bones[(int)Bone.AnkleR].position);
                }

                if (loop)
                {
                    // Avance de todo el clip: la velocidad media (movimiento de la raíz) por su duración, en la escala
                    // del cuerpo de piezas.
                    var motion = clip.averageSpeed * clip.length * HumanScale(animator);
                    FinishLoop(result, motion, ankleLocal, feet);
                }
            }
            finally
            {
                graph.Destroy();
            }
            return result;
        }

        /// <summary>
        /// Datos de ciclo de un clip en bucle ya muestreado: ciclos de paso, avance por ciclo, fase del pie izquierdo y la
        /// pelvis sin deriva. <paramref name="clipMotion"/> es lo que avanza la raíz en todo el clip (cero si es "In Place");
        /// <paramref name="ankleLocal"/> es el tobillo izquierdo respecto a la pelvis y <paramref name="feet"/> los dos
        /// tobillos (izquierdo, derecho) en el espacio de la raíz, por fotograma.
        /// </summary>
        internal static void FinishLoop(JointClip result, Vector3 clipMotion, Vector3[] ankleLocal, Vector3[] feet)
        {
            int stored = result.frames;
            var motion = clipMotion;
            motion.y = 0f;
            // Cuántos ciclos de paso trae el clip (Mixamo "Jogging" trae 3, "Swagger Walk" 2): todo se guarda por ciclo.
            int cycles = CountCycles(ankleLocal);
            result.cycles = cycles;
            // El avance por ciclo: el de la raíz; si no hay (Mixamo "In Place"), lo que va hacia atrás el pie que pisa el
            // suelo (comprobado: coinciden en los clips que traen las dos cosas); si no, el recorrido del pie.
            if (motion.magnitude >= 0.2f) motion /= cycles;
            else
            {
                motion = StanceStride(feet, stored, cycles);
                if (motion.magnitude < 0.2f) motion = EstimateStride(ankleLocal) / cycles;
            }
            result.cycleMotion = motion;
            var dir = motion.sqrMagnitude > 1e-4f ? motion.normalized : Vector3.forward;
            var leftAnkleZ = new float[stored];
            for (int f = 0; f < stored; f++) leftAnkleZ[f] = Vector3.Dot(ankleLocal[f], dir);
            // La fase (en un ciclo) en que el pie izquierdo va más adelantado: se busca en el primer ciclo.
            int perCycle = Mathf.Max(1, Mathf.RoundToInt((float)stored / cycles));
            int best = 0;
            for (int f = 1; f < perCycle; f++) if (leftAnkleZ[f] > leftAnkleZ[best]) best = f;
            result.phaseOffset = motion.sqrMagnitude > 1e-4f ? (float)best / perCycle : 0f;
            // La pelvis, sin deriva en el plano: solo se queda el balanceo alrededor de su sitio.
            var mean = Vector3.zero;
            foreach (var p in result.pelvis) mean += p;
            mean /= stored;
            for (int f = 0; f < stored; f++) result.pelvis[f] -= new Vector3(mean.x, 0f, mean.z);
        }

        /// <summary>
        /// Pone el esqueleto de horneado en cada fotograma del clip y devuelve el tobillo izquierdo respecto a la pelvis y
        /// los dos tobillos en el espacio de la raíz (lo que pide <see cref="FinishLoop"/>).
        /// </summary>
        internal static void SampleFeet(JointClip clip, Transform root, Transform[] bones, out Vector3[] ankleLocal, out Vector3[] feet)
        {
            ankleLocal = new Vector3[clip.frames];
            feet = new Vector3[clip.frames * 2];
            for (int f = 0; f < clip.frames; f++)
            {
                for (int b = 0; b < JointClip.BoneCount; b++) bones[b].localRotation = clip.rotations[f * JointClip.BoneCount + b];
                bones[(int)Bone.Pelvis].localPosition = clip.pelvis[f];
                ankleLocal[f] = root.InverseTransformPoint(bones[(int)Bone.AnkleL].position) - clip.pelvis[f];
                feet[f * 2] = root.InverseTransformPoint(bones[(int)Bone.AnkleL].position);
                feet[f * 2 + 1] = root.InverseTransformPoint(bones[(int)Bone.AnkleR].position);
            }
        }

        static float HumanScale(Animator animator)
        {
            float s = animator.humanScale;
            return s > 0.01f ? s : 1f;
        }

        /// <summary>
        /// Ciclos de paso que hay en el clip: el mayor número de vueltas con el que el pie izquierdo se repite (correlación
        /// alta desplazándolo un ciclo). Lo normal es 1.
        /// </summary>
        public static int CountCycles(Vector3[] ankle)
        {
            int n = ankle.Length;
            var z = new float[n];
            float mean = 0f;
            for (int i = 0; i < n; i++) mean += z[i] = ankle[i].z;
            mean /= n;
            for (int i = 0; i < n; i++) z[i] -= mean;
            int best = 1;
            for (int c = 2; c <= 6 && n / c >= 10; c++)
            {
                int lag = Mathf.RoundToInt((float)n / c);
                float num = 0f, den = 0f;
                for (int i = 0; i < n; i++)
                {
                    num += z[i] * z[(i + lag) % n];
                    den += z[i] * z[i];
                }
                if (den > 1e-6f && num / den > 0.85f) best = c;
            }
            return best;
        }

        /// <summary>
        /// Avance por ciclo de un clip "In Place": el pie que pisa va hacia atrás a la velocidad del cuerpo. Mediana de su
        /// velocidad en los fotogramas en que está en el suelo (a menos de 4 cm de lo más bajo), por los fotogramas de un ciclo.
        /// </summary>
        public static Vector3 StanceStride(Vector3[] feet, int frames, int cycles)
        {
            var vx = new System.Collections.Generic.List<float>();
            var vz = new System.Collections.Generic.List<float>();
            float floor = float.MaxValue;
            for (int i = 0; i < frames * 2; i++) floor = Mathf.Min(floor, feet[i].y);
            for (int f = 0; f < frames; f++)
            {
                int g = (f + 1) % frames;
                for (int s = 0; s < 2; s++)
                {
                    if (feet[f * 2 + s].y > floor + 0.04f || feet[g * 2 + s].y > floor + 0.04f) continue;
                    var d = feet[g * 2 + s] - feet[f * 2 + s];
                    vx.Add(-d.x);
                    vz.Add(-d.z);
                }
            }
            if (vx.Count < 2) return Vector3.zero;
            vx.Sort();
            vz.Sort();
            float perFrame = (float)frames / Mathf.Max(1, cycles);
            return new Vector3(vx[vx.Count / 2] * perFrame, 0f, vz[vz.Count / 2] * perFrame);
        }

        static Vector3 EstimateStride(Vector3[] ankle)
        {
            // La dirección en la que más se mueve el pie respecto a la pelvis, y su recorrido.
            var mean = Vector3.zero;
            foreach (var a in ankle) mean += new Vector3(a.x, 0f, a.z);
            mean /= ankle.Length;
            float xx = 0f, zz = 0f, xz = 0f;
            foreach (var a in ankle)
            {
                float x = a.x - mean.x, z = a.z - mean.z;
                xx += x * x;
                zz += z * z;
                xz += x * z;
            }
            float angle = 0.5f * Mathf.Atan2(2f * xz, xx - zz);
            var axis = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float min = float.MaxValue, max = float.MinValue;
            foreach (var a in ankle)
            {
                float d = Vector3.Dot(a, axis);
                min = Mathf.Min(min, d);
                max = Mathf.Max(max, d);
            }
            // El pie va hacia atrás cuando apoya (el cuerpo avanza): el avance es contrario a su movimiento en el apoyo.
            // No se sabe el sentido solo con el recorrido: se toma hacia delante (+z) o hacia la derecha (+x).
            if (Vector3.Dot(axis, Vector3.forward) < -0.1f || (Mathf.Abs(axis.z) < 0.1f && axis.x < 0f)) axis = -axis;
            return axis * (2f * (max - min) * 0.9f);
        }

        static void SaveClip(JointClip clip, string name)
        {
            string path = $"{OutFolder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<JointClip>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(clip, existing);
                existing.name = name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(clip);
            }
            else AssetDatabase.CreateAsset(clip, path);
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
