using System.Collections.Generic;
using LastResort.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>
    /// O desenho da tela de escolha refinada (4.3e), em uGUI montado por código, no mesmo visor da HUD: cartas de vidro escuro
    /// com cantos cortados e borda fina, cor pela faixa com o rótulo escrito, nível em três quadradinhos, ícone em hexágono,
    /// números com barrinhas antes/depois, teclas desenhadas. Só desenha: o que cada carta diz vem de <see cref="ChoiceCardModel"/>
    /// e as posições de <see cref="HudLayout"/>. Todo o tempo é real (a tela roda com o jogo parado) e a animação pode ser pulada.
    /// </summary>
    public sealed class UpgradeChoiceView
    {
        public const int SortingOrder = 60;
        static readonly Color Bracket = new Color(1f, 0.93f, 0.72f);

        sealed class Card
        {
            public RectTransform root;
            public CanvasGroup group;
            public CutPanel body, glow;
            public Text label;
            public readonly List<ChoiceWidgets.Row> rows = new List<ChoiceWidgets.Row>();
            public readonly List<Image> brackets = new List<Image>();
            public Rect area;
            public float lift, selectedAt = -1f;
            public ChoiceCardModel model;
        }

        GameObject root;
        RectTransform content;
        readonly List<Card> cards = new List<Card>();
        List<ChoiceCardModel> models = new List<ChoiceCardModel>();
        bool dilemma;
        float openedAt;
        bool skipped;
        float skippedAt = -1f;
        int selected;
        Vector2 builtFor;
        Text title, eyebrow;

        public bool Visible => root != null && root.activeSelf;
        public int CardCount => cards.Count;
        public string TitleText => title == null ? "" : title.text;
        public string EyebrowText => eyebrow == null ? "" : eyebrow.text;
        /// <summary>A animação de entrada e de giro dos números terminou (ou foi pulada).</summary>
        public bool AnimationDone(float now) => skipped || ChoiceMotion.Finished(now - openedAt, models.Count);
        /// <summary>Os rótulos escritos das faixas, na ordem das cartas.</summary>
        public IEnumerable<string> TierLabels { get { foreach (var c in cards) yield return c.label.text; } }
        /// <summary>O texto mostrado de cada número da carta (já com o giro, se ainda está girando).</summary>
        public IEnumerable<string> RowTexts(int card) { foreach (var r in cards[card].rows) yield return r.value.text; }
        public Rect CardArea(int card) => cards[card].area;

        public void Show(Transform parent, List<ChoiceCardModel> cardModels, bool isDilemma, int selectedIndex, float now)
        {
            models = cardModels;
            dilemma = isDilemma;
            selected = selectedIndex;
            openedAt = now;
            skipped = false;
            skippedAt = -1f;
            if (root == null)
            {
                root = new GameObject("Escolha", typeof(Canvas), typeof(CanvasScaler));
                root.transform.SetParent(parent, false);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(HudLayout.RefWidth, HudLayout.RefHeight);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            root.SetActive(true);
            Build();
            Tick(now, 0f);
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
            root = null;
        }

        public void Skip(float now)
        {
            skipped = true;
            skippedAt = now;
        }

        /// <summary>Muda a carta selecionada: ela sobe, brilha e o número dela gira de novo.</summary>
        public void Select(int index, float now)
        {
            if (index == selected || index < 0 || index >= cards.Count) return;
            selected = index;
            cards[index].selectedAt = now;
        }

        /// <summary>Qual carta está sob o ponto (em pixels da tela, origem embaixo à esquerda, como o mouse); -1 se nenhuma.</summary>
        public int CardAt(Vector2 mouse)
        {
            var point = new Vector2(mouse.x, Screen.height - mouse.y);
            for (int i = 0; i < cards.Count; i++)
                if (HudLayout.ToScreen(cards[i].area, Screen.width, Screen.height).Contains(point)) return i;
            return -1;
        }

        // ---------------------------------------------------------------- montagem

        void Build()
        {
            if (content != null) Object.Destroy(content.gameObject);
            cards.Clear();
            content = HudUi.Node("Conteudo", root.transform);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = content.offsetMax = Vector2.zero;

            var canvas = HudLayout.CanvasSize(Screen.width, Screen.height);
            builtFor = canvas;
            var layout = HudLayout.UpgradeChoice(canvas, models.Count);
            BuildTitle(layout);
            for (int i = 0; i < models.Count; i++) cards.Add(BuildCard(models[i], layout.cards[i]));
            BuildHint(layout.hint);
            if (selected >= 0 && selected < cards.Count) cards[selected].lift = 1f;
        }

        void BuildTitle(HudLayout.ChoiceLayout layout)
        {
            var eyebrowArea = layout.Eyebrow;
            eyebrow = HudUi.Write("Sobretitulo", content, eyebrowArea, 24, new Color(0.45f, 0.82f, 1f), TextAnchor.MiddleCenter, spacing: 10f);
            eyebrow.text = ChoiceHint.Eyebrow();
            float half = (eyebrow.preferredWidth + 10f * eyebrow.text.Length) * 0.5f + 24f;
            float cx = eyebrowArea.center.x, lineWidth = 120f, y = eyebrowArea.center.y;
            var lineColor = new Color(0.3f, 0.6f, 0.85f, 0.8f);
            HudUi.Add<Image>("LinhaE", content, new Rect(cx - half - lineWidth, y, lineWidth, 2f), lineColor);
            HudUi.Add<Image>("LinhaD", content, new Rect(cx + half, y, lineWidth, 2f), lineColor);
            title = HudUi.Write("Titulo", content, layout.Heading, 50, Color.white, TextAnchor.MiddleCenter, spacing: 1.5f);
            title.text = ChoiceHint.Title(dilemma);
        }

        Card BuildCard(ChoiceCardModel model, Rect area)
        {
            var style = model.Style;
            var card = new Card { model = model, area = area };
            card.root = HudUi.Node("Carta", content);
            HudUi.Place(card.root, area);
            card.group = card.root.gameObject.AddComponent<CanvasGroup>();
            card.glow = HudUi.Panel("Brilho", card.root, new Rect(-7f, -7f, area.width + 14f, area.height + 14f), 26f);
            card.glow.Style(26f, 7f, new Color(0f, 0f, 0f, 0f), style.glow);
            card.body = HudUi.Panel("Corpo", card.root, new Rect(0, 0, area.width, area.height), 24f);
            var parts = HudLayout.ChoiceCard(area.size, model.rows.Count, CountSections(model), SectionRows(model), !string.IsNullOrEmpty(model.preview));

            // faixa de cima com o rótulo e os quadradinhos de nível
            HudUi.Add<Image>("Faixa", card.root, new Rect(24f, 3f, area.width - 27f, parts.header.height - 3f), style.header);
            HudUi.Add<Image>("Linha", card.root, new Rect(24f, 0f, area.width - 24f, 3f), style.edge);
            HudUi.Add<Diamond>("Marca", card.root, new Rect(parts.label.x + 22f, 14f, 12f, 14f), style.label);
            card.label = HudUi.Write("Rotulo", card.root, new Rect(parts.label.x + 42f, 0f, parts.label.width, parts.header.height), 21, style.label, spacing: 5f);
            card.label.text = model.tierLabel;
            if (model.squares > 0) ChoiceWidgets.Squares(card.root, model, parts.squares, style.edge);
            else HudUi.Write("SemNivel", card.root, new Rect(parts.squares.x - 40f, 0, parts.squares.width + 40f, parts.header.height), 17,
                ChoiceStyles.Soft * 0.8f, TextAnchor.MiddleRight, spacing: 2.5f, bold: false).text = model.noLevelText;

            var icon = HudUi.Add<RawImage>("Icone", card.root, parts.glow, Color.white);
            icon.texture = LastResort.Data.UpgradeIcons.For(model.pick.data);
            var nameText = HudUi.Write("Nome", card.root, parts.name, 38, Color.white, TextAnchor.MiddleCenter, spacing: 0f);
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 22;
            nameText.resizeTextMaxSize = 38;
            nameText.text = model.name;
            HudUi.Write("Nivel", card.root, parts.level, 21, model.IsPact ? style.label : style.label, TextAnchor.MiddleCenter, spacing: 1f, bold: false).text = model.levelLine;
            var description = HudUi.Write("Descricao", card.root, parts.description, 21, ChoiceStyles.Soft, TextAnchor.UpperCenter, bold: false);
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.text = model.description;

            if (!string.IsNullOrEmpty(model.fusionNote))
            {
                var note = HudUi.Write("Fusao", card.root, new Rect(parts.description.x, parts.description.yMax + 14f, parts.description.width, 110f), 20, style.label,
                    TextAnchor.UpperCenter, spacing: 1f, bold: false);
                note.horizontalOverflow = HorizontalWrapMode.Wrap;
                note.text = model.fusionNote;
            }

            int section = 0;
            for (int i = 0; i < model.rows.Count; i++)
            {
                var data = model.rows[i];
                if (!string.IsNullOrEmpty(data.section))
                {
                    bool gain = data.section == "GANHO";
                    HudUi.Write("Grupo", card.root, parts.sections[section++], 17, gain ? ChoiceStyles.Gain : ChoiceStyles.Cost, TextAnchor.LowerLeft, spacing: 4f)
                        .text = data.section;
                }
                card.rows.Add(ChoiceWidgets.BuildRow(card.root, data, parts.rows[i], parts.rowHeight));
            }
            if (!string.IsNullOrEmpty(model.preview))
                HudUi.Write("Previa", card.root, parts.preview, 19, ChoiceStyles.Soft * 0.78f, TextAnchor.MiddleCenter, bold: false).text = model.preview;

            // a tecla da carta (1, 2, 3)
            var key = HudUi.Panel("Tecla", card.root, parts.key, 7f);
            key.Style(7f, 2f, new Color(0.04f, 0.07f, 0.13f, 0.9f), style.edge);
            HudUi.Write("Numero", card.root, parts.key, 24, Color.white, TextAnchor.MiddleCenter).text = (models.IndexOf(model) + 1).ToString();

            // cantos de mira da carta selecionada
            float inset = -9f, len = 30f, thick = 3f;
            AddBracket(card, new Rect(inset, inset, len, thick)); AddBracket(card, new Rect(inset, inset, thick, len));
            AddBracket(card, new Rect(area.width - inset - len, inset, len, thick)); AddBracket(card, new Rect(area.width - inset - thick, inset, thick, len));
            AddBracket(card, new Rect(inset, area.height - inset - thick, len, thick)); AddBracket(card, new Rect(inset, area.height - inset - len, thick, len));
            AddBracket(card, new Rect(area.width - inset - len, area.height - inset - thick, len, thick));
            AddBracket(card, new Rect(area.width - inset - thick, area.height - inset - len, thick, len));
            return card;
        }

        static int CountSections(ChoiceCardModel model)
        {
            int n = 0;
            foreach (var r in model.rows) if (!string.IsNullOrEmpty(r.section)) n++;
            return n;
        }

        static int[] SectionRows(ChoiceCardModel model)
        {
            var list = new List<int>();
            for (int i = 0; i < model.rows.Count; i++) if (!string.IsNullOrEmpty(model.rows[i].section)) list.Add(i);
            return list.ToArray();
        }

        void AddBracket(Card card, Rect rect)
        {
            var image = HudUi.Add<Image>("Mira", card.root, rect, Bracket);
            card.brackets.Add(image);
        }

        void BuildHint(Rect area) => ChoiceWidgets.Hint(content, area, ChoiceHint.Pieces(models.Count, dilemma));

        // ---------------------------------------------------------------- tempo

        /// <summary>Anda a tela um quadro: entrada das cartas, subida da selecionada e giro dos números (tudo em tempo real).</summary>
        public void Tick(float now, float deltaUnscaled)
        {
            if (root == null || !root.activeSelf) return;
            if (HudLayout.CanvasSize(Screen.width, Screen.height) != builtFor) Build(); // a janela mudou de tamanho
            float elapsed = skipped ? 1000f : now - openedAt;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                bool isSelected = i == selected;
                card.lift = ChoiceMotion.Lift(card.lift, isSelected, deltaUnscaled);
                float entry = ChoiceMotion.Entry(elapsed, i);
                card.group.alpha = entry * (0.82f + 0.18f * card.lift);
                var at = card.area;
                at.y += 30f * (1f - entry) - 16f * card.lift;
                HudUi.Place(card.root, at);
                var edge = card.model.Style.edge;
                card.body.Style(24f, 2f + card.lift, ChoiceStyles.GlassFill, Color.Lerp(edge * 0.7f, edge, card.lift));
                card.glow.Style(26f, 7f, new Color(0f, 0f, 0f, 0f), new Color(edge.r, edge.g, edge.b, 0.05f + 0.3f * card.lift));
                foreach (var b in card.brackets) b.color = new Color(Bracket.r, Bracket.g, Bracket.b, card.lift);

                float spin = card.selectedAt >= 0f && card.selectedAt >= skippedAt ? ChoiceMotion.SpinFrom(now - card.selectedAt) : ChoiceMotion.Spin(elapsed, i);
                foreach (var row in card.rows) ChoiceWidgets.ApplyRow(row, spin);
            }
        }

    }
}
