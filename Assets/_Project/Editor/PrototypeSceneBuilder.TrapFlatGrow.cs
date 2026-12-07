using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap plantación. Por ahora solo lo mínimo sobre la planta común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>):
    /// naves 2+3 y 5+6 vacías, secado (1) y el cuarto de los que cuidan (4) con el colchón y la caja fuerte.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static FlatLayout GrowFlatLayout(TrapMats m) => new()
        {
            Joined = new[] { 2, 5 },
            Passes = new[] { (1, 6f), (4, 3f) },
            Wall = Mat("ParedPlantacion", new Color(0.66f, 0.68f, 0.62f)),
            Floor = m.Floor,
            WindowCover = Mat("PapelPlata", new Color(0.78f, 0.8f, 0.82f)),
        };

        static void FurnishGrowFlat(FlatBuild f)
        {
            var bulb = new Color(1f, 0.78f, 0.45f);
            var tube = new Color(0.86f, 0.93f, 1f);
            FlatHallLights(f, FlatLamp.Tube, tube);
            foreach (int room in new[] { 1, 4 }) FlatRoomLight(f, room, FlatLamp.Bulb, bulb);
            foreach (int room in new[] { 2, 3, 5, 6 }) FlatRoomLight(f, room, FlatLamp.Tube, tube);

            // Cuarto de los que cuidan (4): x 1.9…11, z 2…7.9.
            FloorMattress(f.Content, f.M, f.P(10.2f, 0f, 3.4f), f.Yaw(0f), f.Rng);
            f.Search("Colchon", 9f, 3.4f, new Vector3(10f, 0.2f, 3.4f), LootSpot.Mattress);
            FloorSafe(f.Content, f.M, f.P(10.6f, 0f, 6.6f), f.Yaw(270f));
            f.Search("CajaFuerte", 9.4f, 6.6f, new Vector3(10.1f, 0.5f, 6.6f), LootSpot.Safe);

            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.Post(OccupantRole.Boss, -6.5f, 5f, 90f, NpcActivity.Hangout);
        }
    }
}
