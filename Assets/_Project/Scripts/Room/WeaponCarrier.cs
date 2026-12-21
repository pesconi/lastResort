using System.Linq;
using LastResort.Combat;
using LastResort.Data;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Room
{
    /// <summary>
    /// No modelo de um inimigo: quando o dono morre e o corpo acaba de cair, a arma some da mão dele e fica no chão, no mesmo lugar.
    /// O modelo se solta do inimigo na morte, por isso continua aqui para contar o tempo.
    /// </summary>
    public sealed class WeaponCarrier : MonoBehaviour
    {
        [SerializeField] private WeaponDropData drop;

        Combatant owner;
        float left = -1f;

        public void Carry(WeaponDropData weapon) => drop = weapon;

        void Awake()
        {
            owner = GetComponentInParent<Combatant>(true);
            if (owner != null) owner.Died += OnDied;
        }

        void OnDestroy()
        {
            if (owner != null) owner.Died -= OnDied;
        }

        void OnDied() => left = drop != null ? drop.fallSeconds : -1f;

        void Update()
        {
            if (left < 0f) return;
            left -= Time.deltaTime;
            if (left < 0f) Drop();
        }

        /// <summary>O meio da peça onde ela está agora: os limites guardados do desenho com osso podem vir de um quadro antigo.</summary>
        public static Vector3 Center(Renderer piece) => Measure(piece).centre;

        /// <summary>O meio da peça e o seu lado mais comprido, onde ela está agora.</summary>
        public static (Vector3 centre, Vector3 axis) Measure(Renderer piece)
        {
            if (!(piece is SkinnedMeshRenderer skin)) return (piece.bounds.center, piece.transform.forward);
            var now = new Mesh();
            skin.BakeMesh(now, true);
            now.RecalculateBounds();
            Vector3 middle = now.bounds.center, far = middle;
            foreach (var p in now.vertices)
                if ((p - middle).sqrMagnitude > (far - middle).sqrMagnitude) far = p;
            var place = skin.transform.localToWorldMatrix;
            Destroy(now);
            return (place.MultiplyPoint3x4(middle), place.MultiplyVector(far - middle).normalized);
        }

        void Drop()
        {
            Vector3 at = transform.position;
            foreach (var piece in GetComponentsInChildren<Renderer>().Where(r => drop.heldPieces.Contains(r.name)))
            {
                at = Center(piece);
                piece.enabled = false;
            }
            at.y = transform.position.y;
            // Sempre onde o jogador chega, nunca dentro de um bloco ou da parede.
            if (NavMesh.SamplePosition(at, out var spot, 3f, NavMesh.AllAreas)) at = new Vector3(spot.position.x, at.y, spot.position.z);
            FloorWeapon.Place(drop, at, transform.eulerAngles.y + 65f);
        }
    }
}
