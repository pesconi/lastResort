using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Fatia 3.7f: inimigos do setor 1 mais perigosos e o Soldador. Os números do Perseguidor, do Atirador e do Aríete
    /// moram nos assets e nos geradores de <c>Etapa1</c> e <c>Etapa3_2</c>; aqui ficam o molde do Soldador (montado em código
    /// como o Aríete), os números dele e do fogo, a ligação na cena e a fumaça.
    /// </summary>
    public static class Etapa3_7f
    {
        const string DataDir = "Assets/_Project/Dados";
        const string MaterialDir = "Assets/_Project/Materiais";

        // ================================================================== Dados

        static void WelderDefaults(EnemyTuning t)
        {
            t.maxHealth = 90;
            t.staggerTime = 0.35f;
            t.armoredWhileAttacking = true;
            t.moveSpeed = 3f;
            t.acceleration = 18f;
            t.turnSpeed = 360f;
            t.attackRange = 9f;
            t.minDistance = 4f; // chegou perto: recua
            t.attackCooldown = 1.2f;
            t.trackFraction = 0.7f;
            t.firstAttackDelay = 1.5f;
            t.shotTiming = new AttackTiming(0.8f, 0.05f, 0.5f); // o gesto acompanha o aviso de 0,8 s da mancha
        }

        static T Ensure<T>(string name) where T : ScriptableObject
        {
            Etapa3.EnsureFolder(DataDir);
            string path = DataDir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material Mat(string name, Color color)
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

        // ================================================================== Molde

        /// <summary>
        /// Molde inativo do Soldador (mesmo esqueleto do Perseguidor: colisor, agente, combate, tingimento): tripulante magro
        /// com máscara de solda, tanque de gás nas costas e o braço direito esticado com o maçarico aceso na ponta.
        /// </summary>
        public static WelderEnemy BuildWelderTemplate(EnemyBrain chaserTemplate)
        {
            var tuning = Etapa3_2.LoadOrCreateTuning("AjustesSoldador", WelderDefaults);
            var source = chaserTemplate.transform;
            var silhouette = source.Find("Corpo").GetComponent<Renderer>().sharedMaterial;
            var eyeMat = source.Find("Olho").GetComponent<Renderer>().sharedMaterial;
            var torchMat = Mat("Macarico", new Color(0.55f, 0.95f, 1f));
            var chaserSo = new SerializedObject(chaserTemplate);
            int sight = chaserSo.FindProperty("sightBlockers").intValue;

            var root = Object.Instantiate(chaserTemplate.gameObject, source.parent);
            root.name = "Molde Soldador";
            root.SetActive(false);
            Object.DestroyImmediate(root.GetComponent<SilhouetteEye>());
            Object.DestroyImmediate(root.GetComponent<ChaserEnemy>());
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var t = root.transform;

            var agent = root.GetComponent<NavMeshAgent>();
            agent.speed = tuning.moveSpeed;
            agent.acceleration = tuning.acceleration;

            var pivot = new GameObject("Visual").transform;
            pivot.SetParent(t, false);
            pivot.gameObject.layer = root.layer;
            var P = PrimitiveType.Capsule;
            var renderers = new List<Renderer>
            {
                Etapa3_2.Part(P, "Tronco", pivot, new Vector3(0f, 1.0f, 0f), new Vector3(0.42f, 0.42f, 0.34f), new Vector3(8f, 0f, 0f), silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Cabeca", pivot, new Vector3(0f, 1.62f, 0.05f), Vector3.one * 0.3f, Vector3.zero, silhouette),
                Etapa3_2.Part(PrimitiveType.Cube, "Mascara", pivot, new Vector3(0f, 1.62f, 0.2f), new Vector3(0.36f, 0.14f, 0.1f), Vector3.zero, silhouette),
                Etapa3_2.Part(P, "Tanque", pivot, new Vector3(0f, 1.12f, -0.3f), new Vector3(0.22f, 0.36f, 0.22f), new Vector3(-10f, 0f, 0f), silhouette),
                Etapa3_2.Part(P, "Braco E", pivot, new Vector3(-0.32f, 0.95f, 0.02f), new Vector3(0.14f, 0.34f, 0.14f), new Vector3(0f, 0f, -8f), silhouette),
                Etapa3_2.Part(P, "Braco D", pivot, new Vector3(0.3f, 1.2f, 0.26f), new Vector3(0.14f, 0.3f, 0.14f), new Vector3(78f, 0f, 0f), silhouette),
                Etapa3_2.Part(PrimitiveType.Cube, "Macarico", pivot, new Vector3(0.3f, 1.2f, 0.62f), new Vector3(0.06f, 0.06f, 0.42f), Vector3.zero, silhouette),
                Etapa3_2.Part(P, "Perna E", pivot, new Vector3(-0.14f, 0.36f, 0f), new Vector3(0.2f, 0.36f, 0.2f), Vector3.zero, silhouette),
                Etapa3_2.Part(P, "Perna D", pivot, new Vector3(0.14f, 0.36f, 0f), new Vector3(0.2f, 0.36f, 0.2f), Vector3.zero, silhouette),
            };
            var tip = Etapa3_2.Part(PrimitiveType.Sphere, "Chama do macarico", pivot, new Vector3(0.3f, 1.2f, 0.88f), Vector3.one * 0.15f, Vector3.zero, torchMat);
            tip.shadowCastingMode = ShadowCastingMode.Off;
            var eye = Etapa3_2.Part(PrimitiveType.Sphere, "Olho", pivot, new Vector3(0.04f, 1.63f, 0.26f), Vector3.one * 0.07f, Vector3.zero, eyeMat);
            eye.shadowCastingMode = ShadowCastingMode.Off;
            Etapa3.Set(root.AddComponent<SilhouetteEye>(), ("owner", root.GetComponent<Combatant>()), ("eye", eye));

            Etapa3.Set(root.GetComponent<BodyTint>(), ("renderers", renderers.ToArray()));
            var brain = root.AddComponent<WelderEnemy>();
            Etapa3.Set(brain, ("tuning", tuning), ("sightBlockers", sight));
            return brain;
        }

        // ================================================================== Ligação na cena

        /// <summary>Põe o fogo na cena e o Soldador na lista de inimigos do setor 1 (só nele, D-3.7f).</summary>
        internal static void Wire(GameObject sala, RoomDirector director, PlayerController player, Etapa4_1.EnemyTypes types, SectorCatalog campaign)
        {
            var field = sala.AddComponent<FireField>();
            Etapa3.Set(field, ("tuning", Ensure<FireTuning>("AjustesFogo")), ("player", player), ("director", director),
                ("warnMaterial", Mat("AvisoFogo", new Color(0.35f, 0.9f, 1f))), ("fireMaterial", Mat("Fogo", new Color(1f, 0.38f, 0.05f))));
            var first = campaign.sectors.First(s => s.number == 1);
            if (!first.enemies.Contains(types.welder))
            {
                first.enemies = first.enemies.Concat(new[] { types.welder }).ToArray();
                EditorUtility.SetDirty(first);
            }
            AssetDatabase.SaveAssets();
        }

        // ================================================================== Fumaça

        static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = point + Vector3.up * 0.05f;
            body.enabled = true;
        }

        /// <summary>Estado do agente para o relatório de falha: caminho, destino, velocidade.</summary>
        static string AgentState(EnemyBrain e)
        {
            if (e == null) return "sem inimigo";
            var a = e.GetComponent<NavMeshAgent>();
            return "agente em " + e.transform.position + ", malha " + a.isOnNavMesh + ", caminho " + a.pathStatus + ", tem caminho " + a.hasPath + ", destino " + a.destination
                + ", parado " + a.isStopped + ", velocidade " + a.velocity.magnitude.ToString("0.00") + ", atacando " + e.IsAttacking;
        }

        static void Kill(EnemyBrain enemy) => enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));

        static EnemyBrain SpawnExtra(RoomLoader loader, RoomDirector director, PlayerController player, EnemyRole role)
        {
            var template = loader.PickTemplate(role, 0);
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                var want = player.transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 9f;
                if (!NavMesh.SamplePosition(want, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (Vector3.Distance(hit.position, player.transform.position) < 6f) continue;
                var enemy = Object.Instantiate(template, hit.position, Quaternion.identity);
                enemy.gameObject.SetActive(true);
                director.Register(enemy);
                return enemy;
            }
            return null;
        }

        /// <summary>
        /// Sem -quit. Pelo atalho de teste (sala de combate do setor 1 com Soldador em toda onda): o Soldador avisa, o fogo fere (de
        /// 12 em 12), some e ele morre; nunca passa de 2 manchas; o Perseguidor passa da velocidade do jogador; o Aríete tira 56
        /// de quem tem 100 sem matar e não joga o jogador para fora da malha; o fogo some quando a sala é limpa. Pasta temporária.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 150f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-3-7f-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, since = 0f, stepAt = 0f;
            int step = 0;
            bool inGame = false, done = false;
            WelderEnemy welder = null;
            FirePatch watched = null;
            bool sawWarn = false, healthyWarn = true, burned = false, gone = false;
            int healthAtMark = 0, maxActive = 0;
            float peakSpeed = 0f;
            EnemyBrain chaser = null, ram = null;
            int ramBefore = 0;
            Vector3 ramAt = Vector3.zero;
            bool ramHit = false;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa3_7f", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado no passo " + step); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(TestStartMode.Welder, folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || loader == null || now - since < 1f) return;
                if (memory != null && memory.IsShowing) memory.Skip();
                var field = FireField.Instance;
                if (field == null) { errors.Add("Sem FireField na cena"); Finish(errors); return; }
                if (field.Patches.Count > 0) maxActive = Mathf.Max(maxActive, field.Patches.Count);
                if (field.Patches.Count > field.Tuning.maxPerWelder * Mathf.Max(1, Object.FindObjectsByType<WelderEnemy>().Length))
                    errors.Add("Mais manchas que o teto: " + field.Patches.Count);

                switch (step)
                {
                    case 0: // prepara: só o Soldador fica
                        foreach (var w in Object.FindObjectsByType<WelderEnemy>()) if (w.gameObject.activeInHierarchy) welder = w;
                        if (welder == null) { errors.Add("A sala de teste não tem Soldador"); Finish(errors); return; }
                        if (RunState.Index != 3) errors.Add("Sala " + RunState.Index + " em vez da 3");
                        Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining();
                        foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                            if (e != welder && e.gameObject.activeInHierarchy && !e.Combatant.IsDead) Kill(e);
                        Debug.Log("[Etapa3_7f] Soldador: vida " + welder.Combatant.Health.Max + ", sala " + RunState.Index + " (" + loader.Current.DisplayName + ", semente " + RunState.Seed + ")");
                        if (welder.Combatant.Health.Max != 90) errors.Add("Vida do Soldador " + welder.Combatant.Health.Max);
                        Teleport(player, player.transform.position + Vector3.forward * 4f); // longe do ponto de entrada (o fogo não cai nele)
                        step = 1; stepAt = now;
                        return;
                    case 1: // espera o aviso; vai para cima da mancha
                        if (watched == null)
                        {
                            foreach (var p in field.Patches) if (p != null && p.State == TrapState.Warn) watched = p;
                            if (watched == null) { if (now - stepAt > 20f) { errors.Add("O Soldador não marcou nenhuma mancha (sala " + loader.Current.DisplayName + ", semente " + RunState.Seed + ", " + AgentState(welder) + ", soldador em " + welder.transform.position + ", jogador em " + player.transform.position + ", colocadas " + field.PatchesPlaced + ", morto " + welder.Combatant.IsDead + ")"); Finish(errors); } return; }
                            sawWarn = true;
                            healthAtMark = player.Combatant.Health.Current;
                            Teleport(player, watched.transform.position);
                            return;
                        }
                        if (watched.State == TrapState.Warn)
                        {
                            if (player.Combatant.Health.Current < healthAtMark) healthyWarn = false;
                            return;
                        }
                        step = 2; stepAt = now;
                        return;
                    case 2: // aceso: fere de 12 em 12
                        if (watched != null && watched.IsLive)
                        {
                            int lost = healthAtMark - player.Combatant.Health.Current;
                            if (lost >= field.Tuning.damage) burned = true;
                            if (lost % field.Tuning.damage != 0) errors.Add("Dano de fogo que não é múltiplo de " + field.Tuning.damage + ": " + lost);
                            if (watched.State == TrapState.Active) Teleport(player, watched.transform.position); // fica dentro
                            return;
                        }
                        gone = true; // a mancha acabou sozinha
                        step = 3; stepAt = now;
                        return;
                    case 3: // um perseguidor e um aríete entram; o Soldador morre (a sala só limpa com todos)
                        chaser = SpawnExtra(loader, director, player, EnemyRole.Light);
                        ram = SpawnExtra(loader, director, player, EnemyRole.Heavy);
                        if (chaser == null || ram == null) { errors.Add("Sem lugar para o perseguidor ou o aríete"); Finish(errors); return; }
                        player.Combatant.Health.Reset(10000); // vida de sobra até a hora do teste do aríete
                        Kill(welder);
                        if (!welder.Combatant.IsDead) { errors.Add("O Soldador não morreu"); Finish(errors); return; }
                        step = 4; stepAt = now;
                        return;
                    case 4: // perseguidor: velocidade de pico acima da do jogador
                        if (now - stepAt > 0.25f) peakSpeed = Mathf.Max(peakSpeed, chaser.GetComponent<NavMeshAgent>().velocity.magnitude);
                        if (now - stepAt > 1.3f || Vector3.Distance(chaser.transform.position, player.transform.position) < 3f)
                        {
                            Debug.Log("[Etapa3_7f] Perseguidor: pico " + peakSpeed.ToString("0.00") + " m/s; jogador " + player.Tuning.moveSpeed);
                            if (peakSpeed <= player.Tuning.moveSpeed + 0.2f) errors.Add("O perseguidor não passa o jogador: " + peakSpeed);
                            Kill(chaser);
                            step = 5; stepAt = now;
                        }
                        return;
                    case 5: // espera o fogo apagar e o aríete se afastar do golpe em curso; depois: 56 de 100, sem matar, sem sair da malha
                        if (ram == null || ram.Combatant.IsDead) { errors.Add("O aríete sumiu"); Finish(errors); return; }
                        if (ramBefore == 0)
                        {
                            if (field.Patches.Count > 0 && now - stepAt < 8f) return;
                            player.Combatant.Health.Reset(100);
                            ramBefore = 100;
                            stepAt = now;
                            return;
                        }
                        if (!ramHit)
                        {
                            if (player.Combatant.Health.Current < ramBefore)
                            {
                                ramHit = true;
                                ramAt = player.transform.position;
                                int taken = ramBefore - player.Combatant.Health.Current;
                                Debug.Log("[Etapa3_7f] Aríete tirou " + taken + " (vida " + player.Combatant.Health.Current + ")");
                                if (taken != 56) errors.Add("O aríete tirou " + taken + " em vez de 56");
                                if (player.Combatant.IsDead) errors.Add("O aríete matou quem tinha 100");
                                stepAt = now;
                            }
                            else if (now - stepAt > 30f) { errors.Add("O aríete não acertou em 30 s (sala " + loader.Current.DisplayName + ", semente " + RunState.Seed + ", " + AgentState(ram) + ", jogador em " + player.transform.position + ")"); Finish(errors); }
                            return;
                        }
                        if (now - stepAt < 1f) return; // deixa o empurrão acabar
                        if (!NavMesh.SamplePosition(player.transform.position, out var onMesh, 0.6f, NavMesh.AllAreas))
                            errors.Add("O empurrão jogou o jogador para fora da malha: " + player.transform.position);
                        Debug.Log("[Etapa3_7f] Empurrão: " + Vector3.Distance(ramAt, player.transform.position).ToString("0.0") + " m depois do impacto");
                        // uma mancha viva quando a sala é limpa tem de sumir
                        field.TryPlace(player.transform.position + Vector3.forward * 4f, "fumaça", out _);
                        Kill(ram);
                        step = 6; stepAt = now;
                        return;
                    case 6:
                        if (now - stepAt < 0.4f) return;
                        if (director.Status != RoomDirector.Outcome.Cleared) errors.Add("A sala não ficou limpa: " + director.Status);
                        if (field.Patches.Count != 0) errors.Add("O fogo não sumiu com a sala limpa");
                        Finish(errors);
                        return;
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                if (!sawWarn) errors.Add("Não houve aviso da mancha");
                if (!healthyWarn) errors.Add("O aviso feriu o jogador");
                if (!burned) errors.Add("O fogo não feriu");
                if (!gone) errors.Add("A mancha não sumiu");
                Debug.Log("[Etapa3_7f] aviso " + sawWarn + ", fogo feriu " + burned + ", sumiu " + gone + ", máximo de manchas " + maxActive);
                Debug.Log("[Etapa3_7f] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_7f] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        static Vector3 Spot(Vector3 entry, float x)
        {
            var want = entry + new Vector3(x, 0f, 2.5f);
            return NavMesh.SamplePosition(want, out var hit, 2f, NavMesh.AllAreas) ? hit.position : want;
        }

        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-3-7f";

        /// <summary>Capturas (pelo atalho de teste, pasta temporária): o Soldador, o aviso, o fogo e os quatro inimigos juntos.</summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, since = 0f, shotAt = -1f;
            int shot = 0;
            bool inGame = false, done = false, prepared = false;
            Vector3 entry = Vector3.zero;
            WelderEnemy welder = null;
            var line = new List<EnemyBrain>();

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas3_7f", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 120f) { errors.Add("Tempo esgotado na captura " + shot); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(TestStartMode.Welder, folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || loader == null || now - since < 1.5f) return;
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                var field = FireField.Instance;
                if (!prepared)
                {
                    foreach (var w in Object.FindObjectsByType<WelderEnemy>()) if (w.gameObject.activeInHierarchy) welder = w;
                    if (welder == null) { errors.Add("Sem Soldador"); Finish(errors); return; }
                    Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining();
                    foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                        if (e != welder && e.gameObject.activeInHierarchy && !e.Combatant.IsDead) Kill(e);
                    player.Combatant.Health.Reset(100000);
                    entry = player.transform.position;
                    prepared = true;
                    return;
                }
                switch (shot)
                {
                    case 0: // o Soldador de perto, antes de marcar
                        if (shotAt < 0f) { Teleport(player, welder.transform.position + new Vector3(-2.6f, 0f, -2.6f)); shotAt = now; }
                        if (now - shotAt > 0.6f) { Capture("01_soldador.png"); shot++; shotAt = -1f; }
                        return;
                    case 1: // o aviso (anel e miolo a meio)
                        foreach (var p in field.Patches)
                            if (p != null && p.State == TrapState.Warn && shotAt < 0f) shotAt = now - 0.0f;
                        if (shotAt > 0f)
                        {
                            foreach (var p in field.Patches) if (p != null && p.State == TrapState.Warn) { if (now - shotAt > 0.45f) { Capture("02_aviso.png"); shot++; shotAt = -1f; } return; }
                            shotAt = -1f;
                        }
                        return;
                    case 2: // o fogo aceso
                        foreach (var p in field.Patches)
                            if (p != null && p.State == TrapState.Active) { if (shotAt < 0f) shotAt = now; if (now - shotAt > 0.6f) { Capture("03_fogo.png"); shot++; shotAt = -1f; } return; }
                        return;
                    case 3: // os quatro juntos, parados em fila no vão livre diante da entrada
                        if (shotAt < 0f)
                        {
                            welder.enabled = false;
                            var roles = new[] { EnemyRole.Light, EnemyRole.Ranged, EnemyRole.Heavy };
                            var spots = new[] { -3.6f, -1.2f, 1.2f, 3.6f };
                            for (int i = 0; i < roles.Length; i++)
                            {
                                var template = loader.PickTemplate(roles[i], 0);
                                var e = Object.Instantiate(template, Spot(entry, spots[i]), Quaternion.Euler(0f, 180f, 0f));
                                e.gameObject.SetActive(true);
                                director.Register(e);
                                line.Add(e);
                            }
                            var wAgent = welder.GetComponent<NavMeshAgent>();
                            if (wAgent.isOnNavMesh) wAgent.Warp(Spot(entry, spots[3]));
                            welder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                            Teleport(player, entry);
                            shotAt = now;
                            return;
                        }
                        foreach (var e in line) if (e != null) e.enabled = false; // posam parados
                        if (now - shotAt > 1.0f) { Capture("04_quatro_inimigos.png"); shot++; shotAt = now; }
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
                Debug.Log("[Capturas3_7f] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas3_7f] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
