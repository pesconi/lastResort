using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// O golpe desenhado como um arco fino no chão, exatamente na beira da área que acerta (nunca maior que o alcance).
    /// Entra no lugar do disco da cena quando a arma traz os próprios números.
    /// </summary>
    public sealed class SwingArc
    {
        const int Steps = 24;
        const float Thickness = 0.26f;

        readonly Mesh mesh = new Mesh { name = "ArcoDoGolpe" };
        readonly List<Vector3> points = new List<Vector3>((Steps + 1) * 2);

        public SwingArc(GameObject visual)
        {
            var triangles = new int[Steps * 6];
            for (int i = 0; i < Steps; i++)
            {
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            for (int i = 0; i < (Steps + 1) * 2; i++) points.Add(Vector3.zero);
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            visual.GetComponent<MeshFilter>().sharedMesh = mesh;
            visual.transform.localPosition = new Vector3(0f, visual.transform.localPosition.y, 0f);
            visual.transform.localScale = Vector3.one;
        }

        /// <summary>Refaz o arco com o alcance, o raio e a abertura do golpe da vez.</summary>
        public void Fit(in MeleeAttackData strike)
        {
            float half = strike.arcDegrees * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i <= Steps; i++)
            {
                float k = i / (float)Steps * 2f - 1f;
                float angle = k * half;
                float edge = CombatMath.StrikeEdge(strike.reach, strike.radius, angle);
                var dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                points[i * 2] = dir * (edge * (1f - Thickness * (1f - k * k))); // afina até sumir nas pontas
                points[i * 2 + 1] = dir * edge;
            }
            mesh.SetVertices(points);
            mesh.RecalculateBounds();
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}
