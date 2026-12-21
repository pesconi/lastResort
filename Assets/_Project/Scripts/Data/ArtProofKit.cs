using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Peças da prova de arte (Arte A1): os modelos que o atalho <c>-lr-teste arte</c> veste no lugar das formas cinza.</summary>
    [CreateAssetMenu(menuName = "LastResort/Prova de arte")]
    public sealed class ArtProofKit : ScriptableObject
    {
        [Tooltip("Modelo do Civil armado.")]
        public GameObject civilian;
        [Tooltip("Modelos dos outros inimigos, por papel no combate (Arte A2a).")]
        public CastModel[] cast = System.Array.Empty<CastModel>();
        [Tooltip("Modelo do protagonista. Trocar o modelo é trocar esta referência.")]
        public GameObject player;
        [Tooltip("Arma do jogador na prova; os clipes dela são estados do modelo do protagonista.")]
        public WeaponData weapon;

        [System.Serializable]
        public struct CastModel
        {
            public EnemyRole role;
            public GameObject model;
        }
    }
}
