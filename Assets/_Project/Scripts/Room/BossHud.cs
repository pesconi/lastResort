using System.Collections.Generic;
using LastResort.Enemies;
using LastResort.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>
    /// O chefão no alto da HUD (vale para os três): nome, barra com uma marca em cada limiar de fase, o trecho claro do
    /// dano recente e um losango por fase, com o da fase atual aceso. Só aparece com um chefão vivo na sala.
    /// Monta-se no Canvas da <see cref="CombatHud"/>, então some e falha junto com o resto.
    /// </summary>
    public sealed class BossHud : MonoBehaviour
    {
        const float BarWidth = 804f;

        [SerializeField] private RoomDirector director;

        readonly DamageTrail trail = new DamageTrail();
        readonly List<Diamond> phases = new List<Diamond>();
        readonly List<Image> marks = new List<Image>();
        CombatHud hud;
        RectTransform panel;
        Text bossName;
        Image fill, recent;
        BossBrain shown;
        int shownPhase = -1;
        Vector2 canvasSize;

        /// <summary>A barra está na tela.</summary>
        public bool Showing => panel != null && panel.gameObject.activeInHierarchy;
        public string NameText => bossName == null ? "" : bossName.text;
        public float HealthShown => fill == null ? 0f : fill.rectTransform.sizeDelta.x / BarWidth;
        public float TrailShown => recent == null ? 0f : recent.rectTransform.sizeDelta.x / BarWidth;
        public int PhaseMarks { get; private set; }
        /// <summary>Fase com o losango aceso, a partir de 0.</summary>
        public int LitPhase => shownPhase;

        void LateUpdate()
        {
            var boss = BossBrain.Current;
            bool alive = boss != null && boss.Combatant != null && !boss.Combatant.IsDead;
            if (!alive)
            {
                if (panel != null) panel.gameObject.SetActive(false);
                return;
            }
            if (panel == null && !Build()) return;
            panel.gameObject.SetActive(true);
            if (hud.CanvasSize != canvasSize)
            {
                canvasSize = hud.CanvasSize;
                HudUi.Place(panel, HudLayout.Boss(canvasSize));
            }

            if (boss != shown) Show(boss);
            float fraction = Mathf.Clamp01(boss.HealthFraction);
            trail.Tick(fraction, Time.deltaTime);
            fill.rectTransform.sizeDelta = new Vector2(BarWidth * fraction, 16f);
            recent.rectTransform.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(trail.Value), 16f);
            if (shownPhase == boss.Phase) return;
            shownPhase = boss.Phase;
            for (int i = 0; i < phases.Count; i++) phases[i].color = i == shownPhase ? HudUi.Boss : new Color(0.38f, 0.19f, 0.19f);
        }

        bool Build()
        {
            hud = GetComponent<CombatHud>();
            if (hud == null) hud = FindAnyObjectByType<CombatHud>();
            if (hud == null) return false;
            panel = HudUi.Node("Chefao", hud.Content);
            bossName = HudUi.Write("Nome", panel, new Rect(0, 0, 816, 46), 38, Color.white, TextAnchor.MiddleCenter, 12f);
            HudUi.Panel("Barra Chefao", panel, new Rect(0, 52, 816, 28), 10f);
            recent = HudUi.Add<Image>("Recente", panel, new Rect(6, 58, BarWidth, 16), new Color(0.72f, 0.73f, 0.76f));
            fill = HudUi.Add<Image>("Vida", panel, new Rect(6, 58, BarWidth, 16), HudUi.Boss);
            return true;
        }

        void Show(BossBrain boss)
        {
            shown = boss;
            shownPhase = -1;
            trail.Reset(Mathf.Clamp01(boss.HealthFraction));
            bossName.text = HudText.BossName(director != null && director.Sector != null ? director.Sector.bossName : null);
            PhaseMarks = boss.PhaseCount - 1;
            while (marks.Count < PhaseMarks) marks.Add(HudUi.Add<Image>("Marca", panel, new Rect(0, 46, 3, 40), Color.white));
            for (int i = 0; i < marks.Count; i++)
            {
                marks[i].gameObject.SetActive(i < PhaseMarks);
                if (i < PhaseMarks) HudUi.Place(marks[i].rectTransform, new Rect(6f + BarWidth * boss.Threshold(i) - 1.5f, 46f, 3f, 40f));
            }
            while (phases.Count < boss.PhaseCount) phases.Add(HudUi.Add<Diamond>("Fase", panel, new Rect(0, 90, 14, 14), Color.white));
            for (int i = 0; i < phases.Count; i++)
            {
                phases[i].gameObject.SetActive(i < boss.PhaseCount);
                HudUi.Place(phases[i].rectTransform, new Rect(408f + (i - (boss.PhaseCount - 1) * 0.5f) * 24f - 7f, 90f, 14f, 14f));
            }
        }
    }
}
