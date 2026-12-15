namespace LastResort.Core
{
    /// <summary>Recarga simples: fica pronta quando o tempo restante chega a zero.</summary>
    public sealed class Cooldown
    {
        public float Remaining { get; private set; }
        public float Duration { get; private set; }
        public bool IsReady => Remaining <= 0f;

        /// <summary>0 = acabou de disparar, 1 = pronta.</summary>
        public float Progress => Duration <= 0f ? 1f : 1f - Remaining / Duration;

        public void Trigger(float duration)
        {
            Duration = duration < 0f ? 0f : duration;
            Remaining = Duration;
        }

        public void Tick(float deltaTime)
        {
            if (Remaining <= 0f) return;
            Remaining -= deltaTime;
            if (Remaining < 0f) Remaining = 0f;
        }

        public void Reset() => Remaining = 0f;
    }
}
