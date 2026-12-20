using LastResort.Feedback;
using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Hud;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// A Voz: uma faixa de texto no pé da tela, entre os painéis da HUD (e o áudio, quando houver) nos momentos da bíblia: o começo, o aviso do
    /// chefão, o chefão vencido e depois de cada morte (a fala muda se a tentativa foi mais longe que a anterior).
    /// Espera a tela de memória terminar para falar. Textos e áudio provisórios vêm marcados na faixa.
    /// IMGUI provisório, como o resto da interface.
    /// </summary>
    public sealed class VoiceBanner : MonoBehaviour
    {
        [SerializeField] private RoomDirector director;
        [Tooltip("Tela de memória (opcional): a Voz espera ela fechar.")]
        [SerializeField] private MemoryOverlay memory;

        /// <summary>As falas do setor; sem elas, a Voz fica calada.</summary>
        VoiceCatalog Catalog => director != null && director.Sector != null ? director.Sector.voice : null;

        VoiceLineData line;
        readonly Queue<VoiceLineData> queued = new Queue<VoiceLineData>();
        float shownAt = -1f;
        GUIStyle label, mark;
        float styledScale;

        /// <summary>A área da tela reservada à legenda (a HUD nunca entra nela).</summary>
        public static Rect Area => HudLayout.ToScreen(HudLayout.Voice(HudLayout.CanvasSize(Screen.width, Screen.height)), Screen.width, Screen.height);
        /// <summary>Onde a última fala foi desenhada.</summary>
        public Rect DrawnArea { get; private set; }

        /// <summary>Fala na tela agora (nula = nenhuma).</summary>
        public VoiceLineData Current => line;
        /// <summary>Quantas falas começaram nesta cena (usado pela fumaça).</summary>
        public int SpokenCount { get; private set; }
        /// <summary>Evento da última fala que começou.</summary>
        public VoiceEvent? LastEvent { get; private set; }

        void OnEnable()
        {
            if (director != null) director.Cleared += OnCleared;
            if (memory != null) memory.Closed += OnMemoryClosed;
            BossBrain.PhaseStarted += OnBossPhase;
        }

        void OnDisable()
        {
            if (director != null) director.Cleared -= OnCleared;
            if (memory != null) memory.Closed -= OnMemoryClosed;
            BossBrain.PhaseStarted -= OnBossPhase;
        }

        /// <summary>O chefão 2 chama pelo nome: a fala da troca de fase (1ª troca = 1ª fala, 2ª = 2ª), em ruído.</summary>
        void OnBossPhase(BossBrain boss, int phase)
        {
            var catalog = Catalog;
            if (catalog == null) return;
            var options = catalog.ForEvent(VoiceEvent.BossCall);
            if (options.Count == 0) return;
            options.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            line = options[Mathf.Clamp(phase - 1, 0, options.Count - 1)];
            shownAt = -1f;
            queued.Clear();
            LastEvent = VoiceEvent.BossCall;
            SpokenCount++;
            AudioService.Play(SoundCue.VoiceLine);
            StoryState.Progress.RecordVoice(line.id);
        }

        void Start()
        {
            if (!RunState.HasRun || RunState.InFinal) return; // no corredor do final a Voz só fala quando a cena do final manda
            var pending = StoryState.TakeVoice();
            if (pending.HasValue) Say(pending.Value);
            else if (RunState.IsCapsule && StoryState.Progress.Data.attempts == 0) Say(VoiceEvent.FirstStart);
            else if (RunState.IsBossRoom) Say(VoiceEvent.BossIntro);
            else if (RunState.Sector > 1 && RunState.Index == 0) Say(VoiceEvent.SectorEntry);
            else if (RunState.Sector > 1) Say(VoiceEvent.EnemyNoise); // sala de combate: o ruído vira palavras (setor 2) ou frases (setor 3)
        }

        /// <summary>Fala avulsa, com texto próprio (o final trágico): fica na tela por <paramref name="seconds"/> e não conta no progresso.</summary>
        public void SayText(string text, float seconds)
        {
            var spoken = ScriptableObject.CreateInstance<VoiceLineData>();
            spoken.id = "final-" + SpokenCount;
            spoken.text = text;
            spoken.seconds = Mathf.Max(1f, seconds);
            spoken.textIsPlaceholder = true;
            line = spoken;
            shownAt = -1f;
            SpokenCount++;
            AudioService.Play(SoundCue.VoiceLine);
        }

        /// <summary>A Voz se cala: tira a fala da tela e esvazia a fila.</summary>
        public void Silence()
        {
            line = null;
            queued.Clear();
            shownAt = -1f;
        }

        /// <summary>Memória com fala que a desmente: entra depois da que já está na faixa.</summary>
        void OnMemoryClosed(MemoryData data)
        {
            if (data == null || data.doubtLine == null) return;
            if (line == null)
            {
                line = data.doubtLine;
                shownAt = -1f;
            }
            else queued.Enqueue(data.doubtLine);
            SpokenCount++;
            AudioService.Play(SoundCue.VoiceLine);
            StoryState.Progress.RecordVoice(data.doubtLine.id);
        }

        void OnCleared()
        {
            if (RunState.IsBossRoom) Say(VoiceEvent.BossDefeated);
        }

        /// <summary>Escolhe a fala menos dita do evento, anota e coloca na tela.</summary>
        public void Say(VoiceEvent voiceEvent)
        {
            var catalog = Catalog;
            if (catalog == null) return;
            var options = catalog.ForEvent(voiceEvent);
            var ids = new List<string>(options.Count);
            foreach (var option in options) ids.Add(option.id);
            int pick = StoryState.Progress.PickVoice(ids);
            if (pick < 0) return;
            line = options[pick];
            shownAt = -1f;
            LastEvent = voiceEvent;
            SpokenCount++;
            AudioService.Play(SoundCue.VoiceLine);
            StoryState.Progress.RecordVoice(line.id);
        }

        /// <summary>
        /// Dica fixa (a Voz mandando ir à porta): aparece na tela sem contar como fala da história (não muda
        /// <see cref="LastEvent"/>, <see cref="SpokenCount"/> nem o progresso).
        /// </summary>
        public bool ShowHint(VoiceEvent voiceEvent)
        {
            var catalog = Catalog;
            if (catalog == null) return false;
            var options = catalog.ForEvent(voiceEvent);
            if (options.Count == 0) return false;
            line = options[0];
            shownAt = -1f;
            return true;
        }

        /// <summary>Tira da tela a dica de <see cref="ShowHint"/>, se ainda for ela.</summary>
        public void DismissHint(VoiceEvent voiceEvent)
        {
            if (line != null && line.voiceEvent == voiceEvent) line = null;
        }

        void Update()
        {
            if (line == null) return;
            bool blocked = memory != null && memory.IsShowing;
            if (shownAt < 0f)
            {
                if (blocked) return;
                shownAt = Time.unscaledTime;
                if (line.audio != null) AudioSource.PlayClipAtPoint(line.audio, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            }
            if (Time.unscaledTime - shownAt > line.seconds)
            {
                line = queued.Count > 0 ? queued.Dequeue() : null;
                shownAt = -1f;
            }
        }

        void OnGUI()
        {
            if (LastResort.Style.MemoryOverlay.AnyShowing) return; // a memória ocupa a tela inteira: sem HUD nem dicas por cima
            if (line == null || shownAt < 0f) return;
            float scale = HudLayout.Scale(Screen.width, Screen.height);
            if (label == null || styledScale != scale)
            {
                styledScale = scale;
                label = new GUIStyle(GUI.skin.label) { font = HudUi.Font, fontSize = Mathf.Max(14, Mathf.RoundToInt(28f * scale)), alignment = TextAnchor.UpperCenter, wordWrap = true };
                mark = new GUIStyle(GUI.skin.label) { font = HudUi.Font, fontSize = Mathf.Max(10, Mathf.RoundToInt(18f * scale)), alignment = TextAnchor.UpperCenter };
                mark.normal.textColor = HudUi.Dim;
                label.normal.textColor = Color.white;
            }
            string heading = (line.voiceEvent == VoiceEvent.EnemyNoise || line.voiceEvent == VoiceEvent.BossCall ? "RUÍDO" : "VOZ") + (line.textIsPlaceholder ? "  ·  texto provisório" + (line.audio == null ? " / sem áudio" : "") : line.audio == null ? "  ·  áudio provisório" : "");
            string spoken = ProtagonistName.Fill(line.text);

            // Sempre dentro da área reservada à legenda, ancorada embaixo; a faixa escura só cobre o que o texto ocupa.
            var room = Area;
            float padding = 8f * scale, markHeight = 26f * scale + 4f;
            float textHeight = label.CalcHeight(new GUIContent(spoken), room.width - 2f * padding);
            float height = Mathf.Min(room.height, markHeight + textHeight + 2f * padding);
            var area = new Rect(room.x, room.yMax - height, room.width, height);
            DrawnArea = area;
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(area.x, area.y + padding * 0.5f, area.width, markHeight), heading, mark);
            GUI.Label(new Rect(area.x + padding, area.y + padding * 0.5f + markHeight, area.width - 2f * padding, textHeight), spoken, label);
        }
    }
}
