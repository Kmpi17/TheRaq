using System.IO;
using UnityEditor;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Importa como humanoide los FBX de Mixamo que el usuario deja en <c>Assets/animations</c> (sin malla, "Without
    /// Skin"), para que <see cref="AnimationBaker"/> los pase al cuerpo de piezas. Los de andar, correr, de lado, quieto
    /// o arrastrarse van en bucle y su avance se queda fuera de la pose (el cuerpo no se va hacia delante: lo mueve el
    /// juego); los demás (morir, saltar, golpes) llevan todo en la pose, también el caer al suelo. Un FBX nuevo entra
    /// solo: basta con meterlo en la carpeta y volver a hornear.
    /// </summary>
    public sealed class AnimationImport : AssetPostprocessor
    {
        public const string Folder = "Assets/animations";

        static bool Ours(string path) => path.Replace('\\', '/').StartsWith(Folder + "/") && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        /// <summary>¿Va en bucle? Por el nombre del FBX.</summary>
        public static bool IsLoop(string fileName)
        {
            string n = fileName.ToLowerInvariant();
            if (n.Contains("dying") || n.Contains("death") || n.Contains("jump") || n.Contains("to ") || n.Contains("hit") || n.Contains("reaction")
                || n.Contains("turn") || n.Contains("vault") || n.Contains("punch") || n.Contains("reload") || n.Contains("landing") || n.Contains("getting up") || n.Contains("stand up"))
                return false;
            return n.Contains("walk") || n.Contains("run") || n.Contains("strafe") || n.Contains("idle") || n.Contains("crawl") || n.Contains("sprint")
                   || n.Contains("limp") || n.Contains("jog");
        }

        void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = importer.importLights = false;
        }

        void OnPreprocessAnimation()
        {
            if (!Ours(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            bool loop = IsLoop(Path.GetFileNameWithoutExtension(assetPath));
            var clips = importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = loop;
                c.loopPose = loop;
                // Giro y altura, siempre en la pose (al morir, el cuerpo cae al suelo con la pelvis).
                c.lockRootRotation = true;
                c.keepOriginalOrientation = true;
                c.lockRootHeightY = true;
                c.keepOriginalPositionY = true;
                c.heightFromFeet = false;
                // El avance: en bucle, fuera (lo pone el movimiento del juego); si no, en la pose (caer hacia atrás).
                c.lockRootPositionXZ = !loop;
                c.keepOriginalPositionXZ = !loop;
            }
            importer.clipAnimations = clips;
        }
    }
}
