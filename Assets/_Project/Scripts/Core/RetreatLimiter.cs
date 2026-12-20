namespace LastResort.Core
{
    /// <summary>
    /// Limita o recuo seguido sem atacar: depois de <see cref="MaxRetreat"/> segundos recuando, o inimigo luta por
    /// <see cref="Cooldown"/> segundos mesmo perto demais. Evita o vai-e-volta em volta de quinas (recua, perde a visão,
    /// se aproxima, vê de perto, recua...) sem que ele jamais ataque.
    /// </summary>
    public sealed class RetreatLimiter
    {
        public const float MaxRetreat = 1.5f;
        public const float Cooldown = 3f;

        float retreating;
        float blockedLeft;

        /// <summary>Chamar todo quadro de decisão. Devolve se o recuo é permitido agora.</summary>
        public bool Allows(float dt)
        {
            if (blockedLeft > 0f)
            {
                blockedLeft -= dt;
                return false;
            }
            return true;
        }

        /// <summary>Informa o que o inimigo fez no quadro: recuou ou não.</summary>
        public void Report(bool retreated, float dt)
        {
            if (!retreated) { retreating = 0f; return; }
            retreating += dt;
            if (retreating >= MaxRetreat)
            {
                retreating = 0f;
                blockedLeft = Cooldown;
            }
        }
    }
}
