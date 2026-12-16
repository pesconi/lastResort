using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Enemies
{
    /// <summary>
    /// Andar pesado, só visual: o corpo balança de um lado para o outro e sobe e desce a cada passo, no ritmo da
    /// velocidade real. Mexe só no pivô visual; colisor, malha e cérebro ficam parados no lugar.
    /// </summary>
    public sealed class LumberGait : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private float stepsPerMeter = 0.9f;
        [SerializeField] private float rollDegrees = 9f;
        [SerializeField] private float bob = 0.07f;
        [SerializeField] private float leanDegrees = 8f;

        NavMeshAgent agent;
        Vector3 lastPosition;
        float phase;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            lastPosition = transform.position;
        }

        void LateUpdate()
        {
            if (pivot == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float speed = delta.magnitude / dt;
            float maxSpeed = agent != null && agent.enabled ? Mathf.Max(0.1f, agent.speed) : 3f;
            float amount = Mathf.Clamp01(speed / maxSpeed);

            phase += delta.magnitude * stepsPerMeter * Mathf.PI;
            float swing = Mathf.Sin(phase);
            pivot.localRotation = Quaternion.Euler(leanDegrees * amount, 0f, rollDegrees * swing * amount);
            pivot.localPosition = new Vector3(0f, -bob * Mathf.Abs(Mathf.Cos(phase)) * amount, 0f);
        }
    }
}
