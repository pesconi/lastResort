namespace LastResort.Core
{
    /// <summary>Vida inteira, sem regeneração. Dano é sempre positivo; morto não recebe mais dano.</summary>
    public sealed class Health
    {
        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        public float Fraction => Max <= 0 ? 0f : (float)Current / Max;

        public Health(int max) => Reset(max);

        public void Reset(int max)
        {
            Max = max < 1 ? 1 : max;
            Current = Max;
        }

        /// <summary>Define a vida atual (entre 1 e o máximo), por exemplo a vida trazida da sala anterior.</summary>
        public void SetCurrent(int value)
        {
            Current = value < 1 ? 1 : value > Max ? Max : value;
        }

        /// <summary>Aplica o dano e devolve quanto foi de fato tirado (0 se já estava morto ou o dano é inválido).</summary>
        public int Apply(int damage)
        {
            if (IsDead || damage <= 0) return 0;
            int applied = damage > Current ? Current : damage;
            Current -= applied;
            return applied;
        }
    }
}
