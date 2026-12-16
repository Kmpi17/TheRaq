using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Nieve apilada (petición del usuario, 2026-12-16: "que no sea un cuadrado"): montones y cordones de nieve vieja
    /// con malla propia, irregular y algo facetada, y una textura que va de la nieve sucia y la grava de abajo a la
    /// costra más limpia de arriba. Sustituye a las cajas y a las medias esferas de antes.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Variantes de montón redondo; cada uno usa una según su posición.</summary>
        const int SnowDomeVariants = 6;
        /// <summary>A partir de esta proporción largo/ancho, el montón es un cordón (nieve apartada por la quitanieves).</summary>
        const float SnowRidgeAspect = 2.2f;
        /// <summary>Los montones más bajos no dan sombra (rendimiento y para que no manchen la acera).</summary>
        const float SnowShadowMinHeight = 0.45f;
        /// <summary>Por debajo de este alto, el cordón es aguanieve de la calzada: la misma textura, más oscura.</summary>
        const float SnowSlushMaxHeight = 0.15f;
        /// <summary>Metros de cordón por repetición de la textura.</summary>
        const float SnowRidgeTile = 1.6f;

        static Material snowPileMat, slushMat;
        static readonly Dictionary<string, Mesh> snowMeshes = new();

        static void PrepareSnowPiles()
        {
            snowPileMat = TexturedMat("MontonNieve", ProceduralTextures.SnowPile("MontonNieve", 77));
            snowPileMat.SetFloat("_Smoothness", 0.25f);
            slushMat = TexturedMat("AguanieveCalzada", snowPileMat.GetTexture("_BaseMap") as Texture2D, new Color(0.6f, 0.6f, 0.62f));
            slushMat.SetFloat("_Smoothness", 0.45f); // mojada
            snowMeshes.Clear(); // las mallas del build anterior se fueron con su escena
        }

        /// <summary>
        /// Montón de nieve sobre el suelo, sin colisión. <paramref name="size"/>: ancho (X), alto visible (Y) y fondo (Z)
        /// antes de girar <paramref name="yaw"/>. Si es alargado sale un cordón con bultos a lo largo; si no, un montón
        /// redondo, y los grandes llevan algún pedazo suelto al pie.
        /// </summary>
        static void SnowMound(Transform parent, Vector3 ground, Vector3 size, float yaw)
        {
            int variant = SnowVariant(ground);
            float longSide = Mathf.Max(size.x, size.z), shortSide = Mathf.Min(size.x, size.z);
            if (longSide / shortSide >= SnowRidgeAspect)
            {
                SnowRidge(parent, ground, longSide, shortSide, size.y, yaw + (size.z > size.x ? 90f : 0f));
                return;
            }

            var go = SnowObject("MontonNieve", parent, ground, yaw, SnowDomeMesh(variant), size.y);
            go.transform.localScale = size;

            // Pedazos de nieve dura al pie de los montones grandes (los que deja la pala o la quitanieves).
            if (size.y < SnowShadowMinHeight) return;
            float side = variant % 2 == 0 ? 1f : -1f;
            var chunk = SnowObject("PedazoNieve", go.transform.parent, ground, yaw + 37f * variant, SnowDomeMesh((variant + 3) % SnowDomeVariants), size.y * 0.35f);
            chunk.transform.localPosition = ground + Quaternion.Euler(0f, yaw, 0f) * new Vector3(side * size.x * 0.52f, 0f, size.z * 0.18f);
            chunk.transform.localScale = new Vector3(size.x * 0.3f, size.y * 0.35f, size.z * 0.28f);
        }

        /// <summary>
        /// Cordón de nieve a lo largo de su X local, de <paramref name="length"/> × <paramref name="width"/> y
        /// <paramref name="height"/> de alto: bultos a lo largo, puntas que bajan hasta el suelo y la base hundida.
        /// </summary>
        static void SnowRidge(Transform parent, Vector3 ground, float length, float width, float height, float yaw)
        {
            // Medidas redondeadas para que los cordones parecidos compartan malla.
            length = Mathf.Max(0.5f, Mathf.Round(length * 2f) / 2f);
            width = Mathf.Max(0.2f, Mathf.Round(width * 10f) / 10f);
            height = Mathf.Max(0.03f, Mathf.Round(height * 40f) / 40f);
            int variant = SnowVariant(ground) % 3;
            string key = $"cordon_{length:0.0}_{width:0.0}_{height:0.000}_{variant}";
            if (!snowMeshes.TryGetValue(key, out var mesh))
                snowMeshes[key] = mesh = SnowRidgeMesh(key, length, width, height, variant);
            var go = SnowObject("CordonNieve", parent, ground, yaw, mesh, height);
            if (height < SnowSlushMaxHeight) go.GetComponent<MeshRenderer>().sharedMaterial = slushMat;
        }

        static GameObject SnowObject(string name, Transform parent, Vector3 ground, float yaw, Mesh mesh, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = ground;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = snowPileMat;
            renderer.shadowCastingMode = height >= SnowShadowMinHeight ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static int SnowVariant(Vector3 ground) => Mathf.Abs(Mathf.FloorToInt(ground.x * 7.3f) * 31 + Mathf.FloorToInt(ground.z * 3.1f) * 17) % SnowDomeVariants;

        /// <summary>
        /// Montón redondo de 1 × 1 de planta y 1 de alto (se escala a su tamaño): anillos de 12 lados con bultos que
        /// suben por los costados, la cima algo ladeada y la base 6 cm bajo el suelo para que no se vea el borde.
        /// </summary>
        static Mesh SnowDomeMesh(int variant)
        {
            string key = $"monton_{variant}";
            if (snowMeshes.TryGetValue(key, out var cached)) return cached;

            var rng = new System.Random(500 + variant);
            const int sides = 12;
            float[] heights = { -0.06f, 0.14f, 0.4f, 0.64f, 0.85f, 1f };
            float[] radii = { 0.5f, 0.485f, 0.42f, 0.32f, 0.19f, 0.05f };
            float leanX = Range(rng, -0.09f, 0.09f), leanZ = Range(rng, -0.09f, 0.09f);
            float p1 = Range(rng, 0f, 6.3f), p2 = Range(rng, 0f, 6.3f);
            int lobes = 2 + rng.Next(2);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var jitter = new float[heights.Length, sides];
            for (int i = 0; i < heights.Length; i++)
                for (int k = 0; k < sides; k++) jitter[i, k] = Range(rng, -1f, 1f);

            for (int i = 0; i < heights.Length; i++)
            {
                float h = heights[i], up = Mathf.Clamp01(h);
                for (int k = 0; k <= sides; k++)
                {
                    int kk = k % sides; // la costura repite el primer vértice con la misma forma
                    float a = 2f * Mathf.PI * kk / sides;
                    // Bultos que recorren el costado de arriba abajo, más un temblor por vértice; en la base, poco.
                    float lump = 0.13f * Mathf.Sin(a * lobes + p1) + 0.07f * Mathf.Sin(a * (lobes + 2) + p2);
                    float r = radii[i] * (1f + lump * (0.4f + up) + 0.07f * jitter[i, kk]);
                    float y = i == 0 ? h : h + 0.05f * jitter[i, (kk + 5) % sides] * up;
                    verts.Add(new Vector3(Mathf.Sin(a) * r + leanX * up, y, Mathf.Cos(a) * r + leanZ * up));
                    uvs.Add(new Vector2(2f * k / sides, SnowV(up)));
                }
            }

            var tris = new List<int>();
            int stride = sides + 1;
            for (int i = 0; i < heights.Length - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * stride + k, b = a + 1, c = a + stride, d = c + 1;
                    tris.AddRange(new[] { a, c, d, a, d, b });
                }
            // Cima: un vértice en el centro del último anillo.
            int top = verts.Count, last = (heights.Length - 1) * stride;
            verts.Add(new Vector3(leanX, 1.02f, leanZ));
            uvs.Add(new Vector2(0.5f, SnowV(1f)));
            for (int k = 0; k < sides; k++) tris.AddRange(new[] { last + k, top, last + k + 1 });

            var mesh = SnowMesh(key, verts, uvs, tris, stride, heights.Length);
            snowMeshes[key] = mesh;
            return mesh;
        }

        /// <summary>Malla del cordón: secciones cada ~45 cm con 7 puntos de perfil; las de las puntas bajan a cero.</summary>
        static Mesh SnowRidgeMesh(string name, float length, float width, float height, int variant)
        {
            var rng = new System.Random(900 + variant);
            float[] across = { -1f, -0.72f, -0.38f, 0f, 0.36f, 0.7f, 1f };
            float[] profile = { -0.1f, 0.32f, 0.8f, 1f, 0.82f, 0.34f, -0.1f };
            int sections = Mathf.Max(4, Mathf.CeilToInt(length / 0.45f));
            float taper = Mathf.Min(0.7f, length * 0.3f);
            float f1 = Range(rng, 1.6f, 2.6f), f2 = Range(rng, 3.8f, 5.5f), p1 = Range(rng, 0f, 6.3f), p2 = Range(rng, 0f, 6.3f);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (int i = 0; i <= sections; i++)
            {
                float x = -length / 2f + length * i / sections;
                float end = Mathf.Min(x + length / 2f, length / 2f - x);
                float envelope = Mathf.SmoothStep(0f, 1f, end / taper);
                float lump = 1f + 0.18f * Mathf.Sin(x * f1 + p1) + 0.1f * Mathf.Sin(x * f2 + p2);
                float spread = 0.55f + 0.45f * envelope;
                for (int j = 0; j < across.Length; j++)
                {
                    bool rim = j == 0 || j == across.Length - 1;
                    float wobble = rim ? 0f : Range(rng, -0.08f, 0.08f);
                    float y = rim ? profile[j] * height : profile[j] * height * Mathf.Sqrt(envelope) * (lump + wobble);
                    float z = across[j] * width / 2f * spread * (1f + Range(rng, -0.08f, 0.08f));
                    verts.Add(new Vector3(x + (rim ? 0f : Range(rng, -0.06f, 0.06f)), y, z));
                    uvs.Add(new Vector2(x / SnowRidgeTile, SnowV(y / height)));
                }
            }

            var tris = new List<int>();
            int stride = across.Length;
            for (int i = 0; i < sections; i++)
                for (int j = 0; j < stride - 1; j++)
                {
                    int a = i * stride + j, b = a + 1, c = a + stride, d = c + 1;
                    tris.AddRange(new[] { a, b, d, a, d, c });
                }
            return SnowMesh(name, verts, uvs, tris, 0, 0);
        }

        /// <summary>V de la textura según la altura relativa (0 = pie sucio, 1 = cima), lejos del borde para que no sangre.</summary>
        static float SnowV(float up) => 0.03f + 0.94f * Mathf.Clamp01(up);

        /// <summary>Monta la malla con normales suaves; si hay costura (anillos de <paramref name="stride"/>), la cierra.</summary>
        static Mesh SnowMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris, int stride, int rings)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            if (stride > 0)
            {
                var normals = mesh.normals;
                for (int i = 0; i < rings; i++)
                {
                    int first = i * stride, seam = first + stride - 1;
                    normals[first] = normals[seam] = (normals[first] + normals[seam]).normalized;
                }
                mesh.normals = normals;
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
