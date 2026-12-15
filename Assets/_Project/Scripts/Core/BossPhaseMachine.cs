using System;

namespace LastResort.Core
{
    /// <summary>
    /// Fases de um chefão guiadas pela vida. Cada limiar é uma fração de vida (de 0 a 1, em ordem decrescente):
    /// com a vida no limiar ou abaixo dele, a fase seguinte começa. A fase só avança, nunca volta, e um golpe grande
    /// que atravessa vários limiares avança uma fase por vez (cada troca tem a sua pausa legível).
    /// </summary>
    public sealed class BossPhaseMachine
    {
        readonly float[] thresholds;

        /// <summary>Fase atual, a partir de 0.</summary>
        public int Phase { get; private set; }
        public int PhaseCount => thresholds.Length + 1;
        public bool IsLastPhase => Phase >= thresholds.Length;

        public BossPhaseMachine(float[] thresholds)
        {
            if (thresholds == null) throw new ArgumentNullException(nameof(thresholds));
            for (int i = 0; i < thresholds.Length; i++)
            {
                if (thresholds[i] <= 0f || thresholds[i] >= 1f)
                    throw new ArgumentOutOfRangeException(nameof(thresholds), "Limiar fora de (0, 1).");
                if (i > 0 && thresholds[i] >= thresholds[i - 1])
                    throw new ArgumentException("Os limiares devem ser decrescentes.", nameof(thresholds));
            }
            this.thresholds = (float[])thresholds.Clone();
        }

        /// <summary>Fase em que a vida pede estar (pode estar à frente da atual).</summary>
        public int PhaseFor(float healthFraction)
        {
            int phase = 0;
            while (phase < thresholds.Length && healthFraction <= thresholds[phase]) phase++;
            return phase;
        }

        /// <summary>Há uma troca de fase esperando (a vida já passou do próximo limiar).</summary>
        public bool ShouldAdvance(float healthFraction) => PhaseFor(healthFraction) > Phase;

        /// <summary>Avança uma fase se a vida pede. Devolve true se avançou.</summary>
        public bool TryAdvance(float healthFraction)
        {
            if (!ShouldAdvance(healthFraction)) return false;
            Phase++;
            return true;
        }

        /// <summary>Limiar da fase seguinte (para as marcas na barra de vida), ou 0 na última.</summary>
        public float Threshold(int index) => index >= 0 && index < thresholds.Length ? thresholds[index] : 0f;
    }
}
