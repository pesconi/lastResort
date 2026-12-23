using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Style;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>
    /// A HUD do visor (fatia 4.3a, desenho em <c>docs/hud/proposta-1.png</c>): vida com valor exato, barra em blocos e
    /// recarga da esquiva embaixo à esquerda; melhorias da tentativa à esquerda; setor, salas, chefão e Fragmentos em cima
    /// à direita; arma embaixo à direita; avisos da porta e da morte. A barra do chefão (<see cref="BossHud"/>) entra no
    /// mesmo Canvas e a legenda da Voz fica na área que <see cref="HudLayout.Voice"/> reserva.
    /// Canvas uGUI montado por código (sem cena nem prefab para manter), acima das telas com pós-processamento e abaixo das
    /// telas em IMGUI. Some nas memórias, nas telas de pausa, compra e fim, e falha junto com o filtro no final.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        const int SortingOrder = 50;
        const float DodgeWidth = 254f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RoomDirector director;

        Canvas canvas;
        CanvasGroup group;
        RectTransform content;
        RectTransform healthPanel, weaponPanel, sectorPanel, upgradeColumn, banner, center;
        SegmentBar healthBar;
        Graphic weaponDrawing;
        WeaponIcon weaponIcon;
        readonly System.Collections.Generic.List<Image> wearMarks = new System.Collections.Generic.List<Image>();
        int shownWear = -1;
        Text healthCurrent, healthMax, dodgeReady, weaponName, sectorTitle, fragments, fragmentsLabel, bannerText, centerText;
        Image dodgeFill;
        Diamond bossPip;
        readonly List<Image> pips = new List<Image>();
        readonly List<Tile> tiles = new List<Tile>();

        struct Tile
        {
            public RectTransform frame;
            public CutPanel panel;
            public Color edge;
            public RectTransform icon;
            public UpgradeData upgrade;
            public Text badge;
        }

        PauseScreen pause;
        BodyShopScreen shop;
        FinalScene final;
        FilterGlitch glitch;
        float failureStart = -1f;
        Vector2 canvasSize;

        int shownHealth = -1, shownMax = -1, shownUpgrades = -1, shownUpgradeRun = -1, shownFragments = -1, shownSector = -1, shownIndex = -1, shownRuns = -1;
        bool shownCleared;
        RoomDirector.Outcome shownStatus = (RoomDirector.Outcome)(-1);

        /// <summary>Quanto a HUD aparece (1 = inteira). A tela de escolha a deixa mais discreta, sem tirá-la.</summary>
        public float Dim { get; set; } = 1f;
        /// <summary>A HUD está na tela.</summary>
        public bool Visible => canvas != null && canvas.enabled && group.alpha > 0f;
        /// <summary>A HUD está falhando (final: o filtro caindo).</summary>
        public bool Failing => failureStart >= 0f && !HudFailure.Finished(Time.unscaledTime - failureStart);
        public string HealthText => healthCurrent == null ? "" : healthCurrent.text + " " + healthMax.text;
        public string SectorText => sectorTitle == null ? "" : sectorTitle.text;
        /// <summary>O desenho da arma em uso.</summary>
        public Graphic WeaponDrawing => weaponDrawing;
        /// <summary>Traços de golpe restantes acesos e quantos há (fumaça).</summary>
        public (int left, int total) WeaponMarks => (Mathf.Max(0, shownWear), wearMarks.Count);
        public string WeaponText => weaponName == null ? "" : weaponName.text;
        public string BannerMessage => banner != null && banner.gameObject.activeSelf ? bannerText.text : "";
        public string CenterMessage => center != null && center.gameObject.activeSelf ? centerText.text : "";
        public int UpgradeTileCount => tiles.Count;
        /// <summary>Nome e selo "×n" de cada quadro de melhoria, na ordem da coluna.</summary>
        public IEnumerable<string> UpgradeEntries
        {
            get { foreach (var t in tiles) yield return t.upgrade.displayName + t.badge.text; }
        }
        /// <summary>Raiz onde a barra do chefão se monta (mesmo Canvas: some e falha junto).</summary>
        public RectTransform Content { get { Build(); return content; } }
        /// <summary>Tamanho em pixels da tela em que a HUD é desenhada.</summary>
        public Vector2 ScreenSize => canvas != null ? canvas.pixelRect.size : new Vector2(Screen.width, Screen.height);
        public Vector2 CanvasSize => HudLayout.CanvasSize(ScreenSize.x, ScreenSize.y);

        /// <summary>Os painéis e quadros visíveis, em pixels da tela (origem no canto de cima à esquerda), para conferir sobreposição.</summary>
        public List<(string name, Rect area)> PanelAreas()
        {
            var areas = new List<(string, Rect)>();
            if (canvas == null) return areas;
            var corners = new Vector3[4];
            foreach (var panel in content.GetComponentsInChildren<CutPanel>())
            {
                panel.rectTransform.GetWorldCorners(corners); // Canvas em overlay: os cantos já estão em pixels, com y para cima.
                areas.Add((panel.name, new Rect(corners[0].x, ScreenSize.y - corners[1].y, corners[2].x - corners[0].x, corners[1].y - corners[0].y)));
            }
            return areas;
        }

        void Start()
        {
            pause = GetComponent<PauseScreen>();
            shop = GetComponent<BodyShopScreen>();
            final = GetComponent<FinalScene>();
            Build();
        }

        void Build()
        {
            if (canvas != null) return;
            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(HudLayout.RefWidth, HudLayout.RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            group = go.GetComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            content = HudUi.Node("Conteudo", go.transform);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = content.offsetMax = Vector2.zero;

            BuildHealth();
            BuildWeapon();
            BuildSector();
            upgradeColumn = HudUi.Node("Melhorias", content);
            HudUi.Write("Titulo", upgradeColumn, new Rect(4, 0, 200, 26), 19, HudUi.Label, spacing: 3f).text = "MELHORIAS";
            upgradeColumn.gameObject.SetActive(false);
            banner = HudUi.Node("Aviso", content);
            bannerText = HudUi.Write("Texto", banner, new Rect(0, 0, 900, 46), 28, Color.white, TextAnchor.MiddleCenter);
            center = HudUi.Node("Centro", content);
            centerText = HudUi.Write("Texto", center, new Rect(0, 0, 1200, 160), 44, Color.white, TextAnchor.MiddleCenter);
            banner.gameObject.SetActive(false);
            center.gameObject.SetActive(false);
        }

        void BuildHealth()
        {
            healthPanel = HudUi.Panel("Vida", content, new Rect(0, 0, 450, 108)).rectTransform;
            HudUi.Write("Rotulo", healthPanel, new Rect(24, 14, 120, 30), 22, HudUi.Label, spacing: 4f).text = "VIDA";
            healthCurrent = HudUi.Write("Atual", healthPanel, new Rect(160, 4, 196, 52), 46, Color.white, TextAnchor.LowerRight);
            healthMax = HudUi.Write("Maxima", healthPanel, new Rect(364, 6, 72, 46), 24, HudUi.Dim, TextAnchor.LowerLeft);
            healthBar = HudUi.Add<SegmentBar>("Blocos", healthPanel, new Rect(24, 58, 410, 22), HudUi.Red);
            HudUi.Write("Esquiva", healthPanel, new Rect(24, 84, 100, 18), 16, HudUi.Dim, spacing: 2f).text = "ESQUIVA";
            HudUi.Add<Image>("Trilho", healthPanel, new Rect(122, 90, DodgeWidth, 7), new Color(0.12f, 0.16f, 0.22f));
            dodgeFill = HudUi.Add<Image>("Recarga", healthPanel, new Rect(122, 90, DodgeWidth, 7), new Color(0.84f, 0.93f, 1f));
            dodgeReady = HudUi.Write("Pronta", healthPanel, new Rect(384, 84, 60, 18), 16, Color.white);
        }

        void BuildWeapon()
        {
            weaponPanel = HudUi.Panel("Arma", content, new Rect(0, 0, 260, 100)).rectTransform;
            HudUi.Write("Rotulo", weaponPanel, new Rect(22, 16, 100, 26), 18, HudUi.Label, spacing: 3f).text = "ARMA";
            weaponName = HudUi.Write("Nome", weaponPanel, new Rect(22, 46, 150, 40), 30, Color.white);
            DrawWeapon(WeaponIcon.Blade);
        }

        /// <summary>Golpes que a arma simples ainda aguenta, um traço por golpe, sob o nome; nada nas que não quebram.</summary>
        void ShowWear(WeaponWear wear)
        {
            if (wearMarks.Count != wear.Total)
            {
                foreach (var mark in wearMarks) Destroy(mark.gameObject);
                wearMarks.Clear();
                float step = Mathf.Min(30f, 140f / Mathf.Max(1, wear.Total));
                for (int i = 0; i < wear.Total; i++) wearMarks.Add(HudUi.Add<Image>("Golpe", weaponPanel, new Rect(23 + i * step, 84, step - 6f, 6), Color.white));
                shownWear = -1;
            }
            if (shownWear == wear.Left) return;
            shownWear = wear.Left;
            for (int i = 0; i < wearMarks.Count; i++)
                wearMarks[i].color = i >= wear.Left ? new Color(0.3f, 0.36f, 0.44f, 0.6f) : wear.Left == 1 ? HudUi.Boss : HudUi.Cyan;
        }

        void DrawWeapon(WeaponIcon icon)
        {
            if (weaponDrawing != null) Destroy(weaponDrawing.gameObject);
            var area = new Rect(166, 12, 76, 76);
            var tone = new Color(0.75f, 0.91f, 1f);
            weaponDrawing = icon switch
            {
                WeaponIcon.Pipe => HudUi.Add<PipeGlyph>("Desenho", weaponPanel, area, tone),
                WeaponIcon.Fist => HudUi.Add<FistGlyph>("Desenho", weaponPanel, area, tone),
                _ => HudUi.Add<BladeGlyph>("Desenho", weaponPanel, area, tone),
            };
            weaponIcon = icon;
        }

        void BuildSector()
        {
            sectorPanel = HudUi.Panel("Setor", content, new Rect(0, 0, 394, 108)).rectTransform;
            sectorTitle = HudUi.Write("Titulo", sectorPanel, new Rect(20, 10, 290, 30), 22, HudUi.Label, spacing: 2f);
            bossPip = HudUi.Add<Diamond>("Chefao", sectorPanel, new Rect(334, 30, 44, 44), HudUi.Boss);
            HudUi.Add<Diamond>("Fragmento", sectorPanel, new Rect(20, 74, 22, 24), HudUi.Gold);
            fragments = HudUi.Write("Quantos", sectorPanel, new Rect(52, 70, 80, 32), 28, HudUi.Gold);
            fragmentsLabel = HudUi.Write("Nome", sectorPanel, new Rect(132, 72, 180, 30), 19, HudUi.GoldDim, bold: false);
            sectorPanel.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (canvas == null || player == null) return;
            bool shown = !MemoryOverlay.AnyShowing && !FinalScene.CreditsShowing
                         && (pause == null || !pause.IsShowing) && (shop == null || !shop.IsShowing)
                         && (director == null || director.Status != RoomDirector.Outcome.CycleComplete);
            UpdateFailure(ref shown);
            if (!Failing) group.alpha = Dim;
            canvas.enabled = shown;
            Layout();
            Refresh();
        }

        /// <summary>No final, quando o botão derruba o filtro, a HUD falha junto e some para sempre.</summary>
        void UpdateFailure(ref bool shown)
        {
            if (final == null || !final.Active || final.Sequence.Stage < FinalStage.Reveal) return;
            if (failureStart < 0f)
            {
                failureStart = Time.unscaledTime;
                glitch = FindAnyObjectByType<FilterGlitch>();
            }
            float since = Time.unscaledTime - failureStart;
            HudFailure.At(since, out float alpha, out float offset);
            group.alpha = alpha;
            content.anchoredPosition = new Vector2(offset, 0f);
            if (HudFailure.Finished(since)) { shown = false; return; }
            if (glitch != null) glitch.Trigger(1f);
        }

        void Layout()
        {
            var size = CanvasSize;
            if (size == canvasSize) return;
            canvasSize = size;
            HudUi.Place(healthPanel, HudLayout.Health(size));
            HudUi.Place(weaponPanel, HudLayout.Weapon(size));
            HudUi.Place(sectorPanel, HudLayout.Sector(size));
            HudUi.Place(upgradeColumn, HudLayout.Upgrades(size));
            HudUi.Place(banner, HudLayout.Banner(size));
            HudUi.Place(center, new Rect((size.x - 1200f) * 0.5f, size.y * 0.34f, 1200f, 160f));
            LayoutTiles();
        }

        void Refresh()
        {
            var health = player.Combatant.Health;
            if (health.Current != shownHealth || health.Max != shownMax)
            {
                shownHealth = health.Current;
                shownMax = health.Max;
                healthCurrent.text = HudText.HealthCurrent(health.Current);
                healthMax.text = HudText.HealthMax(health.Max);
                healthBar.Fraction = health.Fraction;
            }

            float ready = Mathf.Clamp01(player.DodgeReadiness);
            dodgeFill.rectTransform.sizeDelta = new Vector2(DodgeWidth * ready, 7f);
            string dodge = HudText.Dodge(ready);
            if (dodgeReady.text != dodge) dodgeReady.text = dodge;
            if (weaponName.text != player.WeaponName) weaponName.text = player.WeaponName;
            if (weaponIcon != player.WeaponIcon) DrawWeapon(player.WeaponIcon);
            ShowWear(player.Wear);

            if (shownUpgrades != RunState.Upgrades.Count || shownUpgradeRun != RunState.Runs) BuildTiles();
            PulseFusionTiles();
            RefreshSector();
            RefreshMessages();
        }

        void BuildTiles()
        {
            shownUpgrades = RunState.Upgrades.Count;
            shownUpgradeRun = RunState.Runs;
            foreach (var t in tiles)
            {
                t.frame.gameObject.SetActive(false);
                Destroy(t.frame.gameObject);
            }
            tiles.Clear();
            foreach (var stack in HudText.Stack(RunState.Upgrades))
            {
                var stat = stack.Upgrade.modifiers.Length > 0 ? stack.Upgrade.modifiers[0].stat : UpgradeStat.Damage;
                var frame = HudUi.Panel("Melhoria", upgradeColumn, new Rect(0, 0, 72, 72), 14f);
                var edge = stack.Upgrade.isFusion ? UpgradeIcons.FusionColor : UpgradeInfo.ColorOf(UpgradeInfo.CategoryOf(stat));
                frame.Style(14f, 2.5f, HudUi.PanelFill, edge);
                var icon = HudUi.Add<RawImage>("Icone", frame.rectTransform, new Rect(0, 0, 1, 1), Color.white);
                icon.texture = UpgradeIcons.For(stack.Upgrade);
                var badge = HudUi.Write("Vezes", frame.rectTransform, new Rect(0, 0, 1, 1), 22, Color.white, TextAnchor.LowerRight);
                badge.text = stack.Badge;
                badge.fontStyle = FontStyle.Bold;
                tiles.Add(new Tile { frame = frame.rectTransform, panel = frame, edge = edge, icon = icon.rectTransform, upgrade = stack.Upgrade, badge = badge });
            }
            upgradeColumn.gameObject.SetActive(tiles.Count > 0);
            LayoutTiles();
        }

        /// <summary>A moldura da fusão acende quando o efeito dispara e fica forte enquanto ele está armado (ex.: o golpe da Corrida).</summary>
        void PulseFusionTiles()
        {
            var effects = player != null ? player.Fusions : null;
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                if (t.upgrade == null || !t.upgrade.isFusion || t.panel == null) continue;
                float glow = effects != null ? effects.Glow(t.upgrade.fusionEffect, Time.unscaledTime) : 0f;
                t.panel.Style(14f, 2.5f + 3f * glow, Color.Lerp(HudUi.PanelFill, new Color(0.35f, 0.26f, 0.05f, 0.95f), glow),
                    Color.Lerp(t.edge * 0.85f, Color.white, glow * 0.6f));
            }
        }

        void LayoutTiles()
        {
            var areas = HudLayout.UpgradeTiles(CanvasSize, tiles.Count);
            for (int i = 0; i < tiles.Count; i++)
            {
                var area = areas[i];
                HudUi.Place(tiles[i].frame, area);
                float inset = area.width * 0.16f;
                HudUi.Place(tiles[i].icon, new Rect(inset, inset, area.width - 2f * inset, area.height - 2f * inset));
                HudUi.Place(tiles[i].badge.rectTransform, new Rect(0, 0, area.width - 5f, area.height - 3f));
                tiles[i].badge.fontSize = Mathf.RoundToInt(Mathf.Max(20f, area.width * 0.36f));
            }
        }

        void RefreshSector()
        {
            bool run = director != null && RunState.HasRun && (director.HasExit || director.IsFinal);
            if (sectorPanel.gameObject.activeSelf != run) sectorPanel.gameObject.SetActive(run);
            if (!run) return;
            if (BodyState.Currency != shownFragments)
            {
                shownFragments = BodyState.Currency;
                fragments.text = shownFragments.ToString();
                fragmentsLabel.text = BodyState.CurrencyName.ToLowerInvariant();
                HudUi.Place(fragmentsLabel.rectTransform, new Rect(52f + Mathf.Max(30f, fragments.preferredWidth) + 12f, 72f, 180f, 30f));
            }
            bool cleared = director.IsFinal || director.Status == RoomDirector.Outcome.Cleared;
            if (shownSector == RunState.Sector && shownIndex == RunState.Index && shownRuns == RunState.Runs && shownCleared == cleared) return;
            shownSector = RunState.Sector;
            shownIndex = RunState.Index;
            shownRuns = RunState.Runs;
            shownCleared = cleared;
            sectorTitle.text = HudText.SectorTitle(RunState.Sector, director.Sector != null ? director.Sector.placeName : null);

            var states = HudText.Pips(RunState.Sequence.Length, RunState.Index, cleared);
            int rooms = Mathf.Max(0, states.Length - 1); // o último é o chefão: o losango
            while (pips.Count < rooms) pips.Add(HudUi.Add<Image>("Sala", sectorPanel, new Rect(0, 0, 1, 1), Color.white));
            float step = rooms > 0 ? Mathf.Min(34f, 300f / rooms) : 0f;
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < rooms);
                if (i >= rooms) continue;
                HudUi.Place(pips[i].rectTransform, new Rect(20f + i * step, 48f, step - 7f, 10f));
                pips[i].color = states[i] == RoomPip.Done ? HudUi.Cyan : states[i] == RoomPip.Current ? Color.white : new Color(0.16f, 0.24f, 0.34f);
            }
            bool boss = states.Length > 0 && states[states.Length - 1] != RoomPip.Pending;
            bossPip.color = boss ? HudUi.Boss : new Color(0.45f, 0.19f, 0.16f);
        }

        void RefreshMessages()
        {
            if (director == null || director.Status == shownStatus) return;
            shownStatus = director.Status;
            string top = null, middle = null;
            if (!director.IsFinal)
            {
                if (director.Status == RoomDirector.Outcome.PlayerDied) middle = "Morreu. Voltando ao início..." + DeathYield();
                else if (director.Status == RoomDirector.Outcome.Cleared)
                {
                    if (director.HasExit && RunState.HasRun)
                        top = !RunState.IsLastRoom ? "Porta aberta: siga para a próxima sala"
                            : director.NextSector != null ? "Chefão vencido: a porta leva ao setor " + director.NextSector.number
                            : "Chefão vencido: a porta leva ao fim do ciclo";
                    else top = "Sala limpa";
                }
            }
            banner.gameObject.SetActive(top != null);
            if (top != null) bannerText.text = top;
            center.gameObject.SetActive(middle != null);
            if (middle != null) centerText.text = middle;
        }

        /// <summary>Quanto a tentativa que acabou de terminar rendeu para o corpo.</summary>
        static string DeathYield()
        {
            var last = AttemptLog.Last;
            if (last == null || BodyState.Catalog == null) return "";
            return "\nA tentativa rendeu +" + last.currencyEarned + " " + BodyState.CurrencyName + " (saldo " + BodyState.Currency + ")";
        }
    }
}
