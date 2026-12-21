using System.Collections.Generic;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Uma arma no chão da sala. A que se pega respira num fio de luz fria, com um anel fino em volta; a travada fica apagada e só acende,
    /// em vermelho, quando recusa. Só desenha e guarda o próprio estado: quem decide é o <see cref="WeaponPickup"/>. Some com a sala.
    /// </summary>
    public sealed class FloorWeapon : MonoBehaviour
    {
        const int Points = 32;
        const float RingRadius = 0.55f, RefusalSeconds = 1.6f, Lift = 0.05f;
        static readonly int RimId = Shader.PropertyToID("_FioPessoa"), FlashId = Shader.PropertyToID("_Flash"), ColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Cold = new Color(0.55f, 0.9f, 1f), Red = new Color(1f, 0.12f, 0.07f);
        /// <summary>Tom de arma apagada, depois de recusar: não serve mais para nada.</summary>
        static readonly Color Spent = new Color(0.3f, 0.3f, 0.32f);

        public static readonly List<FloorWeapon> All = new List<FloorWeapon>();
        /// <summary>Material do anel (o do golpe do jogador, já na cena).</summary>
        public static Material RingMaterial { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            RingMaterial = null;
        }

        Renderer[] renderers;
        LineRenderer ring;
        MaterialPropertyBlock block, ringBlock;
        float refusedAt = float.NegativeInfinity;

        public WeaponDropData Data { get; private set; }
        public bool Refused { get; private set; }
        /// <summary>A caminho da mão.</summary>
        public bool Flying { get; private set; }
        /// <summary>O desenho da arma: comprido em Z, com o meio na origem.</summary>
        public Transform Body { get; private set; }
        /// <summary>O sinal vermelho está aceso agora.</summary>
        public bool ShowingRefusal => Time.time - refusedAt < RefusalSeconds;

        public static FloorWeapon Place(WeaponDropData data, Vector3 at, float yaw)
        {
            var made = new GameObject("NoChao " + data.name).AddComponent<FloorWeapon>();
            made.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            made.Data = data;
            made.Build();
            return made;
        }

        void Build()
        {
            var model = Instantiate(Data.model, transform, false);
            model.transform.localPosition = Vector3.up * Lift;
            Body = model.transform;
            renderers = model.GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            ringBlock = new MaterialPropertyBlock();
            var at = new GameObject("Anel");
            at.transform.SetParent(transform, false);
            at.transform.SetLocalPositionAndRotation(Vector3.up * 0.03f, Quaternion.Euler(90f, 0f, 0f));
            ring = at.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.alignment = LineAlignment.TransformZ;
            ring.sharedMaterial = RingMaterial;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.widthMultiplier = 0.03f;
            ring.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * RingRadius);
            }
            Draw();
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>A mão tocou e a trava disse não. Uma vez só.</summary>
        public void Refuse()
        {
            Refused = true;
            refusedAt = Time.time;
        }

        /// <summary>Saiu do chão a caminho da mão: ninguém mais a pega, e quem pegou a move e a destrói na chegada.</summary>
        public void LeaveFloor()
        {
            All.Remove(this);
            Flying = true;
            ring.enabled = false;
        }

        void Update() => Draw();

        void Draw()
        {
            float refusal = ShowingRefusal ? 1f - (Time.time - refusedAt) / RefusalSeconds : 0f;
            // Duas piscadas secas e apaga devagar.
            float blink = refusal <= 0f ? 0f : refusal > 0.55f && Mathf.Repeat((1f - refusal) * RefusalSeconds, 0.24f) > 0.15f ? 0.25f : Mathf.Min(1f, refusal * 1.8f);
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            Color rim = Data.Locked ? Color.black : Cold * (0.7f + 0.6f * breath);
            if (blink > 0f) rim = Red * (2.2f * blink);
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor(RimId, rim);
                block.SetColor(ColorId, Refused ? Color.Lerp(Spent, Color.white, blink) : Color.white);
                block.SetColor(FlashId, new Color(Red.r, Red.g, Red.b, 0.7f * blink));
                r.SetPropertyBlock(block);
            }
            ring.enabled = RingMaterial != null && !Flying && (!Data.Locked || blink > 0f);
            Color line = blink > 0f ? Red : Cold;
            line.a = blink > 0f ? 0.9f * blink : 0.22f + 0.2f * breath;
            ringBlock.SetColor(ColorId, line);
            ring.SetPropertyBlock(ringBlock);
        }
    }
}
