using UnityEngine;
using UnityEngine.InputSystem;

namespace GTAChiraq
{
    /// <summary>
    /// Mapa grande (M). No hay radar en pantalla (petición del usuario, 2026-11-28: solo mapa). Va en el jugador; el
    /// generador le da la foto cenital del mundo (<c>PrototypeSceneBuilder.Minimap</c>) y su marco. Encima pinta los
    /// territorios de cada grupo (<see cref="FactionCatalog.Territories"/>), la casa, el estudio y las tiendas
    /// (<see cref="MapBlip"/>), la policía cuando te buscan y la zona de búsqueda cuando no te ven. Norte arriba.
    /// </summary>
    public sealed class Minimap : MonoBehaviour
    {
        [SerializeField] Texture2D map;
        [SerializeField] Vector2 mapMin = new(-310f, -495f), mapSize = new(620f, 1005f);
        [SerializeField] float fullMapSlowMotion = 0.2f;

        MapFrame frame;
        Texture2D territories, arrow, dot, ring;

        public bool FullMapOpen { get; private set; }
        public MapFrame Frame => frame;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(Texture2D map, Vector2 min, Vector2 size)
        {
            this.map = map;
            mapMin = min;
            mapSize = size;
        }

        void Awake()
        {
            frame = new MapFrame(mapMin, mapSize);
            territories = BuildTerritories(frame);
            arrow = BuildArrow();
            dot = BuildDisc(16, false);
            ring = BuildDisc(64, true);
        }

        void OnDestroy()
        {
            foreach (var t in new[] { territories, arrow, dot, ring }) if (t) Destroy(t);
            if (FullMapOpen) SetFullMap(false);
        }

        void Update()
        {
            bool toggle = GameInput.Actions.Map.WasPressedThisFrame();
            var kb = Keyboard.current;
            if (FullMapOpen && (toggle || kb != null && kb.escapeKey.wasPressedThisFrame)) SetFullMap(false);
            else if (!FullMapOpen && toggle && !GameUi.MenuOpen) SetFullMap(true);
        }

        /// <summary>Abre o cierra el mapa grande (M; también para los tests).</summary>
        public void SetFullMap(bool open)
        {
            FullMapOpen = open;
            GameUi.MenuOpen = open;
            Time.timeScale = open ? fullMapSlowMotion : 1f;
        }

        // ---------- Texturas hechas en el momento ----------

