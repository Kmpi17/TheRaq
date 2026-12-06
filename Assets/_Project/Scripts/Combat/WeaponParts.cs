using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Piezas de las armas de fuego y lo que cambian al disparar (2026-12-06, mapa «personalizar las armas de fuego»).
    /// Lógica pura (tests en EditMode, <c>WeaponPartsTests</c>). Cada pieza va en su hueco (<see cref="WeaponSlot"/>),
    /// solo si el arma tiene ese hueco (<see cref="ItemDef.PartSlots"/>), y mejora algo a cambio de empeorar otra cosa:
    /// <list type="bullet">
    /// <item>cargador largo: más balas, recarga más lenta;</item>
    /// <item>silenciador: se oye poco y no salta el detector, menos alcance;</item>
    /// <item>láser: menos dispersión sin apuntar, de noche se ve el haz;</item>
    /// <item>mira de punto rojo: más precisión apuntando y la cámara se acerca, tarda más en apuntar;</item>
    /// <item>culata plegable: menos retroceso en ráfaga, tarda más en sacarla.</item>
    /// </list>
    /// El acabado (metal y cinta) es solo aspecto. Los números finos se ajustan jugando.
    /// </summary>
    public static class WeaponParts
    {
        // Acabados (solo aspecto). Metal: ninguno (null), cromo u oro. Cinta: ninguna (null), negra, blanca o roja.
        public const string Chrome = "cromo", Gold = "oro";
        public const string TapeBlack = "negra", TapeWhite = "blanca", TapeRed = "roja";
        public static readonly string[] Metals = { Chrome, Gold };
        public static readonly string[] Tapes = { TapeBlack, TapeWhite, TapeRed };

        /// <summary>Balas del cargador largo en la pistola 9 mm (como la vieja «pistola con cargador largo»).</summary>
        public const int PistolLongMagSize = 30;
        /// <summary>En las demás, el cargador largo lleva esta parte más.</summary>
        public const float LongMagScale = 1.5f;
        public const float LongMagReloadScale = 1.25f;
        public const float SuppressorRangeScale = 0.75f;
        public const float LaserHipSpreadScale = 0.7f;
        public const float RedDotAimSpreadScale = 0.6f;
        public const float RedDotAimSeconds = 0.25f;
        public const float RedDotFovScale = 0.85f;
        public const float StockRecoilScale = 0.6f;
        public const float StockBloomScale = 0.75f;
        public const float StockDrawSeconds = 0.35f;

        static readonly Dictionary<WeaponSlot, string> PartBySlot = new()
        {
            [WeaponSlot.Magazine] = ItemCatalog.PartLongMag,
            [WeaponSlot.Muzzle] = ItemCatalog.PartSuppressor,
            [WeaponSlot.Side] = ItemCatalog.PartLaser,
            [WeaponSlot.Top] = ItemCatalog.PartRedDot,
            [WeaponSlot.Stock] = ItemCatalog.PartStock,
        };

        /// <summary>La pieza que va en <paramref name="slot"/> (hay una por hueco).</summary>
        public static string PartFor(WeaponSlot slot) => PartBySlot[slot];

        /// <summary>Nombre del hueco para los paneles.</summary>
        public static string SlotName(WeaponSlot slot) => slot switch
        {
            WeaponSlot.Magazine => "Cargador",
            WeaponSlot.Muzzle => "Boca",
            WeaponSlot.Side => "Lateral",
            WeaponSlot.Top => "Encima",
            WeaponSlot.Stock => "Atrás",
            _ => "",
        };

        /// <summary>Si el arma <paramref name="weaponId"/> acepta la pieza <paramref name="partId"/>.</summary>
        public static bool CanMount(string weaponId, string partId)
        {
            var weapon = ItemCatalog.Get(weaponId);
            var part = ItemCatalog.Get(partId);
            return weapon != null && part != null && weapon.Kind == ItemKind.Weapon && part.Kind == ItemKind.Part
                   && weapon.Accepts(part.PartSlot);
        }

        /// <summary>Monta la pieza en el arma (sustituye la de su hueco). False si el arma no la acepta.</summary>
        public static bool TryMount(ref ItemStack weapon, string partId)
        {
            if (!CanMount(weapon.Id, partId)) return false;
            weapon = weapon.WithMod(ItemCatalog.Get(partId).PartSlot, partId);
            return true;
        }

        /// <summary>Las piezas montadas, en orden de hueco.</summary>
        public static List<string> Mounted(ItemStack weapon)
        {
            var list = new List<string>();
            foreach (var slot in PartBySlot.Keys)
                if (weapon.Mod(slot) is { } id) list.Add(id);
            return list;
        }

        /// <summary>Balas del cargador largo en esa arma.</summary>
        public static int LongMagSize(ItemDef weapon) =>
            weapon.Id == ItemCatalog.Pistol ? PistolLongMagSize : Mathf.RoundToInt(weapon.MagazineSize * LongMagScale);

        /// <summary>
        /// El arma tal como dispara con sus piezas: una copia de su definición con los datos cambiados (mismo id). Sin
        /// piezas, la definición de siempre. Una pieza que el arma no acepta no cuenta.
        /// </summary>
        public static ItemDef Effective(ItemStack stack)
        {
            var def = stack.Def;
            if (def == null || def.Kind != ItemKind.Weapon || string.IsNullOrEmpty(stack.Mods)) return def;
            var e = def.Clone();
            if (Has(stack, def, WeaponSlot.Magazine))
            {
                e.MagazineSize = LongMagSize(def);
                e.ReloadSeconds = def.ReloadSeconds * LongMagReloadScale;
            }
            if (Has(stack, def, WeaponSlot.Muzzle))
            {
                e.Suppressed = true;
                e.Range = def.Range * SuppressorRangeScale;
            }
            if (Has(stack, def, WeaponSlot.Side))
            {
                e.Laser = true;
                e.HipSpreadScale = def.HipSpreadScale * LaserHipSpreadScale;
            }
            if (Has(stack, def, WeaponSlot.Top))
            {
                e.AimSpreadScale = def.AimSpreadScale * RedDotAimSpreadScale;
                e.AimFovScale = def.AimFovScale * RedDotFovScale;
                e.AimSeconds = def.AimSeconds + RedDotAimSeconds;
            }
            if (Has(stack, def, WeaponSlot.Stock))
            {
                e.Recoil = def.Recoil * StockRecoilScale;
                e.Bloom = def.Bloom * StockBloomScale;
                e.DrawSeconds = def.DrawSeconds + StockDrawSeconds;
            }
            return e;
        }

        // ---------- Suciedad (2026-12-06) ----------

        /// <summary>Disparos para que un arma limpia quede del todo sucia.</summary>
        public const int ShotsToFullDirt = 600;
        /// <summary>Lo que suma a la probabilidad de encasquillarse del todo sucia (por disparo).</summary>
        public const float DirtJamChance = 0.01f;
        /// <summary>Lo que cuesta limpiar un arma en el armero (en la mesa de trabajo, gratis).</summary>
        public const int CleanPrice = 25;

        /// <summary>El arma después de un disparo: un poco más sucia.</summary>
        public static ItemStack AfterShot(ItemStack stack)
        {
            stack.Dirt = Mathf.Min(1f, stack.Dirt + 1f / ShotsToFullDirt);
            return stack;
        }

        /// <summary>El arma limpia (suciedad a 0). La usan el armero y la mesa de trabajo.</summary>
        public static ItemStack Clean(ItemStack stack)
        {
            stack.Dirt = 0f;
            return stack;
        }

        /// <summary>Probabilidad de encasquillarse en cada disparo: la propia del arma más la de la suciedad.</summary>
        public static float JamChance(ItemDef weapon, float dirt) =>
            weapon == null ? 0f : weapon.JamChance + DirtJamChance * Mathf.Clamp01(dirt);

        static bool Has(ItemStack stack, ItemDef def, WeaponSlot slot) =>
            def.Accepts(slot) && stack.Mod(slot) == PartFor(slot);
    }
}
