using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Marca na borda da tela para o perigo que está fora do quadro (Arte A2a). Contas puras no plano da tela, em metros, com a origem no
    /// centro do quadro: x para a direita e y para cima. Só mostra; nada aqui muda o combate.
    /// </summary>
    public static class EdgeMarkModel
    {
        /// <summary>Um projétil a mais segundos que isto de entrar no quadro ainda não ganha marca.</summary>
        public const float LookAhead = 0.8f;
        /// <summary>A marca fica acesa pelo menos este tempo: um tiro rápido entraria antes de ela ser vista.</summary>
        public const float HoldSeconds = 0.35f;
        /// <summary>Marcas mais juntas que isto (m na tela) viram uma só.</summary>
        public const float MergeDistance = 0.7f;
        public const int MaxMarks = 12;

        /// <summary>O ponto da borda (com a folga <paramref name="inset"/>) mais perto de um perigo fora do quadro.</summary>
        public static Vector2 Clamp(Vector2 point, Vector2 half, float inset) => new Vector2(
            Mathf.Clamp(point.x, inset - half.x, half.x - inset), Mathf.Clamp(point.y, inset - half.y, half.y - inset));

        public static bool IsOutside(Vector2 point, Vector2 half) => Mathf.Abs(point.x) > half.x || Mathf.Abs(point.y) > half.y;

        /// <summary>Por onde e em quanto tempo algo em linha reta entra no quadro; falso se já está dentro, passa ao largo ou demora.</summary>
        public static bool Enters(Vector2 point, Vector2 velocity, Vector2 half, out Vector2 entry)
        {
            entry = point;
            if (!IsOutside(point, half)) return false;
            float from = 0f, to = LookAhead;
            if (!Slab(point.x, velocity.x, half.x, ref from, ref to) || !Slab(point.y, velocity.y, half.y, ref from, ref to)) return false;
            entry = point + velocity * from;
            return true;
        }

        static bool Slab(float at, float speed, float half, ref float from, ref float to)
        {
            if (Mathf.Abs(speed) < 1e-4f) return Mathf.Abs(at) <= half;
            float a = (-half - at) / speed, b = (half - at) / speed;
            from = Mathf.Max(from, Mathf.Min(a, b));
            to = Mathf.Min(to, Mathf.Max(a, b));
            return from <= to;
        }

        /// <summary>
        /// Tira a seta de cima de um painel da HUD: ela recua da borda até logo depois dele, no eixo em que aponta (tela em pontos, y para cima).
        /// </summary>
        public static Vector2 ClearOf(Vector2 at, float size, float angle, Rect panel)
        {
            float half = size * 0.5f;
            var grown = new Rect(panel.x - half, panel.y - half, panel.width + size, panel.height + size);
            if (!grown.Contains(at)) return at;
            if (angle == 0f) return new Vector2(grown.xMin, at.y);
            if (angle == 180f) return new Vector2(grown.xMax, at.y);
            return new Vector2(at.x, angle > 0f ? grown.yMin : grown.yMax);
        }

        /// <summary>Para onde a seta aponta, em graus (0 = direita): da borda para fora, pelo lado em que a marca encosta.</summary>
        public static float Outward(Vector2 mark, Vector2 half)
        {
            float gapX = half.x - Mathf.Abs(mark.x), gapY = half.y - Mathf.Abs(mark.y);
            if (gapX <= gapY) return mark.x >= 0f ? 0f : 180f;
            return mark.y >= 0f ? 90f : -90f;
        }
    }
}
