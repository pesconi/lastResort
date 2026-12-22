using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Quanto da roupa do protagonista a mancha já tomou, de 0 (limpa) a 1 (o máximo do desenho). Só visual. Regra PROVISÓRIA da prova de
    /// arte: cresce por inimigo morto e zera na tentativa seguinte; a regra de verdade é da fatia A3.
    /// </summary>
    public sealed class StainLevel
    {
        int run = -1;

        public float Value { get; private set; }

        /// <summary>Tentativa em andamento: se mudou, a roupa volta a ficar limpa. Verdadeiro quando zerou.</summary>
        public bool Enter(int currentRun)
        {
            if (currentRun == run) return false;
            run = currentRun;
            Value = 0f;
            return true;
        }

        /// <summary>Um inimigo morreu; com <paramref name="killsToMax"/> mortes a mancha chega ao máximo e para.</summary>
        public void AddKill(int killsToMax) => Value = Mathf.Min(1f, Value + 1f / Mathf.Max(1, killsToMax));

        /// <summary>Tecla de teste: pula para o próximo degrau da lista (crescente); depois do último, volta ao primeiro.</summary>
        public void Cycle(float[] steps)
        {
            if (steps == null || steps.Length == 0) return;
            foreach (float step in steps)
                if (step > Value + 0.001f) { Set(step); return; }
            Set(steps[0]);
        }

        public void Set(float value) => Value = Mathf.Clamp01(value);
    }
}
