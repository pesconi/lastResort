using System;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Porta de saída da sala: fechada enquanto há inimigos, aberta quando a sala fica limpa. O jogador passa
    /// quando entra na área da porta (conferida por posição, sem física, para não depender de gatilhos).
    /// </summary>
    public sealed class RoomExit : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [Tooltip("Meia largura (x) e meia profundidade (z) da área de passagem, no espaço da porta.")]
        [SerializeField] private Vector2 halfArea = new Vector2(1.2f, 0.9f);
        [SerializeField] private GameObject closedVisual;
        [SerializeField] private GameObject openVisual;

        public GameObject ClosedVisual => closedVisual;
        public GameObject OpenVisual => openVisual;

        bool passed;

        public bool IsOpen { get; private set; }
        public event Action Passed;

        void Awake() => SetOpen(false);

        public void Open() => SetOpen(true);

        void SetOpen(bool open)
        {
            IsOpen = open;
            if (closedVisual != null) closedVisual.SetActive(!open);
            if (openVisual != null) openVisual.SetActive(open);
        }

        /// <summary>Ponto onde o jogador atravessa (usado pela fumaça).</summary>
        public Vector3 PassPoint => transform.position;

        void Update()
        {
            if (!IsOpen || passed || player == null) return;
            Vector3 local = transform.InverseTransformPoint(player.position);
            if (Mathf.Abs(local.x) > halfArea.x || Mathf.Abs(local.z) > halfArea.y) return;
            passed = true;
            Passed?.Invoke();
        }
    }
}
