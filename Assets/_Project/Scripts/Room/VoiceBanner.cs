using LastResort.Feedback;
using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// A Voz: uma faixa de texto no pé da tela (e o áudio, quando houver) nos momentos da bíblia: o começo, o aviso do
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
        float shownAt = -1f;
        GUIStyle label, mark;

        /// <summary>Fala na tela agora (nula = nenhuma).</summary>
        public VoiceLineData Current => line;
        /// <summary>Quantas falas começaram nesta cena (usado pela fumaça).</summary>
        public int SpokenCount { get; private set; }
        /// <summary>Evento da última fala que começou.</summary>
        public VoiceEvent? LastEvent { get; private set; }

        void OnEnable()
        {
            if (director != null) director.Cleared += OnCleared;
        }

        void OnDisable()
        {
            if (director != null) director.Cleared -= OnCleared;
        }

        void Start()
        {
            if (!RunState.HasRun) return;
            var pending = StoryState.TakeVoice();
            if (pending.HasValue) Say(pending.Value);
            else if (RunState.IsCapsule && StoryState.Progress.Data.attempts == 0) Say(VoiceEvent.FirstStart);
            else if (RunState.IsBossRoom) Say(VoiceEvent.BossIntro);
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
            if (Time.unscaledTime - shownAt > line.seconds) line = null;
        }

        void OnGUI()
        {
            if (line == null || shownAt < 0f) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                mark = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            }
            float height = 96f;
            var area = new Rect(Screen.width * 0.15f, Screen.height - height - 24f, Screen.width * 0.7f, height);
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(area.x, area.y + 4f, area.width, 16f), "VOZ" + (line.textIsPlaceholder ? "  ·  texto provisório" + (line.audio == null ? " / sem áudio" : "") : ""), mark);
            GUI.Label(new Rect(area.x + 12f, area.y + 22f, area.width - 24f, area.height - 26f), line.text, label);
        }
    }
}
