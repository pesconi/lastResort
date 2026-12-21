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
    }
}
