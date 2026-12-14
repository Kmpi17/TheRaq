using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Prepara las letras y los iconos de la interfaz («Bajo las vías»): los recursos básicos de TextMeshPro, una letra
    /// SDF por cada fuente de <c>Resources/UI/Fuentes</c> con los signos del español ya metidos, y los iconos como sprites.
    /// Solo hace falta volver a lanzarlo si cambia una fuente: *GTAChiraq > Interfaz > Preparar letras*.
    /// </summary>
    public static class UiAssets
    {
        const string FontFolder = "Assets/_Project/Resources/UI/Fuentes";
        const string Extra = "ÁÉÍÓÚÜÑáéíóúüñ¿¡$×·—–«»€%°…‹›↑↓";

        [MenuItem("GTAChiraq/Interfaz/Preparar letras")]
        public static void Prepare()
        {
            if (!Resources.Load<TMP_Settings>("TMP Settings"))
            {
                // Importarlos desde aquí no sirve: es asíncrono y en batchmode no llega a tiempo.
                Debug.LogError("[UiAssets] Falta Assets/TextMesh Pro (va en el repositorio): Window > TextMeshPro > Import TMP Essential Resources");
                return;
            }
            string chars = Extra;
            for (char c = ' '; c <= '~'; c++) chars += c;
            for (char c = '\u00A1'; c <= '\u00FF'; c++) if (chars.IndexOf(c) < 0) chars += c;
            foreach (var file in Directory.GetFiles(FontFolder, "*.ttf"))
            {
                string path = file.Replace('\\', '/'), name = Path.GetFileNameWithoutExtension(path), target = $"{FontFolder}/{name} SDF.asset";
                var font = AssetDatabase.LoadAssetAtPath<Font>(path);
                AssetDatabase.DeleteAsset(target);
                var asset = TMP_FontAsset.CreateFontAsset(font, 56, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                AssetDatabase.CreateAsset(asset, target);
                asset.material.name = name + " SDF";
                asset.atlasTexture.name = name + " Atlas";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
                AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
                asset.TryAddCharacters(chars, out string missing);
                // Fija: jugando en el editor no se cambia el archivo (una dinámica añade signos al vuelo y lo ensucia).
                asset.atlasPopulationMode = AtlasPopulationMode.Static;
                EditorUtility.SetDirty(asset);
                Debug.Log($"[UiAssets] {name}: {asset.characterTable.Count} signos, {asset.atlasTextureCount} texturas, faltan «{missing}»");
            }
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Los PNG de <c>Resources/UI/Iconos</c> entran como sprites sin comprimir.</summary>
    sealed class UiIconImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/UI/Iconos/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
