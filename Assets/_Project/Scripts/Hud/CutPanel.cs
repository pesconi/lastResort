using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Painel do visor: fundo escuro e borda fina, com os cantos de cima à esquerda e de baixo à direita cortados.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CutPanel : MaskableGraphic
    {
        float cut = 16f, border = 2f;
        Color32 borderColor = new Color32(80, 118, 150, 255);

        public void Style(float cutSize, float borderWidth, Color fill, Color edge)
        {
            cut = cutSize;
            border = borderWidth;
            color = fill;
            borderColor = edge;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float c = Mathf.Min(cut, r.width * 0.5f, r.height * 0.5f);
            var outer = Outline(r, c);
            var inner = Outline(new Rect(r.x + border, r.y + border, r.width - 2f * border, r.height - 2f * border), Mathf.Max(0f, c - border * 0.6f));

            Color32 fill = color;
            for (int i = 0; i < inner.Length; i++) vh.AddVert(inner[i], fill, Vector2.zero);
            for (int i = 1; i < inner.Length - 1; i++) vh.AddTriangle(0, i, i + 1);

            if (border <= 0f) return;
            for (int i = 0; i < outer.Length; i++)
            {
                int next = (i + 1) % outer.Length, start = vh.currentVertCount;
                vh.AddVert(outer[i], borderColor, Vector2.zero);
                vh.AddVert(outer[next], borderColor, Vector2.zero);
                vh.AddVert(inner[next], borderColor, Vector2.zero);
                vh.AddVert(inner[i], borderColor, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }

        // y cresce para cima: o canto cortado "de cima à esquerda" é (xMin, yMax).
        static Vector3[] Outline(Rect r, float c) => new[]
        {
            new Vector3(r.xMin, r.yMin), new Vector3(r.xMin, r.yMax - c), new Vector3(r.xMin + c, r.yMax),
            new Vector3(r.xMax, r.yMax), new Vector3(r.xMax, r.yMin + c), new Vector3(r.xMax - c, r.yMin),
        };
    }
}
