using UnityEngine;

namespace LastResort.Combat
{
    public enum Team { Player, Enemy }

    /// <summary>Só para a exibição do número de dano: golpe comum ou efeito de fusão dourada.</summary>
    public enum HitFlavor { Normal, Fusion }

    /// <summary>Um golpe que chega a um combatente.</summary>
    public readonly struct HitInfo
    {
        public readonly Team attacker;
        public readonly int damage;
        /// <summary>Direção do empurrão, no plano do chão.</summary>
        public readonly Vector3 direction;
        public readonly float knockback;
        /// <summary>Quem deu o golpe, para a medição (causa da morte); nulo = desconhecido.</summary>
        public readonly string source;
        /// <summary>Não muda o dano nem o efeito; o número na tela usa para pintar de dourado.</summary>
        public readonly HitFlavor flavor;

        public HitInfo(Team attacker, int damage, Vector3 direction, float knockback, string source = null, HitFlavor flavor = HitFlavor.Normal)
        {
            this.attacker = attacker;
            this.damage = damage;
            this.direction = direction;
            this.knockback = knockback;
            this.source = source;
            this.flavor = flavor;
        }
    }

    /// <summary>O que o golpe de fato causou.</summary>
    public readonly struct HitResult
    {
        public readonly HitInfo hit;
        public readonly int damageDealt;
        public readonly bool killed;

        public HitResult(HitInfo hit, int damageDealt, bool killed)
        {
            this.hit = hit;
            this.damageDealt = damageDealt;
            this.killed = killed;
        }
    }
}
