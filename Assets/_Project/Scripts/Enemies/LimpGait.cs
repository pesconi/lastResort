using LastResort.Core;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// O andar manco do comandante (<see cref="LimpCurve"/>): o corpo afunda e cai para o lado da perna ruim, que arrasta
    /// dura. Mexe só no visual. Com <see cref="Slumped"/> ele se apoia na perna ruim, curvado: é a abertura dos golpes.
    /// </summary>
    public sealed class LimpGait : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform badLeg;
        [Tooltip("Ciclos (um passo de cada perna) por metro andado.")]
        [SerializeField] private float cyclesPerMeter = 0.55f;
        [SerializeField] private float rollDegrees = 15f;
        [SerializeField] private float dip = 0.22f;

        Vector3 lastPosition;
        float cycle, amount, slump;
        Quaternion legHome;

        /// <summary>Ponto do ciclo (0 a 1), para a velocidade pulsar junto.</summary>
        public float Cycle => cycle;
        public bool Slumped { get; set; }

        void Awake()
        {
            lastPosition = transform.position;
            if (badLeg != null) legHome = badLeg.localRotation;
        }

        void LateUpdate()
        {
            if (pivot == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float moved = delta.magnitude;
            cycle = Mathf.Repeat(cycle + moved * cyclesPerMeter, 1f);
            amount = Mathf.MoveTowards(amount, moved / dt > 0.4f ? 1f : 0f, dt * 5f);
            slump = Mathf.MoveTowards(slump, Slumped ? 1f : 0f, dt * 4f);

            float low = LimpCurve.Dip(cycle) * amount;
            // Perna ruim à direita (+x): o corpo cai para lá (z negativo).
            pivot.localRotation = Quaternion.Euler(4f * amount + 24f * slump, 0f, -rollDegrees * low - 9f * slump);
            pivot.localPosition = new Vector3(0f, -dip * low - 0.3f * slump, 0f);
            if (badLeg != null)
            {
                float drag = LimpCurve.OnBadLeg(cycle) ? 0f : amount * 16f;
                badLeg.localRotation = legHome * Quaternion.Euler(drag, 0f, 0f);
            }
        }
    }
}
