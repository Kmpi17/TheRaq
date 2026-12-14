using UnityEngine;
using UnityEngine.UI;

namespace GTAChiraq
{
    /// <summary>
    /// La chapa de «Bajo las vías»: un rectángulo con dos esquinas cortadas (arriba a la derecha y abajo a la izquierda),
    /// con filo y remaches si se piden. Se dibuja como malla, así que es nítida a cualquier tamaño y no usa texturas.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlateGraphic : MaskableGraphic
    {
        float cut = 14f, edge;
        Color edgeColor = Color.clear;
        bool rivets;

        public void Shape(float cutSize, float edgeWidth = 0f, Color edgeTint = default, bool withRivets = false)
        {
            cut = cutSize;
            edge = edgeWidth;
            edgeColor = edgeTint;
            rivets = withRivets;
            SetVerticesDirty();
        }

        public void SetEdge(float width, Color tint)
        {
            if (Mathf.Approximately(edge, width) && edgeColor == tint) return;
            edge = width;
            edgeColor = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            if (r.width <= 0f || r.height <= 0f) return;
            if (edge > 0f && edgeColor.a > 0f)
            {
                Plate(vh, r, cut, edgeColor * new Color(1f, 1f, 1f, color.a));
                r = new Rect(r.x + edge, r.y + edge, r.width - edge * 2f, r.height - edge * 2f);
                Plate(vh, r, Mathf.Max(0f, cut - edge * 0.6f), color);
            }
            else Plate(vh, r, cut, color);
            if (!rivets) return;
            Rivet(vh, new Vector2(r.xMin + 16f, r.yMax - 16f));
            Rivet(vh, new Vector2(r.xMax - 16f, r.yMin + 16f));
        }

        static void Plate(VertexHelper vh, Rect r, float cut, Color c)
        {
            float k = Mathf.Min(cut, r.width * 0.5f, r.height * 0.5f);
            int n = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin, r.yMax), c, Vector4.zero);
            vh.AddVert(new Vector3(r.xMax - k, r.yMax), c, Vector4.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMax - k), c, Vector4.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMin), c, Vector4.zero);
            vh.AddVert(new Vector3(r.xMin + k, r.yMin), c, Vector4.zero);
            vh.AddVert(new Vector3(r.xMin, r.yMin + k), c, Vector4.zero);
            for (int i = 1; i < 5; i++) vh.AddTriangle(n, n + i, n + i + 1);
        }

        static void Rivet(VertexHelper vh, Vector2 at)
        {
            const int sides = 10;
            int n = vh.currentVertCount;
            vh.AddVert(at, UiKit.SteelLight, Vector4.zero);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                vh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4f, UiKit.SteelLight, Vector4.zero);
            }
            for (int i = 0; i < sides; i++) vh.AddTriangle(n, n + 1 + (i + 1) % sides, n + 1 + i);
        }
    }
}
