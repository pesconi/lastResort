using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Desenho da lâmina no lugar da arma (por código, sem arte de terceiros). As outras armas têm o próprio desenho: <see cref="FistGlyph"/>.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BladeGlyph : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            Vector2 At(float u, float v) => new Vector2(r.xMin + r.width * u, r.yMin + r.height * v);
            float w = r.width;
            Quad(vh, At(0.3f, 0.3f), At(0.98f, 0.98f), w * 0.13f, w * 0.01f); // lâmina
            Quad(vh, At(0.18f, 0.39f), At(0.39f, 0.18f), w * 0.07f, w * 0.07f); // guarda, curta e junto do cabo
            Quad(vh, At(0.08f, 0.08f), At(0.29f, 0.29f), w * 0.08f, w * 0.08f); // cabo
        }

        void Quad(VertexHelper vh, Vector2 from, Vector2 to, float fromWidth, float toWidth)
        {
            var side = (to - from).normalized;
            side = new Vector2(-side.y, side.x);
            Color32 tone = color;
            int start = vh.currentVertCount;
            vh.AddVert(from + side * (fromWidth * 0.5f), tone, Vector2.zero);
            vh.AddVert(to + side * (toWidth * 0.5f), tone, Vector2.zero);
            vh.AddVert(to - side * (toWidth * 0.5f), tone, Vector2.zero);
            vh.AddVert(from - side * (fromWidth * 0.5f), tone, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
