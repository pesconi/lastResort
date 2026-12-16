using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Números do chefão que não cabem em <see cref="EnemyTuning"/> (que continua com vida, andar e reação a golpes):
    /// fases, golpes e cadência. Cada golpe tem início telegrafado; o chefe só fica vulnerável a tranco na recuperação.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes do chefão", fileName = "AjustesChefe")]
    public sealed class BossTuning : ScriptableObject
    {
        [Header("Fases")]
        [Tooltip("Frações de vida em que cada fase nova começa, em ordem decrescente (2 limiares = 3 fases).")]
        public float[] phaseThresholds = { 0.66f, 0.33f };
        [Tooltip("Pausa de troca de fase: o chefe para, pisca e não ataca (início = pausa; sem dano).")]
        public AttackTiming phaseChange = new AttackTiming(1.2f, 0.1f, 0.4f);
        [Tooltip("Pausa entre golpes, por fase.")]
        public float[] cooldownByPhase = { 1.1f, 0.85f, 0.6f };
        [Tooltip("Velocidade de andar, por fase.")]
        public float[] moveSpeedByPhase = { 2.6f, 3f, 3.4f };
        [Tooltip("Fase (a partir de 0) em que o pisão entra.")]
        [Min(0)] public int stompFromPhase = 1;
        [Tooltip("Fase (a partir de 0) em que o tiro de longe entra (1 projétil na fase 1; rajada nas seguintes).")]
        [Min(0)] public int burstFromPhase = 0;

        [Header("Soco (perto)")]
        [Min(0f)] public float punchRange = 2.4f;
        public MeleeAttackData punch;

        [Header("Investida (longe)")]
        [Tooltip("Distância mínima ao alvo para preferir a investida.")]
        [Min(0f)] public float chargeMinDistance = 4.5f;
        public MeleeAttackData charge;

        [Header("Pisão (onda em volta)")]
        [Min(0f)] public float stompRange = 3.2f;
        public MeleeAttackData stomp;

        [Header("Rajada dos ombros")]
        public AttackTiming burstTiming = new AttackTiming(0.9f, 0.1f, 0.7f);
        public ProjectileData burst;
        [Tooltip("Projéteis por tiro, por fase: 1 = tiro de longe; 3 e 5 = rajada.")]
        public int[] burstCountByPhase = { 1, 3, 5 };
        [Range(0f, 180f)] public float burstSpreadDegrees = 60f;

        public int BurstCount(int phase) => burstCountByPhase == null || burstCountByPhase.Length == 0 ? 5 : Mathf.Max(1, burstCountByPhase[Mathf.Clamp(phase, 0, burstCountByPhase.Length - 1)]);
        public float Cooldown(int phase) => ByPhase(cooldownByPhase, phase, 1f);
        public float MoveSpeed(int phase) => ByPhase(moveSpeedByPhase, phase, 3f);

        static float ByPhase(float[] values, int phase, float fallback)
        {
            if (values == null || values.Length == 0) return fallback;
            return values[Mathf.Clamp(phase, 0, values.Length - 1)];
        }
    }
}
