namespace LastResort.Hud
{
    /// <summary>
    /// O trecho claro do dano recente numa barra de vida: fica parado um instante no valor de antes do golpe e depois
    /// encolhe até o valor atual. Golpes seguidos se somam no mesmo trecho.
    /// </summary>
    public sealed class DamageTrail
    {
        public const float HoldSeconds = 0.5f, DrainPerSecond = 0.35f;

        float last, hold;

        /// <summary>Fim do trecho claro (fração da barra); nunca menor que a vida atual.</summary>
        public float Value { get; private set; }

        public void Reset(float fraction)
        {
            Value = last = fraction;
            hold = 0f;
        }

        public void Tick(float fraction, float dt)
        {
            if (fraction >= Value) { Reset(fraction); return; }
            if (fraction < last) hold = HoldSeconds;
            last = fraction;
            if (hold > 0f) { hold -= dt; return; }
            Value -= DrainPerSecond * dt;
            if (Value < fraction) Value = fraction;
        }
    }
}
