using LastResort.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace LastResort.Combat
{
    /// <summary>
    /// Projétil em linha reta. Some ao acertar um combatente do outro time ou um obstáculo sólido;
    /// atravessa quem está invulnerável (a esquiva passa por ele). Vive num pool.
    /// O colisor de gatilho tem raio 0,5 na escala 1; o tamanho real vem de <see cref="ProjectileData.radius"/> pela escala.
    /// Cada quadro o trecho percorrido é varrido por uma esfera, então um projétil rápido num quadro longo
    /// (30 fps) não atravessa jogador, parede nem obstáculo.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class Projectile : MonoBehaviour
    {
        static readonly RaycastHit[] sweepBuffer = new RaycastHit[16];

        IObjectPool<Projectile> pool;
        Team team;
        ProjectileData data;
        Vector3 velocity;
        float lifeLeft;
        bool released;
        string source;
        Rigidbody body;

        public bool IsReleased => released;
        public Team Owner => team;
        public Vector3 Velocity => velocity;

        void Awake() => body = GetComponent<Rigidbody>();

        public void Bind(IObjectPool<Projectile> owner) => pool = owner;

        public void Launch(Vector3 position, Vector3 direction, Team ownerTeam, in ProjectileData projectileData, string sourceName = null)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            source = sourceName;
            team = ownerTeam;
            data = projectileData;
            velocity = direction.normalized * data.speed;
            lifeLeft = data.lifetime;
            released = false;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            transform.localScale = Vector3.one * (data.radius * 2f);
        }

        void Update() => Advance(Time.deltaTime);

        /// <summary>Avança um quadro, tratando os acertos do trecho do mais perto ao mais longe.</summary>
        public void Advance(float dt)
        {
            if (released || dt <= 0f) return;
            Vector3 step = velocity * dt;
            float length = step.magnitude;
            if (length > 0f)
            {
                Vector3 dir = step / length;
                int count = Physics.SphereCastNonAlloc(transform.position, data.radius, dir, sweepBuffer, length,
                    ~0, QueryTriggerInteraction.Ignore);
                for (int i = 1; i < count; i++) // poucos itens: ordena por distância com inserção
                {
                    var key = sweepBuffer[i];
                    int j = i - 1;
                    while (j >= 0 && sweepBuffer[j].distance > key.distance) { sweepBuffer[j + 1] = sweepBuffer[j]; j--; }
                    sweepBuffer[j + 1] = key;
                }
                for (int i = 0; i < count && !released; i++)
                {
                    var hit = sweepBuffer[i];
                    if (hit.collider.attachedRigidbody == body) continue;
                    Process(hit.collider);
                    if (released) transform.position += dir * hit.distance;
                }
            }
            if (released) return;
            transform.position += step;
            lifeLeft -= dt;
            if (lifeLeft <= 0f) Release();
        }

        void OnTriggerEnter(Collider other) => Process(other);

        void Process(Collider other)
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
            else if (Application.isPlaying) Destroy(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
