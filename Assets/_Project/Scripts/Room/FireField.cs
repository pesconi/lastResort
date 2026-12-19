using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Player;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Room
{
    /// <summary>
    /// O fogo do Soldador na sala (3.7f): sabe a porta e o ponto de entrada, acha onde uma mancha pode cair
    /// (<see cref="FirePatchRules"/>) e apaga tudo quando a sala acaba, o jogador morre ou a cena troca.
    /// </summary>
    public sealed class FireField : MonoBehaviour
    {
        public const string SourceName = "Fogo do Soldador";

        [SerializeField] private FireTuning tuning;
        [SerializeField] private PlayerController player;
        [SerializeField] private RoomDirector director;
        [SerializeField] private Material warnMaterial;
        [SerializeField] private Material fireMaterial;
        [SerializeField] private LayerMask targets = 1 << 8;

        readonly List<FirePatch> patches = new List<FirePatch>();
        readonly List<Vector2> keepClear = new List<Vector2>();
        WalkGrid grid;

        public static FireField Instance { get; private set; }
        public FireTuning Tuning => tuning;
        public IReadOnlyList<FirePatch> Patches => patches;
        public Material WarnMaterial => warnMaterial;
        public Material FireMaterial => fireMaterial;
        public LayerMask Targets => targets;
        /// <summary>Golpes de fogo acertados desde o início da cena (medição e fumaça).</summary>
        public int HitsDealt { get; internal set; }
        /// <summary>Manchas que já foram marcadas desde o início da cena.</summary>
        public int PatchesPlaced { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            // A porta e o ponto onde o jogador começa a sala (a cena o põe sempre no mesmo lugar).
            if (director != null && director.Exit != null) keepClear.Add(Flat(director.Exit.transform.position));
            if (player != null) keepClear.Add(Flat(player.transform.position));
        }

        void OnEnable()
        {
            if (director != null) director.Cleared += ClearAll;
        }

        void Start()
        {
            if (player != null && player.Combatant != null) player.Combatant.Died += ClearAll;
        }

        void OnDisable()
        {
            if (director != null) director.Cleared -= ClearAll;
            if (player != null && player.Combatant != null) player.Combatant.Died -= ClearAll;
            ClearAll();
            if (Instance == this) Instance = null;
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        public int ActiveOf(object owner)
        {
            int n = 0;
            foreach (var p in patches) if (p != null && p.Owner == owner) n++;
            return n;
        }

        /// <summary>Apaga todas as manchas (sala limpa, jogador morto).</summary>
        public void ClearAll()
        {
            for (int i = patches.Count - 1; i >= 0; i--) if (patches[i] != null) patches[i].Extinguish();
            patches.Clear();
        }

        internal void Forget(FirePatch patch) => patches.Remove(patch);

        /// <summary>Procura um lugar válido perto de <paramref name="around"/> e marca a mancha ali. Falso se não achou.</summary>
        public bool TryPlace(Vector3 around, object owner, out FirePatch patch)
        {
            patch = null;
            grid ??= BuildGrid();
            var others = new List<FireShape>();
            foreach (var p in patches) if (p != null && p.IsLive) others.Add(new FireShape(Flat(p.transform.position), tuning.radius));
            for (int i = 0; i < tuning.placementTries; i++)
            {
                Vector2 jitter = i == 0 ? Vector2.zero : Random.insideUnitCircle * tuning.scatter;
                Vector3 candidate = around + new Vector3(jitter.x, 0f, jitter.y);
                if (!NavMesh.SamplePosition(candidate, out var hit, 1.2f, NavMesh.AllAreas)) continue;
                if (!FirePatchRules.IsValid(Flat(hit.position), tuning.radius, keepClear, tuning.keepClearDistance, others,
                        tuning.minGapBetweenPatches, grid, tuning.playerMargin, tuning.minReachFraction)) continue;
                patch = FirePatch.Create(this, hit.position, owner);
                patches.Add(patch);
                PatchesPlaced++;
                return true;
            }
            return false;
        }

        WalkGrid BuildGrid()
        {
            var tri = NavMesh.CalculateTriangulation();
            if (tri.vertices == null || tri.vertices.Length == 0) return null;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var v in tri.vertices)
            {
                min = Vector2.Min(min, Flat(v));
                max = Vector2.Max(max, Flat(v));
            }
            float cell = tuning.gridCell;
            int w = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / cell));
            int h = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / cell));
            float y = tri.vertices[0].y;
            return new WalkGrid(min.x, min.y, w, h, cell, c =>
                NavMesh.SamplePosition(new Vector3(c.x, y, c.y), out var hit, cell * 0.5f, NavMesh.AllAreas)
                && Mathf.Abs(hit.position.x - c.x) <= cell * 0.5f + 0.01f && Mathf.Abs(hit.position.z - c.y) <= cell * 0.5f + 0.01f);
        }
    }
}
