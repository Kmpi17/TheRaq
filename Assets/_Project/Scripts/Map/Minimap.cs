using System.Collections.Generic;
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
        [SerializeField] Vector2 mapMin = new(-310f, -495f), mapSize = new(820f, 1005f);
        [SerializeField] float fullMapSlowMotion = 0.2f;
        [Tooltip("Nombres de las calles (NamedStreets del generador) y su rectángulo en el mundo, para rotularlas en el mapa.")]
        [SerializeField] string[] streetNames = new string[0];
        [SerializeField] Rect[] streetRects = new Rect[0];
        [SerializeField] bool[] streetMain = new bool[0];

        // Zoom y desplazamiento del mapa grande (2026-12-02, petición del usuario: «que se vea mejor, con más calidad»).
        float zoom = 2.5f;
        Vector2 centerUv = new(0.5f, 0.5f);
        Rect lastFit, lastView;
        public float Zoom => zoom;

        MapFrame frame;
        Texture2D territories, arrow, dot, ring;

        public bool FullMapOpen { get; private set; }
        public MapFrame Frame => frame;
        /// <summary>La foto cenital del mundo (también la usa la página de propiedades de la pausa).</summary>
        public Texture2D MapTexture => map;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(Texture2D map, Vector2 min, Vector2 size)
        {
            this.map = map;
            mapMin = min;
            mapSize = size;
        }

        /// <summary>Lo usa el generador: las calles con nombre (las rotula el mapa).</summary>
        public void ConfigureStreets(string[] names, Rect[] rects, bool[] main)
        {
            streetNames = names;
            streetRects = rects;
            streetMain = main;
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
            if (FullMapOpen)
            {
                Navigate(kb);
                if (lastView.width > 0f) PlaceWaypoint(Mouse.current);
                UpdateRoute();
            }
        }

        /// <summary>Rueda o +/−: zoom hacia el ratón; arrastrar, WASD o flechas: mover; Espacio: volver al jugador.</summary>
        void Navigate(Keyboard kb)
        {
            if (lastView.width <= 0f) return;
            float dt = Time.unscaledDeltaTime;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            float zoomStep = 0f;
            if (mouse != null) zoomStep += Mathf.Sign(mouse.scroll.ReadValue().y) * (Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f ? 1f : 0f) * 0.15f;
            if (kb != null)
            {
                if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed) zoomStep += 1.5f * dt;
                if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed) zoomStep -= 1.5f * dt;
            }
            if (pad != null) zoomStep += (pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue()) * 1.5f * dt;
            if (Mathf.Abs(zoomStep) > 0f)
            {
                float next = Mathf.Clamp(zoom * Mathf.Exp(zoomStep * 1.6f), MapMath.MinZoom, MapMath.MaxZoom);
                var anchor = lastView.center;
                if (mouse != null)
                {
                    var m = mouse.position.ReadValue();
                    var gui = new Vector2(m.x, Screen.height - m.y);
                    if (lastView.Contains(gui)) anchor = gui;
                }
                var area = MapMath.Zoomed(lastFit, lastView, zoom, centerUv);
                centerUv = MapMath.CenterKeeping(lastFit, lastView, next, MapMath.FromScreen(anchor, area), anchor);
                zoom = next;
            }
            // Mover: en píxeles de pantalla, pasados a la textura con el tamaño del mapa a este zoom.
            var size = new Vector2(lastFit.width * zoom, lastFit.height * zoom);
            var pan = Vector2.zero;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                var d = mouse.delta.ReadValue();
                pan += new Vector2(-d.x, -d.y);
            }
            if (kb != null)
            {
                var k = new Vector2((kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f),
                                    (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f));
                pan += k * 700f * dt;
                if (kb.spaceKey.wasPressedThisFrame) CenterOnPlayer();
            }
            if (pad != null) pan += pad.leftStick.ReadValue() * 700f * dt;
            if (pan != Vector2.zero) centerUv += new Vector2(pan.x / size.x, pan.y / size.y);
            ClampCenter();
        }

        void ClampCenter()
        {
            if (lastView.width <= 0f) return;
            // Lo que se ve no se sale del mapa: el centro, a media vista de los bordes.
            float hw = Mathf.Min(0.5f, lastView.width / (lastFit.width * zoom) / 2f), hh = Mathf.Min(0.5f, lastView.height / (lastFit.height * zoom) / 2f);
            centerUv = new Vector2(Mathf.Clamp(centerUv.x, hw, 1f - hw), Mathf.Clamp(centerUv.y, hh, 1f - hh));
        }

        void CenterOnPlayer() => centerUv = frame.ToUv(transform.position);

        /// <summary>La marca que pone el jugador con clic derecho en el mapa grande (x, z del mundo), o null.</summary>
        public Vector2? Waypoint { get; private set; }

        /// <summary>Clic derecho en ese punto del mundo: pone la marca o, encima de la que hay, la quita.</summary>
        public void ClickWaypoint(Vector3 world) => Waypoint = MapMath.ToggleWaypoint(Waypoint, new Vector2(world.x, world.z));

        TrafficNetwork streets;
        RouteMath.Edge[] streetEdges;
        List<int> route;
        int routeStart = -1, routeGoal = -1;
        float routeMeters;

        /// <summary>Los nodos de calle de la ruta hasta la marca (por la red del tráfico), o null.</summary>
        public IReadOnlyList<int> Route => route;

        /// <summary>
        /// Recalcula la ruta hasta la marca si ha cambiado el nodo de calle más cercano al jugador o a la marca. Los nodos
        /// de la autopista hundida (por debajo de <see cref="SunkenRoadY"/>) solo cuentan si el jugador está abajo.
        /// </summary>
        public void UpdateRoute()
        {
            if (Waypoint is not { } mark) { route = null; routeStart = routeGoal = -1; return; }
            if (!streets) streets = FindFirstObjectByType<TrafficNetwork>();
            if (!streets || streets.NodeCount == 0) return;
            if (streetEdges == null)
            {
                var lanes = streets.Lanes;
                streetEdges = new RouteMath.Edge[lanes.Count];
                for (int i = 0; i < lanes.Count; i++) streetEdges[i] = new RouteMath.Edge(lanes[i].Data.From, lanes[i].Data.To, lanes[i].Length);
            }
            var me = transform.position;
            bool below = me.y < SunkenRoadY;
            int start = NearestNode(new Vector2(me.x, me.z), below), goal = NearestNode(mark, false);
            if (start == routeStart && goal == routeGoal) return;
            routeStart = start;
            routeGoal = goal;
            route = RouteMath.ShortestPath(streets.NodeCount, streetEdges, start, goal);
            // Si ya vas hacia el segundo cruce, no se vuelve atrás hasta el primero.
            if (route is { Count: >= 2 } && RouteMath.SkipFirst(XZ(me), XZ(streets.Node(route[0])), XZ(streets.Node(route[1])))) route.RemoveAt(0);
            routeMeters = 0f;
            if (route != null)
                for (int i = 1; i < route.Count; i++) routeMeters += Vector3.Distance(streets.Node(route[i - 1]), streets.Node(route[i]));
        }

        const float SunkenRoadY = -3f;

        static Vector2 XZ(Vector3 v) => new(v.x, v.z);

        /// <summary>Metros hasta la marca: por la ruta (con el trozo hasta el primer cruce y del último a la marca) o, sin ruta, en línea recta.</summary>
        float RouteMetersTo(Vector2 mark)
        {
            var me = XZ(transform.position);
            if (route == null || route.Count == 0 || !streets) return Vector2.Distance(me, mark);
            return routeMeters + Vector2.Distance(me, XZ(streets.Node(route[0]))) + Vector2.Distance(XZ(streets.Node(route[^1])), mark);
        }

        int NearestNode(Vector2 xz, bool allowSunken)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < streets.NodeCount; i++)
            {
                var n = streets.Node(i);
                if (!allowSunken && n.y < SunkenRoadY) continue;
                float d = (new Vector2(n.x, n.z) - xz).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>La ruta en el mapa: del jugador al primer nodo, por los tramos de calle (con sus curvas) y del último a la marca.</summary>
        void DrawRoute(System.Func<Vector3, Vector2> place, Vector2 mark, float width)
        {
            if (route == null || !streets) return;
            var color = MapBlip.Style(MapIcon.Waypoint).color;
            var last = place(transform.position);
            for (int i = 0; i < route.Count; i++)
            {
                if (i > 0)
                {
                    int lane = streets.LinkBetween(route[i - 1], route[i]);
                    bool reversed = lane < 0;
                    if (reversed) lane = streets.LinkBetween(route[i], route[i - 1]);
                    if (lane >= 0)
                    {
                        var pts = streets.Lanes[lane].Points;
                        for (int k = 0; k < pts.Length; k++)
                        {
                            var p = place(pts[reversed ? pts.Length - 1 - k : k]);
                            Segment(last, p, width, color);
                            last = p;
                        }
                    }
                }
                var node = place(streets.Node(route[i]));
                Segment(last, node, width, color);
                last = node;
            }
            Segment(last, place(new Vector3(mark.x, 0f, mark.y)), width, color);
        }

        static void Segment(Vector2 a, Vector2 b, float width, Color color)
        {
            var d = b - a;
            float length = d.magnitude;
            if (length < 0.5f) return;
            var matrix = GUI.matrix;
            var old = GUI.color;
            GUI.color = color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.DrawTexture(new Rect(a.x, a.y - width / 2f, length + width / 2f, width), Texture2D.whiteTexture);
            GUI.matrix = matrix;
            GUI.color = old;
        }

        Vector2 rightPressAt;
        float rightDragged;

        /// <summary>Un clic derecho sin arrastrar (arrastrar mueve el mapa) dentro de la vista pone o quita la marca.</summary>
        void PlaceWaypoint(Mouse mouse)
        {
            if (mouse == null) return;
            var m = mouse.position.ReadValue();
            var gui = new Vector2(m.x, Screen.height - m.y);
            if (mouse.rightButton.wasPressedThisFrame)
            {
                rightPressAt = gui;
                rightDragged = 0f;
            }
            if (mouse.rightButton.isPressed) rightDragged = Mathf.Max(rightDragged, Vector2.Distance(gui, rightPressAt));
            if (!mouse.rightButton.wasReleasedThisFrame || rightDragged > 6f || !lastView.Contains(gui)) return;
            var area = MapMath.Zoomed(lastFit, lastView, zoom, centerUv);
            ClickWaypoint(frame.ToWorld(MapMath.FromScreen(gui, area)));
        }

        /// <summary>Abre o cierra el mapa grande (M; también para los tests).</summary>
        public void SetFullMap(bool open)
        {
            if (open && !FullMapOpen)
            {
                // Al abrir: cerca y centrado en el jugador.
                zoom = 2.5f;
                CenterOnPlayer();
                ClampCenter();
            }
            FullMapOpen = open;
            GameUi.MenuOpen = open;
            Time.timeScale = open ? fullMapSlowMotion : 1f;
        }

        // ---------- Texturas hechas en el momento ----------

        /// <summary>Un píxel cada 4 m con el color del grupo dueño de esa zona (transparente si es de nadie); en disputa, a rayas.</summary>
        static Texture2D BuildTerritories(MapFrame frame)
        {
            int w = Mathf.CeilToInt(frame.Size.x / 2f), h = Mathf.CeilToInt(frame.Size.y / 2f);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var world = frame.ToWorld(new Vector2((x + 0.5f) / w, (y + 0.5f) / h));
                    var c = FactionCatalog.MapColor(FactionCatalog.TerritoryAt(world));
                    if (FactionCatalog.IsDisputed(world)) c = (x + y) % 6 < 3 ? new Color(0.9f, 0.15f, 0.15f, 1f) : Color.clear;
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
            UiTheme.Use();
            GUI.matrix = Matrix4x4.identity; // el mapa va en píxeles de pantalla (el ratón también)
            if (Event.current.type != EventType.Repaint) return;
            if (FullMapOpen) DrawFullMap();
        }

        void DrawFullMap()
        {
            float sw = Screen.width, sh = Screen.height;
            Fill(new Rect(0, 0, sw, sh), new Color(0.03f, 0.03f, 0.04f, 0.94f));
            var view = new Rect(20f, 50f, sw - 380f, sh - 70f);
            var fit = MapMath.FitMap(frame, view);
            if (lastView != view || lastFit != fit)
            {
                lastView = view;
                lastFit = fit;
                ClampCenter();
            }
            var full = MapMath.Zoomed(fit, view, zoom, centerUv);
            Label(new Rect(20f, 12f, 600f, 30f), "MAPA", 22, Color.white, Color.clear, TextAnchor.MiddleLeft);
            Label(new Rect(110f, 12f, view.width - 90f, 30f), $"zoom {zoom:0.0}×  ·  rueda o +/−: acercar  ·  arrastrar o WASD: mover  ·  Espacio: tú", 12, new Color(0.75f, 0.75f, 0.78f), Color.clear, TextAnchor.MiddleLeft);

            // Todo lo del mapa, recortado a la vista (las coordenadas de dentro empiezan en la esquina de la vista).
            GUI.BeginGroup(view);
            var area = new Rect(full.x - view.x, full.y - view.y, full.width, full.height);
            Fill(new Rect(area.x - 2f, area.y - 2f, area.width + 4f, area.height + 4f), new Color(0f, 0f, 0f, 0.8f));
            var old = GUI.color;
            var weather = WeatherSystem.Instance;
            GUI.color = MapMath.DaylightTint(weather ? weather.LastLook.Daylight : 1f); // de noche, el mapa a oscuras
            if (map) GUI.DrawTexture(area, map);
            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTexture(area, territories);
            GUI.color = old;

            Vector2 Place(Vector3 w) => MapMath.ToScreen(frame.ToUv(w), area);
            float metersToPx = area.width / frame.Size.x;

            // La ruta va debajo de los nombres de calle y de los iconos.
            if (Waypoint is { } routeMark) DrawRoute(Place, routeMark, Mathf.Clamp(3f * zoom, 3f, 6f));
            DrawStreetNames(Place, metersToPx, view.size);

            // Nombres de los territorios: uno por grupo, en su trozo más grande.
            var biggest = new System.Collections.Generic.Dictionary<Faction, Rect>();
            foreach (var (f, rect) in FactionCatalog.Territories)
                if (!biggest.TryGetValue(f, out var b) || rect.width * rect.height > b.width * b.height) biggest[f] = rect;
            foreach (var (f, rect) in biggest)
            {
                var c = Place(new Vector3(rect.center.x, 0f, rect.center.y));
                var col = FactionCatalog.MapColor(f);
                Label(new Rect(c.x - 100f, c.y - 34f, 200f, 22f), FactionCatalog.Name(f).ToUpperInvariant(), 14, Color.Lerp(col, Color.white, 0.5f), new Color(0f, 0f, 0f, 0.6f));
            }

            var wanted = WantedSystem.Instance;
            if (wanted && wanted.Level > 0 && !wanted.SeenRecently)
            {
                var c = Place(wanted.LastKnown);
                float px = PoliceMath.SearchRadius(wanted.Level) * metersToPx;
                var oldC = GUI.color;
                GUI.color = new Color(1f, 0.25f, 0.25f, 0.9f);
                GUI.DrawTexture(new Rect(c.x - px, c.y - px, px * 2f, px * 2f), ring);
                GUI.color = oldC;
            }
            float iconSize = Mathf.Lerp(16f, 22f, Mathf.InverseLerp(1f, 4f, zoom));
            foreach (var b in MapBlip.All)
                if (b) Icon(Place(b.transform.position), b.Icon, iconSize);
            // Las esquinas (TurfSystem): del color de su dueño; las tuyas, verdes; las atacadas, parpadeando.
            if (TurfSystem.Instance)
                foreach (var c in TurfSystem.Instance.Corners)
                {
                    if (c.UnderAttack && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f) continue;
                    var color = c.Owner == FactionCatalog.PlayerFaction ? new Color(0.35f, 1f, 0.4f) : FactionCatalog.MapColor(c.Owner);
                    Icon(Place(c.Position), MapIcon.Corner, iconSize - 2f, color);
                }
            // Trap houses descubiertas, con el color de su estado (2026-12-01).
            foreach (var h in TrapHouse.All)
            {
                if (!h || !h.Discovered) continue;
                var color = h.State switch
                {
                    TrapState.Looted => new Color(0.55f, 0.55f, 0.55f),
                    TrapState.Recovering => new Color(1f, 0.7f, 0.25f),
                    _ => new Color(0.95f, 0.3f, 0.25f),
                };
                var pos = Place(h.EntrancePosition);
                Icon(pos, MapIcon.TrapHouse, iconSize, color);
                Label(new Rect(pos.x - 90f, pos.y + iconSize / 2f + 2f, 180f, 16f), $"{h.DisplayName} {TrapHouseMath.Stars(h.Tier)}", 11, Color.Lerp(color, Color.white, 0.4f), new Color(0f, 0f, 0f, 0.55f));
            }
            if (wanted && wanted.Level > 0) DrawPolice((w, _) => Place(w), 8f);
            if (Waypoint is { } mark)
            {
                var p = Place(new Vector3(mark.x, 0f, mark.y));
                Icon(p, MapIcon.Waypoint, iconSize + 4f);
                float meters = RouteMetersTo(mark);
                Label(new Rect(p.x - 60f, p.y + iconSize / 2f + 4f, 120f, 16f), $"{meters:0} m", 11, Color.white, new Color(0f, 0f, 0f, 0.6f));
            }
            var me = Place(transform.position);
            Dot(me, 34f, new Color(1f, 1f, 1f, 0.18f + 0.12f * Mathf.Sin(Time.unscaledTime * 4f)));
            Arrow(me, transform.eulerAngles.y, 24f);
            GUI.EndGroup();
            // Marco de la vista.
            Fill(new Rect(view.x, view.y, view.width, 1f), new Color(1f, 1f, 1f, 0.12f));
            Fill(new Rect(view.x, view.yMax - 1f, view.width, 1f), new Color(1f, 1f, 1f, 0.12f));

            // Leyenda.
            float x = sw - 345f, y = 60f;
            Label(new Rect(x, y, 280f, 24f), "LEYENDA", 16, Color.white, Color.clear, TextAnchor.MiddleLeft);
            Fill(new Rect(x, y + 26f, 325f, 2f), UiTheme.Accent);
            y += 34f;
            foreach (MapIcon icon in System.Enum.GetValues(typeof(MapIcon)))
            {
                Icon(new Vector2(x + 10f, y + 10f), icon, 16f);
                Label(new Rect(x + 26f, y, 310f, 20f), MapBlip.Legend(icon), 12, Color.white, Color.clear, TextAnchor.MiddleLeft);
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

        /// <summary>
        /// Nombres de las calles, a lo largo de cada una. Las principales siempre; las de barrio, desde zoom 1.6. Un
        /// mismo nombre no se repite a menos de 150 m (calles partidas en trozos).
        /// </summary>
        void DrawStreetNames(System.Func<Vector3, Vector2> place, float metersToPx, Vector2 viewSize)
        {
            if (streetNames == null) return;
            var placed = new System.Collections.Generic.List<(string, Vector2)>();
            for (int i = 0; i < streetNames.Length && i < streetRects.Length; i++)
            {
                bool main = streetMain != null && i < streetMain.Length && streetMain[i];
                if (!main && zoom < 1.6f) continue;
                var r = streetRects[i];
                bool alongX = r.width >= r.height;
                float length = (alongX ? r.width : r.height) * metersToPx;
                int size = main ? 13 : 11;
                var name = streetNames[i];
                float textW = name.Length * size * 0.62f + 10f;
                if (length < textW + 20f) continue;
                var c = new Vector2(r.center.x, r.center.y);
                bool near = false;
                foreach (var (n, p) in placed)
                    if (n == name && (p - c).magnitude < 150f) near = true;
                if (near) continue;
                var at = place(new Vector3(c.x, 0f, c.y));
                // Girado, el recorte del grupo no vale: lo que no cabe entero en la vista no se rotula.
                float halfX = (alongX ? textW : 18f) / 2f, halfY = (alongX ? 18f : textW) / 2f;
                if (at.x - halfX < 0f || at.y - halfY < 0f || at.x + halfX > viewSize.x || at.y + halfY > viewSize.y) continue;
                placed.Add((name, c));
                var matrix = GUI.matrix;
                if (!alongX) GUIUtility.RotateAroundPivot(-90f, at);
                var rect = new Rect(at.x - textW / 2f, at.y - 9f, textW, 18f);
                Fill(rect, new Color(0.05f, 0.05f, 0.06f, main ? 0.72f : 0.6f));
                Label(rect, name, size, main ? new Color(1f, 0.85f, 0.55f) : new Color(0.92f, 0.92f, 0.92f), Color.clear);
                GUI.matrix = matrix;
            }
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
