using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GTAChiraq
{
    /// <summary>
    /// El panel de personalizar armas (2026-12-06, boceto <c>docs/ux/prototypes/panel-armero/</c>): F lo abre; tres
    /// columnas con tus armas de fuego, las piezas por hueco y el acabado (metal y cinta), y a la derecha cómo dispara, la
    /// suciedad con Limpiar, el total y Montar. Ratón o teclado: W/S eligen fila, A/D cambian la pieza, E monta, Esc sale.
    /// En el armero (<see cref="GunsmithMode.Gunsmith"/>) se compran piezas y acabados; en la mesa de trabajo
    /// (<see cref="GunsmithMode.Workbench"/>) solo se ponen las piezas que llevas, sin acabados, y es gratis. La lógica
    /// está en <see cref="GunsmithMath"/>.
    /// </summary>
    public sealed class GunsmithBench : MenuInteractable
    {
        [SerializeField] GunsmithMode mode = GunsmithMode.Gunsmith;
        [SerializeField] ShopHours hours;       // el armero: de 14:00 a 4:00 (null: siempre, la mesa)
        [SerializeField] ShopInterior interior; // el armero: hace falta él detrás del banco, y tranquilo

        static readonly WeaponSlot[] SlotRows = { WeaponSlot.Magazine, WeaponSlot.Muzzle, WeaponSlot.Side, WeaponSlot.Top, WeaponSlot.Stock };
        static readonly string[] MetalOptions = { null, WeaponParts.Chrome, WeaponParts.Gold };
        static readonly string[] TapeOptions = { null, WeaponParts.TapeBlack, WeaponParts.TapeWhite, WeaponParts.TapeRed };

        PlayerInventory inventory;
        int weaponSlot = -1, row;
        ItemStack draft;
        string note;

        public GunsmithMode Mode => mode;
        public bool IsOpenNow => !hours || hours.IsOpen || (interior && interior.PlayerInside);
        /// <summary>Con sótano, hace falta el armero vivo y atendiendo (no si le has sacado la escopeta).</summary>
        bool Attended => !interior || (interior.HasClerk && interior.Clerk.IsClerk);

        public override string Prompt
        {
            get
            {
                if (mode == GunsmithMode.Workbench) return "F: mesa de trabajo";
                if (!IsOpenNow) return $"Armero: cerrado (abre a las {(hours ? hours.OpensAt : GunsmithMath.OpensAt)}:00)";
                if (!Attended) return "Armero: no hay nadie en el banco";
                return "F: hablar con el armero";
            }
        }

        /// <summary>Lo usa el generador.</summary>
        public void Configure(GunsmithMode benchMode, ShopHours shopHours = null, ShopInterior shopInterior = null)
        {
            mode = benchMode;
            hours = shopHours;
            interior = shopInterior;
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!IsOpenNow || !Attended) return;
            base.Interact(player);
        }

        protected override void OnOpened()
        {
            inventory = User ? User.GetComponent<PlayerInventory>() : null;
            note = null;
            row = 0;
            var guns = Firearms();
            SelectWeapon(guns.Count > 0 ? guns[0] : -1);
        }

        /// <summary>Las casillas con un arma de fuego.</summary>
        System.Collections.Generic.List<int> Firearms()
        {
            var list = new System.Collections.Generic.List<int>();
            if (!inventory) return list;
            foreach (int s in inventory.Items.WeaponSlots())
                if (!inventory.Items[s].Def.Melee) list.Add(s);
            return list;
        }

        void SelectWeapon(int slot)
        {
            weaponSlot = slot;
            draft = slot >= 0 ? inventory.Items[slot] : default;
        }

        int Rows => mode == GunsmithMode.Gunsmith ? SlotRows.Length + 2 : SlotRows.Length;

        protected override void Update()
        {
            base.Update();
            if (!IsOpen || weaponSlot < 0) return;
            var k = Keyboard.current;
            if (k == null) return;
            if (k.wKey.wasPressedThisFrame) row = (row + Rows - 1) % Rows;
            if (k.sKey.wasPressedThisFrame) row = (row + 1) % Rows;
            if (k.aKey.wasPressedThisFrame) CycleRow(-1);
            if (k.dKey.wasPressedThisFrame) CycleRow(1);
            if (k.eKey.wasPressedThisFrame) Mount();
        }

        void CycleRow(int dir)
        {
            if (row < SlotRows.Length)
            {
                var slot = SlotRows[row];
                if (!draft.Def.Accepts(slot)) return;
                var part = WeaponParts.PartFor(slot);
                var next = draft.Mod(slot) == null ? part : null;
                if (next != null && !Selectable(slot, next)) return;
                draft = draft.WithMod(slot, next);
            }
            else if (row == SlotRows.Length) draft.Metal = Cycle(MetalOptions, draft.Metal, dir);
            else draft.Tape = Cycle(TapeOptions, draft.Tape, dir);
        }

        static string Cycle(string[] options, string current, int dir)
        {
            int i = Mathf.Max(0, Array.IndexOf(options, current));
            return options[(i + dir + options.Length) % options.Length];
        }

        /// <summary>En la mesa solo se elige una pieza que llevas (o la que ya tiene el arma).</summary>
        bool Selectable(WeaponSlot slot, string part) =>
            mode == GunsmithMode.Gunsmith || GunsmithMath.Owned(inventory.Items, part) > 0 || inventory.Items[weaponSlot].Mod(slot) == part;

        void Mount()
        {
            note = GunsmithMath.Apply(inventory.Items, weaponSlot, draft, mode, inventory.SpendMoney) ?? "Hecho";
            SelectWeapon(weaponSlot);
        }

        void Clean()
        {
            note = GunsmithMath.Clean(inventory.Items, weaponSlot, mode, inventory.SpendMoney) ?? "Limpia";
            var clean = draft;
            clean.Dirt = inventory.Items[weaponSlot].Dirt;
            draft = clean;
        }

        // ---------- Panel ----------

        protected override void DrawPanel()
        {
            const float w = 980f, h = 520f;
            var area = new Rect((UiTheme.ScreenW - w) / 2f, (UiTheme.ScreenH - h) / 2f, w, h);
            UiTheme.Panel(area);
            bool bench = mode == GunsmithMode.Workbench;
            GUI.Label(new Rect(area.x + 14, area.y + 8, 400, 30), bench ? "MESA DE TRABAJO" : "ARMERO", Title);
            string sub = bench ? "Tu piso · solo las piezas que tienes · limpiar gratis" : $"Abierto 14:00–4:00 · tu dinero: ${(inventory ? inventory.Money : 0)}";
            GUI.Label(new Rect(area.x + 14, area.y + 38, 600, 20), sub, UiTheme.Small);
            if (!inventory) return;

            float top = area.y + 66f;
            // Tus armas
            GUI.Label(new Rect(area.x + 14, top, 200, 20), "TUS ARMAS", UiTheme.Header);
            float y = top + 22f;
            var guns = Firearms();
            if (guns.Count == 0) GUI.Label(new Rect(area.x + 14, y, 200, 40), "No llevas armas de fuego.", Text);
            foreach (int s in guns)
            {
                var st = inventory.Items[s];
                int n = WeaponParts.Mounted(st).Count;
                string info = n == 0 ? "sin piezas" : n == 1 ? "1 pieza" : $"{n} piezas";
                if (st.Dirt > 0.5f) info += " · sucia";
                if (GUI.Toggle(new Rect(area.x + 14, y, 200, 40), s == weaponSlot, $"{st.Def.Name}\n{info}", GUI.skin.button) && s != weaponSlot) SelectWeapon(s);
                y += 44f;
            }
            if (weaponSlot < 0) return;

            // Piezas y acabado
            float cx = area.x + 230f, cw = 420f;
            GUI.Label(new Rect(cx, top, cw, 20), "PIEZAS (una por hueco)", UiTheme.Header);
            y = top + 22f;
            for (int i = 0; i < SlotRows.Length; i++)
            {
                var slot = SlotRows[i];
                DrawRowLabel(new Rect(cx, y, 84, 30), WeaponParts.SlotName(slot), i);
                if (!draft.Def.Accepts(slot))
                    GUI.Label(new Rect(cx + 90, y + 6, cw - 90, 24), "esta arma no tiene este hueco", UiTheme.Small);
                else
                {
                    string part = WeaponParts.PartFor(slot);
                    if (GUI.Toggle(new Rect(cx + 90, y, 90, 28), draft.Mod(slot) == null, slot == WeaponSlot.Magazine ? "Normal" : "Nada", GUI.skin.button))
                        draft = draft.WithMod(slot, null);
                    bool owned = GunsmithMath.Owned(inventory.Items, part) > 0 || inventory.Items[weaponSlot].Mod(slot) == part;
                    string tag = owned ? " · la tienes" : bench ? " · no la tienes" : $"  ${ShopCatalog.ItemPrice(part)}";
                    GUI.enabled = Selectable(slot, part);
                    if (GUI.Toggle(new Rect(cx + 186, y, cw - 186, 28), draft.Mod(slot) == part, ItemCatalog.DisplayName(part) + tag, GUI.skin.button))
                        draft = draft.WithMod(slot, part);
                    GUI.enabled = true;
                }
                y += 34f;
            }
            if (!bench)
            {
                GUI.Label(new Rect(cx, y + 4, cw, 20), "ACABADO", UiTheme.Header);
                y += 26f;
                DrawRowLabel(new Rect(cx, y, 84, 30), "Metal", SlotRows.Length);
                draft.Metal = OptionButtons(new Rect(cx + 90, y, cw - 90, 28), MetalOptions, draft.Metal, "Ninguno");
                y += 34f;
                DrawRowLabel(new Rect(cx, y, 84, 30), "Cinta", SlotRows.Length + 1);
                draft.Tape = OptionButtons(new Rect(cx + 90, y, cw - 90, 28), TapeOptions, draft.Tape, "Ninguna");
            }

            // Cómo dispara, suciedad, total y montar
            float rx = area.x + 668f, rw = 296f;
            GUI.Label(new Rect(rx, top, rw, 20), "CÓMO DISPARA", UiTheme.Header);
            y = top + 24f;
            foreach (var stat in GunsmithMath.Stats(draft))
            {
                GUI.Label(new Rect(rx, y - 3, 90, 20), stat.Name, UiTheme.Small);
                var bar = new Rect(rx + 92, y + 3, 150, 8);
                UiTheme.Fill(bar, new Color(1f, 1f, 1f, 0.07f));
                float lo = Mathf.Min(stat.Base, stat.Now), d = stat.Now - stat.Base;
                UiTheme.Fill(new Rect(bar.x, bar.y, bar.width * lo / 100f, bar.height), UiTheme.TextColor);
                if (Mathf.Abs(d) > 0.5f)
                    UiTheme.Fill(new Rect(bar.x + bar.width * lo / 100f, bar.y, bar.width * Mathf.Abs(d) / 100f, bar.height), d > 0 ? UiTheme.Money : UiTheme.Danger);
                if (Mathf.Abs(d) > 0.5f) GUI.Label(new Rect(rx + 248, y - 3, 48, 20), (d > 0 ? "+" : "") + d.ToString("0"), UiTheme.Small);
                y += 22f;
            }

            var current = inventory.Items[weaponSlot];
            GUI.Label(new Rect(rx, y + 6, rw, 20), "SUCIEDAD", UiTheme.Header);
            y += 30f;
            UiTheme.Fill(new Rect(rx, y, rw, 10), new Color(1f, 1f, 1f, 0.07f));
            UiTheme.Fill(new Rect(rx, y, rw * current.Dirt, 10), new Color(0.55f, 0.41f, 0.24f));
            y += 16f;
            GUI.Label(new Rect(rx, y, 180, 22), $"{current.Dirt * 100f:0} % · +{current.Dirt:0.0} % de encasquillarse", UiTheme.Small);
            int cleanPrice = GunsmithMath.CleanPrice(mode);
            if (GUI.Button(new Rect(rx + 186, y - 2, 110, 26), cleanPrice > 0 ? $"Limpiar ${cleanPrice}" : "Limpiar (gratis)")) Clean();

            var quote = GunsmithMath.Quote(current, draft, inventory.Items, mode);
            y += 40f;
            GUI.Label(new Rect(rx, y, 100, 24), "Total", Text);
            GUI.Label(new Rect(rx + rw - 120, y, 120, 24), quote.Ok ? (quote.Cost > 0 ? $"${quote.Cost}" : "gratis") : "—", Text);
            y += 30f;
            GUI.enabled = quote.Ok;
            if (GUI.Button(new Rect(rx, y, rw, 32), "Montar (E)")) Mount();
            GUI.enabled = true;
            if (!quote.Ok || note != null)
                GUI.Label(new Rect(rx, y + 38, rw, 40), !quote.Ok ? quote.Problem : note, UiTheme.Small);

            GUI.Label(new Rect(area.x + 14, area.yMax - 26, w - 28, 20), "W/S elegir · A/D cambiar pieza · E montar · Esc salir", UiTheme.Small);
        }

        void DrawRowLabel(Rect r, string label, int index)
        {
            if (index == row) UiTheme.Fill(new Rect(r.x - 4, r.y, 3, r.height - 2), UiTheme.Accent);
            GUI.Label(new Rect(r.x, r.y + 6, r.width, r.height), label, UiTheme.Small);
        }

        string OptionButtons(Rect r, string[] options, string current, string noneLabel)
        {
            float bw = r.width / options.Length - 4f;
            for (int i = 0; i < options.Length; i++)
            {
                string o = options[i];
                string label = o == null ? noneLabel : char.ToUpper(o[0]) + o.Substring(1) + $"  ${ShopCatalog.FinishPrice(o)}";
                if (GUI.Toggle(new Rect(r.x + i * (bw + 4f), r.y, bw, r.height), current == o, label, GUI.skin.button)) current = o;
            }
            return current;
        }
    }
}
