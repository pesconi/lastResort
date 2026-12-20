using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LastResort.Room
{
    /// <summary>
    /// "Eu seguro aqui" (chefão 2): paredes temporárias que fecham parte da arena. Cada uma começa com um aviso no chão, sobe
    /// só se ninguém estiver no lugar (<see cref="BarrierLife"/>), fica de pé por alguns segundos e desce. Onde caem é decidido por
    /// <see cref="BarrierRules"/>: nunca perto do jogador, nunca em cima da porta e nunca de modo que falte rota. Somem quando o
    /// chefão cai, o jogador morre ou a sala termina.
    /// </summary>
    public sealed class BossBarriers : MonoBehaviour
    {
        sealed class Wall
        {
            public GameObject root, warning, body;
            public Transform top, base_, postA, postB;
            public Renderer[] edges;
            public float upElapsed;
            public BarrierLife life;
            public readonly List<FireShape> shape = new List<FireShape>();
            public Vector3 center;
            public float yaw;
            public float rise;
        }

        [SerializeField] private BarrierTuning tuning;
        [SerializeField] private PlayerController player;
        [SerializeField] private RoomDirector director;
        [SerializeField] private Material warnMaterial;
        [SerializeField] private Material wallMaterial;
        [Tooltip("Borda acesa da parede de pé (cor do aviso), para ela ser lida de longe.")]
        [SerializeField] private Material edgeMaterial;
        [Tooltip("Nos últimos segundos de vida a borda pisca, avisando que a parede vai cair.")]
        [SerializeField] private float blinkSeconds = 0.8f;
        [Tooltip("Camadas de quem conta como \"alguém no lugar\" (jogador e inimigos).")]
        [SerializeField] private LayerMask occupants = 1 << 8;

        readonly List<Wall> walls = new List<Wall>();
        readonly List<Vector2> keepClear = new List<Vector2>();
        readonly List<FireShape> existing = new List<FireShape>();
        readonly List<FireShape> candidate = new List<FireShape>();
        readonly Collider[] found = new Collider[16];
        WalkGrid grid;
        float routeCheckAt;

        public static BossBarriers Instance { get; private set; }
        public BarrierTuning Tuning => tuning;
        public int Alive => walls.Count;
        /// <summary>Barreiras que subiram desde o início da cena.</summary>
        public int Raised { get; private set; }
        /// <summary>Barreiras anunciadas (aviso no chão) desde o início da cena.</summary>
        public int Announced { get; private set; }
        public int CancelledCount { get; private set; }
        /// <summary>Vezes em que uma barreira subiu com alguém dentro. Tem de ficar em 0.</summary>
        public int RaisedOnSomeone { get; private set; }
        /// <summary>Vezes em que, com barreiras de pé, o chão alcançável caiu abaixo do mínimo. Tem de ficar em 0.</summary>
        public int RouteViolations { get; private set; }
        public int MaxAliveSeen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake() => Instance = this;

        void OnDisable()
        {
            ClearAll();
            if (Instance == this) Instance = null;
        }

        /// <summary>Marca até <paramref name="count"/> barreiras novas. Devolve quantas achou lugar.</summary>
        public int Announce(int count)
        {
            if (tuning == null || player == null) return 0;
            int placed = 0;
            for (int i = 0; i < count && walls.Count < tuning.maxAlive; i++)
                if (TryPlace()) placed++;
            return placed;
        }

        bool TryPlace()
        {
            grid ??= NavWalkGrid.Build(tuning.gridCell);
            keepClear.Clear();
            if (director != null && director.Exit != null) keepClear.Add(Flat(director.Exit.transform.position));
            keepClear.Add(Flat(player.transform.position));
            existing.Clear();
            foreach (var w in walls) existing.AddRange(w.shape);

            for (int i = 0; i < tuning.placementTries; i++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(tuning.playerClearance + 1.5f, tuning.around);
                Vector3 wanted = player.transform.position + new Vector3(ring.x, 0f, ring.y);
                if (!NavMesh.SamplePosition(wanted, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                float yaw = Random.Range(0, 8) * 22.5f;
                BarrierRules.Footprint(Flat(hit.position), yaw, tuning.length, tuning.thickness * 0.5f + 0.15f, candidate);
                if (!BarrierRules.IsValid(candidate, existing, keepClear, tuning.playerClearance,
                        tuning.minGapBetween, grid, tuning.playerMargin, tuning.minReachFraction)) continue;
                walls.Add(Create(hit.position, yaw));
                Announced++;
                MaxAliveSeen = Mathf.Max(MaxAliveSeen, walls.Count);
                return true;
            }
            return false;
        }

        Wall Create(Vector3 position, float yaw)
        {
            var wall = new Wall { center = position, yaw = yaw, life = new BarrierLife(tuning.warnSeconds, tuning.upSeconds, tuning.maxHoldSeconds) };
            BarrierRules.Footprint(new Vector2(position.x, position.z), yaw, tuning.length, tuning.thickness * 0.5f + 0.15f, wall.shape);
            wall.root = new GameObject("Barreira (eu seguro aqui)");
            wall.root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            wall.warning = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.warning.name = "Aviso Barreira";
            Destroy(wall.warning.GetComponent<Collider>());
            wall.warning.transform.SetParent(wall.root.transform, false);
            wall.warning.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            wall.warning.transform.localScale = new Vector3(tuning.thickness + 0.5f, 0.01f, tuning.length + 0.4f);
            var wr = wall.warning.GetComponent<Renderer>();
            wr.sharedMaterial = warnMaterial;
            wr.shadowCastingMode = ShadowCastingMode.Off;

            wall.body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.body.name = "Parede";
            wall.body.transform.SetParent(wall.root.transform, false);
            wall.body.GetComponent<Renderer>().sharedMaterial = wallMaterial;
            wall.body.GetComponent<Collider>().enabled = false;
            wall.body.SetActive(false);
            Transform Edge(string name, Vector3 scale)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Cube);
                e.name = name;
                Destroy(e.GetComponent<Collider>());
                e.transform.SetParent(wall.body.transform, false);
                var er = e.GetComponent<Renderer>();
                er.sharedMaterial = edgeMaterial != null ? edgeMaterial : wallMaterial;
                er.shadowCastingMode = ShadowCastingMode.Off;
                e.transform.localScale = scale;
                return e.transform;
            }
            // Os filhos herdam a escala do corpo: as bordas são recalculadas em SetRise.
            wall.top = Edge("Borda Topo", Vector3.one);
            wall.base_ = Edge("Borda Base", Vector3.one);
            wall.postA = Edge("Poste A", Vector3.one);
            wall.postB = Edge("Poste B", Vector3.one);
            wall.edges = new[] { wall.top.GetComponent<Renderer>(), wall.base_.GetComponent<Renderer>(), wall.postA.GetComponent<Renderer>(), wall.postB.GetComponent<Renderer>() };
            SetRise(wall, 0f);
            return wall;
        }

        void SetRise(Wall wall, float t)
        {
            float h = Mathf.Max(0.05f, tuning.height * t);
            wall.body.transform.localScale = new Vector3(tuning.thickness, h, tuning.length);
            wall.body.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            // Bordas em metros reais, divididas pela escala do corpo (os filhos herdam a escala).
            const float edge = 0.14f, out_ = 0.08f;
            Vector3 sc = wall.body.transform.localScale;
            void Place(Transform t, Vector3 pos, Vector3 size)
            {
                t.localPosition = new Vector3(pos.x / sc.x, pos.y / sc.y, pos.z / sc.z);
                t.localScale = new Vector3(size.x / sc.x, size.y / sc.y, size.z / sc.z);
            }
            float w = tuning.thickness + out_, l = tuning.length + out_;
            Place(wall.top, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, edge, l));
            Place(wall.base_, new Vector3(0f, -h * 0.5f + edge * 0.5f, 0f), new Vector3(w, edge, l));
            Place(wall.postA, new Vector3(0f, 0f, l * 0.5f - edge * 0.5f), new Vector3(w, h, edge));
            Place(wall.postB, new Vector3(0f, 0f, -l * 0.5f + edge * 0.5f), new Vector3(w, h, edge));
        }

        void Update()
        {
            var boss = BossBrain.Current;
            if (walls.Count > 0 && (boss == null || boss.Combatant.IsDead || !boss.gameObject.activeInHierarchy))
            {
                ClearAll();
                return;
            }
            for (int i = walls.Count - 1; i >= 0; i--)
            {
                var wall = walls[i];
                var before = wall.life.State;
                bool occupied = wall.life.State == BarrierState.Warn && Occupied(wall);
                wall.life.Tick(Time.deltaTime, occupied);
                if (before == BarrierState.Warn && wall.life.State == BarrierState.Up) Rise(wall);
                if (wall.life.State == BarrierState.Up)
                {
                    wall.rise = Mathf.MoveTowards(wall.rise, 1f, Time.deltaTime / 0.25f);
                    SetRise(wall, wall.rise);
                    wall.upElapsed += Time.deltaTime;
                    bool ending = tuning.upSeconds - wall.upElapsed < blinkSeconds;
                    bool lit = !ending || Mathf.FloorToInt(Time.time * 10f) % 2 == 0; // pisca a 5 Hz no fim
                    foreach (var e in wall.edges) e.enabled = lit;
                }
                if (wall.life.State == BarrierState.Gone)
                {
                    if (wall.life.Cancelled) CancelledCount++;
                    Destroy(wall.root);
                    walls.RemoveAt(i);
                }
            }
            CheckRoutes();
        }

        bool Occupied(Wall wall)
        {
            var box = new Vector3(tuning.thickness * 0.5f + 0.3f, 1f, tuning.length * 0.5f + 0.3f);
            int n = Physics.OverlapBoxNonAlloc(wall.center + Vector3.up, box, found, Quaternion.Euler(0f, wall.yaw, 0f), occupants, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (CombatantRegistry.TryGet(found[i], out _)) return true;
            return false;
        }

        void Rise(Wall wall)
        {
            if (Occupied(wall)) RaisedOnSomeone++; // não deveria: a vida da barreira espera o lugar esvaziar
            Raised++;
            wall.warning.SetActive(false);
            wall.body.SetActive(true);
            wall.body.GetComponent<Collider>().enabled = true;
            var obstacle = wall.body.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = Vector3.one;
            obstacle.carving = true;
            obstacle.carvingMoveThreshold = 0.1f;
        }

        void CheckRoutes()
        {
            if (grid == null) return;
            routeCheckAt -= Time.deltaTime;
            if (routeCheckAt > 0f) return;
            routeCheckAt = 0.4f;
            existing.Clear();
            foreach (var w in walls) if (w.life.State == BarrierState.Up) existing.AddRange(w.shape);
            if (existing.Count == 0) return;
            // (a) com folga para o corpo, a porta ainda alcança quase todo o chão; (b) sem folga, o jogador, onde estiver, ainda alcança a porta.
            // (A folga não vale para o jogador: colado numa parede ele estaria "dentro" da área inflada sem estar preso.)
            if (director == null || director.Exit == null) return;
            var door = new List<Vector2> { Flat(director.Exit.transform.position) };
            var withPlayer = new List<Vector2>(door) { Flat(player.transform.position) };
            if (grid.Blocks(existing, tuning.playerMargin, door, tuning.minReachFraction) || grid.Blocks(existing, 0f, withPlayer, 0f)) RouteViolations++;
        }

        public void ClearAll()
        {
            foreach (var w in walls) if (w.root != null) Destroy(w.root);
            walls.Clear();
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
    }
}
