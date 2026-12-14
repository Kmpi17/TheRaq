using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GTAChiraq
{
    /// <summary>
    /// Botón de chapa. Estados: normal, encima (filo de sodio; también con el teclado o el mando), elegido
    /// (<see cref="Chosen"/>, encendido en sodio), peligro y apagado. El ratón y el teclado comparten la selección: nunca
    /// hay dos encendidos a la vez.
    /// </summary>
    public sealed class UiButton : Button
    {
        PlateGraphic plate;
        TextMeshProUGUI label;
        Color rest = UiKit.Steel;
        Color ink = UiKit.Snow;
        bool chosen;
        /// <summary>Se ha llegado a él con las flechas o el mando.</summary>
        public System.Action OnSelected;

        /// <summary>Color de la letra en reposo (oscuro sobre las etiquetas claras).</summary>
        public Color Ink
        {
            set
            {
                ink = value;
                Look(currentSelectionState);
            }
        }

        public TextMeshProUGUI Label => label;

        /// <summary>Encendido: la pestaña abierta o la casilla elegida.</summary>
        public bool Chosen
        {
            get => chosen;
            set
            {
                if (chosen == value) return;
                chosen = value;
                Look(currentSelectionState);
            }
        }

        public void Setup(PlateGraphic plateGraphic, TextMeshProUGUI text, System.Action onClick)
        {
            plate = plateGraphic;
            label = text;
            targetGraphic = plate;
            transition = Transition.None;
            if (onClick != null) this.onClick.AddListener(() => onClick());
            Look(currentSelectionState);
        }

        /// <summary>Color en reposo (ladrillo para lo que no tiene vuelta atrás).</summary>
        public UiButton Rest(Color color)
        {
            rest = color;
            Look(currentSelectionState);
            return this;
        }

        protected override void DoStateTransition(SelectionState state, bool instant) => Look(state);

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable() && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            if (eventData is AxisEventData) OnSelected?.Invoke(); // pasar el ratón por encima no elige: se elige con clic
        }

        void Look(SelectionState state)
        {
            if (!plate) return;
            bool off = state == SelectionState.Disabled;
            bool over = state is SelectionState.Highlighted or SelectionState.Selected or SelectionState.Pressed;
            plate.color = off ? UiKit.Tunnel : chosen ? UiKit.Sodium : state == SelectionState.Pressed ? UiKit.SteelLight * 1.25f : over && rest == UiKit.Steel ? UiKit.SteelLight : rest;
            if (over && !chosen) plate.SetEdge(2f, UiKit.Sodium);
            else if (over) plate.SetEdge(2f, UiKit.Snow);
            else plate.SetEdge(0f, Color.clear);
            if (label) label.color = off ? UiKit.Ash : chosen ? UiKit.Asphalt : ink;
        }
    }

    /// <summary>Entrada de un panel: llega de lado y frena como un tren (200 ms, aunque el tiempo del juego esté parado).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PanelIn : MonoBehaviour
    {
        const float Seconds = 0.2f;
        public float From = -90f;
        CanvasGroup group;
        RectTransform rt;
        Vector2 home;
        bool known;
        float start;

        void OnEnable()
        {
            group = GetComponent<CanvasGroup>();
            rt = (RectTransform)transform;
            if (!known) home = rt.anchoredPosition;
            known = true;
            start = Time.unscaledTime;
            Step(0f);
        }

        void Update()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / Seconds);
            if (group.alpha < 1f || rt.anchoredPosition != home) Step(t);
        }

        void Step(float t)
        {
            float left = 1f - t;
            group.alpha = Mathf.Max(0.01f, t);
            rt.anchoredPosition = home + new Vector2(From * left * left * left, 0f);
        }

        public void Replay()
        {
            start = Time.unscaledTime;
            Step(0f);
        }

        public static PanelIn On(Component c, float from = -90f)
        {
            if (!c.TryGetComponent(out CanvasGroup _)) c.gameObject.AddComponent<CanvasGroup>();
            var p = c.gameObject.AddComponent<PanelIn>();
            p.From = from;
            p.Replay();
            return p;
        }
    }
}

