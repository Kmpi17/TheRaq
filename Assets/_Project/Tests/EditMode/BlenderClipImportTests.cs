using GTAChiraq.Editor;
using NUnit.Framework;
using UnityEngine;

namespace GTAChiraq.Tests
{
    /// <summary>
    /// Los clips hechos en Blender (JSON de blender/animaciones/clips_unity.py) entran al juego como JointClip sin cambiar
    /// la pose, y un ciclo saca la misma zancada y fase que si viniera de Mixamo.
    /// </summary>
    public class BlenderClipImportTests
    {
        static BlenderClipImport.ClipData FromJointClip(JointClip c)
        {
            var d = new BlenderClipImport.ClipData
            {
                name = c.name, fps = 30, loop = c.loop, length = c.length, frames = c.frames,
                motion = new[] { c.cycleMotion.x * c.cycles, 0f, c.cycleMotion.z * c.cycles },
                bones = (string[])JointClip.BoneNames.Clone(),
                rotations = new float[c.frames * JointClip.BoneCount * 4],
                pelvis = new float[c.frames * 3],
            };
            for (int i = 0; i < c.frames * JointClip.BoneCount; i++)
            {
                var q = c.rotations[i];
                d.rotations[i * 4] = q.x; d.rotations[i * 4 + 1] = q.y; d.rotations[i * 4 + 2] = q.z; d.rotations[i * 4 + 3] = q.w;
            }
            for (int f = 0; f < c.frames; f++)
            {
                d.pelvis[f * 3] = c.pelvis[f].x; d.pelvis[f * 3 + 1] = c.pelvis[f].y; d.pelvis[f * 3 + 2] = c.pelvis[f].z;
            }
            return d;
        }

        [Test]
        public void CicloDeBlender_ConservaPoseZancadaYFase()
        {
            var walking = Resources.Load<JointClip>("Animaciones/Walking");
            Assume.That(walking, Is.Not.Null, "hace falta el clip horneado Walking");

            var clip = BlenderClipImport.ToJointClip(FromJointClip(walking));
            try
            {
                Assert.AreEqual(walking.frames, clip.frames);
                Assert.IsTrue(clip.loop);
                for (int i = 0; i < clip.rotations.Length; i++)
                    Assert.Less(Quaternion.Angle(walking.rotations[i], clip.rotations[i]), 0.01f, $"rotación {i}");
                Assert.Less(Vector3.Distance(walking.cycleMotion, clip.cycleMotion), 0.01f, "zancada");
                Assert.AreEqual(walking.phaseOffset, clip.phaseOffset, 0.001f, "fase del pie izquierdo");
                Assert.AreEqual(walking.cycles, clip.cycles);
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void ClipDeAntesDelPecho_DejaEnReposoLosHuesosNuevos()
        {
            // Los 15 huesos de antes del 2026-12-16 (sin pecho, cuello ni clavículas), con la columna doblada.
            string[] old =
            {
                "Cuerpo", "Columna", "Craneo", "HombroIzq", "HombroDer", "CodoIzq", "CodoDer", "ManoIzq", "ManoDer",
                "CaderaIzq", "CaderaDer", "RodillaIzq", "RodillaDer", "TobilloIzq", "TobilloDer",
            };
            var bend = Quaternion.Euler(20f, 10f, 0f);
            var data = new BlenderClipImport.ClipData
            {
                fps = 30, frames = 2, length = 1f / 30f, bones = old,
                rotations = new float[2 * old.Length * 4], pelvis = new float[2 * 3],
            };
            for (int i = 0; i < 2 * old.Length; i++)
            {
                var q = old[i % old.Length] == "Columna" ? bend : Quaternion.identity;
                data.rotations[i * 4] = q.x; data.rotations[i * 4 + 1] = q.y; data.rotations[i * 4 + 2] = q.z; data.rotations[i * 4 + 3] = q.w;
            }

            var clip = BlenderClipImport.ToJointClip(data);
            try
            {
                for (int f = 0; f < 2; f++)
                {
                    Assert.Less(Quaternion.Angle(bend, clip.rotations[f * JointClip.BoneCount + (int)Bone.Spine]), 0.01f, "columna");
                    foreach (var b in new[] { Bone.Chest, Bone.Neck, Bone.ClavicleL, Bone.ClavicleR })
                        Assert.Less(Quaternion.Angle(Quaternion.identity, clip.rotations[f * JointClip.BoneCount + (int)b]), 0.01f, b.ToString());
                }
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void ClipConOtroEsqueleto_SeRechaza()
        {
            var data = new BlenderClipImport.ClipData
            {
                fps = 30, frames = 2, length = 1f / 30f,
                bones = new[] { "mixamorig:Hips" },
                rotations = new float[2 * 4], pelvis = new float[2 * 3],
            };
            Assert.Throws<System.ArgumentException>(() => BlenderClipImport.ToJointClip(data));
        }
    }
}
