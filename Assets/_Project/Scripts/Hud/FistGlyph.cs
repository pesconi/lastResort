using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Punho fechado de frente, em linha fina, no lugar da arma (por código, sem arte de terceiros).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FistGlyph : MaskableGraphic
    {
        const float Line = 0.045f;

        // Em fração do quadro: contorno dos quatro dedos dobrados, as divisas entre eles, o polegar por cima e o pulso.
        static readonly Vector2[][] Strokes =
        {
            new[] { P(.12f, .44f), P(.12f, .78f), P(.17f, .85f), P(.28f, .86f), P(.32f, .90f), P(.47f, .91f), P(.51f, .88f), P(.65f, .88f), P(.69f, .83f), P(.82f, .81f), P(.87f, .75f), P(.87f, .42f), P(.79f, .27f) },
            new[] { P(.32f, .90f), P(.32f, .53f) },
            new[] { P(.51f, .88f), P(.51f, .53f) },
            new[] { P(.69f, .83f), P(.69f, .46f) },
            new[] { P(.12f, .44f), P(.17f, .53f), P(.55f, .53f), P(.63f, .47f), P(.60f, .38f), P(.40f, .36f) },
            new[] { P(.12f, .44f), P(.17f, .30f), P(.27f, .22f), P(.27f, .06f) },
            new[] { P(.79f, .27f), P(.74f, .20f), P(.74f, .06f) },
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
