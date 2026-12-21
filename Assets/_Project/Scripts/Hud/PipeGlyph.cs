using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Pedaço de cano com a ponta em gancho, em linha fina, no lugar da arma (por código, sem arte de terceiros).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PipeGlyph : MaskableGraphic
    {
        const float Line = 0.045f;

        // Em fração do quadro: o tubo na diagonal, a luva de emenda e a ponta curva.
        static readonly Vector2[][] Strokes =
        {
            new[] { P(.10f, .16f), P(.68f, .74f), P(.80f, .80f), P(.92f, .70f), P(.92f, .56f) },
            new[] { P(.18f, .08f), P(.72f, .62f), P(.79f, .66f), P(.82f, .62f), P(.82f, .54f) },
            new[] { P(.10f, .16f), P(.18f, .08f) }, new[] { P(.92f, .56f), P(.82f, .54f) },
            new[] { P(.27f, .33f), P(.35f, .25f) }, new[] { P(.33f, .39f), P(.41f, .31f) },
        };

        static Vector2 P(float x, float y) => new Vector2(x, y);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float half = r.width * Line * 0.5f;
            foreach (var stroke in Strokes)
                for (int i = 1; i < stroke.Length; i++)
                    Segment(vh, r.min + Vector2.Scale(stroke[i - 1], r.size), r.min + Vector2.Scale(stroke[i], r.size), half);
        }

        void Segment(VertexHelper vh, Vector2 from, Vector2 to, float half)
        {
            Vector2 along = (to - from).normalized * half, side = new Vector2(-along.y, along.x);
            from -= along * 0.6f; // passa um pouco do vértice: a junta fica cheia
            to += along * 0.6f;
            Color32 tone = color;
            int start = vh.currentVertCount;
            vh.AddVert(from + side, tone, Vector2.zero);
            vh.AddVert(to + side, tone, Vector2.zero);
            vh.AddVert(to - side, tone, Vector2.zero);
            vh.AddVert(from - side, tone, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
