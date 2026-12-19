using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Onde uma mancha de fogo pode ficar. Lógica pura, testada em EditMode.</summary>
    public static class FirePatchRules
    {
        /// <summary>
        /// A mancha é válida se não está em cima da porta nem do ponto de entrada (<paramref name="keepClear"/>, com folga),
        /// não encosta nas outras manchas e as manchas juntas não cortam a sala (<paramref name="grid"/>).
        /// </summary>
        public static bool IsValid(Vector2 center, float radius, IReadOnlyList<Vector2> keepClear, float keepClearDistance,
            IReadOnlyList<FireShape> others, float minGap, WalkGrid grid, float playerMargin, float minReachFraction)
        {
            for (int i = 0; i < keepClear.Count; i++)
                if (Vector2.Distance(center, keepClear[i]) - radius < keepClearDistance) return false;
            for (int i = 0; i < others.Count; i++)
                if (Vector2.Distance(center, others[i].center) < radius + others[i].radius + minGap) return false;
            if (grid == null) return true;
            var all = new List<FireShape>(others) { new FireShape(center, radius) };
            return !grid.Blocks(all, playerMargin, keepClear, minReachFraction);
        }
    }
}
