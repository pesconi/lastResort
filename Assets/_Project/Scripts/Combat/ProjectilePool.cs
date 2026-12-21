using LastResort.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace LastResort.Combat
{
    /// <summary>
    /// Pool de projéteis da sala. Pré-aquece alguns para não criar objetos no meio da luta e tem um teto de projéteis
    /// vivos: acima dele o disparo é recusado (a formação sai com menos tiros, nunca com menos brecha).
    /// </summary>
    public sealed class ProjectilePool : MonoBehaviour
    {
        [SerializeField] private Projectile prefab;
        [SerializeField, Min(0)] private int prewarm = 8;
        [Tooltip("Máximo de projéteis vivos ao mesmo tempo, somando todos os atiradores da sala.")]
        [SerializeField, Min(1)] private int maxLive = 160;

        ObjectPool<Projectile> pool;
        readonly System.Collections.Generic.List<Projectile> liveItems = new System.Collections.Generic.List<Projectile>();

        /// <summary>Um projétil saiu: posição, time e quem atirou. Só para medir; ninguém do jogo escuta.</summary>
        public static event System.Action<Vector3, Team, string> Fired;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetFired() => Fired = null;

        /// <summary>Os projéteis voando agora (só leitura; a ordem não importa).</summary>
        public System.Collections.Generic.List<Projectile> LiveItems => liveItems;
        /// <summary>Projéteis voando agora.</summary>
        public int Live { get; private set; }
        /// <summary>O máximo de vivos visto desde o início da cena.</summary>
        public int PeakLive { get; private set; }
        /// <summary>Disparos recusados pelo teto.</summary>
        public int Refused { get; private set; }
        public int MaxLive => maxLive;

        void Awake()
        {
            pool = new ObjectPool<Projectile>(Create, OnGet, OnRelease, OnDestroyItem, collectionCheck: false, defaultCapacity: prewarm);
            var warm = new Projectile[prewarm];
            for (int i = 0; i < prewarm; i++) warm[i] = pool.Get();
            for (int i = 0; i < prewarm; i++) pool.Release(warm[i]);
            PeakLive = 0;
        }

        /// <param name="source">Quem atirou, para a medição (causa da morte).</param>
        /// <returns>Falso se o teto de vivos recusou o disparo.</returns>
        public bool Fire(Vector3 position, Vector3 direction, Team team, in ProjectileData data, string source = null)
        {
            if (Live >= maxLive)
            {
                Refused++;
                return false;
            }
            pool.Get().Launch(position, direction, team, data, source);
            Fired?.Invoke(position, team, source);
            return true;
        }

        Projectile Create()
        {
            var p = Instantiate(prefab, transform);
            p.Bind(pool);
            p.gameObject.SetActive(false);
            return p;
        }

        void OnGet(Projectile p)
        {
            p.gameObject.SetActive(true);
            liveItems.Add(p);
            Live++;
            if (Live > PeakLive) PeakLive = Live;
        }

        void OnRelease(Projectile p)
        {
            p.gameObject.SetActive(false);
            liveItems.Remove(p);
            Live--;
        }

        static void OnDestroyItem(Projectile p)
        {
            if (p != null) Destroy(p.gameObject);
        }
    }
}
