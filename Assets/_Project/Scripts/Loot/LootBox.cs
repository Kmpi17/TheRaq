using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Algo que se registra y de lo que se coge (2026-12-01): la base común de los cuerpos (<see cref="CorpseLoot"/>) y
    /// de los cajones, colchones, cajas fuertes y escondites (<see cref="LootContainer"/>). Abre un panel con lo que hay
    /// (<see cref="Contents"/>): se coge casilla a casilla o todo; lo que no cabe en el inventario se queda.
    /// </summary>
    public abstract class LootBox : MenuInteractable
    {
        static AudioClip rummageClip;

        protected PlayerInventory inventory;
        protected string note;

        public Stash Contents { get; protected set; } = new Stash(NpcLoot.Slots);

        /// <summary>Título del panel.</summary>
        protected abstract string PanelTitle { get; }

        public bool Empty
        {
            get
            {
                if (Contents.Money > 0) return false;
                for (int i = 0; i < Contents.Items.SlotCount; i++) if (!Contents.Items[i].IsEmpty) return false;
                return true;
            }
        }

        /// <summary>
        /// Lo que vale lo que queda dentro: dinero más el valor de calle de cada cosa. No es lo que paga el perista, que
        /// no compra los fajos: un piso con los fajos dentro contaría como saqueado.
        /// </summary>
        public int RemainingValue
        {
            get
            {
                int v = Contents.Money;
                for (int i = 0; i < Contents.Items.SlotCount; i++)
                {
                    var s = Contents.Items[i];
                    if (!s.IsEmpty) v += MarketMath.BaseValue(s) * s.Count;
                }
                return v;
            }
        }

        protected override void OnOpened()
        {
            inventory = User.GetComponent<PlayerInventory>();
            note = null;
            PlayRummage(transform.position);
        }

        public static void PlayRummage(Vector3 at)
        {
            if (!rummageClip) rummageClip = ProceduralSfx.Rummage();
            AudioSource.PlayClipAtPoint(rummageClip, at, 0.8f);
        }

        /// <summary>Se ha cogido algo (para las trap houses, que llevan la cuenta de lo robado).</summary>
        protected virtual void OnTaken(string id, int count, int money) { }

        /// <summary>Pasa la casilla al inventario del jugador (lo que quepa).</summary>
        public int Take(PlayerInventory to, int slot)
        {
            if (!to || slot < 0 || slot >= Contents.Items.SlotCount || Contents.Items[slot].IsEmpty) return 0;
            var stack = Contents.Items[slot];
            int moved = to.Pickup(stack);
            if (moved > 0)
            {
                Contents.Items.RemoveAt(slot, moved);
                OnTaken(stack.Id, moved, 0);
            }
            note = moved > 0 ? null : "No te cabe en el inventario";
            return moved;
        }

        public int TakeMoney(PlayerInventory to)
        {
            if (!to) return 0;
            int m = Contents.TakeMoney(Contents.Money);
            to.AddMoney(m);
            if (m > 0) OnTaken(null, 0, m);
            return m;
        }

        /// <summary>Coge el dinero y todo lo que quepa.</summary>
        public void TakeAll(PlayerInventory to)
        {
            if (!to) return;
            TakeMoney(to);
            bool full = false;
            for (int i = 0; i < Contents.Items.SlotCount; i++)
                if (!Contents.Items[i].IsEmpty && Take(to, i) == 0) full = true;
            note = full ? "No te cabe todo en el inventario" : null;
        }

        protected override void DrawPanel()
        {
            const int cols = 4, cell = 82, gap = 5;
            float gridH = ItemGridGui.Height(Contents.Items.SlotCount, cols, cell, gap);
            float w = cols * (cell + gap) + gap + 40f, h = gridH + 190f;
            var area = new Rect((UiTheme.ScreenW - w) / 2f, (UiTheme.ScreenH - h) / 2f, w, h);
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 14, area.y + 8, w - 28, 30), PanelTitle, Title);
            if (!inventory) return;

            int free = 0;
            for (int i = 0; i < inventory.Items.SlotCount; i++) if (inventory.Items[i].IsEmpty) free++;
            GUI.Label(new Rect(area.x + 20, area.y + 42, w - 40, 24), $"Dinero: ${Contents.Money}      Llevas ${inventory.Money} · {free} casillas libres", Text);
            float top = area.y + 70f, left = area.x + 20f;
            int clicked = ItemGridGui.Grid(Contents.Items, left, top, cols, cell, gap,
                extra: s => MarketMath.BaseValue(s) > 0 ? $"~${MarketMath.StackOffer(BuyerKind.Fence, s)}" : null);
            if (clicked >= 0) Take(inventory, clicked);

            float y = top + gridH + 8f;
            if (GUI.Button(new Rect(left, y, 140, 30), "Coger todo")) TakeAll(inventory);
            if (Contents.Money > 0 && GUI.Button(new Rect(left + 150, y, 140, 30), $"Coger ${Contents.Money}")) TakeMoney(inventory);
            string help = note ?? (Empty ? "No queda nada." : "Clic en una casilla para cogerla.") + "   F / Esc: cerrar";
            GUI.Label(new Rect(left, y + 38, w - 40, 40), help, Text);
        }
    }
}
