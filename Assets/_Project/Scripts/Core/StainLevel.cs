using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Quanto da roupa do protagonista a mancha já tomou, de 0 (limpa) a 1 (o máximo do desenho). Só visual. Regra PROVISÓRIA da prova de
    /// arte: cresce por inimigo morto e zera na tentativa seguinte; a regra de verdade é da fatia A3. O lugar muda de uma tentativa para a
    /// outra e nunca no meio dela.
    /// </summary>
    public sealed class StainLevel
    {
        /// <summary>Quantos desenhos de mancha existem: um por canal da máscara do protagonista.</summary>
        public const int Places = 4;

        readonly System.Random random;
        int run = -1;

        public StainLevel(int? seed = null)
        {
            random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            Place = random.Next(Places);
        }

        public float Value { get; private set; }
        /// <summary>Onde a roupa se suja nesta tentativa, de 0 a <see cref="Places"/> - 1.</summary>
        public int Place { get; private set; }

        /// <summary>Tentativa em andamento: se mudou, a roupa volta a ficar limpa e o lugar é outro. Verdadeiro quando zerou.</summary>
        public bool Enter(int currentRun)
        {
            if (currentRun == run) return false;
            if (run >= 0) Place = (Place + random.Next(1, Places)) % Places; // nunca o mesmo duas vezes seguidas
            run = currentRun;
            Value = 0f;
            return true;
        }

        /// <summary>Um inimigo morreu; com <paramref name="killsToMax"/> mortes a mancha chega ao máximo e para.</summary>
        public void AddKill(int killsToMax) => Value = Mathf.Min(1f, Value + 1f / Mathf.Max(1, killsToMax));

        /// <summary>Tecla de teste: pula para o próximo degrau da lista (crescente); depois do último, volta ao primeiro, no lugar seguinte.</summary>
        public void Cycle(float[] steps)
        {
            if (steps == null || steps.Length == 0) return;
            foreach (float step in steps)
                if (step > Value + 0.001f) { Set(step); return; }
            Set(steps[0]);
            SetPlace(Place + 1);
        }

        public void Set(float value) => Value = Mathf.Clamp01(value);

        public void SetPlace(int place) => Place = (place % Places + Places) % Places;
    }
}
