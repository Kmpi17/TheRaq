using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Las animaciones hechas en Blender sobre el esqueleto de 15 huesos del personaje (las escribe
    /// <c>blender/animaciones/clips_unity.py</c> en <c>Assets/animations/blender/*.json</c>, ya con las rotaciones locales
    /// de cada <see cref="Bone"/> en ejes de Unity). Las pasa a <see cref="JointClip"/> sin retargeting: lo que se ve en
    /// Blender es lo que sale en el juego. Lo llama <see cref="AnimationBaker.BakeAll"/> después de los FBX de Mixamo, así
    /// que un clip de Blender con el nombre de un FBX lo sustituye.
    /// </summary>
    public static class BlenderClipImport
    {
        public const string Folder = AnimationImport.Folder + "/blender";

        /// <summary>Lo que escribe clips_unity.py (exportar).</summary>
        [System.Serializable]
        public class ClipData
        {
            public string name;
            public int fps;
            public bool loop;
            public float length;
            public int frames;
            /// <summary>Lo que avanza el cuerpo en todo el clip, en el espacio del modelo (cero si va en el sitio).</summary>
            public float[] motion;
            public string[] bones;
            /// <summary>frames × 15 cuaterniones (x, y, z, w) seguidos.</summary>
            public float[] rotations;
            /// <summary>frames × posición de la pelvis (x, y, z).</summary>
            public float[] pelvis;
        }

        /// <summary>Todos los JSON de la carpeta, ya convertidos, con su nombre. Los que estén mal se avisan y se saltan.</summary>
        public static IEnumerable<(string name, JointClip clip)> ImportFolder(Transform root, Transform[] bones)
        {
            if (!Directory.Exists(Folder)) yield break;
            foreach (var path in Directory.GetFiles(Folder, "*.json"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                JointClip clip;
                try
                {
                    clip = ToJointClip(JsonUtility.FromJson<ClipData>(File.ReadAllText(path)), root, bones);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[BlenderClipImport] {path}: {e.Message}");
                    continue;
                }
                clip.name = name;
                yield return (name, clip);
            }
        }

        /// <summary>Lo mismo que la otra sobrecarga, con un esqueleto de horneado propio (se monta y se destruye).</summary>
        public static JointClip ToJointClip(ClipData data)
        {
            var root = AnimationBaker.BuildSkeleton(out var bones);
            try { return ToJointClip(data, root.transform, bones); }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// Un clip de Blender como <see cref="JointClip"/>. Los ciclos sacan zancada, fase y pelvis sin deriva igual que los de
        /// Mixamo (<see cref="AnimationBaker.FinishLoop"/>), con el esqueleto de horneado (<paramref name="root"/>,
        /// <paramref name="bones"/>) para saber dónde están los pies.
        /// </summary>
        public static JointClip ToJointClip(ClipData data, Transform root, Transform[] bones)
        {
            Validate(data);
            var clip = ScriptableObject.CreateInstance<JointClip>();
            clip.length = data.length;
            clip.frames = data.frames;
            clip.loop = data.loop;
            clip.rotations = new Quaternion[data.frames * JointClip.BoneCount];
            for (int i = 0; i < clip.rotations.Length; i++)
                clip.rotations[i] = new Quaternion(data.rotations[i * 4], data.rotations[i * 4 + 1], data.rotations[i * 4 + 2], data.rotations[i * 4 + 3]);
            clip.pelvis = new Vector3[data.frames];
            for (int f = 0; f < data.frames; f++)
                clip.pelvis[f] = new Vector3(data.pelvis[f * 3], data.pelvis[f * 3 + 1], data.pelvis[f * 3 + 2]);
            if (data.loop)
            {
                var motion = data.motion is { Length: 3 } ? new Vector3(data.motion[0], data.motion[1], data.motion[2]) : Vector3.zero;
                AnimationBaker.SampleFeet(clip, root, bones, out var ankleLocal, out var feet);
                AnimationBaker.FinishLoop(clip, motion, ankleLocal, feet);
            }
            return clip;
        }

        static void Validate(ClipData data)
        {
            if (data == null) throw new System.ArgumentException("JSON vacío");
            if (data.bones == null || data.bones.Length != JointClip.BoneCount)
                throw new System.ArgumentException($"hacen falta {JointClip.BoneCount} huesos");
            for (int i = 0; i < JointClip.BoneCount; i++)
                if (data.bones[i] != JointClip.BoneNames[i])
                    throw new System.ArgumentException($"hueso {i}: '{data.bones[i]}', se esperaba '{JointClip.BoneNames[i]}'");
            if (data.fps != 0 && data.fps != 30) throw new System.ArgumentException($"{data.fps} fps; el juego va a 30");
            if (data.frames < 2) throw new System.ArgumentException("menos de 2 fotogramas");
            if (data.rotations == null || data.rotations.Length != data.frames * JointClip.BoneCount * 4)
                throw new System.ArgumentException("faltan rotaciones");
            if (data.pelvis == null || data.pelvis.Length != data.frames * 3)
                throw new System.ArgumentException("faltan posiciones de la pelvis");
        }
    }
}
