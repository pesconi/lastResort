using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// A arma que um inimigo deixa no chão ao morrer. Com <see cref="weapon"/> o jogador pega; sem ela, é uma arma com trava genética e o recusa.
    /// Uma arma nova é só um destes (mais o modelo de chão) no conjunto da prova: nenhuma regra muda.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Arma no chão", fileName = "Chao")]
    public sealed class WeaponDropData : ScriptableObject
    {
        [Tooltip("Modelo deitado no chão, com o centro na origem.")]
        public GameObject model;
        [Tooltip("Peças do modelo do inimigo que somem do corpo quando a arma cai (nomes dos Renderers).")]
        public string[] heldPieces = System.Array.Empty<string>();
        [Tooltip("Arma que o jogador passa a usar. Vazio: trava genética, recusa.")]
        public WeaponData weapon;
        [Tooltip("Tempo entre a morte e a arma no chão: o corpo termina de cair (s).")]
        [Min(0f)] public float fallSeconds = 0.8f;
        [Tooltip("Distância em que ele pega, passando por cima (m).")]
        [Min(0f)] public float takeRadius = 0.95f;
        [Tooltip("Distância em que ele estende a mão para uma arma travada (m).")]
        [Min(0f)] public float refuseRadius = 1.35f;
        [Tooltip("Tempo mínimo entre duas recusas, de qualquer arma (s).")]
        [Min(0f)] public float refuseInterval = 8f;
        [Tooltip("O que aparece junto da arma que recusa.")]
        public string refusalText = "MATERIAL GENÉTICO DESCONHECIDO";
        [Tooltip("Segunda linha, para quem não conhece a história (provisória até o dono aprovar).")]
        public string lockedText = "ARMA TRAVADA";

        public bool Locked => weapon == null;
    }
}
