using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Conta pura das melhorias: aplica uma lista sobre os ajustes de base do jogador (sem tocar no asset) e sorteia
    /// as opções da tela de escolha. Sem estado; testável em EditMode.
    /// </summary>
    public static class UpgradeMath
    {
        const float MinTime = 0.02f;

        /// <summary>
        /// Cópia dos ajustes de base com as melhorias aplicadas, na ordem. Multiplicações e somas se acumulam. Numa
        /// <see cref="UpgradeSelection"/> vale o nível e a qualidade de cada carta; numa lista comum, cada entrada é uma carta
        /// de nível 1 e qualidade comum.
        /// </summary>
        public static PlayerTuning Apply(PlayerTuning baseTuning, IReadOnlyList<UpgradeData> upgrades)
        {
            if (upgrades is UpgradeSelection selection) return ApplyPicks(baseTuning, selection.Picks);
            var picks = new List<UpgradePick>();
            if (upgrades != null)
                foreach (var u in upgrades) if (u != null) picks.Add(new UpgradePick(u, 1));
            return ApplyPicks(baseTuning, picks);
        }

        /// <summary>
        /// Cópia dos ajustes de base com as cartas aplicadas, na ordem: cada carta soma o degrau do seu nível, com o efeito
        /// multiplicado pela qualidade. <paramref name="clamp"/> falso devolve os números crus (para testar o piso de vida).
        /// </summary>
        public static PlayerTuning ApplyPicks(PlayerTuning baseTuning, IReadOnlyList<UpgradePick> picks, bool clamp = true)
        {
            var result = Object.Instantiate(baseTuning);
            result.name = baseTuning.name + " (tentativa)";
            if (picks != null)
                foreach (var pick in picks)
                {
                    if (pick.data == null) continue;
                    foreach (var m in pick.data.StepModifiers(pick.level)) Modify(result, Scaled(m, pick.strength));
                }
            if (clamp) Clamp(result, Mathf.Min(baseTuning.upgradeHealthFloor, baseTuning.maxHealth));
            return result;
        }

        /// <summary>O modificador com o efeito multiplicado pela qualidade (1 = como está; 1,5 = rara; 0,7 = fraca).</summary>
        public static UpgradeModifier Scaled(UpgradeModifier m, float strength)
        {
            if (Mathf.Approximately(strength, 1f)) return m;
            float value = m.operation == UpgradeOperation.Multiply ? 1f + (m.value - 1f) * strength : m.value * strength;
            return new UpgradeModifier(m.stat, m.operation, value);
        }

        /// <summary>
        /// A carta de pacto cabe: com ela a vida máxima da tentativa continua no piso ou acima. Uma carta que levaria abaixo
        /// não é oferecida (o piso também limita a conta, mas oferecer o que o piso desfaria seria enganar).
        /// </summary>
        public static bool PactFits(PlayerTuning baseTuning, IReadOnlyList<UpgradePick> taken, UpgradePick pact)
        {
            var all = new List<UpgradePick>();
            if (taken != null) all.AddRange(taken);
            all.Add(pact);
            var raw = ApplyPicks(baseTuning, all, false);
            int floor = Mathf.Min(baseTuning.upgradeHealthFloor, baseTuning.maxHealth);
            bool fits = raw.maxHealth >= floor;
            Object.DestroyImmediate(raw);
            return fits;
        }

        /// <summary>
        /// Base de partida do jogador: o asset com o corpo aplicado e, no atalho de teste, a vida máxima de teste no lugar da
        /// do asset (o ganho do corpo soma por cima). Nulo quando não há corpo nem vida de teste (vale o asset). Única fonte
        /// do máximo de vida que as melhorias da tentativa e a HUD enxergam.
        /// </summary>
        public static PlayerTuning ApplyBodyWithHealth(PlayerTuning asset, IReadOnlyList<UpgradeModifier> body, int healthOverride)
        {
            bool hasBody = body != null && body.Count > 0;
            if (!hasBody && healthOverride <= 0) return null;
            var result = ApplyModifiers(asset, body);
            if (healthOverride > 0) result.maxHealth = Mathf.Max(1, healthOverride + (result.maxHealth - asset.maxHealth));
            return result;
        }

        /// <summary>Cópia dos ajustes de base com uma lista de modificadores aplicada (as melhorias do corpo).</summary>
        public static PlayerTuning ApplyModifiers(PlayerTuning baseTuning, IReadOnlyList<UpgradeModifier> modifiers)
        {
            var result = Object.Instantiate(baseTuning);
            result.name = baseTuning.name + " (corpo)";
            if (modifiers != null)
                foreach (var m in modifiers) Modify(result, m);
            Clamp(result, 1);
            return result;
        }

        static float Op(float value, in UpgradeModifier m) =>
            m.operation == UpgradeOperation.Multiply ? value * m.value : value + m.value;

        static void Modify(PlayerTuning t, in UpgradeModifier m)
        {
            switch (m.stat)
            {
                case UpgradeStat.Damage: t.attack.damage = Mathf.RoundToInt(Op(t.attack.damage, m)); break;
                case UpgradeStat.MoveSpeed: t.moveSpeed = Op(t.moveSpeed, m); break;
                case UpgradeStat.MaxHealth: t.maxHealth = Mathf.RoundToInt(Op(t.maxHealth, m)); break;
                case UpgradeStat.AttackWindup: t.attack.timing.windup = Op(t.attack.timing.windup, m); break;
                case UpgradeStat.AttackActive: t.attack.timing.active = Op(t.attack.timing.active, m); break;
                case UpgradeStat.AttackRecovery: t.attack.timing.recovery = Op(t.attack.timing.recovery, m); break;
                case UpgradeStat.Reach: t.attack.reach = Op(t.attack.reach, m); break;
                case UpgradeStat.Radius: t.attack.radius = Op(t.attack.radius, m); break;
                case UpgradeStat.ArcDegrees: t.attack.arcDegrees = Op(t.attack.arcDegrees, m); break;
                case UpgradeStat.Knockback: t.attack.knockback = Op(t.attack.knockback, m); break;
                case UpgradeStat.Lunge: t.attack.lungeDistance = Op(t.attack.lungeDistance, m); break;
                case UpgradeStat.DodgeSpeed: t.dodgeSpeed = Op(t.dodgeSpeed, m); break;
                case UpgradeStat.DodgeDuration: t.dodgeDuration = Op(t.dodgeDuration, m); break;
                case UpgradeStat.DodgeInvulnerable: t.dodgeInvulnerable = Op(t.dodgeInvulnerable, m); break;
                case UpgradeStat.DodgeCooldown: t.dodgeCooldown = Op(t.dodgeCooldown, m); break;
                case UpgradeStat.InvulnerableAfterHit: t.invulnerableAfterHit = Op(t.invulnerableAfterHit, m); break;
                case UpgradeStat.StaggerTime: t.staggerTime = Op(t.staggerTime, m); break;
            }
        }

        /// <summary>Mantém os números dentro do que o combate aceita, mesmo com muitas melhorias somadas.</summary>
        static void Clamp(PlayerTuning t, int healthFloor)
        {
            t.maxHealth = Mathf.Max(Mathf.Max(1, healthFloor), t.maxHealth);
            t.attack.damage = Mathf.Max(1, t.attack.damage);
            t.moveSpeed = Mathf.Max(0.5f, t.moveSpeed);
            t.attack.timing.windup = Mathf.Max(MinTime, t.attack.timing.windup);
            t.attack.timing.active = Mathf.Max(MinTime, t.attack.timing.active);
            t.attack.timing.recovery = Mathf.Max(MinTime, t.attack.timing.recovery);
            t.attack.reach = Mathf.Max(0f, t.attack.reach);
            t.attack.radius = Mathf.Max(0.05f, t.attack.radius);
            t.attack.arcDegrees = Mathf.Clamp(t.attack.arcDegrees, 10f, 360f);
            t.attack.knockback = Mathf.Max(0f, t.attack.knockback);
            t.attack.lungeDistance = Mathf.Max(0f, t.attack.lungeDistance);
            t.dodgeSpeed = Mathf.Max(0.5f, t.dodgeSpeed);
            t.dodgeDuration = Mathf.Max(MinTime, t.dodgeDuration);
            t.dodgeInvulnerable = Mathf.Clamp(t.dodgeInvulnerable, 0f, t.dodgeDuration);
            t.dodgeCooldown = Mathf.Max(0.05f, t.dodgeCooldown);
            t.invulnerableAfterHit = Mathf.Max(0f, t.invulnerableAfterHit);
            t.staggerTime = Mathf.Max(0f, t.staggerTime);
        }
    }
}
