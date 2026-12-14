using UnityEngine;

namespace GTAChiraq
{
    /// <summary>A quién se le vende (2026-12-01). Cada uno paga una parte distinta de lo que vale cada cosa.</summary>
    public enum BuyerKind
    {
        /// <summary>La casa de empeños: armas y munición al 35 %; lo robado, poco (pregunta de dónde sale); nada de género.</summary>
        Pawn,
        /// <summary>El perista: lo robado y el género bien pagados, las armas a medias. No pregunta.</summary>
        Fence,
        /// <summary>El mensajero del perista, desde tu almacén: lo mismo que el perista menos su parte.</summary>
        Courier,
    }

    /// <summary>Respuesta de un comprador al regatear.</summary>
    public enum HaggleResult { Accepted, Refused, WalkedAway }

    /// <summary>
    /// Economía de la venta (lógica pura, tests en <c>EconomyTests</c>): lo que vale cada objeto, lo que paga cada
    /// comprador y el regateo. Lo usan la casa de empeños (<see cref="ShopCatalog.SellPrice"/>), el perista
    /// (<see cref="BuyerCounter"/>) y el almacén (<see cref="Warehouse"/>).
    /// </summary>
    public static class MarketMath
    {
        /// <summary>Lo que vale una unidad: su valor de calle o, si no tiene, el precio de tienda.</summary>
        public static int BaseValue(ItemDef def)
        {
            if (def == null) return 0;
            return def.Value > 0 ? def.Value : ShopCatalog.ItemPrice(def.Id);
        }

        /// <summary>
        /// Lo que vale una unidad de esta casilla (2026-12-06): un arma vale además lo que cuestan sus piezas y su acabado
        /// metálico (cromo, oro); la cinta no suma. Pistola (450) + silenciador (400) + oro (1.000) = 1.850.
        /// </summary>
        public static int BaseValue(ItemStack stack)
        {
            var def = stack.Def;
            int value = BaseValue(def);
            if (def == null || def.Kind != ItemKind.Weapon) return value;
            foreach (var part in WeaponParts.Mounted(stack)) value += ShopCatalog.ItemPrice(part);
            return value + ShopCatalog.FinishPrice(stack.Metal);
        }

        /// <summary>Parte del valor que paga cada comprador (0: no lo quiere).</summary>
        public static float Share(BuyerKind buyer, ItemDef def)
        {
            if (def == null || def.Id == ItemCatalog.CashStack) return 0f; // el fajo ya es dinero
            if (def.Id == ItemCatalog.Package) return 0f; // los paquetes prensados solo los compra el proveedor (StreetMath.PackagePrice)
            switch (buyer)
            {
                case BuyerKind.Pawn:
                    if (def.Kind == ItemKind.Goods) return 0f;
                    if (def.Kind == ItemKind.Valuable) return def.Stolen ? 0.3f : 0.4f;
                    return ShopCatalog.PawnBuyback;
                case BuyerKind.Fence:
                case BuyerKind.Courier:
                    float share = def.Kind switch
                    {
                        ItemKind.Valuable => 0.6f,
                        ItemKind.Goods => 0.6f,
                        ItemKind.Weapon or ItemKind.Part => 0.45f, // las piezas sueltas, como las armas
                        ItemKind.Ammo => 0.3f,
                        _ => 0f,
                    };
                    return buyer == BuyerKind.Courier ? share * (1f - CourierCut) : share;
            }
            return 0f;
        }

        /// <summary>La parte que se queda el mensajero al vender desde el almacén.</summary>
        public const float CourierCut = 0.2f;

        /// <summary>Lo que ofrece por una unidad, con su humor (<paramref name="mood"/>: 1 normal; baja si le aprietas).</summary>
        public static int Offer(BuyerKind buyer, ItemDef def, float mood = 1f) =>
            Mathf.Max(0, Mathf.FloorToInt(BaseValue(def) * Share(buyer, def) * Mathf.Clamp(mood, 0.5f, 1.3f)));

        /// <summary>Lo que vale un montón entero para un comprador.</summary>
        public static int StackOffer(BuyerKind buyer, ItemDef def, int count, float mood = 1f) => Offer(buyer, def, mood) * Mathf.Max(0, count);

