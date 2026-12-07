using UnityEngine;

namespace GTAChiraq.Editor
{
    /// <summary>
    /// Piso trap vivienda, limpia o deteriorada (<see cref="FlatBuild.Worn"/>). Por ahora solo lo mínimo sobre la planta
    /// común (<c>PrototypeSceneBuilder.TrapFlats.cs</c>): el rincón del salón (2+3) y el armario del dormitorio (5). Las
    /// piezas de la limpia vienen del antiguo estilo habitado, y las de la deteriorada, del okupa.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static FlatLayout HomeFlatLayout(TrapMats m, bool worn) => new()
        {
            Joined = new[] { 2 },
            Passes = new[] { (1, 4.5f), (5, 6f) },
            DoorShift = new[] { 0f, 0f, 0f, 0.8f, -0.8f, 0f },
            Wall = worn ? m.Dirty : Mat("ParedPisoHabitado", new Color(0.74f, 0.68f, 0.56f)),
            Floor = worn
                ? TexturedMat("SueloLevantado", ProceduralTextures.FloorTiles("SueloLevantado", new Color(0.3f, 0.27f, 0.23f), new Color(0.22f, 0.2f, 0.17f), 931))
                : TexturedMat("TarimaTrap", ProceduralTextures.FloorTiles("TarimaTrap", new Color(0.42f, 0.3f, 0.2f), new Color(0.36f, 0.26f, 0.17f), 919)),
        };

        static void FurnishHomeFlat(FlatBuild f)
        {
            var warm = new Color(1f, 0.78f, 0.5f);
            FlatHallLights(f, FlatLamp.Bulb, warm);
            for (int room = 1; room <= 6; room++) FlatRoomLight(f, room, FlatLamp.Bulb, warm);

            // Salón (2+3): x −11…−1.9, z 8.1…20. El rincón va contra la pared lateral.
            if (f.Worn)
            {
                SquatCorner(f, -10.6f, 13f, 90f);
                f.Search("SacoDormir", -9.2f, 13f, new Vector3(-10.4f, 0.2f, 13f), LootSpot.Mattress);
                foreach (var (x, z, normal) in new[] { (-11f, 11f, Vector3.right), (-11f, 16f, Vector3.right), (11f, 5f, Vector3.left), (11f, 17f, Vector3.left) })
                    DampWall(f, new Vector3(x, 1.7f, z), normal);
                for (int room = 1; room <= 6; room++)
                    Box("Escombro", f.Content, RandomFloor(f, room) + Vector3.up * 0.03f, new Vector3(Range(f.Rng, 0.2f, 0.5f), 0.05f, Range(f.Rng, 0.2f, 0.5f)), f.M.Ceiling, collider: false)
                        .transform.localRotation = Quaternion.Euler(0f, Range(f.Rng, 0f, 180f), 0f);
            }
            else
            {
                ShoeCorner(f, -10.7f, 13f, 90f);
                f.Search("Zapatero", -9.5f, 13f, new Vector3(-10.5f, 0.5f, 13f), LootSpot.Drawer);
                for (int i = 0; i < 3; i++)
                    Poster(f.Content, f.P(-11f, 1.7f, 15.5f + i * 0.5f), f.Dir(Vector3.right), Mat("MarcoFoto", new Color(0.15f, 0.12f, 0.1f)), 0.3f, 0.38f, f.Rng);
            }
            // Dormitorio principal (5): x 1.9…11, z 8.1…13.9.
            Box("Armario", f.Content, f.P(10.7f, 1f, 11f), new Vector3(0.6f, 2f, 1.2f), f.M.DarkWood);
            f.Search("Armario", 9.5f, 11f, new Vector3(10.3f, 1.1f, 11f), LootSpot.Closet);

            f.Post(OccupantRole.Guard, 0.9f, 5.4f, 180f, NpcActivity.Hangout);
            f.Post(OccupantRole.Boss, -6.5f, 15f, 90f, NpcActivity.Hangout);
        }

