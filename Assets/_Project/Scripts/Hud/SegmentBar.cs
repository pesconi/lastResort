using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Barra em blocos inclinados: cheios, o bloco parcial mais fraco e os vazios quase apagados.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SegmentBar : MaskableGraphic
    {
        public const int Blocks = 20;
        const float Gap = 3f, Slant = 7f;
        static readonly Color Partial = new Color(0.55f, 0.16f, 0.13f), Empty = new Color(0.2f, 0.07f, 0.09f);
        float fraction = 1f;

        public float Fraction
        {
            get => fraction;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(value, fraction)) return;
                fraction = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float step = (r.width - Slant + Gap) / Blocks, width = step - Gap;
            for (int i = 0; i < Blocks; i++)
            {
                float filled = fraction * Blocks - i;
                Color32 tone = filled >= 0.999f ? color : filled > 0.001f ? Partial : Empty;
                float x = r.xMin + i * step;
                int start = vh.currentVertCount;
                vh.AddVert(new Vector3(x, r.yMin), tone, Vector2.zero);
                vh.AddVert(new Vector3(x + Slant, r.yMax), tone, Vector2.zero);
                vh.AddVert(new Vector3(x + Slant + width, r.yMax), tone, Vector2.zero);
                vh.AddVert(new Vector3(x + width, r.yMin), tone, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