        /// <summary>Un píxel cada 4 m con el color del grupo dueño de esa zona (transparente si es de nadie); en disputa, a rayas.</summary>
        static Texture2D BuildTerritories(MapFrame frame)
        {
            int w = Mathf.CeilToInt(frame.Size.x / 4f), h = Mathf.CeilToInt(frame.Size.y / 4f);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var world = frame.ToWorld(new Vector2((x + 0.5f) / w, (y + 0.5f) / h));
                    var c = FactionCatalog.MapColor(FactionCatalog.TerritoryAt(world));
                    if (FactionCatalog.IsDisputed(world)) c = (x + y) % 4 < 2 ? new Color(0.9f, 0.15f, 0.15f, 1f) : Color.clear;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static Texture2D BuildArrow()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // Triángulo macizo con la punta arriba (fila n−1 es arriba) y borde oscuro.
                    float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n;
                    float half = (0.96f - v) * 0.5f;
                    bool inside = v > 0.08f && v < 0.96f && Mathf.Abs(u) < half;
                    bool edge = inside && (Mathf.Abs(u) > half - 0.09f || v < 0.16f);
                    px[y * n + x] = !inside ? new Color32(0, 0, 0, 0) : edge ? new Color32(20, 20, 20, 255) : new Color32(255, 255, 255, 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static Texture2D BuildDisc(int n, bool hollow)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            float r = n / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude;
                    float a = Mathf.Clamp01(r - d);
                    if (hollow) a *= Mathf.Clamp01(d - (r - 2.5f));
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        // ---------- Dibujo ----------

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (FullMapOpen) DrawFullMap();
        }

        void DrawFullMap()
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.03f, 0.03f, 0.04f, 0.92f));
            var area = MapMath.FitMap(frame, new Rect(20f, 50f, Screen.width - 340f, Screen.height - 70f));
            if (map) GUI.DrawTexture(area, map);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.4f);
            GUI.DrawTexture(area, territories);
            GUI.color = old;
            Label(new Rect(20f, 12f, 600f, 30f), "MAPA", 22, Color.white, Color.clear, TextAnchor.MiddleLeft);

            Vector2 Place(Vector3 w) => MapMath.ToScreen(frame.ToUv(w), area);

            // Nombres de los territorios: uno por grupo, en su trozo más grande.
            var biggest = new System.Collections.Generic.Dictionary<Faction, Rect>();
            foreach (var (f, rect) in FactionCatalog.Territories)
                if (!biggest.TryGetValue(f, out var b) || rect.width * rect.height > b.width * b.height) biggest[f] = rect;
            foreach (var (f, rect) in biggest)
            {
                var c = Place(new Vector3(rect.center.x, 0f, rect.center.y));
                var col = FactionCatalog.MapColor(f);
                Label(new Rect(c.x - 80f, c.y - 34f, 160f, 20f), FactionCatalog.Name(f).ToUpperInvariant(), 12, Color.Lerp(col, Color.white, 0.5f), new Color(0f, 0f, 0f, 0.55f));
            }

            var wanted = WantedSystem.Instance;
            if (wanted && wanted.Level > 0 && !wanted.SeenRecently)
            {
                var c = Place(wanted.LastKnown);
                float px = PoliceMath.SearchRadius(wanted.Level) / frame.Size.x * area.width;
                var oldC = GUI.color;
                GUI.color = new Color(1f, 0.25f, 0.25f, 0.9f);
                GUI.DrawTexture(new Rect(c.x - px, c.y - px, px * 2f, px * 2f), ring);
                GUI.color = oldC;
            }
            foreach (var b in MapBlip.All)
                if (b) Icon(Place(b.transform.position), b.Icon, 16f);
            // Las esquinas (TurfSystem): del color de su dueño; las tuyas, verdes; las atacadas, parpadeando.
            if (TurfSystem.Instance)
                foreach (var c in TurfSystem.Instance.Corners)
                {
                    if (c.UnderAttack && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f) continue;
                    var color = c.Owner == FactionCatalog.PlayerFaction ? new Color(0.35f, 1f, 0.4f) : FactionCatalog.MapColor(c.Owner);
                    Icon(Place(c.Position), MapIcon.Corner, 14f, color);
                }
            if (wanted && wanted.Level > 0) DrawPolice((w, _) => Place(w), 7f);
            Arrow(Place(transform.position), transform.eulerAngles.y, 20f);

            // Leyenda.
            float x = Screen.width - 300f, y = 60f;
            Label(new Rect(x, y, 280f, 24f), "LEYENDA", 16, Color.white, Color.clear, TextAnchor.MiddleLeft);
            y += 30f;
            foreach (MapIcon icon in System.Enum.GetValues(typeof(MapIcon)))
            {
                Icon(new Vector2(x + 10f, y + 10f), icon, 16f);
                Label(new Rect(x + 26f, y, 260f, 20f), MapBlip.Legend(icon), 13, Color.white, Color.clear, TextAnchor.MiddleLeft);
                y += 24f;
            }
            y += 10f;
            foreach (var f in FactionCatalog.Gangs)
            {
                Fill(new Rect(x + 3f, y + 4f, 14f, 12f), FactionCatalog.MapColor(f));
                string rel = f == FactionCatalog.PlayerFaction ? " (tu bloque)" : FactionCatalog.Hostile(FactionCatalog.PlayerFaction, f) ? " (enemigos)" : "";
                Label(new Rect(x + 26f, y, 260f, 20f), FactionCatalog.Name(f) + rel, 13, Color.white, Color.clear, TextAnchor.MiddleLeft);
                y += 22f;
            }
            Fill(new Rect(x + 3f, y + 4f, 14f, 12f), new Color(0.9f, 0.15f, 0.15f));
            Label(new Rect(x + 26f, y, 260f, 20f), "Zona en disputa", 13, Color.white, Color.clear, TextAnchor.MiddleLeft);
            y += 34f;
            Label(new Rect(x, y, 280f, 40f), "M / Esc: cerrar", 13, new Color(0.8f, 0.8f, 0.8f), Color.clear, TextAnchor.MiddleLeft);
        }

        /// <summary>Patrullas, agentes y helicóptero, en rojo y azul alternos.</summary>
        void DrawPolice(System.Func<Vector3, bool, Vector2?> place, float size)
        {
            var wanted = WantedSystem.Instance;
            bool red = Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.25f;
            var a = red ? new Color(1f, 0.2f, 0.2f) : new Color(0.3f, 0.5f, 1f);
            var b = red ? new Color(0.3f, 0.5f, 1f) : new Color(1f, 0.2f, 0.2f);
            foreach (var car in wanted.Cars)
                if (car && place(car.transform.position, true) is Vector2 p) Dot(p, size + 2f, a);
            foreach (var o in WantedSystem.Officers)
                if (o && !o.Dead && place(o.transform.position, false) is Vector2 p) Dot(p, size - 2f, b);
            if (wanted.Helicopter && place(wanted.Helicopter.transform.position, true) is Vector2 h) Dot(h, size + 6f, a);
        }

        // ---------- Ayudas de dibujo ----------

        void Icon(Vector2 p, MapIcon icon, float size, Color? tint = null)
        {
            var (letter, color) = MapBlip.Style(icon);
            if (tint.HasValue) color = tint.Value;
            Dot(p, size + 3f, new Color(0f, 0f, 0f, 0.85f));
            Dot(p, size, color);
            Label(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), letter, Mathf.RoundToInt(size * 0.7f), Color.black, Color.clear);
        }

        void Dot(Vector2 p, float size, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), dot);
            GUI.color = old;
        }

        void Arrow(Vector2 p, float angle, float size)
        {
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, p);
            GUI.DrawTexture(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), arrow);
            GUI.matrix = matrix;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static readonly GUIStyle labelStyle = new();

        static void Label(Rect r, string text, int fontSize, Color color, Color background, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (background.a > 0f)
            {
                var size = GUI.skin.label.CalcSize(new GUIContent(text));
                Fill(new Rect(r.center.x - size.x / 2f - 3f, r.center.y - r.height / 2f, size.x + 6f, r.height), background);
            }
            labelStyle.fontSize = fontSize;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.alignment = anchor;
            labelStyle.normal.textColor = color;
            GUI.Label(r, text, labelStyle);
        }
    }
}
