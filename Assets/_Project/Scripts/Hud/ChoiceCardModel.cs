using System.Collections.Generic;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Hud
{
    /// <summary>Um número da carta: nome, antes e depois (texto e valor cru), se melhora e as barrinhas antes/depois.</summary>
    public sealed class ChoiceRow
    {
        public UpgradeLine line;
        /// <summary>"GANHO" ou "CUSTO" no pacto; vazio nas cartas comuns e raras (abre o grupo só na primeira linha dele).</summary>
        public string section = "";
        /// <summary>Fração da barra (0 a 1) do valor de antes e do de depois, na mesma escala.</summary>
        public float beforeFill, afterFill;

        public bool Better => line.better;

        /// <summary>Um número com as barrinhas antes/depois na mesma escala (o maior dos dois valores, com folga).</summary>
        public static ChoiceRow From(UpgradeLine line)
        {
            float max = Mathf.Max(Mathf.Abs(line.beforeValue), Mathf.Abs(line.afterValue)) * 1.2f;
            return new ChoiceRow
            {
                line = line,
                beforeFill = max <= 0f ? 0f : Mathf.Abs(line.beforeValue) / max,
                afterFill = max <= 0f ? 0f : Mathf.Abs(line.afterValue) / max,
            };
        }

        /// <summary>O texto do número durante o giro (progresso 0 = valor antigo, 1 = valor novo).</summary>
        public string Shown(float progress) =>
            progress >= 1f ? line.after : UpgradeInfo.Format(line.stat, ChoiceMotion.SpinValue(line.beforeValue, line.afterValue, progress));
    }

    /// <summary>
    /// Tudo o que uma carta da tela de escolha escreve, já pronto e testável (a tela só desenha): faixa e rótulo, nível,
    /// nome, descrição, números com barras, prévia do próximo nível. Vem dos dados do jogo; nada aqui muda regra nem número.
    /// </summary>
    public sealed class ChoiceCardModel
    {
        public UpgradePick pick;
        public CardTier tier;
        /// <summary>Rótulo escrito da faixa ("COMUM", "RARA  +50%", "FRACA  −30%", "PACTO").</summary>
        public string tierLabel;
        /// <summary>Quadradinhos de nível: 3, ou 0 no pacto (que mostra <see cref="NoLevelText"/>).</summary>
        public int squares;
        /// <summary>Nível ganho ao escolher (1 a 3); 0 no pacto.</summary>
        public int gainedLevel;
        public string noLevelText = "";
        public string name, levelLine, description, preview = "";
        /// <summary>Fusão: "Liberada por: A + B" e as etiquetas, para a carta dourada (vazio nas outras).</summary>
        public string fusionNote = "";
        public readonly List<ChoiceRow> rows = new List<ChoiceRow>();

        public bool IsPact => tier == CardTier.Pact;
        public bool IsFusion => tier == CardTier.Fusion;
        public ChoiceStyle Style => ChoiceStyles.Of(tier);

        /// <summary>Estado de cada quadradinho: já tinha (cheio), o que se ganha ao escolher (contorno branco) ou vazio.</summary>
        public enum Square { Owned, Gained, Empty }

        public Square SquareAt(int index) =>
            index < gainedLevel - 1 ? Square.Owned : index == gainedLevel - 1 ? Square.Gained : Square.Empty;

        public static ChoiceCardModel Build(PlayerTuning baseTuning, IReadOnlyList<UpgradePick> taken, UpgradePick pick, UpgradeRules rules)
        {
            var model = new ChoiceCardModel
            {
                pick = pick,
                tier = ChoiceStyles.TierOf(pick),
                tierLabel = UpgradeInfo.QualityHeader(pick, rules),
                squares = pick.IsPact || pick.IsFusion ? 0 : 3,
                gainedLevel = pick.IsPact || pick.IsFusion ? 0 : Mathf.Clamp(pick.level, 1, 3),
                noLevelText = pick.IsPact || pick.IsFusion ? "SEM NÍVEL" : "",
                name = pick.data.displayName,
                levelLine = UpgradeInfo.LevelArrow(pick),
                description = pick.data.description,
            };
            if (pick.IsFusion)
            {
                model.description = FusionInfo.Effect(pick.data.fusionEffect, pick.data.fusionTuning);
                string tags = FusionInfo.TagLine(pick.data);
                model.fusionNote = "Liberada por\n" + FusionInfo.Requirement(pick.data) + (tags.Length > 0 ? "\n" + tags : "");
                return model;
            }
            var lines = UpgradeInfo.Describe(baseTuning, taken, pick);
            foreach (var line in lines) model.rows.Add(ChoiceRow.From(line));
            if (pick.IsPact)
            {
                // Ganhos antes, custos depois; cada grupo abre com o seu rótulo.
                model.rows.Sort((a, b) => b.Better.CompareTo(a.Better));
                bool gain = false, cost = false;
                foreach (var row in model.rows)
                {
                    if (row.Better && !gain) { row.section = "GANHO"; gain = true; }
                    else if (!row.Better && !cost) { row.section = "CUSTO"; cost = true; }
                }
            }
            else if (pick.level < pick.data.MaxLevel(rules.maxLevel))
            {
                // Prévia discreta do degrau seguinte (na mesma qualidade comum), depois desta carta.
                var after = new List<UpgradePick>();
                if (taken != null) after.AddRange(taken);
                after.Add(pick);
                var next = UpgradeInfo.Describe(baseTuning, after, new UpgradePick(pick.data, pick.level + 1));
                if (next.Count > 0) model.preview = "Nível " + UpgradeInfo.Roman(pick.level + 1) + ": " + next[0].after;
            }
            return model;
        }
    }

    /// <summary>A linha de ajuda de baixo: pedaços de texto e as teclas desenhadas (as de verdade, em caixinha).</summary>
    public static class ChoiceHint
    {
        public readonly struct Piece
        {
            public readonly string text;
            public readonly bool key;
            public Piece(string text, bool key) { this.text = text; this.key = key; }
        }

        public static string Eyebrow() => "SALA LIMPA";

        public static string Title(bool dilemma) => dilemma ? "Dilema: toda carta tem um custo" : "Escolha uma melhoria";

        public static List<Piece> Pieces(int cardCount, bool dilemma)
        {
            var pieces = new List<Piece>();
            if (dilemma) pieces.Add(new Piece("Não dá para pular.", false));
            for (int i = 1; i <= cardCount && i <= 3; i++) pieces.Add(new Piece(i.ToString(), true));
            pieces.Add(new Piece("ou", false));
            pieces.Add(new Piece("←", true));
            pieces.Add(new Piece("→", true));
            pieces.Add(new Piece("e", false));
            pieces.Add(new Piece("ENTER", true));
            pieces.Add(new Piece("confirma", false));
            pieces.Add(new Piece("· controle: direcional e A / X · vale até o fim da tentativa", false));
            return pieces;
        }

        /// <summary>O mesmo texto em linha só (testes e leitura simples).</summary>
        public static string Plain(int cardCount, bool dilemma)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var p in Pieces(cardCount, dilemma)) sb.Append(sb.Length > 0 ? " " : "").Append(p.text);
            return sb.ToString();
        }
    }
}
