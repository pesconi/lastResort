using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// O caminho curto da arma do chão até a mão: sai do lugar no primeiro quadro, persegue a mão onde ela estiver e chega sempre na hora
    /// certa, por mais que o jogador corra, golpeie ou esquive no meio. Só desenho: a arma já vale desde o toque.
    /// </summary>
    public static class WeaponFlight
    {
        public const float Seconds = 0.12f;
        const float Arc = 0.12f;

        /// <summary>Parte do caminho já feita (0 a 1).</summary>
        public static float Progress(float age) => Mathf.Clamp01(age / Seconds);

        public static bool Arrived(float age) => age >= Seconds;

        /// <param name="hand">Onde a mão está neste quadro, não onde estava no toque.</param>
        public static Vector3 Position(Vector3 floor, Vector3 hand, float progress)
        {
            float t = Mathf.Clamp01(progress);
            return Vector3.Lerp(floor, hand, t) + Vector3.up * (Arc * 4f * t * (1f - t));
        }
    }
}
