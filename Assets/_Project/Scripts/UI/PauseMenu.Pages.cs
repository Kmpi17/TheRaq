using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GTAChiraq
{
    /// <summary>Paradas de la línea del menú de pausa, de izquierda a derecha.</summary>
    public enum PausePage { Summary, Properties, Graphics, Sound, Controls, Interface }

    /// <summary>
    /// Pantalla de la pausa (uGUI, diseño «Bajo las vías»): la línea del tren con una parada por página, las acciones a la
    /// izquierda y la página en la chapa grande. Se monta al abrir y se quita al cerrar.
    /// </summary>
    public sealed partial class PauseMenu
    {
        static readonly (PausePage page, string name)[] Stops =
        {
            (PausePage.Summary, "RESUMEN"), (PausePage.Properties, "PROPIEDADES"), (PausePage.Graphics, "GRÁFICOS"),
            (PausePage.Sound, "SONIDO"), (PausePage.Controls, "CONTROL"), (PausePage.Interface, "INTERFAZ"),
        };
        static readonly string[] QualityNames = { "Muy bajo", "Bajo", "Medio", "Alto", "Muy alto", "Ultra" };
        const float StopGap = 280f, RowHeight = 68f;

        RectTransform screen, body;
        readonly Dictionary<PausePage, UiStop> stops = new();
        UiButton resetButton;
        PanelIn bodyIn;
        float rowY;

        public PausePage Page { get; private set; }

        void BuildScreen(PausePage first)
        {
            UiKit.EnsureEvents();
            bool fromMenu = MainMenu.IsOpen;
            screen = UiKit.Canvas("Pausa", 60, interactive: true);
            UiKit.Veil(screen, UiKit.Asphalt.Alpha(fromMenu ? 0.97f : 0.86f));
            var page = UiKit.Page(screen, "Pagina");
            UiKit.Text(page, fromMenu ? "OPCIONES" : "PARADA", UiKit.Face.Sign, 84f, UiKit.Snow, 120f, 48f, 700f, 96f);
            if (!fromMenu)
            {
                var weather = WeatherSystem.Instance;
                UiKit.Text(page, $"Día {Bed.Day}" + (weather ? "  ·  " + weather.Describe() : ""), UiKit.Face.Body, 24f, UiKit.Ash, 1000f, 84f, 800f, 34f, TextAlignmentOptions.MidlineRight);
            }

            // La línea y sus paradas.
            int from = fromMenu ? (int)PausePage.Graphics : 0;
            UiKit.Fill(page, 120f, 192f, 1680f, 8f, UiKit.SteelLight);
            for (int i = from; i < Stops.Length; i++)
            {
                var stop = Stops[i];
                float x = 120f + (i - from) * StopGap;
                var button = UiStop.Make(page, stop.name, x, 160f, StopGap - 16f, 100f, () => Show(stop.page));
                button.Lay(new Vector2(0f, 22f), new Vector2(0f, 58f), 30f, 30f);
                stops[stop.page] = button;
            }

            // Acciones.
            float y = 300f;
            var resume = UiKit.Button(page, fromMenu ? "VOLVER" : "SEGUIR", 120f, y, 340f, 64f, Close);
            y += 80f;
            resetButton = UiKit.Button(page, "VALORES DE FÁBRICA", 120f, y, 340f, 64f, ResetSettings);
            if (!fromMenu)
            {
                UiKit.Button(page, "MENÚ PRINCIPAL", 120f, 816f, 340f, 64f, () => Ask(
                    "¿VOLVER AL MENÚ?", "Lo que no hayas guardado durmiendo en tu cama se pierde.", "VOLVER AL MENÚ", MainMenu.Return));
                UiKit.Button(page, "SALIR DEL JUEGO", 120f, 896f, 340f, 64f, () => Ask(
                    "¿SALIR DEL JUEGO?", "Lo que no hayas guardado durmiendo en tu cama se pierde.", "SALIR", Quit)).Rest(UiKit.Brick);
            }
            UiKit.Panel(page, 520f, 300f, 1280f, 660f);
            body = UiKit.Group(page, "Contenido", 560f, 332f, 1200f, 600f);
            bodyIn = PanelIn.On(body, 60f);
            UiKit.Hints(page, 120f, 1000f, "Esc", fromMenu ? "volver" : "seguir jugando");
            UiKit.Text(page, "Los cambios se guardan solos", UiKit.Face.Body, 22f, UiKit.Ash, 1200f, 1000f, 600f, 36f, TextAlignmentOptions.MidlineRight);
            Show(fromMenu && first < PausePage.Graphics ? PausePage.Graphics : first);
            UiKit.Select(resume);
        }

        void DestroyScreen()
        {
            if (screen) Destroy(screen.gameObject);
            screen = null;
            stops.Clear();
        }

        /// <summary>Va a una página (con la pausa abierta).</summary>
        public void Show(PausePage page)
        {
            if (!screen) return;
            Page = page;
            foreach (var kv in stops) kv.Value.Chosen = kv.Key == page;
            resetButton.Show(page >= PausePage.Graphics);
            Rebuild();
            bodyIn.Replay();
        }

        void Rebuild()
        {
            UiKit.Clear(body);
            rowY = 0f;
            switch (Page)
            {
                case PausePage.Summary: BuildSummary(); break;
                case PausePage.Properties: BuildProperties(); break;
                case PausePage.Graphics: BuildGraphics(); break;
                case PausePage.Sound: BuildSound(); break;
                case PausePage.Controls: BuildControls(); break;
                default: BuildInterface(); break;
            }
        }

        void ResetSettings()
        {
            settings = new GameSettings();
            Changed(resolution: true);
            Rebuild();
        }

        /// <summary>Pregunta antes de algo sin vuelta atrás.</summary>
        void Ask(string title, string text, string yes, Action action) => ConfirmBox.Show(screen, title, text, yes, action);

        // ---------- Resumen ----------

        void BuildSummary()
        {
            var player = FindAnyObjectByType<PlayerHud>();
            var inventory = player ? player.GetComponent<PlayerInventory>() : null;
            var safe = FindAnyObjectByType<SafeBox>(FindObjectsInactive.Include);
            var career = MusicCareer.Shared;
            var turf = TurfSystem.Instance;
            var wanted = WantedSystem.Instance;
            int found = 0;
            foreach (var h in TrapHouse.All) if (h && h.Discovered) found++;

            Figure(0, "dinero", "LLEVAS", inventory ? UiKit.Dollars(inventory.Money) : "—", UiKit.Money);
            Figure(1, "caja", "EN LA CAJA FUERTE", safe && safe.Contents != null ? UiKit.Dollars(safe.Contents.Money) : "—", UiKit.Money);
            Figure(2, "fama", "EN LA MÚSICA", career.Rank, UiKit.Snow);
            Figure(3, "esquina", "ESQUINAS TOMADAS", turf ? turf.Conquered.ToString() : "0", UiKit.Snow);
            Figure(4, "trampa", "TRAP HOUSES DESCUBIERTAS", $"{found} de {TrapHouse.All.Count}", UiKit.Snow);
            int level = wanted ? wanted.Level : 0;
            Figure(5, "placa", "POLICÍA", level == 0 ? "Tranquila" : $"Nivel {level} de {PoliceMath.MaxLevel}", level == 0 ? UiKit.Snow : UiKit.Badge);

            var mission = FindAnyObjectByType<MissionRunner>();
            bool active = mission && mission.Active;
            UiKit.Fill(body, 0f, 452f, 1200f, 2f, UiKit.Steel);
            UiKit.Text(body, active ? "ENCARGO: " + mission.Current.Title.ToUpperInvariant() : "SIN ENCARGO", UiKit.Face.Title, 34f, active ? UiKit.Sodium : UiKit.Snow, 0f, 470f, 1200f, 42f);
            UiKit.Text(body, active ? mission.Step?.Text ?? "" : "Teddy te da trabajo por el móvil (T).", UiKit.Face.Body, 24f, UiKit.Ash, 0f, 518f, 1200f, 70f, TextAlignmentOptions.TopLeft, wrap: true);
        }

        void Figure(int index, string icon, string label, string value, Color color)
        {
            float x = index % 2 * 610f, y = index / 2 * 146f;
            UiKit.IconImage(body, icon, x, y + 14f, 64f, UiKit.Ash);
            UiKit.Text(body, label, UiKit.Face.Body, 20f, UiKit.Ash, x + 92f, y + 4f, 490f, 28f);
            var t = UiKit.Text(body, value, UiKit.Face.Title, 44f, color, x + 92f, y + 34f, 490f, 56f);
            t.enableAutoSizing = true;
            t.fontSizeMin = 24f;
            t.fontSizeMax = 44f;
        }

        // ---------- Propiedades ----------

        /// <summary>Lo que tienes y lo que conoces: casa y caja, almacén, tus esquinas y las trap houses descubiertas.</summary>
        void BuildProperties()
        {
            var map = FindAnyObjectByType<Minimap>();
            const float mapH = 600f;
            float mapW = 490f;
            RectTransform mapArea = null;
            if (map && map.MapTexture)
            {
                mapW = Mathf.Round(mapH * map.Frame.Size.x / map.Frame.Size.y);
                var back = UiKit.Plate(body, 0f, 0f, mapW, mapH, 24f, UiKit.Steel);
                var raw = new GameObject("Mapa", typeof(RectTransform)).AddComponent<RawImage>();
                raw.transform.SetParent(back.transform, false);
                raw.texture = map.MapTexture;
                raw.color = new Color(0.72f, 0.76f, 0.76f);
                raw.raycastTarget = false;
                mapArea = UiKit.Place(raw.rectTransform, 3f, 3f, mapW - 6f, mapH - 6f, UiKit.TopLeft);
            }

            float x = mapW + 32f, w = 1200f - x;
            var list = UiKit.List(body, x, 0f, w, mapH);
            float y = 0f;

            void Title(string text)
            {
                if (y > 0f) y += 10f;
                UiKit.Text(list, text, UiKit.Face.Title, 28f, UiKit.Sodium, 0f, y, w, 36f);
                y += 42f;
            }

            void Entry(string icon, string name, string state, Color color, Vector3? at)
            {
                var row = UiKit.Plate(list, 0f, y, w - 8f, 58f, 12f, UiKit.Steel.Alpha(0.6f), raycast: true);
                UiKit.IconImage(row.transform, icon, 12f, 11f, 36f, color);
                var label = UiKit.Text(row.transform, name, UiKit.Face.Body, 24f, UiKit.Snow, 62f, 0f, w * 0.55f - 62f, 58f);
                label.overflowMode = TextOverflowModes.Ellipsis;
                UiKit.Text(row.transform, state, UiKit.Face.Body, 22f, color, w * 0.55f, 0f, w * 0.45f - 24f, 58f, TextAlignmentOptions.MidlineRight);
                y += 64f;
                if (at == null || !mapArea) return;
                var uv = map.Frame.ToUv(at.Value);
                if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) return;
                var pin = UiKit.Plate(mapArea, 0f, 0f, 30f, 30f, 8f, UiKit.Asphalt, UiKit.Center);
                pin.SetEdge(2f, color);
                pin.rectTransform.anchorMin = pin.rectTransform.anchorMax = uv;
                pin.rectTransform.anchoredPosition = Vector2.zero;
                UiKit.IconImage(pin.transform, icon, 0f, 0f, 20f, color, UiKit.Center);
            }

            var safe = FindAnyObjectByType<SafeBox>(FindObjectsInactive.Include);
            MapBlip home = null;
            foreach (var b in MapBlip.All) if (b && b.Icon == MapIcon.Home) home = b;
            Title("TUYO");
            Entry("casa", "Piso en la torre T2", safe && safe.Contents != null ? $"caja: {UiKit.Dollars(safe.Contents.Money)}" : "", UiKit.Sodium, home ? home.transform.position : (Vector3?)null);
            var store = Warehouse.Instance;
            if (store && store.Contents != null)
                Entry("almacen", "Almacén", $"{Used(store.Contents.Items)} de {store.Contents.Items.SlotCount} sitios  ·  {UiKit.Dollars(store.Value(null))}", UiKit.Snow, store.transform.position);

            var turf = TurfSystem.Instance;
            Title("TUS ESQUINAS");
            int mine = 0;
            if (turf)
                foreach (var c in turf.Corners)
                {
                    if (c.Owner != FactionCatalog.PlayerFaction) continue;
                    mine++;
                    Entry("esquina", c.Name, c.UnderAttack ? "¡la atacan!" : c.Original == FactionCatalog.PlayerFaction ? "de tu bloque" : "tomada", c.UnderAttack ? UiKit.Brick : UiKit.Money, c.Position);
                }
            if (mine == 0) Note("Ninguna todavía: echa a la banda de una esquina y aguanta.");

            Title("TRAP HOUSES QUE CONOCES");
            int known = 0;
            foreach (var h in TrapHouse.All)
            {
                if (!h || !h.Discovered) continue;
                known++;
                var color = h.State == TrapState.Looted ? UiKit.Ash : h.State == TrapState.Recovering ? UiKit.Energy : UiKit.Brick;
                Entry("trampa", h.DisplayName, $"{TrapHouseMath.StateLabel(h.State)}  ·  nivel {h.Tier}", color, h.EntrancePosition);
            }
            if (known == 0) Note("Ninguna todavía.");
            UiKit.SetListHeight(list, y);

            void Note(string text)
            {
                UiKit.Text(list, text, UiKit.Face.Body, 22f, UiKit.Ash, 0f, y, w, 34f);
                y += 42f;
            }
        }

        static int Used(Inventory items)
        {
            int n = 0;
            for (int i = 0; i < items.SlotCount; i++) if (!items[i].IsEmpty) n++;
            return n;
        }

        // ---------- Opciones ----------

        /// <summary>Fila con su nombre a la izquierda. Devuelve la altura donde va el control.</summary>
        float NextRow(string label, string hint = null)
        {
            float y = rowY;
            rowY += RowHeight;
            if (Mathf.RoundToInt(y / RowHeight) % 2 == 0) UiKit.Plate(body, -16f, y, 1232f, RowHeight - 4f, 12f, UiKit.Steel.Alpha(0.35f));
            UiKit.Text(body, label, UiKit.Face.Body, 26f, UiKit.Snow, 8f, y + (hint != null ? 4f : 0f), 560f, hint != null ? 34f : RowHeight - 4f);
            if (hint != null) UiKit.Text(body, hint, UiKit.Face.Body, 18f, UiKit.Ash, 8f, y + 35f, 560f, 24f);
            return y + 8f;
        }

        void Choice(string label, string hint, string[] names, int index, Action<int> set)
        {
            float y = NextRow(label, hint);
            var value = UiKit.Text(body, names[Mathf.Clamp(index, 0, names.Length - 1)], UiKit.Face.Button, 28f, UiKit.Snow, 660f, y, 468f, 48f, TextAlignmentOptions.Midline);
            void Step(int by)
            {
                index = (index + by + names.Length) % names.Length;
                value.text = names[index];
                set(index);
            }
            Arrow("‹", 600f, y, () => Step(-1));
            Arrow("›", 1136f, y, () => Step(1));
        }

        void Arrow(string sign, float x, float y, Action onClick)
        {
            var b = UiKit.Button(body, sign, x, y, 56f, 48f, onClick);
            b.Label.rectTransform.anchoredPosition = Vector2.zero;
            b.Label.rectTransform.sizeDelta = new Vector2(56f, 44f);
            b.Label.alignment = TextAlignmentOptions.Midline;
            b.Label.fontSize = 48f;
        }

        void Switch(string label, string hint, bool value, Action<bool> set)
        {
            float y = NextRow(label, hint);
            UiButton no = null, yes = null;
            void Pick(bool on)
            {
                no.Chosen = !on;
                yes.Chosen = on;
                if (on == value) return;
                value = on;
                set(on);
            }
            no = UiKit.Button(body, "NO", 600f, y, 290f, 48f, () => Pick(false));
            yes = UiKit.Button(body, "SÍ", 902f, y, 290f, 48f, () => Pick(true));
            foreach (var b in new[] { no, yes })
            {
                b.Label.alignment = TextAlignmentOptions.Midline;
                b.Label.rectTransform.anchoredPosition = Vector2.zero;
                b.Label.rectTransform.sizeDelta = new Vector2(290f, 48f);
            }
            no.Chosen = !value;
            yes.Chosen = value;
        }

        /// <summary>Deslizador por pasos de <paramref name="step"/>. Solo avisa cuando cambia de paso.</summary>
        void Slide(string label, string hint, float value, float min, float max, float step, Func<float, string> text, Action<float> set)
        {
            float y = NextRow(label, hint);
            var number = UiKit.Text(body, text(value), UiKit.Face.Button, 28f, UiKit.Snow, 1072f, y, 120f, 48f, TextAlignmentOptions.MidlineRight);
            var hit = UiKit.Fill(body, 600f, y, 456f, 48f, Color.clear);
            hit.raycastTarget = true;
            hit.name = "Deslizador " + label;
            var back = UiKit.Plate(hit.transform, 0f, 17f, 456f, 14f, 5f, UiKit.Asphalt);
            back.SetEdge(2f, UiKit.SteelLight);
            var level = UiKit.Plate(hit.transform, 0f, 0f, 0f, 0f, 5f, UiKit.Sodium);
            level.rectTransform.offsetMin = new Vector2(0f, 17f);
            level.rectTransform.offsetMax = new Vector2(0f, -17f);
            var knob = UiKit.Plate(hit.transform, 0f, 0f, 22f, 0f, 6f, UiKit.Snow, UiKit.Center);
            var s = hit.gameObject.AddComponent<Slider>();
            s.transition = Selectable.Transition.None;
            s.targetGraphic = knob;
            s.fillRect = level.rectTransform;
            s.handleRect = knob.rectTransform;
            int steps = Mathf.RoundToInt((max - min) / step);
            s.wholeNumbers = true;
            s.maxValue = steps;
            s.value = Mathf.RoundToInt((value - min) / step);
            level.rectTransform.offsetMin = new Vector2(0f, 17f);
            level.rectTransform.offsetMax = new Vector2(0f, -17f);
            knob.rectTransform.sizeDelta = new Vector2(22f, -8f);
            s.onValueChanged.AddListener(v =>
            {
                float real = min + v * step;
                number.text = text(real);
                set(real);
            });
        }

        static string Percent(float v) => $"{Mathf.RoundToInt(v * 100f)} %";

        void BuildGraphics()
        {
            var names = new string[QualitySettings.names.Length];
            for (int i = 0; i < names.Length; i++) names[i] = i < QualityNames.Length ? QualityNames[i] : QualitySettings.names[i];
            Choice("Detalle", "Texturas y distancia de detalle", names, settings.Quality < 0 ? QualitySettings.GetQualityLevel() : settings.Quality, i => { settings.Quality = i; Changed(); });
            Slide("Resolución de render", "Menos: más FPS y más borroso", settings.RenderScale, 0.5f, 1f, 0.05f, Percent, v => { settings.RenderScale = v; Changed(); });
            Choice("Sombras", null, GameSettings.ShadowNames, settings.Shadows, i => { settings.Shadows = i; Changed(); });
            int aa = settings.Msaa >= 0 ? settings.Msaa : Mathf.Max(0, Array.IndexOf(MsaaChoices, urp ? urp.msaaSampleCount : 1));
            Choice("Bordes suaves", "Antialiasing (MSAA)", new[] { "No", "2×", "4×" }, aa, i => { settings.Msaa = i; Changed(); });
            Switch("Sincronización vertical", null, settings.VSync, on => { settings.VSync = on; Changed(); Rebuild(); });
            if (!settings.VSync)
            {
                var fps = Array.ConvertAll(GameSettings.FpsChoices, f => f == 0 ? "Sin límite" : f + " FPS");
                Choice("Límite de FPS", null, fps, Mathf.Max(0, Array.IndexOf(GameSettings.FpsChoices, settings.MaxFps)), i => { settings.MaxFps = GameSettings.FpsChoices[i]; Changed(); });
            }
            Switch("Pantalla completa", Application.isEditor ? "En el editor no cambia" : null, settings.Fullscreen, on => { settings.Fullscreen = on; Changed(resolution: true); });

            if (resolutions == null || resolutions.Length == 0) return;
            var sizes = new List<Vector2Int>();
            foreach (var res in resolutions)
            {
                var v = new Vector2Int(res.width, res.height);
                if (!sizes.Contains(v)) sizes.Add(v);
            }
            var now = settings.ResolutionW > 0 ? new Vector2Int(settings.ResolutionW, settings.ResolutionH) : new Vector2Int(Screen.width, Screen.height);
            int at = sizes.IndexOf(now);
            Choice("Resolución de pantalla", null, sizes.ConvertAll(v => $"{v.x} × {v.y}").ToArray(), at < 0 ? sizes.Count - 1 : at,
                i => { settings.ResolutionW = sizes[i].x; settings.ResolutionH = sizes[i].y; Changed(resolution: true); });
        }

        void BuildSound()
        {
            Slide("Volumen general", null, settings.MasterVolume, 0f, 1f, 0.05f, Percent, v => { settings.MasterVolume = v; Changed(); });
            Slide("Radio del coche", null, settings.RadioVolume, 0f, 1f, 0.05f, Percent, v => { settings.RadioVolume = v; Changed(); });
        }

        void BuildControls()
        {
            Slide("Sensibilidad del ratón", null, settings.MouseSensitivity, 0.2f, 3f, 0.05f, v => $"{v:0.00}×", v => { settings.MouseSensitivity = v; Changed(); });
            Slide("Sensibilidad del mando", null, settings.StickSensitivity, 0.2f, 3f, 0.05f, v => $"{v:0.00}×", v => { settings.StickSensitivity = v; Changed(); });
            Switch("Invertir el eje vertical", null, settings.InvertY, on => { settings.InvertY = on; Changed(); });
            Slide("Campo de visión", "A pie y en coche", settings.FovOffset, -10f, 15f, 1f, v => $"{(v > 0f ? "+" : "")}{v:0}°", v => { settings.FovOffset = v; Changed(); });
        }

        void BuildInterface()
        {
            Slide("Tamaño del HUD", null, settings.HudSize, 0.75f, 1.4f, 0.05f, Percent, v => { settings.HudSize = v; Changed(); });
        }
    }
}
