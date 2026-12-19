using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Um círculo de fogo no chão (centro no plano x,z).</summary>
    public readonly struct FireShape
    {
        public readonly Vector2 center;
        public readonly float radius;
        public FireShape(Vector2 center, float radius) { this.center = center; this.radius = radius; }
    }

    /// <summary>
    /// Grade grossa do chão andável da sala. Serve para saber se um conjunto de manchas de fogo corta a sala em
    /// pedaços (tampa a única passagem). Lógica pura, testada em EditMode; quem a enche é o <c>FireField</c>.
    /// </summary>
    public sealed class WalkGrid
    {
        readonly float minX, minZ, cell;
        readonly int width, height;
        readonly bool[] walk;

        public WalkGrid(float minX, float minZ, int width, int height, float cell, System.Func<Vector2, bool> isWalkable)
        {
            this.minX = minX; this.minZ = minZ; this.width = width; this.height = height; this.cell = cell;
            walk = new bool[width * height];
            for (int z = 0; z < height; z++)
                for (int x = 0; x < width; x++)
                    walk[z * width + x] = isWalkable(Center(x, z));
        }

        Vector2 Center(int x, int z) => new Vector2(minX + (x + 0.5f) * cell, minZ + (z + 0.5f) * cell);

        bool Cell(Vector2 p, out int x, out int z)
        {
            x = Mathf.FloorToInt((p.x - minX) / cell);
            z = Mathf.FloorToInt((p.y - minZ) / cell);
            return x >= 0 && z >= 0 && x < width && z < height;
        }

        int Reach(bool[] open, int startX, int startZ, bool[] seen)
        {
            var stack = new Stack<int>();
            stack.Push(startZ * width + startX);
            seen[startZ * width + startX] = true;
            int count = 0;
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                count++;
                int x = i % width, z = i / width;
                Try(x + 1, z); Try(x - 1, z); Try(x, z + 1); Try(x, z - 1);
            }
            return count;

            void Try(int nx, int nz)
            {
                if (nx < 0 || nz < 0 || nx >= width || nz >= height) return;
                int j = nz * width + nx;
                if (!open[j] || seen[j]) return;
                seen[j] = true;
                stack.Push(j);
            }
        }

        /// <summary>
        /// Verdadeiro se as manchas (com <paramref name="margin"/> de folga para o corpo do jogador) impedem de ir de um
        /// ponto de <paramref name="mustReach"/> a todos os outros, ou isolam mais que <c>1 - minReachFraction</c>
        /// do chão que sobra. O primeiro ponto é a referência (a porta).
        /// </summary>
        public bool Blocks(IReadOnlyList<FireShape> patches, float margin, IReadOnlyList<Vector2> mustReach, float minReachFraction)
        {
            var open = new bool[walk.Length];
            var all = new bool[walk.Length];
            int openCount = 0;
            for (int z = 0; z < height; z++)
                for (int x = 0; x < width; x++)
                {
                    int i = z * width + x;
                    all[i] = walk[i];
                    if (!walk[i]) continue;
                    var c = Center(x, z);
                    bool burning = false;
                    for (int k = 0; k < patches.Count && !burning; k++)
                        burning = (c - patches[k].center).sqrMagnitude <= (patches[k].radius + margin) * (patches[k].radius + margin);
                    open[i] = !burning;
                    if (open[i]) openCount++;
                }
            if (mustReach.Count == 0 || openCount == 0) return openCount == 0;

            // Chão que já era alcançável da porta sem fogo (ilhas de fora da sala não contam).
            if (!Cell(mustReach[0], out int bx, out int bz) || !all[bz * width + bx]) return false;
            var baseSeen = new bool[walk.Length];
            Reach(all, bx, bz, baseSeen);

            if (!open[bz * width + bx]) return true;
            var seen = new bool[walk.Length];
            int reached = Reach(open, bx, bz, seen);
            for (int k = 1; k < mustReach.Count; k++)
                if (Cell(mustReach[k], out int x, out int z) && all[z * width + x] && !seen[z * width + x]) return true;

            int baselineOpen = 0; // chão aberto que já era alcançável da porta sem fogo
            for (int i = 0; i < open.Length; i++) if (open[i] && baseSeen[i]) baselineOpen++;
            return baselineOpen > 0 && reached < minReachFraction * baselineOpen;
        }
    }
}
