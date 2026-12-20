using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Números das barreiras temporárias do chefão 2 ("eu seguro aqui", fatia 4.6).</summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes das barreiras", fileName = "AjustesBarreiras")]
    public sealed class BarrierTuning : ScriptableObject
    {
        [Min(0.5f)] public float length = 4.4f;
        [Min(0.2f)] public float thickness = 0.7f;
        [Min(0.5f)] public float height = 1.6f;
        [Tooltip("Aviso no chão antes de subir (s).")]
        [Min(0.5f)] public float warnSeconds = 1.6f;
        [Tooltip("Tempo de pé (s).")]
        [Min(1f)] public float upSeconds = 7f;
        [Tooltip("Se ainda há alguém no espaço na hora de subir, espera até aqui e então cancela (s).")]
        [Min(0f)] public float maxHoldSeconds = 2f;
        [Tooltip("Distância mínima do jogador à barreira nova (m), além do raio dela.")]
        [Min(0f)] public float playerClearance = 2.2f;
        [Min(0f)] public float minGapBetween = 1.2f;
        [Tooltip("Folga para o corpo do jogador ao conferir que ainda sobra rota (m).")]
        [Min(0f)] public float playerMargin = 0.6f;
        [Tooltip("Fração mínima do chão alcançável da porta que tem de continuar alcançável.")]
        [Range(0.3f, 1f)] public float minReachFraction = 0.75f;
        [Min(0.2f)] public float gridCell = 0.6f;
        [Min(1)] public int placementTries = 30;
        [Tooltip("As barreiras nascem perto do jogador, até esta distância (m).")]
        [Min(1f)] public float around = 7f;
        [Min(1)] public int maxAlive = 2;
    }
}
