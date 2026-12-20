using LastResort.Core;
using LastResort.Room;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Um setor inteiro como dado: salas (prefabs), tamanho da sequência, inimigos, chefão, memórias e falas.
    /// Acrescentar uma sala é pôr o prefab dela em <see cref="rooms"/>, antes do chefão; nada no código muda.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Setor", fileName = "Setor")]
    public sealed class SectorDefinition : ScriptableObject
    {
        [Min(1)] public int number = 1;
        [Tooltip("Nome curto do lugar, mostrado na HUD ao lado do número do setor.")]
        public string placeName = "";
        [Tooltip("Cena com a casca da sala e os moldes dos inimigos. Setores podem dividir a mesma.")]
        public string sceneName = "Setor1";
        [Tooltip("Prefabs das salas: a primeira é a entrada (sem inimigos), a última é a do chefão.")]
        public RoomLayout[] rooms = new RoomLayout[0];
        [Tooltip("Menor e maior sequência sorteada, contando a entrada e o chefão.")]
        [Min(3)] public int minRooms = SectorGenerator.DefaultMinRooms;
        [Min(3)] public int maxRooms = SectorGenerator.DefaultMaxRooms;
        [Tooltip("Inimigos do setor: servem às ondas quando a sala não tem nenhum do papel pedido, e aos reforços do chefão.")]
        public EnemyDefinition[] enemies = new EnemyDefinition[0];
        [Tooltip("Quem entra nas ondas além da sala original (4.4); desligado = o sorteio antigo.")]
        public WaveMix mix;
        [Tooltip("Lampejos de rosto numa sombra (4.7); desligado = nenhum.")]
        public FaceFlashRules faceFlash;
        public EnemyDefinition boss;
        public string bossName = "Chefão";
        public SectorMemories memories = new SectorMemories();
        [Tooltip("Falas da Voz no setor (opcional: sem catálogo, a Voz fica calada).")]
        public VoiceCatalog voice;
        [Tooltip("Cor de luz, névoa e superfícies do setor (4.5); desligada = a cena como foi montada.")]
        public SectorLook look = new SectorLook();

        /// <summary>O que o sorteio precisa saber: a entrada e a sala do chefão ficam fora do conjunto sorteado.</summary>
        public SectorPlan Plan => new SectorPlan(number, rooms.Length - 2, rooms.Length - 1, minRooms, maxRooms);
    }
}
