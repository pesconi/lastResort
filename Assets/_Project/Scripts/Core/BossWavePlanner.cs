using System;

namespace LastResort.Core
{
    /// <summary>Regra de uma fase do chefão: quando e quantos reforços entram, e quantos podem estar vivos.</summary>
    [Serializable]
    public struct WaveRule
    {
        public float firstDelay;
        public float interval;
        public int chasers;
        public int shooters;
        public int maxAlive;
        /// <summary>Civis armados e escudeiros por onda (chefão 2; 0 nos chefões antigos).</summary>
        public int civilians;
        public int shields;
        /// <summary>Guardas e Aríetes por onda (chefão 3; 0 nos outros).</summary>
        public int guards;
        public int rams;
    }

    /// <summary>Reforços pedidos por uma onda.</summary>
    public readonly struct WaveSpawn
    {
        public readonly int chasers;
        public readonly int shooters;
        public readonly int civilians;
        public readonly int shields;
        public readonly int guards;
        public readonly int rams;
        public WaveSpawn(int chasers, int shooters, int civilians = 0, int shields = 0, int guards = 0, int rams = 0)
        {
            this.chasers = chasers; this.shooters = shooters; this.civilians = civilians; this.shields = shields;
            this.guards = guards; this.rams = rams;
        }
        public int Total => chasers + shooters + civilians + shields + guards + rams;
    }

    /// <summary>
    /// Ondas de reforços do chefão, por fase. A cada troca de fase o relógio recomeça com o atraso da fase nova;
    /// quando zera, entra uma onda (perseguidores primeiro) limitada pelo número de vivos, e o relógio volta ao
    /// intervalo. Com o limite cheio a onda espera e sai assim que abre vaga. Chefe morto: nunca mais há onda.
    /// Lógica pura (sem Unity) para ser testada em EditMode; quem cria os inimigos é <c>BossWaves</c>.
    /// </summary>
    public sealed class BossWavePlanner
    {
        readonly WaveRule[] rules;
        float timer;
        int phase = -1;
        bool finished;

        public int WavesSpawned { get; private set; }

        public BossWavePlanner(WaveRule[] rules)
        {
            if (rules == null || rules.Length == 0) throw new ArgumentException("Sem regras de onda.", nameof(rules));
            this.rules = (WaveRule[])rules.Clone();
        }

        WaveRule RuleFor(int p) => rules[Math.Clamp(p, 0, rules.Length - 1)];

        /// <summary>Avança o relógio. <paramref name="alive"/> = reforços vivos agora (sem contar o chefe).</summary>
        public WaveSpawn Tick(float dt, int phaseNow, int alive, bool bossAlive)
        {
            if (!bossAlive) finished = true;
            if (finished) return default;
            if (phaseNow != phase)
            {
                phase = phaseNow;
                timer = RuleFor(phase).firstDelay;
            }
            timer -= dt;
            if (timer > 0f) return default;

            var rule = RuleFor(phase);
            int room = Math.Max(0, rule.maxAlive - alive);
            if (room == 0) return default; // espera vaga: o relógio fica zerado
            int chasers = Math.Min(Math.Max(0, rule.chasers), room);
            int shooters = Math.Min(Math.Max(0, rule.shooters), room - chasers);
            int civilians = Math.Min(Math.Max(0, rule.civilians), room - chasers - shooters);
            int shields = Math.Min(Math.Max(0, rule.shields), room - chasers - shooters - civilians);
            // Guardas e Aríetes ocupam o que sobra das vagas.
            int left = room - chasers - shooters - civilians - shields;
            int guards = Math.Min(Math.Max(0, rule.guards), left);
            int rams = Math.Min(Math.Max(0, rule.rams), left - guards);
            timer = rule.interval;
            if (chasers + shooters + civilians + shields + guards + rams == 0) return default;
            WavesSpawned++;
            return new WaveSpawn(chasers, shooters, civilians, shields, guards, rams);
        }
    }
}
