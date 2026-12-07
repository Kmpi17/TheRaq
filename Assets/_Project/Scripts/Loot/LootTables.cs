using System.Collections.Generic;

namespace GTAChiraq
{
    /// <summary>Qué se registra (2026-12-01): cada tipo esconde cosas distintas y se tarda más o menos en mirarlo.</summary>
    public enum LootSpot
    {
        /// <summary>Cajón o cómoda.</summary>
        Drawer,
        /// <summary>Armario.</summary>
        Closet,
        /// <summary>Colchón (debajo).</summary>
        Mattress,
        /// <summary>Sofá (entre los cojines).</summary>
        Couch,
        Fridge,
        /// <summary>Caja fuerte: lo mejor, pero se tarda y hace ruido.</summary>
        Safe,
        /// <summary>Escondite: bolsa de deporte, hueco en la pared, conducto de la calefacción.</summary>
        Stash,
        /// <summary>La mesa donde se cuenta y se reparte.</summary>
        Table,
        /// <summary>Cajas de cartón, de zapatillas.</summary>
        Box,
        /// <summary>Mueble de la tele y estanterías.</summary>
        Shelf,
        // Sitios de los pisos trap (2026-12-07). Siempre al final: la escena guarda el número.
        /// <summary>Plantación: las cuerdas con las plantas secándose; lo gordo del piso.</summary>
        DryingLines,
        /// <summary>Plantación: la mesa de recortar.</summary>
        TrimTable,
        /// <summary>Almacén: estantería con paquetes prensados.</summary>
        PackageRack,
        /// <summary>Almacén: bolsas de deporte listas para salir, con paquetes.</summary>
        DuffelBags,
        /// <summary>Almacén: la mesa larga de empaquetar.</summary>
        PackingTable,
        /// <summary>Almacén: la máquina de contar billetes del jefe.</summary>
        BillCounter,
        /// <summary>Actividad: la caja del puesto de venta, con billetes pequeños.</summary>
        CashBox,
    }

    /// <summary>
    /// Lo que hay en cada sitio que se registra, según el tipo y la dificultad de la casa (lógica pura, tests en
    /// <c>EconomyTests</c>). <c>tier</c> 0 es una casa normal de vecinos; 1–3, una trap house cada vez más gorda.
    /// </summary>
    public static class LootTables
    {
        public const int Slots = 8;

        /// <summary>Segundos registrando (manteniendo F).</summary>
        public static float SearchSeconds(LootSpot s) => s switch
        {
            LootSpot.Fridge or LootSpot.Shelf or LootSpot.Table or LootSpot.BillCounter => 1f,
            LootSpot.Drawer or LootSpot.Box or LootSpot.TrimTable or LootSpot.PackingTable or LootSpot.CashBox => 1.3f,
            LootSpot.Couch => 1.6f,
            LootSpot.Closet or LootSpot.PackageRack or LootSpot.DuffelBags => 1.8f,
            LootSpot.Mattress => 2.3f,
            LootSpot.Stash or LootSpot.DryingLines => 2.6f,
            LootSpot.Safe => 5f,
            _ => 1.5f,
        };

        /// <summary>Hasta dónde se oye registrar (m). La caja fuerte, a golpes, mucho más.</summary>
        public static float NoiseRadius(LootSpot s) => s == LootSpot.Safe ? 11f : s is LootSpot.Closet or LootSpot.Drawer ? 5f : 3.5f;

        /// <summary>Se registra agachado (está en el suelo).</summary>
        public static bool Low(LootSpot s) => s is LootSpot.Mattress or LootSpot.Couch or LootSpot.Box or LootSpot.Stash or LootSpot.Safe or LootSpot.DuffelBags;

        public static string Label(LootSpot s) => s switch
        {
            LootSpot.Drawer => "la cómoda",
            LootSpot.Closet => "el armario",
            LootSpot.Mattress => "el colchón",
            LootSpot.Couch => "el sofá",
            LootSpot.Fridge => "la nevera",
            LootSpot.Safe => "la caja fuerte",
            LootSpot.Stash => "el escondite",
            LootSpot.Table => "la mesa",
            LootSpot.Box => "las cajas",
            LootSpot.Shelf => "el mueble",
            LootSpot.DryingLines => "las cuerdas de secado",
            LootSpot.TrimTable => "la mesa de recortar",
            LootSpot.PackageRack => "la estantería",
            LootSpot.DuffelBags => "las bolsas de deporte",
            LootSpot.PackingTable => "la mesa de empaquetar",
            LootSpot.BillCounter => "la máquina de billetes",
            LootSpot.CashBox => "la caja del dinero",
            _ => "esto",
        };

