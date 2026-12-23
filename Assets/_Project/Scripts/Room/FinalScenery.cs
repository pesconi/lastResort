using System;
using System.Collections.Generic;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// O corredor do final no visual novo: a esposa, as crianças nas cápsulas, o botão e as luzes, nas duas versões
    /// (com o filtro e depois dele). Vai de uma à outra pelo número que <see cref="FinalRoom.SetReveal"/> manda.
    /// Tudo aqui anda em tempo real: a queda do filtro acontece com o jogo parado.
    /// </summary>
    public sealed class FinalScenery : MonoBehaviour
    {
        /// <summary>Um material que muda de cor com a queda do filtro.</summary>
        [Serializable]
        public struct Tint
        {
            public Material material;
            [ColorUsage(false, true)] public Color glowBefore, glowAfter;
            public Color colorBefore, colorAfter;
        }

        /// <summary>Uma luz que muda de cor e de força com a queda do filtro.</summary>
        [Serializable]
        public struct LightTint
        {
            public Light light;
            public Color before, after;
            public float powerBefore, powerAfter;
        }

        [SerializeField] private Transform wife;
        [SerializeField] private Animator wifeAnimator;
        [SerializeField] private PersonLook wifeLook;
        [SerializeField] private Transform button;
        [Tooltip("Só existem depois da queda do filtro, com o colisor junto.")]
        [SerializeField] private GameObject[] capsules = new GameObject[0];
        [Tooltip("Sangue do caminho do herói: só aparece depois.")]
        [SerializeField] private GameObject blood;
        [Tooltip("Pingos que aparecem onde o herói está quando o filtro cai.")]
        [SerializeField] private Transform drips;
        [SerializeField] private Tint[] tints = new Tint[0];
        [SerializeField] private LightTint[] lights = new LightTint[0];
        [SerializeField] private Color ambientBefore = new Color(0.095f, 0.09f, 0.12f);
        [SerializeField] private Color ambientAfter = new Color(0.13f, 0.10f, 0.085f);
        [SerializeField] private Color sunBefore = new Color(0.88f, 0.82f, 0.95f);
        [SerializeField] private Color sunAfter = new Color(1f, 0.82f, 0.68f);
        [SerializeField] private float sunPower = 0.35f;
        [Tooltip("Pose da sombra: a mão já estendida, no meio do clipe da chegada (0 a 1).")]
        [SerializeField, Range(0f, 1f)] private float reachPose = 0.57f;
        [Tooltip("Para onde ela olha depois da queda (graus em Y): a câmera do jogo.")]
        [SerializeField] private float pleadTurn = 264f;
        [Tooltip("Mancha mínima na roupa do herói aqui: ninguém chega ao fim limpo. Só visual.")]
        [SerializeField, Range(0f, 1f)] private float leastStain = 1f;

        static readonly int Arrive = Animator.StringToHash("chegada");
        static readonly int GlowId = Shader.PropertyToID("_EmissionColor");
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        readonly List<Material> owned = new List<Material>();
        Material[] live;
        Transform player;
        Light sun;
        float reveal, reach;

        public Transform Wife => wife;
        public Transform Button => button;
        public bool WifeShown => reveal > 0f && wifeLook != null && wifeLook.Filter < 0.5f;

        /// <summary>1 é a luz normal da cena; o final novo a baixa com as explosões.</summary>
        public float Dim { get; set; } = 1f;

        bool kneeling;
        float kneelTurn;

        public int CapsulesVisible
        {
            get
            {
                int count = 0;
                foreach (var capsule in capsules) if (capsule != null && capsule.activeInHierarchy) count++;
                return count;
            }
        }

        void Awake()
        {
            OwnMaterials();
            foreach (var capsule in capsules) capsule.SetActive(false);
            blood.SetActive(false);
            var found = FindAnyObjectByType<LastResort.Player.PlayerController>();
            if (found != null) player = found.transform;
            var main = GameObject.Find("Luz Direcional");
            if (main != null) sun = main.GetComponent<Light>();
            HideArena();
            Apply();
            PoseShadow();
        }

        void OnDestroy()
        {
            foreach (var material in owned) Destroy(material);
        }

        /// <summary>Cópias só desta cena: mudar a cor não pode sujar o material do projeto.</summary>
        void OwnMaterials()
        {
            live = new Material[tints.Length];
            for (int i = 0; i < tints.Length; i++)
            {
                live[i] = new Material(tints[i].material);
                owned.Add(live[i]);
            }
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < shared.Length; m++)
                    for (int i = 0; i < tints.Length; i++)
                        if (shared[m] == tints[i].material) { shared[m] = live[i]; changed = true; break; }
                if (changed) renderer.sharedMaterials = shared;
            }
        }

        /// <summary>A sala comum em volta (piso, paredes, luzes) dá lugar ao corredor; os colisores ficam.</summary>
        static void HideArena()
        {
            var arena = GameObject.Find("Arena");
            if (arena != null) foreach (var renderer in arena.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            var pools = GameObject.Find("Iluminacao");
            if (pools == null) return;
            foreach (var renderer in pools.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (var light in pools.GetComponentsInChildren<Light>(true))
                if (light.type != LightType.Directional) light.enabled = false;
        }

        public void SetReveal(float amount)
        {
            if (amount > 0f && reveal <= 0f) Begin();
            reveal = amount;
        }

        void Begin()
        {
            foreach (var capsule in capsules) capsule.SetActive(true);
            blood.SetActive(true);
            if (drips != null && player != null)
            {
                var at = player.position;
                drips.position = new Vector3(at.x, drips.position.y, at.z);
            }
            wifeAnimator.speed = 1f; // da mão estendida até a pose de pedir, e daí o laço
        }

        void LateUpdate()
        {
            if (ArtProof.Stain.Value < leastStain) ArtProof.Stain.Set(leastStain);
            Apply();
            if (reveal <= 0f) PoseShadow();
            Turn();
        }

        /// <summary>Enquanto é sombra: a mão estendida, com um balanço lento.</summary>
        void PoseShadow()
        {
            bool near = player != null && Flat(player.position - wife.position).magnitude < 7f;
            reach = Mathf.MoveTowards(reach, near ? 1f : 0f, Time.deltaTime * 0.8f);
            float pose = Mathf.SmoothStep(0f, reachPose, reach) + 0.02f * reach * Mathf.Sin(Time.time * 1.4f);
            wifeAnimator.speed = 0f;
            wifeAnimator.Play(Arrive, 0, Mathf.Clamp01(pose));
        }

        /// <summary>A queda dela no final novo: cai de joelhos e vira para o lado do menino, com o jogo parado.</summary>
        public void Fall(float turn)
        {
            kneeling = true;
            kneelTurn = turn;
            wifeAnimator.CrossFadeInFixedTime("queda", 0.25f);
        }

        void Turn()
        {
            Quaternion target;
            if (reveal > 0f) target = Quaternion.Euler(0f, kneeling ? kneelTurn : pleadTurn, 0f);
            else
            {
                if (player == null) return;
                var toPlayer = Flat(player.position - wife.position);
                if (toPlayer.magnitude < 0.4f) return;
                target = Quaternion.LookRotation(toPlayer);
            }
            float speed = reveal > 0f ? 2.5f * Time.unscaledDeltaTime : 1.8f * Time.deltaTime;
            wife.rotation = Quaternion.Slerp(wife.rotation, target, 1f - Mathf.Exp(-speed));
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Apply()
        {
            // As luzes caem uma vez e voltam quentes: é nesse escuro que as cápsulas passam a existir.
            float dip = reveal <= 0f ? 1f : Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Abs(reveal - 0.12f) / (reveal < 0.12f ? 0.12f : 0.5f)));
            float warm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.55f, reveal));
            float flicker = reveal > 0.5f ? 0.93f + 0.07f * Mathf.PerlinNoise(Time.unscaledTime * 5f, 0.3f) : 1f;
            for (int i = 0; i < tints.Length; i++)
            {
                live[i].SetColor(GlowId, Color.Lerp(tints[i].glowBefore, tints[i].glowAfter, warm) * (dip * Dim));
                live[i].SetColor(ColorId, Color.Lerp(tints[i].colorBefore, tints[i].colorAfter, warm));
            }
            foreach (var entry in lights)
            {
                entry.light.color = Color.Lerp(entry.before, entry.after, warm);
                entry.light.intensity = Mathf.Lerp(entry.powerBefore, entry.powerAfter, warm) * dip * flicker * Dim;
            }
            RenderSettings.ambientLight = Color.Lerp(ambientBefore, ambientAfter, warm) * (Mathf.Lerp(0.5f, 1f, dip) * Mathf.Lerp(0.5f, 1f, Dim));
            if (sun == null) return;
            sun.color = Color.Lerp(sunBefore, sunAfter, warm);
            sun.intensity = sunPower * dip * Dim;
        }
    }
}
