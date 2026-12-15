using System;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Número do jogador que uma melhoria pode mudar.</summary>
    public enum UpgradeStat
    {
        Damage,
        MoveSpeed,
        MaxHealth,
        AttackWindup,
        AttackActive,
        AttackRecovery,
        Reach,
        Radius,
        ArcDegrees,
        Knockback,
        Lunge,
        DodgeSpeed,
        DodgeDuration,
        DodgeInvulnerable,
        DodgeCooldown,
        InvulnerableAfterHit,
        StaggerTime,
    }

    /// <summary>Multiplica (1.2 = +20%) ou soma (+25) ao valor de base.</summary>
    public enum UpgradeOperation { Multiply, Add }

    [Serializable]
    public struct UpgradeModifier
    {
        public UpgradeStat stat;
        public UpgradeOperation operation;
        public float value;

        public UpgradeModifier(UpgradeStat stat, UpgradeOperation operation, float value)
        {
            this.stat = stat;
            this.operation = operation;
            this.value = value;
        }
    }

    /// <summary>
    /// Melhoria da tentativa: nome, texto da tela de escolha e o que muda nos números do jogador.
    /// Vale até o fim da tentativa e zera na reimpressão (<see cref="UpgradeMath"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Melhoria", fileName = "Melhoria")]
    public sealed class UpgradeData : ScriptableObject
    {
        public string displayName = "Melhoria";
        [TextArea] public string description = "";
        public UpgradeModifier[] modifiers = new UpgradeModifier[0];
    }
}
