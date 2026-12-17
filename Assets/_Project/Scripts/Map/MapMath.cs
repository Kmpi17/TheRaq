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
        /// <summary>Metros alrededor de la marca del jugador en los que otro clic la quita en vez de moverla.</summary>
        public const float WaypointClearMeters = 12f;

        /// <summary>
        /// La marca del jugador tras un clic derecho en <paramref name="clicked"/> (x, z del mundo): encima de la que hay
        /// (a menos de <see cref="WaypointClearMeters"/>), se quita; si no, se pone ahí.
        /// </summary>
        public static Vector2? ToggleWaypoint(Vector2? current, Vector2 clicked) =>
            current.HasValue && Vector2.Distance(current.Value, clicked) < WaypointClearMeters ? null : clicked;

        /// <summary>Color con el que se pinta el mapa de noche (azul oscuro, como la ciudad a oscuras).</summary>
        public static readonly Color Night = new(0.42f, 0.47f, 0.6f);

        /// <summary>
        /// Tinte del mapa según la luz del día (0 noche, 1 pleno día; <c>DayCycleMath.Daylight</c>): de día, tal cual; de
        /// noche, oscuro y azulado. Petición pendiente del mapa (2026-12-17).
        /// </summary>
        public static Color DaylightTint(float daylight) => Color.Lerp(Night, Color.white, Mathf.Clamp01(daylight));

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

        public const float MinZoom = 1f, MaxZoom = 6f;

        /// <summary>
        /// El mapa con zoom (2026-12-02): <paramref name="fit"/> es el mapa entero sin zoom; con <paramref name="zoom"/>
        /// crece y se coloca para que el punto <paramref name="centerUv"/> quede en el centro de <paramref name="view"/>,
        /// sin dejar hueco por los lados si el mapa es más grande que la vista (si cabe, centrado).
        /// </summary>
        public static Rect Zoomed(Rect fit, Rect view, float zoom, Vector2 centerUv)
        {
            zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            float w = fit.width * zoom, h = fit.height * zoom;
            float x = view.center.x - centerUv.x * w, y = view.center.y - (1f - centerUv.y) * h;
            x = w <= view.width ? view.center.x - w / 2f : Mathf.Clamp(x, view.xMax - w, view.x);
            y = h <= view.height ? view.center.y - h / 2f : Mathf.Clamp(y, view.yMax - h, view.y);
            return new Rect(x, y, w, h);
        }

        /// <summary>De la pantalla a la textura dentro de <paramref name="area"/> (lo contrario de <see cref="ToScreen"/>).</summary>
        public static Vector2 FromScreen(Vector2 screen, Rect area) => new((screen.x - area.x) / area.width, 1f - (screen.y - area.y) / area.height);

        /// <summary>
        /// El centro (en la textura) que deja el punto <paramref name="anchorUv"/> debajo de <paramref name="anchorScreen"/>
        /// con el zoom nuevo: para acercar hacia donde está el ratón.
        /// </summary>
        public static Vector2 CenterKeeping(Rect fit, Rect view, float zoom, Vector2 anchorUv, Vector2 anchorScreen)
        {
            zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            float w = fit.width * zoom, h = fit.height * zoom;
            // x = view.cx − c.x·w y el ancla: x + a.x·w = s.x → c.x = a.x + (view.cx − s.x)/w.
            return new Vector2(anchorUv.x + (view.center.x - anchorScreen.x) / w, anchorUv.y - (view.center.y - anchorScreen.y) / h);
        }
    }
}
