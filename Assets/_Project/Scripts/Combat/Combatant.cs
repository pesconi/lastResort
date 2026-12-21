using System;
using LastResort.Core;
using LastResort.Feedback;
using UnityEngine;

namespace LastResort.Combat
{
    /// <summary>
    /// Quem pode levar golpe: vida, time e invulnerabilidade. Quem controla o corpo (jogador ou inimigo)
    /// inicializa a vida e reage aos eventos; a sensação de impacto escuta <see cref="AnyHit"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Combatant : MonoBehaviour
    {
        [SerializeField] private Team team;
        [Tooltip("Colisor que recebe golpes. Registrado para busca sem GetComponent.")]
        [SerializeField] private Collider hurtbox;
        [SerializeField] private BodyTint tint;

        readonly Health health = new Health(1);
        float invulnerableAfterHit;
        float invulnerableLeft;

        public Team Team => team;
        public Health Health => health;
        public bool IsDead => health.IsDead;
        public BodyTint Tint => tint;

        /// <summary>Invulnerabilidade pedida pelo dono (por exemplo, durante a esquiva).</summary>
        public bool ExternalInvulnerable { get; set; }
        /// <summary>Só ferramenta de teste (piloto automático): nada fere, nem a esquiva precisa estar ligada.</summary>
        public bool GodMode { get; set; }
        public bool IsInvulnerable => GodMode || ExternalInvulnerable || invulnerableLeft > 0f;

        /// <summary>Quem pode barrar golpes antes do dano (o escudo do Escudeiro). Nulo = nada barra.</summary>
        public IHitGuard Guard { get; set; }

        /// <summary>Um golpe foi barrado pela guarda (sem dano).</summary>
        public event Action<HitInfo> Blocked;
        public static event Action<Combatant, HitInfo> AnyBlock;

        public event Action<HitResult> Damaged;
        public event Action Died;

        /// <summary>Um combatente recuperou vida (quantidade de fato curada). Só para exibição.</summary>
        public static event Action<Combatant, int> AnyHeal;

        /// <summary>Ponto acima da cabeça, onde os números de dano aparecem.</summary>
        public Vector3 HeadPoint
        {
            get
            {
                if (hurtbox == null) return transform.position + Vector3.up * 1.8f;
                var b = hurtbox.bounds;
                return new Vector3(b.center.x, b.max.y, b.center.z);
            }
        }

        /// <summary>Cura <paramref name="amount"/> (limitada ao máximo) e avisa a exibição. Devolve quanto de fato curou.</summary>
        public int Heal(int amount)
        {
            if (health.IsDead || amount <= 0) return 0;
            int before = health.Current;
            health.SetCurrent(before + amount);
            int healed = health.Current - before;
            if (healed > 0) AnyHeal?.Invoke(this, healed);
            return healed;
        }

        /// <summary>Qualquer combatente levou golpe. Usado pela sensação de impacto.</summary>
        public static event Action<Combatant, HitResult> AnyHit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AnyHit = null; AnyBlock = null; AnyHeal = null; }

        public void Initialize(int maxHealth, float invulnerableAfterHitSeconds)
        {
            health.Reset(maxHealth);
            invulnerableAfterHit = invulnerableAfterHitSeconds;
            invulnerableLeft = 0f;
        }

        /// <summary>Aplica o golpe se ele pode acertar. Devolve true se acertou.</summary>
        public bool ReceiveHit(in HitInfo hit)
        {
            if (health.IsDead || hit.attacker == team || IsInvulnerable) return false;
            if (Guard != null && Guard.Blocks(hit))
            {
                Blocked?.Invoke(hit);
                AnyBlock?.Invoke(this, hit);
                return true; // o golpe acertou o escudo: gasta-se, mas sem dano
            }
            int dealt = health.Apply(hit.damage);
            invulnerableLeft = invulnerableAfterHit;
            var result = new HitResult(hit, dealt, health.IsDead);
            Damaged?.Invoke(result);
            AnyHit?.Invoke(this, result);
            if (result.killed) Died?.Invoke();
            return true;
        }

        void OnEnable()
        {
            if (hurtbox != null) CombatantRegistry.Register(hurtbox, this);
        }

        void OnDisable()
        {
            if (hurtbox != null) CombatantRegistry.Unregister(hurtbox);
        }

        void Update()
        {
            if (invulnerableLeft > 0f) invulnerableLeft -= Time.deltaTime;
        }
    }
}
