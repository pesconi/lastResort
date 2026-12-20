using UnityEngine;

namespace LastResort.Data
{
    /// <summary>O papel do inimigo na sala: as ondas são planejadas por papel, não por tipo.</summary>
    public enum EnemyRole { Light, Ranged, Heavy, Boss, Welder, Shield, Swarm, Civilian, Guard }

    /// <summary>
    /// Um tipo de inimigo, como dado. As salas e os setores apontam para ele; o molde montado em código fica na cena,
    /// ligado a ele no <c>RoomLoader</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Inimigo", fileName = "Inimigo")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public string displayName = "Inimigo";
        public EnemyRole role = EnemyRole.Light;
    }
}
