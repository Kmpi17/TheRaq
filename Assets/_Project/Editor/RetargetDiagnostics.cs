using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Comprueba el retargeting de los clips de Mixamo: reproduce el mismo clip en el esqueleto original del FBX y en el
    /// esqueleto horneado (<see cref="AnimationBaker"/>) y compara, fotograma a fotograma, la flexión de rodillas y codos
    /// (en el mundo: positivo = la tibia va por detrás del muslo) y hacia dónde apunta el pie. Si el retargeting está bien,
    /// las dos columnas coinciden. Escribe <c>Logs/retarget.txt</c>.
    /// Batch: -executeMethod GTAChiraq.Editor.RetargetDiagnostics.Run
    /// </summary>
    public static class RetargetDiagnostics
    {
        static readonly string[] Clips = { "Walking", "Running", "Jogging (1)", "Sprint Forward", "Pistol Run" };

        [MenuItem("GTAChiraq/Diagnóstico de retargeting")]
        public static void Run()
        {
            if (!System.Environment.GetCommandLineArgs().Contains("-sinPoseT")) MixamoTPose.FixAll();
            var sb = new StringBuilder();
            var ours = AnimationBaker.BuildDiagnosticRig();
            try
            {
                foreach (var name in Clips)
                {
                    string path = $"{AnimationImport.Folder}/{name}.fbx";
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!clip || !model)
                    {
                        sb.AppendLine("Falta " + path);
                        continue;
                    }
                    var src = Object.Instantiate(model);
                    src.hideFlags = HideFlags.HideAndDontSave;
                    var srcAnim = src.GetComponent<Animator>() ?? src.AddComponent<Animator>();
                    srcAnim.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                    srcAnim.applyRootMotion = false;
                    sb.AppendLine($"== {name} ({clip.length:0.00} s)   fuente | nuestro");
                    sb.AppendLine("  t     rodI      rodD      codoI     pieI-yaw   pieI-pitch");
                    for (int i = 0; i <= 10; i++)
                    {
                        float t = clip.length * i / 10f;
                        var a = Sample(srcAnim, clip, t);
                        var b = Sample(ours, clip, t);
                        sb.AppendLine($"  {t:0.00}  {a.kneeL,4:0}|{b.kneeL,-4:0} {a.kneeR,4:0}|{b.kneeR,-4:0} {a.elbowL,4:0}|{b.elbowL,-4:0} {a.footYaw,5:0}|{b.footYaw,-5:0} {a.footPitch,5:0}|{b.footPitch,-5:0}");
                    }
                    Object.DestroyImmediate(src);
                }
            }
            finally
            {
                Object.DestroyImmediate(ours.gameObject);
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/retarget.txt", sb.ToString());
            Debug.Log("[RetargetDiagnostics]\n" + sb);
        }

        struct Angles { public float kneeL, kneeR, elbowL, footYaw, footPitch; }

        static Angles Sample(Animator anim, AnimationClip clip, float time)
        {
            var graph = PlayableGraph.Create("Diag");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "o", anim);
            var p = AnimationClipPlayable.Create(graph, clip);
            p.SetApplyFootIK(false);
            output.SetSourcePlayable(p);
            graph.Play();
            p.SetTime(time);
            p.SetTime(time);
            graph.Evaluate(0f);
            var root = anim.transform;
            Transform B(HumanBodyBones h) => anim.GetBoneTransform(h);
            float Flex(HumanBodyBones top, HumanBodyBones mid, HumanBodyBones end)
            {
                var a = B(mid).position - B(top).position;
                var c = B(end).position - B(mid).position;
                float ang = Vector3.Angle(a, c);
                // Signo: con la pierna, positivo si la tibia se va hacia atrás respecto al muslo (doblar bien).
                var side = Vector3.Cross(a, c);
                return Vector3.Dot(side, root.right) >= 0f ? ang : -ang;
            }
            var res = new Angles
            {
                kneeL = Flex(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                kneeR = Flex(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot),
                elbowL = Vector3.Angle(B(HumanBodyBones.LeftLowerArm).position - B(HumanBodyBones.LeftUpperArm).position,
                    B(HumanBodyBones.LeftHand).position - B(HumanBodyBones.LeftLowerArm).position),
            };
            // El pie: su "delante" en el esqueleto propio es el eje que en pose T apunta al frente del cuerpo.
            var fwd = (B(HumanBodyBones.LeftToes).position - B(HumanBodyBones.LeftFoot).position).normalized;
            var flat = Vector3.ProjectOnPlane(fwd, root.up);
            res.footYaw = Vector3.SignedAngle(root.forward, flat, root.up);
            res.footPitch = 90f - Vector3.Angle(fwd, root.up);
            graph.Destroy();
            return res;
        }

        static readonly System.Collections.Generic.Dictionary<Animator, Vector3> footFwd = new();

        /// <summary>El eje local del pie que en la pose de reposo apunta al frente (se mide una vez por esqueleto).</summary>
        static Vector3 FootForward(Animator anim)
        {
            if (footFwd.TryGetValue(anim, out var v)) return v;
            var foot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            // Pose de reposo: la del avatar (Rebind la restaura antes de que se evalúe nada).
            anim.Rebind();
            v = Quaternion.Inverse(foot.rotation) * anim.transform.forward;
            footFwd[anim] = v;
            return v;
        }
    }
}
