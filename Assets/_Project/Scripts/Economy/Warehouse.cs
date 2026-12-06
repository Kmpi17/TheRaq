using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// El almacén del jugador (2026-12-01): estanterías y taquillas con 48 casillas, aparte del inventario y de la caja
    /// fuerte. F abre el panel: a la izquierda lo que llevas, a la derecha el almacén filtrado por categoría
    /// (<see cref="ItemCategory"/>), con lo que vale cada montón y el total. Se guarda y se saca con un clic; «Guardar el
    /// botín» mete de golpe todo lo de valor y la mercancía; «Ordenar» agrupa por categorías; y se puede **vender** lo de la
    /// categoría a la vista por el mensajero del perista (<see cref="BuyerKind.Courier"/>: menos que en mano, pero sin
    /// salir de casa). Debajo, el stock: cuántas unidades hay de cada cosa. Se guarda entre partidas en PlayerPrefs
    /// (<c>casa.almacen</c>), salvo en los tests (<see cref="SaveGame.Off"/>).
    /// </summary>
    public sealed class Warehouse : MenuInteractable
    {
        public const string PrefsKey = "casa.almacen";
        public const int DefaultSlots = 48;

        [SerializeField] int slots = DefaultSlots;
        [SerializeField] bool persist = true;

        PlayerInventory inventory;
        string note;
        int filter = -1; // −1: todo
        Vector2 stockScroll;

        public Stash Contents { get; private set; }
        public override string Prompt => "F: abrir el almacén";
        public static Warehouse Instance { get; private set; }

        bool Persist => persist && !SaveGame.Off;

        void Awake()
        {
            Contents = Persist ? Stash.Deserialize(PlayerPrefs.GetString(PrefsKey, ""), slots) : new Stash(slots);
            Instance = this;
        }

        protected override void OnOpened()
        {
            inventory = User.GetComponent<PlayerInventory>();
            note = null;
        }

        protected override void OnClosed() => Save();

        public void Save()
        {
            if (!Persist) return;
            PlayerPrefs.SetString(PrefsKey, Contents.Serialize());
            PlayerPrefs.Save();
        }

        // ---------- Operaciones (públicas para los tests) ----------

        public int Store(PlayerInventory from, int slot)
        {
            if (!from || slot < 0 || slot >= from.Items.SlotCount || from.Items[slot].IsEmpty) return 0;
            from.UnloadForStorage(slot);
            int moved = Stash.Transfer(from.Items, slot, Contents.Items);
            note = moved > 0 ? null : "El almacén está lleno";
            return moved;
        }

        public int Withdraw(PlayerInventory to, int slot)
        {
            if (!to || slot < 0 || slot >= Contents.Items.SlotCount || Contents.Items[slot].IsEmpty) return 0;
            var stack = Contents.Items[slot];
            int moved = to.Pickup(stack); // un arma sale con sus piezas
            if (moved > 0) Contents.Items.RemoveAt(slot, moved);
            note = moved > 0 ? null : "No te cabe en el inventario";
            return moved;
        }

        /// <summary>Guarda de golpe lo de valor y la mercancía que llevas. Devuelve cuántas unidades ha guardado.</summary>
        public int StoreLoot(PlayerInventory from)
        {
            if (!from) return 0;
            int total = 0;
            for (int i = 0; i < from.Items.SlotCount; i++)
            {
                var s = from.Items[i];
                if (s.IsEmpty || s.Def.Id == ItemCatalog.CashStack) continue;
                if (s.Def.Kind is ItemKind.Valuable or ItemKind.Goods) total += Store(from, i);
            }
            note = total > 0 ? $"Guardadas {total} unidades" : "No llevas nada de valor";
            return total;
        }

        /// <summary>Agrupa por categoría y por objeto, con los montones llenos primero.</summary>
        public void Sort()
        {
            var counts = Tally();
            var ids = new List<string>(counts.Keys);
            ids.Sort((a, b) =>
            {
                var da = ItemCatalog.Get(a);
                var db = ItemCatalog.Get(b);
                int c = da.Category.CompareTo(db.Category);
                return c != 0 ? c : string.CompareOrdinal(da.Name, db.Name);
            });
            var fresh = new Stash(Contents.Items.SlotCount);
            fresh.AddMoney(Contents.Money);
            foreach (var id in ids)
            {
                if (ItemCatalog.Get(id).Kind != ItemKind.Weapon)
                {
                    fresh.Items.Add(id, counts[id]);
                    continue;
                }
                for (int i = 0; i < Contents.Items.SlotCount; i++) // cada arma con sus piezas y su suciedad
                    if (Contents.Items[i].Id == id) fresh.Items.AddStack(Contents.Items[i]);
            }
            Contents = fresh;
            note = "Ordenado por categorías";
        }

        /// <summary>Cuántas unidades hay de cada cosa.</summary>
        public Dictionary<string, int> Tally()
        {
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < Contents.Items.SlotCount; i++)
            {
                var s = Contents.Items[i];
                if (s.IsEmpty) continue;
                counts.TryGetValue(s.Id, out int n);
                counts[s.Id] = n + s.Count;
            }
            return counts;
        }

        /// <summary>Lo que daría el perista en mano por todo lo de una categoría (null: todo).</summary>
        public int Value(ItemCategory? category, BuyerKind buyer = BuyerKind.Fence)
        {
            int v = 0;
            for (int i = 0; i < Contents.Items.SlotCount; i++)
            {
                var s = Contents.Items[i];
                if (s.IsEmpty || (category.HasValue && s.Def.Category != category.Value)) continue;
                v += MarketMath.StackOffer(buyer, s.Def, s.Count);
            }
            return v;
        }

        /// <summary>Vende por el mensajero todo lo de la categoría que quiera comprar. Devuelve lo cobrado.</summary>
        public int SellByCourier(PlayerInventory to, ItemCategory? category)
        {
            if (!to) return 0;
            if (WantedSystem.Instance && WantedSystem.Instance.Level > 0)
            {
                note = "El mensajero no viene con la policía detrás de ti";
                return 0;
            }
            int earned = 0, units = 0;
            for (int i = 0; i < Contents.Items.SlotCount; i++)
            {
                var s = Contents.Items[i];
                if (s.IsEmpty || (category.HasValue && s.Def.Category != category.Value)) continue;
                int price = MarketMath.Offer(BuyerKind.Courier, s.Def);
                if (price <= 0) continue;
                earned += price * s.Count;
                units += s.Count;
                Contents.Items.RemoveAt(i, s.Count);
            }
            if (earned > 0) to.AddMoney(earned);
            note = units > 0 ? $"El mensajero se lleva {units} unidades: +${earned}" : "No hay nada que quiera comprar";
            Save();
            return earned;
        }

        // ---------- Panel ----------

        static readonly ItemCategory[] Categories =
            { ItemCategory.Valuables, ItemCategory.Goods, ItemCategory.Weapons, ItemCategory.Ammo, ItemCategory.Supplies };

        ItemCategory? Filter => filter < 0 ? null : Categories[filter];

        protected override void DrawPanel()
        {
            const int cell = 70, gap = 4, invCols = 3, whCols = 8;
            float invW = invCols * (cell + gap), whW = whCols * (cell + gap);
            float w = invW + whW + 70f, h = 690f;
            var area = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
            UiTheme.Panel(area, "ALMACÉN");
            if (!inventory) return;

            float top = area.y + 86f, leftX = area.x + 20f, rightX = leftX + invW + 30f;
            GUI.Label(new Rect(leftX, area.y + 50, invW + 20, 24), "LO QUE LLEVAS", UiTheme.Header);
            int clicked;
            if ((clicked = ItemGridGui.Grid(inventory.Items, leftX, top, invCols, cell, gap)) >= 0) Store(inventory, clicked);

            // Pestañas de categoría.
            float tx = rightX;
            if (GUI.Toggle(new Rect(tx, area.y + 46, 70, 26), filter < 0, "Todo", GUI.skin.button)) filter = -1;
            tx += 74f;
            for (int i = 0; i < Categories.Length; i++)
            {
                string name = MarketMath.CategoryName(Categories[i]);
                float bw = GUI.skin.button.CalcSize(new GUIContent(name)).x + 16f;
                if (GUI.Toggle(new Rect(tx, area.y + 46, bw, 26), filter == i, name, GUI.skin.button)) filter = i;
                tx += bw + 4f;
            }
            var cat = Filter;
            if ((clicked = ItemGridGui.Grid(Contents.Items, rightX, top, whCols, cell, gap, d => !cat.HasValue || d.Category == cat.Value,
                    s => $"${MarketMath.StackOffer(BuyerKind.Fence, s.Def, s.Count)}")) >= 0)
                Withdraw(inventory, clicked);

            float gridH = ItemGridGui.Height(Contents.Items.SlotCount, whCols, cell, gap);
            float y = top + gridH + 6f;
            int used = 0;
            for (int i = 0; i < Contents.Items.SlotCount; i++) if (!Contents.Items[i].IsEmpty) used++;
            string catName = cat.HasValue ? MarketMath.CategoryName(cat.Value).ToLowerInvariant() : "todo";
            GUI.Label(new Rect(rightX, y, whW, 22), $"{used}/{Contents.Items.SlotCount} casillas · {catName}: ${Value(cat):N0} con el perista · ${Value(cat, BuyerKind.Courier):N0} por mensajero", Text);
            y += 28f;
            if (GUI.Button(new Rect(rightX, y, 150, 30), "Guardar el botín")) StoreLoot(inventory);
            if (GUI.Button(new Rect(rightX + 156, y, 100, 30), "Ordenar")) Sort();
            if (GUI.Button(new Rect(rightX + 262, y, 300, 30), $"Vender {catName} por mensajero (−{MarketMath.CourierCut * 100f:0} %)")) SellByCourier(inventory, cat);

            // Stock: cuántas hay de cada cosa.
            float invBottom = top + ItemGridGui.Height(inventory.Items.SlotCount, invCols, cell, gap) + 10f;
            GUI.Label(new Rect(leftX, invBottom, invW + 20, 22), "STOCK", UiTheme.Header);
            var tally = Tally();
            var view = new Rect(leftX, invBottom + 22f, invW + 10f, area.yMax - invBottom - 80f);
            stockScroll = GUI.BeginScrollView(view, stockScroll, new Rect(0, 0, view.width - 18f, Mathf.Max(view.height, tally.Count * 20f)));
            float sy = 0f;
            foreach (var kv in tally)
            {
                var def = ItemCatalog.Get(kv.Key);
                if (def == null) continue;
                GUI.Label(new Rect(0, sy, view.width - 18f, 20), $"{def.Name} ×{kv.Value}", UiTheme.Small);
                sy += 20f;
            }
            if (tally.Count == 0) GUI.Label(new Rect(0, 0, view.width - 18f, 20), "Vacío", UiTheme.Small);
            GUI.EndScrollView();

            string help = note ?? "Clic en una casilla para pasarla al otro lado. Las armas se guardan descargadas.   F / Esc: cerrar";
            GUI.Label(new Rect(leftX, area.yMax - 44f, w - 40, 40), help, Text);
        }
    }
}
