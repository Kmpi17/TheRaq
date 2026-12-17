using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Mapa: vista cenital del mundo dibujada por capas (MapStyle: colores planos, sombras y bordes; sin gente, coches ni el jugador) guardada en
    /// <c>Textures/Minimapa.png</c> y el componente <see cref="Minimap"/> en el jugador, más las
    /// marcas fijas de la casa y el estudio (las tiendas las pone <see cref="ShopLife"/>). Va al final de Build(), con
    /// todo construido. Diseño en <c>Editor/Docs/minimapa.md</c>.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // Lo que cubre el mapa: todo el mundo jugable con un margen (de x −300 a 300 y de z −485 a 500).
        static readonly Vector2 MapMin = new(-310f, -495f), MapSize = new(820f, 1005f); // hasta x = 510 (zona este)
        const int MapPixelsTall = 4096; // 2026-12-02: el doble, para el zoom del mapa (unos 4 px por metro)
        const string MapTexturePath = Root + "/Textures/Minimapa.png";

        static void BuildMinimap(GameObject player)
        {
            AddFixedBlips();
            var texture = BakeMapTexture();
            var minimap = player.GetComponent<Minimap>();
            if (!minimap) minimap = player.AddComponent<Minimap>();
            minimap.Configure(texture, MapMin, MapSize);
            var streets = NamedStreets();
            minimap.ConfigureStreets(streets.Select(s => s.Name).ToArray(), streets.Select(s => s.Rect).ToArray(), streets.Select(s => s.Main).ToArray());
        }

        static void AddFixedBlips()
        {
            void Blip(string objectName, MapIcon icon, string label)
            {
                var go = GameObject.Find(objectName);
                if (!go)
                {
                    Debug.LogWarning($"[GTAChiraq] Mapa: no está {objectName}");
                    return;
                }
                var b = new GameObject("Mapa_" + icon);
                b.transform.SetParent(go.transform, false);
                b.AddComponent<MapBlip>().Configure(icon, label);
            }
            Blip("Ascensor_Vestibulo", MapIcon.Home, "Casa");
            Blip("Micro_Grabacion", MapIcon.Studio, "Estudio");
        }

        static Texture2D BakeMapTexture()
        {
            int height = MapPixelsTall, width = Mathf.RoundToInt(MapPixelsTall * MapSize.x / MapSize.y);
            var go = new GameObject("CamaraMapa") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = MapSize.y / 2f;
            cam.aspect = MapSize.x / MapSize.y;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.1f);
            cam.cullingMask = ~((1 << 2) | (1 << 6) | (1 << NpcLayer)); // sin el jugador, los coches ni la gente
            go.transform.SetPositionAndRotation(new Vector3(MapMin.x + MapSize.x / 2f, 400f, MapMin.y + MapSize.y / 2f), Quaternion.Euler(90f, 0f, 0f));

            var weather = Object.FindAnyObjectByType<WeatherSystem>();
            if (weather) weather.Preview(12f, 0f, 0f, cam);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var readback = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var heightRead = new Texture2D(width, height, TextureFormat.RFloat, false);
            var flat = new FlatMapMaterials();
            try
            {
                // 1) Colores planos por capa (con antialiasing). 2) Altura de cada píxel (sin él: no se mezclan alturas).
                flat.Apply();
                RenderInto(cam, readback, RenderTextureFormat.ARGB32, 8, new Color(0.1f, 0.12f, 0.12f));
                flat.SetHeightMode();
                RenderInto(cam, heightRead, RenderTextureFormat.RFloat, 1, new Color(-20f, 0f, 0f));
            }
            finally
            {
                flat.Restore();
                RenderSettings.fog = fog;
                Object.DestroyImmediate(go);
            }

            var px = readback.GetPixels32();
            var heights = heightRead.GetRawTextureData<float>().ToArray();
            MapStyle.Shade(px, heights, width, height, MapSize.y / height);
            readback.SetPixels32(px);
            readback.Apply();
            Object.DestroyImmediate(heightRead);
            string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), MapTexturePath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, readback.EncodeToPNG());
            Object.DestroyImmediate(readback);

            AssetDatabase.ImportAsset(MapTexturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(MapTexturePath);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.sRGBTexture = true;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(MapTexturePath);
        }
        static void RenderInto(Camera cam, Texture2D into, RenderTextureFormat format, int msaa, Color clear)
        {
            var target = new RenderTexture(into.width, into.height, 24, format) { antiAliasing = msaa };
            cam.backgroundColor = clear;
            cam.targetTexture = target;
            try
            {
                cam.Render(); // el primer fotograma tras abrir la escena sale quemado
                cam.Render();
                RenderTexture.active = target;
                into.ReadPixels(new Rect(0, 0, into.width, into.height), 0, 0);
                into.Apply();
            }
            finally
            {
                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(target);
            }
        }

        /// <summary>
        /// Cambia, mientras se hace el mapa, el material de todo lo que se ve por el color plano de su capa
        /// (<see cref="MapStyle.LayerFor"/>) y apaga lo que no sale; <see cref="Restore"/> lo deja todo como estaba.
        /// </summary>
        sealed class FlatMapMaterials
        {
            readonly List<(Renderer renderer, Material[] materials, bool enabled)> saved = new();
            readonly Dictionary<MapLayer, Material> byLayer = new();

            public void Apply()
            {
                var shader = Shader.Find("Hidden/GTAChiraq/MapaPlano");
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    saved.Add((r, r.sharedMaterials, r.enabled));
                    var layer = r is MeshRenderer ? MapStyle.LayerFor(r.sharedMaterials.Select(m => m ? m.name : "").ToArray(), r.bounds.size) : MapLayer.Hidden;
                    if (layer == MapLayer.Hidden)
                    {
                        r.enabled = false;
                        continue;
                    }
                    if (!byLayer.TryGetValue(layer, out var mat))
                    {
                        mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                        mat.SetColor("_Color", MapStyle.ColorOf(layer));
                        byLayer[layer] = mat;
                    }
                    r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                }
            }

            public void SetHeightMode()
            {
                foreach (var m in byLayer.Values) m.SetFloat("_Mode", 1f);
            }

            public void Restore()
            {
                foreach (var (renderer, materials, enabled) in saved)
                {
                    if (!renderer) continue;
                    renderer.sharedMaterials = materials;
                    renderer.enabled = enabled;
                }
                foreach (var m in byLayer.Values) Object.DestroyImmediate(m);
                saved.Clear();
                byLayer.Clear();
            }
        }

        /// <summary>Rehace solo el mapa sobre la escena ya generada (para probar su estilo sin regenerar el mundo).</summary>
        [MenuItem("GTAChiraq/Rehacer solo el mapa")]
        public static void RebakeMapOnly()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            var texture = BakeMapTexture();
            var minimap = Object.FindAnyObjectByType<Minimap>();
            if (minimap) minimap.Configure(texture, MapMin, MapSize);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log("[GTAChiraq] Mapa rehecho en " + MapTexturePath);
        }
    }
}
