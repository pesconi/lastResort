using LastResort.Core;
using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// Câmera do jogo (Arte A2a): mais perto que a original e, como a sala não cabe inteira, desliza devagar com o jogador até mostrar o
    /// canto onde ele está (<see cref="CameraFraming"/>). O tremor soma por cima. Com o tempo parado ela não se mexe.
    /// </summary>
    [RequireComponent(typeof(Camera), typeof(CameraShake))]
    public sealed class RoomCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [Tooltip("Metade da altura do quadro, em metros.")]
        [SerializeField, Min(1f)] private float size = 6.5f;
        [Tooltip("Tempo para a câmera alcançar o jogador (s).")]
        [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;
        [SerializeField] private CameraFraming.Room room;

        Camera view;
        CameraShake shake;
        Vector3 center;
        Vector2 offset, speed;

        public float Size => size;
        public CameraFraming.Room Room => room;
        /// <summary>Quanto a câmera está fora do centro da sala, no plano da tela.</summary>
        public Vector2 Offset => offset;

        void Awake()
        {
            view = GetComponent<Camera>();
            shake = GetComponent<CameraShake>();
            center = transform.position;
            view.orthographicSize = size;
            EdgeMarks.Attach(view);
        }

        void Start()
        {
            offset = Wanted();
            Place();
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            offset = Vector2.SmoothDamp(offset, Wanted(), ref speed, smoothTime);
            Place();
        }

        /// <summary>O ponto do mundo no plano da tela, com a origem no centro da sala.</summary>
        public Vector2 ToScreenPlane(Vector3 world) => new Vector2(Vector3.Dot(world - center, transform.right), Vector3.Dot(world - center, transform.up));

        Vector2 Wanted() => player == null ? Vector2.zero : CameraFraming.Offset(ToScreenPlane(player.position), size, view.aspect, room);

        void Place() => shake.MoveTo(center + transform.right * offset.x + transform.up * offset.y);
    }
}
