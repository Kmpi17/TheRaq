using System;
using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    public enum ItemKind { Weapon, Ammo, Consumable, Goods, Valuable, Part }

    /// <summary>Categorías del almacén (2026-12-01): cómo se agrupan los objetos al guardarlos y venderlos.</summary>
    public enum ItemCategory { Weapons, Ammo, Supplies, Goods, Valuables }

    /// <summary>Definición de un objeto (lo que es, no cuántos hay). Las armas llevan también sus datos de tiro.</summary>
    public sealed class ItemDef
    {
        public string Id, Name, Description;
        public ItemKind Kind;
        public int MaxStack = 1;
        public Color Color = Color.gray; // icono provisional: un recuadro de color
        /// <summary>
        /// Lo que vale una unidad en la calle (2026-12-01): lo que paga el mejor comprador antes de su parte. Si es 0, se
        /// usa el precio de tienda (<see cref="ShopCatalog.ItemPrice"/>). Ver <see cref="MarketMath"/>.
        /// </summary>
        public int Value;
        /// <summary>Robado: la casa de empeños pregunta de dónde sale y paga menos; el perista no pregunta.</summary>
        public bool Stolen;

        public ItemCategory Category => Kind switch
        {
            ItemKind.Weapon or ItemKind.Part => ItemCategory.Weapons,
            ItemKind.Ammo => ItemCategory.Ammo,
            ItemKind.Goods => ItemCategory.Goods,
            ItemKind.Valuable => ItemCategory.Valuables,
            _ => ItemCategory.Supplies,
        };

        // Consumibles
        public float Heal, Stamina, Armor, StaminaBoostSeconds;
        /// <summary>Para el sangrado (venda y botiquín).</summary>
        public bool StopsBleeding;
        /// <summary>Además venda los miembros: la cojera y el temblor del brazo bajan a la mitad (botiquín).</summary>
        public bool TreatsWounds;

        // Armas
        public string AmmoId;
        public int MagazineSize;
        public float Damage, FireInterval, Range, Spread, Bloom, MaxBloom, Recoil, ReloadSeconds;
        /// <summary>Dispara mientras se mantiene el botón (si no, un tiro por pulsación).</summary>
        public bool Automatic;
        /// <summary>Perdigones por disparo (escopeta); cada uno hace <see cref="Damage"/> y se abre <see cref="PelletSpread"/> grados.</summary>
        public int Pellets = 1;
        public float PelletSpread;
        /// <summary>Se lleva con las dos manos (la izquierda bajo el cañón): subfusil y escopeta.</summary>
        public bool TwoHanded;
        /// <summary>Probabilidad de encasquillarse en cada tiro (las baratas): hay que recargar para seguir.</summary>
        public float JamChance;
        // Armas blancas (2026-11-28): sin munición; pegan con el combo de los puños (PlayerCombat) y su daño.
        /// <summary>Arma blanca: <see cref="Damage"/> es el de cada golpe (el tercero del combo, ×1.6), <see cref="Range"/> el alcance.</summary>
        public bool Melee;
        /// <summary>Corta: el golpe hace sangrar (<see cref="DamageKind.Cut"/>).</summary>
        public bool Cuts;
        /// <summary>Al dar un golpe se rompe y pasa a ser este otro objeto (la botella, en botella rota).</summary>
        public string BreaksInto;
        /// <summary>Se puede tirar: apuntar y pegar la lanza (la botella).</summary>
        public bool Throwable;
        public bool UsesAmmo => !Melee && AmmoId != null;

        // Piezas (2026-12-06, mapa «personalizar las armas de fuego»). Ver WeaponParts.
        /// <summary>Huecos donde esta arma de fuego acepta una pieza (vacío: ninguno).</summary>
        public WeaponSlot[] PartSlots = Array.Empty<WeaponSlot>();
        /// <summary>En una pieza suelta (<see cref="ItemKind.Part"/>): el hueco donde va.</summary>
        public WeaponSlot PartSlot;
        /// <summary>Multiplica la dispersión sin apuntar (láser) y apuntando (mira de punto rojo).</summary>
        public float HipSpreadScale = 1f, AimSpreadScale = 1f;
        /// <summary>Lo que tarda en quedar apuntada (s): antes, dispara como sin apuntar (mira de punto rojo).</summary>
        public float AimSeconds;
        /// <summary>Lo que tarda en poder disparar después de sacarla (s) (culata plegable).</summary>
        public float DrawSeconds;
        /// <summary>Campo de visión al apuntar, multiplicado (menos de 1: la cámara se acerca; mira de punto rojo).</summary>
        public float AimFovScale = 1f;
        /// <summary>Con silenciador: se oye menos y no salta el detector de disparos.</summary>
        public bool Suppressed;
        /// <summary>Lleva láser: de noche se ve el haz.</summary>
        public bool Laser;

        public bool Accepts(WeaponSlot slot) => Array.IndexOf(PartSlots, slot) >= 0;

        /// <summary>Una copia para cambiarle los datos (el arma con sus piezas, <see cref="WeaponParts.Effective"/>).</summary>
        public ItemDef Clone() => (ItemDef)MemberwiseClone();
    }

    /// <summary>Catálogo de objetos, definido en código (como <see cref="GameInput"/>). Todo es genérico, sin marcas.</summary>
    public static class ItemCatalog
    {
        public const string Pistol = "pistola", Ammo9mm = "municion_9mm", Medkit = "botiquin", Wings = "alitas",
            Chicken = "pollo_frito", Pizza = "porcion_pizza",
            EnergyDrink = "bebida_energetica", Vest = "chaleco", Money = "dinero",
            AutoPistol = "pistola_auto", Smg = "subfusil", Shotgun = "escopeta", Shells = "cartuchos", Bandage = "venda",
            // Armas callejeras (2026-11-28, petición del usuario): genéricas, sin marcas.
            Revolver = "revolver", Ammo38 = "municion_38", AkPistol = "ak_corta", Ammo762 = "municion_762",
            CheapSmg = "subfusil_barato", MachinePistol = "subfusil_bolsillo",
            Bat = "bate", Knife = "navaja", Bottle = "botella", BrokenBottle = "botella_rota",
            // Para vender en las esquinas (2026-11-29): se compran al proveedor por el móvil (Scripts/Street).
            Weed = "hierba", Pills = "pastillas", Package = "paquete",
            // Botín (2026-12-01, trap houses y atracos): objetos de valor que solo sirven para venderlos.
            Watch = "reloj", Jewelry = "joyas", Phone = "movil_robado", Laptop = "portatil", Console = "consola",
            Speaker = "altavoz", Scale = "bascula", Sneakers = "zapatillas_caja", CashStack = "fajo",
            // Piezas de las armas de fuego (2026-12-06): una por hueco (WeaponParts).
            PartLongMag = "pieza_cargador_largo", PartSuppressor = "pieza_silenciador", PartLaser = "pieza_laser",
            PartRedDot = "pieza_punto_rojo", PartStock = "pieza_culata";

        /// <summary>Bolsitas de hierba que salen al abrir un paquete prensado (<see cref="Inventory.OpenPackage"/>).</summary>
        public const int PackageWeed = 40;

        static readonly Dictionary<string, ItemDef> items = new();

        static ItemCatalog()
        {
            Add(new ItemDef
            {
                Id = Pistol, Name = "Pistola 9 mm (prueba)", Kind = ItemKind.Weapon, Color = new Color(0.25f, 0.25f, 0.27f),
                PartSlots = new[] { WeaponSlot.Muzzle, WeaponSlot.Magazine, WeaponSlot.Side, WeaponSlot.Top },
                Description = "Pistola semiautomática de pruebas. Cargador de 12.",
                AmmoId = Ammo9mm, MagazineSize = 12, Damage = 50f, // en el pecho; cabeza mata, brazos y piernas ×0.34 (DamageModel)
                FireInterval = 0.22f, Range = 70f,
                Spread = 0.6f, Bloom = 1.2f, MaxBloom = 5f, Recoil = 1.6f, ReloadSeconds = 1.4f,
            });
            // Armas nuevas (2026-11-22, petición del usuario): genéricas, sin marcas. Las automáticas disparan mientras
            // se mantiene el botón y abren mucho la dispersión: a ráfaga larga se falla casi todo.
            Add(new ItemDef
            {
                Id = AutoPistol, Name = "Pistola 9 mm automática", Kind = ItemKind.Weapon, Color = new Color(0.2f, 0.2f, 0.24f),
                PartSlots = new[] { WeaponSlot.Muzzle, WeaponSlot.Side, WeaponSlot.Top },
                Description = "Pistola con selector de fuego automático y cargador largo de 30. Vacía el cargador en un suspiro y sube mucho: tiros cortos.",
                AmmoId = Ammo9mm, MagazineSize = 30, Damage = 50f, Automatic = true,
                FireInterval = 0.055f, Range = 60f,
                Spread = 0.9f, Bloom = 1.1f, MaxBloom = 9f, Recoil = 1.3f, ReloadSeconds = 1.7f,
            });
            Add(new ItemDef
            {
                Id = Smg, Name = "Subfusil compacto", Kind = ItemKind.Weapon, Color = new Color(0.16f, 0.17f, 0.16f), TwoHanded = true,
                PartSlots = new[] { WeaponSlot.Muzzle, WeaponSlot.Magazine, WeaponSlot.Side, WeaponSlot.Top, WeaponSlot.Stock },
                Description = "Automático, cargador de 30 de 9 mm. Más controlable que la pistola automática, pero se abre mucho en ráfaga.",
                AmmoId = Ammo9mm, MagazineSize = 30, Damage = 45f, Automatic = true,
                FireInterval = 0.075f, Range = 75f,
                Spread = 0.7f, Bloom = 0.7f, MaxBloom = 7f, Recoil = 0.9f, ReloadSeconds = 2.1f,
            });
            Add(new ItemDef
            {
                Id = Shotgun, Name = "Escopeta recortada", Kind = ItemKind.Weapon, Color = new Color(0.35f, 0.22f, 0.12f), TwoHanded = true,
                PartSlots = new[] { WeaponSlot.Side },
                Description = "Dos cañones, 8 perdigones por tiro. Letal de cerca, casi inútil a más de 15 m. Cartuchos.",
                AmmoId = Shells, MagazineSize = 2, Damage = 18f, Pellets = 8, PelletSpread = 4.5f, // 8 × 18 en el pecho a quemarropa
                FireInterval = 0.35f, Range = 30f,
                Spread = 0.8f, Bloom = 2.5f, MaxBloom = 5f, Recoil = 4.5f, ReloadSeconds = 2.4f,
            });
            // Armas callejeras (2026-11-28). Daño: el de una bala en el pecho (DamageModel); 100 de vida.
            Add(new ItemDef
            {
                Id = Revolver, Name = "Revólver .38", Kind = ItemKind.Weapon, Color = new Color(0.45f, 0.45f, 0.48f),
                PartSlots = new[] { WeaponSlot.Side, WeaponSlot.Top },
                Description = "Seis tiros, no se encasquilla y pega más que la 9 mm. Lento de recargar.",
                AmmoId = Ammo38, MagazineSize = 6, Damage = 65f,
                FireInterval = 0.38f, Range = 70f,
                Spread = 0.5f, Bloom = 1.8f, MaxBloom = 5f, Recoil = 2.6f, ReloadSeconds = 2.8f,
            });
            Add(new ItemDef
            {
                Id = AkPistol, Name = "AK corta", Kind = ItemKind.Weapon, Color = new Color(0.32f, 0.2f, 0.1f), TwoHanded = true,
                PartSlots = new[] { WeaponSlot.Magazine, WeaponSlot.Side, WeaponSlot.Top, WeaponSlot.Stock },
                Description = "Rifle recortado sin culata, 7.62 y 30 balas. Pega como un camión, pero en ráfaga no hay quien la sujete.",
                AmmoId = Ammo762, MagazineSize = 30, Damage = 75f, Automatic = true,
                FireInterval = 0.1f, Range = 90f,
                Spread = 1f, Bloom = 1.6f, MaxBloom = 11f, Recoil = 3.2f, ReloadSeconds = 2.6f,
            });
            Add(new ItemDef
            {
                Id = CheapSmg, Name = "Subfusil barato", Kind = ItemKind.Weapon, Color = new Color(0.12f, 0.12f, 0.13f), TwoHanded = true,
                PartSlots = new[] { WeaponSlot.Muzzle, WeaponSlot.Magazine, WeaponSlot.Side, WeaponSlot.Stock },
                Description = "Automático de chapa, 32 balas de 9 mm. Escupe balas a lo loco y a veces se encasquilla (R).",
                AmmoId = Ammo9mm, MagazineSize = 32, Damage = 45f, Automatic = true, JamChance = 0.025f,
                FireInterval = 0.06f, Range = 55f,
                Spread = 1.3f, Bloom = 1.4f, MaxBloom = 11f, Recoil = 1.2f, ReloadSeconds = 2.2f,
            });
            Add(new ItemDef
            {
                Id = MachinePistol, Name = "Subfusil de bolsillo", Kind = ItemKind.Weapon, Color = new Color(0.1f, 0.1f, 0.1f),
                PartSlots = new[] { WeaponSlot.Muzzle, WeaponSlot.Magazine, WeaponSlot.Side },
                Description = "Cabe en la chaqueta: 32 balas de 9 mm que se van en dos segundos. De cerca o nada.",
                AmmoId = Ammo9mm, MagazineSize = 32, Damage = 42f, Automatic = true, JamChance = 0.01f,
                FireInterval = 0.042f, Range = 45f,
                Spread = 1.4f, Bloom = 1.2f, MaxBloom = 12f, Recoil = 1f, ReloadSeconds = 1.9f,
            });
            Add(new ItemDef { Id = Ammo38, Name = "Munición .38", Kind = ItemKind.Ammo, MaxStack = 60, Color = new Color(0.8f, 0.7f, 0.35f),
                Description = "Balas para el revólver." });
            Add(new ItemDef { Id = Ammo762, Name = "Munición 7.62", Kind = ItemKind.Ammo, MaxStack = 120, Color = new Color(0.6f, 0.45f, 0.2f),
                Description = "Balas de rifle para la AK corta." });
            // Armas blancas: pegan con el combo de los puños (clic izquierdo), más fuerte y más lejos.
            Add(new ItemDef { Id = Bat, Name = "Bate", Kind = ItemKind.Weapon, Melee = true, TwoHanded = true, Color = new Color(0.55f, 0.4f, 0.22f),
                Damage = 28f, Range = 1.25f, FireInterval = 0.55f,
                Description = "Bate de madera. Golpes lentos y fuertes: el tercero tumba a cualquiera." });
            Add(new ItemDef { Id = Knife, Name = "Navaja", Kind = ItemKind.Weapon, Melee = true, Cuts = true, Color = new Color(0.7f, 0.72f, 0.75f),
                Damage = 22f, Range = 0.95f, FireInterval = 0.3f,
                Description = "Rápida y silenciosa. Cada corte hace sangrar." });
            Add(new ItemDef { Id = Bottle, Name = "Botella", Kind = ItemKind.Weapon, Melee = true, Throwable = true, BreaksInto = BrokenBottle,
                Color = new Color(0.25f, 0.45f, 0.2f), Damage = 20f, Range = 1f, FireInterval = 0.4f,
                Description = "Se rompe en la cabeza de alguien y te quedas con el cuello cortante. Apuntando, se tira." });
            Add(new ItemDef { Id = BrokenBottle, Name = "Botella rota", Kind = ItemKind.Weapon, Melee = true, Cuts = true, Color = new Color(0.3f, 0.5f, 0.25f),
                Damage = 18f, Range = 0.9f, FireInterval = 0.32f,
                Description = "Cristal roto: corta y hace sangrar." });
            Add(new ItemDef { Id = Shells, Name = "Cartuchos", Kind = ItemKind.Ammo, MaxStack = 40, Color = new Color(0.7f, 0.15f, 0.12f),
                Description = "Cartuchos de perdigones para la escopeta." });
            Add(new ItemDef { Id = Ammo9mm, Name = "Munición 9 mm", Kind = ItemKind.Ammo, MaxStack = 120, Color = new Color(0.75f, 0.6f, 0.2f),
                Description = "Balas para las pistolas de 9 mm y los subfusiles. Se usan al recargar (R)." });
            Add(new ItemDef { Id = Medkit, Name = "Botiquín", Kind = ItemKind.Consumable, MaxStack = 3, Heal = 50f, Color = new Color(0.85f, 0.15f, 0.15f),
                StopsBleeding = true, TreatsWounds = true,
                Description = "Cura 50 de vida, para el sangrado y venda los brazos y las piernas (cojeas y tiemblas la mitad)." });
            Add(new ItemDef { Id = Weed, Name = "Hierba", Kind = ItemKind.Goods, MaxStack = 40, Value = 25, Color = new Color(0.3f, 0.55f, 0.25f),
                Description = "Bolsitas para vender en tus esquinas (20–30 $ cada una). La policía te la quita si te detiene." });
            Add(new ItemDef { Id = Package, Name = "Paquete prensado", Kind = ItemKind.Goods, MaxStack = 1, Value = 1000, Color = new Color(0.62f, 0.56f, 0.36f),
                Description = $"Un bloque de hierba prensada y envuelta en film. Ocupa una casilla entera. Abierto, salen {PackageWeed} bolsitas." });
            Add(new ItemDef { Id = Pills, Name = "Pastillas", Kind = ItemKind.Goods, MaxStack = 40, Value = 50, Color = new Color(0.85f, 0.55f, 0.8f),
                Description = "Para vender en tus esquinas (40–60 $ cada una). La policía te las quita si te detiene." });
            // Objetos de valor (2026-12-01): ocupan sitio y no se usan; se venden al perista, en la casa de empeños o
            // desde el almacén. Los grandes van de uno en uno, así que llenan el inventario enseguida.
            Add(new ItemDef { Id = Watch, Name = "Reloj", Kind = ItemKind.Valuable, MaxStack = 4, Value = 160, Stolen = true,
                Color = new Color(0.78f, 0.7f, 0.45f), Description = "Reloj de acero con pinta de caro. El perista lo paga bien." });
            Add(new ItemDef { Id = Jewelry, Name = "Joyas de oro", Kind = ItemKind.Valuable, MaxStack = 5, Value = 240, Stolen = true,
                Color = new Color(0.95f, 0.78f, 0.2f), Description = "Anillos y una cadena fina de oro. Pequeño y caro." });
            Add(new ItemDef { Id = Phone, Name = "Móvil", Kind = ItemKind.Valuable, MaxStack = 4, Value = 80, Stolen = true,
                Color = new Color(0.15f, 0.18f, 0.22f), Description = "Un móvil de los buenos, bloqueado. Para piezas o para revender." });
            Add(new ItemDef { Id = Laptop, Name = "Portátil", Kind = ItemKind.Valuable, MaxStack = 1, Value = 320, Stolen = true,
                Color = new Color(0.55f, 0.57f, 0.6f), Description = "Ocupa una casilla entera. Se vende bien." });
            Add(new ItemDef { Id = Console, Name = "Consola", Kind = ItemKind.Valuable, MaxStack = 1, Value = 210, Stolen = true,
                Color = new Color(0.1f, 0.1f, 0.12f), Description = "Consola con un mando. Ocupa una casilla entera." });
            Add(new ItemDef { Id = Speaker, Name = "Altavoz", Kind = ItemKind.Valuable, MaxStack = 2, Value = 70, Stolen = true,
                Color = new Color(0.25f, 0.3f, 0.45f), Description = "Altavoz portátil con graves. Poca cosa." });
            Add(new ItemDef { Id = Scale, Name = "Báscula digital", Kind = ItemKind.Valuable, MaxStack = 3, Value = 45, Stolen = true,
                Color = new Color(0.7f, 0.72f, 0.7f), Description = "Báscula de bolsillo de las de pesar género. Vale algo." });
            Add(new ItemDef { Id = Sneakers, Name = "Zapatillas en caja", Kind = ItemKind.Valuable, MaxStack = 2, Value = 150, Stolen = true,
                Color = new Color(0.85f, 0.25f, 0.2f), Description = "Un par sin estrenar, en su caja. Se revenden rápido." });
            Add(new ItemDef { Id = CashStack, Name = "Fajo de billetes", Kind = ItemKind.Valuable, MaxStack = 10, Value = 250,
                Color = new Color(0.35f, 0.6f, 0.3f), Description = "250 $ en billetes pequeños con una goma. Úsalo desde el inventario para contarlo y quedártelo." });
            // Piezas: se montan en el armero o en la mesa de trabajo; cada una mejora algo y empeora algo (WeaponParts).
            Add(new ItemDef { Id = PartLongMag, Name = "Cargador largo", Kind = ItemKind.Part, PartSlot = WeaponSlot.Magazine,
                Color = new Color(0.3f, 0.3f, 0.32f), Description = "Más balas por cargador; se tarda más en recargar." });
            Add(new ItemDef { Id = PartSuppressor, Name = "Silenciador", Kind = ItemKind.Part, PartSlot = WeaponSlot.Muzzle,
                Color = new Color(0.18f, 0.18f, 0.2f), Description = "El disparo se oye a pocos metros y no salta el detector de disparos; menos alcance." });
            Add(new ItemDef { Id = PartLaser, Name = "Láser", Kind = ItemKind.Part, PartSlot = WeaponSlot.Side,
                Color = new Color(0.75f, 0.15f, 0.15f), Description = "Menos dispersión disparando sin apuntar; de noche se ve el haz." });
            Add(new ItemDef { Id = PartRedDot, Name = "Mira de punto rojo", Kind = ItemKind.Part, PartSlot = WeaponSlot.Top,
                Color = new Color(0.25f, 0.28f, 0.3f), Description = "Más precisión al apuntar y la cámara se acerca; se tarda más en apuntar." });
            Add(new ItemDef { Id = PartStock, Name = "Culata plegable", Kind = ItemKind.Part, PartSlot = WeaponSlot.Stock,
                Color = new Color(0.22f, 0.2f, 0.18f), Description = "Menos retroceso en ráfaga; se tarda más en sacar el arma." });
            Add(new ItemDef { Id = Bandage, Name = "Venda", Kind = ItemKind.Consumable, MaxStack = 6, Color = new Color(0.92f, 0.9f, 0.85f),
                StopsBleeding = true, Description = "Para el sangrado. No cura." });
            Add(new ItemDef { Id = Wings, Name = "Alitas fritas", Kind = ItemKind.Consumable, MaxStack = 5, Heal = 15f, Stamina = 40f,
                Color = new Color(0.8f, 0.45f, 0.15f), Description = "Cura 15 de vida y recupera energía." });
            Add(new ItemDef { Id = Chicken, Name = "Pollo frito", Kind = ItemKind.Consumable, MaxStack = 5, Heal = 18f, Stamina = 35f,
                Color = new Color(0.7f, 0.33f, 0.12f), Description = "Cura 18 de vida y recupera energía." });
            Add(new ItemDef { Id = Pizza, Name = "Porción de pizza", Kind = ItemKind.Consumable, MaxStack = 5, Heal = 12f, Stamina = 45f,
                Color = new Color(0.9f, 0.65f, 0.25f), Description = "Cura 12 de vida y recupera energía." });
            Add(new ItemDef { Id = EnergyDrink, Name = "Bebida energética", Kind = ItemKind.Consumable, MaxStack = 5, Stamina = 100f,
                StaminaBoostSeconds = 20f, Color = new Color(0.3f, 0.85f, 0.3f), Description = "Llena la energía y la recupera más rápido durante 20 s." });
            Add(new ItemDef { Id = Vest, Name = "Chaleco", Kind = ItemKind.Consumable, MaxStack = 2, Armor = 50f, Color = new Color(0.2f, 0.3f, 0.55f),
                Description = "Añade 50 de chaleco: para el 70 % del daño en el tronco hasta gastarse. No protege la cabeza, los brazos ni las piernas." });
        }

        static void Add(ItemDef def) => items[def.Id] = def;

        public static ItemDef Get(string id) => id != null && items.TryGetValue(id, out var def) ? def : null;
        public static IEnumerable<ItemDef> All => items.Values;

        /// <summary>Nombre para mostrar (también para el dinero, que no es un objeto del inventario).</summary>
        public static string DisplayName(string id) => id == Money ? "Dinero" : Get(id)?.Name ?? id;
    }

    public struct ItemStack
    {
        public string Id;
        public int Count;

        // Datos propios de cada arma (las armas no se apilan: una casilla es un arma). Ver WeaponState.
        /// <summary>Balas en el cargador de esta arma.</summary>
        public int Rounds;
        /// <summary>Suciedad de 0 (limpia) a 1 (del todo sucia).</summary>
        public float Dirt;
        /// <summary>Acabado metálico (null: ninguno).</summary>
        public string Metal;
        /// <summary>Cinta de la empuñadura (null: ninguna).</summary>
        public string Tape;
        /// <summary>Piezas por hueco, como texto (<see cref="WeaponState.Mod"/>); null: de serie.</summary>
        public string Mods;

        public bool IsEmpty => Id == null || Count <= 0;
        public ItemDef Def => ItemCatalog.Get(Id);
    }

    /// <summary>
    /// Inventario por casillas (lógica pura). Cada casilla guarda un objeto con un máximo por montón; lo que no cabe
    /// en los montones abiertos va a casillas vacías.
    /// </summary>
    public sealed class Inventory
    {
        readonly ItemStack[] slots;
        public event Action Changed;

        public Inventory(int slotCount = 12) => slots = new ItemStack[Mathf.Max(1, slotCount)];

        public int SlotCount => slots.Length;
        public ItemStack this[int index] => slots[index];

        /// <summary>Añade hasta <paramref name="count"/> y devuelve cuántos han cabido.</summary>
        public int Add(string id, int count)
        {
            var def = ItemCatalog.Get(id);
            if (def == null || count <= 0) return 0;
            int left = count;
            for (int i = 0; i < slots.Length && left > 0; i++)
            {
                if (slots[i].IsEmpty || slots[i].Id != id) continue;
                int put = Mathf.Min(left, def.MaxStack - slots[i].Count);
                slots[i].Count += put;
                left -= put;
            }
            for (int i = 0; i < slots.Length && left > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;
                int put = Mathf.Min(left, def.MaxStack);
                slots[i] = new ItemStack { Id = id, Count = put };
                left -= put;
            }
            if (left != count) Changed?.Invoke();
            return count - left;
        }

        /// <summary>
        /// Añade una casilla entera. Un arma va a una casilla vacía con sus datos (piezas, suciedad, balas); lo demás se
        /// suma como con <see cref="Add"/>. Devuelve cuántos han cabido y, en <paramref name="slot"/>, dónde ha ido el
        /// arma (−1 si no es un arma o no cabe).
        /// </summary>
        public int AddStack(ItemStack stack, out int slot)
        {
            slot = -1;
            var def = stack.Def;
            if (def == null || stack.Count <= 0) return 0;
            if (def.Kind != ItemKind.Weapon) return Add(stack.Id, stack.Count);
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty) continue;
                stack.Count = 1;
                slots[i] = stack;
                slot = i;
                Changed?.Invoke();
                return 1;
            }
            return 0;
        }

        public int AddStack(ItemStack stack) => AddStack(stack, out _);

        /// <summary>Cambia los datos del arma de la casilla <paramref name="index"/> (el objeto no cambia).</summary>
        public void SetWeaponState(int index, ItemStack state)
        {
            if (index < 0 || index >= slots.Length || slots[index].IsEmpty || slots[index].Id != state.Id) return;
            state.Count = slots[index].Count;
            slots[index] = state;
            Changed?.Invoke();
        }

        /// <summary>Casillas con un arma, en orden (dos armas iguales son dos casillas).</summary>
        public List<int> WeaponSlots()
        {
            var list = new List<int>();
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty && slots[i].Def?.Kind == ItemKind.Weapon) list.Add(i);
            return list;
        }

        /// <summary>Primera casilla con <paramref name="id"/> (−1 si no hay).</summary>
        public int FirstSlotOf(string id)
        {
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty && slots[i].Id == id) return i;
            return -1;
        }

        /// <summary>Quita hasta <paramref name="count"/> (de las últimas casillas primero) y devuelve cuántos ha quitado.</summary>
        public int Remove(string id, int count)
        {
            int left = count;
            for (int i = slots.Length - 1; i >= 0 && left > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].Id != id) continue;
                left -= TakeFrom(i, left);
            }
            if (left != count) Changed?.Invoke();
            return count - left;
        }

        public int RemoveAt(int index, int count)
        {
            if (index < 0 || index >= slots.Length || slots[index].IsEmpty || count <= 0) return 0;
            int taken = TakeFrom(index, count);
            Changed?.Invoke();
            return taken;
        }

        int TakeFrom(int i, int count)
        {
            int take = Mathf.Min(count, slots[i].Count);
            slots[i].Count -= take;
            if (slots[i].Count <= 0) slots[i] = default;
            return take;
        }

        public int Count(string id)
        {
            int total = 0;
            foreach (var s in slots)
                if (!s.IsEmpty && s.Id == id) total += s.Count;
            return total;
        }

        public bool Has(string id) => Count(id) > 0;

        /// <summary>
        /// Abre el paquete prensado de la casilla: se va y deja <see cref="ItemCatalog.PackageWeed"/> de hierba. La hierba
        /// necesita su sitio con el paquete aún sin abrir; si no cabe entera, no se abre y no cambia nada.
        /// </summary>
        public bool OpenPackage(int index)
        {
            if (index < 0 || index >= slots.Length || slots[index].IsEmpty || slots[index].Id != ItemCatalog.Package) return false;
            if (SpaceFor(ItemCatalog.Weed) < ItemCatalog.PackageWeed) return false;
            RemoveAt(index, 1);
            Add(ItemCatalog.Weed, ItemCatalog.PackageWeed);
            return true;
        }

        /// <summary>Cuántos más de <paramref name="id"/> caben.</summary>
        public int SpaceFor(string id)
        {
            var def = ItemCatalog.Get(id);
            if (def == null) return 0;
            int space = 0;
            foreach (var s in slots)
                space += s.IsEmpty ? def.MaxStack : s.Id == id ? def.MaxStack - s.Count : 0;
            return space;
        }

        /// <summary>Armas que hay, en el orden de las casillas y sin repetir.</summary>
        public List<ItemDef> Weapons()
        {
            var list = new List<ItemDef>();
            foreach (var s in slots)
            {
                var def = s.IsEmpty ? null : s.Def;
                if (def != null && def.Kind == ItemKind.Weapon && !list.Contains(def)) list.Add(def);
            }
            return list;
        }
    }
}
