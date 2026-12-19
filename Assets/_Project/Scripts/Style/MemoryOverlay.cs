using LastResort.Core;
using LastResort.Feedback;
using System.Collections.Generic;
using LastResort.Data;
using LastResort.Room;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LastResort.Style
{
    /// <summary>
    /// Mostra uma memória ilustrada por cima do jogo: a imagem quente entra devagar, a narração aparece linha
    /// por linha e o jogo fica parado até ela terminar ou o jogador pular. Abre na reimpressão (depois de uma
    /// morte) e com a tecla M, para rever. A arte vem de <see cref="MemoryData.illustration"/>.
    /// </summary>
    public sealed class MemoryOverlay : MonoBehaviour
    {
        const float SkipAfter = 0.6f;
        const float LineFade = 0.45f;
        const float HoldAtEnd = 1.2f;

        [SerializeField] private MemoryData memory;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image illustration;
        [SerializeField] private Text narration;
        [SerializeField] private Text title;
        [SerializeField] private GameObject placeholderStamp;
        [Tooltip("Volume que desliga o filtro frio (cor neutra) enquanto a memória está na tela.")]
        [SerializeField] private Volume warmVolume;
        [Tooltip("Abre a memória na primeira entrada da sala depois de cada morte.")]
        [SerializeField] private bool showOnReprint = true;
        [Header("Setor (opcional; sem catálogo a tela se comporta como na etapa 2)")]
        [Tooltip("Catálogo das memórias 1 a 7. Com ele, a tela mostra as memórias liberadas pela história (StoryState).")]
        [SerializeField] private MemoryCatalog catalog;
        [Tooltip("Diretor da sala: no fim do setor, mostra as memórias pendentes antes da tela de fim.")]
        [SerializeField] private RoomDirector director;

        static int shownAtDeaths;

        float elapsed;
        float closingAt = -1f;
        int line = -1;
        Color textColor;
        MemoryData current;
        readonly Queue<int> queue = new Queue<int>();
        int reviewIndex;

        /// <summary>Número da memória na tela (0 = nenhuma).</summary>
        public int CurrentNumber => IsShowing && current != null ? current.number : 0;

        public bool IsShowing { get; private set; }
        /// <summary>Alguma tela de memória está aberta (o HUD e as dicas somem enquanto isso).</summary>
        public static bool AnyShowing { get; private set; }
        /// <summary>A memória acabou de fechar (a Voz do setor 3 a desmente).</summary>
        public event System.Action<MemoryData> Closed;
        /// <summary>Quantas vezes abriu desde o início da cena (usado pela fumaça).</summary>
        public int ShowCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { shownAtDeaths = 0; AnyShowing = false; }

        void Awake()
        {
            textColor = narration.color;
            Apply(memory);
            Hide();
        }

        void OnEnable()
        {
            if (director != null) director.CycleEnded += ShowPending;
        }

        void OnDisable()
        {
            if (director != null) director.CycleEnded -= ShowPending;
            if (IsShowing) AnyShowing = false;
        }

        void Apply(MemoryData data)
        {
            current = data;
            illustration.sprite = data.illustration;
            title.text = "MEMÓRIA " + data.number.ToString("00") + "   ·   " + data.title;
            bool placeholder = data.illustrationIsPlaceholder || data.narrationIsPlaceholder;
            placeholderStamp.SetActive(placeholder);
            var stamp = placeholderStamp.GetComponentInChildren<Text>(true);
            if (stamp != null)
                stamp.text = data.narrationIsPlaceholder
                    ? "PLACEHOLDER · ilustração e texto provisórios"
                    : "PLACEHOLDER · ilustração e narração provisórias"; // texto aprovado: só falta a arte e a voz
        }

        /// <summary>Mostra, em fila, as memórias liberadas que ainda não foram vistas.</summary>
        public void ShowPending()
        {
            if (catalog == null) return;
            foreach (int number in StoryState.Progress.Pending())
                if (!queue.Contains(number) && number != CurrentNumber) queue.Enqueue(number);
            if (!IsShowing) StartNext();
        }

        bool StartNext()
        {
            while (queue.Count > 0)
            {
                int number = queue.Dequeue();
                var data = catalog.Find(number);
                if (data == null) continue; // sem conteúdo ainda: fica pendente até a memória existir no catálogo
                Apply(data);
                Show();
                return true;
            }
            return false;
        }

        void Close()
        {
            Hide();
            if (catalog != null && current != null && StoryState.Progress.IsUnlocked(current.number))
                StoryState.Progress.MarkSeen(current.number);
            if (catalog != null && current != null) Closed?.Invoke(current);
            if (catalog != null && StartNext()) return;
            Time.timeScale = 1f;
        }

        void Start()
        {
            if (catalog != null)
            {
                // No setor: na cápsula (início de cada tentativa) mostra o que a tentativa anterior liberou.
                if (RunState.HasRun && RunState.Index == 0) ShowPending();
                return;
            }
            if (showOnReprint && RunStats.Deaths > shownAtDeaths)
            {
                shownAtDeaths = RunStats.Deaths;
                Show();
            }
        }

        public void Show()
        {
            IsShowing = AnyShowing = true;
            ShowCount++;
            AudioService.Play(SoundCue.MemoryShown);
            elapsed = 0f;
            closingAt = -1f;
            line = -1;
            narration.text = "";
            group.gameObject.SetActive(true);
            SetAlpha(0f);
        }

        /// <summary>Começa a fechar (o mesmo que o jogador pular).</summary>
        public void Skip()
        {
            if (IsShowing && closingAt < 0f) closingAt = elapsed;
        }

        /// <summary>Tecla M: sem catálogo, mostra a memória padrão; com ele, revê as liberadas, uma por vez.</summary>
        void Review()
        {
            if (catalog == null) { Show(); return; }
            var unlocked = new List<int>(StoryState.Progress.Data.unlockedMemories);
            unlocked.Sort();
            if (unlocked.Count == 0) return;
            queue.Enqueue(unlocked[reviewIndex++ % unlocked.Count]);
            StartNext();
        }

        void Hide()
        {
            IsShowing = AnyShowing = false;
            SetAlpha(0f);
            group.gameObject.SetActive(false);
        }

        void SetAlpha(float alpha)
        {
            group.alpha = alpha;
            if (warmVolume != null) warmVolume.weight = alpha;
        }

        void Update()
        {
            if (!IsShowing)
            {
                if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) Review();
                return;
            }

            // Mantém o jogo parado mesmo que outro sistema (o congelamento do impacto) devolva o tempo.
            Time.timeScale = 0f;
            elapsed += Time.unscaledDeltaTime;

            float fade = Mathf.Max(0.01f, current.fadeSeconds);
            float body = current.narration.Length * current.secondsPerLine;
            if (closingAt < 0f && (elapsed >= fade + body + HoldAtEnd || (elapsed > SkipAfter && SkipPressed())))
                closingAt = elapsed;

            if (closingAt >= 0f)
            {
                float alpha = 1f - Mathf.Clamp01((elapsed - closingAt) / fade);
                SetAlpha(alpha);
                if (alpha <= 0f) Close();
                return;
            }

            SetAlpha(Mathf.Clamp01(elapsed / fade));
            float zoom = Mathf.Lerp(1f, current.slowZoom, Mathf.Clamp01(elapsed / (fade + body + HoldAtEnd)));
            illustration.rectTransform.localScale = new Vector3(zoom, zoom, 1f);

            float sinceText = elapsed - fade;
            if (sinceText < 0f || current.narration.Length == 0) return;
            int shown = Mathf.Min(current.narration.Length - 1, (int)(sinceText / current.secondsPerLine));
            if (shown != line)
            {
                line = shown;
                narration.text = current.narration[line];
            }
            textColor.a = Mathf.Clamp01((sinceText - line * current.secondsPerLine) / LineFade);
            narration.color = textColor;
        }

        static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var pad = Gamepad.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
        }
    }
}
