using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace GTAChiraq
{
    /// <summary>
    /// Menú de pausa con las opciones del juego (2026-12-02, petición del usuario). Esc (o Start en el mando) lo abre si no
    /// hay otro menú abierto; para el tiempo y suelta el ratón. Pestañas: Gráficos, Sonido, Control e Interfaz; cada cambio
    /// se aplica en el momento y se guarda (<see cref="GameSettings"/>). Se crea solo en cuanto hay una escena con
    /// <see cref="PlayerHud"/> (no hace falta regenerar la escena).
    /// <para>La escala de render, las sombras y el antialiasing son del asset de URP: en el editor, al salir de Play se
    /// devuelven a como estaban, para no cambiar el asset del proyecto.</para>
    /// </summary>
    [DefaultExecutionOrder(-200)] // lee Esc antes que el mapa y los paneles, que también lo usan
    public sealed class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }
        public bool IsOpen { get; private set; }

        enum Tab { Graphics, Sound, Controls, Interface }
        Tab tab;
        float timeScaleBefore = 1f;
        GameSettings settings;
        Resolution[] resolutions;

        // Lo que tenía el asset de URP al empezar (se devuelve al salir).
        UniversalRenderPipelineAsset urp;
        float urpScale, urpShadow;
        int urpMsaa;
        public static readonly int[] MsaaChoices = { 1, 2, 4 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure();

        static void Ensure()
        {
            if (Instance || !Object.FindAnyObjectByType<PlayerHud>()) return;
            new GameObject("MenuPausa").AddComponent<PauseMenu>();
        }

        void Awake()
        {
            Instance = this;
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp)
            {
                urpScale = urp.renderScale;
                urpShadow = urp.shadowDistance;
                urpMsaa = urp.msaaSampleCount;
            }
            settings = GameSettings.Current.Clone();
            if (!GameSettings.Off) Apply(settings, resolutionToo: true);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (IsOpen) Close();
            RestoreUrp();
        }

        void OnApplicationQuit() => RestoreUrp();

        void RestoreUrp()
        {
            if (!urp) return;
            urp.renderScale = urpScale;
            urp.shadowDistance = urpShadow;
            urp.msaaSampleCount = urpMsaa;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool start = pad != null && pad.startButton.wasPressedThisFrame;
            if (IsOpen)
            {
                if (esc || start)
                {
                    Close();
                    GameUi.EscapeHandledFrame = Time.frameCount;
                }
            }
            else if ((esc || start) && !GameUi.MenuOpen)
            {
                Open();
                GameUi.EscapeHandledFrame = Time.frameCount;
            }
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            GameUi.MenuOpen = true;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            settings = GameSettings.Current.Clone();
            resolutions = Screen.resolutions;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GameUi.MenuOpen = false;
            Time.timeScale = timeScaleBefore <= 0f ? 1f : timeScaleBefore;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <summary>Aplica unas opciones (también al empezar).</summary>
        public void Apply(GameSettings s, bool resolutionToo)
        {
            s.Clamp();
            if (s.Quality >= 0 && s.Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != s.Quality)
                QualitySettings.SetQualityLevel(s.Quality, true);
            QualitySettings.vSyncCount = s.VSync ? 1 : 0;
            Application.targetFrameRate = s.VSync ? -1 : s.MaxFps == 0 ? -1 : s.MaxFps;
            if (urp)
            {
                urp.renderScale = s.RenderScale;
                urp.shadowDistance = GameSettings.ShadowDistances[s.Shadows];
                if (s.Msaa >= 0) urp.msaaSampleCount = MsaaChoices[Mathf.Clamp(s.Msaa, 0, MsaaChoices.Length - 1)];
            }
            AudioListener.volume = s.MasterVolume;
            if (resolutionToo && !Application.isEditor)
            {
                var mode = s.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                if (s.ResolutionW > 0 && s.ResolutionH > 0) Screen.SetResolution(s.ResolutionW, s.ResolutionH, mode);
                else Screen.fullScreenMode = mode;
            }
        }

        void Changed(bool resolution = false)
        {
            GameSettings.Save(settings.Clone());
            Apply(settings, resolution);
        }

        // ---------- Dibujo ----------

        static readonly string[] QualityNames = { "Muy bajo", "Bajo", "Medio", "Alto", "Muy alto", "Ultra" };
        GUIStyle rowLabel, valueStyle, tabStyle, titleStyle, hintStyle;

        void OnGUI()
        {
            if (!IsOpen) return;
            UiTheme.Use();
            var old = GUI.matrix;
            float k = UiTheme.HudScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            try { Draw(); }
            finally { GUI.matrix = old; }
        }

        void Draw()
        {
            rowLabel ??= new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
            valueStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            tabStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 15, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(18, 10, 0, 0) };
            titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
            hintStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = UiTheme.Dim } };
            float sw = UiTheme.ScreenW, sh = UiTheme.ScreenH;
            UiTheme.Fill(new Rect(0, 0, sw, sh), new Color(0.02f, 0.02f, 0.03f, 0.78f));

            float w = 900f, h = 600f;
            var panel = new Rect((sw - w) / 2f, (sh - h) / 2f, w, h);
            UiTheme.Outlined(new Rect(panel.x, panel.y - 58f, 400f, 50f), "PAUSA", titleStyle, Color.white, 2f);
            UiTheme.Fill(new Rect(panel.x, panel.y - 8f, 120f, 4f), UiTheme.Accent);
            UiTheme.Panel(panel);

            // Columna izquierda: pestañas y acciones.
            float x = panel.x + 20f, y = panel.y + 26f, tw = 220f;
            if (GUI.Button(new Rect(x, y, tw, 44f), "▶  Continuar", tabStyle)) { Close(); return; }
            y += 64f;
            TabButton(new Rect(x, y, tw, 40f), Tab.Graphics, "Gráficos"); y += 46f;
            TabButton(new Rect(x, y, tw, 40f), Tab.Sound, "Sonido"); y += 46f;
            TabButton(new Rect(x, y, tw, 40f), Tab.Controls, "Control"); y += 46f;
            TabButton(new Rect(x, y, tw, 40f), Tab.Interface, "Interfaz"); y += 46f;
            if (GUI.Button(new Rect(x, panel.yMax - 120f, tw, 40f), "Valores de fábrica", tabStyle))
            {
                var fresh = new GameSettings();
                settings = fresh;
                Changed(resolution: true);
            }
            if (GUI.Button(new Rect(x, panel.yMax - 66f, tw, 44f), "Salir del juego", tabStyle)) Quit();
            UiTheme.Fill(new Rect(panel.x + tw + 40f, panel.y + 20f, 1f, h - 40f), new Color(1f, 1f, 1f, 0.1f));

            // Derecha: las opciones de la pestaña.
            var area = new Rect(panel.x + tw + 64f, panel.y + 26f, w - tw - 92f, h - 52f);
            row = 0;
            rowArea = area;
            switch (tab)
            {
                case Tab.Graphics: DrawGraphics(); break;
                case Tab.Sound: DrawSound(); break;
                case Tab.Controls: DrawControls(); break;
                default: DrawInterface(); break;
            }
            UiTheme.Outlined(new Rect(panel.x, panel.yMax + 10f, w, 20f), "Esc: volver al juego  ·  los cambios se guardan solos", new GUIStyle(hintStyle) { alignment = TextAnchor.MiddleCenter }, UiTheme.Dim, 1f);
        }

        void TabButton(Rect r, Tab t, string text)
        {
            bool on = tab == t;
            if (on) UiTheme.Fill(new Rect(r.x - 6f, r.y + 6f, 4f, r.height - 12f), UiTheme.Accent);
            if (GUI.Toggle(r, on, text, tabStyle) && !on) tab = t;
        }

        int row;
        Rect rowArea;

        Rect NextRow(string label, string hint = null)
        {
            var r = new Rect(rowArea.x, rowArea.y + row * 52f, rowArea.width, 44f);
            row++;
            if (row % 2 == 0) UiTheme.Fill(new Rect(r.x - 10f, r.y - 2f, r.width + 20f, r.height + 4f), new Color(1f, 1f, 1f, 0.025f));
            GUI.Label(new Rect(r.x, r.y, 250f, hint != null ? 26f : r.height), label, rowLabel);
            if (hint != null) GUI.Label(new Rect(r.x, r.y + 22f, 260f, 22f), hint, hintStyle);
            return new Rect(r.x + 270f, r.y + 6f, r.width - 270f, 32f);
        }

        /// <summary>Elegir entre valores con ‹ y ›. Devuelve el índice nuevo.</summary>
        int Choice(Rect r, int index, string[] names)
        {
            if (GUI.Button(new Rect(r.x, r.y, 38f, r.height), "‹")) index = (index - 1 + names.Length) % names.Length;
            GUI.Label(new Rect(r.x + 42f, r.y, r.width - 84f, r.height), names[Mathf.Clamp(index, 0, names.Length - 1)], valueStyle);
            if (GUI.Button(new Rect(r.xMax - 38f, r.y, 38f, r.height), "›")) index = (index + 1) % names.Length;
            return index;
        }

        bool Switch(Rect r, bool value)
        {
            var half = new Rect(r.x, r.y, (r.width - 6f) / 2f, r.height);
            if (GUI.Toggle(half, !value, "No")) value = false;
            if (GUI.Toggle(new Rect(half.xMax + 6f, r.y, half.width, r.height), value, "Sí")) value = true;
            return value;
        }

        float Slider(Rect r, float value, float min, float max, string text)
        {
            var bar = new Rect(r.x, r.y + r.height / 2f - 4f, r.width - 90f, 8f);
            UiTheme.Fill(bar, new Color(1f, 1f, 1f, 0.1f));
            UiTheme.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.InverseLerp(min, max, value), bar.height), UiTheme.Accent);
            float v = GUI.HorizontalSlider(new Rect(bar.x, r.y + 6f, bar.width, r.height - 12f), value, min, max, GUIStyle.none, GUI.skin.horizontalSliderThumb);
            GUI.Label(new Rect(r.xMax - 80f, r.y, 80f, r.height), text, valueStyle);
            return v;
        }

        void DrawGraphics()
        {
            int q = settings.Quality < 0 ? QualitySettings.GetQualityLevel() : settings.Quality;
            var names = new string[QualitySettings.names.Length];
            for (int i = 0; i < names.Length; i++) names[i] = i < QualityNames.Length ? QualityNames[i] : QualitySettings.names[i];
            int nq = Choice(NextRow("Detalle", "texturas, distancia de detalle"), q, names);
            if (nq != q) { settings.Quality = nq; Changed(); }

            float scale = Slider(NextRow("Resolución de render", "menos = más FPS, más borroso"), settings.RenderScale, 0.5f, 1f, $"{Mathf.RoundToInt(settings.RenderScale * 100f)} %");
            scale = Mathf.Round(scale * 20f) / 20f;
            if (!Mathf.Approximately(scale, settings.RenderScale)) { settings.RenderScale = scale; Changed(); }

            int sh = Choice(NextRow("Sombras"), settings.Shadows, GameSettings.ShadowNames);
            if (sh != settings.Shadows) { settings.Shadows = sh; Changed(); }

            int curAa = settings.Msaa >= 0 ? settings.Msaa : Mathf.Max(0, System.Array.IndexOf(MsaaChoices, urp ? urp.msaaSampleCount : 1));
            int aa = Choice(NextRow("Antialiasing", "bordes suaves (MSAA)"), curAa, new[] { "No", "2×", "4×" });
            if (aa != curAa) { settings.Msaa = aa; Changed(); }

            bool vs = Switch(NextRow("Sincronización vertical"), settings.VSync);
            if (vs != settings.VSync) { settings.VSync = vs; Changed(); }

            if (!settings.VSync)
            {
                var fpsNames = System.Array.ConvertAll(GameSettings.FpsChoices, f => f == 0 ? "Sin límite" : f + " FPS");
                int fi = System.Array.IndexOf(GameSettings.FpsChoices, settings.MaxFps);
                int nf = Choice(NextRow("Límite de FPS"), Mathf.Max(0, fi), fpsNames);
                if (nf != fi) { settings.MaxFps = GameSettings.FpsChoices[nf]; Changed(); }
            }

            bool fs = Switch(NextRow("Pantalla completa", Application.isEditor ? "en el editor no cambia" : null), settings.Fullscreen);
            if (fs != settings.Fullscreen) { settings.Fullscreen = fs; Changed(resolution: true); }

            if (resolutions != null && resolutions.Length > 0)
            {
                var list = new List<string>();
                var sizes = new List<Vector2Int>();
                foreach (var res in resolutions)
                {
                    var v = new Vector2Int(res.width, res.height);
                    if (sizes.Contains(v)) continue;
                    sizes.Add(v);
                    list.Add($"{res.width} × {res.height}");
                }
                var cur = settings.ResolutionW > 0 ? new Vector2Int(settings.ResolutionW, settings.ResolutionH) : new Vector2Int(Screen.width, Screen.height);
                int ri = Mathf.Max(0, sizes.IndexOf(cur));
                if (sizes.IndexOf(cur) < 0) ri = sizes.Count - 1;
                int nr = Choice(NextRow("Resolución de pantalla"), ri, list.ToArray());
                if (nr != ri) { settings.ResolutionW = sizes[nr].x; settings.ResolutionH = sizes[nr].y; Changed(resolution: true); }
            }
        }

        void DrawSound()
        {
            float v = Slider(NextRow("Volumen general"), settings.MasterVolume, 0f, 1f, $"{Mathf.RoundToInt(settings.MasterVolume * 100f)} %");
            if (Mathf.Abs(v - settings.MasterVolume) > 0.004f) { settings.MasterVolume = v; Changed(); }
            float r = Slider(NextRow("Radio del coche"), settings.RadioVolume, 0f, 1f, $"{Mathf.RoundToInt(settings.RadioVolume * 100f)} %");
            if (Mathf.Abs(r - settings.RadioVolume) > 0.004f) { settings.RadioVolume = r; Changed(); }
        }

        void DrawControls()
        {
            float m = Slider(NextRow("Sensibilidad del ratón"), settings.MouseSensitivity, 0.2f, 3f, $"{settings.MouseSensitivity:0.00}×");
            if (Mathf.Abs(m - settings.MouseSensitivity) > 0.004f) { settings.MouseSensitivity = Mathf.Round(m * 20f) / 20f; Changed(); }
            float s = Slider(NextRow("Sensibilidad del mando"), settings.StickSensitivity, 0.2f, 3f, $"{settings.StickSensitivity:0.00}×");
            if (Mathf.Abs(s - settings.StickSensitivity) > 0.004f) { settings.StickSensitivity = Mathf.Round(s * 20f) / 20f; Changed(); }
            bool inv = Switch(NextRow("Invertir eje vertical"), settings.InvertY);
            if (inv != settings.InvertY) { settings.InvertY = inv; Changed(); }
            float f = Slider(NextRow("Campo de visión", "a pie y en coche"), settings.FovOffset, -10f, 15f, settings.FovOffset >= 0f ? $"+{settings.FovOffset:0}°" : $"{settings.FovOffset:0}°");
            f = Mathf.Round(f);
            if (!Mathf.Approximately(f, settings.FovOffset)) { settings.FovOffset = f; Changed(); }
        }

        void DrawInterface()
        {
            float h = Slider(NextRow("Tamaño del HUD"), settings.HudSize, 0.75f, 1.4f, $"{Mathf.RoundToInt(settings.HudSize * 100f)} %");
            h = Mathf.Round(h * 20f) / 20f;
            if (!Mathf.Approximately(h, settings.HudSize)) { settings.HudSize = h; Changed(); }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
