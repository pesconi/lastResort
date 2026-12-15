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

        static int shownAtDeaths;

        float elapsed;
        float closingAt = -1f;
        int line = -1;
        Color textColor;

        public bool IsShowing { get; private set; }
        /// <summary>Quantas vezes abriu desde o início da cena (usado pela fumaça).</summary>
        public int ShowCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => shownAtDeaths = 0;

        void Awake()
        {
            illustration.sprite = memory.illustration;
            title.text = "MEMÓRIA " + memory.number.ToString("00") + "   ·   " + memory.title;
            placeholderStamp.SetActive(memory.illustrationIsPlaceholder);
            textColor = narration.color;
            Hide();
        }

        void Start()
        {
            if (showOnReprint && RunStats.Deaths > shownAtDeaths)
            {
                shownAtDeaths = RunStats.Deaths;
                Show();
            }
        }

        public void Show()
        {
            IsShowing = true;
            ShowCount++;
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

        void Hide()
        {
            IsShowing = false;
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
                if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) Show();
                return;
            }

            // Mantém o jogo parado mesmo que outro sistema (o congelamento do impacto) devolva o tempo.
            Time.timeScale = 0f;
            elapsed += Time.unscaledDeltaTime;

            float fade = Mathf.Max(0.01f, memory.fadeSeconds);
            float body = memory.narration.Length * memory.secondsPerLine;
            if (closingAt < 0f && (elapsed >= fade + body + HoldAtEnd || (elapsed > SkipAfter && SkipPressed())))
                closingAt = elapsed;

            if (closingAt >= 0f)
            {
                float alpha = 1f - Mathf.Clamp01((elapsed - closingAt) / fade);
                SetAlpha(alpha);
                if (alpha <= 0f)
                {
                    Hide();
                    Time.timeScale = 1f;
                }
                return;
            }

            SetAlpha(Mathf.Clamp01(elapsed / fade));
            float zoom = Mathf.Lerp(1f, memory.slowZoom, Mathf.Clamp01(elapsed / (fade + body + HoldAtEnd)));
            illustration.rectTransform.localScale = new Vector3(zoom, zoom, 1f);

            float sinceText = elapsed - fade;
            if (sinceText < 0f || memory.narration.Length == 0) return;
            int current = Mathf.Min(memory.narration.Length - 1, (int)(sinceText / memory.secondsPerLine));
            if (current != line)
            {
                line = current;
                narration.text = memory.narration[line];
            }
            textColor.a = Mathf.Clamp01((sinceText - line * memory.secondsPerLine) / LineFade);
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
