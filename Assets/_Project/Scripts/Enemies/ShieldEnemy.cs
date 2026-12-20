using LastResort.Combat;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Escudeiro (4.4): anda devagar com o escudo à frente e gira devagar. Golpes que chegam pela frente (arco do
    /// <c>EnemyTuning.blockArcDegrees</c>) são barrados sem dano, com som e clarão próprios; pelo lado, por trás ou com a
    /// guarda aberta eles acertam normalmente. A guarda abre na recuperação do golpe com o escudo, e é a segunda
    /// forma de vencê-lo (a primeira é dar a volta com a esquiva).
    /// </summary>
    public sealed class ShieldEnemy : EnemyBrain, IHitGuard
    {
        [SerializeField] private LayerMask targetMask;
        [Tooltip("Escudo na silhueta: pisca ao barrar um golpe.")]
        [SerializeField] private Renderer shieldRenderer;

        const float FlashTime = 0.15f;
        readonly MeleeSweep sweep = new MeleeSweep();
        MaterialPropertyBlock block;
        float flashLeft;

        protected override AttackTiming AttackTiming => tuning.melee.timing;
        protected override SoundCue WarningCue => SoundCue.ShieldWarning;

        /// <summary>A guarda fica aberta durante a recuperação do golpe com o escudo.</summary>
        public bool GuardOpen => attack.IsRunning && attack.Phase == AttackPhase.Recovery;

        public bool Blocks(in HitInfo hit) =>
            !self.IsDead && ShieldGuard.Blocks(transform.forward, hit.direction, tuning.blockArcDegrees, GuardOpen);

        protected override void Awake()
        {
            base.Awake();
            self.Guard = this;
            self.Blocked += OnBlocked;
        }

        void OnDestroy()
        {
            if (self != null) self.Blocked -= OnBlocked;
        }

        void OnBlocked(HitInfo hit)
        {
            Feedback.AudioService.Play(SoundCue.ShieldBlock);
            flashLeft = FlashTime;
            SetFlash(1f);
        }

        void LateUpdate()
        {
            if (flashLeft <= 0f) return;
            flashLeft -= Time.deltaTime;
            if (flashLeft <= 0f) SetFlash(0f);
        }

        void SetFlash(float amount)
        {
            if (shieldRenderer == null) return;
            block ??= new MaterialPropertyBlock();
            shieldRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", Color.Lerp(new Color(0.35f, 0.38f, 0.42f), Color.white, amount));
            shieldRenderer.SetPropertyBlock(block);
        }

        protected override void Think(float dt)
        {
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
