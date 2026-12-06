using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Huecos de un arma de fuego donde va una pieza (2026-12-06, mapa «personalizar las armas de fuego»): una pieza por
    /// hueco. Qué pieza acepta cada arma lo decide el catálogo de piezas.
    /// </summary>
    public enum WeaponSlot { Magazine, Muzzle, Side, Top, Stock }

    /// <summary>
    /// Datos propios de cada arma, que van en su casilla (<see cref="ItemStack"/>): las piezas por hueco, el acabado
    /// (metal y cinta), la suciedad y las balas del cargador. Aquí está cómo se escriben como texto para la partida, la
    /// caja fuerte y el almacén: <c>id:cantidad</c> para lo normal y
    /// <c>id:cantidad:balas:suciedad:metal:cinta:piezas</c> para un arma (las piezas, <c>hueco.pieza+hueco.pieza</c>).
    /// Lo que no tenga campos de arma se lee como un arma de serie, limpia y descargada.
    /// </summary>
    public static class WeaponState
    {
        const char FieldSeparator = ':';
        const char ModSeparator = '+';
        const char SlotSeparator = '.';
        const int WeaponFieldCount = 7;

        /// <summary>
        /// La «Pistola con cargador largo» de antes del 2026-12-06: ya no es un arma, es la pistola 9 mm con la pieza
        /// cargador largo. Las partidas, la caja fuerte y el almacén que la tengan la convierten al leerse.
        /// </summary>
        public const string LegacyLongMagPistol = "pistola_cargador_largo";

        /// <summary>Convierte lo que ya no existe en lo que es ahora (la pistola con cargador largo).</summary>
        public static ItemStack Upgrade(ItemStack stack)
        {
            if (stack.Id != LegacyLongMagPistol) return stack;
            stack.Id = ItemCatalog.Pistol;
            return stack.WithMod(WeaponSlot.Magazine, ItemCatalog.PartLongMag);
        }

        static readonly Dictionary<WeaponSlot, string> SlotKeys = new()
        {
            [WeaponSlot.Magazine] = "cargador",
            [WeaponSlot.Muzzle] = "boca",
            [WeaponSlot.Side] = "lateral",
            [WeaponSlot.Top] = "encima",
            [WeaponSlot.Stock] = "atras",
        };

        /// <summary>La pieza puesta en <paramref name="slot"/> (null: nada).</summary>
        public static string Mod(this ItemStack stack, WeaponSlot slot)
        {
            if (string.IsNullOrEmpty(stack.Mods)) return null;
            string key = SlotKeys[slot] + SlotSeparator;
            foreach (var entry in stack.Mods.Split(ModSeparator))
                if (entry.StartsWith(key)) return entry.Substring(key.Length);
            return null;
        }

        /// <summary>La misma arma con <paramref name="pieceId"/> en <paramref name="slot"/> (null la quita).</summary>
        public static ItemStack WithMod(this ItemStack stack, WeaponSlot slot, string pieceId)
        {
            var mods = new SortedDictionary<WeaponSlot, string>();
            foreach (WeaponSlot s in SlotKeys.Keys)
            {
                string piece = s == slot ? pieceId : stack.Mod(s);
                if (!string.IsNullOrEmpty(piece)) mods[s] = piece;
            }
            var parts = new List<string>();
            foreach (var kv in mods) parts.Add(SlotKeys[kv.Key] + SlotSeparator + kv.Value);
            stack.Mods = parts.Count > 0 ? string.Join(ModSeparator.ToString(), parts) : null;
            return stack;
        }

        /// <summary>Una casilla como texto: <c>id:cantidad</c>, y en las armas además sus datos.</summary>
        public static string Encode(ItemStack stack)
        {
            var sb = new StringBuilder(stack.Id).Append(FieldSeparator).Append(stack.Count);
            if (stack.Def?.Kind != ItemKind.Weapon) return sb.ToString();
            sb.Append(FieldSeparator).Append(Mathf.Max(0, stack.Rounds))
              .Append(FieldSeparator).Append(Mathf.Clamp01(stack.Dirt).ToString("0.###", CultureInfo.InvariantCulture))
              .Append(FieldSeparator).Append(stack.Metal ?? "")
              .Append(FieldSeparator).Append(stack.Tape ?? "")
              .Append(FieldSeparator).Append(stack.Mods ?? "");
            return sb.ToString();
        }

        /// <summary>
        /// Lee una casilla escrita con <see cref="Encode"/> (o la de antes, <c>id:cantidad</c>). False si está rota.
        /// <paramref name="hasWeaponFields"/> dice si traía datos de arma (las partidas de antes no los tienen).
        /// </summary>
        public static bool TryDecode(string text, out ItemStack stack, out bool hasWeaponFields)
        {
            stack = default;
            hasWeaponFields = false;
            if (string.IsNullOrEmpty(text)) return false;
            var f = text.Split(FieldSeparator);
            if (f.Length < 2 || f[0].Length == 0 || !int.TryParse(f[1], out int count) || count <= 0) return false;
            stack = new ItemStack { Id = f[0], Count = count };
            if (f.Length < WeaponFieldCount)
            {
                stack = Upgrade(stack);
                return true;
            }
            hasWeaponFields = true;
            if (int.TryParse(f[2], out int rounds)) stack.Rounds = Mathf.Max(0, rounds);
            if (float.TryParse(f[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float dirt)) stack.Dirt = Mathf.Clamp01(dirt);
            stack.Metal = f[4].Length > 0 ? f[4] : null;
            stack.Tape = f[5].Length > 0 ? f[5] : null;
            stack.Mods = f[6].Length > 0 ? f[6] : null;
            stack = Upgrade(stack);
            return true;
        }
    }
}
