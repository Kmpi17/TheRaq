using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Mostrador de un local, dentro de la tienda delante del dependiente (o en la puerta si no tiene interior; lo pone
    /// el generador, <c>PrototypeSceneBuilder.Npc</c>): con F abre la lista
    /// de lo que vende (<see cref="ShopCatalog.Stock"/>) y se compra con clic. Respeta el horario del local
    /// (<see cref="ShopHours"/>): cerrado, no atiende. Con la policía buscándote tampoco. En la casa de empeños hay además
    /// una pestaña para vender lo que llevas. La ropa y los accesorios se venden probándoselos
    /// (<see cref="ClothesView"/>): lo comprado va al armario y se queda puesto; lo demás se quita al cerrar.
    /// </summary>
    public sealed class ShopCounter : MenuInteractable
    {
        [SerializeField] ShopStock stock;
        [SerializeField] string shopName;
        [SerializeField] ShopHours hours;
        [SerializeField] ShopInterior interior; // null: se compra desde la puerta
        [SerializeField] ShopRobbery robbery;   // solo la tienda de licores

        [Tooltip("Pestaña en la que se abre el panel de la ropa (None: la primera).")]
        [SerializeField] ClothingSection startSection;

        List<ShopItem> items;
        ShopView view;
        ClothesView clothes;
        Health health;
        string feedback;
        float feedbackUntil;
        PlayerInventory inventory;
        PlayerOutfit outfit;

        public ShopStock Stock => stock;
        public string ShopName => shopName;
        public bool IsOpenNow => !hours || hours.IsOpen;
        public ShopInterior Interior => interior;
        public ShopRobbery Robbery => robbery;
        /// <summary>Pestaña en la que se abre el panel de la ropa (<see cref="ClothingSection.None"/>: la primera).</summary>
        public ClothingSection StartSection
        {
            get => startSection;
            set => startSection = value;
        }
        /// <summary>El panel de la ropa, si está abierto.</summary>
        public ClothesView Clothes => clothes;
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
            feedback = null;
            if (!inventory) return;
            if (!outfit || !items.All(i => i.Clothing))
            {
                view = new ShopView(this);
                return;
            }
            clothes = ClothesView.Open(this, User.transform, startSection);
            health = User.GetComponent<Health>();
            if (!health) return;
            health.Damaged += OnHurt;
            health.Died += Close;
        }

        void OnHurt(DamageInfo hit) => Close();

        protected override void Update()
        {
            base.Update();
            if (clothes && Wanted) Close(); // con la policía detrás no se está para probarse ropa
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

        // ---------- Lo que usa el panel (ShopView) ----------

        public PlayerInventory Customer => inventory;
        public IReadOnlyList<ShopItem> Goods => items;
        public string Feedback => Time.unscaledTime < feedbackUntil ? feedback : null;
        public bool Owns(ShopItem item) => item.Clothing && outfit && outfit.Outfit.Owns(item.Id);

        /// <summary>Se la pone: la suya, para quedársela; la de la tienda, solo para verse.</summary>
        public void TryOn(ShopItem item)
        {
            if (Owns(item)) outfit.Outfit.Equip(item.Id);
            else outfit.Outfit.TryOn(item.Id);
        }

        public void StopTrying() => outfit.Outfit.StopTrying();

        public void Purchase(ShopItem item) =>
            Say(Buy(item, inventory, outfit) ?? (item.Clothing ? "Comprada. La llevas puesta." : $"Comprado: {item.Name}"));

        public void Sell(int slot)
        {
            int got = SellOne(slot, inventory);
            Say(got > 0 ? $"Vendido por {UiKit.Dollars(got)}" : "No lo quieren");
        }

        protected override void OnClosed()
        {
            view?.Destroy();
            view = null;
            if (health)
            {
                health.Damaged -= OnHurt;
                health.Died -= Close;
            }
            health = null;
            if (!clothes) return;
            if (outfit) outfit.Outfit.StopTrying();
            clothes.Close();
            clothes = null;
        }

        protected override void DrawPanel() => view?.Refresh(); // el panel es uGUI
    }
}
