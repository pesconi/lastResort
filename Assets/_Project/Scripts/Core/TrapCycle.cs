using UnityEngine;

namespace LastResort.Core
{
    public enum TrapState { Idle, Warn, Active }

    /// <summary>
    /// Ciclo de uma placa de armadilha: parada → aviso (pisca) → ativa (fere) → parada… O tempo parado muda com a fase
    /// do chefe; o atraso inicial desencontra as placas. Lógica pura, testada em EditMode.
    /// </summary>
    public sealed class TrapCycle
    {
        float timer;

        public TrapState State { get; private set; } = TrapState.Idle;
        /// <summary>Quantas vezes a placa ficou ativa.</summary>
        public int Activations { get; private set; }
        /// <summary>0 a 1 dentro do estado atual.</summary>
        public float Progress { get; private set; }

        float stateLength;

        /// <param name="firstIdle">Segundos parada antes do primeiro aviso.</param>
        public TrapCycle(float firstIdle)
        {
            timer = Mathf.Max(0f, firstIdle);
            stateLength = Mathf.Max(0.0001f, timer);
        }

        /// <summary>Avança o tempo. Devolve verdadeiro se mudou de estado nesta chamada (o novo está em <see cref="State"/>).</summary>
        public bool Tick(float dt, float idle, float warn, float active)
        {
            timer -= dt;
            bool changed = false;
            // Um passo grande pode atravessar mais de um estado; para no primeiro que ainda tem tempo.
            int guard = 0;
            while (timer <= 0f && guard++ < 4)
            {
                switch (State)
                {
                    case TrapState.Idle: Enter(TrapState.Warn, warn); break;
                    case TrapState.Warn: Enter(TrapState.Active, active); Activations++; break;
                    default: Enter(TrapState.Idle, idle); break;
                }
                changed = true;
            }
            Progress = Mathf.Clamp01(1f - timer / stateLength);
            return changed;
        }

        void Enter(TrapState state, float length)
        {
            State = state;
            stateLength = Mathf.Max(0.05f, length);
            timer += stateLength;
        }
    }
}
