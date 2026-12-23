using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Peças e luz do cenário novo de uma sala (prova da D-ARTE-11). Só o que se vê: colisão e navegação continuam as da sala.</summary>
    [CreateAssetMenu(menuName = "LastResort/Cenário de sala")]
    public sealed class SceneryKit : ScriptableObject
    {
        [Tooltip("Sala do setor que recebe o cenário.")]
        public int room = 2;
        [Tooltip("Piso, paredes, peças e as luzes novas, já nas posições da sala.")]
        public GameObject dressing;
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
    }
}
