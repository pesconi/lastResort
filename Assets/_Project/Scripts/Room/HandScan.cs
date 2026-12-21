using LastResort.Core;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// A leitura da mão pela arma travada: um fio de luz liga a arma à mão e um anel frio corre dos dedos ao antebraço; ao acusar, os dois
    /// ficam vermelhos e o anel estoura para fora.
    /// </summary>
    public sealed class HandScan : MonoBehaviour
    {
        const int Points = 24;
        const float Radius = 0.17f, BurstRadius = 0.62f, BurstSeconds = 0.28f;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Cold = new Color(0.6f, 0.95f, 1f, 1f), Red = new Color(1f, 0.12f, 0.07f, 1f);

        LineRenderer ring, beam;
        MaterialPropertyBlock block;

        /// <summary>O anel corre pela mão agora.</summary>
        public bool Reading { get; private set; }

        public static HandScan Build(Material material)
        {
            var made = new GameObject("LeituraDaMao").AddComponent<HandScan>();
            made.block = new MaterialPropertyBlock();
            made.ring = made.Line("Anel", material, Points, true, 0.045f);
            made.beam = made.Line("Fio", material, 2, false, 0.03f);
            made.Hide();
            return made;
        }

        LineRenderer Line(string name, Material material, int points, bool loop, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = points;
            line.loop = loop;
            line.widthMultiplier = width;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        public void Hide()
        {
            Reading = false;
            ring.enabled = beam.enabled = false;
        }

        public void Show(float age, Vector3 weapon, Vector3 hand, Vector3 elbow)
        {
            float scan = RefusalBeat.Scan(age), burst = (age - RefusalBeat.AccuseAt) / BurstSeconds;
            Reading = scan >= 0f;
            bool accusing = burst >= 0f && burst < 1f;
            ring.enabled = beam.enabled = Reading || accusing;
            if (!ring.enabled) return;
            Vector3 along = (elbow - hand).normalized;
            Vector3 centre = Reading ? Vector3.Lerp(hand - along * 0.12f, elbow, scan) : hand;
            Color color = Reading ? Cold : Red;
            color.a = Reading ? 1f : 1f - burst;
            Circle(centre, along, Reading ? Radius : Mathf.Lerp(Radius, BurstRadius, 1f - (1f - burst) * (1f - burst)));
            beam.SetPosition(0, weapon);
            beam.SetPosition(1, centre);
            block.SetColor(ColorId, color);
            ring.SetPropertyBlock(block);
            beam.SetPropertyBlock(block);
        }

        void Circle(Vector3 centre, Vector3 axis, float radius)
        {
            var turn = Quaternion.FromToRotation(Vector3.forward, axis);
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, centre + turn * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
            }
        }
    }
}
