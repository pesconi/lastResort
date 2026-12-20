using LastResort.Data;
using UnityEngine;

namespace LastResort.Hud
{
    /// <summary>A faixa da carta na tela de escolha. Dourado (<see cref="Fusion"/>) é a faixa das fusões (4.3d).</summary>
    public enum CardTier { Common, Rare, Pact, Fusion }

    /// <summary>Cores de uma faixa: borda, brilho, rótulo e fundo da faixa de cima. O rótulo escrito vai sempre junto (a cor nunca é a única pista).</summary>
    public readonly struct ChoiceStyle
    {
        public readonly string name;
        public readonly Color edge, glow, label, header;

        public ChoiceStyle(string name, Color edge, Color glow, Color label, Color header)
        {
            this.name = name; this.edge = edge; this.glow = glow; this.label = label; this.header = header;
        }
    }

    public static class ChoiceStyles
    {
        public static readonly Color GlassFill = new Color(0.035f, 0.055f, 0.1f, 0.92f);
        public static readonly Color Gain = new Color(0.36f, 0.95f, 0.58f);
        public static readonly Color Cost = new Color(1f, 0.42f, 0.38f);
        public static readonly Color Soft = new Color(0.78f, 0.84f, 0.92f);

        public static readonly ChoiceStyle Common = new ChoiceStyle("COMUM",
            new Color(0.4f, 0.55f, 0.7f), new Color(0.4f, 0.55f, 0.7f, 0.35f), new Color(0.62f, 0.74f, 0.86f), new Color(0.1f, 0.15f, 0.22f, 0.95f));
        public static readonly ChoiceStyle Rare = new ChoiceStyle("RARA",
            new Color(0.3f, 0.82f, 1f), new Color(0.3f, 0.82f, 1f, 0.4f), new Color(0.45f, 0.88f, 1f), new Color(0.05f, 0.2f, 0.28f, 0.95f));
        public static readonly ChoiceStyle Pact = new ChoiceStyle("PACTO",
            new Color(1f, 0.32f, 0.3f), new Color(1f, 0.32f, 0.3f, 0.45f), new Color(1f, 0.4f, 0.36f), new Color(0.26f, 0.07f, 0.09f, 0.95f));
        public static readonly ChoiceStyle Fusion = new ChoiceStyle("FUSÃO",
            new Color(1f, 0.8f, 0.3f), new Color(1f, 0.8f, 0.3f, 0.45f), new Color(1f, 0.84f, 0.38f), new Color(0.26f, 0.19f, 0.04f, 0.95f));

        public static ChoiceStyle Of(CardTier tier) =>
            tier == CardTier.Rare ? Rare : tier == CardTier.Pact ? Pact : tier == CardTier.Fusion ? Fusion : Common;

        /// <summary>Fusão dourada, pacto vermelho, rara ciano; comum e fraca azul-acinzentado (a fraca se diz "FRACA" no rótulo).</summary>
        public static CardTier TierOf(UpgradePick pick) =>
            pick.IsFusion ? CardTier.Fusion : pick.IsPact ? CardTier.Pact : pick.quality == UpgradeQuality.Rare ? CardTier.Rare : CardTier.Common;
    }
}
