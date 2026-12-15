using System;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Golpe corpo a corpo: tempos, dano e a área (esfera à frente, recortada por um arco).</summary>
    [Serializable]
    public struct MeleeAttackData
    {
        public AttackTiming timing;
        [Min(0)] public int damage;
        [Tooltip("Distância do centro da área de acerto à frente do corpo.")]
        [Min(0f)] public float reach;
        [Min(0.05f)] public float radius;
        [Range(10f, 360f)] public float arcDegrees;
        [Tooltip("Velocidade do empurrão aplicado no alvo (m/s).")]
        [Min(0f)] public float knockback;
        [Tooltip("Quanto o atacante avança durante o início e o impacto (m).")]
        [Min(0f)] public float lungeDistance;
    }

    /// <summary>Projétil de longe: velocidade, alcance em tempo, tamanho e dano.</summary>
    [Serializable]
    public struct ProjectileData
    {
        [Min(0.1f)] public float speed;
        [Min(0.1f)] public float lifetime;
        [Min(0.05f)] public float radius;
        [Min(0)] public int damage;
        [Min(0f)] public float knockback;
    }
}
