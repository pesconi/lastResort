using UnityEngine;

namespace LastResort.Hud
{
    /// <summary>
    /// O tempo da tela de escolha (tudo em tempo real, nunca em <c>Time.deltaTime</c>: a tela roda com o jogo parado):
    /// as cartas entram uma depois da outra e o número gira do valor antigo para o novo. Funções puras; terminam e podem ser puladas.
    /// </summary>
    public static class ChoiceMotion
    {
        public const float EntryStagger = 0.14f, EntryDuration = 0.3f, SpinDuration = 0.55f, SpinDelay = 0.12f;

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>De 0 (ainda fora) a 1 (no lugar) para a carta <paramref name="index"/>, <paramref name="seconds"/> depois de abrir.</summary>
        public static float Entry(float seconds, int index) => Smooth((seconds - index * EntryStagger) / EntryDuration);

        /// <summary>Quando a carta entrou por inteiro.</summary>
        public static float EntryEnd(int index) => index * EntryStagger + EntryDuration;

        /// <summary>Progresso do giro do número da carta aberta (começa depois que ela entra).</summary>
        public static float Spin(float seconds, int index) => Smooth((seconds - EntryEnd(index) - SpinDelay) / SpinDuration);

        /// <summary>Progresso do giro depois de selecionar a carta (conta a partir do instante da seleção).</summary>
        public static float SpinFrom(float secondsSinceSelected) => Smooth(secondsSinceSelected / SpinDuration);

        /// <summary>Quando a última carta termina de entrar e o último número de girar.</summary>
        public static float TotalDuration(int count) => EntryEnd(Mathf.Max(0, count - 1)) + SpinDelay + SpinDuration;

        public static bool Finished(float seconds, int count) => seconds >= TotalDuration(count);

        /// <summary>O número durante o giro: do valor antigo ao novo (no fim, exatamente o novo).</summary>
        public static float SpinValue(float before, float after, float progress) =>
            progress >= 1f ? after : Mathf.Lerp(before, after, Mathf.Clamp01(progress));

        /// <summary>Entrada da lista da tela de compra: linhas em sequência rápida.</summary>
        public static float ListEntry(float seconds, int index) => Smooth((seconds - index * 0.045f) / 0.25f);

        public static float ListEntryEnd(int count, float start) => start + Mathf.Max(0, count - 1) * 0.045f + 0.25f;

        /// <summary>Sobe a carta selecionada de forma suave (em unidades de desenho; 0 = parada).</summary>
        public static float Lift(float current, bool selected, float unscaledDelta) =>
            Mathf.MoveTowards(current, selected ? 1f : 0f, unscaledDelta * 7f);
    }
}
