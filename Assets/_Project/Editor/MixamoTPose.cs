using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Pone en pose T el avatar de cada FBX de Mixamo de <c>Assets/animations</c>.
    /// <para>
    /// Por qué (2026-11-30): los FBX "Without Skin" no traen pose T; su pose de reposo es más o menos el primer fotograma
    /// del clip. Unity hacía el avatar con esa pose y el retargeting le restaba esa postura a todo el clip: medido con
    /// <see cref="RetargetDiagnostics"/>, las rodillas salían 25–40° más estiradas que en Mixamo (al andar se doblaban hacia
    /// atrás, corriendo parecía una estocada) y el pie giraba hasta 160°. Distinto en cada clip, porque cada uno empieza
    /// en una postura.
    /// </para>
    /// Aquí se coloca el esqueleto del FBX en pose T (pelvis de frente, columna y cuello rectos hacia arriba, brazos en
    /// cruz, piernas rectas hacia abajo, pies planos hacia delante), se escribe esa pose en el <c>humanDescription</c>
    /// del importador y se reimporta. Se marca en <c>userData</c> para no repetirlo.
    /// </summary>
    public static class MixamoTPose
    {
        const string Mark = "tpose-v1";

        [MenuItem("GTAChiraq/Animaciones: forzar pose T de Mixamo")]
        public static void FixAllMenu() => Debug.Log($"[MixamoTPose] {FixAll(force: true)} FBX corregidos.");

        /// <summary>Corrige los FBX que aún no lo están (o todos con <paramref name="force"/>). Devuelve cuántos.</summary>
        public static int FixAll(bool force = false)
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { AnimationImport.Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
                if (AssetImporter.GetAtPath(path) is not ModelImporter mi) continue;
                if (!force && mi.userData == Mark) continue;
                if (Fix(path, mi)) n++;
            }
            return n;
        }

        static bool Fix(string path, ModelImporter importer)
        {
            var desc = importer.humanDescription;
            if (desc.human == null || desc.human.Length == 0)
            {
                Debug.LogWarning("[MixamoTPose] Sin mapa humanoide: " + path);
                return false;
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = Object.Instantiate(model);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var all = go.GetComponentsInChildren<Transform>(true);
                var byName = new Dictionary<string, Transform>();
                foreach (var t in all) byName.TryAdd(t.name, t);
                // Arranca desde la pose de reposo que trae el FBX (la del skeleton actual), no desde lo que haya quedado.
                foreach (var sb in desc.skeleton)
                    if (byName.TryGetValue(sb.name, out var t) && t != go.transform)
                    {
                        t.localPosition = sb.position;
                        t.localRotation = sb.rotation;
                    }
                var human = desc.human.ToDictionary(h => h.humanName, h => h.boneName);
                Transform H(string name) => human.TryGetValue(name, out var b) && byName.TryGetValue(b, out var t) ? t : null;

                Pose(H, go.transform);

                var skeleton = desc.skeleton.ToArray();
                for (int i = 0; i < skeleton.Length; i++)
                    if (byName.TryGetValue(skeleton[i].name, out var t) && t != go.transform)
                        skeleton[i].rotation = t.localRotation;
                desc.skeleton = skeleton;
                importer.humanDescription = desc;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.userData = Mark;
                importer.SaveAndReimport();
                return true;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>Coloca el esqueleto en pose T (el personaje mira a +Z, su izquierda es −X).</summary>
        static void Pose(System.Func<string, Transform> H, Transform root)
        {
            // Pelvis: de frente (la línea entre caderas a lo largo de X) y derecha.
            var hips = H("Hips");
            var lu = H("LeftUpperLeg");
            var ru = H("RightUpperLeg");
            if (hips && lu && ru)
            {
                var across = ru.position - lu.position;
                hips.rotation = Quaternion.FromToRotation(across, Vector3.right) * hips.rotation;
                // Que la columna salga hacia arriba sin inclinar la pelvis de lado: solo se corrige el cabeceo.
                var spine0 = H("Spine");
                if (spine0)
                {
                    var up = spine0.position - hips.position;
                    var upYZ = new Vector3(0f, up.y, up.z);
                    if (upYZ.sqrMagnitude > 1e-6f) hips.rotation = Quaternion.FromToRotation(upYZ, Vector3.up) * hips.rotation;
                }
            }

            // Columna y cuello rectos hacia arriba.
            Chain(H, Vector3.up, "Spine", "Chest", "UpperChest", "Neck", "Head");

            foreach (var (side, dir) in new[] { ("Left", Vector3.left), ("Right", Vector3.right) })
            {
                // Hombro (clavícula) y brazo en cruz.
                Chain(H, dir, side + "Shoulder", side + "UpperArm", side + "LowerArm", side + "Hand");
                var hand = H(side + "Hand");
                var middle = H(side + "MiddleProximal");
                if (hand && middle) Aim(hand, middle.position, dir);

                // Pierna recta hacia abajo.
                Chain(H, Vector3.down, side + "UpperLeg", side + "LowerLeg", side + "Foot");
                // Pie plano hacia delante: la punta delante del tobillo, algo más baja.
                var foot = H(side + "Foot");
                var toes = H(side + "Toes");
                if (foot && toes)
                {
                    var d = toes.position - foot.position;
                    var target = new Vector3(0f, -0.45f, 1f).normalized * d.magnitude;
                    foot.rotation = Quaternion.FromToRotation(d, target) * foot.rotation;
                }
            }
        }

        /// <summary>Cada hueso de la cadena apunta al siguiente en la dirección <paramref name="dir"/>.</summary>
        static void Chain(System.Func<string, Transform> H, Vector3 dir, params string[] names)
        {
            var bones = names.Select(H).Where(t => t).ToArray();
            for (int i = 0; i < bones.Length - 1; i++) Aim(bones[i], bones[i + 1].position, dir);
        }

        static void Aim(Transform bone, Vector3 childPos, Vector3 dir)
        {
            var d = childPos - bone.position;
            if (d.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(d, dir) * bone.rotation;
        }
    }
}
