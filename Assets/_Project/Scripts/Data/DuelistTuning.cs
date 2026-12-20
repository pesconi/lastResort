using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Números do chefão 2 (o duelista, fatia 4.6): fases, sequência de golpes, avanço, recuo com tiro, "eu seguro aqui"
    /// (barreiras) e o teto da esquiva. Todo golpe tem aviso no início e uma abertura (recuperação) depois.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes do chefão 2", fileName = "AjustesChefe2")]
    public sealed class DuelistTuning : ScriptableObject
    {
        [Header("Fases")]
        public float[] phaseThresholds = { 0.66f, 0.33f };
        public AttackTiming phaseChange = new AttackTiming(1.0f, 0.1f, 0.4f);
        [Tooltip("Pausa depois do último golpe de uma sequência (somada à recuperação dele), por fase.")]
        public float[] cooldownByPhase = { 1.0f, 0.8f, 0.6f };
        [Tooltip("Pausa entre os golpes de uma mesma sequência (o aviso de cada um continua inteiro).")]
        [Min(0f)] public float comboGap = 0.1f;
        public float[] moveSpeedByPhase = { 4.6f, 5.0f, 5.4f };

        [Header("Escolha")]
        [Tooltip("Até esta distância ele começa uma sequência de golpes.")]
        [Min(0f)] public float strikeRange = 2.6f;
        [Tooltip("Longe disto, a sequência em curso é largada (ele anda de novo).")]
        [Min(0f)] public float comboAbortRange = 4.2f;
        [Tooltip("Distância mínima para escolher o avanço.")]
        [Min(0f)] public float dashMinDistance = 5.5f;
        [Tooltip("Pausa mínima entre dois avanços (s).")]
        [Min(0f)] public float dashCooldown = 5f;
        [Tooltip("A cada quantas sequências ele troca uma delas pelo recuo com tiro.")]
        [Min(1)] public int backshotEveryCombos = 3;

        [Header("Sequência de golpes")]
        public MeleeAttackData slash = new MeleeAttackData
        {
            timing = new AttackTiming(0.45f, 0.12f, 0.18f), damage = 18, reach = 1.3f, radius = 1.0f, arcDegrees = 110f, knockback = 7f, lungeDistance = 1.4f,
        };
        public MeleeAttackData finisher = new MeleeAttackData
        {
            timing = new AttackTiming(0.6f, 0.14f, 0.8f), damage = 28, reach = 1.4f, radius = 1.1f, arcDegrees = 130f, knockback = 10f, lungeDistance = 1.8f,
        };
        [Tooltip("Golpes da sequência, por fase (mínimo e máximo; o último é sempre o golpe final, com a abertura).")]
        public int[] comboMinByPhase = { 2, 2, 3 };
        public int[] comboMaxByPhase = { 2, 3, 3 };

        [Header("Avanço (atravessa a arena)")]
        public MeleeAttackData dash = new MeleeAttackData
        {
            timing = new AttackTiming(0.75f, 0.35f, 0.85f), damage = 30, reach = 1.0f, radius = 0.9f, arcDegrees = 120f, knockback = 12f, lungeDistance = 10f,
        };
        [Tooltip("Largura da faixa marcada no chão.")]
        [Min(0.2f)] public float dashLaneWidth = 1.8f;

        [Header("Recuo com tiro")]
        public AttackTiming backshotTiming = new AttackTiming(0.55f, 0.2f, 0.6f);
        public ProjectileData shot = new ProjectileData { speed = 13f, lifetime = 1.6f, radius = 0.22f, damage = 16, knockback = 3f };
        [Tooltip("Distância que ele recua enquanto atira.")]
        [Min(0f)] public float backshotRetreat = 3.5f;
        [Tooltip("Tiros por fase (1 = um; 3 = leque).")]
        public int[] shotsByPhase = { 1, 1, 3 };
        [Range(0f, 60f)] public float shotSpreadDegrees = 16f;

        [Header("\"Eu seguro aqui\" (barreiras)")]
        public AttackTiming holdTiming = new AttackTiming(0.9f, 0.2f, 0.9f);
        [Tooltip("Barreiras por chamada, por fase (0 = ainda não chama).")]
        public int[] barriersByPhase = { 0, 1, 2 };
        [Tooltip("Pausa mínima entre duas chamadas (s).")]
        [Min(0f)] public float holdCooldown = 11f;
        [Range(0f, 1f)] public float holdChance = 0.7f;

        [Header("Esquiva (com teto)")]
        [Min(1)] public int hitsToDodge = 3;
        [Min(0.1f)] public float dodgeWindow = 2f;
        [Min(0f)] public float dodgeCooldown = 5f;
        [Min(0)] public int dodgesPerPhase = 2;
        [Min(0f)] public float dodgeDistance = 4f;
        [Tooltip("Limite do colega rumo à porta (a porta fica em z 8,2): ele não luta nem pára no vão dela.")]
        public float arenaMaxZ = 7.6f;
        public AttackTiming dodgeTiming = new AttackTiming(0.05f, 0.22f, 0.25f);

        public DuelistRules Rules => new DuelistRules
        {
            strikeRange = strikeRange, comboAbortRange = comboAbortRange, dashMinDistance = dashMinDistance, holdChance = holdChance,
        };

        public float Cooldown(int phase) => At(cooldownByPhase, phase, 1f);
        public float MoveSpeed(int phase) => At(moveSpeedByPhase, phase, 4.6f);
        public int Barriers(int phase) => Mathf.Max(0, Mathf.RoundToInt(At(barriersByPhase, phase, 0)));
        public int Shots(int phase) => Mathf.Max(1, Mathf.RoundToInt(At(shotsByPhase, phase, 1)));
        public int ComboMin(int phase) => Mathf.Max(2, Mathf.RoundToInt(At(comboMinByPhase, phase, 2)));
        public int ComboMax(int phase) => Mathf.Max(ComboMin(phase), Mathf.RoundToInt(At(comboMaxByPhase, phase, 2)));

        /// <summary>Soma do dano se todos os golpes de uma sequência da fase acertassem (o pior caso).</summary>
        public int WorstComboDamage(int phase) => (ComboMax(phase) - 1) * slash.damage + finisher.damage;

        static float At(float[] v, int i, float fallback) => v == null || v.Length == 0 ? fallback : v[Mathf.Clamp(i, 0, v.Length - 1)];
        static float At(int[] v, int i, float fallback) => v == null || v.Length == 0 ? fallback : v[Mathf.Clamp(i, 0, v.Length - 1)];
    }
}
