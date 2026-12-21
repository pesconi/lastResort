using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Encaixe do clipe de golpe nos tempos do dado: o clipe é autorado com marcas fixas (aviso até <see cref="ActiveStart"/>,
    /// impacto até <see cref="ActiveEnd"/>, depois a recuperação) e cada fase do <see cref="ActionTimeline"/> percorre o seu trecho.
    /// O dado manda; o clipe estica ou encurta. Mudar um número de combate nunca pede refazer animação.
    /// </summary>
    public static class StrikeClipTime
    {
        public const float ActiveStart = 0.5f;
        public const float ActiveEnd = 0.6f;

        /// <summary>Tempo normalizado (0 a 1) do clipe para a fase e a fração já decorrida dela.</summary>
        public static float Evaluate(AttackPhase phase, float progress)
        {
            float p = Mathf.Clamp01(progress);
            return phase switch
            {
                AttackPhase.Windup => p * ActiveStart,
                AttackPhase.Active => Mathf.Lerp(ActiveStart, ActiveEnd, p),
                AttackPhase.Recovery => Mathf.Lerp(ActiveEnd, 1f, p),
                _ => 0f,
            };
        }
    }
}
