using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Peças da prova de arte (Arte A1): os modelos que o atalho <c>-lr-teste arte</c> veste no lugar das formas cinza.</summary>
    [CreateAssetMenu(menuName = "LastResort/Prova de arte")]
    public sealed class ArtProofKit : ScriptableObject
    {
        [Tooltip("Modelo do Civil armado.")]
        public GameObject civilian;
        [Tooltip("Modelo do protagonista (hoje, um dublê provisório). Trocar o modelo é trocar esta referência.")]
        public GameObject player;
        [Tooltip("Tamanho da câmera de perto (a do jogo não muda).")]
        [Min(1f)] public float closeCameraSize = 6.5f;
        [Min(0.05f)] public float cameraSeconds = 0.6f;
    }
}
