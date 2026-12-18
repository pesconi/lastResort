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

        /// <summary>Cópia dos ajustes de base com as melhorias aplicadas, na ordem. Multiplicações e somas se acumulam.</summary>
        public static PlayerTuning Apply(PlayerTuning baseTuning, IReadOnlyList<UpgradeData> upgrades)
        {
            var result = Object.Instantiate(baseTuning);
            result.name = baseTuning.name + " (tentativa)";
            if (upgrades == null) return result;
            foreach (var upgrade in upgrades)
            {
                if (upgrade == null) continue;
                foreach (var m in upgrade.modifiers) Modify(result, m);
            }
            Clamp(result);
            return result;
        }

        /// <summary>Cópia dos ajustes de base com uma lista de modificadores aplicada (as melhorias do corpo).</summary>
        public static PlayerTuning ApplyModifiers(PlayerTuning baseTuning, IReadOnlyList<UpgradeModifier> modifiers)
        {
            var result = Object.Instantiate(baseTuning);
            result.name = baseTuning.name + " (corpo)";
            if (modifiers != null)
                foreach (var m in modifiers) Modify(result, m);
            Clamp(result);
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
        static void Clamp(PlayerTuning t)
        {
            t.maxHealth = Mathf.Max(1, t.maxHealth);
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

        /// <summary>
        /// Sorteia até <paramref name="count"/> melhorias diferentes do catálogo que ainda não foram pegas nesta tentativa.
        /// </summary>
        public static List<UpgradeData> Draw(IReadOnlyList<UpgradeData> catalog, IReadOnlyList<UpgradeData> taken,
            int count, System.Random random)
        {
            var pool = new List<UpgradeData>();
            if (catalog != null)
                foreach (var upgrade in catalog)
                    if (upgrade != null && !pool.Contains(upgrade) && !Contains(taken, upgrade)) pool.Add(upgrade);

            var offers = new List<UpgradeData>();
            while (offers.Count < count && pool.Count > 0)
            {
                int pick = random.Next(pool.Count);
                offers.Add(pool[pick]);
                pool.RemoveAt(pick);
            }
            return offers;
        }

        static bool Contains(IReadOnlyList<UpgradeData> list, UpgradeData item)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++) if (list[i] == item) return true;
            return false;
        }
    }
}
