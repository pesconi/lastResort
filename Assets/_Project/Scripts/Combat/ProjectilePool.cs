using LastResort.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace LastResort.Combat
{
    /// <summary>Pool de projéteis da sala. Pré-aquece alguns para não criar objetos no meio da luta.</summary>
    public sealed class ProjectilePool : MonoBehaviour
    {
        [SerializeField] private Projectile prefab;
        [SerializeField, Min(0)] private int prewarm = 8;

        ObjectPool<Projectile> pool;

        void Awake()
        {
            pool = new ObjectPool<Projectile>(Create, OnGet, OnRelease, OnDestroyItem, collectionCheck: false, defaultCapacity: prewarm);
            var warm = new Projectile[prewarm];
            for (int i = 0; i < prewarm; i++) warm[i] = pool.Get();
            for (int i = 0; i < prewarm; i++) pool.Release(warm[i]);
        }

        public void Fire(Vector3 position, Vector3 direction, Team team, in ProjectileData data)
        {
            pool.Get().Launch(position, direction, team, data);
        }

        Projectile Create()
        {
            var p = Instantiate(prefab, transform);
            p.Bind(pool);
            p.gameObject.SetActive(false);
            return p;
        }

        static void OnGet(Projectile p) => p.gameObject.SetActive(true);
        static void OnRelease(Projectile p) => p.gameObject.SetActive(false);
        static void OnDestroyItem(Projectile p)
        {
            if (p != null) Destroy(p.gameObject);
        }
    }
}
