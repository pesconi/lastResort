using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>Pedaços de uma arma simples que quebrou: voam para a frente, quicam uma vez no chão e somem. Só desenho, sem física.</summary>
    public sealed class WeaponShards : MonoBehaviour
    {
        const int Pieces = 5;
        const float Life = 0.9f, Gravity = 14f;

        readonly Transform[] bits = new Transform[Pieces];
        readonly Vector3[] speed = new Vector3[Pieces];
        readonly Vector3[] spin = new Vector3[Pieces];
        float age, floor;

        public static void Spawn(Material material, Vector3 at, Vector3 forward)
        {
            var made = new GameObject("PedacosDaArma").AddComponent<WeaponShards>();
            made.floor = 0.05f;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            for (int i = 0; i < Pieces; i++)
            {
                var bit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(bit.GetComponent<Collider>());
                bit.transform.SetParent(made.transform, false);
                float spread = i - (Pieces - 1) * 0.5f;
                bit.transform.position = at + side * (spread * 0.12f);
                bit.transform.rotation = Random.rotation;
                bit.transform.localScale = new Vector3(0.07f, 0.06f + 0.03f * (i % 3), 0.07f);
                if (material != null) bit.GetComponent<Renderer>().sharedMaterial = material;
                made.bits[i] = bit.transform;
                made.speed[i] = forward * Random.Range(1.5f, 4f) + side * (spread * 1.4f) + Vector3.up * Random.Range(2.5f, 4.5f);
                made.spin[i] = Random.insideUnitSphere * 900f;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= Life) { Destroy(gameObject); return; }
            for (int i = 0; i < Pieces; i++)
            {
                speed[i] += Vector3.down * (Gravity * dt);
                Vector3 at = bits[i].position + speed[i] * dt;
                if (at.y < floor)
                {
                    at.y = floor;
                    speed[i] = new Vector3(speed[i].x * 0.5f, -speed[i].y * 0.35f, speed[i].z * 0.5f);
                    spin[i] *= 0.4f;
                }
                bits[i].position = at;
                bits[i].Rotate(spin[i] * dt, Space.World);
                if (age > Life * 0.7f) bits[i].localScale *= Mathf.Max(0f, 1f - 6f * dt);
            }
        }
    }
}
