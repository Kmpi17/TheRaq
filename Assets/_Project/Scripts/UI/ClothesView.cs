using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GTAChiraq
{
    /// <summary>
    /// Panel de la ropa y los accesorios (prototipo: docs/ux/prototypes/tienda-ropa): el personaje a la izquierda con la
    /// prenda puesta y, a la derecha, las pestañas (<see cref="ClothingSections"/>), la lista y el botón de compra. Se
    /// prueba una prenda cada vez (<see cref="Outfit.TryOn"/>). <see cref="ShopCounter"/> compra; aquí se pinta y se lee
    /// el teclado, el ratón y el mando.
    /// </summary>
    public sealed class ClothesView : MonoBehaviour
    {
        const float Width = 780f, Margin = 56f, PanelHeight = 790f, RowHeight = 76f, ListHeight = 520f, TabGap = 7f;
        const float TurnStep = 45f, TurnPerSecond = 170f, TurnPerPixel = 0.4f;

        ShopCounter shop;
        RectTransform root, list;
        Transform panel;
        TextMeshProUGUI money, note;
        FittingCamera fitting;
        EventSystem events;
        bool navigationBefore;
        UiButton action;
        readonly List<UiButton> tabs = new();
        List<ClothingSection> sections;
        List<ShopItem> shown = new();

        public ClothingSection Section { get; private set; }
        /// <summary>La prenda elegida en la lista (null: ninguna).</summary>
        public string Chosen { get; private set; }
        public IReadOnlyList<ShopItem> Shown => shown;

        public static ClothesView Open(ShopCounter counter, Transform player, ClothingSection start)
        {
            UiKit.EnsureEvents();
            var canvas = UiKit.Canvas("Tienda de ropa", 40, interactive: true);
            var view = canvas.gameObject.AddComponent<ClothesView>();
            view.Build(canvas, counter, player, start);
            return view;
        }

        void Build(RectTransform canvas, ShopCounter counter, Transform player, ClothingSection start)
        {
            root = canvas;
            shop = counter;
            sections = ClothingSections.In(shop.Goods);
            if (!sections.Contains(start)) start = sections[0];
            fitting = FittingCamera.On(player, ClothingSections.IsAccessory(start));

            // Las flechas e Intro los lleva este panel: si no, Intro pulsaría además lo que haya bajo el ratón.
            events = EventSystem.current;
            if (events)
            {
                navigationBefore = events.sendNavigationEvents;
                events.sendNavigationEvents = false;
            }

            var drag = UiKit.Veil(root, Color.clear);
            drag.name = "Arrastrar para girar";
            drag.gameObject.AddComponent<DragTurn>().Dragged = pixels => fitting.Turn(-pixels * TurnPerPixel);

            float centre = -(Width + Margin) / 2f; // el centro de lo que queda libre, desde el de la pantalla
            TurnButton("‹ Q", centre - 215f, TurnStep);
            TurnButton("E ›", centre + 215f, -TurnStep);
            UiKit.Plate(root, Margin, 16f, 760f, 48f, 12f, UiKit.Tunnel.Alpha(0.95f), UiKit.BottomLeft);
            var help = UiKit.Group(root, "Ayuda", Margin + 14f, 22f, 732f, 36f, UiKit.BottomLeft);
            UiKit.Hints(help, 0f, 0f, "Clic", "probar", "Q", "", "E", "o arrastrar: girar", "Intro", "comprar", "F", "salir");

            var side = UiKit.Place(UiKit.Group(root, "Lado", 0f, 0f, Width, 1000f), Margin, 40f, Width, 1000f, UiKit.TopRight);
            PanelIn.On(side, 120f);
            ShopView.Sign(side, shop.ShopName, ShopCatalog.Title(shop.Stock), Width);
            panel = UiKit.Panel(side, 0f, 148f, Width, PanelHeight).transform;
            UiKit.Text(panel, "LLEVAS", UiKit.Face.Body, 24f, UiKit.Ash, 32f, 22f, 300f, 52f);
            money = UiKit.Text(panel, "", UiKit.Face.Title, 46f, UiKit.Money, Width - 332f, 20f, 300f, 56f, TextAlignmentOptions.MidlineRight);
            BuildTabs();
            list = UiKit.List(panel, 32f, 152f, Width - 64f, ListHeight);
            note = UiKit.Text(panel, "", UiKit.Face.Body, 24f, UiKit.Snow, 32f, 694f, 380f, 64f);
            Show(start);
        }

        void TurnButton(string text, float x, float degrees)
        {
            var b = UiKit.Button(root, text, x, 74f, 84f, 56f, () => fitting.Turn(degrees), UiKit.Bottom);
            Centre(b, 84f, 56f);
        }

        static void Centre(UiButton b, float w, float h)
        {
            b.Label.alignment = TextAlignmentOptions.Midline;
            b.Label.rectTransform.anchoredPosition = Vector2.zero;
            b.Label.rectTransform.sizeDelta = new Vector2(w, h);
        }

        void BuildTabs()
        {
            float x = 32f;
            foreach (var s in sections)
            {
                var section = s;
                string text = ClothingSections.Label(section);
                var b = UiKit.Button(panel, text, x, 88f, 100f, 48f, () => Show(section));
                b.Label.fontSize = 22f;
                float w = b.Label.GetPreferredValues(text).x + 26f;
                ((RectTransform)b.transform).sizeDelta = new Vector2(w, 48f);
                Centre(b, w, 48f);
                tabs.Add(b);
                x += w + TabGap;
            }
        }

        /// <summary>Abre una pestaña: lo que se estaba probando y no es tuyo se quita.</summary>
        public void Show(ClothingSection section)
        {
            shop.StopTrying();
            Section = section;
            Chosen = null;
            shown = shop.Goods.Where(i => ClothingSections.Of(i) == section).ToList();
            for (int i = 0; i < tabs.Count; i++) tabs[i].Chosen = sections[i] == section;
            fitting.Near = ClothingSections.IsAccessory(section);
            list.anchoredPosition = Vector2.zero;
            Rebuild();
        }

        /// <summary>Elige una prenda: se la pone (si es tuya, para quedársela; si no, para probársela).</summary>
        public void Choose(ShopItem item)
        {
            Chosen = item.Id;
            shop.TryOn(item);
            Rebuild();
        }

        /// <summary>Compra la prenda elegida, si no la tiene ya.</summary>
        public void Buy()
        {
            if (Chosen == null) return;
            var item = shown.First(i => i.Id == Chosen);
            if (shop.Owns(item)) return;
            shop.Purchase(item);
            Rebuild();
        }

        void Step(int by)
        {
            int at = shown.FindIndex(i => i.Id == Chosen), next = Mathf.Clamp(at + by, 0, shown.Count - 1);
            if (next == at) return;
            Choose(shown[next]);
            // Que la elegida no se quede fuera de la vista.
            float top = next * RowHeight;
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(list.anchoredPosition.y, Mathf.Max(0f, top + RowHeight - ListHeight), top));
        }

        void NextSection(int by) => Show(sections[(sections.IndexOf(Section) + by + sections.Count) % sections.Count]);

        void Rebuild()
        {
            float at = list.anchoredPosition.y, y = 0f;
            UiKit.Clear(list);
            foreach (var item in shown)
            {
                Row(item, y);
                y += RowHeight;
            }
            UiKit.SetListHeight(list, y);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(at, 0f, Mathf.Max(0f, y - ListHeight)));
            BuildAction();
        }

        void Row(ShopItem item, float y)
        {
            const float w = Width - 72f, h = RowHeight - 8f;
            bool chosen = item.Id == Chosen, owned = shop.Owns(item);
            var row = UiKit.Button(list, item.Name, 0f, y, w, h, () => Choose(item)).Rest(UiKit.Steel.Alpha(0.6f));
            row.Chosen = chosen;
            row.Label.font = UiKit.Font(UiKit.Face.Body);
            row.Label.fontSize = 25f;
            row.Label.overflowMode = TextOverflowModes.Ellipsis;
            UiKit.Place(row.Label.rectTransform, 84f, owned ? 4f : 0f, owned ? w - 110f : w - 250f, owned ? 36f : h, UiKit.TopLeft);
            UiKit.Fill(row.transform, 0f, 0f, 6f, h - 14f, ClothingCatalog.Get(item.Id).Color);
            UiKit.IconImage(row.transform, "ropa", 22f, 12f, 44f, chosen ? UiKit.Asphalt : UiKit.Snow);
            if (owned)
            {
                UiKit.Text(row.transform, "en tu armario", UiKit.Face.Body, 19f, chosen ? UiKit.Asphalt : UiKit.Ash, 84f, 38f, w - 110f, 24f);
                return;
            }
            var tag = UiKit.Plate(row.transform, w - 148f, 11f, 132f, h - 22f, 10f, UiKit.Snow);
            var ink = shop.Customer.Money >= item.Price ? UiKit.Asphalt : UiKit.Brick;
            UiKit.Text(tag.transform, UiKit.Dollars(item.Price), UiKit.Face.Marker, 28f, ink, 0f, 0f, 132f, h - 22f, TextAlignmentOptions.Midline);
        }

        /// <summary>El botón de compra: lo que cuesta, lo que falta o que ya la llevas puesta.</summary>
        void BuildAction()
        {
            if (action) Destroy(action.gameObject);
            action = null;
            if (Chosen == null)
            {
                note.Set("Elige una prenda para probártela");
                return;
            }
            const float w = 300f, h = 64f;
            var item = shown.First(i => i.Id == Chosen);
            bool owned = shop.Owns(item);
            int missing = item.Price - shop.Customer.Money;
            string text = owned ? "LA LLEVAS PUESTA" : missing > 0 ? "TE FALTAN " + UiKit.Dollars(missing) : "COMPRAR POR " + UiKit.Dollars(item.Price);
            action = UiKit.Button(panel, text, Width - 32f - w, 694f, w, h, Buy);
            Centre(action, w, h);
            action.Chosen = owned;
            if (owned) return;
            action.Rest(missing > 0 ? UiKit.Brick : UiKit.Snow);
            action.Ink = missing > 0 ? UiKit.Snow : UiKit.Asphalt;
        }

        void Update()
        {
            money.Set(UiKit.Dollars(shop.Customer.Money));
            if (Chosen != null) note.Set(shop.Feedback ?? "");
            fitting.Covered = (Width + Margin) / root.rect.width;
            if (Keyboard.current is { } k) ReadKeyboard(k);
            if (Gamepad.current is { } pad) ReadGamepad(pad);
        }

        void ReadKeyboard(Keyboard k)
        {
            float turn = (k.qKey.isPressed ? 1f : 0f) - (k.eKey.isPressed ? 1f : 0f);
            fitting.Turn(turn * TurnPerSecond * Time.unscaledDeltaTime);
            if (k.downArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) Step(1);
            if (k.upArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) Step(-1);
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Buy();
        }

        void ReadGamepad(Gamepad pad)
        {
            fitting.Turn(-pad.rightStick.x.ReadValue() * TurnPerSecond * Time.unscaledDeltaTime);
            if (pad.dpad.down.wasPressedThisFrame) Step(1);
            if (pad.dpad.up.wasPressedThisFrame) Step(-1);
            if (pad.rightShoulder.wasPressedThisFrame) NextSection(1);
            if (pad.leftShoulder.wasPressedThisFrame) NextSection(-1);
            if (pad.buttonSouth.wasPressedThisFrame) Buy();
        }

        public void Close()
        {
            if (fitting)
            {
                fitting.enabled = false; // devuelve ya la cámara; Destroy espera al final del fotograma
                Destroy(fitting.gameObject);
            }
            if (events) events.sendNavigationEvents = navigationBefore;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }

    /// <summary>Zona que avisa de cuánto se arrastra de lado, en píxeles del diseño.</summary>
    public sealed class DragTurn : MonoBehaviour, IDragHandler
    {
        public System.Action<float> Dragged;

        public void OnDrag(PointerEventData eventData) => Dragged?.Invoke(eventData.delta.x / GetComponentInParent<Canvas>().scaleFactor);
    }
}
