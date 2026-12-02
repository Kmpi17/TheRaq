using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Estilo común de toda la interfaz OnGUI (2026-12-01, petición del usuario: «mejorar los diseños del HUD»): paneles
    /// oscuros casi opacos con un filo claro y esquinas algo redondeadas, una franja del naranja de las farolas de sodio
    /// como acento, botones planos que se encienden al pasar el ratón, textos con sombra para leerse sobre la nieve y
    /// avisos de tecla con la tecla dibujada (<see cref="Prompt"/>). Cada <c>OnGUI</c> empieza con <see cref="Use"/>, que
    /// pone la piel; así los paneles viejos cambian solos sin tocar su código.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color Accent = new(0.98f, 0.62f, 0.18f);       // sodio
        public static readonly Color PanelColor = new(0.06f, 0.065f, 0.075f, 0.93f);
        public static readonly Color PanelEdge = new(1f, 1f, 1f, 0.09f);
        public static readonly Color TextColor = new(0.93f, 0.93f, 0.9f);
        public static readonly Color Dim = new(0.62f, 0.64f, 0.66f);
        public static readonly Color Money = new(0.48f, 0.92f, 0.45f);
        public static readonly Color Danger = new(0.92f, 0.22f, 0.2f);
        public static readonly Color Armor = new(0.35f, 0.55f, 0.98f);
        public static readonly Color Stamina = new(0.9f, 0.85f, 0.3f);

        static GUISkin skin;
        static Texture2D panelTex, buttonTex, buttonHoverTex, buttonActiveTex, fieldTex;
        static GUIStyle shadowLabel, keyCap, small, header, title;

        /// <summary>Pone la piel del juego (llamarlo al principio de cada OnGUI).</summary>
        public static void Use()
        {
            if (!skin) Build();
            GUI.skin = skin;
        }

        public static GUIStyle Small => Ensure(ref small, () => new GUIStyle(skin.label) { fontSize = 12, wordWrap = true });
        public static GUIStyle Header => Ensure(ref header, () => new GUIStyle(skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = Accent } });
        public static GUIStyle TitleStyle => Ensure(ref title, () => new GUIStyle(skin.label) { fontSize = 21, fontStyle = FontStyle.Bold });

        static GUIStyle Ensure(ref GUIStyle s, System.Func<GUIStyle> make)
        {
            if (!skin) Build();
            return s ??= make();
        }

        static void Build()
        {
            skin = Object.Instantiate(GUI.skin);
            skin.name = "GTAChiraq";
            panelTex = Rounded(PanelColor, PanelEdge, 4);
            buttonTex = Rounded(new Color(0.16f, 0.17f, 0.19f, 0.95f), new Color(1f, 1f, 1f, 0.08f), 3);
            buttonHoverTex = Rounded(new Color(0.24f, 0.22f, 0.19f, 0.98f), new Color(Accent.r, Accent.g, Accent.b, 0.7f), 3);
            buttonActiveTex = Rounded(new Color(Accent.r * 0.55f, Accent.g * 0.55f, Accent.b * 0.55f, 1f), Accent, 3);
            fieldTex = Rounded(new Color(0f, 0f, 0f, 0.5f), new Color(1f, 1f, 1f, 0.1f), 3);

            var border = new RectOffset(5, 5, 5, 5);
            skin.box = new GUIStyle(skin.box) { normal = { background = panelTex, textColor = TextColor }, border = border, padding = new RectOffset(10, 10, 8, 8) };
            skin.window = new GUIStyle(skin.box);
            skin.button = new GUIStyle(skin.button)
            {
                normal = { background = buttonTex, textColor = TextColor },
                hover = { background = buttonHoverTex, textColor = Color.white },
                active = { background = buttonActiveTex, textColor = Color.white },
                focused = { background = buttonTex, textColor = TextColor },
                onNormal = { background = buttonActiveTex, textColor = Color.white },
                onHover = { background = buttonActiveTex, textColor = Color.white },
                border = new RectOffset(4, 4, 4, 4),
                fontSize = 13,
                fontStyle = FontStyle.Bold,
            };
            skin.toggle = new GUIStyle(skin.button);
            skin.textField = new GUIStyle(skin.textField) { normal = { background = fieldTex, textColor = TextColor }, border = new RectOffset(4, 4, 4, 4) };
            skin.label = new GUIStyle(skin.label) { normal = { textColor = TextColor } };
            shadowLabel = new GUIStyle(skin.label);
            keyCap = new GUIStyle(skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { background = Rounded(new Color(0.92f, 0.92f, 0.9f, 0.95f), new Color(0f, 0f, 0f, 0.4f), 3), textColor = new Color(0.08f, 0.08f, 0.09f) },
                border = new RectOffset(4, 4, 4, 4),
            };
        }

        /// <summary>Textura de 16 px con esquinas redondeadas y filo, para estirarla en 9 trozos.</summary>
        static Texture2D Rounded(Color fill, Color edge, int radius)
        {
            const int n = 16;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Distancia al borde redondeado.
                float cx = Mathf.Clamp(x + 0.5f, radius, n - radius), cy = Mathf.Clamp(y + 0.5f, radius, n - radius);
                float d = radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                bool corner = (x + 0.5f < radius || x + 0.5f > n - radius) && (y + 0.5f < radius || y + 0.5f > n - radius);
                float inside = corner ? Mathf.Clamp01(d + 0.5f) : 1f;
                float edgeDist = corner ? d : Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y)) + 0.5f;
                var c = edgeDist < 1.2f ? Color.Lerp(fill, new Color(edge.r, edge.g, edge.b, Mathf.Max(fill.a, edge.a)), edge.a) : fill;
                c.a *= inside;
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
            bannerStyle ??= new GUIStyle(shadowLabel) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 16, wordWrap = false, clipping = TextClipping.Overflow };
            var size = bannerStyle.CalcSize(new GUIContent(text));
            float sw = ScreenW;
            float w = Mathf.Min(sw - 40f, size.x + 64f), h = 38f;
            var r = new Rect((sw - w) / 2f, centerY - h / 2f, w, h);
            Fill(r, new Color(0.02f, 0.02f, 0.025f, 0.72f));
            Fill(new Rect(r.x, r.yMax - 3f, r.width, 3f), color);
            Outlined(r, text, bannerStyle, color);
        }

        // ---------- HUD (2026-12-02: rediseño, petición del usuario) ----------

        /// <summary>Ancho y alto de la pantalla en las unidades de <see cref="GUI.matrix"/> (el HUD se escala con la resolución).</summary>
        public static float ScreenW => Screen.width / Mathf.Max(0.01f, GUI.matrix.m00);
        public static float ScreenH => Screen.height / Mathf.Max(0.01f, GUI.matrix.m11);

        /// <summary>Escala del HUD: 1 a 1080 p de alto, entre 0.75 y 2.</summary>
        public static float HudScale => Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);

        /// <summary>Escala del HUD de juego: la de la pantalla por el tamaño elegido en las opciones.</summary>
        public static float GameHudScale => HudScale * GameSettings.Current.HudSize;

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
            promptText ??= new GUIStyle(skin.label) { fontSize = 15, wordWrap = false, alignment = TextAnchor.MiddleLeft };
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
