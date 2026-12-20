using UnityEngine;

namespace LastResort.Hud
{
    /// <summary>
    /// A HUD falhando junto com o filtro, no final: treme em degraus, pisca cada vez mais apagada e some.
    /// Em degraus (não suave), como a falha do filtro. Sem sorteio: a mesma hora dá o mesmo quadro.
    /// </summary>
    public static class HudFailure
    {
        public const float Seconds = 1.6f;
        const float Step = 0.06f;

        public static bool Finished(float since) => since >= Seconds;

        public static void At(float since, out float alpha, out float offset)
        {
            if (since <= 0f) { alpha = 1f; offset = 0f; return; }
            if (Finished(since)) { alpha = 0f; offset = 0f; return; }
            float t = since / Seconds;
            int step = Mathf.FloorToInt(since / Step);
            float a = Noise(step), b = Noise(step + 101);
            alpha = (1f - t * 0.6f) * (a < t * 0.7f ? 0.1f : 1f);
            offset = (b - 0.5f) * 2f * (8f + 40f * t);
        }

        static float Noise(int n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + 4.1f) * 43758.5453f, 1f);
    }
}
