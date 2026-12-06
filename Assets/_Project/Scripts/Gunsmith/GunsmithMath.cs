using System;
using System.Collections.Generic;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Dónde se personaliza un arma: el armero (compra y monta, acabados, limpiar por $25) o la mesa de casa (gratis).</summary>
    public enum GunsmithMode
    {
        /// <summary>El armero: piezas y acabados, comprados o tuyos; limpiar cuesta <see cref="WeaponParts.CleanPrice"/>.</summary>
        Gunsmith,
        /// <summary>La mesa de trabajo del piso: solo las piezas que tienes, sin acabados, y todo gratis.</summary>
        Workbench,
    }

    /// <summary>Lo que cuesta dejar un arma como en el borrador, o por qué no se puede.</summary>
    public readonly struct GunsmithQuote
    {
        public readonly int Cost;
        /// <summary>Por qué no se puede (null: se puede).</summary>
        public readonly string Problem;

        public GunsmithQuote(int cost, string problem)
        {
            Cost = cost;
            Problem = problem;
        }

        public bool Ok => Problem == null;
    }

    /// <summary>
    /// El armero y la mesa de trabajo (2026-12-06, mapa «personalizar las armas de fuego»): lógica pura del panel
    /// (<see cref="GunsmithBench"/>), con tests en EditMode (<c>GunsmithTests</c>). Se parte del arma de una casilla y de
    /// un borrador (la misma arma con las piezas y el acabado elegidos). Una pieza que llevas suelta en el inventario no
    /// se cobra: se gasta. Las que se quitan vuelven al inventario como piezas sueltas.
    /// </summary>
    public static class GunsmithMath
    {
        /// <summary>Horario del armero: de 14:00 a 4:00 (pasa la medianoche).</summary>
        public const int OpensAt = 14, ClosesAt = 4;

        /// <summary>Si el armero está abierto a esa hora.</summary>
        public static bool IsOpenAt(float hour) => NpcMath.OpenBetween(hour, OpensAt, ClosesAt);

        /// <summary>Cuántas piezas sueltas de <paramref name="partId"/> llevas.</summary>
        public static int Owned(Inventory items, string partId) => items != null ? items.Count(partId) : 0;

        /// <summary>Si la pieza del borrador para ese hueco se paga (no la llevas suelta y no estaba ya puesta).</summary>
        public static bool PieceIsBought(ItemStack current, ItemStack draft, WeaponSlot slot, Inventory items)
        {
            string want = draft.Mod(slot);
            return want != null && want != current.Mod(slot) && Owned(items, want) <= 0;
        }

        /// <summary>Lo que cuesta pasar de <paramref name="current"/> a <paramref name="draft"/>, o por qué no se puede.</summary>
        public static GunsmithQuote Quote(ItemStack current, ItemStack draft, Inventory items, GunsmithMode mode)
        {
            if (current.Id != draft.Id || current.Def?.Kind != ItemKind.Weapon) return new GunsmithQuote(0, "Elige un arma");
            int cost = 0;
            foreach (WeaponSlot slot in Enum.GetValues(typeof(WeaponSlot)))
            {
                string want = draft.Mod(slot);
                if (want == null || want == current.Mod(slot)) continue;
                if (!WeaponParts.CanMount(draft.Id, want)) return new GunsmithQuote(0, "Esta arma no tiene ese hueco");
                if (Owned(items, want) > 0) continue; // la llevas: no se cobra
                if (mode == GunsmithMode.Workbench) return new GunsmithQuote(0, $"No tienes {ItemCatalog.DisplayName(want).ToLowerInvariant()}");
                cost += ShopCatalog.ItemPrice(want);
            }
            bool finishChanged = draft.Metal != current.Metal || draft.Tape != current.Tape;
            if (finishChanged && mode == GunsmithMode.Workbench) return new GunsmithQuote(0, "Los acabados solo los pone el armero");
            if (draft.Metal != current.Metal) cost += ShopCatalog.FinishPrice(draft.Metal);
            if (draft.Tape != current.Tape) cost += ShopCatalog.FinishPrice(draft.Tape);
            return new GunsmithQuote(cost, null);
        }

        /// <summary>
        /// Deja el arma de la casilla <paramref name="slot"/> como el borrador: cobra con <paramref name="pay"/> (si hace
        /// falta), gasta las piezas sueltas que se usan, devuelve al inventario las que se quitan y saca las balas que no
        /// caben si se quita el cargador largo. Devuelve null si ha ido bien o lo que ha fallado.
        /// </summary>
        public static string Apply(Inventory items, int slot, ItemStack draft, GunsmithMode mode, Func<int, bool> pay)
        {
            if (items == null || slot < 0 || slot >= items.SlotCount) return "Elige un arma";
            var current = items[slot];
            var quote = Quote(current, draft, items, mode);
            if (!quote.Ok) return quote.Problem;

            var used = new List<string>();
            var removed = new List<string>();
            foreach (WeaponSlot s in Enum.GetValues(typeof(WeaponSlot)))
            {
                string was = current.Mod(s), want = draft.Mod(s);
                if (was == want) continue;
                if (want != null && Owned(items, want) > 0) used.Add(want);
                if (was != null) removed.Add(was);
            }
            if (FreeSlots(items, used) < removed.Count) return "No te caben las piezas que quitas";
            if (quote.Cost > 0 && (pay == null || !pay(quote.Cost))) return "No te llega el dinero";

            foreach (var id in used) items.Remove(id, 1);
            var result = draft;
            result.Rounds = current.Rounds;
            result.Dirt = current.Dirt;
            int fits = WeaponParts.Effective(result).MagazineSize;
            if (result.Rounds > fits)
            {
                var def = current.Def;
                if (def.UsesAmmo) items.Add(def.AmmoId, result.Rounds - fits); // sin el cargador largo, lo que sobra al bolsillo
                result.Rounds = fits;
            }
            items.SetWeaponState(slot, result);
            foreach (var id in removed) items.Add(id, 1);
            return null;
        }

        /// <summary>Lo que cuesta limpiar el arma: $25 en el armero, nada en la mesa.</summary>
        public static int CleanPrice(GunsmithMode mode) => mode == GunsmithMode.Gunsmith ? WeaponParts.CleanPrice : 0;

        /// <summary>Limpia el arma de la casilla (cobra en el armero). Null si ha ido bien o lo que ha fallado.</summary>
        public static string Clean(Inventory items, int slot, GunsmithMode mode, Func<int, bool> pay)
        {
            if (items == null || slot < 0 || slot >= items.SlotCount || items[slot].Def?.Kind != ItemKind.Weapon) return "Elige un arma";
            if (items[slot].Dirt <= 0f) return "Ya está limpia";
            int price = CleanPrice(mode);
            if (price > 0 && (pay == null || !pay(price))) return "No te llega el dinero";
            items.SetWeaponState(slot, WeaponParts.Clean(items[slot]));
            return null;
        }

        /// <summary>Casillas libres después de gastar las piezas de <paramref name="used"/> (las que van de una en una liberan la suya).</summary>
        static int FreeSlots(Inventory items, List<string> used)
        {
            int free = 0;
            for (int i = 0; i < items.SlotCount; i++)
                if (items[i].IsEmpty) free++;
            foreach (var id in used)
                if (items.Count(id) == 1) free++;
            return free;
        }

        // ---------- Cómo dispara (las barras del panel) ----------

        /// <summary>Una barra del panel: nombre, valor de serie y con las piezas (0–100, más es mejor), y si mejora.</summary>
        public readonly struct Stat
        {
            public readonly string Name;
            public readonly float Base, Now;

            public Stat(string name, float before, float now)
            {
                Name = name;
                Base = Mathf.Clamp(before, 0f, 100f);
                Now = Mathf.Clamp(now, 0f, 100f);
            }
        }

        /// <summary>Precisión, retroceso, recarga, ruido y desenfunde del arma de serie y con las piezas del borrador.</summary>
        public static Stat[] Stats(ItemStack draft)
        {
            var b = draft.Def;
            var e = WeaponParts.Effective(draft);
            float Precision(ItemDef d) => 100f - 30f * d.Spread * (d.AimSpreadScale + d.HipSpreadScale) / 2f - 40f * d.AimSeconds;
            float Recoil(ItemDef d) => 100f - 18f * d.Recoil;
            float Reload(ItemDef d) => 100f - 25f * d.ReloadSeconds;
            float Quiet(ItemDef d) => d.Suppressed ? 75f : 10f;
            float Draw(ItemDef d) => 90f - 100f * d.DrawSeconds;
            return new[]
            {
                new Stat("Precisión", Precision(b), Precision(e)),
                new Stat("Retroceso", Recoil(b), Recoil(e)),
                new Stat("Recarga", Reload(b), Reload(e)),
                new Stat("Silencio", Quiet(b), Quiet(e)),
                new Stat("Desenfunde", Draw(b), Draw(e)),
            };
        }
    }
}
