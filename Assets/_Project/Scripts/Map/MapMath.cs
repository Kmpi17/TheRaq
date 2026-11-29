using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Cuentas del mapa grande (lógica pura, tests en EditMode: <c>MapTests</c>). El mapa es una foto cenital del
    /// mundo que cubre <see cref="Min"/>…<see cref="Min"/>+<see cref="Size"/> en X y Z; su V crece hacia el norte (+Z).
    /// </summary>
    public readonly struct MapFrame
    {
        public readonly Vector2 Min, Size;

        public MapFrame(Vector2 min, Vector2 size)
        {
            Min = min;
            Size = new Vector2(Mathf.Max(1f, size.x), Mathf.Max(1f, size.y));
        }

        /// <summary>Del mundo a la textura (0…1; fuera del mapa, fuera de ese rango).</summary>
        public Vector2 ToUv(Vector3 world) => new((world.x - Min.x) / Size.x, (world.z - Min.y) / Size.y);

        public Vector3 ToWorld(Vector2 uv) => new(Min.x + uv.x * Size.x, 0f, Min.y + uv.y * Size.y);
    }

    public static class MapMath
    {
        /// <summary>En el mapa grande (norte arriba): de la textura a la pantalla dentro de <paramref name="area"/>.</summary>
        public static Vector2 ToScreen(Vector2 uv, Rect area) => new(area.x + uv.x * area.width, area.y + (1f - uv.y) * area.height);

        /// <summary>El rectángulo del mapa grande que cabe en la pantalla sin deformarlo, centrado.</summary>
        public static Rect FitMap(MapFrame frame, Rect screen)
        {
            float aspect = frame.Size.x / frame.Size.y;
            float w = screen.width, h = w / aspect;
            if (h > screen.height)
            {
                h = screen.height;
                w = h * aspect;
            }
            return new Rect(screen.x + (screen.width - w) / 2f, screen.y + (screen.height - h) / 2f, w, h);
        }
    }
}
