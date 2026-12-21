using LastResort.Feedback;
using LastResort.Enemies;
using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Player
{
    /// <summary>
    /// Protagonista em vista de cima: anda relativo à câmera, mira com o mouse (ou analógico direito,
    /// caindo na direção do movimento), esquiva com invulnerabilidade curta e ataca corpo a corpo
    /// com início, impacto e recuperação.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Combatant))]
    public sealed class PlayerController : MonoBehaviour
    {
        enum State { Free, Attacking, Dodging, Staggered, Dead }

        const float GroundStick = -2f;
        const int SeparationPasses = 2;

        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Camera viewCamera;
        [Tooltip("Mostrado só durante a janela de impacto do golpe.")]
        [SerializeField] private GameObject swingVisual;
        [SerializeField] private LayerMask enemyMask;

        CharacterController body;
        Combatant combatant;
        readonly ActionTimeline attack = new ActionTimeline();
        readonly DodgeState dodge = new DodgeState();
        readonly MeleeSweep sweep = new MeleeSweep();
        // Fusões (4.3d)
        readonly FusionState fusions = new FusionState();
        readonly MeleeSweep ecoSweep = new MeleeSweep();
        readonly MeleeSweep ghostSweep = new MeleeSweep();
        readonly Collider[] pulseBuffer = new Collider[24];
        // Arma em uso e golpe da vez na sequência dela.
        WeaponLoadout loadout;
        int strike;
        int nextStrike;
        float sequenceLeft;
        float strikeMultiplier = 1f;
        int hitsThisSwing;
        // Arma simples: quanto ainda aguenta e a arma a que ele volta quando ela quebra.
        WeaponWear wear;
        WeaponData ownWeapon;
        bool wornThisSwing;
        bool ceifaDone, ecoPending;
        float ecoLeft;
        bool revidePending;
        Vector3 revideFrom;
        int pendingSlams;
        KnockbackMotion knockback;
        FloorGuard floorGuard;
        SwingArc swingArc;
        State state;
        float staggerLeft;
        Vector3 facing = Vector3.forward;
        Vector3 dodgeDirection;

        public Combatant Combatant => combatant;
        /// <summary>Estado das fusões da tentativa (a HUD lê o brilho de cada uma).</summary>
        public FusionState Fusions => fusions;
        public float DodgeReadiness => dodge.ReadyProgress;
        public bool IsDead => state == State.Dead;
        /// <summary>Nome da arma em uso (HUD).</summary>
        public string WeaponName => Loadout.Name;
        public WeaponIcon WeaponIcon => Loadout.Icon;
        /// <summary>Golpe da vez na sequência da arma (0 = o primeiro, também quando livre).</summary>
        public int Strike => strike;
        /// <summary>Clipe do golpe da vez; nulo = o golpe comum do modelo.</summary>
        public string StrikeClip => Loadout.Clip(strike);
        /// <summary>A arma na mão; nulo = a lâmina dos ajustes. Quebrada, continua aqui até o golpe acabar.</summary>
        public WeaponData Weapon => Loadout.Weapon;
        /// <summary>Golpes que a arma ainda aguenta e com quantos nasceu (zero nas que não quebram).</summary>
        public WeaponWear Wear => wear;
        /// <summary>Peça do modelo que está na mão agora (nulo de mãos livres ou com a arma já quebrada).</summary>
        public string HeldPiece => Weapon == null || wear.Broken || string.IsNullOrEmpty(Weapon.heldPiece) ? null : Weapon.heldPiece;
        /// <summary>Só anda ou está parado: sem golpe, esquiva nem tranco.</summary>
        public bool IsFree => state == State.Free;
        /// <summary>A arma quebrou neste instante, no meio do golpe.</summary>
        public event System.Action<WeaponData> WeaponBroke;
        WeaponLoadout Loadout => loadout ??= new WeaponLoadout(tuning);

        /// <summary>Números em uso agora, com as melhorias da tentativa: o golpe da vez da arma e o resto do corpo.</summary>
        public PlayerTuning Tuning => Loadout.Current(strike);

        /// <summary>
        /// Números de partida: o asset com as melhorias do corpo (comprados entre tentativas) já aplicadas, sem as da tentativa.
        /// A tela de escolha calcula o antes e o depois sobre eles.
        /// </summary>
        public PlayerTuning BaseTuning => Loadout.Base(0);
        /// <summary>O asset sem corpo nem melhorias (a tela de compra calcula o antes e o depois do corpo sobre ele).</summary>
        public PlayerTuning BaseTuningWithoutBody => Loadout.BaseWithoutBody(0);
        public bool IsDodging => state == State.Dodging;

        // Leitura para a animação (Arte A1): nada disto muda o comportamento.
        public AttackPhase Phase => attack.Phase;
        public float PhaseProgress => attack.PhaseProgress;
        public bool IsStaggered => state == State.Staggered;
        public float StaggerProgress => Tuning.staggerTime > 0f ? Mathf.Clamp01(1f - staggerLeft / Tuning.staggerTime) : 1f;
        public float DodgeProgress => dodge.Progress;
        public GameObject SwingVisual => swingVisual;
        /// <summary>O golpe é desenhado na beira do alcance real (arma com números próprios), e não com o disco da cena.</summary>
        public bool SwingAtTheEdge => Loadout.VisualFollowsStrike;
        public UpgradeEffects Effects { get; private set; }

        IReadOnlyList<UpgradeData> lastUpgrades;

        IReadOnlyList<UpgradeModifier> lastBody;
        int healthOverride;

        /// <summary>Melhorias do corpo que valem desde o começo da tentativa. Chame antes de <see cref="ApplyUpgrades"/>.</summary>
        public void ApplyBody(IReadOnlyList<UpgradeModifier> modifiers)
        {
            if (IsDead) return;
            lastBody = modifiers;
            RebuildBody();
        }

        /// <summary>
        /// Vida máxima de partida no lugar da do asset (atalho de teste). Entra na base, então vale também depois de cada
        /// melhoria e sala; o corpo e as melhorias somam por cima. Zero volta ao asset. A vida atual fica cheia.
        /// </summary>
        public void SetBaseHealth(int max)
        {
            if (IsDead) return;
            healthOverride = max;
            RebuildBody();
            combatant.Health.SetCurrent(combatant.Health.Max);
        }

        void RebuildBody()
        {
            Loadout.SetBody(lastBody, healthOverride);
            ApplyUpgrades(lastUpgrades);
        }

        /// <summary>
        /// Troca a arma na mão; nulo volta à lâmina dos ajustes do jogador. O corpo e as melhorias já escolhidas passam a valer sobre os golpes
        /// da arma nova. Um golpe em curso é interrompido. A arma que quebra dura <paramref name="hitsLeft"/> golpes (negativo = inteira) e
        /// depois devolve a última que não quebra. Vida, invulnerabilidade e fusões não são tocadas.
        /// </summary>
        public void SetWeapon(WeaponData weapon, int hitsLeft = -1)
        {
            if (IsDead) return;
            wear = default; // a anterior já não importa: sem isto, soltar uma quebrada faria a troca duas vezes
            EndAttack();
            nextStrike = 0;
            Loadout.Take(weapon);
            wear = weapon != null ? WeaponWear.Of(weapon.hitsToBreak, hitsLeft) : default;
            if (!wear.Breakable) ownWeapon = weapon;
            if (lastUpgrades == null) return;
            Loadout.SetUpgrades(lastUpgrades);
            if (Effects != null) Effects.Refresh(this, lastUpgrades);
        }

        /// <summary>
        /// Refaz os números a partir dos de base (com o corpo) com estas melhorias. Ganho de vida máxima entra também na vida
        /// atual; perda só limita a vida atual ao novo máximo.
        /// </summary>
        public void ApplyUpgrades(IReadOnlyList<UpgradeData> upgrades)
        {
            if (IsDead) return;
            lastUpgrades = upgrades;
            fusions.Set(upgrades);
            Loadout.SetUpgrades(upgrades);
            var now = Tuning;

            var health = combatant.Health;
            int current = health.Current, oldMax = health.Max;
            combatant.Initialize(now.maxHealth, now.invulnerableAfterHit);
            health.SetCurrent(current + Mathf.Max(0, now.maxHealth - oldMax));

            // Efeito visível das melhorias (arco do golpe e rastro da esquiva).
            if (Effects == null) Effects = gameObject.AddComponent<UpgradeEffects>();
            Effects.Refresh(this, upgrades);
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            combatant = GetComponent<Combatant>();
            combatant.Initialize(tuning.maxHealth, tuning.invulnerableAfterHit);
            facing = CombatMath.Flatten(transform.forward);
            floorGuard = new FloorGuard(transform.position);
            if (swingVisual != null) swingVisual.SetActive(false);
        }

        void OnDestroy()
        {
            // As cópias da tentativa e do corpo; o asset de base fica intacto.
            loadout?.Dispose();
            swingArc?.Dispose();
        }

        void OnEnable()
        {
            combatant.Damaged += OnDamaged;
            combatant.Died += OnDied;
            EnemyBrain.WallSlam += OnWallSlam;
        }

        void OnDisable()
        {
            combatant.Damaged -= OnDamaged;
            combatant.Died -= OnDied;
            EnemyBrain.WallSlam -= OnWallSlam;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (state == State.Dead || dt <= 0f) return;

            dodge.Tick(dt);
            fusions.Tick(dt);
            RunPendingFusions();
            Vector3 moveDir = CombatMath.CameraRelative(input.Move, viewCamera.transform.forward);
            Vector3 motion = knockback.Tick(dt, Tuning.knockbackDeceleration);

            switch (state)
            {
                case State.Free: motion += UpdateFree(moveDir, dt); break;
                case State.Attacking: motion += UpdateAttack(dt); break;
                case State.Dodging: motion += UpdateDodge(dt); break;
                case State.Staggered:
                    staggerLeft -= dt;
                    if (staggerLeft <= 0f) state = State.Free;
                    break;
            }

            combatant.ExternalInvulnerable = dodge.IsInvulnerable;
            motion.y = GroundStick * dt;
            MoveBody(motion, dt);
            transform.rotation = Quaternion.LookRotation(facing);
        }

        /// <summary>
        /// Anda. Os inimigos andam pela malha e não param no corpo do jogador; se um deles está por dentro, o jogador sai de lado, no
        /// plano do chão e varrendo o caminho, para a parede sempre segurar. A separação do próprio CharacterController ia pelo caminho
        /// mais curto, mesmo através ou por cima da parede, por isso ele nunca anda enxergando um inimigo que já o corta.
        /// </summary>
        void MoveBody(Vector3 motion, float dt)
        {
            bool dodging = state == State.Dodging; // a esquiva atravessa inimigos
            body.excludeLayers = enemyMask;
            for (int i = 0; i < SeparationPasses && !dodging; i++)
            {
                Vector3 push = PushFromEnemies();
                if (push == Vector3.zero) break;
                body.Move(push);
            }
            if (!dodging && PushFromEnemies() == Vector3.zero) body.excludeLayers = 0;
            body.Move(motion);

            if (floorGuard.ShouldReturn(transform.position, body.isGrounded, dt)) ReturnToFloor();
        }

        /// <summary>Passo para fora dos inimigos que cortam o corpo agora; zero se nenhum corta.</summary>
        Vector3 PushFromEnemies()
        {
            // Mesmas posições que o CharacterController enxerga (as da física, não as dos Transforms).
            Vector3 at = transform.position, low = at + body.center + Vector3.down * (body.height * 0.5f - body.radius);
            int n = Physics.OverlapCapsuleNonAlloc(low, low + Vector3.up * (body.height - body.radius * 2f), body.radius, pulseBuffer,
                enemyMask, QueryTriggerInteraction.Ignore);
            Vector3 push = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var bounds = pulseBuffer[i].bounds;
                push += BodySeparation.Push(at, body.radius, bounds.center, Mathf.Max(bounds.extents.x, bounds.extents.z), body.skinWidth, -facing);
            }
            return push;
        }

        /// <summary>Vezes em que a rede de segurança devolveu o jogador ao chão (a fumaça confere que é zero).</summary>
        public int FloorReturns { get; private set; }

        void ReturnToFloor()
        {
            FloorReturns++;
            Debug.LogWarning($"[PlayerController] Jogador fora do chão em {transform.position}; volta a {floorGuard.LastValid}.");
            knockback.Stop();
            body.enabled = false;
            transform.position = floorGuard.LastValid;
            body.enabled = true;
        }

        Vector3 UpdateFree(Vector3 moveDir, float dt)
        {
            if (input.ConsumeDodge(Tuning.inputBuffer) && TryStartDodge(moveDir)) return Vector3.zero;
            sequenceLeft -= dt;
            if (input.ConsumeAttack(Loadout.AttackBuffer(strike)))
            {
                StartAttack(sequenceLeft > 0f ? nextStrike : 0);
                return Vector3.zero;
            }
            TurnTowards(AimDirection(moveDir), dt);
            return moveDir * (Tuning.moveSpeed * dt);
        }

        Vector3 UpdateAttack(float dt)
        {
            var attackData = Tuning.attack;
            if (strikeMultiplier != 1f) attackData.damage = Mathf.RoundToInt(attackData.damage * strikeMultiplier);
            if (attack.Phase == AttackPhase.Recovery && Tuning.dodgeCancelsRecovery
                && input.ConsumeDodge(Tuning.inputBuffer))
            {
                Vector3 moveDir = CombatMath.CameraRelative(input.Move, viewCamera.transform.forward);
                if (TryStartDodge(moveDir))
                {
                    EndAttack();
                    return Vector3.zero;
                }
            }

            AttackPhase before = attack.Phase;
            // Combo: o golpe que acertou recupera mais depressa.
            float tickDt = before == AttackPhase.Recovery ? dt * fusions.RecoverySpeed(hitsThisSwing > 0) : dt;
            PhaseEvents events = attack.Tick(tickDt);
            if ((events & PhaseEvents.EnteredActive) != 0)
            {
                sweep.Begin();
                if (swingVisual != null) swingVisual.SetActive(true);
            }
            if (attack.Phase == AttackPhase.Active || (events & PhaseEvents.EnteredActive) != 0)
            {
                hitsThisSwing += sweep.Sweep(transform, Team.Player, attackData, enemyMask);
                if (hitsThisSwing > 0 && !wornThisSwing)
                {
                    wornThisSwing = true;
                    if (wear.Hit()) WeaponBroke?.Invoke(Weapon); // o golpe segue até o fim; a troca vem com ele
                }
                if (fusions.CeifaTriggers(hitsThisSwing, ceifaDone))
                {
                    ceifaDone = true;
                    dodge.Recharge();
                    fusions.Signal(FusionEffect.Ceifa, Time.unscaledTime);
                    Pulse(transform.position, 1.6f, UpgradeInfo.DodgeColor);
                }
            }
            if ((events & PhaseEvents.EnteredRecovery) != 0)
            {
                if (fusions.Has(FusionEffect.Eco))
                {
                    ecoPending = true; // o golpe continua à mostra até o segundo corte
                    ecoLeft = fusions.Tuning.ecoDelay;
                }
                else if (swingVisual != null) swingVisual.SetActive(false);
            }
            if (ecoPending)
            {
                ecoLeft -= dt;
                if (ecoLeft <= 0f || (events & PhaseEvents.Finished) != 0) FireEco(attackData);
            }
            if ((events & PhaseEvents.Finished) != 0)
            {
                int next = wear.Broken ? int.MaxValue : strike + 1;
                EndAttack();
                if (next < Loadout.Count)
                {
                    nextStrike = next;
                    sequenceLeft = Loadout.SequenceGrace;
                }
                return Vector3.zero;
            }
            // A arma quebrou neste golpe: no ponto da emenda o ataque seguinte já é o primeiro da arma dele.
            if (wear.Broken && attack.Phase == AttackPhase.Recovery && attack.PhaseProgress >= Loadout.BreakLinkAt(strike)
                && input.ConsumeAttack(Loadout.AttackBuffer(strike)))
            {
                if (ecoPending) FireEco(attackData);
                EndAttack();
                StartAttack(0);
                return Vector3.zero;
            }
            // Emenda: passado o ponto certo da recuperação, um novo ataque já é o golpe seguinte da sequência.
            if (!wear.Broken && attack.Phase == AttackPhase.Recovery && strike + 1 < Loadout.Count && attack.PhaseProgress >= Loadout.LinkAt(strike)
                && input.ConsumeAttack(Loadout.AttackBuffer(strike)))
            {
                if (ecoPending) FireEco(attackData);
                StartAttack(strike + 1);
                return Vector3.zero;
            }

            // Avança um pouco durante o início e o impacto (ou só no impacto): o golpe tem peso e alcance.
            bool onImpact = Loadout.LungeOnImpact(strike);
            bool lunging = before == AttackPhase.Active || before == AttackPhase.Windup && !onImpact;
            float lungeTime = attackData.timing.active + (onImpact ? 0f : attackData.timing.windup);
            if (!lunging || lungeTime <= 0f) return Vector3.zero;
            return facing * (attackData.lungeDistance / lungeTime * dt);
        }

        Vector3 UpdateDodge(float dt)
        {
            if (!dodge.IsDodging)
            {
                EndDodge();
                return Vector3.zero;
            }
            if (fusions.Has(FusionEffect.LaminaFantasma)) GhostCut();
            return dodgeDirection * (Tuning.dodgeSpeed * dt);
        }

        bool TryStartDodge(Vector3 moveDir)
        {
            if (!dodge.TryStart(Tuning.dodgeDuration, Tuning.dodgeInvulnerable, Tuning.dodgeCooldown)) return false;
            dodgeDirection = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : facing;
            facing = dodgeDirection;
            state = State.Dodging;
            sequenceLeft = 0f; // a esquiva recomeça a sequência da arma
            ghostSweep.Begin();
            fusions.OnDodgeStarted(Tuning.dodgeDuration, Time.unscaledTime);
            AudioService.Play(SoundCue.PlayerDodge);
            return true;
        }

        void EndDodge() => state = State.Free;

        void StartAttack(int next)
        {
            strike = next;
            sequenceLeft = 0f;
            FitSwingVisual();
            // O golpe sai para onde se mira no momento do aperto e trava essa direção.
            Vector3 moveDir = CombatMath.CameraRelative(input.Move, viewCamera.transform.forward);
            facing = AimDirection(moveDir);
            attack.Start(Tuning.attack.timing);
            strikeMultiplier = fusions.TakeStrikeMultiplier(Time.unscaledTime);
            hitsThisSwing = 0;
            wornThisSwing = false;
            ceifaDone = false;
            ecoPending = false;
            state = State.Attacking;
            AudioService.Play(SoundCue.PlayerSwing);
        }

        /// <summary>O golpe da vez desenhado na beira do alcance real (na lâmina fica o disco da cena).</summary>
        void FitSwingVisual()
        {
            if (swingVisual == null || !Loadout.VisualFollowsStrike) return;
            swingArc ??= new SwingArc(swingVisual);
            swingArc.Fit(Tuning.attack);
        }

        void EndAttack()
        {
            strike = 0;
            sequenceLeft = 0f;
            attack.Cancel();
            ecoPending = false;
            strikeMultiplier = 1f;
            if (swingVisual != null) swingVisual.SetActive(false);
            if (state == State.Attacking) state = State.Free;
            if (wear.Broken) SetWeapon(ownWeapon);
        }

        Vector3 AimDirection(Vector3 moveDir)
        {
            if (input.AimingWithPointer)
            {
                Ray ray = viewCamera.ScreenPointToRay(input.PointerPosition);
                var ground = new Plane(Vector3.up, transform.position);
                if (ground.Raycast(ray, out float distance))
                {
                    Vector3 toPoint = CombatMath.Flatten(ray.GetPoint(distance) - transform.position);
                    if (toPoint != Vector3.zero) return toPoint;
                }
                return facing;
            }
            Vector3 stick = CombatMath.CameraRelative(input.AimStick, viewCamera.transform.forward);
            if (stick.sqrMagnitude > 0.0625f) return stick.normalized;
            if (moveDir.sqrMagnitude > 0.01f) return moveDir.normalized;
            return facing;
        }

        void TurnTowards(Vector3 direction, float dt)
        {
            if (direction == Vector3.zero) return;
            facing = Vector3.RotateTowards(facing, direction, Tuning.turnSpeed * Mathf.Deg2Rad * dt, 0f);
        }

        void OnDamaged(HitResult result)
        {
            knockback.Apply(result.hit.direction, result.hit.knockback);
            if (result.killed) return;
            EndAttack();
            if (state == State.Dodging) EndDodge();
            dodge.End();
            staggerLeft = Tuning.staggerTime;
            state = State.Staggered;
            AfterHitFusions(result);
        }

        // ---------------------------------------------------------------- fusões (4.3d)

        Material PulseMaterial
        {
            get
            {
                var r = swingVisual != null ? swingVisual.GetComponent<Renderer>() : null;
                return r != null ? r.sharedMaterial : null;
            }
        }

        void Pulse(Vector3 at, float radius, Color color, float seconds = 0.35f) => FusionPulse.Spawn(PulseMaterial, at, radius, color, seconds);

        /// <summary>Armadura cura na hora; Revide só é marcado aqui (o dano sai no quadro seguinte, fora do golpe do inimigo).</summary>
        void AfterHitFusions(HitResult result)
        {
            if (fusions.Has(FusionEffect.Armadura))
            {
                combatant.Heal(fusions.Tuning.armaduraHeal);
                fusions.Signal(FusionEffect.Armadura, Time.unscaledTime);
                Pulse(transform.position, 1.2f, UpgradeInfo.BodyColor);
            }
            if (fusions.Has(FusionEffect.Revide))
            {
                revidePending = true;
                revideFrom = transform.position;
            }
        }

        void OnWallSlam(Combatant enemy, float speed)
        {
            if (enemy == null || !fusions.Has(FusionEffect.Ariete) || speed < fusions.Tuning.arieteMinSpeed) return;
            if (slams.Count < 8) slams.Add(enemy);
        }

        readonly List<Combatant> slams = new List<Combatant>();

        void RunPendingFusions()
        {
            if (revidePending)
            {
                revidePending = false;
                var t = fusions.Tuning;
                int n = Physics.OverlapSphereNonAlloc(revideFrom + Vector3.up, t.revideRadius, pulseBuffer, enemyMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (!CombatantRegistry.TryGet(pulseBuffer[i], out var target) || target.Team == Team.Player) continue;
                    Vector3 away = CombatMath.Flatten(target.transform.position - revideFrom);
                    if (away == Vector3.zero) away = facing;
                    target.ReceiveHit(new HitInfo(Team.Player, t.revideDamage, away, t.revideKnockback, "Revide", HitFlavor.Fusion));
                }
                fusions.Signal(FusionEffect.Revide, Time.unscaledTime);
                Pulse(revideFrom, t.revideRadius, new Color(1f, 0.82f, 0.32f), 0.4f);
            }
            if (slams.Count > 0)
            {
                foreach (var enemy in slams)
                {
                    if (enemy == null || enemy.IsDead) continue;
                    enemy.ReceiveHit(new HitInfo(Team.Player, fusions.Tuning.arieteDamage, Vector3.zero, 0f, "Aríete", HitFlavor.Fusion));
                    Pulse(enemy.transform.position, 1.1f, new Color(1f, 0.82f, 0.32f), 0.3f);
                }
                slams.Clear();
                fusions.Signal(FusionEffect.Ariete, Time.unscaledTime);
            }
        }

        void FireEco(MeleeAttackData strikeData)
        {
            ecoPending = false;
            var echo = strikeData;
            echo.damage = fusions.EcoDamage(strikeData.damage);
            ecoSweep.Begin();
            ecoSweep.Sweep(transform, Team.Player, echo, enemyMask, HitFlavor.Fusion);
            fusions.Signal(FusionEffect.Eco, Time.unscaledTime);
            if (swingVisual != null) swingVisual.SetActive(false);
            Pulse(transform.position + facing * strikeData.reach, strikeData.radius + Loadout.EchoMargin, UpgradeInfo.AttackColor, 0.25f);
        }

        void GhostCut()
        {
            var t = fusions.Tuning;
            var cut = new MeleeAttackData { damage = t.fantasmaDamage, reach = 0f, radius = t.fantasmaRadius, arcDegrees = 360f, knockback = 0f };
            if (ghostSweep.Sweep(transform, Team.Player, cut, enemyMask, HitFlavor.Fusion) > 0)
            {
                fusions.Signal(FusionEffect.LaminaFantasma, Time.unscaledTime);
                Pulse(transform.position, t.fantasmaRadius + 0.5f, UpgradeInfo.DodgeColor, 0.25f);
            }
        }

        void OnDied()
        {
            EndAttack();
            dodge.End();
            body.excludeLayers = 0;
            combatant.ExternalInvulnerable = false;
            state = State.Dead;
            if (combatant.Tint != null) combatant.Tint.SetDead();
            // Cai de lado: leitura clara de morte sem animação.
            transform.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0f, 0f, 90f);
            transform.position += Vector3.up * 0.4f;
        }
    }
}
