using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Lo que escribe blender/personajes/exportar_unity.py (ejes de Unity, pesos por hueso).</summary>
        const string SkinnedBodyDir = "Assets/_Project/Models/PersonajeBase";
        /// <summary>Nombre del contenedor de la malla con piel dentro de "Modelo" (lo busca PlayerOutfit).</summary>
        public const string SkinnedBodyRoot = "CuerpoPS2";

        [Serializable]
        class SkinnedBodyData
        {
            public string[] bones;
            public SkinnedMeshData[] meshes;
        }

        [Serializable]
        class SkinnedMeshData
        {
            public string name;
            public bool hidden;
            public string[] textures;
            public bool[] tinted;
            public float[] vertices, normals, uv, boneWeight;
            public int[] triangles, submeshStarts, boneIndex;
            public BlendShapeData[] blendShapes;
            public string sockets;
        }

        /// <summary>Blend shape con sus fotogramas (los dedos de Cuerpo_Manos, blender/personajes/manos.py).</summary>
        [Serializable]
        class BlendShapeData
        {
            public string name;
            public BlendFrameData[] frames;
        }

        [Serializable]
        class BlendFrameData
        {
            public float weight;
            public float[] deltaVertices, deltaNormals;
        }

        [Serializable]
        class HandSocketsData
        {
            public HandSocketData Izq, Der;
        }

        [Serializable]
        class HandSocketData
        {
            public float[] center;
        }

        static Vector3[] ToVectors(float[] f)
        {
            var v = new Vector3[f.Length / 3];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);
            return v;
        }

        /// <summary>
        /// Personaje hecho en Blender (blender/personajes/): una SkinnedMeshRenderer por pieza (cuerpo y prendas) en el
        /// contenedor <see cref="SkinnedBodyRoot"/>, con las articulaciones de <see cref="BuildPlayerBody"/> como huesos
        /// (mismos nombres y posiciones), así que la animan PlayerAnimator y NpcAnimator sin cambios. Va apagado:
        /// PlayerOutfit lo enciende (y apaga las piezas de siempre) cuando la ropa puesta es la que tiene. Lleva
        /// <see cref="SkinnedLooks"/> (qué se tiñe, caras y peinados) y un LODGroup: de cerca las mallas enteras, de
        /// lejos las _LOD1 (las reduce exportar_unity.py) y, muy lejos, nada.
        /// </summary>
        static void BuildSkinnedBody(Transform model)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(SkinnedBodyDir + "/personaje_base.json");
            if (!json)
            {
                Debug.LogWarning($"No está {SkinnedBodyDir}/personaje_base.json: el personaje de Blender no entra en la escena.");
                return;
            }
            var data = JsonUtility.FromJson<SkinnedBodyData>(json.text);
            var helpers = AddBodyHelpers(model);
            var joints = data.bones.Select(b => FindChild(model, b)).ToArray();
            if (joints.Any(j => !j))
            {
                Debug.LogWarning("El esqueleto de Blender no coincide con BuildPlayerBody: " +
                                 string.Join(", ", data.bones.Where((b, i) => !joints[i])));
                return;
            }

            var root = new GameObject(SkinnedBodyRoot).transform;
            root.SetParent(model, false);
            helpers(root.gameObject.AddComponent<BodyHelpers>());
            var bindposes = joints.Select(j => j.worldToLocalMatrix * root.localToWorldMatrix).ToArray();
            var pelvis = joints.First(j => j.name == "Cuerpo");
            var pieces = new List<SkinnedLooks.Piece>();
            var near = new List<Renderer>();
            var far = new List<Renderer>();
            var hairs = new List<string>();
            var lodNames = new HashSet<string>(data.meshes.Select(m => m.name).Where(n => n.EndsWith("_LOD1")));

            foreach (var m in data.meshes)
            {
                int count = m.vertices.Length / 3;
                var mesh = new Mesh { name = "PS2_" + m.name };
                var verts = new Vector3[count];
                var norms = new Vector3[count];
                var uvs = new Vector2[count];
                var weights = new BoneWeight[count];
                for (int i = 0; i < count; i++)
                {
                    verts[i] = new Vector3(m.vertices[i * 3], m.vertices[i * 3 + 1], m.vertices[i * 3 + 2]);
                    norms[i] = new Vector3(m.normals[i * 3], m.normals[i * 3 + 1], m.normals[i * 3 + 2]);
                    uvs[i] = new Vector2(m.uv[i * 2], m.uv[i * 2 + 1]);
                    int k = i * 4;
                    weights[i] = new BoneWeight
                    {
                        boneIndex0 = m.boneIndex[k], weight0 = m.boneWeight[k],
                        boneIndex1 = m.boneIndex[k + 1], weight1 = m.boneWeight[k + 1],
                        boneIndex2 = m.boneIndex[k + 2], weight2 = m.boneWeight[k + 2],
                        boneIndex3 = m.boneIndex[k + 3], weight3 = m.boneWeight[k + 3],
                    };
                }
                mesh.vertices = verts;
                mesh.normals = norms;
                mesh.uv = uvs;
                mesh.subMeshCount = m.submeshStarts.Length;
                for (int s = 0; s < m.submeshStarts.Length; s++)
                {
                    int start = m.submeshStarts[s];
                    int end = s + 1 < m.submeshStarts.Length ? m.submeshStarts[s + 1] : m.triangles.Length;
                    mesh.SetTriangles(m.triangles.Skip(start).Take(end - start).ToArray(), s);
                }
                mesh.boneWeights = weights;
                mesh.bindposes = bindposes;
                if (m.blendShapes != null)
                    foreach (var shape in m.blendShapes)
                        foreach (var frame in shape.frames)
                            mesh.AddBlendShapeFrame(shape.name, frame.weight, ToVectors(frame.deltaVertices),
                                frame.deltaNormals != null && frame.deltaNormals.Length == frame.deltaVertices.Length ? ToVectors(frame.deltaNormals) : null, null);
                mesh.RecalculateBounds();

                var go = new GameObject(m.name);
                go.transform.SetParent(root, false);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh;
                smr.bones = joints;
                smr.rootBone = pelvis;
                smr.localBounds = new Bounds(new Vector3(0f, 0f, 0f), new Vector3(1.4f, 2.4f, 1.4f));
                smr.sharedMaterials = m.textures.Select(SkinnedBodyMaterial).ToArray();
                go.SetActive(!m.hidden);

                bool lod = m.name.EndsWith("_LOD1");
                if (lod) smr.quality = SkinQuality.Bone2;
                pieces.Add(new SkinnedLooks.Piece
                {
                    renderer = smr,
                    tinted = m.tinted ?? new bool[m.textures.Length],
                    face = Array.FindIndex(m.textures, t => t == "Tex_Cara"),
                });
                // De cerca, las enteras; de lejos, las _LOD1 y las pequeñas que no tienen versión ligera.
                if (lod) far.Add(smr);
                else
                {
                    near.Add(smr);
                    if (!lodNames.Contains(m.name + "_LOD1")) far.Add(smr);
                }
                if (!lod && m.name.StartsWith("Pelo_") && !m.name.EndsWith("_Cuero")) hairs.Add(m.name.Substring(5));
                else if (!lod && m.name.StartsWith("Pelo_") && m.name.EndsWith("_Cuero"))
                {
                    var id = m.name.Substring(5, m.name.Length - 5 - "_Cuero".Length);
                    if (!hairs.Contains(id)) hairs.Add(id);
                }
            }

            // Peinados: las trenzas primero (las del jugador), luego los demás y la cabeza rapada.
            hairs = hairs.Distinct().OrderBy(h => h == "Trenzas" ? 0 : 1).ThenBy(h => h).ToList();
            hairs.Add("");
            var looks = root.gameObject.AddComponent<SkinnedLooks>();
            looks.pieces = pieces.ToArray();
            looks.hairs = hairs.ToArray();
            looks.faces = new[] { "Tex_Cara", "Tex_Cara1", "Tex_Cara2", "Tex_Cara3" }
                .Select(n => AssetDatabase.LoadAssetAtPath<Texture2D>($"{SkinnedBodyDir}/{n}.png"))
                .Where(t => t).ToArray();

            // Dedos (HandPoser): los blend shapes de las manos y dónde queda el mango en el agarre.
            var handsData = data.meshes.FirstOrDefault(m => m.name == "Cuerpo_Manos");
            var handsSmr = root.Cast<Transform>().Select(t => t.GetComponent<SkinnedMeshRenderer>())
                .FirstOrDefault(r => r && r.name == "Cuerpo_Manos");
            var poser = root.gameObject.AddComponent<HandPoser>();
            Vector3 gripL = HandPoser.DefaultGripCenter, gripR = HandPoser.DefaultGripCenter;
            if (handsData != null && !string.IsNullOrEmpty(handsData.sockets))
            {
                var sockets = JsonUtility.FromJson<HandSocketsData>(handsData.sockets);
                if (sockets?.Izq?.center?.Length == 3) gripL = new Vector3(sockets.Izq.center[0], sockets.Izq.center[1], sockets.Izq.center[2]);
                if (sockets?.Der?.center?.Length == 3) gripR = new Vector3(sockets.Der.center[0], sockets.Der.center[1], sockets.Der.center[2]);
            }
            poser.Setup(handsSmr, gripL, gripR);
            if (!poser.HasFingers) Debug.LogWarning("Cuerpo_Manos no trae los blend shapes de los dedos: las manos irán quietas.");

            // Un personaje de 1,8 m ocupa el 12 % de la pantalla a unos 13 m y el 1,5 % a unos 100 m (detrás de la niebla).
            var group = root.gameObject.AddComponent<LODGroup>();
            group.localReferencePoint = new Vector3(0f, 0.93f, 0f);
            group.size = 1.9f;
            group.SetLODs(new[] { new LOD(0.12f, near.ToArray()), new LOD(0.015f, far.ToArray()) });
            root.gameObject.SetActive(false);
        }

        /// <summary>
        /// Los huesos auxiliares, que solo usa la malla de Blender: mismas posiciones que en BONES de personaje_base.py.
        /// Devuelve cómo dárselos al <see cref="BodyHelpers"/> que los mueve.
        /// </summary>
        static Action<BodyHelpers> AddBodyHelpers(Transform model)
        {
            var sides = new[] { "Izq", "Der" };
            Transform[] Both(string name) => sides.Select(s => FindChild(model, name + s)).ToArray();
            Transform Helper(string name, Transform parent, Vector3 local)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.localPosition = local;
                return t;
            }
            // Los que giran la mitad van al lado de su articulación, con el mismo padre.
            Transform[] Halves(string name, Transform[] of) =>
                of.Select((j, i) => Helper(name + sides[i], j.parent, j.localPosition)).ToArray();

            Transform[] knee = Both("Rodilla"), elbow = Both("Codo"), shoulder = Both("Hombro"), hand = Both("Mano"), foot = Both("Tobillo");
            var spine = FindChild(model, "Columna");
            var joints = knee.Concat(elbow).Concat(shoulder).Append(spine).ToArray();
            var halves = Halves("Rotula", knee).Concat(Halves("Codillo", elbow)).Concat(Halves("Hombrera", shoulder))
                .Append(Helper("Cintura", spine.parent, spine.localPosition)).ToArray();
            var forearm = sides.Select((s, i) => Helper("GiroBrazo" + s, elbow[i], hand[i].localPosition * 0.5f)).ToArray();
            var toe = sides.Select((s, i) => Helper("Punta" + s, foot[i], new Vector3(0f, -0.04f, 0.115f))).ToArray();
            return h => h.Setup(joints, halves, hand, forearm, foot, toe);
        }

        /// <summary>Material por textura. La ropa es de dos caras (bajos y mangas abiertos).</summary>
        static Material SkinnedBodyMaterial(string texture)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SkinnedBodyDir}/{texture}.png");
            // La ropa se tiñe en juego (PlayerOutfit, con un MaterialPropertyBlock que no se guarda en la escena): el
            // material lleva ya el color de la prenda de inicio, para que salga bien en el editor y en las capturas.
            string starter = texture switch
            {
                "Tex_CamisetaXL" => "camiseta_blanca",
                "Tex_VaqueroBaggy" => "vaqueros_claros",
                "Tex_Zapatilla" => "zapatillas_blancas",
                "Tex_Gorra" => "gorra_negra",
                _ => null,
            };
            var color = starter != null ? ClothingCatalog.Get(starter).Color : Color.white;
            var mat = TexturedMat("PS2_" + texture, tex, color);
            bool cloth = texture is not ("Tex_Piel" or "Tex_Cara");
            mat.SetFloat("_Smoothness", 0f);
            mat.SetFloat("_Cull", cloth ? 0f : 2f);
            mat.doubleSidedGI = cloth;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
