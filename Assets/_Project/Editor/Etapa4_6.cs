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
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.6: chefão 2, o colega (<see cref="DuelistEnemy"/>). Aqui ficam os números (assets em <c>Dados/</c>), o molde
    /// montado em código (silhueta e andar próprios, humano, do tamanho do jogador), as barreiras "eu seguro aqui" na cena, o chamado
    /// pelo nome coberto pelo ruído e a fumaça. O porquê de cada número está em <c>docs/decisoes.md</c>.
    /// </summary>
    public static class Etapa4_6
    {
        const string DataDir = "Assets/_Project/Dados";
        internal const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-6";

        // Nomes dos avisos (a fumaça os procura pelo nome).
        public const string SlashWarning = "Aviso Golpe", FinisherWarning = "Aviso Final", DashWarning = "Aviso Avanco",
            ShotWarning = "Aviso Tiro", HoldWarning = "Aviso Seguro", PhaseWarning = "Aviso Fase";

        // ================================================================== Números

        static void BaseDefaults(EnemyTuning t)
        {
            t.maxHealth = 600;
            t.staggerTime = 0.1f;
            t.knockbackTaken = 0.15f;
            t.armoredWhileAttacking = true;
            t.moveSpeed = 4.6f;
            t.acceleration = 32f;
            t.turnSpeed = 420f;
            t.attackRange = 2.6f;
            t.attackCooldown = 1f;
            t.trackFraction = 0.6f;
            t.firstAttackDelay = 1.6f;
            t.repathInterval = 0.15f;
        }

        static void WaveDefaults(BossWaveTuning w)
        {
            // Menos reforços que o chefão 1: o duelista já pressiona sozinho. Ninguém entra junto de uma barreira nova sem tempo de reação.
            w.firstDelayByPhase = new[] { 6f, 5f, 4f };
            w.intervalByPhase = new[] { 22f, 18f, 14f };
            w.chasersByPhase = new[] { 0, 0, 0 };
            w.shootersByPhase = new[] { 0, 1, 1 };
            w.civiliansByPhase = new[] { 1, 1, 1 };
            w.shieldsByPhase = new[] { 0, 0, 1 };
            w.maxAliveByPhase = new[] { 2, 3, 3 };
            w.spawnClearance = 4f;
        }

        static T LoadOrCreate<T>(string name, System.Action<T> init) where T : ScriptableObject
        {
            string path = DataDir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ================================================================== Molde

        /// <summary>
        /// O colega: humano e do tamanho do jogador, magro, inclinado para a frente, casaco comprido que balança atrás, ombros
        /// em ângulo e uma barra de ferramenta na mão. Andar rápido e leve (o oposto do chefão 1, grande e pesado).
        /// </summary>
        public static DuelistEnemy BuildDuelistTemplate(EnemyBrain chaser, EnemyBrain shooter)
        {
            var baseTuning = Etapa3_2.LoadOrCreateTuning("AjustesChefe2Base", BaseDefaults);
            var tuning = LoadOrCreate<DuelistTuning>("AjustesChefe2", null);
            var waves = LoadOrCreate<BossWaveTuning>("AjustesOndasChefe2", WaveDefaults);
            var warningMat = chaser.transform.Find("Aviso").GetComponent<Renderer>().sharedMaterial;
            var pool = new SerializedObject(shooter).FindProperty("projectiles").objectReferenceValue;

            var b = Etapa4_4.NewBase(chaser, "Molde Colega", baseTuning, 0.4f, 1f);
            Object.DestroyImmediate(b.warning); // os avisos dele são um por golpe, abaixo
            var t = b.root.transform;
            var P = PrimitiveType.Capsule;
            var body = new List<Renderer>
            {
                Etapa3_2.Part(P, "Tronco", b.pivot, new Vector3(0f, 1.12f, 0.03f), new Vector3(0.34f, 0.4f, 0.24f), new Vector3(8f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Cabeca", b.pivot, new Vector3(0f, 1.72f, 0.09f), Vector3.one * 0.23f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Cube, "Casaco", b.pivot, new Vector3(0f, 0.7f, -0.2f), new Vector3(0.44f, 0.8f, 0.05f), new Vector3(-9f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(PrimitiveType.Cube, "Ombro E", b.pivot, new Vector3(-0.27f, 1.46f, 0.02f), new Vector3(0.26f, 0.07f, 0.2f), new Vector3(0f, 0f, 22f), b.silhouette),
                Etapa3_2.Part(PrimitiveType.Cube, "Ombro D", b.pivot, new Vector3(0.27f, 1.46f, 0.02f), new Vector3(0.26f, 0.07f, 0.2f), new Vector3(0f, 0f, -22f), b.silhouette),
                Etapa3_2.Part(P, "Braco E", b.pivot, new Vector3(-0.3f, 1.08f, 0.22f), new Vector3(0.1f, 0.3f, 0.1f), new Vector3(70f, 0f, -8f), b.silhouette),
                Etapa3_2.Part(P, "Braco D", b.pivot, new Vector3(0.3f, 1.12f, 0.3f), new Vector3(0.1f, 0.3f, 0.1f), new Vector3(78f, 0f, 6f), b.silhouette),
                Etapa3_2.Part(P, "Perna E", b.pivot, new Vector3(-0.15f, 0.42f, -0.02f), new Vector3(0.15f, 0.42f, 0.15f), new Vector3(-6f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(P, "Perna D", b.pivot, new Vector3(0.15f, 0.42f, 0.04f), new Vector3(0.15f, 0.42f, 0.15f), new Vector3(8f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(PrimitiveType.Cylinder, "Barra", b.pivot, new Vector3(0.33f, 1.1f, 0.78f), new Vector3(0.05f, 0.5f, 0.05f), new Vector3(86f, 0f, 4f), b.silhouette),
            };
            Etapa4_4.AddEye(b, new Vector3(0f, 1.74f, 0.24f), 0.07f);
            Etapa3.Set(b.root.GetComponent<BodyTint>(), ("renderers", body.ToArray()));

            var d = tuning;
            Renderer Lane(string name, float width, float length) => WarnPart(PrimitiveType.Cube, name, t, new Vector3(0f, 0.03f, length * 0.5f), new Vector3(width, 0.01f, length), warningMat);
            var slash = Lane(SlashWarning, d.slash.radius * 2f, d.slash.lungeDistance + d.slash.reach + d.slash.radius).gameObject;
            var finisher = Lane(FinisherWarning, d.finisher.radius * 2f, d.finisher.lungeDistance + d.finisher.reach + d.finisher.radius).gameObject;
            var dash = Lane(DashWarning, d.dashLaneWidth, d.dash.lungeDistance + d.dash.reach + d.dash.radius).gameObject;

            var shot = new GameObject(ShotWarning).transform;
            shot.SetParent(t, false);
            foreach (float angle in new[] { -d.shotSpreadDegrees, 0f, d.shotSpreadDegrees })
            {
                var ray = WarnPart(PrimitiveType.Cube, "Raio", shot, Vector3.zero, new Vector3(0.14f, 0.01f, 12f), warningMat);
                ray.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                ray.transform.localPosition = ray.transform.localRotation * new Vector3(0f, 0.03f, 6.4f);
            }

            var hold = new GameObject(HoldWarning).transform;
            hold.SetParent(t, false);
            WarnPart(PrimitiveType.Cylinder, "Anel", hold, new Vector3(0f, 0.03f, 0f), new Vector3(4.4f, 0.005f, 4.4f), warningMat);
            WarnPart(PrimitiveType.Cylinder, "Coluna", hold, new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 1.2f, 0.8f), warningMat);

            var flash = new GameObject(PhaseWarning).transform;
            flash.SetParent(t, false);
            WarnPart(PrimitiveType.Cylinder, "Anel", flash, new Vector3(0f, 0.03f, 0f), new Vector3(3f, 0.005f, 3f), warningMat);
            WarnPart(PrimitiveType.Cylinder, "Coluna", flash, new Vector3(0f, 1.0f, 0f), new Vector3(1.3f, 1.0f, 1.3f), warningMat);

            var brain = b.root.AddComponent<DuelistEnemy>();
            Etapa3.Set(brain, ("tuning", baseTuning), ("duelist", tuning), ("waves", waves), ("sightBlockers", b.sight), ("targetMask", b.targets),
                ("projectiles", pool), ("slashWarning", slash), ("finisherWarning", finisher), ("dashWarning", dash),
                ("shotWarning", shot), ("holdWarning", hold.gameObject), ("phaseFlash", flash.gameObject));
            Etapa4_4.Gait(b, 2.2f, 4f, 0.08f, 7f);
            AssetDatabase.SaveAssets();
            return brain;
        }

        static Renderer WarnPart(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var renderer = Etapa3_2.Part(type, name, parent, position, scale, Vector3.zero, material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // ================================================================== Ligação

        /// <summary>O setor 2 passa a ter o colega por chefão (rótulo neutro e provisório na barra) e as falas do chamado.</summary>
        internal static SectorDefinition Configure(SectorDefinition second, Etapa4_1.EnemyTypes types)
        {
            second.boss = types.duelist;
            second.bossName = "Sombra (provisório)";
            EditorUtility.SetDirty(second);
            return second;
        }

        /// <summary>As duas falas do chamado ficam marcadas como texto provisório (o dono aprova depois).</summary>
        internal static void MarkCallsProvisional(SectorDefinition second)
        {
            foreach (var line in second.voice != null ? second.voice.lines : new VoiceLineData[0])
            {
                if (line == null || line.voiceEvent != VoiceEvent.BossCall) continue;
                line.textIsPlaceholder = true; // provisório até o dono aprovar (docs/textos-provisorios.md)
                EditorUtility.SetDirty(line);
            }
        }

        /// <summary>As barreiras do "eu seguro aqui" na cena (só agem com o colega vivo).</summary>
        internal static void Wire(GameObject sala, RoomDirector director, PlayerController player)
        {
            var tuning = LoadOrCreate<BarrierTuning>("AjustesBarreiras", null);
            var wall = Etapa4_4.Mat("BarreiraParede", new Color(0.26f, 0.42f, 0.58f));
            var edge = Etapa4_4.Mat("BarreiraBorda", new Color(0.45f, 0.95f, 1f));
            var field = sala.GetComponent<FireField>();
            Material warn = field != null ? field.WarnMaterial : Etapa4_4.Mat("AvisoBarreira", new Color(0.35f, 0.9f, 1f));
            var barriers = sala.AddComponent<BossBarriers>();
            Etapa3.Set(barriers, ("tuning", tuning), ("player", player), ("director", director), ("warnMaterial", warn), ("wallMaterial", wall), ("edgeMaterial", edge));
            var waves = sala.GetComponent<BossWaves>();
            if (waves == null) Debug.LogError("[Etapa4_6] Sem BossWaves na cena (a Etapa3_7.Wire deveria tê-lo criado).");
        }

        /// <summary>A porta fica em z 8,2; o colega não pode passar daqui (vão da porta fechada).</summary>
        const float DoorLineZ = 7.75f;

        // ================================================================== Fumaça

        static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = point + Vector3.up * 0.05f;
            body.enabled = true;
        }

        static string WarningName(DuelistMove move) => move switch
        {
            DuelistMove.Slash => SlashWarning,
            DuelistMove.Finisher => FinisherWarning,
            DuelistMove.Dash => DashWarning,
            DuelistMove.Backshot => ShotWarning,
            DuelistMove.Hold => HoldWarning,
            DuelistMove.PhaseChange => PhaseWarning,
            _ => null,
        };

        static void DamageBelow(BossBrain boss, float threshold)
        {
            var health = boss.Combatant.Health;
            int target = Mathf.FloorToInt(health.Max * threshold) - 1;
            int damage = health.Current - target;
            if (damage > 0) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, damage, Vector3.forward, 0f));
        }

        /// <summary>
        /// Sem -quit. Atalho de teste direto na arena do chefão 2, jogador curado a cada quadro: confere o rótulo neutro da barra,
        /// um aviso aceso em cada golpe, nenhum dano dele durante o aviso, as 3 fases (com o chamado em ruído em cada troca), o "eu seguro
        /// aqui" (barreiras que sobem, nunca em cima de ninguém, sempre com rota, e somem), os reforços do setor 2, a esquiva com teto,
        /// e depois da vitória a memória 14, a porta aberta e o setor 3.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 420f, PhaseLimit = 70f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-6-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, phaseStart = 0f, lastPoke = 0f, killedAt = -1f;
            bool done = false, started = false, hooked = false, initDone = false;
            float maxBossZ = -99f, maxBossX = 0f;
            int dodgesSeen = 0, longestCombo = 0, projectilesFired = 0, raisedBeforePhase3 = 0;
            float dodgeBurstAt = -10f;
            int stage = 0; // 0,1,2 = fase em curso; 3 = vencido; 4 = porta
            var movesByPhase = new HashSet<DuelistMove>[3] { new HashSet<DuelistMove>(), new HashSet<DuelistMove>(), new HashSet<DuelistMove>() };
            var addRoles = new HashSet<EnemyRole>();
            int phaseCalls = 0, callsOk = 0, hitsInWindup = 0, missingWarning = 0, maxAdds = 0;
            DuelistEnemy duelist = null;
            var warnErrors = new List<string>();

            System.Action<BossBrain, int> onPhase = (boss, phase) => phaseCalls++;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_6", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado (fase " + (stage + 1) + "; golpes " + string.Join(",", movesByPhase[Mathf.Min(stage, 2)]) + ")");
                    Finish(errors);
                    return;
                }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (!started)
                {
                    if (menu == null || frame < 3) return;
                    Persistence.FolderOverride = folder;
                    TestStart.Activate(TestStartMode.Boss2, folder);
                    menu.StartTestIfPending();
                    started = true;
                    return;
                }
                if (menu != null || director == null || player == null) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);

                if (stage == 4)
                {
                    if (RunState.Sector == 3)
                    {
                        if (BossBarriers.Instance != null && BossBarriers.Instance.Alive > 0) errors.Add("Barreira sobrou no setor 3");
                        Finish(errors);
                    }
                    return;
                }

                if (!initDone)
                {
                    duelist = BossBrain.Current as DuelistEnemy;
                    if (duelist == null) return;
                    initDone = true;
                    if (RunState.Sector != 2 || !RunState.IsBossRoom) errors.Add("O atalho não caiu na arena do chefão 2");
                    if (director.Sector.boss.name.Contains("ChefeSeguranca")) errors.Add("O setor 2 ainda tem o chefão 1");
                    if (director.Sector.bossName.ToLowerInvariant().Contains("colega")) errors.Add("A barra revela quem ele é: " + director.Sector.bossName);
                    if (Object.FindAnyObjectByType<BossHud>() == null) errors.Add("Sem barra do chefão");
                    if (Object.FindAnyObjectByType<BossBarriers>() == null) errors.Add("Sem BossBarriers na cena");
                    if (Object.FindObjectsByType<FloorTrap>(FindObjectsSortMode.None).Length > 0) errors.Add("O chefão 2 não tem placas");
                    if (duelist.Combatant.Health.Max != 600) errors.Add("Vida do colega: " + duelist.Combatant.Health.Max);
                    BossBrain.PhaseStarted += onPhase;
                    hooked = true;
                    duelist.MoveStarted += move =>
                    {
                        if (stage > 2) return;
                        movesByPhase[stage].Add(move);
                        string warning = WarningName(move);
                        if (warning == null) return;
                        var node = duelist.transform.Find(warning);
                        if (node == null || !node.gameObject.activeSelf) { missingWarning++; warnErrors.Add("Sem aviso aceso para " + move); }
                    };
                    Combatant.AnyHit += (target, result) =>
                    {
                        if (target == player.Combatant && result.damageDealt > 0 && result.hit.source != null && result.hit.source.StartsWith(duelist.name) && duelist.IsWindingUp)
                            hitsInWindup++;
                    };
                    phaseStart = now;
                    return;
                }

                if (duelist != null)
                {
                    dodgesSeen = Mathf.Max(dodgesSeen, duelist.Dodges);
                    maxBossZ = Mathf.Max(maxBossZ, duelist.transform.position.z); maxBossX = Mathf.Max(maxBossX, Mathf.Abs(duelist.transform.position.x));
                    longestCombo = Mathf.Max(longestCombo, duelist.LongestCombo);
                    projectilesFired = Mathf.Max(projectilesFired, duelist.ProjectilesFired);
                }

                // Chamado: logo depois de cada troca a faixa mostra um ruído com o nome coberto.
                var banner = Object.FindAnyObjectByType<VoiceBanner>();
                if (banner != null && banner.LastEvent == VoiceEvent.BossCall && banner.Current != null && banner.Current.voiceEvent == VoiceEvent.BossCall)
                {
                    string shown = ProtagonistName.Fill(banner.Current.text);
                    if (!shown.Contains(ProtagonistName.Covered) || shown.Contains(ProtagonistName.Token)) errors.Add("Chamado sem nome coberto: " + shown);
                    else callsOk = Mathf.Max(callsOk, banner.SpokenCount > 0 ? phaseCalls : 0);
                }

                var adds = Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => e != duelist && !e.Combatant.IsDead).ToArray();
                foreach (var a in adds) addRoles.Add(a.name.Contains("Civil") ? EnemyRole.Civilian : a.name.Contains("Atirador") ? EnemyRole.Ranged : a.name.Contains("Escudeiro") ? EnemyRole.Shield : EnemyRole.Light);
                maxAdds = Mathf.Max(maxAdds, adds.Length);

                if (stage == 3)
                {
                    if (killedAt < 0f) { killedAt = now; return; }
                    if (duelist != null && !duelist.Combatant.IsDead) duelist.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                    if (BossBarriers.Instance != null && BossBarriers.Instance.Alive > 0 && now - killedAt > 1f) errors.Add("Barreira de pé depois da morte do chefão");
                    if (director.Status != RoomDirector.Outcome.Cleared || now - killedAt < 1.2f) return;
                    if (!StoryState.Progress.IsUnlocked(14)) errors.Add("Memória 14 não abriu");
                    if (!director.Exit.IsOpen) errors.Add("A porta do setor 3 não abriu");
                    if (adds.Length > 0) errors.Add("Reforços sobraram depois da vitória: " + adds.Length);
                    Teleport(player, director.Exit.PassPoint);
                    stage = 4;
                    return;
                }

                // Fases 1 a 3: o jogador fica perto do chefe para ele atacar; o resto é esperar os golpes pedidos.
                if (duelist.Current == DuelistMove.None && now - lastPoke > 2.2f && !duelist.IsWindingUp)
                {
                    lastPoke = now;
                    Vector3 p = duelist.transform.position - duelist.transform.forward * -2.2f;
                    var snapped = UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
                    if (BossBarriers.Instance == null || BossBarriers.Instance.Alive == 0 || frame % 2 == 0) Teleport(player, snapped);
                }
                if (stage == 0 && !movesByPhase[0].Contains(DuelistMove.Dash) && movesByPhase[0].Contains(DuelistMove.Finisher) && movesByPhase[0].Contains(DuelistMove.Backshot)
                    && duelist.Current == DuelistMove.None && now - lastPoke > 0.3f)
                {
                    // Longe dele, para ele escolher o avanço (nas outras vezes o jogador fica colado, para os golpes saírem).
                    lastPoke = now + 2.5f;
                    Teleport(player, Etapa3_3.Farthest(duelist.transform.position));
                    return;
                }
                if (stage == 0 && dodgesSeen == 0 && now - phaseStart > 6f && now - dodgeBurstAt > 2.5f && duelist.Current == DuelistMove.None)
                {
                    dodgeBurstAt = now; // três golpes rápidos: depois disso ele esquiva (uma vez por pausa, nunca mais que a cota da fase)
                    for (int i = 0; i < 3; i++) duelist.Combatant.ReceiveHit(new HitInfo(Team.Player, 4, Vector3.forward, 0f));
                }

                var need = stage == 0 ? new[] { DuelistMove.Slash, DuelistMove.Finisher, DuelistMove.Dash, DuelistMove.Backshot }
                         : new[] { DuelistMove.Slash, DuelistMove.Finisher, DuelistMove.Hold };
                bool have = need.All(movesByPhase[stage].Contains);
                var bars = BossBarriers.Instance;
                if (stage >= 1 && bars != null && bars.Raised < 1) have = false;
                if (stage == 2 && addRoles.Count < 2) have = false;
                if (stage == 2 && bars != null && bars.Raised <= raisedBeforePhase3) have = false;
                bool timeout = now - phaseStart > PhaseLimit;
                if (!have && !timeout) return;
                if (timeout && !have)
                    errors.Add("Fase " + (stage + 1) + " sem os golpes pedidos em " + PhaseLimit + " s: viu " + string.Join(",", movesByPhase[stage]) + "; barreiras subidas " + (bars != null ? bars.Raised : -1));
                if (stage < 2)
                {
                    DamageBelow(duelist, stage == 0 ? 0.65f : 0.32f);
                    if (stage == 1 && bars != null) raisedBeforePhase3 = bars.Raised;
                    stage++;
                    phaseStart = now;
                }
                else
                {
                    duelist.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                    stage = 3;
                }
            }, errors => { });

            void Finish(List<string> errors)
            {
                done = true;
                if (hooked) BossBrain.PhaseStarted -= onPhase;
                Time.timeScale = 1f;
                var bars = BossBarriers.Instance;
                if (phaseCalls != 2) errors.Add("O chamado devia sair em 2 trocas de fase, saiu em " + phaseCalls);
                if (callsOk < 1) errors.Add("O chamado não apareceu na faixa com o nome coberto");
                if (missingWarning > 0) errors.Add("Golpes sem aviso: " + string.Join("; ", warnErrors.Distinct()));
                if (hitsInWindup > 0) errors.Add("Dano do chefão durante o aviso: " + hitsInWindup);
                Debug.Log("[Etapa4_6] Posição máxima do colega: z " + maxBossZ.ToString("F2") + ", |x| " + maxBossX.ToString("F2"));
                if (maxBossZ > DoorLineZ) errors.Add("O colega entrou no vão da porta (z " + maxBossZ.ToString("F2") + ")");
                if (dodgesSeen > 6) errors.Add("Esquivas demais: " + duelist.Dodges);
                if (dodgesSeen < 1) errors.Add("Três golpes seguidos não fizeram o colega esquivar");
                if (longestCombo > 3) errors.Add("Sequência maior que 3: " + longestCombo);
                if (bars != null)
                {
                    if (bars.RaisedOnSomeone > 0) errors.Add("Barreira subiu em cima de alguém: " + bars.RaisedOnSomeone);
                    if (bars.RouteViolations > 0) errors.Add("Barreiras sem rota: " + bars.RouteViolations);
                    if (bars.MaxAliveSeen > bars.Tuning.maxAlive) errors.Add("Barreiras demais de pé");
                }
                if (addRoles.Contains(EnemyRole.Light)) errors.Add("Reforço do chefão 1 (perseguidor) no chefão 2");
                Debug.Log("[Etapa4_6] Golpes: fase 1 " + string.Join(",", movesByPhase[0]) + " | fase 2 " + string.Join(",", movesByPhase[1]) + " | fase 3 " + string.Join(",", movesByPhase[2])
                    + "; trocas " + phaseCalls + "; chamados ok " + callsOk + "; esquivas " + dodgesSeen + "; maior sequência " + longestCombo + "; tiros " + projectilesFired
                    + "; barreiras anunciadas " + (bars != null ? bars.Announced : -1) + " subidas " + (bars != null ? bars.Raised : -1) + " canceladas " + (bars != null ? bars.CancelledCount : -1)
                    + "; reforços vistos " + string.Join(",", addRoles) + " (máx " + maxAdds + "); erros: " + errors.Count);
                foreach (var e in errors.Distinct()) Debug.Log("[Etapa4_6] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        /// <summary>Salas do setor 2 (objetos do chão mais visíveis): as mesmas capturas da 4.5, em outra pasta.</summary>
        public static void CapturasSalas()
        {
            Etapa4_5.CaptureDir = Path.Combine(CaptureDir, "salas");
            Etapa4_5.Capturas();
        }

        /// <summary>
        /// Capturas do chefão 2 pelo atalho de teste (pasta temporária, vida de sobra, tempo parado só no instante da foto): de perto,
        /// o aviso de cada gesto, as barreiras em aviso e de pé, a troca de fase com o chamado na faixa.
        /// </summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura46-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, lastPoke = 0f, shotAt = -1f, phaseAt = -1f;
            bool started = false, done = false;
            int step = 0, holdFrames = 0;
            DuelistEnemy duelist = null;
            DuelistMove seenMove = DuelistMove.None;
            string pending = null;
            bool closeUp = false;
            var cam = (Transform: (Transform)null, size: 0f, pos: Vector3.zero);
            // O que fotografar, na ordem: nome do arquivo, gesto que o dispara (None = depende do passo) e a fase em que precisa estar.
            var plan = new (string file, DuelistMove move, int phase, bool close)[]
            {
                ("01_colega_de_perto", DuelistMove.Slash, 0, true),
                ("02_aviso_golpe", DuelistMove.Slash, 0, false),
                ("03_aviso_golpe_final", DuelistMove.Finisher, 0, false),
                ("04_aviso_avanco", DuelistMove.Dash, 0, false),
                ("05_aviso_recuo_com_tiro", DuelistMove.Backshot, 0, false),
                ("06_aviso_eu_seguro_aqui_e_barreira_marcada", DuelistMove.Hold, 1, false),
                ("07_barreiras_de_pe", DuelistMove.None, 1, false),
                ("08_troca_de_fase_chamado_na_faixa", DuelistMove.None, 2, false),
                ("09_fase_3_leque_de_tiros", DuelistMove.Backshot, 2, false),
            };

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_6", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 360f) { errors.Add("Tempo esgotado no passo " + step); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (!started)
                {
                    if (menu == null || frame < 3) return;
                    Persistence.FolderOverride = folder;
                    TestStart.Activate(TestStartMode.Boss2, folder);
                    menu.StartTestIfPending();
                    started = true;
                    return;
                }
                if (menu != null || director == null || player == null) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                player.Combatant.Health.Reset(100000);
                if (duelist == null)
                {
                    duelist = BossBrain.Current as DuelistEnemy;
                    if (duelist == null) return;
                    duelist.MoveStarted += move => seenMove = move;
                    var waves = Object.FindAnyObjectByType<BossWaves>();
                    if (waves != null) waves.enabled = false; // o primeiro plano é só o colega
                    cam = (Camera.main.transform, Camera.main.orthographicSize, Camera.main.transform.position);
                    lastPoke = now;
                    return;
                }
                if (step >= plan.Length) { Finish(errors); return; }

                // Foto em curso: o tempo fica parado alguns quadros e depois volta.
                if (shotAt >= 0f)
                {
                    holdFrames++;
                    if (holdFrames == 4) Capture(pending);
                    if (holdFrames < 9) return;
                    Time.timeScale = 1f;
                    if (closeUp) { cam.Transform.position = cam.pos; Camera.main.orthographicSize = cam.size; closeUp = false; }
                    shotAt = -1f;
                    step++;
                    seenMove = DuelistMove.None;
                    return;
                }

                var item = plan[step];
                if (duelist.Phase < item.phase)
                {
                    float limit = item.phase == 1 ? 0.65f : 0.32f;
                    if (duelist.Current == DuelistMove.None) { DamageBelow(duelist, limit); phaseAt = now; }
                    return;
                }
                if (item.file.StartsWith("07"))
                {
                    var bars = BossBarriers.Instance;
                    if (bars != null && bars.Raised >= 1 && bars.Alive >= 1) Freeze(item.file, false);
                    else KeepClose(player, now, ref lastPoke);
                    return;
                }
                if (item.file.StartsWith("08"))
                {
                    // O chamado nasce na troca da fase 2 para a 3: fotografa a faixa uns instantes depois dela começar.
                    var banner = Object.FindAnyObjectByType<VoiceBanner>();
                    if (banner != null && banner.LastEvent == VoiceEvent.BossCall && banner.Current != null && now - phaseAt > 1.2f) Freeze(item.file, false);
                    return;
                }
                if (seenMove == item.move && duelist.IsWindingUp) { Freeze(item.file, item.close); return; }
                if (item.move == DuelistMove.Dash && duelist.Current == DuelistMove.None && now - lastPoke > 0.5f)
                {
                    lastPoke = now + 3f;
                    Teleport(player, Etapa3_3.Farthest(duelist.transform.position));
                    return;
                }
                KeepClose(player, now, ref lastPoke);

                void Freeze(string file, bool close)
                {
                    pending = file;
                    shotAt = now;
                    holdFrames = 0;
                    Time.timeScale = 0f;
                    if (close)
                    {
                        closeUp = true;
                        // A câmera é fixa: desloca-a para o chefe ficar no centro e aproxima.
                        var c = Camera.main;
                        Vector3 f = c.transform.forward;
                        Vector3 look = c.transform.position + f * (-c.transform.position.y / f.y);
                        c.transform.position += duelist.transform.position - look;
                        c.orthographicSize = 3.2f;
                    }
                }
            }, null);

            void KeepClose(PlayerController player, float now, ref float poke)
            {
                if (duelist.Current != DuelistMove.None || duelist.IsWindingUp || now - poke < 2.2f) return;
                poke = now;
                // Rumo ao centro da arena (nunca "à frente", que pode cair atrás da porta).
                Vector3 toCenter = -duelist.transform.position; toCenter.y = 0f;
                Vector3 dir = toCenter.sqrMagnitude > 1f ? toCenter.normalized : duelist.transform.forward;
                Vector3 p = duelist.transform.position + dir * 2.4f;
                Teleport(player, UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p);
            }

            void Capture(string name)
            {
                var window = EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.position = new Rect(0, 0, 1920, 1110);
                window.Repaint();
                ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, name + ".png"));
            }

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                Debug.Log("[Capturas4_6] Capturas em " + CaptureDir + " (" + step + " de " + plan.Length + "); erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_6] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && step >= plan.Length ? 0 : 1);
            }
        }
    }
}
