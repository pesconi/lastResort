using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Números do chefão 3 (o comandante, fatia 4.9): fases, golpe de perto, varredura em leque, ordem de fogo e os lampejos
    /// do rosto. Todo golpe tem aviso no início e uma abertura (recuperação) depois.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes do chefão 3", fileName = "AjustesChefe3")]
    public sealed class CommanderTuning : ScriptableObject
    {
        [Header("Fases")]
        public float[] phaseThresholds = { 0.66f, 0.33f };
        public AttackTiming phaseChange = new AttackTiming(1.0f, 0.1f, 0.4f);
        public float[] cooldownByPhase = { 0.9f, 0.7f, 0.5f };
        public float[] moveSpeedByPhase = { 2.9f, 3.2f, 3.5f };

        [Header("Golpe de perto (leque curto)")]
        public AttackTiming strikeTiming = new AttackTiming(0.6f, 0.12f, 0.8f);
        [Min(0)] public int strikeDamage = 28;
        [Min(0.5f)] public float strikeRadius = 3.2f;
        [Range(10f, 360f)] public float strikeArc = 160f;
        [Min(0f)] public float strikeKnockback = 11f;
        [Tooltip("Até esta distância ele usa o golpe de perto.")]
        [Min(0f)] public float strikeRange = 2.8f;
        [Min(1)] public int maxStrikesInARow = 2;

        [Header("Varredura (facho que gira)")]
        [Min(0.1f)] public float sweepWindup = 1.0f;
        [Tooltip("Aviso da volta, na fase 3.")]
        [Min(0.1f)] public float returnWindup = 0.65f;
        [Tooltip("Abertura depois da varredura: ele se apoia na perna ruim.")]
        [Min(0f)] public float sweepRecovery = 1.5f;
        public float[] sweepSecondsByPhase = { 1.5f, 1.35f, 1.2f };
        public float[] sweepArcByPhase = { 150f, 190f, 210f };
        [Min(1f)] public float sweepRadius = 8f;
        [Min(0)] public int sweepDamage = 30;
        [Min(0f)] public float sweepKnockback = 9f;
        [Tooltip("Meia largura do facho (soma ao raio do corpo).")]
        [Min(0.01f)] public float beamHalfWidth = 0.18f;
        [Min(0f)] public float sweepCooldown = 3.5f;
        [Tooltip("A partir desta fase (0 = a primeira) a varredura volta.")]
        [Min(0)] public int returnFromPhase = 2;

        [Header("Ordem de fogo (marcas no chão)")]
        public float orderWindup = 0.9f;
        [Tooltip("Abertura depois de dar a ordem; tem de ser maior que o atraso das marcas.")]
        [Min(0f)] public float orderRecovery = 1.6f;
        public int[] strikesByPhase = { 3, 4, 6 };
        [Min(0.1f)] public float strikeInterval = 0.45f;
        [Tooltip("Tempo entre a marca aparecer e explodir.")]
        [Min(0.3f)] public float markDelay = 1.1f;
        [Min(0.5f)] public float markRadius = 1.8f;
        [Min(0)] public int markDamage = 22;
        public float[] orderCooldownByPhase = { 9f, 8f, 7f };

        [Header("Lampejos do rosto")]
        [Min(0f)] public float flashFirstDelay = 6f;
        [Min(1f)] public float flashGapMin = 7f;
        [Min(1f)] public float flashGapMax = 12f;
        [Min(0.05f)] public float flashSeconds = 0.45f;

        [Tooltip("Limite rumo à porta (a porta fica em z 8,2): ele não luta nem pára no vão dela.")]
        public float arenaMaxZ = 7.3f;

        public CommanderRules Rules => new CommanderRules { strikeRange = strikeRange, sweepRange = sweepRadius * 0.85f, maxStrikesInARow = maxStrikesInARow };

        public float Cooldown(int phase) => At(cooldownByPhase, phase, 0.8f);
        public float MoveSpeed(int phase) => At(moveSpeedByPhase, phase, 3f);
        public float SweepSeconds(int phase) => At(sweepSecondsByPhase, phase, 1.4f);
        public float SweepArc(int phase) => At(sweepArcByPhase, phase, 180f);
        public float OrderCooldown(int phase) => At(orderCooldownByPhase, phase, 9f);
        public int Strikes(int phase) => strikesByPhase == null || strikesByPhase.Length == 0 ? 3 : strikesByPhase[Mathf.Clamp(phase, 0, strikesByPhase.Length - 1)];
        public bool Returns(int phase) => phase >= returnFromPhase;

        public AttackTiming SweepTiming(int phase, bool returning, bool returnComes) =>
            new AttackTiming(returning ? returnWindup : sweepWindup, SweepSeconds(phase), returnComes ? 0.1f : sweepRecovery);

        public AttackTiming OrderTiming(int phase) => new AttackTiming(orderWindup, Strikes(phase) * strikeInterval, orderRecovery);

        static float At(float[] v, int i, float fallback) => v == null || v.Length == 0 ? fallback : v[Mathf.Clamp(i, 0, v.Length - 1)];
    }
}
