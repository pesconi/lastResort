using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Uma fala da Voz: texto na tela e um ponto de troca para o áudio final.</summary>
    [CreateAssetMenu(menuName = "LastResort/Fala da Voz", fileName = "Fala")]
    public sealed class VoiceLineData : ScriptableObject
    {
        public string id = "";
        public VoiceEvent voiceEvent;
        [TextArea(1, 3)] public string text = "";
        [Tooltip("Marca o texto como provisório. Desmarcar quando o dono aprovar o texto final.")]
        public bool textIsPlaceholder = true;
        [Tooltip("Ponto de troca do áudio: o clipe final entra aqui (vazio = só texto).")]
        public AudioClip audio;
        [Min(1f)] public float seconds = 5f;
    }
}
