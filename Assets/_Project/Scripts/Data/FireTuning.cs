using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Números da mancha de fogo do Soldador (3.7f). A vida e o andar dele ficam no <c>EnemyTuning</c> próprio.</summary>
    [CreateAssetMenu(menuName = "LastResort/Fogo do Soldador", fileName = "AjustesFogo")]
    public sealed class FireTuning : ScriptableObject
    {
        [Header("Mancha")]
        [Min(0.3f)] public float radius = 1.25f;
        [Tooltip("Aviso no chão antes de acender (tempo para sair de cima).")]
        [Min(0.2f)] public float warnSeconds = 0.8f;
        [Tooltip("Tempo aceso.")]
        [Min(0.5f)] public float burnSeconds = 4f;
        [Min(1)] public int damage = 12;
        [Min(0f)] public float knockback = 0f;
        [Tooltip("Manchas ativas ao mesmo tempo, por Soldador.")]
        [Min(1)] public int maxPerWelder = 2;

        [Header("Onde cai")]
        [Tooltip("Até quanto do jogador a mancha pode cair (sorteio em volta dele).")]
        [Min(0f)] public float scatter = 1f;
        [Tooltip("Folga mínima entre a borda da mancha e a porta ou o ponto de entrada do jogador.")]
        [Min(0f)] public float keepClearDistance = 2.5f;
        [Min(0f)] public float minGapBetweenPatches = 0.4f;
        [Tooltip("Folga do corpo do jogador ao contar o chão que o fogo tira.")]
        [Min(0f)] public float playerMargin = 0.45f;
        [Tooltip("Fração mínima do chão que continua alcançável da porta com as manchas acesas.")]
        [Range(0.5f, 1f)] public float minReachFraction = 0.97f;
        [Min(0.25f)] public float gridCell = 0.5f;
        [Min(1)] public int placementTries = 8;

        [Header("Cores (aviso azul-claro, fogo laranja: as placas do chefão são quadradas e laranja-vermelhas)")]
        public Color warnColor = new Color(0.35f, 0.9f, 1f);
        public Color fireColor = new Color(1f, 0.38f, 0.05f);
        [Min(0f)] public float glow = 2.2f;
    }
}
