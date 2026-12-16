using System.Collections.Generic;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Todas as falas da Voz. Cada evento tem uma ou mais falas; a menos dita até agora sai primeiro.</summary>
    [CreateAssetMenu(menuName = "LastResort/Catálogo de falas da Voz", fileName = "CatalogoVoz")]
    public sealed class VoiceCatalog : ScriptableObject
    {
        public VoiceLineData[] lines = new VoiceLineData[0];

        public List<VoiceLineData> ForEvent(VoiceEvent voiceEvent)
        {
            var list = new List<VoiceLineData>();
            foreach (var line in lines)
                if (line != null && line.voiceEvent == voiceEvent) list.Add(line);
            return list;
        }
    }
}
