using LastResort.Combat;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Corredor (4.4): rápido e frágil, vem em bando. No máximo <c>swarmMaxAttackers</c> do bando vão ao alvo ao mesmo
    /// tempo; os outros cercam em volta dele e entram quando uma vaga abre (ao fim do golpe ou da vida de quem a tinha).
    /// </summary>
    public sealed class RunnerEnemy : EnemyBrain
    {
        [SerializeField] private LayerMask targetMask;

        readonly MeleeSweep sweep = new MeleeSweep();
        SwarmGroup group;
        int slot;
        bool holding;

        protected override AttackTiming AttackTiming => tuning.melee.timing;
        protected override SoundCue WarningCue => SoundCue.RunnerWarning;

        /// <summary>Quem nasce num bando divide as vagas de ataque dele; sem bando, ataca sempre.</summary>
        public void JoinSwarm(SwarmGroup swarm)
        {
            group = swarm;
            slot = swarm != null ? swarm.Join() : 0;
        }

        public bool IsEngaged => group == null || holding;

        protected override void Think(float dt)
        {
            if (group != null && !holding) holding = group.TryAcquire();
            if (group != null && !holding)
            {
                Surround(dt);
                return;
            }
            float distance = DistanceToTarget();
            if (distance <= tuning.attackRange && HasLineOfSight())
            {
                FaceTowards(target.transform.position - transform.position, dt);
                if (CanStartAttack) BeginAttack();
                else Halt();
                return;
            }
            MoveTo(target.transform.position, dt);
        }

        void Surround(float dt)
        {
            float angle = (slot * 137.5f + Time.time * 25f) * Mathf.Deg2Rad;
            Vector3 center = target.transform.position;
            Vector3 point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * tuning.surroundRadius;
            MoveTo(point, dt);
            if (DistanceToTarget() < tuning.surroundRadius * 1.3f) FaceTowards(center - transform.position, dt);
        }

        protected override void OnAttackEnded()
        {
            if (group != null && holding) group.Release();
            holding = false;
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            var melee = tuning.melee;
            if ((events & PhaseEvents.EnteredActive) != 0) sweep.Begin();
            if (attack.Phase != AttackPhase.Active && (events & PhaseEvents.EnteredActive) == 0) return;
            float activeTime = melee.timing.active;
            if (activeTime > 0f) agent.Move(transform.forward * (melee.lungeDistance / activeTime * dt));
            sweep.Sweep(transform, Team.Enemy, melee, targetMask);
        }
    }
}
