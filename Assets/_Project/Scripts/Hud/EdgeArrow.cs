using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Seta cheia que aponta para a direita, com contorno escuro para ler sobre qualquer chão.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdgeArrow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            Triangle(vh, r, 1.3f, new Color(0f, 0f, 0f, 0.75f * color.a));
            Triangle(vh, r, 1f, color);
        }

        static void Triangle(VertexHelper vh, Rect r, float scale, Color32 tone)
        {
            int first = vh.currentVertCount;
            Vector2 half = r.size * (0.5f * scale), middle = r.center - new Vector2(r.width * 0.1f, 0f);
            vh.AddVert(middle + new Vector2(-half.x * 0.6f, -half.y), tone, Vector2.zero);
            vh.AddVert(middle + new Vector2(-half.x * 0.6f, half.y), tone, Vector2.zero);
            vh.AddVert(middle + new Vector2(half.x * 1.1f, 0f), tone, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
        }
    }
}
