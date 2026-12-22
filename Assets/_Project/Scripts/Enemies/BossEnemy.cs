using System.Collections.Generic;
using LastResort.Feedback;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Chefão do setor 1: o chefe de segurança no traje pesado. Três fases guiadas pela vida (<see cref="BossPhaseMachine"/>);
    /// cada troca é uma pausa com o corpo piscando. Fase 1: soco de perto e investida de longe. Fase 2: entra o pisão,
    /// uma onda em volta dele. Fase 3: entram as rajadas dos ombros e a pausa entre golpes encurta.
    /// Todo golpe tem um aviso no chão durante o início; o corpo só cede a trancos na recuperação.
    /// </summary>
    public sealed class BossEnemy : BossBrain
    {
        public enum Move { None, PhaseChange, Punch, Charge, Stomp, Burst }

        [SerializeField] private BossTuning boss;
        [SerializeField] private LayerMask targetMask;
        [SerializeField] private ProjectilePool projectiles;
#pragma warning disable CS0414 // Bocas dos lançadores: só enfeite desde a 3.7d (o tiro sai das linhas do aviso).
        [SerializeField] private Transform[] muzzles = new Transform[0];
#pragma warning restore CS0414
        [Tooltip("Formações de tiro por fase (3.7d). Sem ele, o tiro de longe é o leque de BossTuning.")]
        [SerializeField] private BossPatternTuning patterns;
        [Tooltip("Uma linha do aviso da rajada; o chefe a copia para ter uma linha por disparo.")]
        [SerializeField] private Transform burstRay;
        [Header("Avisos (um por golpe)")]
        [SerializeField] private GameObject punchWarning;
        [SerializeField] private GameObject chargeWarning;
        [SerializeField] private GameObject stompWarning;
        [SerializeField] private GameObject burstWarning;
        [SerializeField] private GameObject phaseFlash;

        readonly MeleeSweep sweep = new MeleeSweep();
        int moveCount;
        bool charging;

        // Rajada: a formação sorteada no início do ataque. O aviso e o tiro usam esta mesma lista.
        readonly List<Shot> volley = new List<Shot>(32);
        readonly List<Transform> rays = new List<Transform>(32);
        PatternSpec volleySpec;
        int volleyPhase = -1, volleyInPhase;
        // Saídas seguintes da mesma formação, nas linhas e na pose do primeiro disparo.
        int wavesLeft;
        float waveTimer;
        Vector3 firePosition;
        float fireYaw;
        ProjectileData fireData;

        /// <summary>O chefão vivo na sala (para a barra de vida); nulo sem chefão.</summary>
        public static BossEnemy Active { get; private set; }

        public Move Current { get; private set; }
        /// <summary>Clipe de cada golpe para o modelo novo (só leitura; o soco é o golpe comum).</summary>
        public override string StrikeClip => Current switch
        {
            Move.Charge => "investida",
            Move.Stomp => "pisao",
            Move.Burst => "tiro",
            Move.PhaseChange => "fase",
            _ => null,
        };

        /// <summary>A formação do ataque de longe em curso (ou do último).</summary>
        public PatternSpec VolleySpec => volleySpec;
        /// <summary>Disparos da formação em curso, por saída.</summary>
        public int VolleyShots => volley.Count;
        /// <summary>Linhas do aviso acesas agora.</summary>
        public int WarningLines { get; private set; }
        /// <summary>Formações disparadas até agora.</summary>
        public int VolleysFired { get; private set; }
        /// <summary>Vezes em que o aviso não bateu com o tiro (quantidade, direção ou origem). Tem de ficar em 0.</summary>
        public int WarningMismatches { get; private set; }
        /// <summary>Formações disparadas sem brecha suficiente. Tem de ficar em 0.</summary>
        public int GaplessVolleys { get; private set; }
        /// <summary>Maior brecha da última formação, em metros.</summary>
        public float LastGapMeters { get; private set; }
        /// <summary>Projéteis lançados (todas as saídas, menos os recusados pelo teto do pool).</summary>
        public int ProjectilesFired { get; private set; }
        public float MinGapMeters => patterns != null ? patterns.minGapMeters : 1.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = null;

        protected override void Awake()
        {
            base.Awake();
            phases = new BossPhaseMachine(boss.phaseThresholds);
            if (burstRay != null) rays.Add(burstRay);
            HideWarnings();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Active = this;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Active == this) Active = null;
        }

        protected override SoundCue WarningCue => SoundCue.BossWarning;
        protected override float MoveSpeed => boss.MoveSpeed(phases.Phase);
        protected override float NextCooldown => Current == Move.PhaseChange ? 0.25f : boss.Cooldown(phases.Phase);

        protected override AttackTiming AttackTiming => Current switch
        {
            Move.PhaseChange => boss.phaseChange,
            Move.Punch => boss.punch.timing,
            Move.Charge => boss.charge.timing,
            Move.Stomp => boss.stomp.timing,
            _ => boss.burstTiming,
        };

        protected override void Think(float dt)
        {
            // Troca de fase tem prioridade e não espera a pausa entre golpes.
            if (phases.TryAdvance(HealthFraction))
            {
                Perform(Move.PhaseChange);
                return;
            }

            float distance = DistanceToTarget();
            Vector3 toTarget = target.transform.position - transform.position;
            if (!HasLineOfSight())
            {
                MoveTo(target.transform.position, dt);
                return;
            }

            Move next = Choose(distance);
            if (next == Move.None || !CanStartAttack)
            {
                if (distance > boss.punchRange * 0.8f) MoveTo(target.transform.position, dt);
                else
                {
                    Halt();
                    FaceTowards(toTarget, dt);
                }
                return;
            }
            Perform(next);
        }

        /// <summary>O golpe para esta distância, alternando os da fase para o padrão ficar legível e variado.</summary>
        Move Choose(float distance)
        {
            int phase = phases.Phase;
            bool alternate = moveCount % 2 == 1;
            if (phase >= boss.stompFromPhase && distance <= boss.stompRange && alternate) return Move.Stomp;
            if (distance <= boss.punchRange) return Move.Punch;
            if (distance >= boss.chargeMinDistance)
                return phase >= boss.burstFromPhase && !alternate ? Move.Burst : Move.Charge;
            return Move.None;
        }

        void Perform(Move move)
        {
            Current = move;
            moveCount++;
            BeginAttack();
            if (move == Move.Burst) PrepareVolley();
            Show(WarningOf(move), true);
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            if ((events & PhaseEvents.EnteredActive) != 0)
            {
                // O aviso some quando o golpe sai: o que se vê dali em diante é o golpe.
                if (Current == Move.Burst) FireBurst();
                Show(WarningOf(Current), false);
                sweep.Begin();
                charging = Current == Move.Charge;
            }

            bool active = attack.Phase == AttackPhase.Active || (events & PhaseEvents.EnteredActive) != 0;
            if (!active) return;
            switch (Current)
            {
                case Move.Punch:
                    Lunge(boss.punch, dt);
                    sweep.Sweep(transform, Team.Enemy, boss.punch, targetMask);
                    break;
                case Move.Charge:
                    // Como o Aríete: a investida para no primeiro acerto ou na borda da malha.
                    if (!charging) break;
                    Vector3 before = transform.position;
                    float planned = Lunge(boss.charge, dt);
                    if ((transform.position - before).magnitude < planned * 0.5f) charging = false;
                    if (sweep.Sweep(transform, Team.Enemy, boss.charge, targetMask) > 0) charging = false;
                    break;
                case Move.Stomp:
                    sweep.Sweep(transform, Team.Enemy, boss.stomp, targetMask);
                    break;
            }
        }

        /// <summary>Avança na direção do golpe; devolve a distância pedida neste quadro.</summary>
        float Lunge(in MeleeAttackData data, float dt)
        {
            if (data.timing.active <= 0f || data.lungeDistance <= 0f) return 0f;
            float step = data.lungeDistance / data.timing.active * dt;
            agent.Move(CombatMath.Flatten(transform.forward) * step);
            return step;
        }

        /// <summary>
        /// Escolhe a formação da fase (em rodízio), sorteia a brecha e acende uma linha de aviso por disparo, saindo de
        /// onde o projétil sai e na direção em que ele vai. O aviso é filho do chefe: se ele girar até o disparo, gira junto.
        /// </summary>
        void PrepareVolley()
        {
            int phase = phases.Phase;
            if (phase != volleyPhase) { volleyPhase = phase; volleyInPhase = 0; }
            var list = patterns != null ? patterns.Patterns(phase) : null;
            volleySpec = list != null && list.Length > 0
                ? list[volleyInPhase % list.Length]
                : PatternSpec.Fan(boss.BurstCount(phase), boss.burstSpreadDegrees);
            volleyInPhase++;
            BulletPattern.Build(volleySpec, Random.value, volley);
            LastGapMeters = BulletPattern.LargestGap(volleySpec, volley, patterns != null ? patterns.referenceDistance : 4f);
            ShowVolleyWarning();
        }

        void ShowVolleyWarning()
        {
            WarningLines = 0;
            if (burstRay == null) return;
            float length = patterns != null ? patterns.warningLength : 6f;
            while (rays.Count < volley.Count) rays.Add(Instantiate(burstRay, burstRay.parent));
            for (int i = 0; i < rays.Count; i++)
            {
                bool on = i < volley.Count;
                if (rays[i].gameObject.activeSelf != on) rays[i].gameObject.SetActive(on);
                if (!on) continue;
                BulletPattern.WarningLine(volley[i], transform.position, transform.eulerAngles.y, length, out Vector3 center, out Quaternion rotation);
                rays[i].SetPositionAndRotation(center, rotation);
                Vector3 parentScale = rays[i].parent != null ? rays[i].parent.lossyScale : Vector3.one;
                rays[i].localScale = new Vector3(0.12f / parentScale.x, 0.01f / parentScale.y, length / parentScale.z);
                WarningLines++;
            }
        }

        /// <summary>Primeira saída da formação, na pose de agora; as seguintes saem nas mesmas linhas (<see cref="LateUpdate"/>).</summary>
        void FireBurst()
        {
            if (projectiles == null) return;
            AudioService.Play(SoundCue.ShooterShot);
            firePosition = transform.position;
            fireYaw = transform.eulerAngles.y;
            fireData = boss.burst;
            float speed = volleySpec.Speed;
            fireData.speed = boss.burst.speed * speed;
            fireData.lifetime = boss.burst.lifetime / speed;

            CheckWarning();
            if (!BulletPattern.HasGap(volleySpec, volley, patterns != null ? patterns.referenceDistance : 4f, MinGapMeters, boss.burst.radius))
                GaplessVolleys++;
            VolleysFired++;
            FireWave();
            wavesLeft = volleySpec.Waves - 1;
            waveTimer = volleySpec.waveInterval;
        }

        void FireWave()
        {
            float height = patterns != null ? patterns.muzzleHeight : 1.2f;
            for (int i = 0; i < volley.Count; i++)
            {
                BulletPattern.ToWorld(volley[i], firePosition, fireYaw, height, out Vector3 origin, out Vector3 direction);
                if (projectiles.Fire(origin, direction, Team.Enemy, fireData, name + " (rajada)")) ProjectilesFired++;
            }
        }

        /// <summary>Confere, no instante do disparo, que cada linha acesa do aviso sai de onde o tiro sai e aponta para onde ele vai.</summary>
        void CheckWarning()
        {
            if (burstRay == null) return;
            bool ok = WarningLines == volley.Count;
            float height = patterns != null ? patterns.muzzleHeight : 1.2f;
            float length = patterns != null ? patterns.warningLength : 6f;
            for (int i = 0; ok && i < volley.Count; i++)
            {
                BulletPattern.ToWorld(volley[i], firePosition, fireYaw, height, out Vector3 origin, out Vector3 direction);
                var ray = rays[i];
                Vector3 start = ray.position - ray.forward * (length * 0.5f);
                ok = ray.gameObject.activeSelf
                     && Vector3.Angle(CombatMath.Flatten(ray.forward), CombatMath.Flatten(direction)) < 1f
                     && new Vector2(start.x - origin.x, start.z - origin.z).magnitude < 0.05f;
            }
            if (!ok) WarningMismatches++;
        }

        void LateUpdate()
        {
            if (wavesLeft <= 0) return;
            if (Combatant.IsDead || projectiles == null) { wavesLeft = 0; return; }
            waveTimer -= Time.deltaTime;
            if (waveTimer > 0f) return;
            FireWave();
            wavesLeft--;
            waveTimer += volleySpec.waveInterval;
        }

        protected override void OnAttackEnded()
        {
            HideWarnings();
            Current = Move.None;
        }

        GameObject WarningOf(Move move) => move switch
        {
            Move.PhaseChange => phaseFlash,
            Move.Punch => punchWarning,
            Move.Charge => chargeWarning,
            Move.Stomp => stompWarning,
            Move.Burst => burstWarning,
            _ => null,
        };

        void HideWarnings()
        {
            Show(punchWarning, false);
            Show(chargeWarning, false);
            Show(stompWarning, false);
            Show(burstWarning, false);
            Show(phaseFlash, false);
        }

        static void Show(GameObject visual, bool on)
        {
            if (visual != null && visual.activeSelf != on) visual.SetActive(on);
        }
    }
}
