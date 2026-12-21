using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Etapa 1: monta a sala de combate em cinza (jogador, perseguidor, atirador, pool, sala e interface)
    /// e confere em batch que ela roda sem erros. Os ajustes (ScriptableObjects) só são criados se não existirem,
    /// para nunca apagar o que o dono já calibrou.
    /// </summary>
    public static class Etapa1
    {
        public const string ScenePath = "Assets/Scenes/Combate.unity";
        const string DataDir = "Assets/_Project/Dados";
        const string MaterialDir = "Assets/_Project/Materiais";
        const string PrefabDir = "Assets/_Project/Prefabs";
        const string NavMeshPath = "Assets/Scenes/Combate_NavMesh.asset";

        const int PlayerLayer = 8, EnemyLayer = 9, ProjectileLayer = 10;
        const float RoomSize = 18f, WallHeight = 1f, WallThickness = 0.5f;
        const float BodyRadius = 0.45f, PlayerRadius = 0.4f, BodyHeight = 2f;

        static readonly Vector3 PlayerStart = new Vector3(0f, 0f, -5f);
        static readonly Vector3 ChaserStart = new Vector3(-4f, 0f, 5f);
        static readonly Vector3 ShooterStart = new Vector3(5f, 0f, 5f);

        sealed class Materials
        {
            public Material floor, wall, player, chaser, shooter, detail, warning, swing, projectile;
        }

        [MenuItem("LastResort/Criar cena de combate")]
        public static void CreateScene()
        {
            // A cena nova vem antes dos assets: abrir cena em modo Single descarrega da memória
            // assets recém-criados, e as referências guardadas viram nulas.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureLayers();
            var mats = CreateMaterials();
            var playerTuning = LoadOrCreate<PlayerTuning>("AjustesJogador", null);
            var chaserTuning = LoadOrCreate<EnemyTuning>("AjustesPerseguidor", ChaserDefaults);
            var shooterTuning = LoadOrCreate<EnemyTuning>("AjustesAtirador", ShooterDefaults);
            var feedbackTuning = LoadOrCreate<FeedbackTuning>("AjustesImpacto", null);
            var roomTuning = LoadOrCreate<RoomTuning>("AjustesSala", null);
            var projectilePrefab = CreateProjectilePrefab(mats.projectile);

            var cam = Etapa0.CreateIsometricCamera();
            var shake = cam.gameObject.AddComponent<CameraShake>();
            Etapa0.CreateSun().shadows = LightShadows.Soft;

            BuildRoom(mats);
            BakeNavMesh();

            var player = BuildPlayer(mats, playerTuning, cam);
            var chaser = BuildChaser(mats, chaserTuning);
            var pool = new GameObject("Projeteis").AddComponent<ProjectilePool>();
            Set(pool, ("prefab", projectilePrefab));
            var shooter = BuildShooter(mats, shooterTuning, pool);

            var roomGo = new GameObject("Sala");
            var director = roomGo.AddComponent<RoomDirector>();
            Set(director, ("tuning", roomTuning), ("player", player),
                ("enemies", new Object[] { chaser, shooter }));
            Set(roomGo.AddComponent<CombatHud>(), ("player", player), ("director", director));
            Set(roomGo.AddComponent<CombatFeedback>(), ("tuning", feedbackTuning), ("cameraShake", shake));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(Etapa0.ScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa1] Cena criada: " + ScenePath);
        }

        // Etapa 3.7f: inimigos do setor 1 mais perigosos (números aprovados pelo dono em 2026-12-19).
        internal static void ChaserDefaults(EnemyTuning t)
        {
            t.moveSpeed = 6.5f; // a do jogador é 6: correr em linha reta não salva mais
            t.melee.damage = 25;
        }

        internal static void ShooterDefaults(EnemyTuning t)
        {
            t.maxHealth = 50;
            t.moveSpeed = 5f;
            t.attackRange = 9f;
            t.attackCooldown = 0.5f;
            t.firstAttackDelay = 1.5f;
            t.trackFraction = 0.7f;
            t.shotTiming = new AttackTiming(0.6f, 0.05f, 0.4f);
            t.projectile.speed = 22f;
        }

        // ---------- Projeto ----------

        static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(PlayerLayer).stringValue = "Jogador";
            layers.GetArrayElementAtIndex(EnemyLayer).stringValue = "Inimigo";
            layers.GetArrayElementAtIndex(ProjectileLayer).stringValue = "Projetil";
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        static Materials CreateMaterials()
        {
            EnsureFolder(MaterialDir);
            const string lit = "Universal Render Pipeline/Lit", unlit = "Universal Render Pipeline/Unlit";
            return new Materials
            {
                floor = Mat("Chao", lit, new Color(0.32f, 0.32f, 0.32f)),
                wall = Mat("Parede", lit, new Color(0.5f, 0.5f, 0.5f)),
                player = Mat("Jogador", lit, new Color(0.85f, 0.85f, 0.85f)),
                chaser = Mat("Perseguidor", lit, new Color(0.45f, 0.45f, 0.45f)),
                shooter = Mat("Atirador", lit, new Color(0.6f, 0.6f, 0.6f)),
                detail = Mat("Detalhe", lit, new Color(0.15f, 0.15f, 0.15f)),
                warning = Mat("Aviso", unlit, new Color(1f, 0.2f, 0.1f)),
                swing = Mat("Golpe", unlit, new Color(1f, 1f, 0.85f)),
                projectile = Mat("Projetil", unlit, new Color(1f, 0.55f, 0.1f)),
            };
        }

        static Material Mat(string name, string shaderName, Color color)
        {
            string path = MaterialDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shaderName));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static T LoadOrCreate<T>(string name, System.Action<T> init) where T : ScriptableObject
        {
            EnsureFolder(DataDir);
            string path = DataDir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Projectile CreateProjectilePrefab(Material material)
        {
            EnsureFolder(PrefabDir);
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projetil";
            go.layer = ProjectileLayer;
            go.GetComponent<SphereCollider>().isTrigger = true;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<Projectile>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Projetil.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Projectile>();
        }

        // ---------- Sala ----------

        static void BuildRoom(Materials mats)
        {
            var root = new GameObject("Arena").transform;
            Block("Chao", root, new Vector3(0f, -0.5f, 0f), new Vector3(RoomSize, 1f, RoomSize), mats.floor);

            float half = RoomSize * 0.5f + WallThickness * 0.5f;
            float length = RoomSize + WallThickness * 2f;
            float y = WallHeight * 0.5f;
            Block("Parede N", root, new Vector3(0f, y, half), new Vector3(length, WallHeight, WallThickness), mats.wall);
            Block("Parede S", root, new Vector3(0f, y, -half), new Vector3(length, WallHeight, WallThickness), mats.wall);
            Block("Parede L", root, new Vector3(half, y, 0f), new Vector3(WallThickness, WallHeight, RoomSize), mats.wall);
            Block("Parede O", root, new Vector3(-half, y, 0f), new Vector3(WallThickness, WallHeight, RoomSize), mats.wall);

            // Dois pilares: cobertura contra o atirador e obstáculo para contornar o perseguidor.
            var pillar = new Vector3(1.2f, 1.6f, 1.2f);
            Block("Pilar A", root, new Vector3(-3.5f, pillar.y * 0.5f, 1.5f), pillar, mats.wall);
            Block("Pilar B", root, new Vector3(3.5f, pillar.y * 0.5f, -1.5f), pillar, mats.wall);
        }

        static void BakeNavMesh()
        {
            var surface = new GameObject("Navegacao").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << PlayerLayer) | (1 << EnemyLayer) | (1 << ProjectileLayer));
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        }

        // ---------- Personagens ----------

        static PlayerController BuildPlayer(Materials mats, PlayerTuning tuning, Camera cam)
        {
            var root = Character("Jogador", PlayerStart, Quaternion.identity, PlayerLayer, mats.player, mats.detail,
                out var renderers);
            var body = root.AddComponent<CharacterController>();
            body.center = Vector3.up * (BodyHeight * 0.5f);
            body.height = BodyHeight;
            body.radius = PlayerRadius;
            body.skinWidth = 0.04f;
            body.stepOffset = 0f; // o chão é plano; com degrau, a base redonda do corpo subia em blocos de até 0,7 m

            var attack = tuning.attack;
            var swing = Visual(PrimitiveType.Cylinder, "Golpe", root.transform,
                new Vector3(0f, 0.04f, attack.reach), new Vector3(attack.radius * 2f, 0.01f, attack.radius * 2f), mats.swing);

            var tint = AddTint(root, renderers);
            Set(root.AddComponent<Combatant>(), ("team", (int)Team.Player), ("hurtbox", body), ("tint", tint));
            var input = root.AddComponent<PlayerInputReader>();
            var controller = root.AddComponent<PlayerController>();
            Set(controller, ("tuning", tuning), ("input", input), ("viewCamera", cam), ("swingVisual", swing),
                ("enemyMask", 1 << EnemyLayer));
            return controller;
        }

        static ChaserEnemy BuildChaser(Materials mats, EnemyTuning tuning)
        {
            var root = Enemy("Perseguidor", ChaserStart, mats.chaser, mats.detail, tuning, out var renderers, out var hurtbox);
            var melee = tuning.melee;
            var warning = Visual(PrimitiveType.Cylinder, "Aviso", root.transform,
                new Vector3(0f, 0.03f, melee.reach), new Vector3(melee.radius * 2f, 0.01f, melee.radius * 2f), mats.warning);

            var brain = FinishEnemy<ChaserEnemy>(root, renderers, hurtbox, tuning, warning);
            Set(brain, ("targetMask", 1 << PlayerLayer));
            return brain;
        }

        static ShooterEnemy BuildShooter(Materials mats, EnemyTuning tuning, ProjectilePool pool)
        {
            var root = Enemy("Atirador", ShooterStart, mats.shooter, mats.detail, tuning, out var renderers, out var hurtbox);
            var gun = Visual(PrimitiveType.Cube, "Arma", root.transform,
                new Vector3(0.25f, 1.2f, 0.45f), new Vector3(0.15f, 0.15f, 0.6f), mats.detail);
            renderers.Add(gun.GetComponent<Renderer>());
            var muzzle = new GameObject("Boca").transform;
            muzzle.SetParent(root.transform, false);
            muzzle.localPosition = new Vector3(0.25f, 1.2f, 0.9f);

            // Linha de mira fina até o alcance máximo: mostra para onde o tiro vai sair.
            float range = tuning.attackRange;
            var warning = Visual(PrimitiveType.Cube, "Aviso", root.transform,
                new Vector3(0.25f, 1.2f, 0.9f + range * 0.5f), new Vector3(0.06f, 0.06f, range), mats.warning);

            var brain = FinishEnemy<ShooterEnemy>(root, renderers, hurtbox, tuning, warning);
            Set(brain, ("projectiles", pool), ("muzzle", muzzle));
            return brain;
        }

        static GameObject Enemy(string name, Vector3 position, Material body, Material detail, EnemyTuning tuning,
            out List<Renderer> renderers, out CapsuleCollider hurtbox)
        {
            var facePlayer = Quaternion.LookRotation(PlayerStart - position);
            var root = Character(name, position, facePlayer, EnemyLayer, body, detail, out renderers);
            hurtbox = root.AddComponent<CapsuleCollider>();
            hurtbox.center = Vector3.up * (BodyHeight * 0.5f);
            hurtbox.height = BodyHeight;
            hurtbox.radius = BodyRadius;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = BodyRadius;
            agent.height = BodyHeight;
            agent.baseOffset = 0f;
            agent.speed = tuning.moveSpeed;
            agent.acceleration = tuning.acceleration;
            agent.stoppingDistance = 0.1f;
            return root;
        }

        static T FinishEnemy<T>(GameObject root, List<Renderer> renderers, Collider hurtbox, EnemyTuning tuning,
            GameObject warning) where T : EnemyBrain
        {
            var tint = AddTint(root, renderers);
            Set(root.AddComponent<Combatant>(), ("team", (int)Team.Enemy), ("hurtbox", hurtbox), ("tint", tint));
            var brain = root.AddComponent<T>();
            Set(brain, ("tuning", tuning), ("warningVisual", warning), ("sightBlockers", 1));
            return brain;
        }

        /// <summary>Corpo padrão de todos: cápsula cinza com um "nariz" que mostra a frente.</summary>
        static GameObject Character(string name, Vector3 position, Quaternion rotation, int layer, Material body,
            Material detail, out List<Renderer> renderers)
        {
            var root = new GameObject(name);
            root.layer = layer;
            root.transform.SetPositionAndRotation(position, rotation);
            var capsule = Visual(PrimitiveType.Capsule, "Corpo", root.transform, Vector3.up * (BodyHeight * 0.5f),
                Vector3.one, body);
            var nose = Visual(PrimitiveType.Cube, "Frente", root.transform, new Vector3(0f, 1.5f, 0.45f),
                new Vector3(0.2f, 0.2f, 0.3f), detail);
            renderers = new List<Renderer> { capsule.GetComponent<Renderer>(), nose.GetComponent<Renderer>() };
            return root;
        }

        static BodyTint AddTint(GameObject root, List<Renderer> renderers)
        {
            var tint = root.AddComponent<BodyTint>();
            var color = renderers[0].sharedMaterial.GetColor("_BaseColor");
            Set(tint, ("renderers", renderers.ToArray()), ("baseColor", color));
            return tint;
        }

        // ---------- Utilidades ----------

        static void Block(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.isStatic = true;
        }

        /// <summary>Peça só visual (sem colisor), filha de um personagem.</summary>
        static GameObject Visual(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = parent.gameObject.layer;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static void Set(Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var prop = so.FindProperty(name);
                if (prop == null)
                {
                    Debug.LogError("[Etapa1] Campo não encontrado: " + target.GetType().Name + "." + name);
                    continue;
                }
                switch (value)
                {
                    case Object obj: prop.objectReferenceValue = obj; break;
                    case int i: prop.intValue = i; break;
                    case float f: prop.floatValue = f; break;
                    case Color c: prop.colorValue = c; break;
                    case Object[] array:
                        prop.arraySize = array.Length;
                        for (int k = 0; k < array.Length; k++)
                            prop.GetArrayElementAtIndex(k).objectReferenceValue = array[k];
                        break;
                    default:
                        Debug.LogError("[Etapa1] Tipo não suportado em " + name);
                        break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        // ---------- Verificação em batch ----------

        /// <summary>
        /// Roda em batch (sem -quit): entra em Play na sala de combate com o jogador parado por alguns segundos
        /// de jogo e confere que os inimigos andam e acertam o jogador, sem nenhum erro no console
        /// (cobre perseguição, golpe, tiro, impacto e, se o jogador morrer, o reinício da sala).
        /// </summary>
        public static void SmokeTest()
        {
            const int frames = 120;
            const float playSeconds = 10f;
            Vector3 chaserStart = default;
            ChaserEnemy chaser = null;
            float chaserMaxMoved = 0f;
            int playerHits = 0;
            bool listening = false;
            SmokeRunner.Run(ScenePath, "Etapa1", frames, (frame, errors) =>
            {
                if (!listening)
                {
                    listening = true;
                    Combatant.AnyHit += (target, result) => { if (target.Team == Team.Player) playerHits++; };
                }
                // Reencontra o perseguidor quando a sala é reimpressa (a referência antiga é destruída).
                if (chaser == null || !chaser.isActiveAndEnabled)
                {
                    chaser = Object.FindAnyObjectByType<ChaserEnemy>();
                    if (chaser != null) chaserStart = chaser.transform.position;
                    return;
                }
                chaserMaxMoved = Mathf.Max(chaserMaxMoved, Vector3.Distance(chaserStart, chaser.transform.position));
            }, errors =>
            {
                if (Object.FindAnyObjectByType<PlayerController>() == null) errors.Add("Sem jogador");
                var enemies = Object.FindObjectsByType<EnemyBrain>();
                if (enemies.Length != 2) errors.Add("Esperava 2 inimigos, achei " + enemies.Length);
                foreach (var enemy in enemies)
                    if (!enemy.GetComponent<NavMeshAgent>().isOnNavMesh) errors.Add(enemy.name + " fora da NavMesh");
                Debug.Log("[Etapa1] Perseguidor andou até " + chaserMaxMoved.ToString("0.00") + " m; golpes no jogador: "
                    + playerHits + "; mortes: " + RunStats.Deaths + " em " + Time.unscaledTime.ToString("0.0") + " s de jogo");
                if (chaserMaxMoved < 0.5f) errors.Add("Perseguidor não se moveu");
                if (playerHits == 0) errors.Add("Nenhum inimigo acertou o jogador");
            }, playSeconds);
        }
    }
}
