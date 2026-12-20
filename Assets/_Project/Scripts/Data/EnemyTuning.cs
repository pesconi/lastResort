using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Ajustes de um inimigo. O mesmo tipo serve para todos; cada comportamento usa só as seções que lhe dizem respeito.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes de inimigo", fileName = "AjustesInimigo")]
    public sealed class EnemyTuning : ScriptableObject
    {
        [Header("Vida")]
        [Min(1)] public int maxHealth = 75;
        [Tooltip("Tempo atordoado ao levar golpe fora do próprio ataque.")]
        [Min(0f)] public float staggerTime = 0.35f;
        [Tooltip("Multiplica o empurrão recebido (0 = não se move).")]
        [Min(0f)] public float knockbackTaken = 1f;
        [Min(0f)] public float knockbackDeceleration = 30f;
        [Tooltip("Durante o início e o impacto do próprio golpe o inimigo não é interrompido.")]
        public bool armoredWhileAttacking = true;

        [Header("Movimento")]
        [Min(0f)] public float moveSpeed = 4.2f;
        [Min(0f)] public float acceleration = 30f;
        [Min(0f)] public float turnSpeed = 540f;
        [Tooltip("Intervalo entre recálculos de caminho (s).")]
        [Min(0.02f)] public float repathInterval = 0.2f;

        [Header("Decisão de atacar")]
        [Tooltip("Distância até o alvo para começar o golpe (corpo a corpo) ou alcance máximo de tiro.")]
        [Min(0f)] public float attackRange = 2.2f;
        [Tooltip("Pausa mínima entre o fim de um golpe e o início do próximo.")]
        [Min(0f)] public float attackCooldown = 0.6f;
        [Tooltip("Durante esta parte do início o inimigo ainda gira para o alvo; depois trava a direção.")]
        [Range(0f, 1f)] public float trackFraction = 0.6f;
        [Tooltip("Espera antes do primeiro golpe quando a sala começa.")]
        [Min(0f)] public float firstAttackDelay = 1f;

        [Header("Corpo a corpo")]
        public MeleeAttackData melee = new MeleeAttackData
        {
            timing = new AttackTiming(0.55f, 0.12f, 0.7f),
            damage = 34,
            reach = 1.1f,
            radius = 1.2f,
            arcDegrees = 120f,
            knockback = 9f,
            lungeDistance = 1.6f,
        };

        [Header("De longe")]
        [Tooltip("Mais perto que isto, recua.")]
        [Min(0f)] public float minDistance = 4.5f;
        public AttackTiming shotTiming = new AttackTiming(0.8f, 0.05f, 0.5f);
        public ProjectileData projectile = new ProjectileData
        {
            speed = 11f,
            lifetime = 2.5f,
            radius = 0.25f,
            damage = 25,
            knockback = 6f,
        };

        [Header("Escudo (4.4)")]
        [Tooltip("Arco da frente que bloqueia golpes sem dano (graus); 0 = sem escudo.")]
        [Range(0f, 360f)] public float blockArcDegrees = 0f;

        [Header("Bando (4.4)")]
        [Tooltip("Quantos do mesmo bando podem atacar ao mesmo tempo; os outros cercam.")]
        [Min(1)] public int swarmMaxAttackers = 2;
        [Tooltip("Raio em que os que esperam cercam o alvo.")]
        [Min(1f)] public float surroundRadius = 3.2f;

        [Header("Hesitação (4.4)")]
        [Tooltip("Chance de parar ou recuar um instante antes de atacar (0 = não hesita).")]
        [Range(0f, 1f)] public float hesitateChance = 0f;
        [Tooltip("Entre as hesitações, a parcela que é recuo (o resto é parada).")]
        [Range(0f, 1f)] public float hesitateRetreatShare = 0.5f;
        [Min(0f)] public float hesitateMin = 0.35f;
        [Min(0f)] public float hesitateMax = 0.9f;

        [Header("Salto (4.7)")]
        [Tooltip("Menor e maior distância até o alvo para saltar.")]
        [Min(0f)] public float jumpMinRange = 4.5f;
        [Min(0f)] public float jumpMaxRange = 11f;
        [Tooltip("Aviso (a marca no chão), voo e abertura depois da queda.")]
        public AttackTiming jumpTiming = new AttackTiming(1.2f, 0.5f, 1.7f);
        [Tooltip("A marca acompanha o jogador até esta fração do aviso; depois fica fixa (tempo de sair).")]
        [Range(0f, 1f)] public float jumpLockFraction = 0.35f;
        [Min(0.5f)] public float jumpRadius = 2.6f;
        [Min(0)] public int jumpDamage = 32;
        [Min(0f)] public float jumpKnockback = 12f;
        [Min(0f)] public float jumpPeak = 2.4f;
        [Tooltip("Pausa mínima entre dois saltos (s).")]
        [Min(0f)] public float jumpCooldown = 5f;
        [Tooltip("A queda não vale mais perto que isto do vão da porta.")]
        [Min(0f)] public float jumpDoorClearance = 3.5f;
        [Tooltip("Folga de chão andável em volta do ponto da queda.")]
        [Min(0f)] public float jumpClearance = 0.5f;
    }
}
