using System;
using System.Collections.Generic;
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
    /// Chefão do setor 3 (fatia 4.9): o comandante da arca, visto como uma sombra alta que manca. Três golpes: o leque curto
    /// de perto, a <b>varredura</b> (um facho que gira pelo leque marcado, barrado pelos obstáculos; na fase 3 ele volta) e a
    /// <b>ordem de fogo</b> (marcas no chão que explodem uma a uma). O aviso tem a forma exata da área do golpe. Depois da
    /// varredura e da ordem ele se curva sobre a perna ruim: é a abertura. Durante a luta o rosto das memórias aparece em
    /// lampejos. As escolhas moram em <see cref="CommanderPlanner"/> e os números em <see cref="CommanderTuning"/>.
    /// </summary>
    public sealed class CommanderEnemy : BossBrain
    {
        const int FanSegments = 36;
        const float TargetRadius = 0.4f;
        const float FanHeight = 0.05f;
        const float SightHeight = 0.7f;

        [SerializeField] private CommanderTuning commander;
        [Tooltip("Reforços deste chefão (a mistura do setor 3, sem Atirador).")]
        [SerializeField] private BossWaveTuning waves;
        [Header("Avisos")]
        [SerializeField] private MeshFilter strikeWarning;
        [SerializeField] private MeshFilter sweepWarning;
        [Tooltip("O facho: parado na ponta de saída durante o aviso, girando durante o golpe.")]
        [SerializeField] private Transform beam;
        [SerializeField] private GameObject orderWarning;
        [SerializeField] private GameObject phaseFlash;
        [Tooltip("Molde da marca da ordem de fogo (anel, miolo e estouro).")]
        [SerializeField] private Transform markTemplate;

        sealed class Mark
        {
            public Transform root, fill;
            public float age;
            public bool exploded;
        }

        readonly List<Mark> marks = new List<Mark>();
        float sweepReadyAt, orderReadyAt, nextFlash, orderClock, sweepClock, previousAngle;
        int strikesInARow, direction = 1, dropped;
        bool returnPending, returning, sweepHit;
        LimpGait gait;
        FaceFlash face;
        Renderer head;

        public CommanderMove Current { get; private set; }
        public override BossWaveTuning WaveTuning => waves;
        public CommanderTuning Tuning => commander;
        /// <summary>Está no aviso de um gesto: nenhum dano dele pode sair agora (as marcas já caídas têm o próprio aviso).</summary>
        public bool IsWarning => attack.IsRunning && attack.Phase == AttackPhase.Windup;
        /// <summary>Está na abertura de um golpe.</summary>
        public bool IsOpen => attack.IsRunning && attack.Phase == AttackPhase.Recovery;
        /// <summary>Para onde o facho da varredura aponta, em graus a partir da frente dele (no aviso, de onde ele vai partir).</summary>
        public float SweepAngle { get; private set; }
        /// <summary>Clipe do gesto em curso no modelo; o golpe da muleta é o clipe comum.</summary>
        public override string StrikeClip => Current switch
        {
            CommanderMove.Sweep => direction > 0f ? "varredura" : "varredura_esq",
            CommanderMove.Order => "ordem",
            CommanderMove.PhaseChange => "fase",
            _ => null,
        };
        public int MarksAlive => marks.Count;
        public int MarksDropped { get; private set; }
        /// <summary>Marcas que explodiram antes do atraso inteiro (nunca deve acontecer).</summary>
        public int MarksEarly { get; private set; }
        public int Sweeps { get; private set; }
        public int ReturnSweeps { get; private set; }
        public int FaceFlashes { get; private set; }
        public bool FaceShowing => face != null && face.Active;
        /// <summary>Menor alcance do último leque de varredura (menor que o raio = um obstáculo o corta).</summary>
        public float LastSweepReachMin { get; private set; }

        /// <summary>Um gesto começou (fumaça e capturas): o gesto, depois de o aviso já estar aceso.</summary>
        public event Action<CommanderMove> MoveStarted;

        protected override void Awake()
        {
            base.Awake();
            phases = new BossPhaseMachine(commander.phaseThresholds);
            gait = GetComponent<LimpGait>();
            var found = transform.Find("Visual/Cabeca");
            head = found != null ? found.GetComponent<Renderer>() : null;
            face = GetComponent<FaceFlash>();
            if (face == null) face = gameObject.AddComponent<FaceFlash>();
            nextFlash = Time.time + commander.flashFirstDelay;
            sweepReadyAt = Time.time + 2f;
            orderReadyAt = Time.time + 4f;
            HideWarnings();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            ClearMarks();
        }

        protected override SoundCue WarningCue => SoundCue.BossWarning;
        protected override float MoveSpeed => commander.MoveSpeed(phases.Phase) * (gait != null ? LimpCurve.Speed(gait.Cycle) : 1f);

        protected override float NextCooldown => Current switch
        {
            CommanderMove.PhaseChange => 0.25f,
            CommanderMove.Sweep when returnPending => 0f,
            _ => commander.Cooldown(phases.Phase),
        };

        protected override AttackTiming AttackTiming => Current switch
        {
            CommanderMove.PhaseChange => commander.phaseChange,
            CommanderMove.Strike => commander.strikeTiming,
            CommanderMove.Sweep => commander.SweepTiming(phases.Phase, returning, returnPending),
            _ => commander.OrderTiming(phases.Phase),
        };

        protected override void Think(float dt)
        {
            if (phases.TryAdvance(HealthFraction))
            {
                returnPending = false;
                Perform(CommanderMove.PhaseChange);
                return;
            }

            float distance = DistanceToTarget();
            if (!returnPending && !HasLineOfSight())
            {
                MoveTo(target.transform.position, dt);
                return;
            }

            var next = CommanderPlanner.Choose(commander.Rules, new CommanderSituation
            {
                phase = phases.Phase,
                distance = distance,
                sweepReady = Time.time >= sweepReadyAt,
                orderReady = Time.time >= orderReadyAt && marks.Count == 0,
                returnSweep = returnPending,
                strikesInARow = strikesInARow,
            });
            if (next == CommanderMove.None || !CanStartAttack)
            {
                if (distance > commander.strikeRange * 0.8f) MoveTo(target.transform.position, dt);
                else
                {
                    Halt();
                    FaceTowards(target.transform.position - transform.position, dt);
                }
                return;
            }
            Perform(next);
        }

        void Perform(CommanderMove move)
        {
            Current = move;
            int phase = phases.Phase;
            if (move == CommanderMove.Strike) strikesInARow++;
            else if (move == CommanderMove.Sweep) strikesInARow = 0;
            switch (move)
            {
                case CommanderMove.Sweep:
                    returning = returnPending;
                    returnPending = !returning && commander.Returns(phase);
                    direction = returning ? -direction : UnityEngine.Random.value < 0.5f ? -1 : 1;
                    sweepReadyAt = Time.time + commander.sweepCooldown;
                    sweepHit = false;
                    Sweeps++;
                    if (returning) ReturnSweeps++;
                    break;
                case CommanderMove.Order:
                    orderReadyAt = Time.time + commander.OrderCooldown(phase);
                    dropped = 0;
                    orderClock = 0f;
                    break;
                case CommanderMove.PhaseChange:
                    if (phase > 0) RaisePhaseStarted();
                    break;
            }
            BeginAttack();
            face.Cancel(); // o rosto nunca aparece junto do começo de um aviso
            switch (move)
            {
                case CommanderMove.Strike:
                    Show(strikeWarning.gameObject, true);
                    BuildFan(strikeWarning, commander.strikeArc, commander.strikeRadius, false);
                    break;
                case CommanderMove.Sweep:
                    Show(sweepWarning.gameObject, true);
                    Show(beam.gameObject, true);
                    DrawSweepWarning();
                    break;
                case CommanderMove.Order:
                    Show(orderWarning, true);
                    break;
                case CommanderMove.PhaseChange:
                    Show(phaseFlash, true);
                    break;
            }
            MoveStarted?.Invoke(move);
        }

        void LateUpdate()
        {
            if (self.IsDead) return;
            // O vão da porta fechada é malha navegável: o comandante não pode parar nem lutar ali.
            Vector3 p = transform.position;
            if (p.z > commander.arenaMaxZ && agent.enabled && agent.isOnNavMesh)
            {
                p.z = commander.arenaMaxZ;
                agent.Warp(NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas) && hit.position.z <= commander.arenaMaxZ + 0.2f ? hit.position : p);
            }

            if (gait != null) gait.Slumped = IsOpen && !returnPending && (Current == CommanderMove.Sweep || Current == CommanderMove.Order);
            if (IsWarning && Current == CommanderMove.Sweep) DrawSweepWarning(); // acompanha enquanto ele ainda mira
            TickMarks(Time.deltaTime);
            TickFace();
        }

        void TickFace()
        {
            if (head == null || Time.time < nextFlash || face.Active || IsWarning) return;
            if (!face.Begin(head, FaceArt.Neutral(), commander.flashSeconds)) return;
            FaceFlashes++;
            nextFlash = Time.time + UnityEngine.Random.Range(commander.flashGapMin, commander.flashGapMax);
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            if ((events & PhaseEvents.EnteredActive) != 0)
            {
                // O aviso some quando o golpe sai: o que se vê dali em diante é o golpe.
                Show(strikeWarning.gameObject, false);
                Show(sweepWarning.gameObject, false);
                Show(orderWarning, false);
                Show(phaseFlash, false);
                if (Current == CommanderMove.Strike) StrikeHit();
                if (Current == CommanderMove.Sweep)
                {
                    sweepClock = 0f;
                    previousAngle = SweepMath.AngleAt(0f, commander.SweepArc(phases.Phase), direction);
                    AudioService.Play(SoundCue.ShooterShot);
                }
            }

            if (Current == CommanderMove.Sweep && attack.Phase == AttackPhase.Recovery && beam.gameObject.activeSelf)
            {
                SweepTo(1f); // o facho termina o percurso antes de apagar
                Show(beam.gameObject, false);
            }
            bool active = attack.Phase == AttackPhase.Active || (events & PhaseEvents.EnteredActive) != 0;
            if (!active) return;
            if (Current == CommanderMove.Sweep)
            {
                sweepClock += dt;
                SweepTo(sweepClock / commander.SweepSeconds(phases.Phase));
            }
            else if (Current == CommanderMove.Order)
            {
                int due = StrikeSchedule.Due(orderClock, commander.strikeInterval, commander.Strikes(phases.Phase));
                for (; dropped < due; dropped++) DropMark();
                orderClock += dt;
            }
        }

        // ------------------------------------------------------------ Leques

        /// <summary>Distância que o golpe alcança numa direção: o raio inteiro ou até o primeiro obstáculo.</summary>
        float ReachTowards(float localAngle, float radius)
        {
            Vector3 way = Quaternion.Euler(0f, localAngle, 0f) * CombatMath.Flatten(transform.forward);
            // Abaixo do topo das paredes (1 m): sem isto o leque atravessa as baixas, do lado da câmera.
            Vector3 eye = transform.position + Vector3.up * SightHeight;
            return Physics.Raycast(eye, way, out var hit, radius, sightBlockers, QueryTriggerInteraction.Ignore) ? hit.distance : radius;
        }

        void BuildFan(MeshFilter fan, float arc, float radius, bool blocked)
        {
            var mesh = fan.mesh;
            var vertices = new Vector3[FanSegments + 2];
            var triangles = new int[FanSegments * 3];
            float min = radius;
            for (int i = 0; i <= FanSegments; i++)
            {
                float angle = -arc * 0.5f + arc * i / FanSegments;
                float reach = blocked ? ReachTowards(angle, radius) : radius;
                min = Mathf.Min(min, reach);
                float a = angle * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(a) * reach, 0f, Mathf.Cos(a) * reach);
            }
            for (int i = 0; i < FanSegments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            if (blocked) LastSweepReachMin = min;
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            fan.transform.localPosition = Vector3.up * FanHeight;
        }

        void DrawSweepWarning()
        {
            float arc = commander.SweepArc(phases.Phase);
            BuildFan(sweepWarning, arc, commander.sweepRadius, true);
            PlaceBeam(SweepMath.AngleAt(0f, arc, direction));
        }

        void PlaceBeam(float angle)
        {
            SweepAngle = angle;
            float reach = ReachTowards(angle, commander.sweepRadius);
            var turn = Quaternion.Euler(0f, angle, 0f);
            beam.localRotation = turn;
            beam.localPosition = turn * new Vector3(0f, 0f, reach * 0.5f) + Vector3.up * 0.9f;
            beam.localScale = new Vector3(commander.beamHalfWidth * 2f, 0.12f, reach);
        }

        void SweepTo(float progress)
        {
            float angle = SweepMath.AngleAt(progress, commander.SweepArc(phases.Phase), direction);
            PlaceBeam(angle);
            float from = previousAngle;
            previousAngle = angle;
            if (sweepHit || target == null || target.IsDead) return;
            Vector3 toTarget = CombatMath.Flatten(target.transform.position - transform.position);
            float distance = DistanceToTarget();
            float at = Vector3.SignedAngle(CombatMath.Flatten(transform.forward), toTarget, Vector3.up);
            if (!SweepMath.Crosses(from, angle, at, SweepMath.HalfWidth(TargetRadius + commander.beamHalfWidth, distance))) return;
            if (distance - TargetRadius > ReachTowards(at, commander.sweepRadius)) return;
            // Barrado pela esquiva não conta: se ainda estiver no facho quando ela acabar, leva.
            if (target.ReceiveHit(new HitInfo(Team.Enemy, commander.sweepDamage, toTarget, commander.sweepKnockback, name + " (varredura)")))
                sweepHit = true;
        }

        void StrikeHit()
        {
            if (target == null || target.IsDead) return;
            Vector3 toTarget = target.transform.position - transform.position;
            if (DistanceToTarget() > commander.strikeRadius || !CombatMath.IsInsideArc(transform.forward, toTarget, commander.strikeArc)) return;
            target.ReceiveHit(new HitInfo(Team.Enemy, commander.strikeDamage, CombatMath.Flatten(toTarget), commander.strikeKnockback, name));
        }

        // ------------------------------------------------------------ Ordem de fogo

        void DropMark()
        {
            if (markTemplate == null || target == null) return;
            Vector3 at = target.transform.position;
            at.z = Mathf.Min(at.z, commander.arenaMaxZ);
            if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
            var root = Instantiate(markTemplate, new Vector3(at.x, 0.06f, at.z), Quaternion.identity);
            root.gameObject.SetActive(true);
            var mark = new Mark { root = root, fill = root.Find("Miolo") };
            SetFill(mark, 0f);
            marks.Add(mark);
            MarksDropped++;
            AudioService.Play(SoundCue.GuardWarning);
        }

        void SetFill(Mark mark, float amount)
        {
            if (mark.fill == null) return;
            float d = Mathf.Max(0.05f, Mathf.Clamp01(amount)) * commander.markRadius * 2f;
            mark.fill.localScale = new Vector3(d, 0.012f, d);
        }

        void TickMarks(float dt)
        {
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var mark = marks[i];
                mark.age += dt;
                if (!mark.exploded)
                {
                    SetFill(mark, mark.age / commander.markDelay);
                    if (mark.age < commander.markDelay) continue;
                    Explode(mark);
                }
                else if (mark.age >= commander.markDelay + 0.18f)
                {
                    Destroy(mark.root.gameObject);
                    marks.RemoveAt(i);
                }
            }
        }

        void Explode(Mark mark)
        {
            mark.exploded = true;
            if (mark.age < commander.markDelay) MarksEarly++;
            SetFill(mark, 1f);
            var burst = mark.root.Find("Estouro");
            if (burst != null) burst.gameObject.SetActive(true);
            AudioService.Play(SoundCue.GuardLand);
            if (target == null || target.IsDead) return;
            Vector3 away = target.transform.position - mark.root.position;
            away.y = 0f;
            if (away.magnitude > commander.markRadius) return;
            target.ReceiveHit(new HitInfo(Team.Enemy, commander.markDamage, away.normalized, 4f, name + " (ordem de fogo)"));
        }

        void ClearMarks()
        {
            foreach (var mark in marks) if (mark.root != null) Destroy(mark.root.gameObject);
            marks.Clear();
        }

        protected override void OnAttackEnded()
        {
            HideWarnings();
            if (self.IsDead)
            {
                returnPending = false;
                ClearMarks();
                face.Cancel();
                if (gait != null) gait.Slumped = true;
            }
            Current = CommanderMove.None;
        }

        void HideWarnings()
        {
            Show(strikeWarning != null ? strikeWarning.gameObject : null, false);
            Show(sweepWarning != null ? sweepWarning.gameObject : null, false);
            Show(beam != null ? beam.gameObject : null, false);
            Show(orderWarning, false);
            Show(phaseFlash, false);
        }

        static void Show(GameObject visual, bool on)
        {
            if (visual != null && visual.activeSelf != on) visual.SetActive(on);
        }
    }
}
