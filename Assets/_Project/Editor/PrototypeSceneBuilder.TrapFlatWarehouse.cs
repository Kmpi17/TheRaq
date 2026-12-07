using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap almacén. Por ahora solo lo mínimo sobre la planta común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>):
    /// pilas de cajas en la sala 2+3 y bolsas de deporte en carga (4), que vienen del antiguo estilo almacén.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static FlatLayout WarehouseFlatLayout(TrapMats m) => new()
        {
            Mirror = true,
            Joined = new[] { 2 },
            Passes = new[] { (1, 6f), (4, 6f), (5, 3f) },
            DoorShift = new[] { 0f, -1f, 1f, 0f, 1f, 0f },
            Wall = m.Dirty,
            Floor = TexturedMat("SueloAlmacenTrap", ProceduralTextures.FloorTiles("SueloAlmacenTrap", new Color(0.42f, 0.42f, 0.41f), new Color(0.38f, 0.38f, 0.37f), 937)),
            WindowCover = m.Cardboard,
        };

        static void FurnishWarehouseFlat(FlatBuild f)
        {
            var bulb = new Color(1f, 0.78f, 0.45f);
            var tube = new Color(0.86f, 0.93f, 1f);
            FlatHallLights(f, FlatLamp.Tube, tube);
            foreach (int room in new[] { 2, 3, 4, 5 }) FlatRoomLight(f, room, FlatLamp.Tube, tube);
            foreach (int room in new[] { 1, 6 }) FlatRoomLight(f, room, FlatLamp.Bulb, bulb);

            // Sala grande (2+3): x −11…−1.9, z 8.1…20.
            foreach (float z in new[] { 10f, 13.5f, 17f }) CrateStack(f, -10.6f, z, 90f);
            f.Search("Cajas", -9.4f, 13.5f, new Vector3(-10.3f, 0.6f, 13.5f), LootSpot.Stash);
            // Carga (4): x 1.9…11, z 2…7.9.
            for (int i = 0; i < 3; i++)
                Box("BolsaDeporte", f.Content, f.P(10.5f, 0.15f, 3.2f + i * 0.6f), new Vector3(0.7f, 0.3f, 0.32f), Mat("BolsaDeporte", new Color(0.1f, 0.1f, 0.14f)), collider: false)
                    .transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, -20f, 20f), 0f);
            f.Search("Bolsas", 9.4f, 3.8f, new Vector3(10.4f, 0.3f, 3.8f), LootSpot.Stash);

            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.Post(OccupantRole.Boss, 6.5f, 17f, 270f, NpcActivity.Hangout);
        }

        /// <summary>Pila de cajas de género contra la pared (con collider: sirve de cobertura).</summary>
        static void CrateStack(FlatBuild f, float x, float z, float yaw)
        {
            var t = Node(f.Content, "PilaCajas", f.P(x, 0f, z), f.Yaw(yaw));
            for (int i = 0; i < 3; i++)
                Box("CajaGenero", t, new Vector3(-0.32f + (i == 2 ? 0.3f : i * 0.62f), 0.28f + (i == 2 ? 0.56f : 0f), 0f), new Vector3(0.6f, 0.56f, 0.5f), f.M.Cardboard)
                    .transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, -6f, 6f), 0f);
        }
    }
}
