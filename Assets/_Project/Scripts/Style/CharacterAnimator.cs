using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Player;
using UnityEngine;

namespace LastResort.Style
{
    /// <summary>
    /// Ponte entre o combate e um modelo com esqueleto (Arte A1). Lê o cérebro do inimigo ou o jogador e escolhe o clipe; o tempo do
    /// golpe, da esquiva e do tranco vem do combate, quadro a quadro. Só lê: nada aqui muda posição, colisão, alcance ou regra.
    /// Fica na raiz do modelo, filho do combatente. Na morte o modelo se solta e o corpo fica no chão um tempo, sem colisor.
    /// </summary>
    [DefaultExecutionOrder(200)] // depois dos cérebros e do jogador, antes do Animator do mesmo quadro
    public sealed class CharacterAnimator : MonoBehaviour
    {
        public static readonly int StrikeTime = Animator.StringToHash("TempoGolpe");
        public static readonly int DodgeTime = Animator.StringToHash("TempoEsquiva");
        public static readonly int HurtTime = Animator.StringToHash("TempoTranco");
        public static readonly int MoveRate = Animator.StringToHash("RitmoPasso");
        public static readonly int MoveX = Animator.StringToHash("PassoLado");
        public static readonly int MoveZ = Animator.StringToHash("PassoFrente");

        static readonly string[] StateNames = { "parado", "correr", "hesitar", "golpe", "esquiva", "dano", "morrer" };
        static readonly int[] States = System.Array.ConvertAll(StateNames, Animator.StringToHash);
        /// <summary>Camada só do braço direito, por cima do corpo (a recusa).</summary>
        public const string ArmLayer = "Braco";
        const float ArmFadeIn = 0.07f, ArmFadeOut = 0.12f, ArmCut = 0.05f;
        const float FallSpeed = 9f;

        /// <summary>Nome do parâmetro de tempo de um clipe de golpe: um por clipe, para o anterior ficar parado na pose enquanto o novo entra.</summary>
        public static string StrikeParameter(string clip) => string.IsNullOrEmpty(clip) ? "TempoGolpe" : "Tempo_" + clip;

        [SerializeField] private Animator animator;
        [SerializeField] private PersonLook look;
        [Tooltip("Velocidade (m/s) em que o clipe de correr foi feito: o passo acompanha a velocidade real sem patinar.")]
        [SerializeField, Min(0.1f)] private float clipSpeed = 3.5f;
        [Tooltip("Tempo do corpo no chão antes de sumir (só inimigos).")]
        [SerializeField, Min(0f)] private float corpseSeconds = 6f;

        EnemyBrain enemy;
        PlayerController player;
        Combatant owner;
        Vector3 lastPosition, groundPosition;
        Quaternion groundRotation;
        Vector3 velocity;
        float floorHeight;
        bool died;
        string strikeClip;
        int strikeState = States[(int)CharacterAct.Strike], strikeTime = StrikeTime;
        int shown = States[(int)CharacterAct.Idle];

        // Com uma arma do chão na mão alguns estados têm versão própria.
        string carrySuffix = "";
        int[] carried = States;
        int armLayer = -1;
        float armAge, armSeconds, armWeight;
        bool armCut;

        /// <summary>Um gesto solto em curso (pegar do chão ou recusa).</summary>
        public bool Gesturing => ArmBusy;
        /// <summary>O gesto do braço ainda anda; falso assim que o combate o corta.</summary>
        public bool ArmBusy => armSeconds > 0f && !armCut;
        public float ArmWeight => armWeight;

        /// <summary>Em que ponto do ciclo (0 a 1) o andar começa; sem isto, começa do zero.</summary>
        public System.Func<float> MoveOffset { get; set; }

        public CharacterAct Act { get; private set; }
        public CharacterSnapshot Snapshot { get; private set; }
        public Animator Animator => animator;
        public PersonLook Look => look;

