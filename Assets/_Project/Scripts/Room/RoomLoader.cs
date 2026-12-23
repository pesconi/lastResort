using System;
using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Monta a sala da vez a cada carga da cena: acha o setor da tentativa no catálogo, cria o prefab da sala sorteada
    /// (com a malha de navegação dela), cria os inimigos a partir dos moldes e devolve ao jogador a vida trazida da sala
    /// anterior. Não conhece nenhum setor, sala ou inimigo em particular: tudo vem dos dados.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RoomLoader : MonoBehaviour
    {
        /// <summary>O molde (inativo na cena) de um tipo de inimigo.</summary>
        [Serializable]
        public struct EnemyTemplate
        {
            public EnemyDefinition definition;
            public EnemyBrain template;
        }

        [SerializeField] private RoomDirector director;
        [SerializeField] private PlayerController player;
        [SerializeField] private SectorCatalog campaign;
        [Tooltip("Moldes inativos na cena; cada sala clona quantos precisar.")]
        [SerializeField] private EnemyTemplate[] templates = new EnemyTemplate[0];
        [Tooltip("Onde a sala da vez é criada.")]
        [SerializeField] private Transform roomParent;
        [Tooltip("Corredor do final trágico (fatia 4.3), montado no lugar da sala quando a tentativa venceu o último chefão.")]
        [SerializeField] private RoomLayout finalRoom;

        /// <summary>Atalho de teste (<c>-lr-teste</c>): no começo da partida, vai ao setor pedido ou ao corredor do final.</summary>
        void ApplyTestStart()
        {
            if (SceneryProof.Enabled && (!RunState.HasRun || RunState.IsCapsule))
            {
                // Direto na sala do cenário, também depois de recomeçar: a cápsula fica de fora desta prova.
                if (!RunState.HasRun) RunState.NewRun(campaign.First.Plan);
                for (int i = 0; i < SceneryProof.FirstRoomIndex; i++) RunState.Advance(-1);
                return;
            }
            if (!TestStart.Active || RunState.HasRun) return;
            var first = campaign.First;
            RunState.NewRun(first.Plan);
            if (TestStart.Mode == TestStartMode.Welder || TestStart.Mode == TestStartMode.NewEnemies || TestStart.Mode == TestStartMode.Guard)
            {
                for (int i = 0; i < 3; i++) RunState.Advance(-1); // uma sala de combate do setor 1
                return;
            }
            if (TestStart.Mode == TestStartMode.Boss1)
            {
                while (!RunState.IsLastRoom) RunState.Advance(-1); // direto na arena do chefão do setor 1
                return;
            }
            if (TestStart.Sector == 1) return; // setor1 e arte: na cápsula
            // O mesmo caminho da porta do chefão: sorteia as salas do setor e libera a memória de entrada dele.
            for (int number = 2; number <= TestStart.Sector; number++) RunState.EnterSector(campaign.Find(number).Plan, -1);
            if (!TestStart.StartsAtFinal) StoryState.SectorPassed(TestStart.Sector);
            if (TestStart.Mode == TestStartMode.Boss2 || TestStart.Mode == TestStartMode.Boss3)
            {
                while (!RunState.IsLastRoom) RunState.Advance(-1); // direto na arena do chefão
                return;
            }
            if (!TestStart.StartsAtFinal) return;
            while (!RunState.IsLastRoom) RunState.Advance(-1);
            RunState.EnterFinal(-1);
        }

        public RoomLayout Current { get; private set; }

        /// <summary>Atalho <c>-lr-teste inimigos</c>: a sala de combate traz os três inimigos novos juntos.</summary>
        public static bool NewEnemiesTest => TestStart.Active && (TestStart.Mode == TestStartMode.NewEnemies || TestStart.Mode == TestStartMode.Guard);

        /// <summary>Atalho <c>-lr-teste guarda</c> (4.7): a sala de combate traz o Guarda pesado com Civis, Perseguidor e Aríete.</summary>
        public static bool GuardTest => TestStart.Active && TestStart.Mode == TestStartMode.Guard;

        /// <summary>Atalho <c>-lr-teste arte</c> (Arte A1): cápsula com um inimigo de cada em vitrine e, nas salas, os oito tipos misturados, com os modelos novos.</summary>
        public static bool ArtTest => ArtProof.ArtRooms;

        /// <summary>A onda 1 desta sala nasce do planejador (<c>RoomWaves</c>), não dos pontos da sala.</summary>
        public bool PlannerOwnsFirstWave =>
            NewEnemiesTest || ArtTest || RoomWavePlanner.TakesOver(Sector.mix, RunState.HasRun ? RunState.Seed : 0, RunState.Index);

        /// <summary>A mistura em vigor (a do setor; no atalho de teste dos inimigos novos, a de teste).</summary>
        public WaveMix Mix => NewEnemiesTest || ArtTest ? WaveMix.TestRoom : Sector.mix;
        public SectorDefinition Sector { get; private set; }

        void Awake()
        {
            StoryState.UseSectors(campaign.Memories());
            ApplyTestStart();
            Sector = campaign.Find(RunState.Sector);
            if (!RunState.HasRun || Sector == null || !Sector.Plan.Equals(RunState.Plan))
            {
                Sector = campaign.First;
                RunState.NewRun(Sector.Plan);
            }
            SectorLookApplier.Apply(Sector.look);
            bool final = RunState.InFinal && finalRoom != null;
            Current = Instantiate(final ? finalRoom : Sector.rooms[SceneryProof.RoomFor(RunState.CurrentRoom, RunState.IsLastRoom)], roomParent);
            SceneryProof.Install(Current, player.transform);
            if (final) FinalMock.Install(Current);
            if (final) FinalShelves.Install(Current);
            if (final) director.EnterFinalMode();

            if (ArtProof.Enabled) ArtProof.Install(player, TemplateOf, Template, Current.Spawns.Count == 0 && Current.BossSpawns.Length == 0 && !final);

            var enemies = new List<EnemyBrain>();
            // Setor com mistura: o planejador monta a onda 1 inteira (RoomWaves), então os inimigos da sala não nascem aqui.
            if (final || Current.Spawns.Count == 0 || !PlannerOwnsFirstWave)
                foreach (var spawn in Current.Spawns) Spawn(Template(spawn.enemy), spawn.point, enemies);
            foreach (var point in Current.BossSpawns) if (!final) Spawn(Template(Sector.boss), point, enemies);
            director.Setup(campaign, Sector, Current.DisplayName, enemies.ToArray());
        }

        void Start()
        {
            // As melhorias do corpo valem desde a cápsula e as da tentativa em toda sala; a vida levada entra depois, já com o máximo novo.
            var body = BodyState.Modifiers();
            if (body.Count > 0) player.ApplyBody(body);
            if (RunState.Upgrades.Count > 0) player.ApplyUpgrades(RunState.Upgrades);
            if (TestStart.Active) player.SetBaseHealth(TestStart.PlayerHealth); // só no atalho de teste: vida de sobra para atravessar (entra na base: não some ao escolher melhoria)
            if (RunState.CarriedHealth > 0) player.Combatant.Health.SetCurrent(RunState.CarriedHealth);
        }

        /// <summary>
        /// Molde de um inimigo do papel pedido: em rodízio (<paramref name="turn"/>) entre os que a sala tem ou, se ela não
        /// tem nenhum, entre os do setor. Nulo se o setor também não tem.
        /// </summary>
        public EnemyBrain PickTemplate(EnemyRole role, int turn)
        {
            var options = Current.EnemiesOf(role);
            if (options.Length == 0) options = Sector.enemies.Where(e => e != null && e.role == role).ToArray();
            if (options.Length == 0 && (NewEnemiesTest || ArtTest)) options = templates.Select(t => t.definition).Where(e => e != null && e.role == role).ToArray();
            return options.Length == 0 ? null : Template(options[turn % options.Length]);
        }

        EnemyBrain TemplateOf(EnemyRole role)
        {
            foreach (var pair in templates)
                if (pair.definition != null && pair.definition.role == role) return pair.template;
            return null;
        }

        EnemyBrain Template(EnemyDefinition definition)
        {
            foreach (var pair in templates)
                if (pair.definition == definition && pair.template != null) return pair.template;
            Debug.LogError("[RoomLoader] Sem molde na cena para o inimigo " + (definition != null ? definition.name : "(vazio)"));
            return null;
        }

        static void Spawn(EnemyBrain template, Transform point, List<EnemyBrain> into)
        {
            if (template == null || point == null) return;
            var enemy = Instantiate(template, point.position, point.rotation);
            enemy.name = template.name;
            enemy.gameObject.SetActive(true);
            into.Add(enemy);
        }
    }
}
