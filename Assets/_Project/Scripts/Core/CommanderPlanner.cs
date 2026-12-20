using System;

namespace LastResort.Core
{
    /// <summary>Golpes e gestos do chefão 3 (o comandante da arca).</summary>
    public enum CommanderMove { None, PhaseChange, Strike, Sweep, Order }

    /// <summary>O que o comandante sabe na hora de escolher o próximo gesto.</summary>
    public struct CommanderSituation
    {
        public int phase;
        public float distance;
        public bool sweepReady;
        public bool orderReady;
        /// <summary>Fase 3: a varredura de volta ainda está por vir.</summary>
        public bool returnSweep;
        /// <summary>Golpes de perto desde a última varredura (a ordem de fogo não zera).</summary>
        public int strikesInARow;
    }

    /// <summary>Distâncias da escolha (valores vêm de <c>CommanderTuning</c>).</summary>
    public struct CommanderRules
    {
        public float strikeRange;
        public float sweepRange;
        public int maxStrikesInARow;
    }

    /// <summary>
    /// Escolha do próximo gesto do comandante, sem Unity: varredura de volta pendente > varredura devida (alguns golpes de
    /// perto sem ela) > ordem de fogo (quando a pausa dela acabou) > golpe de perto ou varredura. Sem a varredura devida à
    /// frente da ordem, contra um jogador colado ela nunca sairia.
    /// </summary>
    public static class CommanderPlanner
    {
        public static CommanderMove Choose(in CommanderRules rules, in CommanderSituation s)
        {
            if (s.returnSweep) return CommanderMove.Sweep;
            bool close = s.distance <= rules.strikeRange;
            bool sweepFits = s.sweepReady && s.distance <= rules.sweepRange;
            if (close && sweepFits && s.strikesInARow >= rules.maxStrikesInARow) return CommanderMove.Sweep;
            if (s.orderReady) return CommanderMove.Order;
            if (close) return CommanderMove.Strike;
            return sweepFits ? CommanderMove.Sweep : CommanderMove.None;
        }
    }

    /// <summary>
    /// A varredura: um facho que gira de uma ponta do leque à outra. Ângulos em graus, relativos à frente de quem varre.
    /// </summary>
    public static class SweepMath
    {
        /// <summary>Ângulo do facho no instante <paramref name="progress"/> (0 a 1); <paramref name="direction"/> +1 ou -1.</summary>
        public static float AngleAt(float progress, float arc, int direction) =>
            (Math.Clamp(progress, 0f, 1f) - 0.5f) * arc * (direction < 0 ? -1f : 1f);

        /// <summary>O facho passou pelo alvo entre os dois ângulos (alvo com meia largura angular).</summary>
        public static bool Crosses(float previous, float current, float target, float halfWidth) =>
            target >= Math.Min(previous, current) - halfWidth && target <= Math.Max(previous, current) + halfWidth;

        /// <summary>Meia largura angular de um corpo de raio dado, visto a uma distância.</summary>
        public static float HalfWidth(float radius, float distance) =>
            distance <= radius ? 90f : (float)(Math.Asin(radius / distance) * 180.0 / Math.PI);
    }

    /// <summary>A ordem de fogo: as marcas caem uma a uma e cada uma explode depois de um atraso fixo.</summary>
    public static class StrikeSchedule
    {
        /// <summary>Quantas marcas já deviam ter caído depois de <paramref name="elapsed"/> s (a primeira cai no instante 0).</summary>
        public static int Due(float elapsed, float interval, int count) =>
            elapsed < 0f ? 0 : interval <= 0f ? count : Math.Min(count, 1 + (int)(elapsed / interval + 0.0001f));

        /// <summary>Instante em que a última marca explode.</summary>
        public static float LastImpact(int count, float interval, float delay) => Math.Max(0, count - 1) * interval + delay;
    }

    /// <summary>
    /// O andar manco: um passo longo na perna boa e um passo curto e afundado na perna ruim. <c>u</c> é o ciclo, de 0 a 1.
    /// </summary>
    public static class LimpCurve
    {
        /// <summary>Fração do ciclo apoiada na perna boa.</summary>
        public const float GoodShare = 0.64f;
        const float GoodSpeed = 1.28f;
        const float BadSpeed = 0.5f;

        static float Wrap(float u) => u - (float)Math.Floor(u);

        public static bool OnBadLeg(float u) => Wrap(u) >= GoodShare;

        /// <summary>Multiplicador da velocidade neste ponto do ciclo (média perto de 1).</summary>
        public static float Speed(float u) => OnBadLeg(u) ? BadSpeed : GoodSpeed;

        /// <summary>Quanto o corpo afunda (0 a 1): quase nada na perna boa, fundo na ruim.</summary>
        public static float Dip(float u)
        {
            float w = Wrap(u);
            return w < GoodShare
                ? 0.2f * (float)Math.Sin(Math.PI * w / GoodShare)
                : (float)Math.Sin(Math.PI * (w - GoodShare) / (1f - GoodShare));
        }
    }
}
