using System.Collections.Generic;
using System.Linq;

namespace GTAChiraq
{
    /// <summary>
    /// Sección de una tienda de ropa o de accesorios: una pestaña del panel (<see cref="ClothesView"/>), en el orden en
    /// que salen. La escena puede guardar el número: lo nuevo va al final.
    /// </summary>
    public enum ClothingSection { None, Tees, Sweatshirts, Coats, Pants, Shoes, Caps, Hats, Glasses, Chains }

    /// <summary>
    /// En qué sección cae cada estilo de prenda. Lógica pura. Un estilo nuevo que se venda tiene que estar aquí
    /// (lo comprueba <c>ClothingSectionTests</c>).
    /// </summary>
    public static class ClothingSections
    {
        /// <summary>Sección de un estilo; <see cref="ClothingSection.None"/> si no se vende (el portaplacas de la policía).</summary>
        public static ClothingSection Of(ClothingStyle style)
        {
            switch (style)
            {
                case ClothingStyle.Tee:
                case ClothingStyle.TeeGraphic:
                case ClothingStyle.TeeMemorial:
                case ClothingStyle.Jersey:
                case ClothingStyle.Polo:
                case ClothingStyle.PoloEmblem:
                case ClothingStyle.Shirt:
                    return ClothingSection.Tees;
                case ClothingStyle.Hoodie:
                case ClothingStyle.HoodieUp:
                    return ClothingSection.Sweatshirts;
                case ClothingStyle.Puffer:
                case ClothingStyle.LeatherJacket:
                case ClothingStyle.Varsity:
                case ClothingStyle.Windbreaker:
                case ClothingStyle.Vest:
                    return ClothingSection.Coats;
                case ClothingStyle.Jeans:
                case ClothingStyle.SkinnyJeans:
                case ClothingStyle.SkinnyRipped:
                case ClothingStyle.Khakis:
                case ClothingStyle.CamoCargo:
                case ClothingStyle.Sweatpants:
                    return ClothingSection.Pants;
                case ClothingStyle.Sneakers:
                case ClothingStyle.HighTops:
                case ClothingStyle.Boots:
                case ClothingStyle.BootsOpen:
                    return ClothingSection.Shoes;
                case ClothingStyle.Cap:
                case ClothingStyle.CapSticker:
                    return ClothingSection.Caps;
                case ClothingStyle.Beanie:
                case ClothingStyle.BucketHat:
                case ClothingStyle.Durag:
                case ClothingStyle.Balaclava:
                    return ClothingSection.Hats;
                case ClothingStyle.Sunglasses:
                    return ClothingSection.Glasses;
                case ClothingStyle.Chain:
                case ClothingStyle.ChainPendant:
                    return ClothingSection.Chains;
                default:
                    return ClothingSection.None;
            }
        }

        public static ClothingSection Of(ShopItem item) =>
            item.Clothing && ClothingCatalog.Get(item.Id) is { } def ? Of(def.Style) : ClothingSection.None;

        /// <summary>Rótulo de la pestaña (corto: caben cinco).</summary>
        public static string Label(ClothingSection section) => section switch
        {
            ClothingSection.Tees => "CAMISETAS",
            ClothingSection.Sweatshirts => "SUDADERAS",
            ClothingSection.Coats => "ABRIGOS",
            ClothingSection.Pants => "PANTALONES",
            ClothingSection.Shoes => "CALZADO",
            ClothingSection.Caps => "GORRAS",
            ClothingSection.Hats => "GORROS",
            ClothingSection.Glasses => "GAFAS",
            ClothingSection.Chains => "CADENAS",
            _ => "",
        };

        /// <summary>Accesorios: se ven con la cámara cerca de la cara y el cuello.</summary>
        public static bool IsAccessory(ClothingSection section) =>
            section is ClothingSection.Caps or ClothingSection.Hats or ClothingSection.Glasses or ClothingSection.Chains;

        /// <summary>Las secciones que tiene un género, en el orden de las pestañas.</summary>
        public static List<ClothingSection> In(IEnumerable<ShopItem> goods) =>
            goods.Select(Of).Where(s => s != ClothingSection.None).Distinct().OrderBy(s => s).ToList();
    }
}
