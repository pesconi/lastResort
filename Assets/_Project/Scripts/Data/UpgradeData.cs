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

    /// <summary>O que um nível acima do primeiro soma por cima dos níveis anteriores (fatia 4.3c).</summary>
    [Serializable]
    public struct UpgradeLevelStep
    {
        public UpgradeModifier[] modifiers;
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
        [Tooltip("Nível 1: o que a melhoria muda ao ser pega pela primeira vez.")]
        public UpgradeModifier[] modifiers = new UpgradeModifier[0];
        [Tooltip("Níveis 2 e 3 (nesta ordem): cada um soma o seu degrau por cima do que já se tem. Vazio = só existe o nível 1.")]
        public UpgradeLevelStep[] extraLevels = new UpgradeLevelStep[0];
        [Tooltip("Pacto: ganho grande com custo claro. Aparece só uma vez por tentativa, sem nível nem qualidade.")]
        public bool isPact;
        [Header("Etiquetas e fusão (4.3d)")]
        [Tooltip("De que parte do jogador a melhoria cuida. Duas melhorias certas liberam uma fusão.")]
        public UpgradeTag[] tags = new UpgradeTag[0];
        [Tooltip("Fusão: efeito novo (não só número), dourada, sem nível nem qualidade, uma vez por tentativa. Os números dela ficam em Dados/AjustesFusoes.")]
        public bool isFusion;
        [Tooltip("Fusão: as duas melhorias (em qualquer nível) que a liberam.")]
        public UpgradeData[] requires = new UpgradeData[0];
        public FusionEffect fusionEffect;
        [Tooltip("Fusão: o asset com os números (Dados/AjustesFusoes).")]
        public FusionTuning fusionTuning;

        /// <summary>Até que nível dá para subir (pacto, fusão e melhoria sem tabela: 1).</summary>
        public int MaxLevel(int rulesMax) =>
            isPact || isFusion || extraLevels == null ? 1 : Math.Max(1, Math.Min(rulesMax, 1 + extraLevels.Length));

        /// <summary>O degrau do nível pedido (1 = <see cref="modifiers"/>; sem tabela para o nível, o do 1).</summary>
        public UpgradeModifier[] StepModifiers(int level)
        {
            if (level >= 2 && extraLevels != null && level - 2 < extraLevels.Length && extraLevels[level - 2].modifiers != null)
                return extraLevels[level - 2].modifiers;
            return modifiers ?? new UpgradeModifier[0];
        }
    }
}
