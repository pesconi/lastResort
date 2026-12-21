using System;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Feedback
{
    /// <summary>
    /// Números de dano flutuantes (4.11): o dano que o jogador toma (vermelho, sobre ele), o que causa (claro, sobre o
    /// inimigo) e a cura (verde). Nascem no peito com um pop, sobem pouco e desaceleram, somem com fade (curvas em
    /// <see cref="DamageNumberModel"/>, números em <see cref="DamageNumberTuning"/>), com um leve desvio para não empilhar. Teto de números vivos (<see cref="DamageNumberModel.MaxAlive"/>). Só exibição: não toca em nenhum
    /// número de combate. Cada tipo liga e desliga em <see cref="DisplayOptions"/>. Nasce sozinho antes da primeira cena.
    /// </summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        const int SortingOrder = 60;
        const float BaseFont = 36f, BaseHeight = 1080f;

        struct Live
        {
            public Text text;
            public Outline outline;
            public Vector3 world;
            public Vector2 offset;
            public float start, duration, scale, peak;
            public bool flash;
            public Vector3 kick;
            public Color color;
            public bool alive;
        }

        /// <summary>Relógio dos números; nulo = tempo real. A captura de quadros o congela para fotografar cada instante.</summary>
        public static Func<float> Clock;
        static float Now => Clock != null ? Clock() : Time.unscaledTime;

        static DamageNumbers instance;
        static int counter;
        static float lastSpawnTime = float.NegativeInfinity;
        static Vector3 lastSpawnWorld;
        static int pile;
        const float PileWindow = 0.35f, PileDistance = 1.4f;

        readonly NumberSlots slots = new NumberSlots(DamageNumberModel.MaxAlive);
        Live[] live;

        /// <summary>Um número foi mostrado (tipo, camada, peso, valor). Só para a fumaça e os testes.</summary>
        public static event Action<NumberKind, NumberLayer, NumberTier, int> Spawned;

        /// <summary>Números na tela agora.</summary>
        public static int AliveCount => instance == null ? 0 : instance.slots.Alive(Now);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            counter = 0;
            lastSpawnTime = float.NegativeInfinity;
            pile = 0;
            Spawned = null;
            Clock = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() => Ensure();

        /// <summary>Garante o serviço (e a ligação com os golpes). Chamado no início do jogo; testes e fumaça também podem chamar.</summary>
        public static DamageNumbers Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("NumerosDeDano");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DamageNumbers>();
            return instance;
        }

        void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            live = new Live[slots.Capacity];
            for (int i = 0; i < live.Length; i++)
            {
                var node = HudUi.Node("n" + i, transform);
                node.anchorMin = node.anchorMax = Vector2.zero;
                node.pivot = new Vector2(0.5f, 0.5f);
                node.sizeDelta = new Vector2(240f, 80f);
                var text = node.gameObject.AddComponent<Text>();
                text.font = HudUi.Font;
                text.fontStyle = FontStyle.Bold;
                text.alignment = TextAnchor.MiddleCenter;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.raycastTarget = false;
                var outline = node.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
                text.enabled = false;
                outline.enabled = false;
                live[i] = new Live { text = text, outline = outline };
            }
        }

        void OnEnable()
        {
            Combatant.AnyHit += OnHit;
            Combatant.AnyHeal += OnHeal;
        }

        void OnDisable()
        {
            Combatant.AnyHit -= OnHit;
            Combatant.AnyHeal -= OnHeal;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        static void OnHit(Combatant target, HitResult result)
        {
            if (instance == null || result.hit.damage <= 0) return;
            bool taken = target.Team == Team.Player;
            Show(taken ? NumberKind.Taken : NumberKind.Dealt, NumberLayer.Life,
                DamageNumberModel.Round(result.hit.damage), target.HeadPoint, result.hit.flavor == HitFlavor.Fusion, result.hit.direction);
        }

        static void OnHeal(Combatant target, int amount)
        {
            if (instance == null || target.Team != Team.Player) return;
            Show(NumberKind.Heal, NumberLayer.Life, DamageNumberModel.Round(amount), target.HeadPoint, false);
        }

        /// <summary>Mostra um número (respeitando as opções) no ponto do mundo. Devolve false se as opções o desligam.</summary>
        public static bool Show(NumberKind kind, NumberLayer layer, int amount, Vector3 world, bool fusion = false, Vector3 hitDirection = default)
        {
            if (instance == null || amount <= 0) return false;
            if (!DamageNumberModel.ShouldShow(kind, DisplayOptions.ShowTaken, DisplayOptions.ShowDealt)) return false;
            return instance.Spawn(kind, layer, amount, world, fusion, hitDirection);
        }

        bool Spawn(NumberKind kind, NumberLayer layer, int amount, Vector3 world, bool fusion, Vector3 hitDirection)
        {
            var tuning = DamageNumberTuning.Current;
            var tier = DamageNumberModel.Tier(kind, amount, fusion);
            var style = DamageNumberModel.Style(kind, layer, tier, tuning);
            float now = Now;
            int index = slots.Acquire(now, style.duration);
            var n = live[index];
            n.world = world + Vector3.down * tuning.spawnBelowHead;
            // Vários números no mesmo corpo em pouco tempo sobem em degraus, para nenhum cobrir o outro.
            pile = now - lastSpawnTime < PileWindow && (world - lastSpawnWorld).sqrMagnitude < PileDistance * PileDistance ? Mathf.Min(pile + 1, 3) : 0;
            lastSpawnTime = now;
            lastSpawnWorld = world;
            n.offset = DamageNumberModel.Jitter(++counter, tuning.jitterPixels) + new Vector2(kind == NumberKind.Heal ? 44f : 0f, pile * tuning.pileStepPixels);
            // Impulso para o lado oposto ao golpe (no chão); sem direção, não há impulso.
            var flat = new Vector3(hitDirection.x, 0f, hitDirection.z);
            n.kick = flat.sqrMagnitude > 1e-4f ? flat.normalized * tuning.kickMeters : Vector3.zero;
            n.start = now;
            n.duration = style.duration;
            n.peak = style.popPeak;
            n.flash = style.flash;
            n.scale = style.scale;
            n.color = style.color;
            n.alive = true;
            n.text.text = DamageNumberModel.Text(kind, amount);
            n.text.enabled = true;
            n.outline.enabled = true;
            live[index] = n;
            Place(ref live[index], now);
            Spawned?.Invoke(kind, layer, tier, amount);
            return true;
        }

        void LateUpdate()
        {
            float now = Now;
            for (int i = 0; i < live.Length; i++)
            {
                if (!live[i].alive) continue;
                if (now - live[i].start >= live[i].duration)
                {
                    live[i].alive = false;
                    live[i].text.enabled = false;
                    live[i].outline.enabled = false;
                    continue;
                }
                Place(ref live[i], now);
            }
        }

        /// <summary>Apaga tudo agora (troca de sala, testes).</summary>
        public static void ClearAll()
        {
            if (instance == null) return;
            for (int i = 0; i < instance.live.Length; i++)
            {
                instance.live[i].alive = false;
                instance.live[i].text.enabled = false;
                instance.live[i].outline.enabled = false;
            }
        }

        static void Place(ref Live n, float now)
        {
            var cam = Camera.main;
            if (cam == null) { n.text.enabled = false; return; }
            var tuning = DamageNumberTuning.Current;
            float time = now - n.start;
            // Sobe pouco e desacelera; o impulso lateral (sentido do golpe, vindo do corpo) também desacelera.
            float travel = DamageNumberModel.Travel(time, n.duration);
            Vector3 world = n.world + Vector3.up * (travel * DamageNumberModel.RiseMeters(tuning)) + n.kick * travel;
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f) { n.text.enabled = false; return; }
            n.text.enabled = true;
            float k = Screen.height / BaseHeight;
            float pop = DamageNumberModel.Scale(time, n.duration, n.peak, tuning);
            float fade = DamageNumberModel.Alpha(time, n.duration, tuning);
            var rect = (RectTransform)n.text.transform;
            rect.anchoredPosition = new Vector2(screen.x + n.offset.x * k, screen.y + n.offset.y * k);
            n.text.fontSize = Mathf.Max(10, Mathf.RoundToInt(BaseFont * k * n.scale * pop));
            var c = Color.Lerp(n.color, Color.white, DamageNumberModel.Flash(time, n.flash, tuning));
            c.a = fade;
            n.text.color = c;
            var o = n.outline.effectColor;
            o.a = 0.9f * fade;
            n.outline.effectColor = o;
            n.outline.effectDistance = new Vector2(2f * k, -2f * k);
        }
    }
}
