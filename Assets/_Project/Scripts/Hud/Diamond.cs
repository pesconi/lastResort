using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Losango cheio (chefão no painel do setor, fases sob a barra, Fragmentos).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Diamond : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            Color32 tone = color;
            vh.AddVert(new Vector3(r.center.x, r.yMin), tone, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin, r.center.y), tone, Vector2.zero);
            vh.AddVert(new Vector3(r.center.x, r.yMax), tone, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.center.y), tone, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}