namespace GTAChiraq
{
    /// <summary>Una parada de la línea: el punto y el nombre. La elegida (o, en el menú principal, la apuntada) se enciende en sodio.</summary>
    public sealed class UiStop : Button
    {
        PlateGraphic dot;
        TextMeshProUGUI label;
        float size = 30f, litSize = 30f;
        bool chosen;

        /// <summary>Se enciende con solo apuntarla (menú principal).</summary>
        public bool LightWhenSelected;
        public System.Action OnLit;
        public TextMeshProUGUI Label => label;

        public bool Chosen
        {
            get => chosen;
            set
            {
                chosen = value;
                Look(currentSelectionState);
            }
        }

        public static UiStop Make(Transform parent, string name, float x, float y, float w, float h, System.Action onClick)
        {
            var hit = UiKit.Fill(parent, x, y, w, h, Color.clear);
            hit.name = "Parada " + name;
            hit.raycastTarget = true;
            var stop = hit.gameObject.AddComponent<UiStop>();
            stop.dot = UiKit.Plate(hit.transform, 0f, 0f, 28f, 28f, 8f, UiKit.Snow);
            stop.label = UiKit.Text(hit.transform, name, UiKit.Face.Title, 30f, UiKit.Snow, 0f, 0f, w, 44f);
            stop.targetGraphic = hit;
            stop.transition = Transition.None;
            stop.onClick.AddListener(() => onClick());
            return stop;
        }

        public void Lay(Vector2 dotAt, Vector2 labelAt, float restSize, float lit)
        {
            dot.rectTransform.anchoredPosition = new Vector2(dotAt.x, -dotAt.y);
            label.rectTransform.anchoredPosition = new Vector2(labelAt.x, -labelAt.y);
            label.rectTransform.sizeDelta = new Vector2(((RectTransform)transform).sizeDelta.x, Mathf.Max(restSize, lit) * 1.25f);
            size = restSize;
            litSize = lit;
            Look(currentSelectionState);
        }

        protected override void DoStateTransition(SelectionState state, bool instant) => Look(state);

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable() && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            OnLit?.Invoke();
        }

        void Look(SelectionState state)
        {
            if (!label) return;
            bool over = state is SelectionState.Highlighted or SelectionState.Selected or SelectionState.Pressed;
            bool lit = chosen || (LightWhenSelected && over);
            bool off = state == SelectionState.Disabled;
            label.color = off ? UiKit.Ash.Alpha(0.6f) : lit ? UiKit.Sodium : UiKit.Snow;
            label.fontSize = lit ? litSize : size;
            dot.color = off ? UiKit.Steel : lit ? UiKit.Sodium : UiKit.Snow;
            dot.SetEdge(over && !lit ? 5f : 0f, UiKit.Sodium);
        }
    }

    /// <summary>Pregunta de sí o no encima de un menú.</summary>
    public static class ConfirmBox
    {
        public static void Show(Transform canvas, string title, string text, string yes, System.Action action)
        {
            var veil = UiKit.Veil(canvas, UiKit.Asphalt.Alpha(0.8f));
            var page = UiKit.Page(veil.transform, "Pregunta");
            var panel = UiKit.Panel(page, 0f, 0f, 860f, 360f, UiKit.Center);
            UiKit.Text(panel.transform, title, UiKit.Face.Title, 56f, UiKit.Snow, 48f, 40f, 764f, 68f);
            UiKit.Text(panel.transform, text, UiKit.Face.Body, 26f, UiKit.Ash, 48f, 120f, 764f, 110f, TextAlignmentOptions.TopLeft, wrap: true);
            UiKit.Button(panel.transform, yes, 48f, 256f, 370f, 64f, () => action()).Rest(UiKit.Brick);
            var no = UiKit.Button(panel.transform, "MEJOR NO", 442f, 256f, 370f, 64f, () => Object.Destroy(veil.gameObject));
            PanelIn.On(panel);
            UiKit.Select(no);
        }
    }
}
