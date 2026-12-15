using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Ritmo da sala: quanto esperar antes de reimprimir depois de morrer ou de limpar a sala.</summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes da sala", fileName = "AjustesSala")]
    public sealed class RoomTuning : ScriptableObject
    {
        [Min(0f)] public float restartAfterDeath = 1.5f;
        [Min(0f)] public float restartAfterClear = 2f;
    }
}
