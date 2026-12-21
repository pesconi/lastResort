using LastResort.Combat;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Civil armado (4.4): fraco, com arma improvisada. Antes de atacar às vezes hesita: para ou recua por um instante.
    /// Sem texto nem explicação; a hesitação é só comportamento (números em <c>EnemyTuning</c>).
    /// </summary>
    public sealed class CivilianEnemy : EnemyBrain
    {
        [SerializeField] private LayerMask targetMask;

        readonly MeleeSweep sweep = new MeleeSweep();
        bool decided;
        float hesitateLeft;
        HesitationKind kind;

        protected override AttackTiming AttackTiming => tuning.melee.timing;
        protected override SoundCue WarningCue => SoundCue.CivilianWarning;

        public HesitationKind CurrentHesitation => hesitateLeft > 0f ? kind : HesitationKind.None;
        public override bool IsHesitating => hesitateLeft > 0f;

        protected override void Think(float dt)
        {
            Vector3 toTarget = target.transform.position - transform.position;
            if (hesitateLeft > 0f)
            {
                hesitateLeft -= dt;
                if (kind == HesitationKind.Retreat && TryRetreat(toTarget, dt)) return;
                Halt();
                FaceTowards(toTarget, dt);
                return;
            }
            float distance = DistanceToTarget();
            if (distance <= tuning.attackRange && HasLineOfSight())
            {
                FaceTowards(toTarget, dt);
                if (!CanStartAttack) { Halt(); return; }
                if (!decided)
                {
                    decided = true;
                    kind = Hesitation.Roll(Random.value, Random.value, tuning.hesitateChance, tuning.hesitateRetreatShare);
                    if (kind != HesitationKind.None)
                    {
                        hesitateLeft = Random.Range(tuning.hesitateMin, Mathf.Max(tuning.hesitateMin, tuning.hesitateMax));
                        return;
                    }
                }
                decided = false;
                BeginAttack();
                return;
            }
            MoveTo(target.transform.position, dt);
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
