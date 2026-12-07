using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap de actividad. Por ahora solo lo mínimo sobre la planta común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>): el
    /// cuarto de preparar (1), con lo del antiguo estilo laboratorio, y la mesa de contar del jefe (6).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static FlatLayout ActivityFlatLayout(TrapMats m) => new()
        {
            Mirror = true,
            Joined = new[] { 2 },
            Passes = new[] { (4, 3f), (5, 6f) },
            DoorShift = new[] { 0.6f, 0f, 0f, 0f, 0f, -1f },
            Wall = Mat("ParedActividad", new Color(0.52f, 0.55f, 0.5f)),
            Floor = TexturedMat("MoquetaTrap", ProceduralTextures.FloorTiles("MoquetaTrap", new Color(0.33f, 0.27f, 0.24f), new Color(0.3f, 0.25f, 0.22f), 917)),
        };

        static void FurnishActivityFlat(FlatBuild f)
        {
            var warm = new Color(1f, 0.75f, 0.45f);
            FlatHallLights(f, FlatLamp.Bulb, warm);
            FlatRoomLight(f, 1, FlatLamp.Tube, new Color(0.86f, 0.93f, 1f));
            for (int room = 2; room <= 6; room++) FlatRoomLight(f, room, FlatLamp.Bulb, warm);

            // Preparar (1): x −11…−1.9, z 2…7.9.
            LabTable(f, -10.6f, 5f, 90f);
            f.Search("MesaPreparar", -9.3f, 5f, new Vector3(-10.4f, 0.8f, 5f), LootSpot.Table);
            LabWall(f, new Vector3(-11f, 1.5f, 5f), Vector3.right);
            // Jefe (6): x 1.9…11, z 14.1…20.
            CountingTable(f.Content, f.M, f.P(10.4f, 0f, 17f), f.Yaw(270f), true, f.Rng);
            f.Search("MesaContar", 9.2f, 17f, new Vector3(10.2f, 0.8f, 17f), LootSpot.Table);

            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.Post(OccupantRole.Boss, 6.5f, 17f, 270f, NpcActivity.Hangout);
        }

        /// <summary>Mesa plegable con cubetas de plástico y un ventilador de caja al lado.</summary>
        static void LabTable(FlatBuild f, float x, float z, float yaw)
        {
            var m = f.M;
            var t = Node(f.Content, "MesaLab", f.P(x, 0f, z), f.Yaw(yaw));
            Box("Tablero", t, new Vector3(0f, 0.74f, 0.05f), new Vector3(1.1f, 0.04f, 0.55f), m.Plastic);
            foreach (float e in new[] { -0.48f, 0.48f })
                Box("Patas", t, new Vector3(e, 0.37f, 0.05f), new Vector3(0.04f, 0.74f, 0.45f), m.Steel, collider: false);
            for (int i = 0; i < 3; i++)
                Box("Cubeta", t, new Vector3(-0.35f + i * 0.35f, 0.82f, 0.05f), new Vector3(0.28f, 0.12f, 0.36f), Mat("CubetaAzul", new Color(0.25f, 0.45f, 0.7f)), collider: false);
            Box("Ventilador", t, new Vector3(0.9f, 0.25f, 0.1f), new Vector3(0.5f, 0.5f, 0.15f), m.Black, collider: false);
        }

        /// <summary>Plástico clavado en la pared con papel de plata y una mascarilla colgada.</summary>
        static void LabWall(FlatBuild f, Vector3 wall, Vector3 normal)
        {
            var node = Node(f.Content, "ParedLab", f.P(wall.x, wall.y, wall.z));
            node.localRotation = Quaternion.LookRotation(f.Dir(normal));
            Box("PlasticoPared", node, new Vector3(0f, 0f, 0.01f), new Vector3(2.4f, 2.4f, 0.01f), Mat("PlasticoPared", new Color(0.84f, 0.86f, 0.84f)), collider: false);
            Box("PapelPlataPared", node, new Vector3(0f, 0f, 0.02f), new Vector3(0.8f, 0.6f, 0.01f), Mat("PapelPlata", new Color(0.78f, 0.8f, 0.82f)), collider: false);
            Box("Mascarilla", node, new Vector3(0.8f, 0.3f, 0.06f), new Vector3(0.2f, 0.22f, 0.1f), f.M.Black, collider: false);
        }
    }
}
