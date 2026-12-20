using LastResort.Core;
using LastResort.Feedback;
using System.Collections.Generic;
using LastResort.Data;
using LastResort.Hud;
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
        readonly List<UpgradePick> cards = new List<UpgradePick>();
        readonly List<List<UpgradeLine>> offerLines = new List<List<UpgradeLine>>();
        int selected;
        float openedAt;
        float styleScale = -1f;
        GUIStyle title, header, nameStyle, textStyle, lineStyle, hint;

        public bool IsShowing { get; private set; }
        /// <summary>A oferta aberta é um dilema (as cartas são todas pactos).</summary>
        public bool IsDilemma { get; private set; }
        /// <summary>As melhorias da oferta aberta (uma por carta).</summary>
        public IReadOnlyList<UpgradeData> Offers => offers;
        /// <summary>As cartas da oferta aberta, com nível e qualidade.</summary>
        public IReadOnlyList<UpgradePick> Cards => cards;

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

        void Start()
        {
            // Atalho de teste "melhorias": várias ofertas seguidas logo na cápsula.
            if (TestStart.UpgradeBurst && RunState.OffersOpened < TestStart.UpgradeBurstOffers) Open();
        }

        /// <summary>Abre a escolha com uma oferta nova (é o que a sala limpa chama; as fumaças e o atalho de teste também).</summary>
        public void Open()
        {
            // Na última sala a tentativa recomeça logo depois: não há para que escolher.
            if (catalog == null || player == null || player.IsDead || RunState.IsLastRoom) return;
            var rules = catalog.RulesOrDefault;
            if (TestStart.UpgradeBurst)
            {
                // Só no atalho de teste: pacto e dilema mais frequentes para ver todos os casos em poucas ofertas (o asset não muda).
                rules = Instantiate(rules);
                rules.pactChance = TestStart.BurstPactChance;
                rules.dilemmaChance = TestStart.BurstDilemmaChance;
            }
            int seed = RunState.Seed ^ (RunState.Index * 7919) ^ RunState.Upgrades.Count ^ (RunState.OffersOpened * 104729);
            var offer = UpgradeOffers.Plan(catalog.upgrades, RunState.Upgrades.Picks, player.BaseTuning, rules, catalog.offerCount,
                RunState.OffersOpened + 1, RunState.LastOfferWasDilemma, new System.Random(seed));
            if (offer.cards.Count == 0) return;
            offers.Clear();
            cards.Clear();
            offerLines.Clear();
            cards.AddRange(offer.cards);
            foreach (var card in cards)
            {
                offers.Add(card.data);
                offerLines.Add(UpgradeInfo.Describe(player.BaseTuning, RunState.Upgrades.Picks, card));
            }
            IsDilemma = offer.dilemma;
            RunState.NoteOffer(offer.dilemma);
            AttemptLog.UpgradesOffered(cards, offer.dilemma);
            selected = 0;
            openedAt = Time.unscaledTime;
            IsShowing = true;
        }

        /// <summary>Escolhe a opção <paramref name="index"/>: guarda na tentativa, aplica no jogador e solta o jogo.</summary>
        public void Choose(int index)
        {
            if (!IsShowing || index < 0 || index >= cards.Count) return;
            var pick = cards[index];
            RunState.AddPick(pick);
            AttemptLog.UpgradeChosen(pick);
            AudioService.Play(SoundCue.UpgradeChosen);
            player.ApplyUpgrades(RunState.Upgrades);
            IsShowing = false;
            Time.timeScale = 1f;
            if (TestStart.UpgradeBurst && RunState.OffersOpened < TestStart.UpgradeBurstOffers) Open();
        }

        void Update()
        {
            if (!IsShowing) return;
            if (Time.unscaledTime - openedAt < InputDelay) return;

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            for (int i = 0; i < cards.Count && i < 9; i++)
                if (keyboard != null && (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame))
                {
                    Choose(i);
                    return;
                }

            bool left = (keyboard != null && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame))
                        || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (keyboard != null && (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame))
                         || (pad != null && pad.dpad.right.wasPressedThisFrame);
            if (left) selected = (selected + cards.Count - 1) % cards.Count;
            if (right) selected = (selected + 1) % cards.Count;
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

        static readonly Color Gold = new Color(1f, 0.82f, 0.25f), Grey = new Color(0.6f, 0.66f, 0.74f), Blood = new Color(1f, 0.33f, 0.4f);

        /// <summary>Cor da qualidade da carta (o rótulo em texto vai junto: a cor nunca é a única pista).</summary>
        public static Color QualityColor(UpgradePick pick) =>
            pick.IsPact ? Blood : pick.quality == UpgradeQuality.Rare ? Gold : pick.quality == UpgradeQuality.Weak ? Grey : new Color(0.7f, 0.85f, 1f);

        void BuildStyles(float s)
        {
            if (Mathf.Approximately(s, styleScale) && title != null) return;
            styleScale = s;
            int F(float size) => Mathf.Max(10, Mathf.RoundToInt(size * s));
            title = new GUIStyle(GUI.skin.label) { fontSize = F(34), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            header = new GUIStyle(GUI.skin.label) { fontSize = F(21), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            nameStyle = new GUIStyle(GUI.skin.label) { fontSize = F(29), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = F(20), alignment = TextAnchor.UpperCenter, wordWrap = true };
            lineStyle = new GUIStyle(GUI.skin.label) { fontSize = F(20), alignment = TextAnchor.MiddleCenter, wordWrap = false, richText = true };
            hint = new GUIStyle(GUI.skin.label) { fontSize = F(19), alignment = TextAnchor.MiddleCenter };
        }

        void OnGUI()
        {
            if (!IsShowing) return;
            float s = HudLayout.Scale(Screen.width, Screen.height);
            BuildStyles(s);
            var layout = HudLayout.UpgradeChoice(HudLayout.CanvasSize(Screen.width, Screen.height), cards.Count);
            Rect P(Rect r) => HudLayout.ToScreen(r, Screen.width, Screen.height);

            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
            GUI.Label(P(layout.title), IsDilemma ? "Dilema: toda carta tem um custo" : "Sala limpa: escolha uma melhoria", title);

            for (int i = 0; i < cards.Count; i++)
            {
                var pick = cards[i];
                var area = layout.cards[i];
                Rect Local(float x, float y, float w, float h) => P(new Rect(area.x + x, area.y + y, w, h));
                bool active = i == selected;
                Color tone = QualityColor(pick);
                var card = P(area);
                Fill(card, active ? new Color(0.95f, 0.55f, 0.2f, 0.95f) : new Color(tone.r * 0.55f, tone.g * 0.55f, tone.b * 0.55f, 0.95f));
                Fill(Local(4, 4, area.width - 8, area.height - 8), new Color(0.06f, 0.07f, 0.09f, 0.97f));
                Fill(Local(4, 4, area.width - 8, 40), new Color(tone.r * 0.35f, tone.g * 0.35f, tone.b * 0.35f, 1f));
                header.normal.textColor = tone;
                GUI.Label(Local(4, 4, area.width - 8, 40), UpgradeInfo.QualityHeader(pick, catalog.RulesOrDefault), header);
                GUI.DrawTexture(Local(area.width * 0.5f - 36f, 52f, 72f, 72f), UpgradeIcons.For(pick.data), ScaleMode.ScaleToFit, true);
                nameStyle.normal.textColor = Color.white;
                GUI.Label(Local(12, 128, area.width - 24, 44), (i + 1) + ". " + pick.data.displayName, nameStyle);
                textStyle.normal.textColor = tone;
                GUI.Label(Local(12, 174, area.width - 24, 30), UpgradeInfo.LevelLine(pick), textStyle);
                textStyle.normal.textColor = new Color(0.86f, 0.88f, 0.92f);
                bool showText = pick.level <= 1;
                float linesY = showText ? 306f : 214f;
                if (showText) GUI.Label(Local(14, 208, area.width - 28, 92), pick.data.description, textStyle);
                var lines = i < offerLines.Count ? offerLines[i] : null;
                for (int l = 0; lines != null && l < lines.Count; l++)
                {
                    string color = lines[l].better ? "#8CFF9E" : "#FF9A9A";
                    GUI.Label(Local(8, linesY + l * 36f, area.width - 16, 34f),
                        lines[l].label + ": " + lines[l].before + " → <color=" + color + "><b>" + lines[l].after + "</b></color>", lineStyle);
                }
                if (Time.unscaledTime - openedAt >= InputDelay && GUI.Button(card, GUIContent.none, GUIStyle.none)) Choose(i);
            }

            GUI.Label(P(layout.hint), (IsDilemma ? "Não dá para pular. " : "") + "1, 2, 3 ou setas e Enter · controle: direcional e A/X · vale até o fim da tentativa", hint);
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
