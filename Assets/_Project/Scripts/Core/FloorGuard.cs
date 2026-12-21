using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Rede de segurança: guarda o último ponto em que o corpo estava apoiado no chão da sala e diz quando ele saiu dele (subiu numa
    /// parede ou num bloco, ou caiu para fora). O chão do jogo é todo na mesma altura.
    /// </summary>
    public sealed class FloorGuard
    {
        /// <summary>Folga de altura que ainda é chão (m), queda que devolve na hora (m) e tempo acima do chão até devolver (s).</summary>
        public const float Tolerance = 0.15f, FallDepth = 0.3f, PatienceSeconds = 0.25f;

        readonly float floor;
        float offFloor;

        public FloorGuard(Vector3 start)
        {
            floor = start.y;
            LastValid = start;
        }

        public Vector3 LastValid { get; private set; }

        /// <summary>Uma vez por quadro, depois de andar. Verdadeiro = devolva o corpo a <see cref="LastValid"/>.</summary>
        public bool ShouldReturn(Vector3 position, bool grounded, float deltaTime)
        {
            float height = position.y - floor;
            if (Mathf.Abs(height) <= Tolerance)
            {
                offFloor = 0f;
                if (grounded) LastValid = position;
                return false;
            }
            offFloor += deltaTime;
            if (height > -FallDepth && offFloor < PatienceSeconds) return false;
            offFloor = 0f;
            return true;
        }
    }
}
