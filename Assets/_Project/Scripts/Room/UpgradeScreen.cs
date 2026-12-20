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
    /// Desenho refinado da 4.3e: <see cref="UpgradeChoiceView"/> (uGUI) sobre <see cref="ChoiceBackdrop"/> (sala desfocada); aqui fica só a lógica.
    /// </summary>
    public sealed class UpgradeScreen : MonoBehaviour
    {
        // Tempo (real) antes de aceitar a escolha, para o último ataque não escolher sem querer.
        const float InputDelay = 0.35f;
        /// <summary>Quanto a HUD aparece enquanto a escolha está aberta (mais discreta, ainda legível).</summary>
        public const float ChoiceHudDim = 0.55f;

        [SerializeField] private UpgradeCatalog catalog;
        [SerializeField] private RoomDirector director;
        [SerializeField] private PlayerController player;

        readonly List<UpgradeData> offers = new List<UpgradeData>();
        readonly List<UpgradePick> cards = new List<UpgradePick>();
        readonly List<List<UpgradeLine>> offerLines = new List<List<UpgradeLine>>();
        int selected;
        float openedAt;
        readonly List<ChoiceCardModel> models = new List<ChoiceCardModel>();
        readonly ChoiceBackdrop backdrop = new ChoiceBackdrop();
        readonly UpgradeChoiceView view = new UpgradeChoiceView();
        CombatHud hud;
        Vector2 lastMouse;

        public bool IsShowing { get; private set; }
        /// <summary>A oferta aberta é um dilema (as cartas são todas pactos).</summary>
        public bool IsDilemma { get; private set; }
        /// <summary>As melhorias da oferta aberta (uma por carta).</summary>
        public IReadOnlyList<UpgradeData> Offers => offers;
        /// <summary>As cartas da oferta aberta, com nível e qualidade.</summary>
        public IReadOnlyList<UpgradePick> Cards => cards;

        /// <summary>As linhas "antes -> depois" de cada opção aberta, já contando o que a tentativa acumulou.</summary>
        public IReadOnlyList<List<UpgradeLine>> OfferLines => offerLines;
        /// <summary>O que cada carta aberta escreve (faixa, nível, números e barras), na ordem das cartas.</summary>
        public IReadOnlyList<ChoiceCardModel> Models => models;
        /// <summary>O desenho da tela (só leitura, para as fumaças e as capturas).</summary>
        public UpgradeChoiceView View => view;
        /// <summary>A carta selecionada.</summary>
        public int Selected => selected;
        /// <summary>A animação de entrada e de giro dos números terminou (ou foi pulada).</summary>
        public bool AnimationDone => !IsShowing || view.AnimationDone(Time.unscaledTime);
        public bool HasBackdropBlur => backdrop.HasBlur;

        void OnEnable()
        {
            if (director != null) director.Cleared += Open;
        }

        void OnDisable()
        {
            if (director != null) director.Cleared -= Open;
            if (IsShowing) Time.timeScale = 1f;
            IsShowing = false;
            Hide();
        }

        void OnDestroy()
        {
            view.Destroy();
            backdrop.Destroy();
        }

        void Hide()
        {
            view.Hide();
            backdrop.Hide();
            if (hud == null) hud = GetComponent<CombatHud>();
            if (hud != null) hud.Dim = 1f;
        }

        void Start()
        {
            // Atalho de teste "fusoes" (4.3d): a tentativa já começa com as duas melhorias de cada fusão.
            if (TestStart.FusionTest && catalog != null && RunState.OffersOpened == 0 && RunState.Upgrades.Count == 0)
            {
                foreach (var fusion in catalog.fusions)
                    if (fusion != null && fusion.requires != null)
                        foreach (var need in fusion.requires)
                            if (need != null && RunState.Upgrades.LevelOf(need) == 0) RunState.AddUpgrade(need);
                if (player != null) player.ApplyUpgrades(RunState.Upgrades);
            }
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
                rules.pactChance = TestStart.FusionTest ? 0f : TestStart.BurstPactChance;
                rules.dilemmaChance = TestStart.FusionTest ? 0f : TestStart.BurstDilemmaChance;
            }
            int seed = RunState.Seed ^ (RunState.Index * 7919) ^ RunState.Upgrades.Count ^ (RunState.OffersOpened * 104729);
            var offer = UpgradeOffers.Plan(catalog.upgrades, catalog.fusions, RunState.OfferedFusions, RunState.Upgrades.Picks, player.BaseTuning, rules, catalog.offerCount,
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
            models.Clear();
            var rules2 = catalog.RulesOrDefault;
            foreach (var card in cards) models.Add(ChoiceCardModel.Build(player.BaseTuning, RunState.Upgrades.Picks, card, rules2));
            IsDilemma = offer.dilemma;
            RunState.NoteOffer(offer.dilemma, offer.fusion);
            AttemptLog.UpgradesOffered(cards, offer.dilemma);
            selected = 0;
            openedAt = Time.unscaledTime;
            IsShowing = true;
            var mouse = Mouse.current;
            lastMouse = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            backdrop.Show(transform);
            view.Show(transform, models, IsDilemma, selected, openedAt);
            if (hud == null) hud = GetComponent<CombatHud>();
            if (hud != null) hud.Dim = ChoiceHudDim;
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
            Hide();
            Time.timeScale = 1f;
            if (TestStart.UpgradeBurst && RunState.OffersOpened < TestStart.UpgradeBurstOffers) Open();
        }

        void Update()
        {
            if (!IsShowing) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            float now = Time.unscaledTime;
            // Qualquer tecla ou botão pula a animação (a escolha em si só vale depois da pausa de segurança).
            if (!view.AnimationDone(now) && (keyboard != null && keyboard.anyKey.wasPressedThisFrame || pad != null && AnyPadButton(pad)))
                view.Skip(now);
            view.Tick(now, Time.unscaledDeltaTime);
            if (now - openedAt < InputDelay) return;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                var position = mouse.position.ReadValue();
                if ((position - lastMouse).sqrMagnitude > 4f)
                {
                    lastMouse = position;
                    int over = view.CardAt(position);
                    if (over >= 0 && over != selected) Select(over);
                }
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    int at = view.CardAt(position);
                    if (at >= 0) { Choose(at); return; }
                }
            }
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
            if (left) Select((selected + cards.Count - 1) % cards.Count);
            if (right) Select((selected + 1) % cards.Count);
            if (left || right) AudioService.Play(SoundCue.MenuMove);

            bool confirm = (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (confirm) Choose(selected);
        }

        /// <summary>Seleciona a carta <paramref name="index"/> (sem escolher): ela sobe e o número dela gira.</summary>
        public void Select(int index)
        {
            if (!IsShowing || index < 0 || index >= cards.Count || index == selected) return;
            selected = index;
            view.Select(index, Time.unscaledTime);
        }

        static bool AnyPadButton(Gamepad pad)
        {
            foreach (var control in pad.allControls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && button.wasPressedThisFrame) return true;
            return false;
        }

        // Mantém o jogo parado mesmo que o congelamento do impacto devolva o tempo no mesmo quadro.
        void LateUpdate()
        {
            if (IsShowing) Time.timeScale = 0f;
        }
    }
}
