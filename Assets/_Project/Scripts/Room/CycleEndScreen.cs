using UnityEngine;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// Fim do ciclo, depois de vencer o chefão do último setor e passar pela porta. Provisória: o final da história entra
    /// na fatia 4.3; por ora, a tela diz isso e oferece recomeçar (tentativa nova, de volta à cápsula). O jogo para enquanto ela está aberta.
    /// Teclado: Enter ou R. Controle: A/X (sul). Mouse: o botão. IMGUI provisório, como o resto da interface.
    /// </summary>
    public sealed class CycleEndScreen : MonoBehaviour
    {
        const float InputDelay = 0.5f;

        [SerializeField] private RoomDirector director;
        [Tooltip("Tela de memória (opcional): a tela de fim espera as memórias pendentes terminarem.")]
        [SerializeField] private LastResort.Style.MemoryOverlay memory;
        [Tooltip("Cena do menu, para a opção de voltar a ele.")]
        [SerializeField] private string menuScene = "Menu";

        float openedAt;
        GUIStyle title, text, button;

        bool waiting;

        /// <summary>A tela de fim está aberta (já passou da fila de memórias).</summary>
        public bool IsShowing { get; private set; }

        void OnEnable()
        {
            if (director != null) director.CycleEnded += Open;
        }

        void OnDisable()
        {
            if (director != null) director.CycleEnded -= Open;
            if (IsShowing) Time.timeScale = 1f;
            IsShowing = false;
        }

        void Open()
        {
            waiting = true;
        }

        void Reveal()
        {
            waiting = false;
            openedAt = Time.unscaledTime;
            IsShowing = true;
        }

        /// <summary>Recomeça o ciclo (tentativa nova na cápsula).</summary>
        public void Restart()
        {
            if (!IsShowing) return;
            IsShowing = false;
            Time.timeScale = 1f;
            director.RestartCycle();
        }

        /// <summary>Volta ao menu (a tentativa já terminou e foi salva).</summary>
        public void BackToMenu()
        {
            if (!IsShowing) return;
            IsShowing = false;
            director.QuitToMenu(menuScene);
        }

        void Update()
        {
            if (waiting && (memory == null || !memory.IsShowing)) Reveal();
            if (!IsShowing || Time.unscaledTime - openedAt < InputDelay) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool confirm = (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                                                 || keyboard.rKey.wasPressedThisFrame))
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (confirm) Restart();
            else if ((keyboard != null && (keyboard.mKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                     || (pad != null && pad.buttonEast.wasPressedThisFrame)) BackToMenu();
        }

        void LateUpdate()
        {
            if (IsShowing) Time.timeScale = 0f;
        }

        void OnGUI()
        {
            if (!IsShowing) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                text = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            }

            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;

            float y = Screen.height * 0.25f;
            GUI.Label(new Rect(0, y, Screen.width, 50), "Fim do ciclo (provisório)", title);
            GUI.Label(new Rect(Screen.width * 0.2f, y + 60, Screen.width * 0.6f, 60),
                "O último chefão caiu. O final da história chega numa próxima versão.", text);
            GUI.Label(new Rect(0, y + 124, Screen.width, 28),
                "Salas limpas: " + RunStats.Clears + "    Mortes: " + RunStats.Deaths + TimeLine(), text);

            var area = new Rect((Screen.width - 260f) * 0.5f, y + 176, 260f, 48f);
            bool ready = Time.unscaledTime - openedAt >= InputDelay;
            GUI.enabled = ready;
            if (GUI.Button(area, "Recomeçar (Enter)", button)) Restart();
            area.y += 58f;
            if (GUI.Button(area, "Menu (Esc)", button)) BackToMenu();
            GUI.enabled = true;
        }

        static string TimeLine()
        {
            var report = AttemptLog.Last;
            if (report == null || report.outcome != LastResort.Core.AttemptReport.CycleComplete) return "";
            string line = "    Tempo: " + MainMenu.FormatTime(report.playSeconds);
            float best = StoryState.Progress.Data.bestCycleSeconds;
            if (best > 0f) line += " (recorde " + MainMenu.FormatTime(best) + ")";
            return line;
        }
    }
}
