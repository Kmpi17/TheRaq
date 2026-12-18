using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GTAChiraq.Editor
{
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Lo que escribe blender/armas/armas.py (espacio del arma de <see cref="WeaponModels"/>).</summary>
        const string WeaponModelsDir = "Assets/_Project/Models/Armas";

        [Serializable]
        class WeaponModelsData
        {
            public WeaponMeshData[] weapons;
            /// <summary>Las piezas (silenciador, láser, mira, culata, cargador largo) y la cinta (2026-12-06).</summary>
            public WeaponMeshData[] parts;
        }

        [Serializable]
        class WeaponMeshData
        {
            public string id;
            public string[] textures;
            public float[] vertices, normals, uv;
            public int[] triangles, submeshStarts;
        }

        /// <summary>
        /// Armas hechas en Blender (2026-11-29, petición del usuario: «mejoraria los modelos de las armas»): un
        /// <c>Modelo_&lt;id&gt;</c> apagado por arma dentro de <paramref name="gun"/> (el objeto <c>Pistola</c>), con su
        /// malla y sus texturas pintadas. <see cref="WeaponModels.Show"/> enciende la del arma que se lleva y, si están,
        /// ya no usa las piezas de primitivas. Los NPC las heredan al clonar el modelo del jugador.
        /// </summary>
        static void BuildBlenderWeapons(Transform gun)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(WeaponModelsDir + "/armas.json");
            if (!json)
            {
                Debug.LogWarning($"No está {WeaponModelsDir}/armas.json: las armas salen de primitivas.");
                return;
            }
            var data = JsonUtility.FromJson<WeaponModelsData>(json.text);
            foreach (var w in data.weapons) AddWeaponMesh(gun, w, WeaponModels.GroupPrefix);
            // Las piezas: apagadas; WeaponLook las enciende y coloca en el hueco del arma que se lleva.
            if (data.parts != null)
                foreach (var p in data.parts) AddWeaponMesh(gun, p, WeaponLook.PartPrefix);
        }

        static void AddWeaponMesh(Transform gun, WeaponMeshData w, string prefix)
        {
            {
                var mesh = BlenderMesh("Arma_" + w.id, w.vertices, w.normals, w.uv, w.triangles, w.submeshStarts);
                var go = new GameObject(prefix + w.id);
                go.transform.SetParent(gun, false);
                go.layer = gun.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = w.textures.Select(WeaponMaterial).ToArray();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                go.SetActive(false);
            }
        }

        /// <summary>Malla con una submalla por material a partir de las listas que escriben los exportadores de Blender.</summary>
        static Mesh BlenderMesh(string name, float[] vertices, float[] normals, float[] uv, int[] triangles, int[] submeshStarts)
        {
            int count = vertices.Length / 3;
            var mesh = new Mesh { name = name };
            if (count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            var verts = new Vector3[count];
            var norms = new Vector3[count];
            var uvs = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                verts[i] = new Vector3(vertices[i * 3], vertices[i * 3 + 1], vertices[i * 3 + 2]);
                norms[i] = new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
                uvs[i] = new Vector2(uv[i * 2], uv[i * 2 + 1]);
            }
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.subMeshCount = submeshStarts.Length;
            for (int s = 0; s < submeshStarts.Length; s++)
            {
                int start = submeshStarts[s];
                int end = s + 1 < submeshStarts.Length ? submeshStarts[s + 1] : triangles.Length;
                mesh.SetTriangles(triangles.Skip(start).Take(end - start).ToArray(), s);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material WeaponMaterial(string texture)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{WeaponModelsDir}/{texture}.png");
            var mat = TexturedMat("PS2_" + texture, tex);
            // El metal pulido brilla un poco; lo demás, mate.
            mat.SetFloat("_Smoothness", texture is "Tex_Arma_Pavonado" or "Tex_Arma_Inox" or "Tex_Arma_Hoja" or "Tex_Arma_Vidrio" ? 0.45f : 0.08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
