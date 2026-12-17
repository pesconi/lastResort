using System;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Formações de tiro do chefão 1, por fase (fase 1 leve, fase 3 densa). Todas usam o projétil da rajada
    /// (<see cref="BossTuning.burst"/>); o chefe passa por elas em ordem, uma por ataque de longe. Toda formação tem
    /// brecha de pelo menos <see cref="minGapMeters"/> (conferido nos testes e na fumaça).
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Padrões de tiro do chefão", fileName = "AjustesPadroesChefe")]
    public sealed class BossPatternTuning : ScriptableObject
    {
        [Serializable]
        public struct PhasePatterns
        {
            public PatternSpec[] patterns;
        }

        [Tooltip("Uma lista de formações por fase; o chefe usa uma por ataque, em rodízio.")]
        public PhasePatterns[] phases =
        {
            new PhasePatterns { patterns = new[]
            {
                PatternSpec.Fan(3, 40f, waves: 2, interval: 0.4f, speed: 0.9f),
                PatternSpec.Cross(4, 2, waves: 1, speed: 0.7f),
            } },
            new PhasePatterns { patterns = new[]
            {
                PatternSpec.Ring(16, 3, waves: 2, interval: 0.5f, speed: 0.65f),
                PatternSpec.Fan(7, 70f, waves: 2, interval: 0.35f, speed: 0.85f),
                PatternSpec.Curtain(10, 12f, 2.6f, waves: 2, interval: 0.5f, speed: 0.6f),
                PatternSpec.Cross(4, 3, waves: 2, interval: 0.5f, speed: 0.7f),
            } },
            new PhasePatterns { patterns = new[]
            {
                PatternSpec.Ring(24, 4, waves: 3, interval: 0.4f, speed: 0.65f),
                PatternSpec.Curtain(13, 14f, 2.4f, waves: 3, interval: 0.4f, speed: 0.6f),
                PatternSpec.Cross(8, 3, waves: 2, interval: 0.45f, speed: 0.7f),
                PatternSpec.Fan(9, 90f, waves: 3, interval: 0.3f, speed: 0.85f),
            } },
        };

        [Header("Brecha")]
        [Tooltip("Menor vão livre (já descontado o tamanho do projétil) que toda formação precisa deixar, em metros.")]
        [Min(0.5f)] public float minGapMeters = 1.6f;
        [Tooltip("A que distância do chefe a brecha das formações radiais é medida, em metros.")]
        [Min(1f)] public float referenceDistance = 4f;

        [Header("Aviso e disparo")]
        [Tooltip("Comprimento de cada linha do aviso no chão, em metros.")]
        [Min(1f)] public float warningLength = 7f;
        [Tooltip("Altura de onde os projéteis saem.")]
        [Min(0f)] public float muzzleHeight = 1.2f;

        public PatternSpec[] Patterns(int phase)
        {
            if (phases == null || phases.Length == 0) return Array.Empty<PatternSpec>();
            var list = phases[Mathf.Clamp(phase, 0, phases.Length - 1)].patterns;
            return list ?? Array.Empty<PatternSpec>();
        }
    }
}
