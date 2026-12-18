using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GTAChiraq
{
    /// <summary>
    /// Piezas de la interfaz «Bajo las vías» (2026-12-14, petición del usuario; diseño en Figma, ver README): colores,
    /// letras, iconos y las ayudas para montar pantallas uGUI desde código. Las medidas son las del diseño: píxeles de
    /// una pantalla de 1920 × 1080, contados desde la esquina que se diga.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Asphalt = Hex(0x111416), Tunnel = Hex(0x1A2022), Steel = Hex(0x2B3A3A), SteelLight = Hex(0x435654),
            Snow = Hex(0xE6E2D6), Ash = Hex(0x9BA5A1), Sodium = Hex(0xFF9A2E), Money = Hex(0x7CC46B), Brick = Hex(0xC63D2B),
            Badge = Hex(0x6E95D6), Energy = Hex(0xD9C45A);

        /// <summary>Esquinas (también son el pivote): de ahí salen las medidas, siempre hacia dentro de la pantalla.</summary>
        public static readonly Vector2 TopLeft = new(0f, 1f), TopRight = new(1f, 1f), BottomLeft = new(0f, 0f), Top = new(0.5f, 1f),
            Bottom = new(0.5f, 0f), Center = new(0.5f, 0.5f);

        public enum Face { Sign, Title, Button, Body, Marker }

        static readonly string[] FaceFiles = { "BigShouldersStencil-Black", "BigShouldersDisplay-Black", "BigShouldersDisplay-ExtraBold", "BarlowCondensed-SemiBold", "PermanentMarker-Regular" };
        static readonly TMP_FontAsset[] faces = new TMP_FontAsset[5];
        static readonly Dictionary<string, Sprite> icons = new();

        static Color Hex(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        public static Color Alpha(this Color c, float a) => new(c.r, c.g, c.b, a);
        public static string Dollars(int amount) => "$" + amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');

        public static TMP_FontAsset Font(Face face)
        {
            int i = (int)face;
            return faces[i] ? faces[i] : faces[i] = Resources.Load<TMP_FontAsset>("UI/Fuentes/" + FaceFiles[i] + " SDF");
        }

        /// <summary>La misma letra para lo que sigue en OnGUI (<see cref="UiTheme"/>).</summary>
        public static Font LegacyFont(Face face) => Resources.Load<Font>("UI/Fuentes/" + FaceFiles[(int)face]);

        public static Sprite Icon(string name)
        {
            if (icons.TryGetValue(name, out var s) && s) return s;
            return icons[name] = Resources.Load<Sprite>("UI/Iconos/" + name);
        }

        /// <summary>El icono de un objeto, por lo que es.</summary>
        public static string IconFor(ItemDef def)
        {
            if (def == null) return "mochila";
            switch (def.Kind)
            {
                case ItemKind.Weapon: return def.Melee ? "blanca" : def.TwoHanded ? "larga" : "pistola";
                case ItemKind.Ammo: return "municion";
                case ItemKind.Goods: return def.Id == ItemCatalog.Package ? "paquete" : def.Id == ItemCatalog.Pills ? "pastillas" : "hierba";
                case ItemKind.Part: return "pieza";
                case ItemKind.Valuable: return def.Id == ItemCatalog.CashStack ? "dinero" : "joya";
            }
            if (def.Armor > 0f) return "chaleco";
            if (def.StopsBleeding || def.TreatsWounds) return "botiquin";
            if (def.Id == ItemCatalog.Chicken) return "pollo";
            if (def.Id == ItemCatalog.Pizza) return "pizza";
            return def.Heal > 0f ? "comida" : "bebida";
        }

        // ---------- Montaje ----------

        /// <summary>Un lienzo encima de todo, escalado desde 1920 × 1080. Solo los que se pulsan llevan raycaster.</summary>
        public static RectTransform Canvas(string name, int order, bool interactive)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Expand: nada del diseño se sale, sea la pantalla más ancha o más cuadrada.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (interactive) go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        /// <summary>Ratón, teclado y mando para los menús (se crea con el primero que se abre, solo si no hay ya uno).</summary>
        public static void EnsureEvents()
        {
            if (EventSystem.current || Object.FindAnyObjectByType<EventSystem>()) return;
            var go = new GameObject("Eventos de interfaz", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h, Vector2 corner)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.anchoredPosition = new Vector2(corner.x >= 1f ? -x : x, corner.y >= 1f ? -y : y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static T Make<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return typeof(T) == typeof(RectTransform) ? go.GetComponent<T>() : go.AddComponent<T>();
        }

        public static RectTransform Group(Transform parent, string name, float x, float y, float w, float h, Vector2? corner = null) =>
            Place(Make<RectTransform>(parent, name), x, y, w, h, corner ?? TopLeft);

        /// <summary>La página de 1920 × 1080 de un menú, centrada en la pantalla.</summary>
        public static RectTransform Page(Transform canvas, string name) => Group(canvas, name, 0f, 0f, 1920f, 1080f, Center);

        public static PlateGraphic Plate(Transform parent, float x, float y, float w, float h, float cut, Color color, Vector2? corner = null, bool raycast = false)
        {
            var p = Make<PlateGraphic>(parent, "Chapa");
            Place(p.rectTransform, x, y, w, h, corner ?? TopLeft);
            p.color = color;
            p.raycastTarget = raycast;
            p.Shape(cut);
            return p;
        }

        /// <summary>Panel grande: chapa honda con filo y remaches.</summary>
        public static PlateGraphic Panel(Transform parent, float x, float y, float w, float h, Vector2? corner = null)
        {
            var p = Plate(parent, x, y, w, h, 28f, Tunnel.Alpha(0.95f), corner, raycast: true);
            p.name = "Panel";
            p.Shape(28f, 2f, Steel, withRivets: true);
            return p;
        }

        public static Image Fill(Transform parent, float x, float y, float w, float h, Color color, Vector2? corner = null)
        {
            var i = Make<Image>(parent, "Relleno");
            Place(i.rectTransform, x, y, w, h, corner ?? TopLeft);
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        /// <summary>Velo a toda pantalla; para los menús, además no deja pulsar lo de detrás.</summary>
        public static Image Veil(Transform canvas, Color color, bool raycast = true)
        {
            var i = Fill(canvas, 0f, 0f, 0f, 0f, color);
            i.name = "Velo";
            i.raycastTarget = raycast;
            Stretch(i.rectTransform);
            return i;
        }

        public static Image IconImage(Transform parent, string icon, float x, float y, float size, Color color, Vector2? corner = null)
        {
            var i = Fill(parent, x, y, size, size, color, corner);
            i.name = "Icono";
            i.sprite = Icon(icon);
            i.preserveAspect = true;
            return i;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, Face face, float size, Color color, float x, float y, float w, float h,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, Vector2? corner = null, bool wrap = false)
        {
            var t = Make<TextMeshProUGUI>(parent, "Texto");
            Place(t.rectTransform, x, y, w, h, corner ?? TopLeft);
            t.font = Font(face);
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = wrap ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = false;
            t.text = text;
            return t;
        }

        /// <summary>Contorno oscuro para el texto suelto del HUD: se lee igual sobre la nieve que de noche.</summary>
        public static TextMeshProUGUI Outlined(this TextMeshProUGUI t)
        {
            t.fontSharedMaterial = OutlineMaterial(t.font);
            return t;
        }

        static readonly Dictionary<TMP_FontAsset, Material> outlines = new();

        static Material OutlineMaterial(TMP_FontAsset font)
        {
            if (outlines.TryGetValue(font, out var m) && m) return m;
            m = new Material(font.material) { name = font.name + " contorno", hideFlags = HideFlags.HideAndDontSave };
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.9f));
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.65f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
            return outlines[font] = m;
        }

        /// <summary>Cambia el texto solo si es otro (cambiarlo rehace la malla).</summary>
        public static void Set(this TextMeshProUGUI t, string text)
        {
            if (t.text != text) t.text = text;
        }

        public static void Show(this Component c, bool on)
        {
            if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }

        /// <summary>Barra con la punta cortada. Se llena con <see cref="SetBar"/>.</summary>
        public static PlateGraphic Bar(Transform parent, float x, float y, float w, float h, Color color, Vector2? corner = null)
        {
            var back = Plate(parent, x, y, w, h, Mathf.Min(6f, h / 2f), Asphalt.Alpha(0.85f), corner);
            back.name = "Barra";
            var fill = Plate(back.transform, 0f, 0f, w, h, Mathf.Min(6f, h / 2f), color);
            fill.name = "Nivel";
            return fill;
        }

        public static void SetBar(PlateGraphic fill, float fraction)
        {
            var rt = fill.rectTransform;
            float w = Mathf.Round(((RectTransform)rt.parent).sizeDelta.x * Mathf.Clamp01(fraction));
            if (!Mathf.Approximately(rt.sizeDelta.x, w)) rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
        }

        public static UiButton Button(Transform parent, string text, float x, float y, float w, float h, System.Action onClick, Vector2? corner = null)
        {
            var plate = Plate(parent, x, y, w, h, Mathf.Min(14f, h * 0.3f), Steel, corner, raycast: true);
            plate.name = "Boton " + text;
            var b = plate.gameObject.AddComponent<UiButton>();
            var label = text == null ? null : Text(plate.transform, text, Face.Button, h >= 56f ? 28f : 24f, Snow, 24f, 0f, w - 40f, h);
            b.Setup(plate, label, onClick);
            return b;
        }

        /// <summary>Tecla dibujada. Devuelve lo que ocupa a lo ancho.</summary>
        public static float Key(Transform parent, string key, float x, float y)
        {
            var plate = Plate(parent, x, y, 36f, 36f, 8f, Snow);
            plate.name = "Tecla";
            var t = Text(plate.transform, key, Face.Button, 24f, Asphalt, 0f, 0f, 36f, 36f, TextAlignmentOptions.Midline);
            float w = Mathf.Max(36f, t.GetPreferredValues(key).x + 22f);
            plate.rectTransform.sizeDelta = new Vector2(w, 36f);
            t.rectTransform.sizeDelta = new Vector2(w, 36f);
            return w;
        }

        /// <summary>Línea de ayuda al pie: «tecla, qué hace» por parejas.</summary>
        public static void Hints(Transform parent, float x, float y, params string[] pairs)
        {
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                x += Key(parent, pairs[i], x, y) + 12f;
                var t = Text(parent, pairs[i + 1], Face.Body, 22f, Ash, x, y, 10f, 36f);
                x += t.GetPreferredValues(pairs[i + 1]).x + 36f;
            }
        }

        /// <summary>Lista con desplazamiento. Devuelve el contenido; su alto se pone con <see cref="SetListHeight"/>.</summary>
        public static RectTransform List(Transform parent, float x, float y, float w, float h)
        {
            var view = Make<RectMask2D>(parent, "Lista");
            var vrt = Place((RectTransform)view.transform, x, y, w, h, TopLeft);
            var hit = view.gameObject.AddComponent<Image>(); // para que la rueda llegue también entre filas
            hit.color = Color.clear;
            var content = Group(vrt, "Contenido", 0f, 0f, w, h);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = vrt;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        public static void SetListHeight(RectTransform content, float h) =>
            content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(h, ((RectTransform)content.parent).sizeDelta.y));

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var c = parent.GetChild(i).gameObject;
                c.SetActive(false); // Destroy tarda hasta el final del fotograma
                Object.Destroy(c);
            }
        }

        public static void Select(Selectable b)
        {
            if (b && EventSystem.current) EventSystem.current.SetSelectedGameObject(b.gameObject);
        }
    }
}
