using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.3: o chefão do setor 1 (chefe de segurança no traje pesado), seus números (Dados/AjustesChefe*) e a
    /// fumaça que atravessa o setor, derruba o chefe pelas três fases e confere o fim do setor e o recomeço.
    /// A cena Setor1 continua sendo montada por <see cref="Etapa3.CreateScene"/>, que chama daqui.
    /// </summary>
    public static class Etapa3_3
    {
        const string DataDir = "Assets/_Project/Dados";

        // Nomes dos avisos (a fumaça os procura pelo nome).
        const string PunchWarning = "Aviso Soco", ChargeWarning = "Aviso Investida", StompWarning = "Aviso Pisao",
            BurstWarning = "Aviso Rajada", PhaseWarning = "Aviso Fase";

        // ================================================================== Números

        static void BaseDefaults(EnemyTuning t)
        {
            t.maxHealth = 520;
            t.staggerTime = 0.08f;
            t.knockbackTaken = 0.1f;
            t.armoredWhileAttacking = true;
            t.moveSpeed = 2.6f;
            t.acceleration = 16f;
            t.turnSpeed = 260f;
            t.attackRange = 2.4f;
            t.attackCooldown = 1.1f;
            t.trackFraction = 0.7f;
            t.firstAttackDelay = 1.4f;
        }

        static void BossDefaults(BossTuning b)
        {
            b.punch = new MeleeAttackData
            {
                timing = new AttackTiming(0.6f, 0.15f, 0.7f),
                damage = 22,
                reach = 1.4f,
                radius = 1.0f,
                arcDegrees = 120f,
                knockback = 9f,
                lungeDistance = 0.8f,
            };
            b.charge = new MeleeAttackData
            {
                timing = new AttackTiming(0.9f, 0.5f, 1.1f),
                damage = 30,
                reach = 1.0f,
                radius = 0.9f,
                arcDegrees = 120f,
                knockback = 14f,
                lungeDistance = 7f,
            };
            b.stomp = new MeleeAttackData
            {
                timing = new AttackTiming(0.85f, 0.12f, 0.9f),
                damage = 26,
                reach = 0f,
                radius = 3.0f,
                arcDegrees = 360f,
                knockback = 12f,
                lungeDistance = 0f,
            };
            b.burst = new ProjectileData { speed = 10f, lifetime = 1.6f, radius = 0.22f, damage = 14, knockback = 4f };
        }

        static T LoadOrCreate<T>(string name, System.Action<T> init) where T : ScriptableObject
        {
            string path = DataDir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ================================================================== Molde

        /// <summary>
        /// Molde inativo do chefão a partir do molde do perseguidor (mesmo esqueleto: colisor, agente, combate,
        /// tingimento), com o traje pesado, os lançadores dos antebraços e um aviso no chão por golpe.
        /// </summary>
        public static BossEnemy BuildBossTemplate(EnemyBrain chaserTemplate, EnemyBrain shooterTemplate)
        {
            var baseTuning = LoadOrCreate<EnemyTuning>("AjustesChefeBase", BaseDefaults);
            var bossTuning = LoadOrCreate<BossTuning>("AjustesChefe", BossDefaults);
            var source = chaserTemplate.transform;
            var silhouette = source.Find("Corpo").GetComponent<Renderer>().sharedMaterial;
            var eyeMat = source.Find("Olho").GetComponent<Renderer>().sharedMaterial;
            var warningMat = source.Find("Aviso").GetComponent<Renderer>().sharedMaterial;
            var chaserSo = new SerializedObject(chaserTemplate);
            int sight = chaserSo.FindProperty("sightBlockers").intValue;
            int targets = chaserSo.FindProperty("targetMask").intValue;
            var pool = new SerializedObject(shooterTemplate).FindProperty("projectiles").objectReferenceValue;

            var root = Object.Instantiate(chaserTemplate.gameObject, source.parent);
            root.name = "Molde Chefe";
            root.SetActive(false);
            Object.DestroyImmediate(root.GetComponent<SilhouetteEye>());
            Object.DestroyImmediate(root.GetComponent<ChaserEnemy>());
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var t = root.transform;

            const float Radius = 0.75f, Height = 2.5f;
            var hurtbox = root.GetComponent<CapsuleCollider>();
            hurtbox.radius = Radius;
            hurtbox.height = Height;
            hurtbox.center = Vector3.up * (Height * 0.5f);
            var agent = root.GetComponent<NavMeshAgent>();
            agent.radius = Radius;
            agent.height = Height;
            agent.speed = baseTuning.moveSpeed;
            agent.acceleration = baseTuning.acceleration;

            // Traje pesado: pernas grossas, tronco de caixa com placa no peito, ombreiras largas, antebraços com
            // lançadores e capacete com visor (o visor é o "olho" que acende). Tudo num pivô que balança ao andar.
            var pivot = new GameObject("Visual").transform;
            pivot.SetParent(t, false);
            pivot.gameObject.layer = root.layer;
            var renderers = new List<Renderer>
            {
                Part(PrimitiveType.Cube, "Quadril", pivot, new Vector3(0f, 0.95f, 0f), new Vector3(0.95f, 0.35f, 0.6f), Vector3.zero, silhouette),
                Part(PrimitiveType.Cube, "Tronco", pivot, new Vector3(0f, 1.5f, 0f), new Vector3(1.2f, 0.85f, 0.75f), Vector3.zero, silhouette),
                Part(PrimitiveType.Cube, "Peitoral", pivot, new Vector3(0f, 1.55f, 0.38f), new Vector3(0.9f, 0.55f, 0.12f), new Vector3(-6f, 0f, 0f), silhouette),
                Part(PrimitiveType.Cube, "Mochila", pivot, new Vector3(0f, 1.6f, -0.45f), new Vector3(0.8f, 0.6f, 0.25f), Vector3.zero, silhouette),
                Part(PrimitiveType.Sphere, "Capacete", pivot, new Vector3(0f, 2.18f, 0.05f), new Vector3(0.55f, 0.55f, 0.55f), Vector3.zero, silhouette),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                string s = side < 0 ? " E" : " D";
                renderers.Add(Part(PrimitiveType.Capsule, "Perna" + s, pivot, new Vector3(0.3f * side, 0.45f, 0f),
                    new Vector3(0.4f, 0.45f, 0.4f), Vector3.zero, silhouette));
                renderers.Add(Part(PrimitiveType.Sphere, "Ombreira" + s, pivot, new Vector3(0.78f * side, 1.92f, 0f),
                    new Vector3(0.62f, 0.45f, 0.62f), new Vector3(0f, 0f, -12f * side), silhouette));
                renderers.Add(Part(PrimitiveType.Capsule, "Braco" + s, pivot, new Vector3(0.82f * side, 1.4f, 0.1f),
                    new Vector3(0.34f, 0.45f, 0.34f), new Vector3(-10f, 0f, 8f * side), silhouette));
                renderers.Add(Part(PrimitiveType.Cube, "Lancador" + s, pivot, new Vector3(0.85f * side, 1.05f, 0.3f),
                    new Vector3(0.34f, 0.34f, 0.6f), Vector3.zero, silhouette));
            }

            var eye = Part(PrimitiveType.Cube, "Visor", pivot, new Vector3(0f, 2.2f, 0.3f), new Vector3(0.42f, 0.1f, 0.06f), Vector3.zero, eyeMat);
            eye.shadowCastingMode = ShadowCastingMode.Off;
            Set(root.AddComponent<SilhouetteEye>(), ("owner", root.GetComponent<Combatant>()), ("eye", eye));

            // Bocas das rajadas: na frente dos lançadores, na altura dos projéteis do atirador.
            var muzzles = new Object[2];
            for (int side = -1, i = 0; side <= 1; side += 2, i++)
            {
                var muzzle = new GameObject(side < 0 ? "Boca E" : "Boca D").transform;
                muzzle.SetParent(t, false);
                muzzle.localPosition = new Vector3(0.85f * side, 1.2f, 0.75f);
                muzzles[i] = muzzle;
            }

            // Avisos no chão (fora do pivô, colados no chão), um por golpe.
            var b = bossTuning;
            var punch = Warning(PrimitiveType.Cylinder, PunchWarning, t, new Vector3(0f, 0.03f, b.punch.reach),
                new Vector3(b.punch.radius * 2f, 0.005f, b.punch.radius * 2f), warningMat);
            float length = b.charge.lungeDistance + b.charge.reach + b.charge.radius;
            var charge = Warning(PrimitiveType.Cube, ChargeWarning, t, new Vector3(0f, 0.03f, length * 0.5f),
                new Vector3(b.charge.radius * 2f, 0.01f, length), warningMat);
            var stomp = Warning(PrimitiveType.Cylinder, StompWarning, t, new Vector3(0f, 0.03f, 0f),
                new Vector3(b.stomp.radius * 2f, 0.005f, b.stomp.radius * 2f), warningMat);

            // Rajada: os lançadores acendem e uma faixa em leque mostra para onde vão os tiros.
            var burst = new GameObject(BurstWarning).transform;
            burst.SetParent(t, false);
            for (int side = -1; side <= 1; side += 2)
                Warning(PrimitiveType.Sphere, "Luz" + (side < 0 ? " E" : " D"), burst, new Vector3(0.85f * side, 1.05f, 0.65f),
                    Vector3.one * 0.32f, warningMat);
            for (int i = 0; i < 3; i++)
            {
                float angle = Mathf.Lerp(-b.burstSpreadDegrees * 0.5f, b.burstSpreadDegrees * 0.5f, i / 2f);
                var ray = Warning(PrimitiveType.Cube, "Leque " + (i + 1), burst, Vector3.zero, new Vector3(0.12f, 0.01f, 4f), warningMat);
                ray.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                ray.transform.localPosition = ray.transform.localRotation * new Vector3(0f, 0.03f, 2.6f);
            }

            // Troca de fase: anel no chão e uma coluna em volta do corpo enquanto ele para e pisca.
            var flash = new GameObject(PhaseWarning).transform;
            flash.SetParent(t, false);
            Warning(PrimitiveType.Cylinder, "Anel", flash, new Vector3(0f, 0.03f, 0f), new Vector3(3.2f, 0.005f, 3.2f), warningMat);
            Warning(PrimitiveType.Cylinder, "Coluna", flash, new Vector3(0f, 1.3f, 0f), new Vector3(1.9f, 1.3f, 1.9f), warningMat);

            Set(root.GetComponent<BodyTint>(), ("renderers", renderers.ToArray()));
            var brain = root.AddComponent<BossEnemy>();
            Set(brain, ("tuning", baseTuning), ("boss", bossTuning), ("sightBlockers", sight), ("targetMask", targets),
                ("projectiles", pool), ("muzzles", muzzles), ("punchWarning", punch), ("chargeWarning", charge),
                ("stompWarning", stomp), ("burstWarning", burst.gameObject), ("phaseFlash", flash.gameObject));
            Set(root.AddComponent<LumberGait>(), ("pivot", pivot));
            AssetDatabase.SaveAssets();
            return brain;
        }

        static GameObject Warning(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var renderer = Part(type, name, parent, position, scale, Vector3.zero, material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer.gameObject;
        }

        static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
            Vector3 euler, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = parent.gameObject.layer;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        // ================================================================== Fumaça

        /// <summary>
        /// Atravessa o setor (derruba as salas e passa pela porta) até a sala do chefão; lá confere a barra, os avisos de
        /// cada golpe, as três fases (dano em degraus abaixo de cada limiar), a morte, o fim do setor e o recomeço.
        /// O jogador é curado a cada quadro: o que se prova aqui é o fluxo, não a dificuldade.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 180f, StepTimeout = 30f;
            float start = -1f, roomStart = 0f, stepStart = 0f;
            int step = 0, runsAtEnd = -1, maxProjectiles = 0;
            bool done = false, hitPlayer = false;
            RoomDirector seen = null, left = null;
            var lastMove = BossEnemy.Move.None;
            var seenMoves = new HashSet<BossEnemy.Move>();
            var movesByPhase = new List<string>();
            int phaseChanges = 0;

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa3_3", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { Fail("Tempo esgotado no passo " + step); return; }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null || director == left) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) memory.Skip();
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) upgrades.Choose(0);

                bool fresh = director != seen;
                if (fresh)
                {
                    seen = director;
                    roomStart = now;
                }
                float inRoom = now - roomStart;

                // Passo 6: depois de recomeçar, a cena nova tem de ser a cápsula de uma tentativa nova.
                if (step == 6)
                {
                    if (!fresh) return;
                    if (RunState.Index != 0) errors.Add("O recomeço não voltou à cápsula (sala " + RunState.Index + ")");
                    if (RunState.Runs != runsAtEnd + 1) errors.Add("O recomeço não abriu tentativa nova");
                    if (Time.timeScale != 1f) errors.Add("O jogo continuou parado depois do recomeço");
                    if (BossEnemy.Active != null) errors.Add("Chefão vivo na cápsula");
                    Finish(errors);
                    return;
                }

                if (!player.IsDead && player.Combatant.Health.Current < player.Combatant.Health.Max)
                {
                    if (RunState.IsBossRoom) hitPlayer = true;
                    player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);
                }

                // Passo 0: atravessar as salas até a do chefão.
                if (step == 0)
                {
                    if (fresh && RunState.IsBossRoom)
                    {
                        if (!RunState.IsLastRoom) errors.Add("A sala do chefão não é a última");
                        step = 1;
                        stepStart = now;
                        return;
                    }
                    if (fresh)
                    {
                        if (RunState.Index > 0 && Object.FindAnyObjectByType<BossEnemy>() is { } b && b.gameObject.activeInHierarchy)
                            errors.Add("Chefão fora da sala dele (sala " + RunState.CurrentRoom + ")");
                        return;
                    }
                    if (inRoom < 0.5f) return;
                    if (RunState.Index > 0) KillAll();
                    bool canLeave = RunState.Index == 0
                                    || director.Status == RoomDirector.Outcome.Cleared && inRoom > 1f && (upgrades == null || !upgrades.IsShowing);
                    if (canLeave)
                    {
                        left = director;
                        Teleport(player, director.Exit.PassPoint);
                    }
                    return;
                }

                var boss = BossEnemy.Active;
                if (step >= 1 && step <= 3)
                {
                    if (boss == null) { Fail("Sem chefão vivo na sala do chefão (passo " + step + ")"); return; }
                    Watch(boss, errors);
                    if (now - stepStart > StepTimeout)
                    {
                        Fail("Passo " + step + " parado; golpes vistos: " + string.Join(", ", movesByPhase));
                        return;
                    }
                }

                // Passo 1: fase 1 — barra, primeiro golpe com aviso; depois derruba a vida abaixo do primeiro limiar.
                if (step == 1)
                {
                    if (inRoom < 0.2f) return;
                    if (Object.FindAnyObjectByType<BossHud>() == null) { Fail("Sem barra do chefão na cena"); return; }
                    if (boss.PhaseCount != 3) errors.Add("O chefão tem " + boss.PhaseCount + " fases");
                    if (boss.Phase != 0 && phaseChanges == 0) errors.Add("O chefão não começou na fase 1");
                    if (!seenMoves.Contains(BossEnemy.Move.Charge) && !seenMoves.Contains(BossEnemy.Move.Punch)) return;
                    if (boss.Current != BossEnemy.Move.None) return;
                    DamageBelow(boss, boss.Threshold(0));
                    step = 2;
                    stepStart = now;
                    return;
                }

                // Passo 2: fase 2 — troca de fase visível; o jogador fica perto até sair o pisão; derruba abaixo do segundo.
                if (step == 2)
                {
                    if (boss.Phase < 1 || phaseChanges < 1) return;
                    if (!seenMoves.Contains(BossEnemy.Move.Stomp))
                    {
                        if (boss.Current == BossEnemy.Move.None && Flat(player.transform.position - boss.transform.position) > 2.2f)
                            Teleport(player, boss.transform.position + boss.transform.forward * 1.8f);
                        return;
                    }
                    if (boss.Current != BossEnemy.Move.None) return;
                    DamageBelow(boss, boss.Threshold(1));
                    step = 3;
                    stepStart = now;
                    return;
                }

                // Passo 3: fase 3 — o jogador fica longe até sair a rajada; depois o chefão cai.
                if (step == 3)
                {
                    int flying = 0;
                    foreach (var p in Object.FindObjectsByType<Projectile>()) if (p.gameObject.activeInHierarchy) flying++;
                    maxProjectiles = Mathf.Max(maxProjectiles, flying);
                    if (boss.Phase < 2 || phaseChanges < 2) return;
                    if (!seenMoves.Contains(BossEnemy.Move.Burst) || maxProjectiles < 3)
                    {
                        if (boss.Current == BossEnemy.Move.None && Flat(player.transform.position - boss.transform.position) < 6f)
                            Teleport(player, Farthest(boss.transform.position));
                        return;
                    }
                    if (boss.Current != BossEnemy.Move.None) return;
                    Debug.Log("[Etapa3_3] Golpes vistos: " + string.Join(", ", movesByPhase) + "; projéteis no ar: " + maxProjectiles);
                    if (!hitPlayer) errors.Add("O chefão não acertou o jogador nenhuma vez");
                    boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                    if (!boss.Combatant.IsDead) errors.Add("O chefão não morreu");
                    step = 4;
                    stepStart = now;
                    return;
                }

                // Passo 4: sala limpa, sem tela de melhoria; passa pela porta.
                if (step == 4)
                {
                    if (director.Status != RoomDirector.Outcome.Cleared)
                    {
                        if (now - stepStart > 3f) Fail("A sala do chefão não ficou limpa: " + director.Status);
                        return;
                    }
                    if (upgrades != null && upgrades.IsShowing) errors.Add("Tela de melhoria depois do chefão");
                    if (!director.Exit.IsOpen) { Fail("A porta não abriu depois do chefão"); return; }
                    Teleport(player, director.Exit.PassPoint);
                    step = 5;
                    stepStart = now;
                    return;
                }

                // Passo 5: fim do setor (o jogo para) e recomeço.
                if (step == 5)
                {
                    var end = Object.FindAnyObjectByType<SectorEndScreen>();
                    if (end == null) { Fail("Sem tela de fim do setor na cena"); return; }
                    if (!end.IsShowing)
                    {
                        if (now - stepStart > 15f) Fail("A tela de fim do setor não abriu (" + director.Status + ")");
                        return;
                    }
                    if (now - stepStart < 0.3f) return;
                    if (director.Status != RoomDirector.Outcome.SectorComplete) errors.Add("Fim do setor com estado " + director.Status);
                    if (Time.timeScale != 0f) errors.Add("O jogo não parou no fim do setor");
                    runsAtEnd = RunState.Runs;
                    left = director;
                    end.Restart();
                    step = 6;
                }

                void Watch(BossEnemy b, List<string> errs)
                {
                    if (b.Current == lastMove) return;
                    lastMove = b.Current;
                    if (lastMove == BossEnemy.Move.None) return;
                    seenMoves.Add(lastMove);
                    movesByPhase.Add(lastMove + "@" + (b.Phase + 1));
                    if (lastMove == BossEnemy.Move.PhaseChange) phaseChanges++;
                    string warning = lastMove switch
                    {
                        BossEnemy.Move.Punch => PunchWarning,
                        BossEnemy.Move.Charge => ChargeWarning,
                        BossEnemy.Move.Stomp => StompWarning,
                        BossEnemy.Move.Burst => BurstWarning,
                        _ => PhaseWarning,
                    };
                    var w = b.transform.Find(warning);
                    if (w == null || !w.gameObject.activeInHierarchy) errs.Add("Golpe sem aviso visível: " + lastMove);
                    if (lastMove == BossEnemy.Move.Stomp && b.Phase < 1) errs.Add("Pisão antes da fase 2");
                }

                void Fail(string message)
                {
                    errors.Add(message);
                    Finish(errors);
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_3] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_3] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        internal static void KillAll()
        {
            Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining(); // 3.7b: limpar de uma vez, sem esperar as ondas
            foreach (var enemy in Object.FindObjectsByType<EnemyBrain>())
                if (enemy.gameObject.activeInHierarchy && !enemy.Combatant.IsDead)
                    enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
        }

        /// <summary>Tira vida do chefão até ficar logo abaixo da fração <paramref name="threshold"/>.</summary>
        internal static void DamageBelow(BossEnemy boss, float threshold)
        {
            var health = boss.Combatant.Health;
            int target = Mathf.FloorToInt(health.Max * threshold) - 1;
            int damage = health.Current - target;
            if (damage > 0) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, damage, Vector3.forward, 0f));
            Debug.Log("[Etapa3_3] Chefão: vida " + health.Current + "/" + health.Max + " (limiar " + threshold + ")");
        }

        internal static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>O ponto livre da arena mais longe do chefão (para ele preferir os golpes de longe).</summary>
        internal static Vector3 Farthest(Vector3 from)
        {
            var points = new[] { new Vector3(0f, 0f, -6f), new Vector3(0f, 0f, 6f), new Vector3(-6.5f, 0f, -3f), new Vector3(6.5f, 0f, -3f) };
            Vector3 best = points[0];
            foreach (var p in points) if (Flat(p - from) > Flat(best - from)) best = p;
            return best;
        }

        internal static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = new Vector3(point.x, point.y + 0.05f, point.z);
            body.enabled = true;
        }

        // ================================================================== Utilidades

        static void Set(Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var prop = so.FindProperty(name);
                if (prop == null)
                {
                    Debug.LogError("[Etapa3_3] Campo não encontrado: " + target.GetType().Name + "." + name);
                    continue;
                }
                switch (value)
                {
                    case Object[] array:
                        prop.arraySize = array.Length;
                        for (int i = 0; i < array.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                        break;
                    case Object obj: prop.objectReferenceValue = obj; break;
                    case int number: prop.intValue = number; break;
                    case string text: prop.stringValue = text; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
