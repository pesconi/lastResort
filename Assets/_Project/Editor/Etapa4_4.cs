using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Room;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using LastResort.Player;
using LastResort.Style;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.4: Escudeiro, Corredor (bando) e Civil armado. Os comportamentos estão em <c>Enemies/</c>; aqui ficam os
    /// números (assets de <see cref="EnemyTuning"/>), os três moldes montados em código (silhueta e andar próprios), a mistura
    /// por setor (<see cref="WaveMix"/>), a ligação na cena e a fumaça. Os números são ponto de partida: o porquê de cada um
    /// está em <c>docs/decisoes.md</c>.
    /// </summary>
    public static class Etapa4_4
    {
        const string MaterialDir = "Assets/_Project/Materiais";
        static readonly Color ShieldColor = new Color(0.35f, 0.38f, 0.42f); // o mesmo de ShieldEnemy.SetFlash

        // ================================================================== Dados

        static void ShieldDefaults(EnemyTuning t)
        {
            t.maxHealth = 120;
            t.staggerTime = 0.3f;
            t.knockbackTaken = 0.5f;
            t.armoredWhileAttacking = true;
            t.moveSpeed = 3f;
            t.acceleration = 14f;
            t.turnSpeed = 110f; // gira devagar: dar a volta é a resposta
            t.attackRange = 1.9f;
            t.attackCooldown = 1.2f;
            t.trackFraction = 0.5f;
            t.firstAttackDelay = 1.2f;
            t.blockArcDegrees = 120f;
            t.melee = new MeleeAttackData
            {
                timing = new AttackTiming(0.7f, 0.12f, 0.95f), // a recuperação longa é a guarda aberta
                damage = 20, reach = 1.0f, radius = 1.1f, arcDegrees = 110f, knockback = 8f, lungeDistance = 0.7f,
            };
        }

        static void RunnerDefaults(EnemyTuning t)
        {
            t.maxHealth = 20; // um golpe do jogador (25) sem melhorias
            t.staggerTime = 0.25f;
            t.armoredWhileAttacking = false;
            t.moveSpeed = 7.5f;
            t.acceleration = 40f;
            t.turnSpeed = 720f;
            t.attackRange = 1.6f;
            t.attackCooldown = 0.9f;
            t.trackFraction = 0.6f;
            t.firstAttackDelay = 0.8f;
            t.swarmMaxAttackers = 2;
            t.surroundRadius = 3.4f;
            t.melee = new MeleeAttackData
            {
                // 0,4 s de aviso: o bote é rápido, o aviso tem de ser legível (mínimo pedido pelo dono: 0,35 s)
                timing = new AttackTiming(0.4f, 0.1f, 0.5f),
                damage = 10, reach = 0.9f, radius = 0.9f, arcDegrees = 110f, knockback = 4f, lungeDistance = 1.2f,
            };
        }

        static void CivilianDefaults(EnemyTuning t)
        {
            t.maxHealth = 40;
            t.staggerTime = 0.4f;
            t.armoredWhileAttacking = false;
            t.moveSpeed = 3.5f;
            t.acceleration = 20f;
            t.turnSpeed = 360f;
            t.attackRange = 1.8f;
            t.attackCooldown = 1.1f;
            t.trackFraction = 0.6f;
            t.firstAttackDelay = 1.0f;
            t.hesitateChance = 0.5f;
            t.hesitateRetreatShare = 0.4f;
            t.hesitateMin = 0.35f;
            t.hesitateMax = 0.9f;
            t.melee = new MeleeAttackData
            {
                timing = new AttackTiming(0.55f, 0.12f, 0.7f),
                damage = 12, reach = 1.0f, radius = 1.0f, arcDegrees = 110f, knockback = 5f, lungeDistance = 0.9f,
            };
        }

        internal static Material Mat(string name, Color color)
        {
            Etapa3.EnsureFolder(MaterialDir);
            string path = MaterialDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ================================================================== Moldes

        /// <summary>Base comum: clone do Perseguidor sem o visual, com colisor e agente do tamanho pedido e a tira de aviso.</summary>
        internal sealed class Base
        {
            public GameObject root;
            public Transform pivot;
            public Material silhouette, eyeMat;
            public GameObject warning;
            public int sight, targets;
            public Renderer eye;
        }

        internal static Base NewBase(EnemyBrain chaser, string moldName, EnemyTuning tuning, float radius, float warnWidth)
        {
            var source = chaser.transform;
            var b = new Base
            {
                silhouette = source.Find("Corpo").GetComponent<Renderer>().sharedMaterial,
                eyeMat = source.Find("Olho").GetComponent<Renderer>().sharedMaterial,
            };
            var warningMat = source.Find("Aviso").GetComponent<Renderer>().sharedMaterial;
            var chaserSo = new SerializedObject(chaser);
            b.sight = chaserSo.FindProperty("sightBlockers").intValue;
            b.targets = chaserSo.FindProperty("targetMask").intValue;

            var root = Object.Instantiate(chaser.gameObject, source.parent);
            root.name = moldName;
            root.SetActive(false);
            Object.DestroyImmediate(root.GetComponent<SilhouetteEye>());
            Object.DestroyImmediate(root.GetComponent<ChaserEnemy>());
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var agent = root.GetComponent<NavMeshAgent>();
            agent.radius = radius;
            agent.speed = tuning.moveSpeed;
            agent.acceleration = tuning.acceleration;
            root.GetComponent<CapsuleCollider>().radius = radius;

            b.root = root;
            b.pivot = new GameObject("Visual").transform;
            b.pivot.SetParent(root.transform, false);
            b.pivot.gameObject.layer = root.layer;

            var melee = tuning.melee;
            float length = melee.lungeDistance + melee.reach + melee.radius;
            var warn = Etapa3_2.Part(PrimitiveType.Cube, "Aviso", root.transform, new Vector3(0f, 0.03f, length * 0.5f),
                new Vector3(warnWidth, 0.01f, length), Vector3.zero, warningMat);
            warn.shadowCastingMode = ShadowCastingMode.Off;
            warn.gameObject.SetActive(false);
            b.warning = warn.gameObject;
            return b;
        }

        internal static Renderer AddEye(Base b, Vector3 position, float size)
        {
            var eye = Etapa3_2.Part(PrimitiveType.Sphere, "Olho", b.pivot, position, Vector3.one * size, Vector3.zero, b.eyeMat);
            eye.shadowCastingMode = ShadowCastingMode.Off;
            Etapa3.Set(b.root.AddComponent<SilhouetteEye>(), ("owner", b.root.GetComponent<Combatant>()), ("eye", eye));
            return eye;
        }

        internal static void Gait(Base b, float stepsPerMeter, float roll, float bob, float lean)
        {
            var gait = b.root.AddComponent<LumberGait>();
            var so = new SerializedObject(gait);
            so.FindProperty("pivot").objectReferenceValue = b.pivot;
            so.FindProperty("stepsPerMeter").floatValue = stepsPerMeter;
            so.FindProperty("rollDegrees").floatValue = roll;
            so.FindProperty("bob").floatValue = bob;
            so.FindProperty("leanDegrees").floatValue = lean;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Escudeiro: largo e firme, capacete, escudo-torre à frente (peça cinza, a única que pisca ao barrar), andar pesado e lento.</summary>
        public static ShieldEnemy BuildShieldTemplate(EnemyBrain chaser)
        {
            var tuning = Etapa3_2.LoadOrCreateTuning("AjustesEscudeiro", ShieldDefaults);
            var b = NewBase(chaser, "Molde Escudeiro", tuning, 0.6f, 2.2f);
            var shieldMat = Mat("Escudo", ShieldColor);
            var P = PrimitiveType.Capsule;
            var body = new List<Renderer>
            {
                Etapa3_2.Part(P, "Tronco", b.pivot, new Vector3(0f, 1.0f, -0.05f), new Vector3(0.6f, 0.52f, 0.44f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Cabeca", b.pivot, new Vector3(0f, 1.68f, 0f), Vector3.one * 0.3f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Capacete", b.pivot, new Vector3(0f, 1.78f, -0.02f), new Vector3(0.36f, 0.2f, 0.36f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Braco E", b.pivot, new Vector3(-0.42f, 1.0f, 0.2f), new Vector3(0.16f, 0.32f, 0.16f), new Vector3(60f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(P, "Braco D", b.pivot, new Vector3(0.42f, 0.95f, 0.05f), new Vector3(0.16f, 0.34f, 0.16f), new Vector3(0f, 0f, 8f), b.silhouette),
                Etapa3_2.Part(P, "Perna E", b.pivot, new Vector3(-0.17f, 0.36f, 0f), new Vector3(0.24f, 0.36f, 0.24f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Perna D", b.pivot, new Vector3(0.17f, 0.36f, 0f), new Vector3(0.24f, 0.36f, 0.24f), Vector3.zero, b.silhouette),
            };
            var shield = Etapa3_2.Part(PrimitiveType.Cube, "Escudo", b.pivot, new Vector3(0f, 1.05f, 0.55f), new Vector3(1.2f, 1.4f, 0.1f), Vector3.zero, shieldMat);
            AddEye(b, new Vector3(0.05f, 1.7f, 0.15f), 0.07f);
            Etapa3.Set(b.root.GetComponent<BodyTint>(), ("renderers", body.ToArray()));
            var brain = b.root.AddComponent<ShieldEnemy>();
            Etapa3.Set(brain, ("tuning", tuning), ("warningVisual", b.warning), ("sightBlockers", b.sight), ("targetMask", b.targets), ("shieldRenderer", shield));
            Gait(b, 0.8f, 5f, 0.05f, 4f);
            return brain;
        }

        /// <summary>Corredor: pequeno, inclinado para a frente, braços para trás; corre com passos curtos e rápidos.</summary>
        public static RunnerEnemy BuildRunnerTemplate(EnemyBrain chaser)
        {
            var tuning = Etapa3_2.LoadOrCreateTuning("AjustesCorredor", RunnerDefaults);
            var b = NewBase(chaser, "Molde Corredor", tuning, 0.3f, 1.2f);
            var P = PrimitiveType.Capsule;
            var body = new List<Renderer>
            {
                Etapa3_2.Part(P, "Tronco", b.pivot, new Vector3(0f, 0.72f, 0.08f), new Vector3(0.32f, 0.34f, 0.28f), new Vector3(38f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Cabeca", b.pivot, new Vector3(0f, 1.05f, 0.36f), Vector3.one * 0.24f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Braco E", b.pivot, new Vector3(-0.24f, 0.74f, -0.2f), new Vector3(0.1f, 0.3f, 0.1f), new Vector3(-62f, 0f, -12f), b.silhouette),
                Etapa3_2.Part(P, "Braco D", b.pivot, new Vector3(0.24f, 0.74f, -0.2f), new Vector3(0.1f, 0.3f, 0.1f), new Vector3(-62f, 0f, 12f), b.silhouette),
                Etapa3_2.Part(P, "Perna E", b.pivot, new Vector3(-0.12f, 0.3f, 0.02f), new Vector3(0.14f, 0.32f, 0.14f), new Vector3(-12f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(P, "Perna D", b.pivot, new Vector3(0.12f, 0.3f, 0.02f), new Vector3(0.14f, 0.32f, 0.14f), new Vector3(12f, 0f, 0f), b.silhouette),
            };
            AddEye(b, new Vector3(0.04f, 1.07f, 0.5f), 0.06f);
            Etapa3.Set(b.root.GetComponent<BodyTint>(), ("renderers", body.ToArray()));
            var brain = b.root.AddComponent<RunnerEnemy>();
            Etapa3.Set(brain, ("tuning", tuning), ("warningVisual", b.warning), ("sightBlockers", b.sight), ("targetMask", b.targets));
            Gait(b, 2.4f, 6f, 0.1f, 6f);
            return brain;
        }

        /// <summary>Civil armado: magro, de casaco longo, ombros caídos, com um cano na mão (a arma improvisada).</summary>
        public static CivilianEnemy BuildCivilianTemplate(EnemyBrain chaser)
        {
            var tuning = Etapa3_2.LoadOrCreateTuning("AjustesCivil", CivilianDefaults);
            var b = NewBase(chaser, "Molde Civil armado", tuning, 0.4f, 1.4f);
            var pipeMat = Mat("CanoImprovisado", new Color(0.55f, 0.5f, 0.45f));
            var P = PrimitiveType.Capsule;
            var body = new List<Renderer>
            {
                Etapa3_2.Part(P, "Tronco", b.pivot, new Vector3(0f, 1.05f, 0f), new Vector3(0.38f, 0.42f, 0.3f), new Vector3(-4f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(P, "Casaco", b.pivot, new Vector3(0f, 0.62f, 0f), new Vector3(0.5f, 0.34f, 0.4f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Cabeca", b.pivot, new Vector3(0f, 1.66f, 0.02f), Vector3.one * 0.27f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Braco E", b.pivot, new Vector3(-0.3f, 0.98f, 0f), new Vector3(0.12f, 0.32f, 0.12f), new Vector3(0f, 0f, -10f), b.silhouette),
                Etapa3_2.Part(P, "Braco D", b.pivot, new Vector3(0.3f, 1.12f, 0.2f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(50f, 0f, 8f), b.silhouette),
                Etapa3_2.Part(P, "Perna E", b.pivot, new Vector3(-0.12f, 0.28f, 0f), new Vector3(0.17f, 0.3f, 0.17f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Perna D", b.pivot, new Vector3(0.12f, 0.28f, 0f), new Vector3(0.17f, 0.3f, 0.17f), Vector3.zero, b.silhouette),
            };
            var pipe = Etapa3_2.Part(PrimitiveType.Cylinder, "Cano", b.pivot, new Vector3(0.34f, 1.3f, 0.5f), new Vector3(0.07f, 0.42f, 0.07f), new Vector3(75f, 0f, 6f), pipeMat);
            body.Add(pipe); // o cano também tinge ao levar golpe
            AddEye(b, new Vector3(0.04f, 1.68f, 0.17f), 0.06f);
            Etapa3.Set(b.root.GetComponent<BodyTint>(), ("renderers", body.ToArray()));
            var brain = b.root.AddComponent<CivilianEnemy>();
            Etapa3.Set(brain, ("tuning", tuning), ("warningVisual", b.warning), ("sightBlockers", b.sight), ("targetMask", b.targets));
            Gait(b, 1.1f, 3f, 0.05f, 3f);
            return brain;
        }

        // ================================================================== Setores

        /// <summary>Mistura de cada setor (D da seção "Inimigos por setor" de decisoes.md) e a lista de inimigos dele.</summary>
        internal static void Wire(Etapa4_1.EnemyTypes types, SectorCatalog campaign)
        {
            foreach (var sector in campaign.sectors)
            {
                switch (sector.number)
                {
                    case 1:
                        // Poucos Civis, só nas salas do fim (a partir da 7ª de 10): as salas sem Civil ficam idênticas.
                        sector.mix = new WaveMix { active = true, civilianMinRoom = 7, civilianRoomChance = 0.5f, civilianMaxPerWave = 1 };
                        Add(sector, types.civilian);
                        break;
                    case 2:
                        // Escudeiro, Corredor, Civil (frequente), Atirador e Soldador; sem Perseguidor nem Aríete nas ondas
                        // (eles seguem na lista só para os reforços do chefão).
                        sector.mix = new WaveMix
                        {
                            active = true, replaceChasers = true, replaceRams = true,
                            shieldMaxPerWave = 2, shieldChance = 0.6f, swarmMaxPerWave = 1, swarmChance = 0.6f, swarmSizeMin = 4, swarmSizeMax = 5,
                            civilianMinRoom = 1, civilianRoomChance = 0.8f, civilianMaxPerWave = 1,
                        };
                        Add(sector, types.welder, types.shield, types.runner, types.civilian);
                        break;
                    case 3:
                        // Perseguidor, Aríete e muitos Civis (o Atirador das salas fica: os pontos dele existem).
                        sector.mix = new WaveMix { active = true, civilianMinRoom = 1, civilianRoomChance = 1f, civilianMaxPerWave = 4 };
                        Add(sector, types.civilian);
                        break;
                }
                EditorUtility.SetDirty(sector);
            }
            AssetDatabase.SaveAssets();

            static void Add(SectorDefinition sector, params EnemyDefinition[] more)
            {
                foreach (var e in more)
                    if (e != null && !sector.enemies.Contains(e)) sector.enemies = sector.enemies.Concat(new[] { e }).ToArray();
            }
        }

        // ================================================================== Fumaça

        static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = point + Vector3.up * 0.05f;
            body.enabled = true;
        }

        static void Hit(EnemyBrain enemy, int damage, Vector3 direction) =>
            enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, damage, direction, 0f));

        static EnemyBrain SpawnExtra(RoomLoader loader, RoomDirector director, PlayerController player, EnemyRole role, float distance = 9f)
        {
            var template = loader.PickTemplate(role, 0);
            if (template == null) return null;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                var want = player.transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * distance;
                if (!NavMesh.SamplePosition(want, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (Vector3.Distance(hit.position, player.transform.position) < distance * 0.6f) continue;
                var enemy = Object.Instantiate(template, hit.position, Quaternion.identity);
                enemy.gameObject.SetActive(true);
                director.Register(enemy);
                return enemy;
            }
            return null;
        }

        static bool WarnOn(EnemyBrain e) => e != null && e.transform.Find("Aviso") != null && e.transform.Find("Aviso").gameObject.activeSelf;

        /// <summary>
        /// Sem -quit. Pelo atalho <c>-lr-teste inimigos</c> (pasta temporária): a onda 1 traz Escudeiro, bando de 5, Civil e Atirador, longe do
        /// jogador, sem abrir a porta; o bando de 5 nunca tem mais de 2 atacando, ninguém fica preso e não há aviso de NavMesh; o Escudeiro
        /// barra a frente (sem dano), leva dano por trás e pelo lado, avisa e acerta 20, e a guarda abre na recuperação; o Corredor avisa
        /// 0,35 s ou mais, acerta 10 e morre com 1 golpe; o Civil avisa, acerta 12 e morre com 2 golpes.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 170f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-4-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, since = 0f, stepAt = 0f;
            int step = 0;
            bool inGame = false, done = false;
            int navWarnings = 0;
            Application.LogCallback hook = (text, stack, type) => { if (type == LogType.Warning && text.Contains("fora da NavMesh")) navWarnings++; };
            Application.logMessageReceived += hook;

            ShooterEnemy anchor = null;
            var runners = new List<RunnerEnemy>();
            var runnerStart = new Dictionary<RunnerEnemy, Vector3>();
            var runnerMoved = new HashSet<RunnerEnemy>();
            int maxEngaged = 0;
            bool anyRunnerHit = false;
            EnemyBrain unit = null;
            int before = 0, blockedCount = 0, phase = 0;
            float warnStart = -1f, warnLength = -1f;
            bool sawWarn = false, guardOpenHit = false;
            Combatant watchedBlock = null;
            System.Action<HitInfo> onBlocked = _ => blockedCount++;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_4", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado no passo " + step + "/" + phase); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(TestStartMode.NewEnemies, folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || loader == null || now - since < 1f) return;
                if (memory != null && memory.IsShowing) memory.Skip();

                switch (step)
                {
                    case 0: // composição da onda 1 e distância do jogador
                    {
                        var shields = Object.FindObjectsByType<ShieldEnemy>();
                        var civils = Object.FindObjectsByType<CivilianEnemy>();
                        runners = Object.FindObjectsByType<RunnerEnemy>().ToList();
                        var shooters = Object.FindObjectsByType<ShooterEnemy>();
                        Debug.Log("[Etapa4_4] Onda 1: escudeiro " + shields.Length + ", corredores " + runners.Count + ", civil " + civils.Length + ", atirador " + shooters.Length);
                        if (shields.Length != 1 || runners.Count != 5 || civils.Length != 1 || shooters.Length != 1)
                            errors.Add("Composição da onda 1 errada");
                        foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                            if (e.gameObject.activeInHierarchy && Vector3.Distance(e.transform.position, player.transform.position) < 3f)
                                errors.Add(e.name + " nasceu a " + Vector3.Distance(e.transform.position, player.transform.position).ToString("0.0") + " m do jogador");
                        if (director.Status == RoomDirector.Outcome.Cleared) errors.Add("A sala abriu a porta antes da hora");
                        if (RunState.Index != 3) errors.Add("Sala " + RunState.Index + " em vez da 3");
                        anchor = shooters.FirstOrDefault();
                        if (anchor == null) { Finish(errors); return; }
                        anchor.enabled = false; // fica vivo só para a sala não limpar
                        Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining();
                        foreach (var s in shields) Hit(s, 100000, s.transform.forward);
                        foreach (var c in civils) Hit(c, 100000, Vector3.forward);
                        player.Combatant.Health.Reset(100000);
                        foreach (var r in runners) runnerStart[r] = r.transform.position;
                        step = 1; stepAt = now;
                        return;
                    }
                    case 1: // bando de 5: no máximo 2 atacam, todos se mexem, ninguém fica preso
                    {
                        int engaged = 0;
                        foreach (var r in runners)
                        {
                            if (r == null || r.Combatant.IsDead) continue;
                            if (r.IsEngaged) engaged++;
                            if (Vector3.Distance(r.transform.position, runnerStart[r]) > 1f) runnerMoved.Add(r);
                        }
                        maxEngaged = Mathf.Max(maxEngaged, engaged);
                        if (player.Combatant.Health.Current < 100000) anyRunnerHit = true;
                        if (now - stepAt < 7f) return;
                        Debug.Log("[Etapa4_4] Bando: no máximo " + maxEngaged + " atacando; " + runnerMoved.Count + " de 5 se moveram; feriu " + anyRunnerHit);
                        if (maxEngaged > 2) errors.Add("Mais de 2 do bando atacando: " + maxEngaged);
                        if (maxEngaged < 1) errors.Add("Ninguém do bando atacou em 7 s");
                        if (runnerMoved.Count < 5) errors.Add("Corredor preso: só " + runnerMoved.Count + " de 5 saíram do lugar");
                        foreach (var r in runners) if (r != null && !r.Combatant.IsDead) Hit(r, 100000, r.transform.forward);
                        step = 2; stepAt = now; phase = 0;
                        return;
                    }
                    case 2: // Escudeiro
                        switch (phase)
                        {
                            case 0:
                                unit = SpawnExtra(loader, director, player, EnemyRole.Shield);
                                if (unit == null) { errors.Add("Sem lugar para o Escudeiro"); Finish(errors); return; }
                                if (unit.Combatant.Health.Max != 120) errors.Add("Vida do Escudeiro " + unit.Combatant.Health.Max);
                                unit.enabled = false; // parado para o teste da guarda
                                watchedBlock = unit.Combatant;
                                watchedBlock.Blocked += onBlocked;
                                phase = 1; stepAt = now;
                                return;
                            case 1:
                                if (now - stepAt < 0.3f) return;
                                before = unit.Combatant.Health.Current;
                                Hit(unit, 25, -unit.transform.forward); // de frente
                                if (blockedCount != 1 || unit.Combatant.Health.Current != before) errors.Add("O escudo não barrou o golpe de frente (bloqueios " + blockedCount + ", vida " + unit.Combatant.Health.Current + ")");
                                Hit(unit, 25, unit.transform.right * -1f); // lado: 90 graus
                                if (unit.Combatant.Health.Current != before - 25) errors.Add("O golpe pelo lado não feriu");
                                before = unit.Combatant.Health.Current;
                                Hit(unit, 25, unit.transform.forward); // por trás
                                if (unit.Combatant.Health.Current != before - 25) errors.Add("O golpe por trás não feriu");
                                Debug.Log("[Etapa4_4] Escudeiro: frente barrada, lado e costas feriram (vida " + unit.Combatant.Health.Current + "/120)");
                                watchedBlock.Blocked -= onBlocked;
                                player.Combatant.Health.Reset(100);
                                unit.enabled = true;
                                sawWarn = false; guardOpenHit = false;
                                phase = 2; stepAt = now;
                                return;
                            case 2: // espera aviso, acerto de 20 e a guarda aberta na recuperação
                            {
                                var shield = (ShieldEnemy)unit;
                                if (WarnOn(unit)) sawWarn = true;
                                int lost = 100 - player.Combatant.Health.Current;
                                if (lost > 0 && !guardOpenHit)
                                {
                                    if (lost != 20) errors.Add("O Escudeiro tirou " + lost + " em vez de 20");
                                    if (shield.GuardOpen)
                                    {
                                        int hp = unit.Combatant.Health.Current;
                                        Hit(unit, 5, -unit.transform.forward);
                                        guardOpenHit = true;
                                        if (unit.Combatant.Health.Current != hp - 5) errors.Add("A guarda aberta barrou o golpe");
                                        phase = 3;
                                    }
                                    else if (now - stepAt > 12f) { errors.Add("A guarda não abriu na recuperação"); phase = 3; }
                                    return;
                                }
                                if (now - stepAt > 20f) { errors.Add("O Escudeiro não acertou em 20 s"); phase = 3; }
                                return;
                            }
                            default:
                                if (!sawWarn) errors.Add("O Escudeiro não mostrou o aviso");
                                Hit(unit, 100000, unit.transform.forward);
                                if (!unit.Combatant.IsDead) errors.Add("O Escudeiro não morreu");
                                step = 3; phase = 0; stepAt = now;
                                return;
                        }
                        return;
                    case 3: // Corredor sozinho: aviso >= 0,35 s, dano 10, um golpe mata
                    case 4: // Civil armado: aviso, dano 12, dois golpes matam
                    {
                        bool runner = step == 3;
                        int damage = runner ? 10 : 12;
                        string label = runner ? "Corredor" : "Civil armado";
                        switch (phase)
                        {
                            case 0:
                                unit = SpawnExtra(loader, director, player, runner ? EnemyRole.Swarm : EnemyRole.Civilian);
                                if (unit == null) { errors.Add("Sem lugar para o " + label); Finish(errors); return; }
                                player.Combatant.Health.Reset(100);
                                sawWarn = false; warnStart = warnLength = -1f; before = 100;
                                phase = 1; stepAt = now;
                                return;
                            case 1:
                            {
                                bool on = WarnOn(unit);
                                if (on && warnStart < 0f) { warnStart = now; sawWarn = true; }
                                if (!on && warnStart >= 0f && warnLength < 0f) warnLength = now - warnStart;
                                int lost = 100 - player.Combatant.Health.Current;
                                if (lost > 0)
                                {
                                    if (lost != damage) errors.Add(label + " tirou " + lost + " em vez de " + damage);
                                    if (!sawWarn) errors.Add(label + " acertou sem mostrar o aviso");
                                    if (runner && warnLength >= 0f && warnLength < 0.33f) errors.Add("Aviso do Corredor curto demais: " + warnLength.ToString("0.00") + " s");
                                    Debug.Log("[Etapa4_4] " + label + ": aviso " + warnLength.ToString("0.00") + " s, tirou " + lost);
                                    phase = 2;
                                    return;
                                }
                                if (now - stepAt > 20f) { errors.Add(label + " não acertou em 20 s"); phase = 2; }
                                return;
                            }
                            default:
                                Hit(unit, 25, unit.transform.forward);
                                if (runner && !unit.Combatant.IsDead) errors.Add("O Corredor sobreviveu a 1 golpe");
                                if (!runner)
                                {
                                    if (unit.Combatant.IsDead) errors.Add("O Civil morreu com 1 golpe (vida " + unit.Combatant.Health.Max + ")");
                                    Hit(unit, 25, unit.transform.forward);
                                }
                                if (!unit.Combatant.IsDead) errors.Add(label + " não morreu");
                                step++; phase = 0; stepAt = now;
                                return;
                        }
                    }
                    case 5: // a sala só limpa com todos mortos
                        anchor.enabled = true; // desligado, o cérebro não ouve a própria morte
                        Hit(anchor, 100000, Vector3.forward);
                        step = 6; stepAt = now;
                        return;
                    case 6:
                        if (now - stepAt < 1.5f) return;
                        if (director.Status != RoomDirector.Outcome.Cleared) errors.Add("A sala não ficou limpa: " + director.Status);
                        Finish(errors);
                        return;
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Application.logMessageReceived -= hook;
                if (navWarnings > 0) errors.Add("Avisos de NavMesh: " + navWarnings);
                Debug.Log("[Etapa4_4] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_4] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-4";

        static Vector3 Spot(Vector3 entry, float x, float z = 2.5f)
        {
            var want = entry + new Vector3(x, 0f, z);
            return NavMesh.SamplePosition(want, out var hit, 2f, NavMesh.AllAreas) ? hit.position : want;
        }

        /// <summary>
        /// Capturas (atalho <c>-lr-teste inimigos</c>, pasta temporária): cada inimigo novo parado de perto, o bloqueio do escudo (clarão),
        /// o bando em volta do jogador, o aviso de cada um e os três juntos com os antigos.
        /// </summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, since = 0f, shotAt = -1f;
            int shot = 0;
            bool inGame = false, done = false, prepared = false;
            Vector3 entry = Vector3.zero;
            var line = new List<EnemyBrain>();
            ShieldEnemy shield = null;
            var all = new List<EnemyBrain>();

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_4", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 150f) { errors.Add("Tempo esgotado na captura " + shot); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(TestStartMode.NewEnemies, folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || loader == null || now - since < 1.5f) return;
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                if (!prepared)
                {
                    Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining();
                    foreach (var e in Object.FindObjectsByType<EnemyBrain>()) if (e.gameObject.activeInHierarchy) { all.Add(e); }
                    player.Combatant.Health.Reset(100000);
                    entry = player.transform.position;
                    // as capturas do bando e do aviso usam a onda 1 viva; as de silhueta, cópias paradas diante da câmera
                    prepared = true;
                    return;
                }
                switch (shot)
                {
                    case 0: // o bando em volta do jogador (onda 1 solta)
                        if (shotAt < 0f) shotAt = now;
                        if (now - shotAt > 3.2f) { Capture("01_bando_e_onda.png"); shot++; shotAt = -1f; }
                        return;
                    case 1: // os três juntos, parados em fila (mais o Atirador)
                        if (shotAt < 0f)
                        {
                            foreach (var e in all) if (e != null) { e.enabled = false; var a = e.GetComponent<NavMeshAgent>(); if (a.enabled) a.ResetPath(); Object.Destroy(e.gameObject); }
                            line.Clear();
                            var roles = new[] { EnemyRole.Light, EnemyRole.Shield, EnemyRole.Civilian, EnemyRole.Swarm, EnemyRole.Ranged };
                            var xs = new[] { -4.8f, -2.4f, 0f, 2.1f, 4.4f };
                            for (int i = 0; i < roles.Length; i++)
                            {
                                var template = loader.PickTemplate(roles[i], 0);
                                var e = Object.Instantiate(template, Spot(entry, xs[i]), Quaternion.Euler(0f, 180f, 0f));
                                e.gameObject.SetActive(true);
                                director.Register(e);
                                line.Add(e);
                                if (roles[i] == EnemyRole.Shield) shield = (ShieldEnemy)e;
                            }
                            Teleport(player, entry);
                            shotAt = now;
                            return;
                        }
                        foreach (var e in line) if (e != null) e.enabled = false;
                        if (now - shotAt > 1.2f) { Capture("02_novos_e_antigos.png"); shot++; shotAt = now; }
                        return;
                    case 2: // o escudo barra: clarão no instante do bloqueio
                        if (now - shotAt < 0.3f) return;
                        Teleport(player, shield.transform.position + shield.transform.forward * 3.4f);
                        shield.Combatant.ReceiveHit(new HitInfo(Team.Player, 25, -shield.transform.forward, 0f));
                        shotAt = now; shot++;
                        return;
                    case 3:
                        if (now - shotAt > 0.05f) { Capture("03_bloqueio.png"); shot++; shotAt = now; }
                        return;
                    case 4: // perto: o Escudeiro de frente e o Corredor/Civil de lado
                        if (now - shotAt < 0.4f) return;
                        Teleport(player, entry + new Vector3(0f, 0f, 6.2f));
                        shotAt = now; shot++;
                        return;
                    case 5:
                        if (now - shotAt > 0.8f) { Capture("04_de_perto.png"); shot++; shotAt = now; }
                        return;
                    default:
                        if (now - shotAt > 1.5f) Finish(errors);
                        return;
                }
            }, null);

            void Capture(string name)
            {
                var window = EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.position = new Rect(0, 0, 1920, 1110);
                window.Repaint();
                ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, name));
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Capturas4_4] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_4] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
