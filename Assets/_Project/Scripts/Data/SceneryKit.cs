using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Peças e luz do cenário novo de um setor (D-ARTE-11). Só o que se vê: colisão e navegação continuam as da sala.</summary>
    [CreateAssetMenu(menuName = "LastResort/Cenário de setor")]
    public sealed class SceneryKit : ScriptableObject
    {
        [Tooltip("O cenário de cada sala do setor, na ordem das salas.")]
        public RoomScenery[] rooms = System.Array.Empty<RoomScenery>();
        [Tooltip("Parte da porta que só aparece com a saída fechada.")]
        public GameObject doorClosed;
        [Tooltip("Parte da porta que só aparece com a saída aberta.")]
        public GameObject doorOpen;

        [Header("Luzes da cena enquanto o cenário novo está ligado")]
        public Color ambient = new Color(0.46f, 0.45f, 0.43f);
        public float sun = 0.9f;
        public float playerLight = 7f;
        [Tooltip("Luzes antigas que as novas substituem.")]
        public string[] replacedLights = System.Array.Empty<string>();

        [Header("Filtro de cor da imagem (só se ligado; senão vale o do setor)")]
        public bool ownGrade;
        public Color colorFilter = Color.white;
        public Color shadowTone = Color.gray;
        [Range(-100f, 100f)] public float saturation;

        /// <summary>O cenário da sala pedida, ou nulo se ela ainda não tem um.</summary>
        public RoomScenery For(int room)
        {
            foreach (var scenery in rooms) if (scenery.room == room) return scenery;
            return null;
        }
    }

    /// <summary>O cenário novo de uma sala.</summary>
    [System.Serializable]
    public sealed class RoomScenery
    {
        [Tooltip("Número da sala no setor (0 é a cápsula inicial).")]
        public int room;
        public string title;
        [Tooltip("Piso, paredes, peças, objetos soltos e luzes, já nas posições da sala.")]
        public GameObject dressing;
        [Tooltip("Objetos do desenho de hoje que continuam à mostra (com os filhos).")]
        public string[] keep = System.Array.Empty<string>();
    }
}
