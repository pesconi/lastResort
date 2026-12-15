using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>Tremor leve da câmera fixa: desloca no plano da tela e volta à posição de origem. Corre em tempo real.</summary>
    public sealed class CameraShake : MonoBehaviour
    {
        Vector3 origin;
        float amplitude;
        float duration;
        float left;

        void Awake() => origin = transform.localPosition;

        /// <summary>Um tremor mais forte substitui um mais fraco; nunca somam.</summary>
        public void Shake(float strength, float seconds)
        {
            if (strength <= 0f || seconds <= 0f) return;
            float current = left > 0f ? amplitude * (left / duration) : 0f;
            if (strength < current) return;
            amplitude = strength;
            duration = seconds;
            left = seconds;
        }

        void LateUpdate()
        {
            if (left <= 0f) return;
            left -= Time.unscaledDeltaTime;
            if (left <= 0f)
            {
                transform.localPosition = origin;
                return;
            }
            Vector2 offset = Random.insideUnitCircle * (amplitude * (left / duration));
            transform.localPosition = origin + transform.right * offset.x + transform.up * offset.y;
        }
    }
}
