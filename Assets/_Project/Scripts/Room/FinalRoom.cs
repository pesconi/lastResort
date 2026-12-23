using LastResort.Feedback;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// O corredor do final trágico (prefab montado pelo editor, entra no lugar da sala; fatia 4.3). Guarda as peças:
    /// a esposa (sombra que treme e faz ruído), o botão, o rosto e as cápsulas dos filhos (escondidos pelo filtro até o
    /// botão) e as luzes. <see cref="SetReveal"/> leva tudo do "filtro" (0) ao "filtro caído" (1). Nada aqui causa nem
    /// recebe dano: a esposa não tem <c>Combatant</c>, então golpe nenhum a alcança.
    /// </summary>
    public sealed class FinalRoom : MonoBehaviour
    {
        [SerializeField] private Transform wife;
        [Tooltip("Ponto a partir do qual a esposa fica à vista e toca a memória dela.")]
        [SerializeField] private float wifeNearDistance = 5.5f;
        [SerializeField] private Transform button;
        [SerializeField] private Renderer[] wifeParts = new Renderer[0];
        [Tooltip("Material do filtro (silhueta preta) e o da pessoa de verdade.")]
        [SerializeField] private Material filtered;
        [SerializeField] private Material human;
        [SerializeField] private Renderer buttonGlow;
        [SerializeField] private Transform face;
        [SerializeField] private SpriteRenderer faceSprite;
        [SerializeField] private GameObject[] capsules = new GameObject[0];
        [SerializeField] private Light[] lights = new Light[0];
        [SerializeField] private Color filterLight = new Color(0.55f, 0.85f, 1f);
        [SerializeField] private Color revealLight = new Color(1f, 0.72f, 0.5f);

        [Tooltip("Corredor, esposa, crianças e cápsulas com modelo. Vazio ou visual antigo: valem as formas acima.")]
        [SerializeField] private FinalScenery scenery;

        AudioSource noise;
        float[] baseIntensity;
        Vector3 wifeHome;
        float reveal;
        Transform listener;

        public Transform Wife => wife;
        public Transform Button => button;
        public float WifeNearDistance => wifeNearDistance;
        /// <summary>O filtro já caiu (rosto e cápsulas à vista).</summary>
        public float Reveal => reveal;
        /// <summary>A esposa está feia no material de pessoa (não é mais silhueta).</summary>
        public bool WifeIsHuman { get; private set; }
        public bool FaceVisible => scenery != null ? scenery.WifeShown : face != null && face.gameObject.activeSelf;
        public int CapsulesVisible
        {
            get
            {
                if (scenery != null) return scenery.CapsulesVisible;
                int count = 0;
                foreach (var capsule in capsules) if (capsule != null && capsule.activeSelf) count++;
                return count;
            }
        }

        void Awake()
        {
            ChooseLook();
            if (wife != null) wifeHome = wife.localPosition;
            baseIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) baseIntensity[i] = lights[i] != null ? lights[i].intensity : 0f;
            if (face != null) face.gameObject.SetActive(false);
            if (faceSprite != null && faceSprite.sprite == null) faceSprite.sprite = MakeFace();
            foreach (var capsule in capsules) if (capsule != null) capsule.SetActive(false);
            if (!AudioService.Silent && wife != null)
            {
                noise = wife.gameObject.AddComponent<AudioSource>();
                noise.clip = MakeNoise();
                noise.loop = true;
                noise.spatialBlend = 0f;
                noise.volume = 0f;
                noise.Play();
            }
        }

        /// <summary>Visual novo: some o corredor de formas e entram o cenário e as pessoas. As paredes invisíveis ficam.</summary>
        void ChooseLook()
        {
            if (scenery == null) return;
            if (!ArtProof.Enabled)
            {
                scenery.gameObject.SetActive(false);
                scenery = null;
                return;
            }
            foreach (var part in GetComponentsInChildren<Renderer>(true))
                if (!part.transform.IsChildOf(scenery.transform)) part.enabled = false;
            foreach (var light in GetComponentsInChildren<Light>(true))
                if (!light.transform.IsChildOf(scenery.transform)) light.enabled = false;
            foreach (var old in new[] { wife, button })
                foreach (var hit in old.GetComponentsInChildren<Collider>(true)) hit.enabled = false;
            scenery.gameObject.SetActive(true);
            wife = scenery.Wife;
            button = scenery.Button;
            wifeParts = new Renderer[0];
            capsules = new GameObject[0];
            lights = new Light[0];
            face = null;
            faceSprite = null;
            buttonGlow = null;
        }

        void Update()
        {
            if (wife == null) return;
            if (listener == null && Camera.main != null) listener = Camera.main.transform;
            // A esposa treme (o ruído do filtro) até o filtro cair; depois fica parada, chorando.
            float shake = reveal > 0f || scenery != null ? 0f : 0.045f; // com modelo, quem oscila é a pose
            wife.localPosition = wifeHome + new Vector3(Random.Range(-shake, shake), 0f, Random.Range(-shake, shake));
            if (noise != null)
            {
                var player = Object.FindAnyObjectByType<LastResort.Player.PlayerController>();
                float distance = player != null ? Vector3.Distance(player.transform.position, wife.position) : 99f;
                noise.volume = reveal > 0f ? 0f : Mathf.Clamp01(1f - distance / 14f) * 0.22f * AudioService.Master;
            }
        }

        /// <summary>0 = filtro de pé; 1 = filtro caído (pessoa, rosto, cápsulas, luz quente).</summary>
        public void SetReveal(float amount)
        {
            reveal = Mathf.Clamp01(amount);
            if (scenery != null) scenery.SetReveal(reveal);
            if (reveal > 0f && !WifeIsHuman)
            {
                WifeIsHuman = true;
                foreach (var part in wifeParts) if (part != null) part.sharedMaterial = human;
                if (face != null)
                {
                    face.gameObject.SetActive(true);
                    if (Camera.main != null)
                    {
                        face.rotation = Camera.main.transform.rotation; // de frente para a câmera isométrica
                        face.position -= Camera.main.transform.forward * 0.6f; // à frente da cabeça (que é uma esfera)
                    }
                }
                foreach (var capsule in capsules) if (capsule != null) capsule.SetActive(true);
                if (buttonGlow != null) buttonGlow.enabled = false;
            }
            if (faceSprite != null) faceSprite.color = new Color(1f, 1f, 1f, Mathf.Clamp01(reveal * 1.5f));
            // A arca morrendo: a luz fria dá lugar a uma luz quente que vacila.
            float flicker = reveal > 0.5f ? 0.8f + 0.2f * Mathf.PerlinNoise(Time.unscaledTime * 6f, 0.3f) : 1f;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i] != null) { lights[i].color = Color.Lerp(filterLight, revealLight, reveal); lights[i].intensity = baseIntensity[i] * flicker; }
        }

        /// <summary>Rosto provisório desenhado por código: cabelo, pele, olhos fundos, boca triste e lágrimas.</summary>
        static Sprite MakeFace()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var skin = new Color(0.86f, 0.66f, 0.55f);
            var ink = new Color(0.16f, 0.09f, 0.08f);
            var tear = new Color(0.65f, 0.82f, 0.95f);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / (size * 0.42f), dy = (y - c) / (size * 0.48f);
                float inside = dx * dx + dy * dy;
                var pixel = inside < 1f ? skin : Color.clear;
                // Cabelo sobre a testa e caído dos lados: sem ele o rosto parece cabeça de boneco.
                float hx = (x - c) / (size * 0.5f), hy = (y - c) / (size * 0.5f);
                bool hair = hx * hx + hy * hy < 1f && ((inside >= 0.8f && y > size * 0.2f) || y > size * 0.8f - 0.004f * (x - c) * (x - c));
                if (hair) pixel = new Color(0.2f, 0.11f, 0.08f);
                if (inside < 1f && !hair)
                {
                    if (y > size * 0.58f && (Mathf.Abs(x - size * 0.34f) < 6 || Mathf.Abs(x - size * 0.66f) < 6) && y < size * 0.66f) pixel = ink; // olhos
                    if (y > size * 0.70f && y < size * 0.74f && (Mathf.Abs(x - size * 0.34f) < 10 || Mathf.Abs(x - size * 0.66f) < 10)) pixel = ink; // sobrancelhas caídas
                    float mouth = size * 0.30f + 0.0035f * (x - c) * (x - c); // curva de boca triste
                    if (Mathf.Abs(y - mouth) < 2.2f && Mathf.Abs(x - c) < size * 0.14f) pixel = ink;
                    if ((Mathf.Abs(x - size * 0.31f) < 2f || Mathf.Abs(x - size * 0.69f) < 2f) && y > size * 0.40f && y < size * 0.58f) pixel = tear; // lágrimas
                }
                texture.SetPixel(x, y, pixel);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 96f);
        }

        static AudioClip MakeNoise()
        {
            const int rate = 22050;
            var samples = new float[rate];
            var random = new System.Random(21);
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += (white - low) * 0.18f; // ruído abafado, como choro distorcido
                float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 3f * i / rate);
                samples[i] = low * pulse;
            }
            var clip = AudioClip.Create("RuidoEsposa", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
