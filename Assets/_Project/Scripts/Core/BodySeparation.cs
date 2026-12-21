using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Separa dois corpos em pé (círculos no plano do chão). O jogador usa isto no lugar da separação automática do
    /// <c>CharacterController</c>, que o tirava de dentro de um inimigo pelo caminho mais curto, mesmo por cima ou através da parede.
    /// </summary>
    public static class BodySeparation
    {
        /// <summary>
        /// Quanto <paramref name="self"/> anda para deixar de cortar <paramref name="other"/>, terminando com a folga
        /// <paramref name="gap"/>. Zero se eles não se cortam. Com os centros juntos, sai por <paramref name="fallback"/>.
        /// </summary>
        public static Vector3 Push(Vector3 self, float selfRadius, Vector3 other, float otherRadius, float gap, Vector3 fallback)
        {
            Vector3 away = self - other;
            away.y = 0f;
            float distance = away.magnitude, touch = selfRadius + otherRadius;
            if (distance >= touch) return Vector3.zero;
            fallback.y = 0f;
            Vector3 direction = distance > 0.001f ? away / distance : fallback.sqrMagnitude > 0.0001f ? fallback.normalized : Vector3.forward;
            return direction * (touch + gap - distance);
        }
    }
}
