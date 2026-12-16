using System;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Os clipes dos efeitos sonoros e o volume e a variação de altura de cada um. Fica em
    /// <c>Dados/Resources/CatalogoAudio.asset</c> (o serviço de áudio o carrega de lá, sem cena). Os clipes
    /// provisórios são gerados por <c>Editor/Etapa3_6c.GerarSons</c>; trocar um clipe aqui não pede código.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Catálogo de áudio", fileName = "CatalogoAudio")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public SoundCue cue;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            [Tooltip("Variação aleatória de altura (± este valor; 0,1 = ±10%). Nos sons repetitivos, para não cansar.")]
            [Range(0f, 0.5f)] public float pitchVariation;
        }

        public Entry[] entries = new Entry[0];

        public bool TryGet(SoundCue cue, out Entry entry)
        {
            if (entries != null)
                for (int i = 0; i < entries.Length; i++)
                    if (entries[i].cue == cue)
                    {
                        entry = entries[i];
                        return true;
                    }
            entry = default;
            return false;
        }
    }
}
