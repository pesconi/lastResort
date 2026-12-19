using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Ponte entre o último chefão e o final trágico (fatia 4.3; antes era a tela provisória de fim do ciclo). Quando o
    /// jogador passa pela porta do último chefão, espera as memórias pendentes terminarem e leva ao corredor do final
    /// (<see cref="RoomDirector.BeginFinal"/>). Sem tela própria.
    /// </summary>
    public sealed class CycleEndScreen : MonoBehaviour
    {
        [SerializeField] private RoomDirector director;
        [Tooltip("Tela de memória (opcional): a ida ao corredor espera as memórias pendentes terminarem.")]
        [SerializeField] private LastResort.Style.MemoryOverlay memory;

        bool waiting;

        void OnEnable()
        {
            if (director != null) director.CycleEnded += Open;
        }

        void OnDisable()
        {
            if (director != null) director.CycleEnded -= Open;
        }

        void Open() => waiting = true;

        void Update()
        {
            if (!waiting || (memory != null && memory.IsShowing)) return;
            waiting = false;
            director.BeginFinal();
        }
    }
}
