using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Mostrador de un local, dentro de la tienda delante del dependiente (o en la puerta si no tiene interior; lo pone
    /// el generador, <c>PrototypeSceneBuilder.Npc</c>): con F abre la lista
    /// de lo que vende (<see cref="ShopCatalog.Stock"/>) y se compra con clic. Respeta el horario del local
    /// (<see cref="ShopHours"/>): cerrado, no atiende. Con la policía buscándote tampoco. En la casa de empeños hay además
    /// una pestaña para vender lo que llevas. La ropa comprada va al armario y se pone al momento.
    /// </summary>
    public sealed class ShopCounter : MenuInteractable
    {
        [SerializeField] ShopStock stock;
        [SerializeField] string shopName;
        [SerializeField] ShopHours hours;
        [SerializeField] ShopInterior interior; // null: se compra desde la puerta
        [SerializeField] ShopRobbery robbery;   // solo la tienda de licores

        List<ShopItem> items;
        Vector2 scroll;
        bool selling;
        string feedback;
        float feedbackUntil;
        PlayerInventory inventory;
        PlayerOutfit outfit;

        public ShopStock Stock => stock;
        public string ShopName => shopName;
        public bool IsOpenNow => !hours || hours.IsOpen;
        public ShopInterior Interior => interior;
        public ShopRobbery Robbery => robbery;
        /// <summary>Con interior, hace falta el dependiente vivo detrás del mostrador.</summary>
        bool Attended => !interior || interior.HasClerk;

        /// <summary>Lo usa el generador.</summary>
        public void Configure(ShopStock stock, string shopName, ShopHours hours, ShopInterior interior = null, ShopRobbery robbery = null)
        {
            this.stock = stock;
            this.shopName = shopName;
            this.hours = hours;
            this.interior = interior;
            this.robbery = robbery;
            radius = interior ? 1.8f : 2.2f;
        }

        public override string Prompt
        {
            get
            {
                if (!IsOpenNow && !(interior && interior.PlayerInside)) return $"{shopName}: cerrado (abre a las {NpcMath.ShopOpensAt}:00)";
                if (!Attended) return $"{shopName}: no hay nadie detrás del mostrador";
                if (robbery && robbery.Banned) return $"{shopName}: «Tú aquí no compras nada. Lárgate»";
                if (Wanted) return $"{shopName}: «Con la policía detrás no te atiendo»";
                return $"F: {shopName} — {ShopCatalog.Title(stock).ToLowerInvariant()}";
            }
        }

        static bool Wanted => WantedSystem.Instance && WantedSystem.Instance.Level > 0;

        public override void Interact(PlayerInteractor player)
        {
            if (!IsOpenNow && !(interior && interior.PlayerInside)) return;
            if (!Attended || Wanted || (robbery && robbery.Banned)) return;
            base.Interact(player);
        }

        protected override void OnOpened()
        {
            items ??= ShopCatalog.Stock(stock);
            inventory = User.GetComponent<PlayerInventory>();
            outfit = User.GetComponent<PlayerOutfit>();
            selling = false;
            scroll = Vector2.zero;
            feedback = null;
        }

        /// <summary>Compra un artículo. Devuelve null si ha ido bien o el motivo si no (también para los tests).</summary>
        public string Buy(ShopItem item, PlayerInventory inv, PlayerOutfit wearer)
        {
            if (!inv) return "Sin inventario";
            bool owned = item.Clothing && wearer && wearer.Outfit.Owns(item.Id);
            int space = item.Clothing ? 0 : inv.Items.SpaceFor(item.Id);
            var why = ShopCatalog.CanBuy(item, inv.Money, owned, space);
            if (why != null) return why;
            if (item.Clothing && !wearer) return "Sin armario";
            inv.SpendMoney(item.Price);
            if (item.Clothing)
            {
                wearer.Outfit.Give(item.Id);
                wearer.Outfit.Equip(item.Id); // se la prueba al momento
            }
            else
            {
                int units = ShopCatalog.UnitsPerPurchase(item.Id);
                if (item.Mods != null) inv.Pickup(item.Stack); // un arma con piezas
                else inv.Pickup(item.Id, units);
            }
            return null;
        }

        /// <summary>Vende una unidad de la casilla en la casa de empeños. Devuelve lo cobrado (0 si no lo quieren).</summary>
        public int SellOne(int slot, PlayerInventory inv)
        {
            if (stock != ShopStock.Pawn || !inv || slot < 0 || slot >= inv.Items.SlotCount || inv.Items[slot].IsEmpty) return 0;
            string id = inv.Items[slot].Id;
            int price = ShopCatalog.SellPrice(inv.Items[slot]); // un arma, con sus piezas
            if (price <= 0) return 0;
            if (ItemCatalog.Get(id)?.Kind == ItemKind.Weapon) inv.UnloadForStorage(slot); // las balas del cargador se quedan contigo
            inv.Items.RemoveAt(slot, 1);
            inv.AddMoney(price);
            return price;
        }

        void Say(string text)
        {
            feedback = text;
            feedbackUntil = Time.unscaledTime + 2.5f;
        }

        protected override void DrawPanel()
        {
            if (!inventory) return;
            const float w = 520f, rowH = 34f;
            float listH = Mathf.Min(420f, (selling ? inventory.Items.SlotCount : items.Count) * rowH + 8f);
            float h = 130f + listH;
            var area = new Rect(Screen.width - w - 30f, Mathf.Max(10f, (Screen.height - h) / 2f), w, h);
            Swatch(area, new Color(0.06f, 0.06f, 0.07f, 0.95f)); // fondo opaco: en la calle detrás hay persianas blancas y carteles
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 14, area.y + 8, w - 28, 30), shopName.ToUpperInvariant(), Title);
            GUI.Label(new Rect(area.x + 14, area.y + 36, w - 28, 22), $"Llevas ${inventory.Money}", new GUIStyle(Text) { normal = { textColor = new Color(0.5f, 0.95f, 0.5f) } });

            float y = area.y + 62f;
            if (stock == ShopStock.Pawn)
            {
                if (GUI.Toggle(new Rect(area.x + 14, y, 110, 24), !selling, "Comprar", GUI.skin.button)) selling = false;
                if (GUI.Toggle(new Rect(area.x + 130, y, 110, 24), selling, "Vender", GUI.skin.button)) selling = true;
                y += 30f;
            }

            var view = new Rect(area.x + 10, y, w - 20, listH);
            float contentH = (selling ? inventory.Items.SlotCount : items.Count) * rowH;
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 40, contentH));
            if (selling) DrawSell(w - 40, rowH);
            else DrawBuy(w - 40, rowH);
            GUI.EndScrollView();

            string bottom = Time.unscaledTime < feedbackUntil && feedback != null ? feedback : "Haz clic para comprar.   F / Esc: salir";
            GUI.Label(new Rect(area.x + 14, area.yMax - 30, w - 28, 24), bottom, Text);
        }

        void DrawBuy(float width, float rowH)
        {
            var small = new GUIStyle(Text) { fontSize = 13 };
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var row = new Rect(0, i * rowH, width, rowH - 4);
                bool owned = it.Clothing && outfit && outfit.Outfit.Owns(it.Id);
                Color swatch = it.Clothing ? ClothingCatalog.Get(it.Id).Color : ItemCatalog.Get(it.Id)?.Color ?? Color.gray;
                Swatch(new Rect(row.x + 4, row.y + 6, 18, 18), swatch);
                string name = it.Name + (ShopCatalog.UnitsPerPurchase(it.Id) > 1 ? $" (×{ShopCatalog.UnitsPerPurchase(it.Id)})" : "");
                if (!it.Clothing && inventory.Items.Count(it.Id) > 0) name += $"   — llevas {inventory.Items.Count(it.Id)}";
                GUI.Label(new Rect(row.x + 30, row.y + 4, width - 170, rowH), name, small);
                var buy = new Rect(row.xMax - 130, row.y, 126, rowH - 6);
                if (owned)
                {
                    if (GUI.Button(buy, outfit.Outfit.Equipped(ClothingCatalog.Get(it.Id).Slot) == it.Id ? "La llevas" : "Ponérsela"))
                        outfit.Outfit.Equip(it.Id);
                }
                else if (GUI.Button(buy, $"${it.Price}"))
                {
                    var why = Buy(it, inventory, outfit);
                    Say(why ?? $"Comprado: {it.Name}");
                }
            }
        }

        void DrawSell(float width, float rowH)
        {
            var small = new GUIStyle(Text) { fontSize = 13 };
            for (int slot = 0; slot < inventory.Items.SlotCount; slot++)
            {
                var row = new Rect(0, slot * rowH, width, rowH - 4);
                var st = inventory.Items[slot];
                if (st.IsEmpty)
                {
                    GUI.Label(new Rect(row.x + 30, row.y + 4, width - 170, rowH), "—", small);
                    continue;
                }
                Swatch(new Rect(row.x + 4, row.y + 6, 18, 18), st.Def.Color);
                GUI.Label(new Rect(row.x + 30, row.y + 4, width - 170, rowH), $"{st.Def.Name} ×{st.Count}", small);
                int price = ShopCatalog.SellPrice(st);
                var sell = new Rect(row.xMax - 130, row.y, 126, rowH - 6);
                if (price <= 0) GUI.Label(sell, "No lo quieren", small);
                else if (GUI.Button(sell, $"Vender ${price}"))
                {
                    int got = SellOne(slot, inventory);
                    Say(got > 0 ? $"Vendido por ${got}" : "No lo quieren");
                }
            }
        }
    }
}
