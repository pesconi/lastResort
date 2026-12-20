using LastResort.Core;
using LastResort.Feedback;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Pausa durante a tentativa (Esc ou Start): continuar ou voltar ao menu (a tentativa conta como abandonada no
    /// relatório de medição). Só abre com o jogo correndo, para não brigar com as telas de melhoria, memória e fim.
    /// </summary>
    public sealed class PauseScreen : MonoBehaviour
    {
        [SerializeField] private RoomDirector director;
        [SerializeField] private string menuScene = "Menu";

        readonly ControlsScreen controls = new ControlsScreen();
        int selected;
        int openedFrame;
        GUIStyle title, button, selectedButton, statsStyle;

        public bool IsShowing { get; private set; }
        /// <summary>A contagem da sessão, que saiu da HUD e fica só aqui.</summary>
        public string Stats => LastResort.Hud.HudText.PauseStats(RunStats.Clears, RunStats.Deaths);
        /// <summary>Tela de controles aberta por cima da pausa.</summary>
        public ControlsScreen Controls => controls;

        public void Open()
        {
            if (IsShowing || Time.timeScale <= 0f) return;
            IsShowing = true;
            selected = 0;
            openedFrame = Time.frameCount;
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            if (!IsShowing) return;
            controls.Close();
            IsShowing = false;
            Time.timeScale = 1f;
        }

        public void QuitToMenu()
        {
            controls.Close();
            IsShowing = false;
            if (director != null) director.QuitToMenu(menuScene);
        }

        void OnDisable()
        {
            controls.Close();
            if (IsShowing) Time.timeScale = 1f;
            IsShowing = false;
        }

        void Update()
        {
            if (!IsShowing)
            {
                bool playing = director != null
                               && (director.Status == RoomDirector.Outcome.Fighting || director.Status == RoomDirector.Outcome.Cleared);
                if (playing && MenuInput.Pause) Open();
                return;
            }
            if (Time.frameCount == openedFrame) return;
            if (controls.IsOpen)
            {
                controls.Update();
                return;
            }
            if (MenuInput.Pause || MenuInput.Back)
            {
                Resume();
                return;
            }
            selected = MenuInput.Navigate(selected, 3, null);
            if (MenuInput.Confirm)
            {
                AudioService.Play(SoundCue.MenuConfirm);
                if (selected == 0) Resume();
                else if (selected == 1) controls.Open();
                else QuitToMenu();
            }
        }

        void LateUpdate()
        {
            if (IsShowing) Time.timeScale = 0f;
        }

        void OnGUI()
        {
            if (!IsShowing) return;
            if (controls.IsOpen)
            {
                controls.Draw();
                return;
            }
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                button = new GUIStyle(GUI.skin.button) { fontSize = 20 };
                selectedButton = new GUIStyle(button) { fontStyle = FontStyle.Bold };
                selectedButton.normal = selectedButton.hover;
                statsStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            }
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;

            float y = Screen.height * 0.3f, width = 280f, x = (Screen.width - width) * 0.5f;
            GUI.Label(new Rect(0, y, Screen.width, 50), "Pausa", title);
            GUI.Label(new Rect(0, y + 250, Screen.width, 28), Stats, statsStyle);
            if (GUI.Button(new Rect(x, y + 70, width, 48), "Continuar", selected == 0 ? selectedButton : button)) { AudioService.Play(SoundCue.MenuConfirm); Resume(); }
            if (GUI.Button(new Rect(x, y + 128, width, 48), "Controles", selected == 1 ? selectedButton : button)) { AudioService.Play(SoundCue.MenuConfirm); controls.Open(); }
            if (GUI.Button(new Rect(x, y + 186, width, 48), "Voltar ao menu", selected == 2 ? selectedButton : button)) { AudioService.Play(SoundCue.MenuConfirm); QuitToMenu(); }
        }
    }
}
