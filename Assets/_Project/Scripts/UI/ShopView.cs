using TMPro;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Panel de una tienda (uGUI, diseño «Bajo las vías»): el rótulo del local y, debajo, lo que vende con el precio a
    /// rotulador. Va a la derecha para que se vea el mostrador. <see cref="ShopCounter"/> compra y vende; aquí se pinta.
    /// </summary>
    public sealed class ShopView
    {
        const float Width = 780f, RowHeight = 76f;

        readonly ShopCounter shop;
        readonly RectTransform root, list;
        readonly TextMeshProUGUI money, note;
        readonly UiButton buyTab, sellTab;
        bool selling;

        public ShopView(ShopCounter counter)
        {
            shop = counter;
            UiKit.EnsureEvents();
            root = UiKit.Canvas("Tienda", 40, interactive: true);
            var side = UiKit.Place(UiKit.Group(root, "Lado", 0f, 0f, Width, 1000f), 56f, 0f, Width, 1000f, new Vector2(1f, 0.5f));
            PanelIn.On(side, 120f);

            var sign = UiKit.Plate(side, 0f, 0f, Width, 132f, 28f, UiKit.Brick);
            sign.Shape(28f, 3f, UiKit.Snow, withRivets: true);
            var name = UiKit.Text(sign.transform, shop.ShopName.ToUpperInvariant(), UiKit.Face.Sign, 72f, UiKit.Snow, 40f, 12f, Width - 80f, 74f);
            name.enableAutoSizing = true;
            name.fontSizeMin = 36f;
            name.fontSizeMax = 72f;
            UiKit.Text(sign.transform, ShopCatalog.Title(shop.Stock), UiKit.Face.Body, 24f, UiKit.Snow, 42f, 88f, Width - 84f, 32f);

            var panel = UiKit.Panel(side, 0f, 148f, Width, 780f);
            bool pawn = shop.Stock == ShopStock.Pawn;
            if (pawn)
            {
                buyTab = UiKit.Button(panel.transform, "COMPRAR", 32f, 26f, 220f, 52f, () => Tab(false));
                sellTab = UiKit.Button(panel.transform, "VENDER", 264f, 26f, 220f, 52f, () => Tab(true));
            }
            else UiKit.Text(panel.transform, "LLEVAS", UiKit.Face.Body, 24f, UiKit.Ash, 32f, 26f, 300f, 52f);
            money = UiKit.Text(panel.transform, "", UiKit.Face.Title, 46f, UiKit.Money, Width - 332f, 24f, 300f, 56f, TextAlignmentOptions.MidlineRight);
            list = UiKit.List(panel.transform, 32f, 96f, Width - 64f, 608f);
            note = UiKit.Text(panel.transform, "", UiKit.Face.Body, 24f, UiKit.Sodium, 32f, 718f, Width - 64f, 40f);
            UiKit.Plate(side, 0f, 936f, 330f, 52f, 12f, UiKit.Tunnel.Alpha(0.95f));
            UiKit.Hints(side, 14f, 944f, "F", "salir", "Clic", "comprar");
            Tab(false);
        }

        public void Destroy()
        {
            if (root) Object.Destroy(root.gameObject);
        }

        void Tab(bool sell)
        {
            selling = sell;
            if (buyTab) buyTab.Chosen = !sell;
            if (sellTab) sellTab.Chosen = sell;
            Rebuild();
        }

        /// <summary>Cada fotograma: el dinero y lo que dice el dependiente.</summary>
        public void Refresh()
        {
            money.Set(UiKit.Dollars(shop.Customer.Money));
            note.Set(shop.Feedback ?? "");
        }

        public void Rebuild()
        {
            float at = list.anchoredPosition.y;
            UiKit.Clear(list);
            float y = 0f;
            if (selling)
            {
                var items = shop.Customer.Items;
                for (int i = 0; i < items.SlotCount; i++)
                {
                    if (items[i].IsEmpty) continue;
                    int slot = i, price = ShopCatalog.SellPrice(items[i]);
                    var row = Row(ref y, UiKit.IconFor(items[i].Def), items[i].Def.Name, $"llevas {items[i].Count}", items[i].Def.Color);
                    if (price > 0) Tag(row, UiKit.Dollars(price), UiKit.Asphalt, () => { shop.Sell(slot); Rebuild(); });
                    else UiKit.Text(row, "No lo quieren", UiKit.Face.Body, 22f, UiKit.Ash, Width - 290f, 0f, 190f, RowHeight - 8f, TextAlignmentOptions.MidlineRight);
                }
                if (y <= 0f) UiKit.Text(list, "No llevas nada que vender.", UiKit.Face.Body, 24f, UiKit.Ash, 0f, 8f, 600f, 40f);
            }
            else
                foreach (var entry in shop.Goods)
                {
                    var item = entry;
                    int units = ShopCatalog.UnitsPerPurchase(item.Id), carried = item.Clothing ? 0 : shop.Customer.Items.Count(item.Id);
                    bool owned = shop.Owns(item), worn = shop.Wears(item);
                    var def = item.Clothing ? null : ItemCatalog.Get(item.Id);
                    var color = item.Clothing ? ClothingCatalog.Get(item.Id).Color : def?.Color ?? UiKit.Snow;
                    string under = owned ? "en tu armario" : carried > 0 ? $"llevas {carried}" : null;
                    var row = Row(ref y, item.Clothing ? "ropa" : UiKit.IconFor(def), item.Name + (units > 1 ? $" ×{units}" : ""), under, color);
                    if (owned) UiKit.Button(row, worn ? "PUESTA" : "PONÉRSELA", Width - 270f, 10f, 170f, RowHeight - 28f, () => { shop.Wear(item); Rebuild(); }).Chosen = worn;
                    else Tag(row, UiKit.Dollars(item.Price), shop.Customer.Money >= item.Price ? UiKit.Asphalt : UiKit.Brick, () => { shop.Purchase(item); Rebuild(); });
                }
            UiKit.SetListHeight(list, y);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(at, 0f, Mathf.Max(0f, y - 608f)));
            Refresh();
        }

        Transform Row(ref float y, string icon, string name, string under, Color color)
        {
            var row = UiKit.Plate(list, 0f, y, Width - 72f, RowHeight - 8f, 14f, UiKit.Steel.Alpha(0.6f), raycast: true);
            UiKit.Fill(row.transform, 0f, 0f, 6f, RowHeight - 22f, color); // el color de la prenda o del objeto
            UiKit.IconImage(row.transform, icon, 22f, 12f, 44f, UiKit.Snow);
            var t = UiKit.Text(row.transform, name, UiKit.Face.Body, 25f, UiKit.Snow, 84f, under != null ? 4f : 0f, Width - 370f, under != null ? 36f : RowHeight - 8f);
            t.overflowMode = TextOverflowModes.Ellipsis;
            if (under != null) UiKit.Text(row.transform, under, UiKit.Face.Body, 19f, UiKit.Ash, 84f, 38f, Width - 370f, 24f);
            y += RowHeight;
            return row.transform;
        }

        /// <summary>Etiqueta de precio a rotulador; se pulsa.</summary>
        static void Tag(Transform row, string price, Color ink, System.Action onClick)
        {
            var b = UiKit.Button(row, price, Width - 250f, 10f, 150f, RowHeight - 28f, onClick).Rest(UiKit.Snow);
            b.Ink = ink;
            b.Label.font = UiKit.Font(UiKit.Face.Marker);
            b.Label.fontSize = 28f;
            b.Label.alignment = TextAlignmentOptions.Midline;
            b.Label.rectTransform.anchoredPosition = Vector2.zero;
            b.Label.rectTransform.sizeDelta = new Vector2(150f, RowHeight - 28f);
        }
    }
}
