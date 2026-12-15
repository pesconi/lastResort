using UnityEngine;

namespace LastResort.Combat
{
    public enum Team { Player, Enemy }

    /// <summary>Um golpe que chega a um combatente.</summary>
    public readonly struct HitInfo
    {
        public readonly Team attacker;
        public readonly int damage;
        /// <summary>Direção do empurrão, no plano do chão.</summary>
        public readonly Vector3 direction;
        public readonly float knockback;

        public HitInfo(Team attacker, int damage, Vector3 direction, float knockback)
        {
            this.attacker = attacker;
            this.damage = damage;
            this.direction = direction;
            this.knockback = knockback;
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
