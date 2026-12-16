using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Uma sala feita à mão: os obstáculos e a malha de navegação dela ficam nos filhos; aqui só ficam
    /// os pontos onde cada tipo de inimigo aparece. A cápsula de impressão é uma sala sem inimigos.
    /// </summary>
    public sealed class RoomLayout : MonoBehaviour
    {
        [SerializeField] private string displayName = "Sala";
        [SerializeField] private Transform[] chaserSpawns = new Transform[0];
        [SerializeField] private Transform[] shooterSpawns = new Transform[0];
        [SerializeField] private Transform[] ramSpawns = new Transform[0];
        [SerializeField] private Transform[] bossSpawns = new Transform[0];
        [Tooltip("Pontos por onde entram os reforços do chefão (ondas).")]
        [SerializeField] private Transform[] addSpawns = new Transform[0];

        public string DisplayName => displayName;
        public Transform[] BossSpawns => bossSpawns;
        public Transform[] AddSpawns => addSpawns;
        public Transform[] ChaserSpawns => chaserSpawns;
        public Transform[] ShooterSpawns => shooterSpawns;
        public Transform[] RamSpawns => ramSpawns;
    }
}
