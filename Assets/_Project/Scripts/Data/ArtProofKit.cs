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
        [Tooltip("Modelos dos chefões (Arte A2c). Chefão que não estiver aqui continua cinza.")]
        public BossModel[] bosses = System.Array.Empty<BossModel>();
        [Tooltip("Modelo do protagonista. Trocar o modelo é trocar esta referência.")]
        public GameObject player;
        [Tooltip("Arma do jogador na prova; os clipes dela são estados do modelo do protagonista.")]
        public WeaponData weapon;
        [Tooltip("Crescimento provisório da mancha na roupa do protagonista.")]
        public StainTuning stain;

        [Tooltip("Arma que cada papel deixa no chão ao morrer.")]
        public Drop[] drops = System.Array.Empty<Drop>();

        [System.Serializable]
        public struct Drop
        {
            public EnemyRole role;
            public WeaponDropData weapon;
        }

        public WeaponDropData DropOf(EnemyRole role)
        {
            foreach (var drop in drops) if (drop.role == role) return drop.weapon;
            return null;
        }

        [System.Serializable]
        public struct BossModel
        {
            public EnemyDefinition boss;
            public GameObject model;
        }

        [System.Serializable]
        public struct CastModel
        {
            public EnemyRole role;
            public GameObject model;
        }
    }
}
