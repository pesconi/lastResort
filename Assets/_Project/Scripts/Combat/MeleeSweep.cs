using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Combat
{
    /// <summary>
    /// Área de um golpe corpo a corpo durante a janela de impacto. Cada alvo leva no máximo um acerto por golpe.
    /// Sem alocação: buffer fixo e lista reaproveitada.
    /// </summary>
    public sealed class MeleeSweep
    {
        static readonly Collider[] buffer = new Collider[16];
        readonly List<Combatant> alreadyHit = new List<Combatant>(4);

        public void Begin() => alreadyHit.Clear();

        /// <summary>Procura alvos e aplica o golpe. Devolve quantos foram acertados neste quadro.</summary>
        public int Sweep(Transform attacker, Team team, in MeleeAttackData data, int targetMask, HitFlavor flavor = HitFlavor.Normal)
        {
            Vector3 forward = CombatMath.Flatten(attacker.forward);
            Vector3 origin = attacker.position;
            Vector3 center = origin + forward * data.reach + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(center, data.radius, buffer, targetMask, QueryTriggerInteraction.Ignore);
            int hits = 0;
            for (int i = 0; i < count; i++)
            {
                if (!CombatantRegistry.TryGet(buffer[i], out var target)) continue;
                if (target.Team == team || alreadyHit.Contains(target)) continue;
                Vector3 toTarget = target.transform.position - origin;
                if (!CombatMath.IsInsideArc(forward, toTarget, data.arcDegrees)) continue;
                Vector3 push = CombatMath.Flatten(toTarget);
                if (push == Vector3.zero) push = forward;
                if (!target.ReceiveHit(new HitInfo(team, data.damage, push, data.knockback, attacker.name, flavor))) continue;
                alreadyHit.Add(target);
                hits++;
            }
            return hits;
        }
    }
}
