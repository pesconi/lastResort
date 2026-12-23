using System.Linq;
using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.1: monta a cena dos setores (Setor1.unity) a partir da cena de estilo da etapa 2. A casca da sala
    /// (chão, paredes, cenário, luz, pós) é a mesma; cada sala feita à mão é um prefab com obstáculos, pontos de
    /// inimigo e malha de navegação próprios (fatia 4.1), listado no <c>SectorDefinition</c> do setor dela. A sala da vez é escolhida em jogo por <see cref="RoomLoader"/>.
    /// </summary>
    public static class Etapa3
    {
        public const string ScenePath = "Assets/Scenes/Setor1.unity";
        const string StyleMaterialDir = "Assets/_Project/Materiais/Estilo";
        const int PlayerLayer = 8, EnemyLayer = 9, ProjectileLayer = 10;

        static readonly Vector3 DoorPosition = new Vector3(0f, 0f, 8.2f);

        /// <summary>Uma sala do conjunto: nome, obstáculos (centro do chão e tamanho) e pontos de inimigo.</summary>
        internal sealed class LayoutSpec
        {
            public string name;
            public (Vector3 position, Vector3 size)[] blocks = new (Vector3, Vector3)[0];
            public Vector3[] chasers = new Vector3[0];
            public Vector3[] shooters = new Vector3[0];
            public Vector3[] rams = new Vector3[0];
            public Vector3[] bosses = new Vector3[0];
            public Vector3[] adds = new Vector3[0];
            /// <summary>Tipo de peça de cada bloco, na ordem de <see cref="blocks"/> (4.5; nulo = bloco liso do setor 1).</summary>
            public string[] kinds;
            /// <summary>Objetos soltos no chão, sem colisão: tipo, posição e giro (4.5).</summary>
            public (string kind, Vector3 position, float yaw)[] items = new (string, Vector3, float)[0];
        }

        // O índice 0 é a cápsula de impressão. O jogador entra pelo sul (0, -5) e sai pela porta norte.
        internal static readonly LayoutSpec[] Specs =
        {
            new LayoutSpec { name = "Cápsula de impressão" },
            new LayoutSpec
            {
                name = "Porão de carga", // a sala da etapa 1 (os pilares A e B vêm da cena)
                chasers = new[] { new Vector3(-4f, 0f, 5f) },
                shooters = new[] { new Vector3(5f, 0f, 5f) },
            },
            new LayoutSpec
            {
                name = "Corredor de contêineres",
                blocks = new[] { (new Vector3(-4f, 0f, 0.5f), new Vector3(3f, 1.6f, 6f)), (new Vector3(4f, 0f, 0.5f), new Vector3(3f, 1.6f, 6f)) },
                chasers = new[] { new Vector3(-6.5f, 0f, 6f), new Vector3(6.5f, 0f, 6f) },
                shooters = new[] { new Vector3(0f, 0f, 6.5f) },
            },
            new LayoutSpec
            {
                name = "Doca",
                blocks = new[]
                {
                    (new Vector3(-5f, 0f, -1f), new Vector3(2f, 1.2f, 2f)), (new Vector3(5f, 0f, 2f), new Vector3(2f, 1.2f, 2f)),
                    (new Vector3(0f, 0f, 3f), new Vector3(4f, 1f, 1f)),
                },
                chasers = new[] { new Vector3(0f, 0f, 6.5f) },
                shooters = new[] { new Vector3(-6.5f, 0f, 6f), new Vector3(6.5f, 0f, 6f) },
            },
            new LayoutSpec
            {
                name = "Esteira",
                blocks = new[] { (new Vector3(-5f, 0f, 1f), new Vector3(7f, 0.8f, 0.8f)), (new Vector3(5f, 0f, 1f), new Vector3(7f, 0.8f, 0.8f)) },
                chasers = new[] { new Vector3(-5f, 0f, 6f), new Vector3(5f, 0f, 6f) },
                rams = new[] { new Vector3(0f, 0f, 7f) },
            },
            new LayoutSpec
            {
                name = "Pilha de carga",
                blocks = new[] { (new Vector3(0f, 0f, 1.5f), new Vector3(3f, 2f, 3f)) },
                chasers = new[] { new Vector3(-6f, 0f, 5f) },
                shooters = new[] { new Vector3(6f, 0f, 5f), new Vector3(0f, 0f, 7f) },
                rams = new[] { new Vector3(-3f, 0f, 7f) },
            },
            // Fatia 3.5: as salas 6 a 10 completam as 12 do setor 1 (cápsula + 10 de combate + chefão). Mesmo visual e os
            // mesmos três inimigos; um pouco mais cheias, porque o sorteio as mistura com as primeiras.
            new LayoutSpec
            {
                name = "Pátio de guindastes",
                blocks = new[] { (new Vector3(-3f, 0f, 3f), new Vector3(1.5f, 2f, 1.5f)), (new Vector3(3f, 0f, 3f), new Vector3(1.5f, 2f, 1.5f)) },
                chasers = new[] { new Vector3(-6f, 0f, 6f), new Vector3(6f, 0f, 6f) },
                shooters = new[] { new Vector3(6.5f, 0f, 1f) },
                rams = new[] { new Vector3(0f, 0f, 6.5f) },
            },
            new LayoutSpec
            {
                name = "Câmara fria",
                blocks = new[]
                {
                    (new Vector3(-4f, 0f, 2f), new Vector3(1.6f, 1.2f, 1.6f)), (new Vector3(0f, 0f, 0.5f), new Vector3(1.6f, 1.2f, 1.6f)),
                    (new Vector3(4f, 0f, 2f), new Vector3(1.6f, 1.2f, 1.6f)),
                },
                chasers = new[] { new Vector3(0f, 0f, 4.5f) },
                shooters = new[] { new Vector3(-6.5f, 0f, 6.5f), new Vector3(6.5f, 0f, 6.5f), new Vector3(0f, 0f, 7f) },
            },
            new LayoutSpec
            {
                name = "Linha de inspeção", // barreira baixa no meio: os tiros passam por cima, os corpos dão a volta
                blocks = new[] { (new Vector3(0f, 0f, 2.5f), new Vector3(8f, 0.6f, 0.6f)) },
                chasers = new[] { new Vector3(-6f, 0f, 6f), new Vector3(6f, 0f, 6f), new Vector3(0f, 0f, 5.5f) },
                shooters = new[] { new Vector3(-3f, 0f, 7f) },
            },
            new LayoutSpec
            {
                name = "Depósito de lacres",
                blocks = new[] { (new Vector3(-4f, 0f, 4f), new Vector3(2f, 1.6f, 2f)), (new Vector3(4f, 0f, 4f), new Vector3(2f, 1.6f, 2f)) },
                shooters = new[] { new Vector3(0f, 0f, 6.5f) },
                rams = new[] { new Vector3(-6.5f, 0f, 6.5f), new Vector3(6.5f, 0f, 6.5f) },
            },
            new LayoutSpec
            {
                name = "Antecâmara", // a última antes do chefão no conjunto; pode cair em qualquer posição do sorteio
                blocks = new[] { (new Vector3(-3f, 0f, 2f), new Vector3(1f, 2f, 1f)), (new Vector3(3f, 0f, 2f), new Vector3(1f, 2f, 1f)) },
                chasers = new[] { new Vector3(-6f, 0f, 5f), new Vector3(6f, 0f, 5f) },
                shooters = new[] { new Vector3(-4f, 0f, 7f), new Vector3(4f, 0f, 7f) },
                rams = new[] { new Vector3(0f, 0f, 6.5f) },
            },
            // Fatia 3.3: a sala do chefão fica por último (RoomLoader a põe no fim de toda tentativa). Arena aberta,
            // com dois pilares baixos para se proteger das rajadas sem travar a investida pelo meio.
            new LayoutSpec
            {
                name = "Posto de segurança",
                blocks = new[] { (new Vector3(-5f, 0f, 1.5f), new Vector3(1.3f, 1.6f, 1.3f)), (new Vector3(5f, 0f, 1.5f), new Vector3(1.3f, 1.6f, 1.3f)) },
                bosses = new[] { new Vector3(0f, 0f, 5.5f) },
                // Fatia 3.7a: por onde entram os reforços do chefão (flancos, fora do alcance imediato de quem fica no centro).
                adds = new[] { new Vector3(-6.5f, 0f, 5f), new Vector3(6.5f, 0f, 5f), new Vector3(-6.5f, 0f, -3f), new Vector3(6.5f, 0f, -3f) },
            },
        };

        [MenuItem("LastResort/Etapa 3.1 - Criar cena do setor")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Etapa2.ScenePath) == null) Etapa2.CreateScene();
            // Copia o conteúdo por cima em vez de apagar e recriar: a cena mantém o GUID dela (o build settings aponta por ele).
            bool copied = true;
            if (System.IO.File.Exists(ScenePath))
            {
                System.IO.File.Copy(Etapa2.ScenePath, ScenePath, true);
                AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            }
            else copied = AssetDatabase.CopyAsset(Etapa2.ScenePath, ScenePath);
            if (!copied)
            {
                Debug.LogError("[Etapa3] Não foi possível copiar " + Etapa2.ScenePath);
                return;
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // A malha única da etapa 1 dá lugar a uma malha por sala.
            var oldSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (oldSurface != null) Object.DestroyImmediate(oldSurface.gameObject);

            var obstacle = Find("Pilar A").GetComponent<Renderer>().sharedMaterial;
            var trim = LoadMat("Estrutura");
            var cold = LoadMat("FaixaFria");
            var warm = LoadMat("FaixaQuente");

            var chaser = Template("Perseguidor");
            var shooter = Template("Atirador");
            var ram = Etapa3_2.BuildRamTemplate(chaser);
            var welder = Etapa3_7f.BuildWelderTemplate(chaser);
            var shield = Etapa4_4.BuildShieldTemplate(chaser);
            var runner = Etapa4_4.BuildRunnerTemplate(chaser);
            var civilian = Etapa4_4.BuildCivilianTemplate(chaser);
            var guardian = Etapa4_7.BuildGuardTemplate(chaser);
            var boss = Etapa3_3.BuildBossTemplate(chaser, shooter);
            var duelist = Etapa4_6.BuildDuelistTemplate(chaser, shooter);
            var commander = Etapa4_9.BuildCommanderTemplate(chaser);
            var catalog = Etapa3_2.EnsureUpgrades();
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
            {
                Debug.LogError("[Etapa3] Jogador (PlayerController) não encontrado em " + Etapa2.ScenePath);
                return;
            }
            ArteA2a.WireCamera(player);

            var exit = BuildDoor(player.transform, trim, cold, warm);
            var types = Etapa4_1.EnsureEnemies();
            var sector1 = BuildRooms(1, Specs, obstacle, types, layouts =>
            {
                Find("Pilar A").transform.SetParent(layouts[1].transform, true);
                Find("Pilar B").transform.SetParent(layouts[1].transform, true);
                // As faixas de luz do topo dos pilares (criadas em Arena pela Etapa 2) vão junto: sem o pilar embaixo, flutuam.
                foreach (var strip in Find("Arena").GetComponentsInChildren<Transform>(true).Where(t => t.name == "Faixa" && t.parent.name == "Arena").ToArray())
                    strip.SetParent(layouts[1].transform, true);
                BuildCapsule(layouts[0].transform, trim, cold);
            });
            var campaign = Etapa4_1.EnsureCampaign(types, sector1, (number, specs) => BuildRooms(number, specs, obstacle, types, null, number == 2 ? Etapa4_5.Dress : number == 3 ? Etapa4_8.Dress : null));

            var sala = Find("Sala");
            var director = sala.GetComponent<RoomDirector>();
            Set(director, ("enemies", new Object[0]), ("exit", exit));
            var loader = sala.AddComponent<RoomLoader>();
            Set(loader, ("director", director), ("player", player), ("campaign", campaign), ("roomParent", new GameObject("Salas").transform));
            SetPairs(loader, "templates", "definition", "template", new (Object, Object)[]
            {
                (types.chaser, chaser), (types.shooter, shooter), (types.ram, ram), (types.boss, boss), (types.welder, welder),
                (types.shield, shield), (types.runner, runner), (types.civilian, civilian), (types.duelist, duelist), (types.guard, guardian), (types.commander, commander),
            });
            Set(sala.AddComponent<UpgradeScreen>(), ("catalog", catalog), ("director", director), ("player", player));
            var endScreen = sala.AddComponent<CycleEndScreen>();
            Set(endScreen, ("director", director));
            Set(sala.AddComponent<BossHud>(), ("director", director));
            Etapa3_4.Wire(sala, director, endScreen);
            Etapa3_5.Wire(sala, director);
            Etapa3_7.Wire(sala, exit, player);
            Etapa3_7d.Wire(boss);
            Etapa3_7b.Wire(sala, director, player);
            Etapa4_1b.Wire(sala, director, player);
            Etapa4_3.Wire(sala, director, player, loader);
            Etapa3_7f.Wire(sala, director, player, types, campaign);
            Etapa4_4.Wire(types, campaign);
            Etapa4_6.Wire(sala, director, player);
            Etapa4_7.Wire(sala, loader, director, types, campaign);

            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa3] Cena criada: " + ScenePath + "; salas por setor: " + string.Join(", ", campaign.sectors.Select(s => s.rooms.Length)));
        }

        /// <summary>
        /// Monta as salas de um setor dentro da casca aberta, assa a malha de cada uma, salva cada sala como prefab em
        /// <c>Salas/SetorN</c> e as tira da cena. A última é a do chefão e ganha as placas de armadilha.
        /// </summary>
        static RoomLayout[] BuildRooms(int sector, LayoutSpec[] specs, Material obstacle, Etapa4_1.EnemyTypes types, System.Action<RoomLayout[]> decorate, System.Action<RoomLayout, LayoutSpec> dress = null)
        {
            string dir = Etapa4_1.RoomsDir + "/Setor" + sector;
            EnsureFolder(dir);
            var root = new GameObject("Salas do setor " + sector).transform;
            var layouts = specs.Select((spec, i) => BuildLayout(i, spec, root, obstacle, types)).ToArray();
            decorate?.Invoke(layouts);
            if (dress != null) for (int i = 0; i < layouts.Length; i++) dress(layouts[i], specs[i]);
            if (sector == 1) Etapa3_7d.BuildTraps(layouts[layouts.Length - 1]); // só o chefão 1 usa placas (4.6 e 4.9 têm golpes próprios no chão)
            BakeAll(layouts, dir);

            var prefabs = new RoomLayout[layouts.Length];
            for (int i = 0; i < layouts.Length; i++)
            {
                layouts[i].transform.SetParent(null, true);
                layouts[i].gameObject.SetActive(true); // o prefab nasce ligado: a malha entra quando a sala é criada
                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(layouts[i].gameObject, dir + "/Sala_" + i.ToString("00") + ".prefab").GetComponent<RoomLayout>();
                Object.DestroyImmediate(layouts[i].gameObject);
            }
            Object.DestroyImmediate(root.gameObject);
            return prefabs;
        }

        static RoomLayout BuildLayout(int index, LayoutSpec spec, Transform parent, Material obstacle, Etapa4_1.EnemyTypes types)
        {
            var go = new GameObject("Layout " + index.ToString("00") + " " + spec.name);
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<RoomLayout>();
            foreach (var (position, size) in spec.blocks)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "Bloco";
                block.transform.SetParent(go.transform, false);
                block.transform.localPosition = position + Vector3.up * (size.y * 0.5f);
                block.transform.localScale = size;
                block.GetComponent<Renderer>().sharedMaterial = obstacle;
            }
            var chasers = Points(go.transform, "Ponto Perseguidor", spec.chasers);
            var shooters = Points(go.transform, "Ponto Atirador", spec.shooters);
            var rams = Points(go.transform, "Ponto Ariete", spec.rams);
            var bosses = Points(go.transform, "Ponto Chefe", spec.bosses);
            var adds = Points(go.transform, "Ponto Add", spec.adds);
            Set(layout, ("displayName", spec.name), ("bossSpawns", (Object[])bosses), ("addSpawns", (Object[])adds));
            SetPairs(layout, "spawns", "enemy", "point", chasers.Select(p => ((Object)types.chaser, (Object)p))
                .Concat(shooters.Select(p => ((Object)types.shooter, (Object)p))).Concat(rams.Select(p => ((Object)types.ram, (Object)p))).ToArray());

            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << PlayerLayer) | (1 << EnemyLayer) | (1 << ProjectileLayer));
            return layout;
        }

        static Transform[] Points(Transform parent, string name, Vector3[] positions)
        {
            var points = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                points[i] = new GameObject(name + " " + (i + 1)).transform;
                points[i].SetParent(parent, false);
                points[i].localPosition = positions[i];
                points[i].localRotation = Quaternion.Euler(0f, 180f, 0f); // de frente para o sul, onde o jogador entra
            }
            return points;
        }

        /// <summary>A cápsula de impressão: base, anéis e hastes frias atrás do ponto onde o jogador aparece.</summary>
        static void BuildCapsule(Transform parent, Material trim, Material cold)
        {
            var capsule = new GameObject("Capsula").transform;
            capsule.SetParent(parent, false);
            capsule.localPosition = new Vector3(0f, 0f, -7f);
            var floorBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floorBase.name = "Base";
            floorBase.transform.SetParent(capsule, false);
            floorBase.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            floorBase.transform.localScale = new Vector3(2.6f, 0.15f, 2.6f);
            floorBase.GetComponent<Renderer>().sharedMaterial = trim;
            // Achatado pela escala, o colisor da peça virava uma cúpula por onde o jogador subia; assim é uma coluna do mesmo diâmetro.
            var column = floorBase.GetComponent<CapsuleCollider>();
            column.height = 40f;
            column.center = new Vector3(0f, 9f, 0f);
            Deco(PrimitiveType.Cylinder, "Anel", capsule, new Vector3(0f, 0.32f, 0f), new Vector3(2.2f, 0.02f, 2.2f), cold);
            Deco(PrimitiveType.Cylinder, "Topo", capsule, new Vector3(0f, 3.1f, 0f), new Vector3(2.6f, 0.12f, 2.6f), trim);
            Deco(PrimitiveType.Cylinder, "Anel Topo", capsule, new Vector3(0f, 2.96f, 0f), new Vector3(2.2f, 0.02f, 2.2f), cold);
            for (int i = 0; i < 4; i++)
            {
                float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(angle), 1.55f, Mathf.Sin(angle)) * 1f;
                at.y = 1.55f;
                Deco(PrimitiveType.Cube, "Haste " + (i + 1), capsule, at, new Vector3(0.08f, 2.8f, 0.08f), cold);
            }
            var light = new GameObject("Luz Capsula").AddComponent<Light>();
            light.transform.SetParent(capsule, false);
            light.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            light.type = LightType.Point;
            light.color = new Color(0.55f, 0.85f, 1f);
            light.intensity = 3f;
            light.range = 5f;
        }

        /// <summary>A porta norte: batente, barreira quente (fechada) e luz fria no chão (aberta).</summary>
        static RoomExit BuildDoor(Transform player, Material trim, Material cold, Material warm)
        {
            var door = new GameObject("Porta").transform;
            door.position = DoorPosition;
            Deco(PrimitiveType.Cube, "Batente E", door, new Vector3(-1.4f, 1.3f, 0.3f), new Vector3(0.3f, 2.6f, 0.4f), trim);
            Deco(PrimitiveType.Cube, "Batente D", door, new Vector3(1.4f, 1.3f, 0.3f), new Vector3(0.3f, 2.6f, 0.4f), trim);
            Deco(PrimitiveType.Cube, "Verga", door, new Vector3(0f, 2.7f, 0.3f), new Vector3(3.1f, 0.25f, 0.4f), trim);

            var closed = new GameObject("Fechada").transform;
            closed.SetParent(door, false);
            for (int i = 0; i < 5; i++)
                Deco(PrimitiveType.Cube, "Barra " + (i + 1), closed, new Vector3(0f, 0.3f + i * 0.5f, 0.3f), new Vector3(2.5f, 0.06f, 0.06f), warm);

            var open = new GameObject("Aberta").transform;
            open.SetParent(door, false);
            Deco(PrimitiveType.Cube, "Soleira", open, new Vector3(0f, 0.02f, 0f), new Vector3(2.4f, 0.02f, 1.4f), cold);
            var light = new GameObject("Luz Porta").AddComponent<Light>();
            light.transform.SetParent(open, false);
            light.transform.localPosition = new Vector3(0f, 1.5f, -0.5f);
            light.type = LightType.Point;
            light.color = new Color(0.55f, 0.85f, 1f);
            light.intensity = 4f;
            light.range = 4.5f;

            var exit = door.gameObject.AddComponent<RoomExit>();
            Set(exit, ("player", player), ("closedVisual", closed.gameObject), ("openVisual", open.gameObject));
            return exit;
        }

        /// <summary>Assa a malha de cada sala com só ela ligada e grava cada uma como asset.</summary>
        static void BakeAll(RoomLayout[] layouts, string dir)
        {
            foreach (var layout in layouts) layout.gameObject.SetActive(false);
            for (int i = 0; i < layouts.Length; i++)
            {
                layouts[i].gameObject.SetActive(true);
                var surface = layouts[i].GetComponent<NavMeshSurface>();
                BuildFloorMesh(surface);
                string path = dir + "/NavMesh_" + i.ToString("00") + ".asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(surface.navMeshData, path);
                surface.RemoveData();
                layouts[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Constrói a malha só no chão: o topo de blocos e paredes não é andável. Sem isso ficavam ilhas em cima deles, de onde
        /// um inimigo que caísse ali não sairia. O degrau do agente (<c>agentClimb</c>, 0,2 m) também não sobe bloco nenhum.
        /// </summary>
        internal static void BuildFloorMesh(NavMeshSurface surface)
        {
            const float StepHeight = 0.3f;
            const int NotWalkable = 1;
            var marks = new List<NavMeshModifier>();
            foreach (var solid in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (solid.isTrigger || solid.bounds.max.y < StepHeight || solid.GetComponent<NavMeshModifier>() != null) continue;
                var mark = solid.gameObject.AddComponent<NavMeshModifier>();
                mark.overrideArea = true;
                mark.area = NotWalkable;
                marks.Add(mark);
            }
            surface.BuildNavMesh();
            foreach (var mark in marks) Object.DestroyImmediate(mark);
        }

        static EnemyBrain Template(string name)
        {
            var go = Find(name);
            go.name = "Molde " + name;
            go.SetActive(false);
            return go.GetComponent<EnemyBrain>();
        }

        static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var entry = new EditorBuildSettingsScene(ScenePath, true);
            int at = scenes.FindIndex(s => s.path == ScenePath);
            if (at >= 0 && scenes[at].guid == entry.guid) return;
            if (at >= 0) scenes[at] = entry; // GUID antigo (a cena já foi recriada com outro): acerta a entrada
            else scenes.Add(entry);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ================================================================== Fumaça

        /// <summary>
        /// Roda em batch (sem -quit). Atravessa salas: em cada sala de combate confere os inimigos na malha, derruba
        /// todos, fere o jogador e passa pela porta; confere que a vida foi junto. Depois de 4 salas mata o jogador
        /// e confere que a reimpressão volta à cápsula com uma tentativa nova.
        /// </summary>
        public static void SmokeTest()
        {
            const int RoomsToCross = 4;
            const float Timeout = 120f;
            float start = -1f, roomStart = 0f;
            int crossed = 0, expectedHealth = -1, runsBeforeDeath = 0;
            bool killed = false, hurt = false, moved = false, checkedSpawns = false, died = false, done = false;
            RoomDirector seen = null;
            var visited = new List<int>();

            SmokeRunner.Run(ScenePath, "Etapa3", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado: " + crossed + " salas atravessadas");
                    Finish(errors);
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;

                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) memory.Skip();
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) upgrades.Choose(0);

                if (director != seen)
                {
                    // Sala nova (a cena recarregou).
                    seen = director;
                    roomStart = now;
                    killed = hurt = moved = checkedSpawns = false;
                    if (died)
                    {
                        if (RunState.Index != 0) errors.Add("A reimpressão não voltou à cápsula (sala " + RunState.Index + ")");
                        if (RunState.Runs != runsBeforeDeath + 1) errors.Add("A reimpressão não começou tentativa nova");
                        if (player.Combatant.Health.Fraction < 1f) errors.Add("A reimpressão não devolveu a vida cheia");
                        Debug.Log("[Etapa3] Reimpressão na cápsula; tentativa " + RunState.Runs);
                        Finish(errors);
                        return;
                    }
                    visited.Add(RunState.CurrentRoom);
                    if (!director.HasExit) errors.Add("Sala sem porta");
                    if (RunState.Index == 0 && RunState.Sequence.Length is < 8 or > Etapa4_10.Sector1MaxRooms)
                        errors.Add("Setor com " + RunState.Sequence.Length + " salas");
                    if (crossed >= RoomsToCross)
                    {
                        runsBeforeDeath = RunState.Runs;
                        died = true;
                        player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                        if (!player.IsDead) errors.Add("O jogador não morreu");
                    }
                    return;
                }
                if (died) return;
                float inRoom = now - roomStart;

                if (!checkedSpawns && inRoom > 0.5f)
                {
                    checkedSpawns = true;
                    if (expectedHealth > 0 && player.Combatant.Health.Current != expectedHealth)
                        errors.Add("A vida não foi para a sala seguinte: " + player.Combatant.Health.Current + " em vez de " + expectedHealth);
                    var enemies = Object.FindObjectsByType<EnemyBrain>();
                    int alive = 0;
                    foreach (var enemy in enemies)
                    {
                        if (!enemy.gameObject.activeInHierarchy) continue; // moldes
                        alive++;
                        if (!enemy.GetComponent<NavMeshAgent>().isOnNavMesh) errors.Add(enemy.name + " fora da malha na sala " + RunState.CurrentRoom);
                    }
                    bool capsule = RunState.CurrentRoom == 0;
                    if (capsule && alive > 0) errors.Add("Inimigos na cápsula");
                    if (!capsule && alive == 0) errors.Add("Sala " + RunState.CurrentRoom + " sem inimigos");
                    if (capsule && !director.Exit.IsOpen) errors.Add("Porta da cápsula fechada");
                    if (!capsule && director.Exit.IsOpen) errors.Add("Porta aberta com inimigos vivos");
                }

                if (!killed && inRoom > 1.5f)
                {
                    killed = true;
                    Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining(); // 3.7b: sem esperar as ondas
                    foreach (var enemy in Object.FindObjectsByType<EnemyBrain>())
                        if (enemy.gameObject.activeInHierarchy && !enemy.Combatant.IsDead)
                            enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                }

                if (killed && !hurt && inRoom > 2.5f)
                {
                    hurt = true;
                    if (director.Status != RoomDirector.Outcome.Cleared) errors.Add("Sala não ficou limpa: " + director.Status);
                    if (!director.Exit.IsOpen) errors.Add("Porta não abriu na sala limpa");
                    if (RunState.CurrentRoom != 0) player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 7, Vector3.forward, 0f));
                }

                if (hurt && !moved && inRoom > 3f)
                {
                    moved = true;
                    expectedHealth = RunState.IsLastRoom ? -1 : player.Combatant.Health.Current;
                    var body = player.GetComponent<CharacterController>();
                    body.enabled = false;
                    player.transform.position = director.Exit.PassPoint + Vector3.up * 0.05f;
                    body.enabled = true;
                    crossed++;
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3] Salas visitadas: " + string.Join(" > ", visited));
                Debug.Log("[Etapa3] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Utilidades

        static GameObject Find(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) Debug.LogError("[Etapa3] Objeto não encontrado na cena: " + name);
            return go;
        }

        internal static Material LoadMat(string name)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(StyleMaterialDir + "/" + name + ".mat");
            if (mat == null) Debug.LogError("[Etapa3] Material não encontrado: " + name);
            return mat;
        }

        /// <summary>Peça só visual, sem colisor (não afeta navegação, visão dos inimigos nem física).</summary>
        internal static void Deco(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal static void Set(Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var prop = so.FindProperty(name);
                if (prop == null)
                {
                    Debug.LogError("[Etapa3] Campo não encontrado: " + target.GetType().Name + "." + name);
                    continue;
                }
                switch (value)
                {
                    case Object[] array:
                        prop.arraySize = array.Length;
                        for (int i = 0; i < array.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                        break;
                    case Object obj: prop.objectReferenceValue = obj; break;
                    case string text: prop.stringValue = text; break;
                    case int number: prop.intValue = number; break;
                    case Vector3 place: prop.vector3Value = place; break;
                    case null: break;
                    default: Debug.LogError("[Etapa3] Tipo não tratado em " + target.GetType().Name + "." + name); break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Preenche uma lista de pares (dois campos por item).</summary>
        internal static void SetPairs(Object target, string list, string first, string second, (Object, Object)[] pairs)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(list);
            prop.arraySize = pairs.Length;
            for (int i = 0; i < pairs.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).FindPropertyRelative(first).objectReferenceValue = pairs[i].Item1;
                prop.GetArrayElementAtIndex(i).FindPropertyRelative(second).objectReferenceValue = pairs[i].Item2;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
