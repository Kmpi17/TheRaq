using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GTAChiraq
{
    /// <summary>
    /// El HUD en pantalla (uGUI, diseño «Bajo las vías»). Solo pinta lo que le da <see cref="PlayerHud"/>: abajo a la
    /// izquierda, la chapa de vida, chaleco y energía; arriba a la derecha, hora, arma, dinero, búsqueda y barrio; en el
    /// centro, mira, avisos y teclas. No hay radar (regla del usuario).
    /// </summary>
    public sealed class HudView
    {
        const int MaxChips = 3, MaxPrompts = 4;

        readonly RectTransform root;
        readonly CanvasScaler scaler;
        readonly GameObject play; // lo que se esconde con la pantalla de hospital

        readonly Image damage, edgeLeft, edgeRight, edgeTop, edgeBottom;
        readonly Image lifeIcon;
        readonly PlateGraphic vitals, lifeBar, armorBar, staminaBar;
        readonly TextMeshProUGUI lifeText, armorText;
        readonly RectTransform armorRow;
        readonly Chip[] wounds = new Chip[MaxChips];

        readonly TextMeshProUGUI clock, weaponName, magazine, reserve, money, phase;
        readonly PlateGraphic weapon, reload;
        readonly Image weaponIcon;
        readonly RectTransform badges, below;
        readonly Image[] badge = new Image[PoliceMath.MaxLevel];
        readonly Chip territory;
        string weaponIconName;

        readonly Strip news, order, message;
        readonly RectTransform cross;
        readonly Image[] crossLines = new Image[5];
        readonly Image[] crossShadows = new Image[4];
        readonly TextMeshProUGUI hit, crossNote;
        readonly PlateGraphic crossReload;

        readonly PlateGraphic prompt, promptBar;
        readonly PlateGraphic[] keyPlates = new PlateGraphic[MaxPrompts];
        readonly TextMeshProUGUI[] keyTexts = new TextMeshProUGUI[MaxPrompts], promptTexts = new TextMeshProUGUI[MaxPrompts];
        string promptShown;

        readonly RectTransform dead;
        readonly TextMeshProUGUI deadText;
        float hudSize = -1f;

        /// <summary>Etiqueta con una franja de color (barrio, heridas).</summary>
        sealed class Chip
        {
            public readonly PlateGraphic Plate;
            readonly Image stripe;
            readonly TextMeshProUGUI text;
            public float Width { get; private set; }

            public Chip(Transform parent, Vector2 corner)
            {
                Plate = UiKit.Plate(parent, 0f, 0f, 100f, 34f, 8f, UiKit.Tunnel.Alpha(0.9f), corner);
                stripe = UiKit.Fill(Plate.transform, 0f, 0f, 6f, 26f, Color.white);
                text = UiKit.Text(Plate.transform, "", UiKit.Face.Body, 20f, UiKit.Snow, 18f, 0f, 80f, 34f);
            }

            public void Set(string label, Color color)
            {
                stripe.color = color;
                if (text.text == label) return;
                text.text = label;
                Width = text.GetPreferredValues(label).x + 34f;
                Plate.rectTransform.sizeDelta = new Vector2(Width, 34f);
                text.rectTransform.sizeDelta = new Vector2(Width - 24f, 34f);
            }
        }

        /// <summary>Banda de aviso en el centro.</summary>
        sealed class Strip
        {
            readonly PlateGraphic plate;
            readonly Image line;
            readonly TextMeshProUGUI text;

            public Strip(Transform parent, float y)
            {
                plate = UiKit.Plate(parent, 0f, y, 800f, 54f, 14f, UiKit.Tunnel.Alpha(0.92f), UiKit.Top);
                line = UiKit.Fill(plate.transform, 14f, 0f, 0f, 4f, Color.white, UiKit.BottomLeft);
                line.rectTransform.anchorMax = new Vector2(1f, 0f);
                line.rectTransform.sizeDelta = new Vector2(-14f, 4f);
                text = UiKit.Text(plate.transform, "", UiKit.Face.Body, 24f, UiKit.Snow, 0f, 0f, 800f, 52f, TextAlignmentOptions.Midline, UiKit.Top);
                PanelIn.On(plate, -60f);
                plate.Show(false);
            }

            public void Set(string label, Color color)
            {
                plate.Show(label != null);
                if (label == null) return;
                line.color = color;
                if (text.text == label) return;
                text.text = label;
                float w = Mathf.Clamp(text.GetPreferredValues(label).x + 72f, 320f, 1400f);
                plate.rectTransform.sizeDelta = new Vector2(w, 54f);
                text.rectTransform.sizeDelta = new Vector2(w, 52f);
            }
        }

        public HudView()
        {
            root = UiKit.Canvas("HUD", 10, interactive: false);
            scaler = root.GetComponent<CanvasScaler>();

            damage = UiKit.Veil(root, Color.clear, raycast: false);
            edgeLeft = Edge(new Vector2(0f, 0f), new Vector2(0.045f, 1f));
            edgeRight = Edge(new Vector2(0.955f, 0f), new Vector2(1f, 1f));
            edgeTop = Edge(new Vector2(0f, 0.92f), new Vector2(1f, 1f));
            edgeBottom = Edge(new Vector2(0f, 0f), new Vector2(1f, 0.08f));

            var all = UiKit.Stretch(UiKit.Group(root, "Juego", 0f, 0f, 0f, 0f));
            play = all.gameObject;

            // Vida, chaleco y energía.
            vitals = UiKit.Plate(all, 48f, 48f, 360f, 116f, 20f, UiKit.Tunnel.Alpha(0.88f), UiKit.BottomLeft);
            vitals.Shape(20f, 2f, UiKit.Steel);
            lifeIcon = UiKit.IconImage(vitals.transform, "vida", 18f, 14f, 30f, UiKit.Brick);
            lifeBar = UiKit.Bar(vitals.transform, 60f, 18f, 226f, 22f, UiKit.Brick);
            lifeText = UiKit.Text(vitals.transform, "100", UiKit.Face.Title, 30f, UiKit.Snow, 290f, 10f, 56f, 38f, TextAlignmentOptions.MidlineRight);
            armorRow = UiKit.Group(vitals.transform, "Chaleco", 0f, 48f, 360f, 28f);
            UiKit.IconImage(armorRow, "chaleco", 22f, 2f, 22f, UiKit.Badge);
            armorBar = UiKit.Bar(armorRow, 60f, 8f, 226f, 12f, UiKit.Badge);
            armorText = UiKit.Text(armorRow, "", UiKit.Face.Body, 20f, UiKit.Snow, 290f, 0f, 56f, 28f, TextAlignmentOptions.MidlineRight);
            UiKit.IconImage(vitals.transform, "energia", 22f, 80f, 22f, UiKit.Energy);
            staminaBar = UiKit.Bar(vitals.transform, 60f, 86f, 226f, 10f, UiKit.Energy);
            for (int i = 0; i < MaxChips; i++) wounds[i] = new Chip(all, UiKit.BottomLeft);

            // Hora, arma, dinero, búsqueda y barrio.
            clock = UiKit.Text(all, "", UiKit.Face.Body, 22f, UiKit.Snow, 48f, 36f, 400f, 28f, TextAlignmentOptions.MidlineRight, UiKit.TopRight).Outlined();
            weapon = UiKit.Plate(all, 48f, 72f, 280f, 92f, 18f, UiKit.Tunnel.Alpha(0.88f), UiKit.TopRight);
            weapon.Shape(18f, 2f, UiKit.Steel);
            weaponIcon = UiKit.IconImage(weapon.transform, "punos", 16f, 18f, 56f, UiKit.Snow);
            weaponName = UiKit.Text(weapon.transform, "", UiKit.Face.Body, 18f, UiKit.Ash, 88f, 8f, 176f, 24f, TextAlignmentOptions.MidlineRight);
            weaponName.overflowMode = TextOverflowModes.Ellipsis;
            magazine = UiKit.Text(weapon.transform, "", UiKit.Face.Title, 48f, UiKit.Snow, 88f, 32f, 108f, 50f, TextAlignmentOptions.MidlineRight);
            reserve = UiKit.Text(weapon.transform, "", UiKit.Face.Body, 24f, UiKit.Ash, 206f, 42f, 64f, 34f);
            reload = UiKit.Bar(weapon.transform, 18f, 82f, 244f, 5f, UiKit.Sodium);
            below = UiKit.Group(all, "Bajo el arma", 48f, 172f, 480f, 200f, UiKit.TopRight);
            money = UiKit.Text(below, "", UiKit.Face.Title, 46f, UiKit.Money, 0f, 0f, 480f, 50f, TextAlignmentOptions.MidlineRight, UiKit.TopRight).Outlined();
            badges = UiKit.Group(below, "Busqueda", 0f, 60f, 480f, 40f, UiKit.TopRight);
            UiKit.Plate(badges, 0f, 0f, 190f, 44f, 10f, UiKit.Tunnel.Alpha(0.88f), UiKit.TopRight);
            for (int i = 0; i < badge.Length; i++)
                badge[i] = UiKit.IconImage(badges, "placa", 14f + (badge.Length - 1 - i) * 42f, 4f, 36f, Color.white, UiKit.TopRight);
            phase = UiKit.Text(badges, "", UiKit.Face.Body, 20f, UiKit.Snow, 0f, 48f, 480f, 26f, TextAlignmentOptions.MidlineRight, UiKit.TopRight).Outlined();
            territory = new Chip(below, UiKit.TopRight);

            news = new Strip(all, 120f);
            order = new Strip(all, 186f);
            message = new Strip(all, 740f);

            // Mira.
            cross = UiKit.Group(all, "Mira", 0f, 0f, 0f, 0f, UiKit.Center);
            for (int i = 0; i < 4; i++) crossShadows[i] = UiKit.Fill(cross, 0f, 0f, i < 2 ? 12f : 5f, i < 2 ? 5f : 12f, Color.black, UiKit.Center);
            for (int i = 0; i < 5; i++) crossLines[i] = UiKit.Fill(cross, 0f, 0f, i < 2 ? 10f : 3f, i is 2 or 3 ? 10f : 3f, Color.white, UiKit.Center);
            hit = UiKit.Text(cross, "×", UiKit.Face.Title, 44f, Color.white, 0f, 0f, 60f, 60f, TextAlignmentOptions.Midline, UiKit.Center).Outlined();
            crossNote = UiKit.Text(cross, "Por el parabrisas no: apunta a un lado", UiKit.Face.Body, 22f, UiKit.Snow, 0f, -44f, 600f, 30f, TextAlignmentOptions.Midline, UiKit.Center).Outlined();
            crossReload = UiKit.Bar(all, 0f, -40f, 90f, 8f, UiKit.Snow, UiKit.Center);

            // Teclas.
            prompt = UiKit.Plate(all, 0f, 140f, 400f, 56f, 14f, UiKit.Tunnel.Alpha(0.92f), UiKit.Bottom);
            prompt.Shape(14f, 2f, UiKit.Steel);
            for (int i = 0; i < MaxPrompts; i++)
            {
                keyPlates[i] = UiKit.Plate(prompt.transform, 0f, 10f, 36f, 36f, 8f, UiKit.Snow);
                keyTexts[i] = UiKit.Text(keyPlates[i].transform, "", UiKit.Face.Button, 24f, UiKit.Asphalt, 0f, 0f, 36f, 36f, TextAlignmentOptions.Midline);
                promptTexts[i] = UiKit.Text(prompt.transform, "", UiKit.Face.Body, 24f, UiKit.Snow, 0f, 0f, 100f, 56f);
            }
            promptBar = UiKit.Bar(all, 0f, 124f, 320f, 10f, UiKit.Sodium, UiKit.Bottom);

            // Hospital.
            dead = UiKit.Stretch(UiKit.Group(root, "Hospital", 0f, 0f, 0f, 0f));
            UiKit.Veil(dead, new Color(0.12f, 0f, 0f, 0.55f), raycast: false);
            var band = UiKit.Plate(dead, 0f, 0f, 1100f, 220f, 40f, UiKit.Asphalt.Alpha(0.92f), UiKit.Center);
            band.Shape(40f, 3f, UiKit.Brick, withRivets: true);
            UiKit.Text(band.transform, "HOSPITALIZADO", UiKit.Face.Sign, 110f, UiKit.Brick, 0f, 24f, 1100f, 116f, TextAlignmentOptions.Midline);
            deadText = UiKit.Text(band.transform, "", UiKit.Face.Body, 26f, UiKit.Snow, 0f, 150f, 1100f, 34f, TextAlignmentOptions.Midline);
            PanelIn.On(band);
            dead.Show(false);
            root.Show(false);
        }

        Image Edge(Vector2 min, Vector2 max)
        {
            var i = UiKit.Fill(root, 0f, 0f, 0f, 0f, Color.clear);
            i.rectTransform.anchorMin = min;
            i.rectTransform.anchorMax = max;
            i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero;
            return i;
        }

        public void Show(bool on)
        {
            if (root) root.Show(on);
        }

        public void Destroy()
        {
            if (root) Object.Destroy(root.gameObject);
        }

        /// <summary>Tamaño elegido en las opciones (0.75…1.4).</summary>
        public void SetSize(float size)
        {
            if (Mathf.Approximately(size, hudSize)) return;
            hudSize = size;
            scaler.referenceResolution = new Vector2(1920f, 1080f) / Mathf.Max(0.1f, size);
        }

        public void SetDamage(float flash, float lowLife)
        {
            damage.color = new Color(0.8f, 0f, 0f, flash * 0.5f);
            edgeTop.color = edgeBottom.color = new Color(0.6f, 0f, 0f, flash);
            edgeLeft.color = edgeRight.color = new Color(0.6f, 0f, 0f, lowLife);
        }

        public void SetVitals(float life, int lifePoints, bool blink, float armor, int armorPoints, float stamina, Color staminaColor)
        {
            UiKit.SetBar(lifeBar, life);
            lifeText.Set(lifePoints.ToString());
            lifeIcon.color = blink ? UiKit.Snow : UiKit.Brick;
            vitals.SetEdge(2f, blink ? UiKit.Brick : UiKit.Steel);
            armorRow.Show(armorPoints > 0);
            if (armorPoints > 0)
            {
                UiKit.SetBar(armorBar, armor);
                armorText.Set(armorPoints.ToString());
            }
            UiKit.SetBar(staminaBar, stamina);
            staminaBar.color = staminaColor;
        }

        int woundCount;
        float woundX;

        public void BeginWounds()
        {
            woundCount = 0;
            woundX = 48f;
        }

        public void AddWound(string label, Color color)
        {
            if (woundCount >= MaxChips) return;
            var c = wounds[woundCount++];
            c.Set(label, color);
            c.Plate.Show(true);
            c.Plate.rectTransform.anchoredPosition = new Vector2(woundX, 176f);
            woundX += c.Width + 8f;
        }

        public void EndWounds()
        {
            for (int i = woundCount; i < MaxChips; i++) wounds[i].Plate.Show(false);
        }

        public void SetClock(string text) => clock.Set(text ?? "");

        /// <summary>El arma en la mano. <paramref name="capacity"/> 0: no lleva balas. <paramref name="reloading"/> negativo: no recarga.</summary>
        public void SetWeapon(string icon, string name, int rounds, int capacity, int spare, float reloading)
        {
            bool ammo = capacity > 0;
            if (icon != weaponIconName)
            {
                weaponIcon.sprite = UiKit.Icon(weaponIconName = icon);
                float h = ammo ? 92f : 64f;
                weapon.rectTransform.sizeDelta = new Vector2(280f, h);
                weaponIcon.rectTransform.anchoredPosition = new Vector2(16f, ammo ? -18f : -8f);
                weaponIcon.rectTransform.sizeDelta = Vector2.one * (ammo ? 56f : 48f);
                weaponName.rectTransform.anchoredPosition = new Vector2(88f, ammo ? -8f : -20f);
                below.anchoredPosition = new Vector2(-48f, -72f - h - 8f);
            }
            weaponName.Set(name);
            magazine.Show(ammo);
            reserve.Show(ammo);
            if (ammo)
            {
                magazine.Set(rounds.ToString());
                magazine.color = rounds == 0 ? UiKit.Brick : rounds <= capacity / 4 ? UiKit.Energy : UiKit.Snow;
                reserve.Set("/ " + spare);
            }
            bool busy = reloading >= 0f && ammo;
            reload.transform.parent.Show(busy);
            if (busy) UiKit.SetBar(reload, reloading);
        }

        public void SetMoney(int amount) => money.Set(UiKit.Dollars(amount));

        public void SetWanted(int level, Color color, string phaseText)
        {
            badges.Show(level > 0);
            for (int i = 0; i < badge.Length; i++) badge[i].color = i < level ? color : UiKit.SteelLight.Alpha(0.55f);
            phase.Set(phaseText ?? "");
            territory.Plate.rectTransform.anchoredPosition = new Vector2(0f, level <= 0 ? -58f : phaseText == null ? -112f : -142f);
        }

        public void SetTerritory(string name, Color color)
        {
            territory.Plate.Show(!string.IsNullOrEmpty(name));
            if (!string.IsNullOrEmpty(name)) territory.Set(name, color);
        }

        public void SetNews(string text) => news.Set(text, UiKit.Sodium);
        public void SetOrder(string text) => order.Set(text, UiKit.Badge);
        public void SetMessage(string text) => message.Set(text, UiKit.Snow);

        /// <summary>Mira con el hueco de la dispersión real, en grados; <paramref name="spread"/> negativo la esconde.</summary>
        public void SetCrosshair(float spread, float fov, bool blocked)
        {
            cross.Show(spread >= 0f);
            if (spread < 0f) return;
            float half = root.rect.height / 2f;
            float gap = 10f + half * Mathf.Tan(spread * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var color = blocked ? UiKit.Brick : Color.white;
            for (int i = 0; i < 4; i++)
            {
                var at = i switch { 0 => new Vector2(-gap, 0f), 1 => new Vector2(gap, 0f), 2 => new Vector2(0f, gap), _ => new Vector2(0f, -gap) };
                crossLines[i].rectTransform.anchoredPosition = crossShadows[i].rectTransform.anchoredPosition = at;
                crossLines[i].color = color;
                crossShadows[i].color = new Color(0f, 0f, 0f, 0.55f);
            }
            crossLines[4].color = color;
            crossNote.Show(blocked);
        }

        public void SetHit(bool on, bool killed)
        {
            hit.Show(on);
            hit.color = killed ? UiKit.Brick : Color.white;
        }

        public void SetReload(float progress)
        {
            crossReload.transform.parent.Show(progress >= 0f);
            if (progress >= 0f) UiKit.SetBar(crossReload, progress);
        }

        /// <summary>«F: subir  ·  Q: cubrirse» sale como dos teclas con su texto. Null: nada.</summary>
        public void SetPrompt(string hint, float progress = -1f)
        {
            prompt.Show(hint != null);
            promptBar.transform.parent.Show(hint != null && progress >= 0f);
            if (hint == null) return;
            if (progress >= 0f) UiKit.SetBar(promptBar, progress);
            if (hint == promptShown) return;
            promptShown = hint;
            var parts = hint.Split(new[] { "  ·  ", " · " }, System.StringSplitOptions.RemoveEmptyEntries);
            float x = 18f;
            for (int i = 0; i < MaxPrompts; i++)
            {
                bool on = i < parts.Length;
                var (key, text) = on ? UiTheme.SplitPrompt(parts[i]) : (null, null);
                keyPlates[i].Show(on && key != null);
                promptTexts[i].Show(on);
                if (!on) continue;
                if (i > 0) x += 28f;
                if (key != null)
                {
                    keyTexts[i].text = key;
                    float kw = Mathf.Max(36f, keyTexts[i].GetPreferredValues(key).x + 22f);
                    keyPlates[i].rectTransform.anchoredPosition = new Vector2(x, -10f);
                    keyPlates[i].rectTransform.sizeDelta = keyTexts[i].rectTransform.sizeDelta = new Vector2(kw, 36f);
                    x += kw + 12f;
                }
                promptTexts[i].text = text;
                float tw = promptTexts[i].GetPreferredValues(text).x;
                promptTexts[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
                promptTexts[i].rectTransform.sizeDelta = new Vector2(tw + 4f, 56f);
                x += tw;
            }
            prompt.rectTransform.sizeDelta = new Vector2(x + 24f, 56f);
        }

        public void SetDead(string text)
        {
            bool on = text != null;
            dead.Show(on);
            if (play.activeSelf == on) play.SetActive(!on);
            if (on) deadText.Set(text);
        }
    }
}
