using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Combat
{
    /// <summary>Liga colisor a combatente, para que golpes e projéteis achem o alvo sem GetComponent.</summary>
    public static class CombatantRegistry
    {
        static readonly Dictionary<Collider, Combatant> byCollider = new Dictionary<Collider, Combatant>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => byCollider.Clear();

        public static void Register(Collider collider, Combatant combatant) => byCollider[collider] = combatant;
        public static void Unregister(Collider collider) => byCollider.Remove(collider);

        public static bool TryGet(Collider collider, out Combatant combatant) =>
            byCollider.TryGetValue(collider, out combatant);
    }
}
