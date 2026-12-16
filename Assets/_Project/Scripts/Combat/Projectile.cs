using LastResort.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace LastResort.Combat
{
    /// <summary>
    /// Projétil em linha reta. Some ao acertar um combatente do outro time ou um obstáculo sólido;
    /// atravessa quem está invulnerável (a esquiva passa por ele). Vive num pool.
    /// O colisor de gatilho tem raio 0,5 na escala 1; o tamanho real vem de <see cref="ProjectileData.radius"/> pela escala.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class Projectile : MonoBehaviour
    {
        IObjectPool<Projectile> pool;
        Team team;
        ProjectileData data;
        Vector3 velocity;
        float lifeLeft;
        bool released;
        string source;

        public void Bind(IObjectPool<Projectile> owner) => pool = owner;

        public void Launch(Vector3 position, Vector3 direction, Team ownerTeam, in ProjectileData projectileData, string sourceName = null)
        {
            source = sourceName;
            team = ownerTeam;
            data = projectileData;
            velocity = direction.normalized * data.speed;
            lifeLeft = data.lifetime;
            released = false;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            transform.localScale = Vector3.one * (data.radius * 2f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            transform.position += velocity * dt;
            lifeLeft -= dt;
            if (lifeLeft <= 0f) Release();
        }

        void OnTriggerEnter(Collider other)
        {
            if (released) return;
            if (CombatantRegistry.TryGet(other, out var target))
            {
                if (target.Team == team || target.IsDead || target.IsInvulnerable) return;
                target.ReceiveHit(new HitInfo(team, data.damage, velocity, data.knockback, source));
                Release();
                return;
            }
            if (!other.isTrigger) Release();
        }

        void Release()
        {
            if (released) return;
            released = true;
            if (pool != null) pool.Release(this);
            else Destroy(gameObject);
        }
    }
}