        /// <summary>Zapatero con zapatillas, una planta y una lámpara de pie con su luz cálida.</summary>
        static void ShoeCorner(FlatBuild f, float x, float z, float yaw)
        {
            var m = f.M;
            var t = Node(f.Content, "Rincon", f.P(x, 0f, z), f.Yaw(yaw));
            Box("Zapatero", t, new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.35f), m.DarkWood);
            for (int i = 0; i < 3; i++)
                Box("Zapatilla", t, new Vector3(-0.3f + i * 0.3f, 0.65f, 0f), new Vector3(0.12f, 0.1f, 0.28f), i % 2 == 0 ? m.White : Mat("ZapatillaRoja", new Color(0.7f, 0.1f, 0.12f)), collider: false);
            Primitive(PrimitiveType.Cylinder, "Maceta", t, new Vector3(0.75f, 0.2f, 0f), new Vector3(0.3f, 0.2f, 0.3f), Mat("MacetaBarro", new Color(0.55f, 0.3f, 0.2f)), keepCollider: false);
            Primitive(PrimitiveType.Sphere, "Planta", t, new Vector3(0.75f, 0.6f, 0f), new Vector3(0.5f, 0.55f, 0.5f), Mat("PlantaInterior", new Color(0.2f, 0.42f, 0.18f)), keepCollider: false);
            Strut("PieLampara", t, new Vector3(-0.8f, 0f, 0f), new Vector3(-0.8f, 1.45f, 0f), 0.03f, m.Steel);
            Primitive(PrimitiveType.Cylinder, "Pantalla", t, new Vector3(-0.8f, 1.55f, 0f), new Vector3(0.35f, 0.12f, 0.35f), GlowMat("PantallaLamparaPiso", new Color(0.75f, 0.5f, 0.26f)), keepCollider: false);
            var at = t.localPosition + t.localRotation * new Vector3(-0.8f, 1.3f, 0.35f);
            FlatSmallLight(f, at, new Color(1f, 0.8f, 0.55f), 0.5f);
        }

        /// <summary>Saco de dormir contra la pared y dos velas encendidas.</summary>
        static void SquatCorner(FlatBuild f, float x, float z, float yaw)
        {
            var t = Node(f.Content, "RinconOkupa", f.P(x, 0f, z), f.Yaw(yaw));
            Box("SacoDormir", t, new Vector3(0f, 0.08f, 0.1f), new Vector3(1.9f, 0.16f, 0.75f), Mat("SacoDormir", new Color(0.22f, 0.3f, 0.2f)), collider: false);
            var flame = GlowMat("LlamaVela", new Color(1f, 0.6f, 0.2f));
            for (int i = 0; i < 2; i++)
            {
                Primitive(PrimitiveType.Cylinder, "Vela", t, new Vector3(1.15f + i * 0.12f, 0.06f, 0f), new Vector3(0.05f, 0.06f, 0.05f), f.M.White, keepCollider: false);
                Primitive(PrimitiveType.Sphere, "Llama", t, new Vector3(1.15f + i * 0.12f, 0.15f, 0f), Vector3.one * 0.03f, flame, keepCollider: false);
            }
            var at = t.localPosition + t.localRotation * new Vector3(1.2f, 0.5f, 0.15f);
            FlatSmallLight(f, at, new Color(1f, 0.65f, 0.3f), 0.3f, 2.5f);
        }

        /// <summary>Ladrillo a la vista donde se ha caído el yeso y, encima, una mancha de humedad.</summary>
        static void DampWall(FlatBuild f, Vector3 wall, Vector3 normal)
        {
            var n = f.Dir(normal);
            var p = f.P(wall.x, wall.y, wall.z);
            var brick = Box("LadrilloVisto", f.Content, p + n * 0.012f + Vector3.down * Range(f.Rng, 0.2f, 0.6f), Vector3.one, Mat("LadrilloVisto", new Color(0.48f, 0.26f, 0.2f)), collider: false);
            brick.transform.localRotation = Quaternion.LookRotation(n) * Quaternion.Euler(0f, 0f, Range(f.Rng, -6f, 6f));
            brick.transform.localScale = new Vector3(Range(f.Rng, 0.6f, 1.2f), Range(f.Rng, 0.4f, 0.8f), 0.01f);
            var stain = Box("Humedad", f.Content, p + n * 0.01f + Vector3.up * 0.9f, Vector3.one, Mat("ManchaHumedad", new Color(0.33f, 0.31f, 0.25f)), collider: false);
            stain.transform.localRotation = Quaternion.LookRotation(n);
            stain.transform.localScale = new Vector3(Range(f.Rng, 0.8f, 1.6f), 0.5f, 0.01f);
        }
    }
}