        /// <summary>Probabilidad de una pieza suelta en el armario y las cajas de una trap house (el doble en la caja fuerte y el escondite).</summary>
        public const double PartChance = 0.15;

        static readonly string[] PartIds =
        {
            ItemCatalog.PartLongMag, ItemCatalog.PartSuppressor, ItemCatalog.PartLaser, ItemCatalog.PartRedDot, ItemCatalog.PartStock,
        };

        /// <summary>
        /// Los sitios que registrar de cada tipo de piso trap: con estos, el piso entero vale lo decidido con el usuario
        /// (a nivel 2, en valor de calle: vivienda ~2.000 $, plantación ~3.500, actividad ~4.500, almacén ~6.000).
        /// </summary>
        public static IReadOnlyList<LootSpot> FlatSpots(TrapFlatKind kind) => kind switch
        {
            TrapFlatKind.Grow => new[] { LootSpot.DryingLines, LootSpot.TrimTable, LootSpot.Mattress, LootSpot.Safe },
            TrapFlatKind.Warehouse => new[] { LootSpot.PackageRack, LootSpot.PackageRack, LootSpot.DuffelBags, LootSpot.PackingTable, LootSpot.BillCounter, LootSpot.Safe },
            TrapFlatKind.Home => new[] { LootSpot.Drawer, LootSpot.Drawer, LootSpot.Closet, LootSpot.Shelf, LootSpot.Stash, LootSpot.Safe },
            _ => new[] { LootSpot.CashBox, LootSpot.Table, LootSpot.Couch, LootSpot.Couch, LootSpot.Safe },
        };