        /// <summary>Lo que ofrece por una unidad de esta casilla: un arma, con sus piezas y su metal (<see cref="BaseValue(ItemStack)"/>).</summary>
        public static int Offer(BuyerKind buyer, ItemStack stack, float mood = 1f) =>
            Mathf.Max(0, Mathf.FloorToInt(BaseValue(stack) * Share(buyer, stack.Def) * Mathf.Clamp(mood, 0.5f, 1.3f)));

        /// <summary>Lo que vale la casilla entera para un comprador.</summary>
        public static int StackOffer(BuyerKind buyer, ItemStack stack, float mood = 1f) => Offer(buyer, stack, mood) * Mathf.Max(0, stack.Count);

        // ---------- Regateo ----------

        /// <summary>Veces que se puede pedir más antes de que se harte y no quiera tratos un rato.</summary>
        public const int MaxRefusals = 3;
        /// <summary>Lo que tarda en volver a querer tratos si se harta (s).</summary>
        public const float SulkSeconds = 180f;
        /// <summary>Lo que baja su humor cada vez que le dices que no.</summary>
        public const float MoodDropPerRefusal = 0.06f;

        /// <summary>
        /// Probabilidad de que acepte pagar <paramref name="ask"/> veces lo que ofrecía (1.15 = un 15 % más). Pedir poco
        /// casi siempre cuela; el doble, nunca. Cada negativa anterior la baja, y la reputación en la calle la sube.
        /// </summary>
        public static float AcceptChance(float ask, int refusals, float reputation = 0f)
        {
            if (ask <= 1f) return 1f;
            float p = 1f - (ask - 1f) * 2.6f;   // +10 %: 0.74 · +20 %: 0.48 · +30 %: 0.22 · +40 %: 0
            p -= 0.12f * Mathf.Max(0, refusals);
            p += 0.15f * Mathf.Clamp(reputation, -1f, 1f);
            return Mathf.Clamp01(p);
        }

        /// <summary>Qué contesta al pedirle <paramref name="ask"/> veces su oferta, con la tirada <paramref name="roll"/> (0–1).</summary>
        public static HaggleResult Haggle(float ask, int refusals, float reputation, float roll)
        {
            if (roll < AcceptChance(ask, refusals, reputation)) return HaggleResult.Accepted;
            return refusals + 1 >= MaxRefusals ? HaggleResult.WalkedAway : HaggleResult.Refused;
        }

        /// <summary>Etiqueta de cada categoría para el almacén.</summary>
        public static string CategoryName(ItemCategory c) => c switch
        {
            ItemCategory.Weapons => "Armas",
            ItemCategory.Ammo => "Munición",
            ItemCategory.Supplies => "Suministros",
            ItemCategory.Goods => "Mercancía",
            ItemCategory.Valuables => "Objetos de valor",
            _ => "",
        };
    }

    /// <summary>
    /// Humor de un comprador concreto (no es lógica pura: usa el reloj del juego). Recuerda cuántas veces le has dicho que
    /// no en el trato actual y si se ha hartado.
    /// </summary>
    public sealed class BuyerMood
    {
        public float Mood { get; private set; } = 1f;
        public int Refusals { get; private set; }
        public float SulkUntil { get; private set; } = -1f;
        public bool Sulking => Time.time < SulkUntil;

        /// <summary>Pide <paramref name="ask"/> veces su oferta. Devuelve qué contesta y deja el humor como corresponda.</summary>
        public HaggleResult Ask(float ask, float reputation, float roll)
        {
            var r = MarketMath.Haggle(ask, Refusals, reputation, roll);
            switch (r)
            {
                case HaggleResult.Refused:
                    Refusals++;
                    Mood = Mathf.Max(0.6f, Mood - MarketMath.MoodDropPerRefusal);
                    break;
                case HaggleResult.WalkedAway:
                    Refusals = 0;
                    Mood = 1f;
                    SulkUntil = Time.time + MarketMath.SulkSeconds;
                    break;
                case HaggleResult.Accepted:
                    Refusals = 0;
                    break;
            }
            return r;
        }

        /// <summary>Trato cerrado: vuelve a estar de buenas para el siguiente.</summary>
        public void Done()
        {
            Refusals = 0;
            Mood = Mathf.MoveTowards(Mood, 1f, 0.1f);
        }
    }
}
