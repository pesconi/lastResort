using LastResort.Combat;
using UnityEngine;

namespace LastResort.Style
{
    /// <summary>O ponto de brilho de uma sombra: apaga quando ela morre. Só visual.</summary>
    public sealed class SilhouetteEye : MonoBehaviour
    {
        [SerializeField] private Combatant owner;
        [SerializeField] private Renderer eye;

        void OnEnable() => owner.Died += OnDied;
        void OnDisable() => owner.Died -= OnDied;
        void OnDied() => eye.enabled = false;
    }
}