        /// <summary>Liga o modelo ao combatente de que ele é filho.</summary>
        void Awake()
        {
            enemy = GetComponentInParent<EnemyBrain>();
            player = GetComponentInParent<PlayerController>();
            owner = GetComponentInParent<Combatant>();
            animator.applyRootMotion = false;
            lastPosition = groundPosition = transform.position;
            groundRotation = transform.rotation;
            armLayer = animator.GetLayerIndex(ArmLayer);
            floorHeight = transform.position.y;
            if (owner != null)
            {
                owner.Died += OnDied;
                owner.Blocked += OnBlocked;
            }
            if (look != null && owner != null) look.Follow(owner.Tint);
        }

        void OnDestroy()
        {
            if (owner == null) return;
            owner.Died -= OnDied;
            owner.Blocked -= OnBlocked;
        }

        void OnBlocked(HitInfo hit)
        {
            if (look != null) look.FlashShield();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || owner == null && !died) return; // sem combatente: boneco de vitrine, quem toca o clipe é outro
            if (died)
            {
                // O jogador deita o próprio corpo ao morrer (leitura do combate em cinza); aqui quem cai é o clipe.
                // E quem morre no ar (o salto do Guarda) cai: o corpo fica sempre no piso.
                groundPosition.y = Mathf.MoveTowards(groundPosition.y, floorHeight, FallSpeed * dt);
                transform.SetPositionAndRotation(groundPosition, groundRotation);
                return;
            }
            Vector3 moved = transform.position - lastPosition;
            lastPosition = groundPosition = transform.position;
            groundRotation = transform.rotation;
            if (enemy == null || !enemy.IsAttacking) floorHeight = groundPosition.y;
            moved.y = 0f;
            velocity = Vector3.Lerp(velocity, moved / dt, 1f - Mathf.Exp(-25f * dt));
            Snapshot = Read(velocity.magnitude);
            Show(CharacterMotion.Choose(Snapshot), dt);
            MoveArm(dt);
        }

        /// <summary>Toca um clipe só no braço direito, por cima do que o corpo faz. O corpo segue mandando: o combate corta.</summary>
        public void PlayArm(string clip, float seconds)
        {
            int state = Animator.StringToHash(clip);
            if (died || armLayer < 0 || !animator.HasState(armLayer, state)) return;
            armAge = 0f;
            armSeconds = seconds;
            armCut = false;
            animator.Play(state, armLayer, 0f);
        }

        void MoveArm(float dt)
        {
            if (armSeconds <= 0f) return;
            armAge += dt;
            if (!CharacterMotion.AllowsGesture(Act)) armCut = true;
            bool leaving = armCut || armAge >= armSeconds - ArmFadeOut;
            armWeight = Mathf.MoveTowards(armWeight, leaving ? 0f : 1f, dt / (armCut ? ArmCut : leaving ? ArmFadeOut : ArmFadeIn));
            animator.SetLayerWeight(armLayer, armWeight);
            if (leaving && armWeight <= 0f) armSeconds = 0f;
        }

        /// <summary>Estados de corpo com a arma na mão; o que o modelo não tem fica o comum.</summary>
        void UseCarry(string suffix)
        {
            suffix ??= "";
            if (suffix == carrySuffix) return;
            carrySuffix = suffix;
            carried = (int[])States.Clone();
            for (int i = 0; suffix.Length > 0 && i < carried.Length; i++)
            {
                int state = Animator.StringToHash(StateNames[i] + suffix);
                if (animator.HasState(0, state)) carried[i] = state;
            }
        }

