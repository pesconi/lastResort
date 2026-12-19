using LastResort.Feedback;
using LastResort.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastResort.Room
{
    /// <summary>
    /// Menu mínimo (fatia 3.5): jogar (progresso novo), continuar (do progresso salvo) e sair.
    /// Teclado, controle e mouse (<see cref="MenuInput"/>). Jogar por cima de um progresso pede confirmação, porque apaga.
    /// IMGUI provisório, como o resto da interface.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        const int Play = 0, Continue = 1, ControlsItem = 2, Quit = 3;
        static readonly string[] Labels = { "Jogar", "Continuar", "Controles", "Sair" };

        readonly ControlsScreen controls = new ControlsScreen();

        /// <summary>Tela de controles (teclas e remapeamento).</summary>
        public ControlsScreen Controls => controls;

        [SerializeField] private string sectorScene = "Setor1";

        int selected;
        bool confirming;
        int confirmSelected;
        bool hasSave;
        ProgressData summary;
        GUIStyle title, text, small, button, selectedButton;

        /// <summary>Há progresso salvo para continuar.</summary>
        public bool CanContinue => hasSave;
        /// <summary>Esperando o "sim" para apagar o progresso e jogar de novo.</summary>
        public bool IsConfirming => confirming;

        void Start()
        {
            Time.timeScale = 1f;
            Persistence.Stop();
            Refresh();
            selected = hasSave ? Continue : Play;
            StartTestIfPending();
        }

        void OnDisable() => controls.Close();

        /// <summary>Atalho de teste (<c>-lr-teste</c>): se foi pedido, começa já a partida nova na pasta própria dele.</summary>
        public void StartTestIfPending()
        {
            if (LastResort.Core.TestStart.TakePending()) PlayNew(true);
        }

        /// <summary>Relê o disco (o que mostra e se dá para continuar).</summary>
        public void Refresh()
        {
            hasSave = Persistence.HasSave;
            summary = hasSave ? ProgressStore.Load(Persistence.ProgressPath, out _) : null;
        }

        bool IsEnabled(int item) => item != Continue || hasSave;

        /// <summary>Jogo novo. Com progresso salvo, a primeira chamada só pede confirmação (<paramref name="confirmed"/> pula).</summary>
        public void PlayNew(bool confirmed = false)
        {
            AudioService.Play(SoundCue.MenuConfirm);
            if (hasSave && !confirmed)
            {
                confirming = true;
                confirmSelected = 1;
                return;
            }
            confirming = false;
            Persistence.StartNew();
            Enter();
        }

        public void ContinueSaved()
        {
            if (!hasSave) return;
            AudioService.Play(SoundCue.MenuConfirm);
            Persistence.Continue();
            Enter();
        }

        public void QuitGame()
        {
            AudioService.Play(SoundCue.MenuConfirm);
#if UNITY_EDITOR
            Debug.Log("[MainMenu] Sair (no Editor, só registra).");
#else
            Application.Quit();
#endif
        }

        void Enter()
        {
            RunState.Abandon();
            SceneManager.LoadScene(sectorScene);
        }

        public void OpenControls()
        {
            AudioService.Play(SoundCue.MenuConfirm);
            controls.Open();
        }

        void Activate(int item)
        {
            if (item == Play) PlayNew();
            else if (item == Continue) ContinueSaved();
            else if (item == ControlsItem) OpenControls();
            else QuitGame();
        }

        void Update()
        {
            if (controls.IsOpen)
            {
                controls.Update();
                return;
            }
            if (confirming)
            {
                confirmSelected = MenuInput.Navigate(confirmSelected, 2, null);
                if (MenuInput.Back) confirming = false;
                else if (MenuInput.Confirm)
                {
                    if (confirmSelected == 0) PlayNew(true);
                    else confirming = false;
                }
                return;
            }
            if (!IsEnabled(selected)) selected = Play;
            selected = MenuInput.Navigate(selected, Labels.Length, IsEnabled);
            if (MenuInput.Confirm) Activate(selected);
        }

        void OnGUI()
        {
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                text = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                small = new GUIStyle(text) { fontSize = 14 };
                button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
                selectedButton = new GUIStyle(button) { fontStyle = FontStyle.Bold };
                selectedButton.normal = selectedButton.hover;
            }

            if (controls.IsOpen)
            {
                controls.Draw();
                return;
            }

            float y = Screen.height * 0.2f;
            GUI.Label(new Rect(0, y, Screen.width, 60), "LastResort", title);
            if (summary != null)
                GUI.Label(new Rect(0, y + 66, Screen.width, 26), Summary(summary), small);

            float width = 280f, x = (Screen.width - width) * 0.5f, top = y + 120f;
            if (confirming)
            {
                GUI.Label(new Rect(Screen.width * 0.2f, top, Screen.width * 0.6f, 50),
                    "Começar do zero apaga as memórias e os recordes salvos. Tem certeza?", text);
                if (GUI.Button(new Rect(x, top + 64, width, 48), "Sim, apagar e jogar", confirmSelected == 0 ? selectedButton : button)) PlayNew(true);
                if (GUI.Button(new Rect(x, top + 120, width, 48), "Não", confirmSelected == 1 ? selectedButton : button)) confirming = false;
                return;
            }

            for (int i = 0; i < Labels.Length; i++)
            {
                GUI.enabled = IsEnabled(i);
                string label = i == selected ? "> " + Labels[i] + " <" : Labels[i];
                if (GUI.Button(new Rect(x, top + i * 58f, width, 48), label, i == selected ? selectedButton : button)) Activate(i);
            }
            GUI.enabled = true;
            GUI.Label(new Rect(0, top + Labels.Length * 58f + 12f, Screen.width, 24),
                "Setas ou direcional para escolher · Enter ou A para confirmar", small);
        }

        static string Summary(ProgressData data)
        {
            string line = "Tentativas: " + data.attempts + "    Memórias: " + data.unlockedMemories.Count + "/" + StoryProgress.TotalMemories;
            if (data.bestDepth >= 0) line += "    Mais longe: setor " + data.deepestSector + ", sala " + (data.bestDepth + 1);
            if (data.bestClearSeconds > 0f) line += "    Melhor tempo: " + FormatTime(data.bestClearSeconds);
            return line;
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }
}
