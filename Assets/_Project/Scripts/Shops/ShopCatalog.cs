using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Lo que vende un local (ver <see cref="ShopCatalog"/>). La escena guarda el número: lo nuevo va al final.
    /// </summary>
    public enum ShopStock
    {
        None,
        /// <summary>Alitas y bebida.</summary>
        Wings,
        /// <summary>FOOD &amp; LIQUOR (24 h) y la tienda de la gasolinera: comida, bebida y botiquín.</summary>
        Market,
        /// <summary>Casa de empeños: pistola, balas y chaleco por debajo del mostrador; además te compra lo que lleves.</summary>
        Pawn,
        /// <summary>Todo a un dólar: ropa básica (camisetas, sudaderas, pantalones, zapatillas).</summary>
        Clothes,
        /// <summary>Tienda de belleza: gorras, gorros, pañuelos, gafas y cadenas.</summary>
        Accessories,
        /// <summary>Pollo frito y bebida.</summary>
        Chicken,
        /// <summary>Porción de pizza y bebida.</summary>
        Pizza,
        /// <summary>El bar: alitas y bebida.</summary>
        Bar,
        /// <summary>
        /// Bazar del todo a un dólar, más barato que los demás (<see cref="ShopCatalog.DollarShare"/>). Todavía no lo usa
        /// ningún local: entra cuando la ropa pase a CITY FASHIONS.
        /// </summary>
        Dollar,
    }

    /// <summary>Un artículo a la venta: un objeto del inventario o una prenda.</summary>
    public readonly struct ShopItem
    {
        public readonly string Id;
        public readonly bool Clothing;
        public readonly int Price;
        /// <summary>Un arma que se vende con piezas ya montadas (<see cref="ItemStack.Mods"/>); null: de serie.</summary>
        public readonly string Mods;

        public ShopItem(string id, bool clothing, int price, string mods = null)
        {
            Id = id;
            Clothing = clothing;
            Price = price;
            Mods = mods;
        }

        /// <summary>Lo que te llevas: un arma con sus piezas, si las trae.</summary>
        public ItemStack Stack => new() { Id = Id, Count = 1, Mods = Mods };

        public string Name
        {
            get
            {
                if (Clothing) return ClothingCatalog.Get(Id)?.Name ?? Id;
                string name = ItemCatalog.DisplayName(Id);
                foreach (var part in WeaponParts.Mounted(Stack)) name += " + " + ItemCatalog.DisplayName(part).ToLowerInvariant();
                return name;
            }
        }
    }

    /// <summary>
    /// Qué vende cada local y a qué precio (dólares de la época, redondeados para el juego). Lógica pura: tests en
    /// EditMode (<c>ShopTests</c>). Lo que gana el jugador viene de los cuerpos (<c>NpcLoot</c>) y de vender en la casa de
    /// empeños, así que una pistola tiene que costar varios encargos y la comida casi nada.
    /// </summary>
    public static class ShopCatalog
    {
        static readonly Dictionary<string, int> itemPrices = new()
        {
            [ItemCatalog.Wings] = 8,
            [ItemCatalog.Chicken] = 9,
            [ItemCatalog.Pizza] = 7,
            [ItemCatalog.EnergyDrink] = 4,
            [ItemCatalog.Medkit] = 45,
            [ItemCatalog.Vest] = 220,
            [ItemCatalog.Pistol] = 450,
            [ItemCatalog.Ammo9mm] = 1, // por bala; se venden de 12 en 12
            [ItemCatalog.Bandage] = 6,
            [ItemCatalog.AutoPistol] = 900,
            [ItemCatalog.Smg] = 1200,
            [ItemCatalog.Shotgun] = 650,
            [ItemCatalog.Shells] = 2, // por cartucho; se venden de 6 en 6
            [ItemCatalog.Revolver] = 380,
            [ItemCatalog.AkPistol] = 1800,
            [ItemCatalog.CheapSmg] = 700,
            [ItemCatalog.MachinePistol] = 950,
            [ItemCatalog.Ammo38] = 1,
            [ItemCatalog.Ammo762] = 2,
            [ItemCatalog.Bat] = 35,
            [ItemCatalog.Knife] = 25,
            [ItemCatalog.Bottle] = 3,
            // Piezas de las armas (2026-12-06, mapa «personalizar las armas de fuego»): baratas; el oro, caro.
            [ItemCatalog.PartLaser] = 100,
            [ItemCatalog.PartLongMag] = 150,
            [ItemCatalog.PartRedDot] = 200,
            [ItemCatalog.PartStock] = 200,
            [ItemCatalog.PartSuppressor] = 400,
        };

        /// <summary>Precio de un acabado en el armero: cinta ~20, cromo ~300, oro ~1.000 (0: ninguno).</summary>
        public static int FinishPrice(string finish) => finish switch
        {
            WeaponParts.TapeBlack or WeaponParts.TapeWhite or WeaponParts.TapeRed => 20,
            WeaponParts.Chrome => 300,
            WeaponParts.Gold => 1000,
            _ => 0,
        };

        /// <summary>Balas por compra: un cargador.</summary>
        public const int AmmoPack = 12;

        /// <summary>Cartuchos por compra.</summary>
        public const int ShellPack = 6;

        /// <summary>La casa de empeños paga esta parte del precio (y nada por lo que no vende).</summary>
        public const float PawnBuyback = 0.35f;

        /// <summary>Precio de un objeto del inventario (0 si no se vende en ninguna tienda).</summary>
        public static int ItemPrice(string id) => id != null && itemPrices.TryGetValue(id, out var p) ? p : 0;

        /// <summary>Lo que cobra el bazar respecto al precio normal.</summary>
        public const float DollarShare = 0.75f;

        /// <summary>Precio de un objeto en una tienda concreta: el normal, salvo en el bazar.</summary>
        public static int ItemPrice(ShopStock stock, string id)
        {
            int price = ItemPrice(id);
            return stock == ShopStock.Dollar && price > 0 ? Mathf.Max(1, Mathf.RoundToInt(price * DollarShare)) : price;
        }

        /// <summary>Precio de una prenda según lo que es: un gorro o una camiseta, poco; un plumífero o una cadena de oro, bastante.</summary>
        public static int ClothingPrice(ClothingDef def)
        {
            if (def == null) return 0;
            int price = def.Style switch
            {
                ClothingStyle.Tee => 15,
                ClothingStyle.Cap or ClothingStyle.Beanie or ClothingStyle.Durag => 18,
                ClothingStyle.BucketHat => 22,
                ClothingStyle.Sweatpants => 25,
                ClothingStyle.Hoodie or ClothingStyle.HoodieUp => 40,
                ClothingStyle.Polo or ClothingStyle.Shirt => 35,
                ClothingStyle.Jeans or ClothingStyle.Khakis => 45,
                ClothingStyle.Sneakers => 70,
                ClothingStyle.Boots or ClothingStyle.BootsOpen => 90,
                ClothingStyle.CapSticker => 35,
                ClothingStyle.Vest => 30,
                ClothingStyle.TacticalVest => 85,
                ClothingStyle.TeeMemorial => 25,
                ClothingStyle.Puffer => 120,
                ClothingStyle.Jersey => 50,
                ClothingStyle.Varsity => 140,
                ClothingStyle.SkinnyJeans => 55,
                ClothingStyle.HighTops => 110,
                ClothingStyle.Sunglasses => 25,
                ClothingStyle.Chain => 180,
                ClothingStyle.ChainPendant => 260,
                ClothingStyle.LeatherJacket => 220,
                ClothingStyle.CamoCargo => 60,
                ClothingStyle.Balaclava => 20,
                ClothingStyle.TeeGraphic => 30,
                ClothingStyle.PoloEmblem => 65,
                ClothingStyle.Windbreaker => 70,
                ClothingStyle.SkinnyRipped => 60,
                _ => 30,
            };
            // Las cadenas de oro y las gafas doradas, más caras que las de plata o las negras.
            if (def.Id.Contains("oro") || def.Id.Contains("dorad")) price = Mathf.RoundToInt(price * 1.5f);
            return price;
        }

        /// <summary>Lo que da la casa de empeños por una unidad de este objeto (0: no lo quiere).</summary>
        public static int SellPrice(string id) => MarketMath.Offer(BuyerKind.Pawn, ItemCatalog.Get(id));

        /// <summary>Lo que da por una unidad de esta casilla: un arma, con sus piezas y su metal.</summary>
        public static int SellPrice(ItemStack stack) => MarketMath.Offer(BuyerKind.Pawn, stack);

        /// <summary>Lo que vende un local, en orden de estantería.</summary>
        public static List<ShopItem> Stock(ShopStock stock)
        {
            var list = new List<ShopItem>();
            void Item(string id) => list.Add(new ShopItem(id, false, ItemPrice(stock, id) * UnitsPerPurchase(id)));
            void Clothes(System.Func<ClothingDef, bool> pick)
            {
                foreach (var def in ClothingCatalog.All)
                    if (!def.Uniform && pick(def)) list.Add(new ShopItem(def.Id, true, ClothingPrice(def)));
            }
            switch (stock)
            {
                case ShopStock.Wings:
                case ShopStock.Bar:
                    Item(ItemCatalog.Wings);
                    Item(ItemCatalog.EnergyDrink);
                    break;
                case ShopStock.Chicken:
                    Item(ItemCatalog.Chicken);
                    Item(ItemCatalog.EnergyDrink);
                    break;
                case ShopStock.Pizza:
                    Item(ItemCatalog.Pizza);
                    Item(ItemCatalog.EnergyDrink);
                    break;
                case ShopStock.Dollar:
                    Item(ItemCatalog.Bandage);
                    Item(ItemCatalog.EnergyDrink);
                    Item(ItemCatalog.Bottle);
                    Item(ItemCatalog.Knife);
                    Item(ItemCatalog.Bat);
                    break;
                case ShopStock.Market:
                    Item(ItemCatalog.Wings);
                    Item(ItemCatalog.EnergyDrink);
                    Item(ItemCatalog.Bandage);
                    Item(ItemCatalog.Medkit);
                    Item(ItemCatalog.Bottle);
                    break;
                case ShopStock.Pawn:
                    Item(ItemCatalog.Pistol);
                    Item(ItemCatalog.Shotgun);
                    Item(ItemCatalog.AutoPistol);
                    Item(ItemCatalog.Smg);
                    Item(ItemCatalog.Revolver);
                    // La de siempre con el cargador largo puesto (antes «Pistola con cargador largo», 600).
                    list.Add(new ShopItem(ItemCatalog.Pistol, false, ItemPrice(ItemCatalog.Pistol) + ItemPrice(ItemCatalog.PartLongMag),
                        new ItemStack { Id = ItemCatalog.Pistol }.WithMod(WeaponSlot.Magazine, ItemCatalog.PartLongMag).Mods));
                    Item(ItemCatalog.CheapSmg);
                    Item(ItemCatalog.MachinePistol);
                    Item(ItemCatalog.AkPistol);
                    Item(ItemCatalog.Bat);
                    Item(ItemCatalog.Knife);
                    Item(ItemCatalog.Ammo9mm);
                    Item(ItemCatalog.Ammo38);
                    Item(ItemCatalog.Ammo762);
                    Item(ItemCatalog.Shells);
                    Item(ItemCatalog.Vest);
                    break;
                case ShopStock.Clothes:
                    Clothes(d => d.Slot is ClothingSlot.Torso or ClothingSlot.Legs or ClothingSlot.Feet);
                    break;
                case ShopStock.Accessories:
                    Clothes(d => d.Slot is ClothingSlot.Head or ClothingSlot.Face or ClothingSlot.Neck);
                    break;
            }
            return list;
        }

        /// <summary>Cuántas unidades da una compra (las balas van de cargador en cargador).</summary>
        public static int UnitsPerPurchase(string id) => id switch
        {
            ItemCatalog.Ammo9mm or ItemCatalog.Ammo762 => AmmoPack,
            ItemCatalog.Shells or ItemCatalog.Ammo38 => ShellPack,
            _ => 1,
        };

        /// <summary>Nombre del local en el panel y en el mapa.</summary>
        public static string Title(ShopStock stock) => stock switch
        {
            ShopStock.Wings or ShopStock.Chicken or ShopStock.Pizza or ShopStock.Bar => "Comida",
            ShopStock.Dollar => "De todo, barato",
            ShopStock.Market => "Comida y licores (24 h)",
            ShopStock.Pawn => "Casa de empeños",
            ShopStock.Clothes => "Ropa",
            ShopStock.Accessories => "Gorras, gafas y cadenas",
            _ => "",
        };

        /// <summary>
        /// Resultado de intentar comprar: lo que falta para poder hacerlo, o null si se puede. Lógica pura para los tests y
        /// para el panel.
        /// </summary>
        public static string CanBuy(ShopItem item, int money, bool owned, int space)
        {
            if (item.Clothing && owned) return "Ya la tienes";
            if (money < item.Price) return $"Te faltan ${item.Price - money}";
            if (!item.Clothing && space < UnitsPerPurchase(item.Id)) return "No te cabe";
            return null;
        }
    }
}
