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
            ("Hips", "Cuerpo"), ("Spine", "Columna"), ("Head", "Craneo"),
            ("LeftUpperArm", "HombroIzq"), ("LeftLowerArm", "CodoIzq"), ("LeftHand", "ManoIzq"),
            ("RightUpperArm", "HombroDer"), ("RightLowerArm", "CodoDer"), ("RightHand", "ManoDer"),
            ("LeftUpperLeg", "CaderaIzq"), ("LeftLowerLeg", "RodillaIzq"), ("LeftFoot", "TobilloIzq"),
            ("RightUpperLeg", "CaderaDer"), ("RightLowerLeg", "RodillaDer"), ("RightFoot", "TobilloDer"),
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

        /// <summary>Esqueleto suelto con las articulaciones de BuildPlayerBody (mismos nombres y medidas), en reposo.</summary>
        static GameObject BuildSkeleton(out Transform[] bones)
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
                J("Tobillo" + s, knee, new Vector3(0f, -0.4f, 0f));
            }
            var spine = J("Columna", pelvis, new Vector3(0f, 0.05f, 0f));
            J("Craneo", spine, new Vector3(0f, 0.61f, 0f));
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "Izq" : "Der";
                var shoulder = J("Hombro" + s, spine, new Vector3(side * 0.235f, 0.45f, 0f));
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
                var leftAnkleZ = new float[stored];
                var ankleLocal = new Vector3[stored];
                for (int f = 0; f < stored; f++)
                {
                    double time = loop ? clip.length * f / frames : clip.length * f / (stored - 1);
                    playable.SetTime(time);
                    playable.SetTime(time); // dos veces: así no queda delta del fotograma anterior
                    graph.Evaluate(0f);
                    for (int b = 0; b < JointClip.BoneCount; b++) result.rotations[f * JointClip.BoneCount + b] = bones[b].localRotation;
                    result.pelvis[f] = bones[(int)Bone.Pelvis].localPosition;
                    ankleLocal[f] = root.InverseTransformPoint(bones[(int)Bone.AnkleL].position) - result.pelvis[f];
                }

                if (loop)
                {
                    // Avance por ciclo: la velocidad media del clip (movimiento de la raíz) por su duración, en la escala
                    // del cuerpo de piezas.
                    var motion = clip.averageSpeed * clip.length * HumanScale(animator);
                    motion.y = 0f;
                    // Si el clip no trae avance (Mixamo "In Place"), se estima con los pies: en el apoyo, el pie se queda
                    // quieto en el suelo y el cuerpo pasa por encima; la zancada doble es dos veces lo que recorre el pie.
                    if (motion.magnitude < 0.2f) motion = EstimateStride(ankleLocal);
                    result.cycleMotion = motion;
                    var dir = motion.sqrMagnitude > 1e-4f ? motion.normalized : Vector3.forward;
                    for (int f = 0; f < stored; f++) leftAnkleZ[f] = Vector3.Dot(ankleLocal[f], dir);
                    int best = 0;
                    for (int f = 1; f < stored; f++) if (leftAnkleZ[f] > leftAnkleZ[best]) best = f;
                    result.phaseOffset = motion.sqrMagnitude > 1e-4f ? (float)best / stored : 0f;
                    // La pelvis, sin deriva en el plano: solo se queda el balanceo alrededor de su sitio.
                    var mean = Vector3.zero;
                    foreach (var p in result.pelvis) mean += p;
                    mean /= stored;
                    for (int f = 0; f < stored; f++) result.pelvis[f] -= new Vector3(mean.x, 0f, mean.z);
                }
            }
            finally
            {
                graph.Destroy();
            }
            return result;
        }

        static float HumanScale(Animator animator)
        {
            float s = animator.humanScale;
            return s > 0.01f ? s : 1f;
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
