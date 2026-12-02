using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Minimapa: foto cenital del mundo (cámara ortográfica a mediodía, sin niebla, sin gente ni el jugador) guardada en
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
            cam.cullingMask = ~((1 << 2) | (1 << NpcLayer)); // sin el jugador ni la gente
            go.transform.SetPositionAndRotation(new Vector3(MapMin.x + MapSize.x / 2f, 400f, MapMin.y + MapSize.y / 2f), Quaternion.Euler(90f, 0f, 0f));

            var weather = Object.FindAnyObjectByType<WeatherSystem>();
            if (weather) weather.Preview(12f, 0f, 0f, cam);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            var readback = new Texture2D(width, height, TextureFormat.RGBA32, false);
            cam.targetTexture = target;
            try
            {
                cam.Render(); // el primer fotograma tras abrir la escena sale quemado
                cam.Render();
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                readback.Apply();
            }
            finally
            {
                RenderSettings.fog = fog;
                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(go);
            }

            // Estilo de mapa: algo menos de color y más contraste, para que los iconos y los territorios se lean encima.
            var px = readback.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                float g = c.grayscale;
                c = Color.Lerp(new Color(g, g, g), c, 0.7f);
                c.r = Mathf.Clamp01((c.r - 0.5f) * 1.15f + 0.47f);
                c.g = Mathf.Clamp01((c.g - 0.5f) * 1.15f + 0.47f);
                c.b = Mathf.Clamp01((c.b - 0.5f) * 1.15f + 0.49f);
                c.a = 1f;
                px[i] = c;
            }
            readback.SetPixels32(px);
            readback.Apply();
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
    }
}
