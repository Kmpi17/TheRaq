using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Estilo común de toda la interfaz OnGUI (2026-12-01, petición del usuario: «mejorar los diseños del HUD»): desde el
    /// 2026-12-14 con las letras, los colores y la chapa de «Bajo las vías» (<see cref="UiKit"/>), una franja del naranja
    /// de las farolas de sodio como acento, botones planos que se encienden al pasar el ratón, textos con sombra para leerse sobre la nieve y
    /// avisos de tecla con la tecla dibujada (<see cref="Prompt"/>). Cada <c>OnGUI</c> empieza con <see cref="Use"/>, que
    /// pone la piel; así los paneles viejos cambian solos sin tocar su código.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color Accent = UiKit.Sodium;
        public static readonly Color PanelColor = UiKit.Tunnel.Alpha(0.95f);
        public static readonly Color PanelEdge = UiKit.SteelLight;
        public static readonly Color TextColor = UiKit.Snow;
        public static readonly Color Dim = UiKit.Ash;
        public static readonly Color Money = UiKit.Money;
        public static readonly Color Danger = UiKit.Brick;
        public static readonly Color Armor = UiKit.Badge;
        public static readonly Color Stamina = UiKit.Energy;

        static GUISkin skin;
        static Texture2D panelTex, buttonTex, buttonHoverTex, buttonActiveTex, fieldTex;
        static GUIStyle shadowLabel, keyCap, small, header, title;

        /// <summary>Pone la piel del juego (llamarlo al principio de cada OnGUI).</summary>
        public static void Use()
        {
            if (!skin) Build();
            GUI.skin = skin;
            float k = HudScale * PanelScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
        }

        /// <summary>La letra de la interfaz es estrecha: los paneles OnGUI se dibujan algo más grandes para leerla igual de bien.</summary>
        const float PanelScale = 1.2f;

        /// <summary>Un panel más alto que la pantalla (el armario lleno) se dibuja entero, encogido. Llamarlo antes de colocarlo.</summary>
        public static void Fit(float height)
        {
            float k = Screen.height / (height + 24f);
            if (k < GUI.matrix.m00) GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
        }

        public static GUIStyle Small => Ensure(ref small, () => new GUIStyle(skin.label) { fontSize = 15, wordWrap = true });
        public static GUIStyle Header => Ensure(ref header, () => new GUIStyle(skin.label) { fontSize = 18, clipping = TextClipping.Overflow, font = UiKit.LegacyFont(UiKit.Face.Button), normal = { textColor = Accent } });
        public static GUIStyle TitleStyle => Ensure(ref title, () => new GUIStyle(skin.label) { fontSize = 26, clipping = TextClipping.Overflow, wordWrap = false, font = UiKit.LegacyFont(UiKit.Face.Title) });

        static GUIStyle Ensure(ref GUIStyle s, System.Func<GUIStyle> make)
        {
            if (!skin) Build();
            return s ??= make();
        }

        static void Build()
        {
            skin = Object.Instantiate(GUI.skin);
            skin.name = "GTAChiraq";
            skin.font = UiKit.LegacyFont(UiKit.Face.Body);
            var bold = UiKit.LegacyFont(UiKit.Face.Button);
            panelTex = Chamfered(PanelColor, PanelEdge, 11);
            buttonTex = Chamfered(UiKit.Steel, UiKit.Steel, 5);
            buttonHoverTex = Chamfered(UiKit.SteelLight, Accent, 5);
            buttonActiveTex = Chamfered(Accent, Accent, 5);
            fieldTex = Chamfered(UiKit.Asphalt, UiKit.SteelLight, 4);

            var border = new RectOffset(13, 13, 13, 13);
            skin.box = new GUIStyle(skin.box) { normal = { background = panelTex, textColor = TextColor }, border = border, padding = new RectOffset(10, 10, 8, 8) };
            skin.window = new GUIStyle(skin.box);
            skin.button = new GUIStyle(skin.button)
            {
                normal = { background = buttonTex, textColor = TextColor },
                hover = { background = buttonHoverTex, textColor = Color.white },
                active = { background = buttonActiveTex, textColor = UiKit.Asphalt },
                focused = { background = buttonTex, textColor = TextColor },
                onNormal = { background = buttonActiveTex, textColor = UiKit.Asphalt },
                onHover = { background = buttonActiveTex, textColor = UiKit.Asphalt },
                border = new RectOffset(7, 7, 7, 7),
                font = bold,
                fontSize = 17,
            };
            skin.toggle = new GUIStyle(skin.button);
            skin.textField = new GUIStyle(skin.textField) { normal = { background = fieldTex, textColor = TextColor }, border = new RectOffset(4, 4, 4, 4) };
            skin.label = new GUIStyle(skin.label) { clipping = TextClipping.Overflow, normal = { textColor = TextColor } }; // la letra nueva es más alta: con recorte se comía los rabos
            shadowLabel = new GUIStyle(skin.label);
            keyCap = new GUIStyle(skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { background = Chamfered(UiKit.Snow, UiKit.Snow, 4), textColor = UiKit.Asphalt },
                border = new RectOffset(4, 4, 4, 4),
            };
        }

        /// <summary>
        /// Textura de 32 px de la chapa (esquinas cortadas arriba a la derecha y abajo a la izquierda, con filo), para
        /// estirarla en 9 trozos.
        /// </summary>
        static Texture2D Chamfered(Color fill, Color edge, int cut)
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Distancia al lado más cercano, contando los dos cortes en diagonal.
                float px0 = x + 0.5f, py0 = y + 0.5f;
                float corner = Mathf.Min(px0 + py0 - cut, 2 * n - cut - px0 - py0) * 0.7071f;
                float d = Mathf.Min(Mathf.Min(px0, n - px0), Mathf.Min(Mathf.Min(py0, n - py0), corner));
                var c = d < 1.6f ? edge : fill;
                c.a *= Mathf.Clamp01(d + 0.5f);
                px[y * n + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ---------- Piezas ----------

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Panel con la franja de acento arriba y, si se da, un título.</summary>
        public static void Panel(Rect r, string titleText = null, Color? accent = null)
        {
            Use();
            GUI.Box(r, GUIContent.none);
            Fill(new Rect(r.x + 4, r.y + 1, r.width - 8, 3), accent ?? Accent);
            if (titleText != null) GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 32, 30), titleText, TitleStyle);
        }

        /// <summary>Texto con sombra (se lee sobre el cielo y la nieve).</summary>
        public static void Shadowed(Rect r, string text, GUIStyle style, Color? color = null)
        {
            Use();
            var s = style ?? shadowLabel;
            var old = s.normal.textColor;
            s.normal.textColor = new Color(0f, 0f, 0f, 0.75f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, s);
            s.normal.textColor = color ?? old;
            GUI.Label(r, text, s);
            s.normal.textColor = old;
        }

        /// <summary>Barra con marco y, si se da, un texto encima.</summary>
        public static void Bar(Rect r, float fraction, Color c, string text = null)
        {
            Use();
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0f, 0f, 0f, 0.7f));
            Fill(r, new Color(1f, 1f, 1f, 0.07f));
            float f = Mathf.Clamp01(fraction);
            Fill(new Rect(r.x, r.y, r.width * f, r.height), c);
            Fill(new Rect(r.x, r.y, r.width * f, Mathf.Max(1f, r.height * 0.35f)), new Color(1f, 1f, 1f, 0.18f)); // brillo
            if (text != null)
                Shadowed(new Rect(r.x, r.y - 20, r.width, 18), text, Small);
        }

        /// <summary>Aviso de tecla: la tecla dibujada y el texto, en una píldora centrada en <paramref name="center"/>.</summary>
        public static void Prompt(Vector2 center, string key, string text)
        {
            Use();
            var size = shadowLabel.CalcSize(new GUIContent(text));
            float keyW = key != null ? Mathf.Max(24f, keyCap.CalcSize(new GUIContent(key)).x + 10f) : 0f;
            float w = size.x + keyW + (key != null ? 30f : 22f), h = 32f;
            var r = new Rect(center.x - w / 2f, center.y - h / 2f, w, h);
            GUI.Box(r, GUIContent.none);
            float x = r.x + 10f;
            if (key != null)
            {
                GUI.Label(new Rect(x, r.y + 5, keyW, 22), key, keyCap);
                x += keyW + 8f;
            }
            GUI.Label(new Rect(x, r.y + 6, size.x + 4, 22), text, shadowLabel);
        }

        /// <summary>
        /// Separa un aviso como «F: subir al coche» o «Mantén F: …» en la tecla y el texto, para dibujarlo con
        /// <see cref="Prompt"/>. Si no empieza por una tecla, la tecla es null.
        /// </summary>
        public static (string key, string text) SplitPrompt(string prompt)
        {
            if (string.IsNullOrEmpty(prompt)) return (null, prompt);
            string p = prompt;
            string hold = "";
            if (p.StartsWith("Mantén "))
            {
                hold = "mantén ";
                p = p.Substring(7);
            }
            int colon = p.IndexOf(':');
            if (colon > 0 && colon <= 8 && p.Substring(0, colon).IndexOf(' ') < 0)
                return (p.Substring(0, colon), hold + p.Substring(colon + 1).TrimStart());
            return (null, prompt);
        }

        static GUIStyle bannerStyle, chipStyle, promptText;

        /// <summary>Banda de aviso arriba en el centro (te han reconocido, atraco, mensajes del juego). En una línea.</summary>
        public static void Banner(float centerY, string text, Color color)
        {
            Use();
            bannerStyle ??= new GUIStyle(shadowLabel) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 20, wordWrap = false, clipping = TextClipping.Overflow };
            var size = bannerStyle.CalcSize(new GUIContent(text));
            float sw = ScreenW;
            float w = Mathf.Min(sw - 40f, size.x + 64f), h = 38f;
            var r = new Rect((sw - w) / 2f, centerY - h / 2f, w, h);
            Fill(r, new Color(0.02f, 0.02f, 0.025f, 0.72f));
            Fill(new Rect(r.x, r.yMax - 3f, r.width, 3f), color);
            Outlined(r, text, bannerStyle, color);
        }

        // ---------- HUD (2026-12-02: rediseño, petición del usuario) ----------

        /// <summary>Ancho y alto de la pantalla en las unidades de <see cref="GUI.matrix"/> (el HUD se escala con la resolución). Solo dentro de OnGUI.</summary>
        public static float ScreenW => Screen.width / Mathf.Max(0.01f, GUI.matrix.m00);
        public static float ScreenH => Screen.height / Mathf.Max(0.01f, GUI.matrix.m11);

        /// <summary>Escala del HUD: 1 a 1080 p de alto, entre 0.75 y 2.</summary>
        public static float HudScale => Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);

        /// <summary>Texto con contorno negro (se lee sobre el cielo, la nieve y los edificios).</summary>
        public static void Outlined(Rect r, string text, GUIStyle style, Color color, float thickness = 1.5f)
        {
            Use();
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.85f * color.a);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * thickness, r.y + Mathf.Sin(a) * thickness, r.width, r.height), text, style);
            }
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        /// <summary>Etiqueta de color (barrio, heridas): píldora con el texto. Devuelve su ancho.</summary>
        public static float Chip(Vector2 topLeft, string text, Color color, bool alignRight = false)
        {
            Use();
            chipStyle ??= new GUIStyle(skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            float w = chipStyle.CalcSize(new GUIContent(text)).x + 18f, h = 22f;
            var r = new Rect(alignRight ? topLeft.x - w : topLeft.x, topLeft.y, w, h);
            Fill(r, new Color(0.02f, 0.02f, 0.025f, 0.7f));
            Fill(new Rect(r.x, r.y, 3f, h), color);
            Outlined(new Rect(r.x + 2f, r.y, w - 2f, h), text, chipStyle, color, 1f);
            return w;
        }

        /// <summary>
        /// Aviso con una o varias teclas: «Espacio: saltar  ·  F: subir» sale como dos teclas dibujadas con su texto, en
        /// una píldora centrada en <paramref name="center"/>.
        /// </summary>
        public static void PromptLine(Vector2 center, string hint)
        {
            Use();
            promptText ??= new GUIStyle(skin.label) { fontSize = 18, wordWrap = false, alignment = TextAnchor.MiddleLeft };
            var parts = hint.Split(new[] { "  ·  ", " · " }, System.StringSplitOptions.RemoveEmptyEntries);
            var segs = new (string key, string text, float keyW, float textW)[parts.Length];
            float total = 0f;
            for (int i = 0; i < parts.Length; i++)
            {
                var (key, text) = SplitPrompt(parts[i]);
                float kw = key != null ? Mathf.Max(28f, keyCap.CalcSize(new GUIContent(key)).x + 14f) : 0f;
                float tw = promptText.CalcSize(new GUIContent(text)).x;
                segs[i] = (key, text, kw, tw);
                total += kw + (key != null ? 8f : 0f) + tw + (i > 0 ? 28f : 0f);
            }
            float h = 40f, w = total + 32f;
            var r = new Rect(center.x - w / 2f, center.y - h / 2f, w, h);
            Fill(r, new Color(0.02f, 0.02f, 0.025f, 0.74f));
            Fill(new Rect(r.x, r.yMax - 2f, r.width, 2f), new Color(Accent.r, Accent.g, Accent.b, 0.8f));
            float x = r.x + 16f;
            for (int i = 0; i < segs.Length; i++)
            {
                if (i > 0)
                {
                    Fill(new Rect(x + 13f, r.y + 11f, 1f, h - 22f), new Color(1f, 1f, 1f, 0.25f));
                    x += 28f;
                }
                var (key, text, kw, tw) = segs[i];
                if (key != null)
                {
                    GUI.Label(new Rect(x, r.y + 8f, kw, 24f), key, keyCap);
                    x += kw + 8f;
                }
                GUI.Label(new Rect(x, r.y, tw + 4f, h), text, promptText);
                x += tw;
            }
        }
    }
}