        CharacterSnapshot Read(float speed)
        {
            var s = new CharacterSnapshot { speed = speed, dead = owner.IsDead };
            if (enemy != null)
            {
                s.phase = enemy.Phase;
                s.phaseProgress = enemy.PhaseProgress;
                s.staggered = enemy.IsStaggered;
                s.staggerProgress = enemy.StaggerProgress;
                s.hesitating = enemy.IsHesitating;
                s.strikeClip = enemy.StrikeClip;
            }
            else if (player != null)
            {
                s.phase = player.Phase;
                s.strikeClip = player.StrikeClip;
                s.carrySuffix = player.HeldPiece != null ? player.Weapon.clipSuffix : null;
                s.phaseProgress = player.PhaseProgress;
                s.staggered = player.IsStaggered;
                s.staggerProgress = player.StaggerProgress;
                s.dodging = player.IsDodging;
                s.dodgeProgress = player.DodgeProgress;
            }
            return s;
        }

        void Show(CharacterAct act, float dt)
        {
            UseCarry(Snapshot.carrySuffix);
            float time = CharacterMotion.ClipTime(act, Snapshot);
            if (act == CharacterAct.Strike)
            {
                UseStrike(Snapshot.strikeClip);
                animator.SetFloat(strikeTime, time);
            }
            else if (act == CharacterAct.Hurt) animator.SetFloat(HurtTime, time);
            else if (act == CharacterAct.Dodge) animator.SetFloat(DodgeTime, time);
            else if (act == CharacterAct.Move)
            {
                Vector3 local = transform.InverseTransformDirection(velocity) / clipSpeed;
                animator.SetFloat(MoveRate, Mathf.Clamp(velocity.magnitude / clipSpeed, 0.4f, 1.8f));
                local = local.normalized;
                animator.SetFloat(MoveX, local.x, 0.06f, dt);
                animator.SetFloat(MoveZ, local.z, 0.06f, dt);
            }
            Act = act;
            int state = act == CharacterAct.Strike ? strikeState : carried[(int)act];
            if (state == shown) return;
            shown = state;
            float fade = CharacterMotion.FadeSeconds(act);
            if (act == CharacterAct.Move && MoveOffset != null) animator.CrossFadeInFixedTime(state, fade, 0, MoveOffset() * MoveSeconds());
            else animator.CrossFadeInFixedTime(state, fade, 0);
        }

        float moveSeconds;

        /// <summary>Duração do clipe de andar (a transição pede o começo em segundos).</summary>
        float MoveSeconds()
        {
            if (moveSeconds > 0f) return moveSeconds;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == StateNames[(int)CharacterAct.Move]) moveSeconds = clip.length;
            return moveSeconds;
        }

        /// <summary>Cada golpe da sequência é um estado do Animator com o nome do clipe.</summary>
        void UseStrike(string clip)
        {
            if (clip == strikeClip) return;
            strikeClip = clip;
            strikeState = string.IsNullOrEmpty(clip) ? States[(int)CharacterAct.Strike] : Animator.StringToHash(clip);
            strikeTime = Animator.StringToHash(StrikeParameter(clip));
        }

        void OnDied()
        {
            if (died) return;
            died = true;
            var s = Snapshot;
            s.dead = true;
            Snapshot = s;
            Show(CharacterAct.Dead, 0f);
            if (enemy == null) return;
            // O inimigo é destruído logo (contagem da sala e limpeza seguem como sempre); só o desenho dele fica.
            transform.SetParent(null, true);
            if (look != null) look.FadeOut(corpseSeconds);
            Destroy(gameObject, corpseSeconds + PersonLook.FadeOutSeconds);
        }

        /// <summary>Toca um clipe sem combatente (boneco de vitrine da sala limpa).</summary>
        public void Pose(CharacterAct act, float clipTime = 0f)
        {
            animator.SetFloat(StrikeTime, clipTime);
            animator.SetFloat(HurtTime, clipTime);
            animator.SetFloat(DodgeTime, clipTime);
            animator.SetFloat(MoveRate, 1f);
            animator.SetFloat(MoveZ, 1f);
            if (act == Act) return;
            Act = act;
            shown = States[(int)act];
            animator.CrossFadeInFixedTime(shown, 0.15f, 0);
        }
    }
}
