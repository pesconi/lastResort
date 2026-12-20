using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Empurrão no plano do chão que desacelera até parar. Devolve o deslocamento de cada quadro.</summary>
    public struct KnockbackMotion
    {
        Vector3 velocity;

        /// <summary>Velocidade do empurrão agora (m/s).</summary>
        public float Speed => velocity.magnitude;

        public bool IsMoving => velocity.sqrMagnitude > 0.0001f;

        public void Apply(Vector3 direction, float speed)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f || speed <= 0f) return;
            velocity = direction.normalized * speed;
        }

        public Vector3 Tick(float deltaTime, float deceleration)
        {
            if (!IsMoving) return Vector3.zero;
            Vector3 start = velocity;
            velocity = Vector3.MoveTowards(velocity, Vector3.zero, deceleration * deltaTime);
            return (start + velocity) * (0.5f * deltaTime);
        }

        public void Stop() => velocity = Vector3.zero;
    }
}
