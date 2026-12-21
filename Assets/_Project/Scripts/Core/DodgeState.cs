namespace LastResort.Core
{
    /// <summary>Esquiva: dura um tempo fixo, é invulnerável só no começo e a recarga corre depois que ela termina.</summary>
    public sealed class DodgeState
    {
        readonly Cooldown cooldown = new Cooldown();
        float elapsed = -1f;
        float duration;
        float invulnerableTime;
        float cooldownTime;

        public bool IsDodging => elapsed >= 0f;
        public bool IsInvulnerable => IsDodging && elapsed < invulnerableTime;
        /// <summary>Fração já decorrida da esquiva em curso (0 a 1); 1 fora dela.</summary>
        public float Progress => !IsDodging || duration <= 0f ? 1f : elapsed / duration;
        public bool IsReady => !IsDodging && cooldown.IsReady;

        /// <summary>0 = acabou de esquivar, 1 = pronta de novo.</summary>
        public float ReadyProgress => IsDodging ? 0f : cooldown.Progress;

        public bool TryStart(float dodgeDuration, float invulnerable, float recharge)
        {
            if (!IsReady) return false;
            duration = dodgeDuration;
            invulnerableTime = invulnerable;
            cooldownTime = recharge;
            elapsed = 0f;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsDodging)
            {
                cooldown.Tick(deltaTime);
                return;
            }
            elapsed += deltaTime;
            if (elapsed >= duration) End();
        }

        /// <summary>Deixa a esquiva pronta de novo na hora (a fusão Ceifa). Não interrompe uma esquiva em curso.</summary>
        public void Recharge() => cooldown.Reset();

        /// <summary>Encerra a esquiva antes da hora (por exemplo, ao morrer) e começa a recarga.</summary>
        public void End()
        {
            if (!IsDodging) return;
            elapsed = -1f;
            cooldown.Trigger(cooldownTime);
        }
    }
}
