using System;
using System.Collections.Generic;
using LastResort.Core;
using LastResort.Feedback;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// O final novo (D-ARTE-12): 78 cápsulas deitadas em três andares, dos dois lados do corredor, e o que acontece
    /// com elas do botão até a última memória. Montado no prefab pelo Editor (<c>FinalNovo</c>), desligado, por cima do
    /// <see cref="FinalScenery"/>. Só mostra: não decide nada da história. O jogo está parado nesse trecho, então tudo
    /// aqui anda pelos segundos que o <see cref="FinalScene"/> passa, em tempo real.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class FinalShelves : MonoBehaviour
    {
        [Serializable]
        public struct Pod
        {
            public int column, tier, shade;
            public bool front, near, dead;
            public Renderer lid, light;
            /// <summary>O que só existe depois da queda do filtro: a pessoa, o leito e a luz de dentro.</summary>
            public GameObject inside;
            public Light lamp;
        }

        [Serializable]
        public struct ShelfLight
        {
            public int column;
            public Renderer renderer;
        }

        [Serializable]
        public struct Fire
        {
            public Light[] lights;
            public float power;
            public ParticleSystem[] particles;
        }

        [SerializeField] private Pod[] pods;
        [SerializeField] private ShelfLight[] shelfLights;
        [Tooltip("Uma por explosão de FinalTimeline.Blasts; a primeira é longe e não tem fogo. Cada uma estoura dos dois lados da sala.")]
        [SerializeField] private Fire[] fires;
        [SerializeField] private Material frozen;
        [SerializeField] private Material clear;
        [SerializeField] private Material deadLid;
        [SerializeField] private Material deadLight;
        [SerializeField] private Material lightOn;
        [SerializeField] private Material[] dull;
        [SerializeField] private Color coldLight = new Color(0.1f, 0.24f, 0.4f);
        [SerializeField] private float lampPower = 5f;
        [SerializeField] private GameObject hole;
        [SerializeField] private int holeBlast = 2;
        [SerializeField] private Transform boy;
        [SerializeField] private Vector3 boyPlace;
        [SerializeField] private float kneelTurn = 308f;
        [SerializeField] private Vector3 focus = new Vector3(0f, 0.8f, 2.6f);
        [SerializeField] private float shakeMeters = 0.17f;

        const float FloorEdge = 3.4f;
        /// <summary>Quanto resta da pintura de quem dorme numa coluna apagada: quase some no escuro.</summary>
        const float DarkPerson = 0.08f;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        readonly List<Material> owned = new List<Material>();
        readonly List<(Material skin, Color color, int column)> people = new List<(Material, Color, int)>();
        FinalScenery scenery;
        Material[] columnLight;
        Material[,] columnDull;
        Color warmLight, dullColor, dullGlow;
        Camera view;
        Vector3 restPlace;
        float since = -1f;
        bool swapped, fallen;
        int fired;
        bool kneeSound, closing;

        /// <summary>Quanto depois de começar a cair os joelhos dela batem no chão (clipe `queda`).</summary>
        const float KneesAfter = 1f;
        /// <summary>Da terceira explosão da sala em diante o estouro é de perto.</summary>
        const int FirstNear = 3;

        /// <summary>O final novo ligado nesta sala, ou null (final de antes, maquete ou visual antigo).</summary>
        public static FinalShelves Instance { get; private set; }

        public IReadOnlyList<Pod> Pods => pods;
        public float Since => since;
        public bool PeopleShown => swapped;
        public bool WifeFell => fallen;
        public int Fired => fired;

        /// <summary>De onde sai o fogo de uma explosão (vazio na que é só tremor).</summary>
        public IEnumerable<Vector3> Places(int blast)
        {
            foreach (var light in fires[blast].lights) yield return light.transform.parent.position;
        }

        public bool HoleShown => hole != null && hole.activeSelf;

        public static void Install(RoomLayout room)
        {
            if (TestStart.OldFinal || FinalMock.Enabled || room == null) return;
            var scenery = room.GetComponentInChildren<FinalScenery>();
            if (scenery == null) return; // -lr-visual-antigo
            var shelves = scenery.GetComponentInChildren<FinalShelves>(true);
            if (shelves == null) return;
            shelves.scenery = scenery;
            shelves.gameObject.SetActive(true);
            shelves.HideOld();
            shelves.OwnMaterials();
            shelves.Paint();
            if (shelves.boy != null) shelves.boy.localPosition = shelves.boyPlace;
            Instance = shelves;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var item in owned) Destroy(item);
        }

        /// <summary>O piso inteiro e as muretas da beira saem: no lugar deles, o vão com as fileiras.</summary>
        void HideOld()
        {
            var root = scenery.transform;
            var floor = root.Find("Piso");
            if (floor != null) floor.GetComponent<Renderer>().forceRenderingOff = true;
            foreach (Transform item in root)
            {
                if (!item.name.StartsWith("MuretaBaixa") || Mathf.Abs(item.localPosition.x) <= FloorEdge) continue;
                foreach (var part in item.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = true;
            }
        }

        /// <summary>Uma cópia por coluna: apagar uma coluna é mudar poucos materiais, e o lote do SRP continua valendo.</summary>
        void OwnMaterials()
        {
            warmLight = lightOn.GetColor(EmissionId);
            dullColor = dull[0].GetColor(ColorId);
            dullGlow = dull[0].GetColor(EmissionId);
            columnLight = new Material[FinalTimeline.Columns];
            columnDull = new Material[FinalTimeline.Columns, dull.Length];
            for (int i = 0; i < FinalTimeline.Columns; i++)
            {
                columnLight[i] = Own(lightOn);
                for (int k = 0; k < dull.Length; k++) columnDull[i, k] = Own(dull[k]);
            }
            foreach (var pod in pods)
            {
                pod.lid.sharedMaterial = frozen;
                pod.light.sharedMaterial = columnLight[pod.column];
                if (pod.inside == null) continue;
                foreach (var skin in pod.inside.GetComponentsInChildren<Renderer>(true))
                {
                    var own = Own(skin.sharedMaterial);
                    skin.sharedMaterial = own;
                    people.Add((own, own.GetColor(ColorId), pod.column));
                }
                pod.inside.SetActive(false);
            }
            foreach (var item in shelfLights) item.renderer.sharedMaterial = columnLight[item.column];
            foreach (var fire in fires) foreach (var light in fire.lights) light.enabled = false;
            if (hole != null) hole.SetActive(false);
        }

        Material Own(Material source)
        {
            var copy = new Material(source);
            owned.Add(copy);
            return copy;
        }

        /// <summary>O botão foi apertado: guarda de onde a câmera parte.</summary>
        public void Begin()
        {
            view = Camera.main;
            if (view != null) restPlace = view.transform.position;
            since = 0f;
        }

        /// <summary>Um quadro da cena, <paramref name="seconds"/> depois do botão.</summary>
        public void Play(float seconds)
        {
            if (since < 0f) Begin();
            since = seconds;
            if (!swapped && FinalTimeline.Reveal(since) >= FinalTimeline.SwapReveal) ShowPeople();
            if (!fallen && since >= FinalTimeline.FallAt)
            {
                fallen = true;
                scenery.Fall(kneelTurn);
            }
            if (!kneeSound && since >= FinalTimeline.FallAt + KneesAfter)
            {
                kneeSound = true;
                AudioService.Play(SoundCue.FinalFall);
            }
            if (!closing && since >= FinalTimeline.SilenceAt)
            {
                closing = true;
                AudioService.Play(SoundCue.FinalSilence);
                AudioService.Play(SoundCue.FinalRumble);
            }
            while (fired < fires.Length && since >= FinalTimeline.Blasts[fired].At) Explode(fired++);
            scenery.Dim = FinalTimeline.Dim(since);
            Paint();
        }

        /// <summary>No escuro da queda do filtro as caixas congeladas viram cápsulas com gente dentro.</summary>
        void ShowPeople()
        {
            swapped = true;
            foreach (var pod in pods)
            {
                pod.lid.sharedMaterial = pod.near ? clear : pod.dead ? deadLid : columnDull[pod.column, pod.shade];
                if (pod.dead) pod.light.sharedMaterial = deadLight;
                if (pod.inside != null) pod.inside.SetActive(true);
            }
        }

        void Explode(int index)
        {
            foreach (var particles in fires[index].particles) particles.Play(true);
            AudioService.Play(index == 0 ? SoundCue.FinalTremor : index < FirstNear ? SoundCue.FinalBlastFar : SoundCue.FinalBlastNear,
                index == 0 ? 1f : FinalTimeline.Blasts[index].Power);
            if (index == holeBlast && hole != null) hole.SetActive(true);
        }

        void Paint()
        {
            float warm = swapped ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinalTimeline.SwapReveal, 0.7f, FinalTimeline.Reveal(since))) : 0f;
            for (int i = 0; i < FinalTimeline.Columns; i++)
            {
                float power = FinalTimeline.ColumnPower(i, since);
                columnLight[i].SetColor(EmissionId, Color.Lerp(coldLight * (swapped ? 0f : 1f), warmLight, warm) * power);
                for (int k = 0; k < dull.Length; k++)
                {
                    columnDull[i, k].SetColor(ColorId, dullColor * Mathf.Lerp(0.12f, 1f, power));
                    columnDull[i, k].SetColor(EmissionId, dullGlow * warm * power);
                }
            }
            foreach (var (skin, color, column) in people)
            {
                float lit = Mathf.Lerp(DarkPerson, 1f, warm * FinalTimeline.ColumnPower(column, since));
                skin.SetColor(ColorId, new Color(color.r * lit, color.g * lit, color.b * lit, color.a));
            }
            foreach (var pod in pods)
                if (pod.lamp != null) pod.lamp.intensity = lampPower * warm * FinalTimeline.ColumnPower(pod.column, since);
            for (int i = 0; i < fires.Length; i++)
            {
                float glow = FinalTimeline.Burn(i, since);
                foreach (var light in fires[i].lights)
                {
                    light.enabled = glow > 0.001f;
                    light.intensity = fires[i].power * glow;
                }
            }
        }

        /// <summary>A câmera do jogo não anda com ele parado: aqui ela chega perto dela e treme, em tempo real.</summary>
        void LateUpdate()
        {
            if (since < 0f || view == null) return;
            var axes = view.transform;
            Vector3 way = scenery.transform.TransformPoint(focus) - restPlace;
            float near = FinalTimeline.Approach(since);
            float shake = FinalTimeline.Shake(since) * shakeMeters;
            float right = Vector3.Dot(way, axes.right) * near + shake * Wave(0f);
            float up = Vector3.Dot(way, axes.up) * near + shake * Wave(7f);
            axes.position = restPlace + axes.right * right + axes.up * up;
            view.orthographicSize = FinalTimeline.CameraSize(since);
        }

        float Wave(float seed) => Mathf.PerlinNoise(since * 13f, seed) * 2f - 1f;
    }
}
