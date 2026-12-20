using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Espaça as letras de um <see cref="Text"/> de uma linha só, mantendo o alinhamento.</summary>
    public sealed class LetterSpacing : BaseMeshEffect
    {
        float spacing;

        public float Spacing
        {
            get => spacing;
            set
            {
                spacing = value;
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || spacing == 0f) return;
            int letters = vh.currentVertCount / 4;
            if (letters < 2) return;
            var anchor = ((Text)graphic).alignment;
            float pivot = anchor == TextAnchor.MiddleCenter || anchor == TextAnchor.UpperCenter || anchor == TextAnchor.LowerCenter ? 0.5f
                : anchor == TextAnchor.MiddleRight || anchor == TextAnchor.UpperRight || anchor == TextAnchor.LowerRight ? 1f : 0f;
            var vertex = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                vertex.position.x += spacing * (i / 4 - (letters - 1) * pivot);
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
