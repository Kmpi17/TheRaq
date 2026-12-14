using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GTAChiraq
{
    /// <summary>
    /// Panel del inventario (Tab; uGUI, diseño «Bajo las vías»): a la izquierda las casillas, a la derecha la ficha de lo
    /// elegido con sus acciones. <see cref="PlayerInventory"/> manda; aquí solo se pinta y se le pide usar o tirar.
    /// </summary>
    public sealed class InventoryView
    {
        const int Columns = 4;

        readonly PlayerInventory inventory;
        readonly RectTransform root;
        readonly Slot[] slots;
        readonly TextMeshProUGUI money, hand, note, name, text, count;
        readonly Image icon;
        readonly RectTransform detail, weaponInfo;
        readonly PlateGraphic damage, rounds, dirt;
        readonly TextMeshProUGUI damageText, roundsText, dirtText, empty;
        readonly UiButton use, drop;
        int selected = -1;

        sealed class Slot
        {
            public UiButton Button;
            public Image Icon;
            public TextMeshProUGUI Name, Count;
            public Image Hand;
            public string Shown;
        }

        public InventoryView(PlayerInventory owner)
        {
            inventory = owner;
            UiKit.EnsureEvents();
            root = UiKit.Canvas("Inventario", 40, interactive: true);
            UiKit.Veil(root, UiKit.Asphalt.Alpha(0.72f));
            var page = UiKit.Page(root, "Pagina");
            UiKit.Text(page, "LO QUE LLEVAS", UiKit.Face.Sign, 84f, UiKit.Snow, 120f, 56f, 900f, 96f);
            money = UiKit.Text(page, "", UiKit.Face.Title, 56f, UiKit.Money, 1200f, 76f, 600f, 70f, TextAlignmentOptions.MidlineRight);

            var bag = UiKit.Panel(page, 120f, 180f, 800f, 760f);
            PanelIn.On(bag);
            int total = inventory.Items.SlotCount, rows = Mathf.CeilToInt(total / (float)Columns);
            const float gap = 14f;
            float w = (800f - 64f - gap * (Columns - 1)) / Columns, h = (760f - 64f - gap * (rows - 1)) / rows;
            slots = new Slot[total];
            for (int i = 0; i < total; i++)
            {
                int index = i;
                var b = UiKit.Button(bag.transform, null, 32f + i % Columns * (w + gap), 32f + i / Columns * (h + gap), w, h, () => Pick(index));
                b.name = "Casilla " + i;
                var s = slots[i] = new Slot { Button = b };
                float size = Mathf.Min(96f, h - 84f);
                s.Icon = UiKit.IconImage(b.transform, "mochila", (w - size) / 2f, 24f, size, UiKit.Snow);
                s.Name = UiKit.Text(b.transform, "", UiKit.Face.Body, 20f, UiKit.Snow, 10f, h - 56f, w - 20f, 50f, TextAlignmentOptions.Midline, wrap: true);
                s.Count = UiKit.Text(b.transform, "", UiKit.Face.Title, 28f, UiKit.Snow, 10f, 6f, w - 28f, 34f, TextAlignmentOptions.MidlineRight);
                s.Hand = UiKit.Fill(b.transform, 0f, 0f, 8f, 40f, UiKit.Sodium);
                b.OnSelected = () => Pick(index);
            }

            var card = UiKit.Panel(page, 960f, 180f, 840f, 760f);
            PanelIn.On(card, 90f);
            empty = UiKit.Text(card.transform, "Elige una casilla.", UiKit.Face.Body, 28f, UiKit.Ash, 0f, 0f, 840f, 760f, TextAlignmentOptions.Midline);
            detail = UiKit.Group(card.transform, "Ficha", 48f, 40f, 744f, 680f);
            icon = UiKit.IconImage(detail, "mochila", 0f, 0f, 168f, UiKit.Snow);
            name = UiKit.Text(detail, "", UiKit.Face.Title, 48f, UiKit.Snow, 200f, 14f, 544f, 112f, TextAlignmentOptions.TopLeft, wrap: true);
            name.enableAutoSizing = true;
            name.fontSizeMin = 30f;
            name.fontSizeMax = 48f;
            count = UiKit.Text(detail, "", UiKit.Face.Body, 24f, UiKit.Ash, 200f, 130f, 544f, 34f);
            text = UiKit.Text(detail, "", UiKit.Face.Body, 24f, UiKit.Snow, 0f, 196f, 744f, 130f, TextAlignmentOptions.TopLeft, wrap: true);
            weaponInfo = UiKit.Group(detail, "Arma", 0f, 340f, 744f, 190f);
            (damage, damageText) = Stat(0f, "DAÑO", UiKit.Brick);
            (rounds, roundsText) = Stat(60f, "CARGADOR", UiKit.Snow);
            (dirt, dirtText) = Stat(120f, "SUCIEDAD", UiKit.Energy);
            use = UiKit.Button(detail, "USAR", 0f, 600f, 360f, 72f, () => inventory.Use(selected));
            drop = UiKit.Button(detail, "TIRAR", 384f, 600f, 360f, 72f, () => inventory.Drop(selected)).Rest(UiKit.Brick);

            hand = UiKit.Text(page, "", UiKit.Face.Body, 24f, UiKit.Ash, 120f, 952f, 800f, 34f);
            note = UiKit.Text(page, "", UiKit.Face.Body, 26f, UiKit.Sodium, 960f, 952f, 840f, 34f);
            UiKit.Hints(page, 120f, 1000f, "Tab", "cerrar", "Rueda", "cambiar de arma con el panel cerrado");
            Open();
        }

        (PlateGraphic, TextMeshProUGUI) Stat(float y, string label, Color color)
        {
            UiKit.Text(weaponInfo, label, UiKit.Face.Body, 22f, UiKit.Ash, 0f, y, 160f, 40f);
            var bar = UiKit.Bar(weaponInfo, 168f, y + 12f, 360f, 16f, color);
            return (bar, UiKit.Text(weaponInfo, "", UiKit.Face.Body, 22f, UiKit.Snow, 548f, y, 196f, 40f));
        }

        /// <summary>Lo enseña, con el arma en la mano (o lo primero que haya) elegida.</summary>
        public void Open()
        {
            root.Show(true);
            int pick = inventory.EquippedSlot;
            for (int i = 0; i < slots.Length && pick < 0; i++) if (!inventory.Items[i].IsEmpty) pick = i;
            Pick(Mathf.Max(0, pick));
            UiKit.Select(slots[selected].Button);
            Refresh();
        }

        public void Close()
        {
            if (root) root.Show(false);
        }

        public void Destroy()
        {
            if (root) Object.Destroy(root.gameObject);
        }

        public void Pick(int slot) => selected = slot;

        /// <summary>Cada fotograma con el panel abierto: los textos solo se rehacen si cambian.</summary>
        public void Refresh()
        {
            money.Set(UiKit.Dollars(inventory.Money));
            var held = inventory.EquippedWeapon;
            hand.Set("En la mano: " + (held != null ? held.Name : "los puños"));
            note.Set(inventory.Message ?? "");
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                var stack = inventory.Items[i];
                s.Button.Chosen = i == selected;
                s.Hand.Show(i == inventory.EquippedSlot && i != selected);
                var ink = i == selected ? UiKit.Asphalt : UiKit.Snow;
                s.Icon.color = ink;
                s.Name.color = ink;
                s.Count.color = ink;
                s.Icon.Show(!stack.IsEmpty);
                string id = stack.IsEmpty ? "" : stack.Id;
                if (id != s.Shown)
                {
                    s.Shown = id;
                    s.Name.text = stack.IsEmpty ? "" : stack.Def.Name;
                    if (!stack.IsEmpty) s.Icon.sprite = UiKit.Icon(UiKit.IconFor(stack.Def));
                }
                var weapon = stack.IsEmpty ? null : inventory.WeaponAt(i);
                s.Count.Set(stack.IsEmpty ? "" : weapon != null ? weapon.UsesAmmo ? stack.Rounds.ToString() : "" : stack.Count > 1 ? "×" + stack.Count : "");
            }

            var chosen = inventory.Items[selected];
            empty.Show(chosen.IsEmpty);
            detail.Show(!chosen.IsEmpty);
            if (chosen.IsEmpty) return;
            var def = chosen.Def;
            var gun = def.Kind == ItemKind.Weapon ? inventory.WeaponAt(selected) ?? def : null;
            icon.sprite = UiKit.Icon(UiKit.IconFor(def));
            name.Set(def.Name.ToUpperInvariant());
            count.Set(gun != null ? (selected == inventory.EquippedSlot ? "En la mano" : "Guardada") : $"Llevas {chosen.Count}");
            text.Set(def.Description ?? "");
            weaponInfo.Show(gun != null);
            if (gun != null)
            {
                float hurt = gun.Damage * Mathf.Max(1, gun.Pellets);
                UiKit.SetBar(damage, hurt / 100f);
                damageText.Set($"{hurt:0}" + (gun.Melee ? " por golpe" : " en el pecho"));
                UiKit.SetBar(rounds, gun.UsesAmmo && gun.MagazineSize > 0 ? chosen.Rounds / (float)gun.MagazineSize : 0f);
                roundsText.Set(gun.UsesAmmo ? $"{chosen.Rounds} de {gun.MagazineSize}" : "no lleva");
                UiKit.SetBar(dirt, gun.Melee ? 0f : chosen.Dirt);
                dirtText.Set(gun.Melee ? "—" : $"{chosen.Dirt * 100f:0} %  (+{WeaponParts.DirtJamChance * chosen.Dirt * 100f:0.0} % atascos)");
            }
            use.Label.Set(gun != null ? selected == inventory.EquippedSlot ? "GUARDAR" : "EQUIPAR" : def.Id == ItemCatalog.Package ? "ABRIR" : "USAR");
        }
    }
}
