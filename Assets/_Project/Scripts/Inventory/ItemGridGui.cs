using System;
using UnityEngine;

namespace GTAChiraq
{
    /// <summary>
    /// Dibujo de casillas de objetos con OnGUI, compartido por los paneles de la caja fuerte, el almacén, los cuerpos y
    /// los contenedores (antes cada panel tenía su copia).
    /// </summary>
    public static class ItemGridGui
    {
        static GUIStyle small;

        /// <summary>
        /// Dibuja las casillas de <paramref name="items"/> y devuelve la pulsada, o −1. Con <paramref name="filter"/>, las
        /// que no pasan se ven apagadas y no se pueden pulsar.
        /// </summary>
        public static int Grid(Inventory items, float x0, float y0, int cols, int cell, int gap, Func<ItemDef, bool> filter = null, Func<ItemStack, string> extra = null)
        {
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, alignment = TextAnchor.LowerLeft };
            int clicked = -1;
            for (int i = 0; i < items.SlotCount; i++)
            {
                var r = new Rect(x0 + (i % cols) * (cell + gap), y0 + (i / cols) * (cell + gap), cell, cell);
                var stack = items[i];
                bool shown = !stack.IsEmpty && (filter == null || filter(stack.Def));
                var old = GUI.color;
                if (!stack.IsEmpty && !shown) GUI.color = new Color(1f, 1f, 1f, 0.3f);
                if (GUI.Button(r, GUIContent.none) && shown) clicked = i;
                if (!stack.IsEmpty)
                {
                    var def = stack.Def;
                    Swatch(new Rect(r.x + 1, r.y + 1, 3, r.height - 12), def.Color);
                    GUI.DrawTexture(new Rect(r.x + 8, r.y + 4, 28, 28), IconTexture(def), ScaleMode.ScaleToFit);
                    string count = def.Kind == ItemKind.Weapon ? "" : $" ×{stack.Count}";
                    string more = extra != null ? extra(stack) : null;
                    GUI.Label(new Rect(r.x + 7, r.y + 30, r.width - 9, r.height - 32), def.Name + count + (more != null ? "\n" + more : ""), small);
                }
                GUI.color = old;
            }
            return clicked;
        }

        /// <summary>El icono del objeto (el mismo que en el inventario).</summary>
        static Texture IconTexture(ItemDef def)
        {
            var sprite = UiKit.Icon(UiKit.IconFor(def));
            return sprite ? sprite.texture : Texture2D.whiteTexture;
        }

        /// <summary>Alto que ocupan <paramref name="slots"/> casillas en <paramref name="cols"/> columnas.</summary>
        public static float Height(int slots, int cols, int cell, int gap) => Mathf.Ceil(slots / (float)cols) * (cell + gap);

        public static void Swatch(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c * new Color(1f, 1f, 1f, old.a);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
