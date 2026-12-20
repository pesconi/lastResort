using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Grupo de uma melhoria: decide a cor do efeito (golpe, esquiva ou corpo).</summary>
    public enum UpgradeCategory { Attack, Dodge, Body }

    /// <summary>Uma linha da tela de escolha: o número antes e depois de pegar a melhoria.</summary>
    public readonly struct UpgradeLine
    {
        public readonly UpgradeStat stat;
        public readonly string label, before, after;
        public readonly bool better;
        /// <summary>Os mesmos números, crus (a tela desenha a barrinha e faz o número girar com eles).</summary>
        public readonly float beforeValue, afterValue;

        public UpgradeLine(UpgradeStat stat, string label, string before, string after, bool better, float beforeValue = 0f, float afterValue = 0f)
        {
            this.stat = stat; this.label = label; this.before = before; this.after = after; this.better = better;
            this.beforeValue = beforeValue; this.afterValue = afterValue;
        }

        public override string ToString() => label + ": " + before + " → " + after;
    }

    /// <summary>
    /// Texto e cor das melhorias: o "antes e depois" lê os números reais do jogador (base + o que já foi acumulado na tentativa),
    /// então sai certo mesmo com várias melhorias somadas. Não muda nenhum valor de combate.
    /// </summary>
    public static class UpgradeInfo
    {
        // Cores dos efeitos: longe do laranja dos projéteis e do vermelho/laranja dos avisos dos inimigos.
        public static readonly Color AttackColor = new Color(0.72f, 0.45f, 1f);
        public static readonly Color DodgeColor = new Color(0.2f, 0.9f, 1f);
        public static readonly Color BodyColor = new Color(0.4f, 1f, 0.55f);

        public static UpgradeCategory CategoryOf(UpgradeStat stat)
        {
            switch (stat)
            {
                case UpgradeStat.DodgeSpeed:
                case UpgradeStat.DodgeDuration:
                case UpgradeStat.DodgeInvulnerable:
                case UpgradeStat.DodgeCooldown:
                    return UpgradeCategory.Dodge;
                case UpgradeStat.MoveSpeed:
                case UpgradeStat.MaxHealth:
                case UpgradeStat.InvulnerableAfterHit:
                case UpgradeStat.StaggerTime:
                    return UpgradeCategory.Body;
                default: return UpgradeCategory.Attack;
            }
        }

        public static Color ColorOf(UpgradeCategory category) =>
            category == UpgradeCategory.Attack ? AttackColor : category == UpgradeCategory.Dodge ? DodgeColor : BodyColor;

        /// <summary>Categoria principal da melhoria: a do primeiro número que ela muda.</summary>
        public static UpgradeCategory CategoryOf(UpgradeData upgrade) =>
            upgrade != null && upgrade.modifiers != null && upgrade.modifiers.Length > 0
                ? CategoryOf(upgrade.modifiers[0].stat) : UpgradeCategory.Attack;

        /// <summary>Número do jogador que esta melhoria muda (valor já com as melhorias aplicadas).</summary>
        public static float Value(PlayerTuning t, UpgradeStat stat)
        {
            switch (stat)
            {
                case UpgradeStat.Damage: return t.attack.damage;
                case UpgradeStat.MoveSpeed: return t.moveSpeed;
                case UpgradeStat.MaxHealth: return t.maxHealth;
                case UpgradeStat.AttackWindup: return t.attack.timing.windup;
                case UpgradeStat.AttackActive: return t.attack.timing.active;
                case UpgradeStat.AttackRecovery: return t.attack.timing.recovery;
                case UpgradeStat.Reach: return t.attack.reach;
                case UpgradeStat.Radius: return t.attack.radius;
                case UpgradeStat.ArcDegrees: return t.attack.arcDegrees;
                case UpgradeStat.Knockback: return t.attack.knockback;
                case UpgradeStat.Lunge: return t.attack.lungeDistance;
                case UpgradeStat.DodgeSpeed: return t.dodgeSpeed;
                case UpgradeStat.DodgeDuration: return t.dodgeDuration;
                case UpgradeStat.DodgeInvulnerable: return t.dodgeInvulnerable;
                case UpgradeStat.DodgeCooldown: return t.dodgeCooldown;
                case UpgradeStat.InvulnerableAfterHit: return t.invulnerableAfterHit;
                case UpgradeStat.StaggerTime: return t.staggerTime;
            }
            return 0f;
        }

        public static string Label(UpgradeStat stat)
        {
            switch (stat)
            {
                case UpgradeStat.Damage: return "Dano do golpe";
                case UpgradeStat.MoveSpeed: return "Velocidade";
                case UpgradeStat.MaxHealth: return "Vida máxima";
                case UpgradeStat.AttackWindup: return "Preparo do golpe";
                case UpgradeStat.AttackActive: return "Golpe ativo";
                case UpgradeStat.AttackRecovery: return "Recuperação";
                case UpgradeStat.Reach: return "Alcance";
                case UpgradeStat.Radius: return "Área do golpe";
                case UpgradeStat.ArcDegrees: return "Arco";
                case UpgradeStat.Knockback: return "Empurrão";
                case UpgradeStat.Lunge: return "Avanço";
                case UpgradeStat.DodgeSpeed: return "Veloc. da esquiva";
                case UpgradeStat.DodgeDuration: return "Duração da esquiva";
                case UpgradeStat.DodgeInvulnerable: return "Intocável na esquiva";
                case UpgradeStat.DodgeCooldown: return "Recarga da esquiva";
                case UpgradeStat.InvulnerableAfterHit: return "Intocável após dano";
                case UpgradeStat.StaggerTime: return "Atordoamento";
            }
            return stat.ToString();
        }

        /// <summary>Número com a unidade do que ele mede (vírgula decimal, como o resto do texto do jogo).</summary>
        public static string Format(UpgradeStat stat, float value)
        {
            var pt = CultureInfo.GetCultureInfo("pt-BR");
            switch (stat)
            {
                case UpgradeStat.Damage:
                case UpgradeStat.MaxHealth:
                    return Mathf.RoundToInt(value).ToString(pt);
                case UpgradeStat.MoveSpeed:
                case UpgradeStat.DodgeSpeed:
                    return value.ToString("0.0#", pt) + " m/s";
                case UpgradeStat.Reach:
                case UpgradeStat.Radius:
                case UpgradeStat.Lunge:
                    return value.ToString("0.0#", pt) + " m";
                case UpgradeStat.ArcDegrees: return value.ToString("0", pt) + "°";
                case UpgradeStat.Knockback: return value.ToString("0.0#", pt);
                default: return value.ToString("0.00", pt) + " s";
            }
        }

        /// <summary>Nível em algarismo romano (I, II, III), como a carta e a HUD mostram.</summary>
        public static string Roman(int level) => level <= 1 ? "I" : level == 2 ? "II" : level == 3 ? "III" : level.ToString();

        /// <summary>Rótulo da qualidade; texto, para não depender só da cor.</summary>
        public static string QualityLabel(UpgradeQuality quality) =>
            quality == UpgradeQuality.Rare ? "RARA" : quality == UpgradeQuality.Weak ? "FRACA" : "COMUM";

        /// <summary>Cabeçalho da carta: "PACTO", ou a qualidade com o que ela faz ao efeito ("RARA +50%").</summary>
        public static string QualityHeader(UpgradePick pick, UpgradeRules rules)
        {
            if (pick.IsFusion) return "FUSÃO";
            if (pick.IsPact) return "PACTO";
            float pct = (pick.strength - 1f) * 100f;
            string delta = Mathf.Abs(pct) < 0.5f ? "" : "  " + (pct > 0 ? "+" : "−") + Mathf.RoundToInt(Mathf.Abs(pct)) + "%";
            return QualityLabel(pick.quality) + delta;
        }

        /// <summary>Linha de nível da tela refinada (4.3e): "Nível I" na primeira vez, "Nível I → II" depois; pacto: "Vale até o fim da tentativa".</summary>
        public static string LevelArrow(UpgradePick pick) =>
            pick.IsPact || pick.IsFusion ? "Vale até o fim da tentativa"
            : pick.level <= 1 ? "Nível I" : "Nível " + Roman(pick.level - 1) + " → " + Roman(pick.level);

        /// <summary>Linha de nível da carta: "Nível I" na primeira vez, "Nível II (sobe de I)" depois.</summary>
        public static string LevelLine(UpgradePick pick) =>
            pick.IsPact ? "Pacto: vale até o fim da tentativa"
            : pick.level <= 1 ? "Nível I" : "Nível " + Roman(pick.level) + " (sobe de " + Roman(pick.level - 1) + ")";

        /// <summary>As linhas "antes → depois" de uma melhoria candidata no nível 1 e qualidade comum (forma curta).</summary>
        public static List<UpgradeLine> Describe(PlayerTuning baseTuning, IReadOnlyList<UpgradeData> taken, UpgradeData candidate)
        {
            var picks = new List<UpgradePick>();
            if (taken is UpgradeSelection selection) picks.AddRange(selection.Picks);
            else if (taken != null) foreach (var u in taken) if (u != null) picks.Add(new UpgradePick(u, 1));
            return Describe(baseTuning, picks, new UpgradePick(candidate, 1));
        }

        /// <summary>
        /// As linhas "antes → depois" de uma carta candidata: o antes é o jogador com o que já foi pego na tentativa
        /// (<paramref name="taken"/>); o depois é o mesmo com a carta na ponta, no nível e na qualidade dela. Uma linha por
        /// número que ela muda.
        /// </summary>
        public static List<UpgradeLine> Describe(PlayerTuning baseTuning, IReadOnlyList<UpgradePick> taken, UpgradePick candidate)
        {
            var lines = new List<UpgradeLine>();
            if (baseTuning == null || candidate.data == null) return lines;

            var list = new List<UpgradePick>();
            if (taken != null) list.AddRange(taken);
            var before = UpgradeMath.ApplyPicks(baseTuning, list);
            list.Add(candidate);
            var after = UpgradeMath.ApplyPicks(baseTuning, list);
            try
            {
                var seen = new HashSet<UpgradeStat>();
                foreach (var m in candidate.data.StepModifiers(candidate.level))
                {
                    if (!seen.Add(m.stat)) continue;
                    float b = Value(before, m.stat), a = Value(after, m.stat);
                    lines.Add(new UpgradeLine(m.stat, Label(m.stat), Format(m.stat, b), Format(m.stat, a), IsBetter(m.stat, b, a), b, a));
                }
            }
            finally
            {
                Object.DestroyImmediate(before);
                Object.DestroyImmediate(after);
            }
            return lines;
        }

        // Menor é melhor nos tempos de preparo, recuperação, recarga e atordoamento.
        public static bool IsBetter(UpgradeStat stat, float before, float after)
        {
            bool lowerIsBetter = stat == UpgradeStat.AttackWindup || stat == UpgradeStat.AttackRecovery
                                 || stat == UpgradeStat.DodgeCooldown || stat == UpgradeStat.StaggerTime;
            return lowerIsBetter ? after < before : after > before;
        }
    }
}
