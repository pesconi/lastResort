using System;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Feedback;
using LastResort.Room;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Enemies
{
    /// <summary>
    /// Chefão do setor 2 (fatia 4.6): o colega do homem original, visto como sombra. Do tamanho do jogador, luta como ele:
    /// sequência curta de golpes, avanço que atravessa a arena, recuo com tiro e esquiva (com teto). A partir da fase 2 diz
    /// "eu seguro aqui": barreiras temporárias fecham parte da arena (<see cref="BossBarriers"/>). Em cada troca de fase
    /// chama o protagonista pelo nome, coberto pelo ruído (<see cref="ProtagonistName"/>). Todo golpe tem aviso no chão e uma
    /// abertura depois. As escolhas moram em <see cref="DuelistPlanner"/> e os números em <see cref="DuelistTuning"/>.
    /// </summary>
    public sealed class DuelistEnemy : BossBrain
    {
        [SerializeField] private DuelistTuning duelist;
        [SerializeField] private LayerMask targetMask;
        [SerializeField] private ProjectilePool projectiles;
        [Tooltip("Reforços deste chefão (menos que os do chefão 1: ele pressiona mais sozinho).")]
        [SerializeField] private BossWaveTuning waves;
        [Header("Avisos (um por golpe)")]
        [SerializeField] private GameObject slashWarning;
        [SerializeField] private GameObject finisherWarning;
        [SerializeField] private GameObject dashWarning;
        [Tooltip("Pai de 3 raios (esquerda, centro, direita): acendem só os do tiro da fase.")]
        [SerializeField] private Transform shotWarning;
        [SerializeField] private GameObject holdWarning;
        [SerializeField] private GameObject phaseFlash;

        readonly MeleeSweep sweep = new MeleeSweep();
        DodgeBudget dodge;
        int comboRemaining, combosSinceShot;
        float comboDeadline, holdReadyAt, dashReadyAt;
        bool charging;
        Vector3 dodgeDirection;

        public DuelistMove Current { get; private set; }
        /// <summary>Clipe de cada movimento para o modelo novo (só leitura): os golpes da sequência alternam ida e volta.</summary>
        public override string StrikeClip => Current switch
        {
            DuelistMove.Slash => comboLength % 2 == 1 ? null : "golpe_volta",
            DuelistMove.Finisher => "final",
            DuelistMove.Dash => "investida",
            DuelistMove.Backshot => "recuo",
            DuelistMove.Hold => "barreira",
            DuelistMove.PhaseChange => "fase",
            DuelistMove.Dodge => DodgeClip(),
            _ => null,
        };

        string DodgeClip()
        {
            float side = Vector3.Dot(dodgeDirection, transform.right);
            return side > 0.4f ? "esquiva_dir" : side < -0.4f ? "esquiva_esq" : "esquiva_tras";
        }
        /// <summary>Está no início (aviso) de um gesto: nenhum dano dele pode sair agora.</summary>
        public bool IsWindingUp => attack.IsRunning && attack.Phase == AttackPhase.Windup;
        public override BossWaveTuning WaveTuning => waves;
        public DuelistTuning Tuning => duelist;
        public int Dodges => dodge.TotalUsed;
        public int HoldsCalled { get; private set; }
        public int HoldsWithoutSpot { get; private set; }
        public int ProjectilesFired { get; private set; }
        public int CombosStarted { get; private set; }
        /// <summary>Maior sequência de golpes que ele fez até agora.</summary>
        public int LongestCombo { get; private set; }
        int comboLength;

        /// <summary>Um gesto começou (fumaça e medição): o gesto, depois de o aviso já estar aceso.</summary>
        public event Action<DuelistMove> MoveStarted;

        protected override void Awake()
        {
            base.Awake();
            phases = new BossPhaseMachine(duelist.phaseThresholds);
            dodge = new DodgeBudget(duelist.hitsToDodge, duelist.dodgeWindow, duelist.dodgeCooldown, duelist.dodgesPerPhase);
            HideWarnings();
        }

        void LateUpdate()
        {
            // O vão da porta fechada é malha navegável: o colega não pode parar nem lutar ali.
            Vector3 p = transform.position;
            if (p.z <= duelist.arenaMaxZ || !agent.enabled || !agent.isOnNavMesh) return;
            p.z = duelist.arenaMaxZ;
            agent.Warp(NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas) && hit.position.z <= duelist.arenaMaxZ + 0.2f ? hit.position : p);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Combatant.Damaged += OnHurt;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Combatant.Damaged -= OnHurt;
        }

        void OnHurt(HitResult result)
        {
            if (!result.killed && result.damageDealt > 0) dodge.RegisterHit(Time.time);
        }

        protected override SoundCue WarningCue => SoundCue.BossWarning;
        protected override float MoveSpeed => duelist.MoveSpeed(phases.Phase);

        protected override float NextCooldown => Current switch
        {
            DuelistMove.PhaseChange => 0.25f,
            DuelistMove.Dodge => 0.1f,
            DuelistMove.Slash => duelist.comboGap,
            _ => duelist.Cooldown(phases.Phase),
        };

        protected override AttackTiming AttackTiming => Current switch
        {
            DuelistMove.PhaseChange => duelist.phaseChange,
            DuelistMove.Slash => duelist.slash.timing,
            DuelistMove.Finisher => duelist.finisher.timing,
            DuelistMove.Dash => duelist.dash.timing,
            DuelistMove.Backshot => duelist.backshotTiming,
            DuelistMove.Hold => duelist.holdTiming,
            _ => duelist.dodgeTiming,
        };

        protected override void Think(float dt)
        {
            if (phases.TryAdvance(HealthFraction))
            {
                comboRemaining = 0;
                Perform(DuelistMove.PhaseChange);
                return;
            }

            if (comboRemaining > 0 && Time.time > comboDeadline) comboRemaining = 0;
            float distance = DistanceToTarget();
            Vector3 toTarget = target.transform.position - transform.position;
            if (!HasLineOfSight())
            {
                MoveTo(target.transform.position, dt);
                return;
            }

            var barriers = BossBarriers.Instance;
            int phase = phases.Phase;
            var situation = new DuelistSituation
            {
                phase = phase,
                distance = distance,
                comboRemaining = comboRemaining,
                dodgeWanted = dodge.Wanted(Time.time, phase),
                holdReady = Time.time >= holdReadyAt && duelist.Barriers(phase) > 0 && barriers != null && barriers.Alive < barriers.Tuning.maxAlive,
                dashReady = Time.time >= dashReadyAt,
                backshotDue = combosSinceShot >= duelist.backshotEveryCombos,
                roll = UnityEngine.Random.value,
            };
            var next = DuelistPlanner.Choose(duelist.Rules, situation);
            if (next == DuelistMove.None || !CanStartAttack)
            {
                if (next == DuelistMove.None && comboRemaining > 0) comboRemaining = 0;
                if (distance > duelist.strikeRange * 0.8f) MoveTo(target.transform.position, dt);
                else
                {
                    Halt();
                    FaceTowards(toTarget, dt);
                }
                return;
            }
            Perform(next);
        }

        void Perform(DuelistMove move)
        {
            Current = move;
            int phase = phases.Phase;
            switch (move)
            {
                case DuelistMove.Slash:
                case DuelistMove.Finisher:
                    if (comboRemaining == 0)
                    {
                        comboRemaining = UnityEngine.Random.Range(duelist.ComboMin(phase), duelist.ComboMax(phase) + 1);
                        combosSinceShot++;
                        CombosStarted++;
                        comboLength = 0;
                    }
                    comboRemaining--;
                    comboLength++;
                    LongestCombo = Mathf.Max(LongestCombo, comboLength);
                    // Um golpe a mais que o planejado nunca sai: o último da sequência é sempre o final, com a abertura.
                    if (comboRemaining == 0) Current = DuelistMove.Finisher;
                    break;
                case DuelistMove.Backshot:
                    combosSinceShot = 0;
                    break;
                case DuelistMove.Dash:
                    dashReadyAt = Time.time + duelist.dashCooldown;
                    break;
                case DuelistMove.Hold:
                    holdReadyAt = Time.time + duelist.holdCooldown;
                    HoldsCalled++;
                    if (BossBarriers.Instance == null || BossBarriers.Instance.Announce(duelist.Barriers(phase)) == 0) HoldsWithoutSpot++;
                    break;
                case DuelistMove.Dodge:
                    comboRemaining = 0;
                    dodge.Used(Time.time);
                    dodgeDirection = PickDodgeDirection();
                    break;
                case DuelistMove.PhaseChange:
                    if (phases.Phase > 0) RaisePhaseStarted();
                    break;
            }
            BeginAttack();
            if (Current == DuelistMove.Backshot) ShowShotLines();
            Show(WarningOf(Current), true);
            MoveStarted?.Invoke(Current);
        }

        /// <summary>Para o lado do alvo, para o lado oposto se a malha não deixa, ou para trás.</summary>
        Vector3 PickDodgeDirection()
        {
            Vector3 toTarget = CombatMath.Flatten(target.transform.position - transform.position).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, toTarget);
            float sign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            Vector3[] options = { side * sign, -side * sign, -toTarget };
            foreach (var option in options)
                if (!NavMesh.Raycast(transform.position, transform.position + option * duelist.dodgeDistance, out _, NavMesh.AllAreas)) return option;
            return -toTarget;
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            if ((events & PhaseEvents.EnteredActive) != 0)
            {
                // O aviso some quando o golpe sai: o que se vê dali em diante é o golpe.
                Show(WarningOf(Current), false);
                if (Current == DuelistMove.Backshot) FireShots();
                sweep.Begin();
                charging = Current == DuelistMove.Dash;
            }

            bool active = attack.Phase == AttackPhase.Active || (events & PhaseEvents.EnteredActive) != 0;
            if (!active) return;
            switch (Current)
            {
                case DuelistMove.Slash:
                    Lunge(duelist.slash.lungeDistance, duelist.slash.timing.active, dt);
                    sweep.Sweep(transform, Team.Enemy, duelist.slash, targetMask);
                    break;
                case DuelistMove.Finisher:
                    Lunge(duelist.finisher.lungeDistance, duelist.finisher.timing.active, dt);
                    sweep.Sweep(transform, Team.Enemy, duelist.finisher, targetMask);
                    break;
                case DuelistMove.Dash:
                    if (!charging) break;
                    Vector3 before = transform.position;
                    float planned = Lunge(duelist.dash.lungeDistance, duelist.dash.timing.active, dt);
                    if ((transform.position - before).magnitude < planned * 0.5f) charging = false; // a borda da malha ou uma barreira
                    if (sweep.Sweep(transform, Team.Enemy, duelist.dash, targetMask) > 0) charging = false;
                    break;
                case DuelistMove.Backshot:
                    Lunge(-duelist.backshotRetreat, duelist.backshotTiming.active, dt);
                    break;
                case DuelistMove.Dodge:
                    if (duelist.dodgeTiming.active > 0f && agent.enabled && agent.isOnNavMesh)
                        agent.Move(dodgeDirection * (duelist.dodgeDistance / duelist.dodgeTiming.active * dt));
                    break;
            }
        }

        /// <summary>Anda na direção do corpo (negativo = para trás); devolve a distância pedida neste quadro.</summary>
        float Lunge(float distance, float seconds, float dt)
        {
            if (seconds <= 0f || distance == 0f) return 0f;
            float step = distance / seconds * dt;
            if (agent.enabled && agent.isOnNavMesh) agent.Move(CombatMath.Flatten(transform.forward) * step);
            return Mathf.Abs(step);
        }

        void FireShots()
        {
            if (projectiles == null) return;
            AudioService.Play(SoundCue.ShooterShot);
            int count = duelist.Shots(phases.Phase);
            Vector3 forward = CombatMath.Flatten(transform.forward);
            Vector3 origin = transform.position + Vector3.up * 1.1f + forward * 0.7f;
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0f : Mathf.Lerp(-duelist.shotSpreadDegrees, duelist.shotSpreadDegrees, i / (count - 1f));
                if (projectiles.Fire(origin, Quaternion.Euler(0f, angle, 0f) * forward, Team.Enemy, duelist.shot, name + " (tiro)")) ProjectilesFired++;
            }
        }

        /// <summary>Acende só os raios do tiro desta fase: um (centro) ou três (leque).</summary>
        void ShowShotLines()
        {
            if (shotWarning == null) return;
            int count = duelist.Shots(phases.Phase);
            for (int i = 0; i < shotWarning.childCount; i++)
                shotWarning.GetChild(i).gameObject.SetActive(count > 1 || i == 1);
        }

        protected override void OnAttackEnded()
        {
            comboDeadline = Time.time + 1.2f;
            HideWarnings();
            Current = DuelistMove.None;
        }

        GameObject WarningOf(DuelistMove move) => move switch
        {
            DuelistMove.PhaseChange => phaseFlash,
            DuelistMove.Slash => slashWarning,
            DuelistMove.Finisher => finisherWarning,
            DuelistMove.Dash => dashWarning,
            DuelistMove.Backshot => shotWarning != null ? shotWarning.gameObject : null,
            DuelistMove.Hold => holdWarning,
            _ => null,
        };

        void HideWarnings()
        {
            Show(slashWarning, false);
            Show(finisherWarning, false);
            Show(dashWarning, false);
            Show(shotWarning != null ? shotWarning.gameObject : null, false);
            Show(holdWarning, false);
            Show(phaseFlash, false);
        }

        static void Show(GameObject visual, bool on)
        {
            if (visual != null && visual.activeSelf != on) visual.SetActive(on);
        }
    }
}
