using LastResort.Core;
using LastResort.Feedback;
using System.Collections.Generic;
using LastResort.Data;
using LastResort.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// Escolha de 1 entre 3 melhorias quando a sala do setor fica limpa. O jogo para até a escolha.
    /// Teclado: 1, 2, 3 ou setas e Enter. Controle: direcional e A/X (sul). Mouse: clique na opção.
    /// Feita em IMGUI de propósito, como o resto da interface provisória.
    /// </summary>
    public sealed class UpgradeScreen : MonoBehaviour
    {
        // Tempo (real) antes de aceitar a escolha, para o último ataque não escolher sem querer.
        const float InputDelay = 0.35f;

        [SerializeField] private UpgradeCatalog catalog;
        [SerializeField] private RoomDirector director;
        [SerializeField] private PlayerController player;

        readonly List<UpgradeData> offers = new List<UpgradeData>();
        readonly List<List<UpgradeLine>> offerLines = new List<List<UpgradeLine>>();
        int selected;
        float openedAt;
        GUIStyle title, nameStyle, textStyle, lineStyle, hint;

        public bool IsShowing { get; private set; }
        public IReadOnlyList<UpgradeData> Offers => offers;

        /// <summary>As linhas "antes -> depois" de cada opção aberta, já contando o que a tentativa acumulou.</summary>
        public IReadOnlyList<List<UpgradeLine>> OfferLines => offerLines;

        void OnEnable()
        {
            if (director != null) director.Cleared += Open;
        }

        void OnDisable()
        {
            if (director != null) director.Cleared -= Open;
            if (IsShowing) Time.timeScale = 1f;
            IsShowing = false;
        }

        void Open()
        {
            // Na última sala a tentativa recomeça logo depois: não há para que escolher.
            if (catalog == null || player == null || player.IsDead || RunState.IsLastRoom) return;
            offers.Clear();
            offers.AddRange(UpgradeMath.Draw(catalog.upgrades, RunState.Upgrades, catalog.offerCount,
                new System.Random(RunState.Seed ^ (RunState.Index * 7919) ^ RunState.Upgrades.Count)));
            if (offers.Count == 0) return;
            offerLines.Clear();
            foreach (var offer in offers)
                offerLines.Add(UpgradeInfo.Describe(player.BaseTuning, RunState.Upgrades, offer));
            selected = 0;
            openedAt = Time.unscaledTime;
            IsShowing = true;
        }

        /// <summary>Escolhe a opção <paramref name="index"/>: guarda na tentativa, aplica no jogador e solta o jogo.</summary>
        public void Choose(int index)
        {
            if (!IsShowing || index < 0 || index >= offers.Count) return;
            RunState.AddUpgrade(offers[index]);
            AttemptLog.UpgradeChosen(offers[index].displayName);
            AudioService.Play(SoundCue.UpgradeChosen);
            player.ApplyUpgrades(RunState.Upgrades);
            IsShowing = false;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (!IsShowing) return;
            if (Time.unscaledTime - openedAt < InputDelay) return;

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            for (int i = 0; i < offers.Count && i < 9; i++)
                if (keyboard != null && (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame))
                {
                    Choose(i);
                    return;
                }

            bool left = (keyboard != null && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame))
                        || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (keyboard != null && (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame))
                         || (pad != null && pad.dpad.right.wasPressedThisFrame);
            if (left) selected = (selected + offers.Count - 1) % offers.Count;
            if (right) selected = (selected + 1) % offers.Count;
            if (left || right) AudioService.Play(SoundCue.MenuMove);

            bool confirm = (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (confirm) Choose(selected);
        }

        // Mantém o jogo parado mesmo que o congelamento do impacto devolva o tempo no mesmo quadro.
        void LateUpdate()
        {
            if (IsShowing) Time.timeScale = 0f;
        }

        void OnGUI()
        {
            if (!IsShowing) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, wordWrap = true };
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperCenter, wordWrap = true };
                lineStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperCenter, wordWrap = false, richText = true };
                hint = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            }

            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
            GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 44), "Sala limpa: escolha uma melhoria", title);

            float width = Mathf.Min(300f, (Screen.width - 80f) / offers.Count - 20f);
            float height = 250f;
            float total = offers.Count * width + (offers.Count - 1) * 20f;
            float x = (Screen.width - total) * 0.5f, y = Screen.height * 0.32f;
            for (int i = 0; i < offers.Count; i++)
            {
                var card = new Rect(x + i * (width + 20f), y, width, height);
                bool active = i == selected;
                Fill(card, active ? new Color(0.95f, 0.55f, 0.2f, 0.9f) : new Color(0.12f, 0.14f, 0.17f, 0.95f));
                Fill(new Rect(card.x + 3, card.y + 3, card.width - 6, card.height - 6), new Color(0.06f, 0.07f, 0.09f, 0.97f));
                GUI.DrawTexture(new Rect(card.center.x - 24f, card.y + 12f, 48f, 48f), UpgradeIcons.For(offers[i]), ScaleMode.ScaleToFit, true);
                GUI.Label(new Rect(card.x + 12, card.y + 64, card.width - 24, 34), (i + 1) + ". " + offers[i].displayName, nameStyle);
                GUI.Label(new Rect(card.x + 12, card.y + 100, card.width - 24, 60), offers[i].description, textStyle);
                var lines = i < offerLines.Count ? offerLines[i] : null;
                for (int l = 0; lines != null && l < lines.Count; l++)
                {
                    string tone = lines[l].better ? "#8CFF9E" : "#FF9A9A";
                    GUI.Label(new Rect(card.x + 8, card.y + 168 + l * 24f, card.width - 16, 24),
                        lines[l].label + ": " + lines[l].before + " → <color=" + tone + "><b>" + lines[l].after + "</b></color>", lineStyle);
                }
                if (Time.unscaledTime - openedAt >= InputDelay && GUI.Button(card, GUIContent.none, GUIStyle.none)) Choose(i);
            }

            GUI.Label(new Rect(0, y + height + 24, Screen.width, 24),
                "1, 2, 3 ou setas e Enter · controle: direcional e A/X · vale até o fim da tentativa", hint);
        }

        static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
