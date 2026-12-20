using LastResort.Core;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Room
{
    /// <summary>Monta a <see cref="WalkGrid"/> do chão que a NavMesh da sala cobre (usado pelo fogo do Soldador e pelas barreiras do chefão 2).</summary>
    public static class NavWalkGrid
    {
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        /// <summary>Nulo se a sala ainda não tem malha.</summary>
        public static WalkGrid Build(float cell)
        {
            var tri = NavMesh.CalculateTriangulation();
            if (tri.vertices == null || tri.vertices.Length == 0) return null;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var v in tri.vertices)
            {
                min = Vector2.Min(min, Flat(v));
                max = Vector2.Max(max, Flat(v));
            }
            int w = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / cell));
            int h = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / cell));
            float y = tri.vertices[0].y;
            return new WalkGrid(min.x, min.y, w, h, cell, c =>
                NavMesh.SamplePosition(new Vector3(c.x, y, c.y), out var hit, cell * 0.5f, NavMesh.AllAreas)
                && Mathf.Abs(hit.position.x - c.x) <= cell * 0.5f + 0.01f && Mathf.Abs(hit.position.z - c.y) <= cell * 0.5f + 0.01f);
        }
    }
}
