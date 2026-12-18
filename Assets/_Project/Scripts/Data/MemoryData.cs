using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Uma memória ilustrada: imagem 2D parada e quente, com narração em texto (a regra de corte aceita texto
    /// no lugar da voz). Para trocar a ilustração, basta apontar <see cref="illustration"/> para o Sprite novo.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Memória", fileName = "Memoria")]
    public sealed class MemoryData : ScriptableObject
    {
        [Min(1)] public int number = 1;
        public string title = "";

        [Tooltip("Ponto de troca da arte: o Sprite da ilustração final entra aqui.")]
        public Sprite illustration;
        [Tooltip("Marca a ilustração atual como provisória (mostra o selo PLACEHOLDER na tela).")]
        public bool illustrationIsPlaceholder = true;

        [Tooltip("Marca o texto da narração como provisório (o selo da tela avisa). Desmarcar quando o dono aprovar o texto final.")]
        public bool narrationIsPlaceholder;
        [Tooltip("Ponto de troca da narração falada: o áudio final entra aqui (vazio = só texto, a regra de corte aceita).")]
        public AudioClip narrationAudio;

        [TextArea(2, 4)] public string[] narration = new string[0];

        [Tooltip("Fala da Voz que desmente a memória quando ela fecha (setor 3: \"interferência do inimigo, não confie\"). Vazia = a Voz não comenta.")]
        public VoiceLineData doubtLine;

        [Header("Ritmo (segundos reais)")]
        [Min(0.5f)] public float secondsPerLine = 3.2f;
        [Min(0f)] public float fadeSeconds = 0.8f;
        [Tooltip("Aproximação lenta da imagem ao longo da memória (1 = parada).")]
        [Range(1f, 1.2f)] public float slowZoom = 1.06f;
    }
}
