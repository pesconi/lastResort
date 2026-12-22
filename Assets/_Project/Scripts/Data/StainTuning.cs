using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Números PROVISÓRIOS do crescimento da mancha do protagonista na prova de arte (a regra de verdade é da fatia A3).</summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes da mancha")]
    public sealed class StainTuning : ScriptableObject
    {
        [Tooltip("Inimigos mortos numa tentativa para a mancha ir de limpa ao máximo.")]
        [Min(1)] public int killsToMax = 40;
        [Tooltip("Degraus da tecla de teste F3, em ordem crescente, de 0 a 1.")]
        public float[] testSteps = { 0f, 0.33f, 0.66f, 1f };
    }
}
