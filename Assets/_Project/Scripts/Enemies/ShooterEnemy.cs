using LastResort.Feedback;
using LastResort.Combat;
using LastResort.Core;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Enemies
{
    /// <summary>
    /// Atirador: mantém distância, recua quando o alvo chega perto, mira com aviso e dispara um projétil.
    /// A mira trava antes do disparo: mover-se de lado ou esquivar evita o tiro.
    /// </summary>
    public sealed class ShooterEnemy : EnemyBrain
    {
        const float RetreatStep = 3f;

        [SerializeField] private ProjectilePool projectiles;
        [SerializeField] private Transform muzzle;

        protected override AttackTiming AttackTiming => tuning.shotTiming;

        protected override void Think(float dt)
        {
            float distance = DistanceToTarget();
            Vector3 toTarget = target.transform.position - transform.position;
            bool sees = HasLineOfSight();

            if (distance < tuning.minDistance && TryRetreat(toTarget, dt)) return;
            if (!sees || distance > tuning.attackRange)
            {
                MoveTo(target.transform.position, dt);
                return;
            }

            Halt();
            FaceTowards(toTarget, dt);
            if (CanStartAttack) BeginAttack();
        }

        bool TryRetreat(Vector3 toTarget, float dt)
        {
            Vector3 away = CombatMath.Flatten(-toTarget);
            if (away == Vector3.zero) return false;
            Vector3 wanted = transform.position + away * RetreatStep;
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return false;
            if ((hit.position - transform.position).sqrMagnitude < 1f) return false; // encurralado: luta
            MoveTo(hit.position, dt);
            return true;
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            if ((events & PhaseEvents.EnteredActive) == 0 || projectiles == null) return;
            AudioService.Play(SoundCue.ShooterShot);
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up;
            projectiles.Fire(origin, CombatMath.Flatten(transform.forward), Team.Enemy, tuning.projectile, name + " (tiro)");
        }
    }
}
