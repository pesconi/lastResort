using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Ajustes do protagonista. Mudanças valem na hora, inclusive em Play.</summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes do jogador", fileName = "AjustesJogador")]
    public sealed class PlayerTuning : ScriptableObject
    {
        [Header("Vida")]
        [Min(1)] public int maxHealth = 100;
        [Tooltip("Invulnerabilidade depois de levar um golpe, para não morrer de dois acertos no mesmo quadro.")]
        [Min(0f)] public float invulnerableAfterHit = 0.5f;
        [Tooltip("Tempo sem controle depois de levar um golpe.")]
        [Min(0f)] public float staggerTime = 0.3f;
        [Tooltip("Piso da vida máxima com as melhorias da tentativa: o custo de um pacto nunca leva a vida máxima abaixo disto (e uma carta que levaria não é oferecida).")]
        [Min(1)] public int upgradeHealthFloor = 50;

        [Header("Movimento")]
        [Min(0f)] public float moveSpeed = 6f;
        [Tooltip("Graus por segundo para virar na direção da mira.")]
        [Min(0f)] public float turnSpeed = 1440f;
        [Tooltip("Desaceleração do empurrão (m/s²).")]
        [Min(0f)] public float knockbackDeceleration = 40f;

        [Header("Esquiva")]
        [Min(0f)] public float dodgeSpeed = 14f;
        [Min(0.01f)] public float dodgeDuration = 0.25f;
        [Tooltip("Parte inicial da esquiva em que nada acerta.")]
        [Min(0f)] public float dodgeInvulnerable = 0.2f;
        [Tooltip("Recarga, contada a partir do fim da esquiva.")]
        [Min(0f)] public float dodgeCooldown = 0.6f;

        [Header("Ataque")]
        [Tooltip("Nome da arma no lugar dela na HUD.")]
        public string weaponName = "Lâmina";
        public MeleeAttackData attack = new MeleeAttackData
        {
            timing = new AttackTiming(0.12f, 0.1f, 0.25f),
            damage = 25,
            reach = 0.9f,
            radius = 1.1f,
            arcDegrees = 120f,
            knockback = 7f,
            lungeDistance = 0.6f,
        };
        [Tooltip("Um aperto um pouco antes da hora ainda conta (s).")]
        [Min(0f)] public float inputBuffer = 0.15f;
        [Tooltip("A esquiva pode cancelar a recuperação do golpe.")]
        public bool dodgeCancelsRecovery = true;
    }
}
