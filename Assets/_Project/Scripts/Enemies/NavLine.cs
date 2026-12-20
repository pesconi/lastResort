using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Enemies
{
    /// <summary>
    /// Pergunta à malha de navegação se dá para andar em linha reta de um ponto a outro. O Aríete usa antes de investir:
    /// a investida anda em linha reta, e se a malha corta o caminho (quina de pilha, borda de obstáculo) ela acaba no
    /// primeiro quadro sem acertar nada, e ele repetiria o golpe para sempre sem sair do lugar.
    /// </summary>
    public static class NavLine
    {
        const float SnapRadius = 1f;

        /// <summary>Verdadeiro se a linha de <paramref name="from"/> até <paramref name="to"/> não cruza uma borda da malha.</summary>
        public static bool IsWalkable(Vector3 from, Vector3 to)
        {
            // Quem está um pouco fora da malha (jogador encostado numa borda) conta pelo ponto da malha mais perto.
            if (NavMesh.SamplePosition(to, out NavMeshHit end, SnapRadius, NavMesh.AllAreas)) to = end.position;
            if (NavMesh.SamplePosition(from, out NavMeshHit start, SnapRadius, NavMesh.AllAreas)) from = start.position;
            return !NavMesh.Raycast(from, to, out _, NavMesh.AllAreas);
        }
    }
}