        /// <summary>
        /// Llena un sitio. Mismo <paramref name="rng"/>, mismo botín. En un piso trap, <paramref name="flat"/> es su tipo:
        /// algunos sitios tienen ahí su propia tabla y los demás, la de siempre. <paramref name="worn"/>: vivienda
        /// deteriorada, con la mitad de objetos de valor.
        /// </summary>
        public static Stash Roll(LootSpot spot, int tier, System.Random rng, TrapFlatKind? flat = null, bool worn = false)
        {
            var s = new Stash(Slots);
            bool trap = tier > 0;
            int t = System.Math.Max(1, tier);
            bool P(double p) => rng.NextDouble() < p;
            int R(int a, int b) => a + rng.Next(System.Math.Max(1, b - a + 1));
            void Add(string id, int n) { if (n > 0) s.Items.Add(id, n); }
            ItemStack Gun()
            {
                double r = rng.NextDouble();
                ItemStack Plain(string id) => new() { Id = id, Count = 1 };
                if (tier >= 3 && r < 0.25) return Plain(ItemCatalog.AutoPistol);
                // La pistola con el cargador largo puesto (antes, la «pistola con cargador largo»).
                if (tier >= 2 && r < 0.45) return Plain(ItemCatalog.Pistol).WithMod(WeaponSlot.Magazine, ItemCatalog.PartLongMag);
                return Plain(r < 0.7 ? ItemCatalog.Pistol : ItemCatalog.Revolver);
            }
            // Piezas sueltas (2026-12-06): solo en trap houses y pisos trap, una al azar.
            void Part() => Add(PartIds[rng.Next(PartIds.Length)], 1);
            void GunWithAmmo()
            {
                var g = Gun();
                s.Items.AddStack(g);
                var def = g.Def;
                if (def != null && def.AmmoId != null) Add(def.AmmoId, R(6, 18));
            }

            // De 1 a t paquetes, cada uno de más con probabilidad p.
            void Packages(double p)
            {
                int n = 0;
                for (int i = 0; i < t; i++) if (P(p)) n++;
                Add(ItemCatalog.Package, System.Math.Max(1, n));
            }
            double nice = worn ? 0.5 : 1.0; // objetos de valor de la vivienda

            switch (spot)
            {
                // ---------- Pisos trap: vivienda ----------
                case LootSpot.Drawer when flat == TrapFlatKind.Home:
                    if (P(0.7)) s.AddMoney(R(10, 50) * t);
                    if (P(0.6 * nice)) Add(P(0.5) ? ItemCatalog.Watch : ItemCatalog.Jewelry, 1);
                    if (P(0.3 * nice)) Add(ItemCatalog.Phone, 1);
                    break;
                case LootSpot.Closet when flat == TrapFlatKind.Home:
                    if (P(0.8 * nice)) Add(ItemCatalog.Sneakers, R(1, 2));
                    if (P(0.3)) s.AddMoney(R(10, 60) * t);
                    if (P(PartChance)) Part();
                    break;
                case LootSpot.Shelf when flat == TrapFlatKind.Home:
                    if (P(0.7 * nice)) Add(ItemCatalog.Console, 1);
                    if (P(0.6 * nice)) Add(ItemCatalog.Laptop, 1);
                    if (P(0.4 * nice)) Add(ItemCatalog.Speaker, 1);
                    break;
                case LootSpot.Stash when flat == TrapFlatKind.Home:
                    Add(ItemCatalog.Weed, R(2, 5) * t);
                    if (P(0.3)) Add(ItemCatalog.Pills, R(1, 3) * t);
                    if (P(PartChance * 2)) Part();
                    break;
                case LootSpot.Safe when flat == TrapFlatKind.Home:
                    s.AddMoney(R(150, 350) * t);
                    if (P(0.5)) Add(ItemCatalog.CashStack, 1);
                    if (P(0.6)) Add(ItemCatalog.Jewelry, 1);
                    if (P(0.2)) GunWithAmmo();
                    if (P(PartChance * 2)) Part();
                    break;

                // ---------- Pisos trap: plantación ----------
                case LootSpot.DryingLines:
                    Add(ItemCatalog.Weed, R(26, 38) * t);
                    break;
                case LootSpot.TrimTable:
                    Add(ItemCatalog.Weed, R(10, 18) * t);
                    if (P(0.8)) Add(ItemCatalog.Scale, 1);
                    break;
                case LootSpot.Safe when flat == TrapFlatKind.Grow:
                    s.AddMoney(R(120, 260) * t);
                    if (P(0.5)) Add(ItemCatalog.CashStack, 1);
                    if (P(0.2)) GunWithAmmo();
                    if (P(PartChance * 2)) Part();
                    break;

                // ---------- Pisos trap: almacén ----------
                case LootSpot.PackageRack:
                    Packages(0.75);
                    break;
                case LootSpot.DuffelBags:
                    Packages(0.5);
                    break;
                case LootSpot.PackingTable:
                    Add(ItemCatalog.Scale, R(1, 2));
                    Add(ItemCatalog.Pills, R(2, 4) * t);
                    break;
                case LootSpot.BillCounter:
                    s.AddMoney(R(80, 160) * t);
                    break;
                case LootSpot.Safe when flat == TrapFlatKind.Warehouse:
                    s.AddMoney(R(150, 300) * t);
                    Add(ItemCatalog.CashStack, R(1, t));
                    if (P(0.2)) GunWithAmmo();
                    if (P(PartChance * 2)) Part();
                    break;

                // ---------- Pisos trap: actividad ----------
                case LootSpot.CashBox:
                    s.AddMoney(R(250, 450) * t);
                    break;
                case LootSpot.Table when flat == TrapFlatKind.Activity:
                    Add(ItemCatalog.Weed, R(5, 10) * t);
                    Add(ItemCatalog.Pills, R(2, 5) * t);
                    Add(ItemCatalog.Scale, 1);
                    break;
                case LootSpot.Couch when flat == TrapFlatKind.Activity:
                    s.AddMoney(R(5, 40) * t);
                    if (P(0.6)) Add(ItemCatalog.Phone, R(1, 2));
                    break;
                case LootSpot.Safe when flat == TrapFlatKind.Activity:
                    s.AddMoney(R(300, 600) * t);
                    Add(ItemCatalog.CashStack, R(2, 4) * t);
                    if (P(0.2)) GunWithAmmo();
                    if (P(PartChance * 2)) Part();
                    break;

                // ---------- Lo de siempre ----------
                case LootSpot.Drawer:
                    if (P(0.55)) s.AddMoney(R(5, 40) * t);
                    if (P(0.3)) Add(P(0.5) ? ItemCatalog.Watch : ItemCatalog.Jewelry, 1);
                    if (P(0.25)) Add(ItemCatalog.Phone, 1);
                    if (P(trap ? 0.35 : 0.1)) Add(ItemCatalog.Ammo9mm, R(6, 18));
                    if (P(0.2)) Add(ItemCatalog.Bandage, 1);
                    break;
                case LootSpot.Closet:
                    if (P(0.35)) Add(ItemCatalog.Sneakers, 1);
                    if (P(0.3)) s.AddMoney(R(10, 60) * t);
                    if (P(0.2)) Add(ItemCatalog.Speaker, 1);
                    if (trap && P(0.12 * t)) GunWithAmmo();
                    if (trap && P(0.15)) Add(ItemCatalog.Vest, 1);
                    if (trap && P(PartChance)) Part();
                    break;
                case LootSpot.Mattress:
                    if (P(trap ? 0.75 : 0.4)) s.AddMoney(R(40, 160) * t);
                    if (trap && P(0.25)) GunWithAmmo();
                    if (P(0.15)) Add(ItemCatalog.Jewelry, 1);
                    break;
                case LootSpot.Couch:
                    if (P(0.8)) s.AddMoney(R(2, 25));
                    if (P(0.15)) Add(ItemCatalog.Phone, 1);
                    if (trap && P(0.2)) Add(ItemCatalog.Weed, R(2, 6));
                    if (trap && P(0.1)) GunWithAmmo();
                    break;
                case LootSpot.Fridge:
                    if (P(0.6)) Add(ItemCatalog.Wings, R(1, 2));
                    if (P(0.4)) Add(ItemCatalog.EnergyDrink, R(1, 2));
                    if (trap && P(0.3)) Add(ItemCatalog.Weed, R(4, 10) * t);
                    if (trap && P(0.15)) Add(ItemCatalog.CashStack, 1);
                    break;
                case LootSpot.Safe:
                    s.AddMoney(R(250, 700) * t);
                    Add(ItemCatalog.CashStack, R(trap ? 1 : 0, t));
                    if (P(0.6)) Add(ItemCatalog.Jewelry, R(1, 2));
                    if (P(0.5)) GunWithAmmo();
                    if (trap && P(0.5)) Add(ItemCatalog.Pills, R(4, 10) * t);
                    if (P(0.3)) Add(ItemCatalog.Watch, 1);
                    if (trap && P(PartChance * 2)) Part();
                    break;
                case LootSpot.Stash:
                    Add(ItemCatalog.Weed, R(8, 20) * t);
                    if (P(0.6)) Add(ItemCatalog.Pills, R(4, 12) * t);
                    if (P(0.5)) Add(ItemCatalog.CashStack, 1);
                    if (P(0.4)) Add(ItemCatalog.Scale, 1);
                    if (P(0.2 * t)) GunWithAmmo();
                    if (trap && P(PartChance * 2)) Part();
                    break;
                case LootSpot.Table:
                    s.AddMoney(R(30, 120) * t);
                    if (P(0.7)) Add(ItemCatalog.Scale, 1);
                    if (P(0.6)) Add(ItemCatalog.Weed, R(3, 10));
                    if (P(0.4)) Add(ItemCatalog.Pills, R(2, 6));
                    if (P(0.5)) Add(ItemCatalog.Phone, R(1, 2));
                    break;
                case LootSpot.Box:
                    if (P(0.45)) Add(ItemCatalog.Sneakers, R(1, 2));
                    if (P(0.2)) Add(ItemCatalog.Console, 1);
                    if (P(0.15)) Add(ItemCatalog.Laptop, 1);
                    if (P(0.25)) Add(ItemCatalog.Speaker, 1);
                    if (trap && P(0.25)) Add(ItemCatalog.Ammo9mm, R(12, 30));
                    if (trap && P(PartChance)) Part();
                    break;
                case LootSpot.Shelf:
                    if (P(0.4)) Add(ItemCatalog.Console, 1);
                    if (P(0.25)) Add(ItemCatalog.Laptop, 1);
                    if (P(0.3)) Add(ItemCatalog.Speaker, 1);
                    if (P(0.3)) s.AddMoney(R(5, 30));
                    break;
            }
            return s;
        }
    }
}
