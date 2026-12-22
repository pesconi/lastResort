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
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.9: chefão 3, o comandante da arca (<see cref="CommanderEnemy"/>). Aqui ficam os números (assets em <c>Dados/</c>),
    /// o molde montado em código (alto, de quepe, manco), a ligação ao setor 3, a fumaça e as capturas. O porquê de cada número
    /// está em <c>docs/decisoes.md</c>.
    /// </summary>
    public static class Etapa4_9
    {
        const string DataDir = "Assets/_Project/Dados";
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-9";

        // Nomes dos avisos (a fumaça os procura pelo nome).
        public const string StrikeWarning = "Aviso Golpe", SweepWarning = "Aviso Varredura", BeamName = "Facho",
            OrderWarning = "Aviso Ordem", PhaseWarning = "Aviso Fase";

        // ================================================================== Números

        static void BaseDefaults(EnemyTuning t)
        {
            t.maxHealth = 760;
            t.staggerTime = 0.1f;
            t.knockbackTaken = 0.1f;
            t.armoredWhileAttacking = true;
            t.moveSpeed = 2.9f;
            t.acceleration = 30f;
            t.turnSpeed = 220f; // vira devagar: passar para as costas dele é uma resposta
            t.attackRange = 2.8f;
            t.attackCooldown = 0.9f;
            t.trackFraction = 0.6f;
            t.firstAttackDelay = 1.8f;
            t.repathInterval = 0.15f;
        }

        static void WaveDefaults(BossWaveTuning w)
        {
            // A mistura do setor 3, sem Atirador. Os golpes dele já ocupam o chão: poucos vivos ao mesmo tempo.
            w.firstDelayByPhase = new[] { 8f, 6f, 5f };
            w.intervalByPhase = new[] { 22f, 19f, 16f };
            w.chasersByPhase = new[] { 1, 1, 1 };
            w.shootersByPhase = new[] { 0, 0, 0 };
            w.civiliansByPhase = new[] { 1, 1, 1 };
            w.shieldsByPhase = new int[0];
            w.guardsByPhase = new[] { 0, 0, 1 };
            w.ramsByPhase = new[] { 0, 1, 0 };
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
        /// O comandante: muito alto e estreito, ombreiras retas, quepe de aba, casaco até os tornozelos aberto atrás e uma perna
        /// dura, com tala, que aponta para fora. A silhueta não se confunde com o traje largo do chefão 1 nem com o colega baixo
        /// e inclinado.
        /// </summary>
        public static CommanderEnemy BuildCommanderTemplate(EnemyBrain chaser)
        {
            var baseTuning = Etapa3_2.LoadOrCreateTuning("AjustesChefe3Base", BaseDefaults);
            var tuning = LoadOrCreate<CommanderTuning>("AjustesChefe3", null);
            var waves = LoadOrCreate<BossWaveTuning>("AjustesOndasChefe3", WaveDefaults);
            // Vermelho sem brilho: o material dos avisos pequenos, numa área grande, estoura em branco e esconde a luta.
            var warningMat = Etapa4_4.Mat("ComandoAviso", new Color(0.62f, 0.07f, 0.05f));
            var beamMat = Etapa4_4.Mat("ComandoFacho", new Color(1f, 0.78f, 0.3f));
            var ringMat = Etapa4_4.Mat("ComandoAnel", new Color(0.5f, 0.33f, 0.04f));
            var fillMat = Etapa4_4.Mat("ComandoMiolo", new Color(1f, 0.8f, 0.2f));
            var burstMat = Etapa4_4.Mat("ComandoEstouro", new Color(1f, 0.95f, 0.75f));

            var b = Etapa4_4.NewBase(chaser, "Molde Comandante", baseTuning, 0.5f, 1f);
            Object.DestroyImmediate(b.warning); // os avisos dele são um por golpe, abaixo
            var col = b.root.GetComponent<CapsuleCollider>();
            col.height = 2.8f;
            col.center = new Vector3(0f, 1.4f, 0f);
            b.root.GetComponent<NavMeshAgent>().height = 2.9f;
            var t = b.root.transform;
            var P = PrimitiveType.Capsule;
            var C = PrimitiveType.Cube;

            var badLeg = new GameObject("Perna Ruim").transform; // gira no quadril
            badLeg.SetParent(b.pivot, false);
            badLeg.localPosition = new Vector3(0.18f, 1.3f, 0f);
            badLeg.localRotation = Quaternion.Euler(0f, 0f, 14f);
            badLeg.gameObject.layer = b.root.layer;

            var body = new List<Renderer>
            {
                Etapa3_2.Part(P, "Tronco", b.pivot, new Vector3(0f, 1.78f, 0f), new Vector3(0.52f, 0.56f, 0.34f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Sphere, "Cabeca", b.pivot, new Vector3(0f, 2.52f, 0.03f), Vector3.one * 0.4f, Vector3.zero, b.silhouette),
                Etapa3_2.Part(PrimitiveType.Cylinder, "Quepe", b.pivot, new Vector3(0f, 2.76f, 0f), new Vector3(0.52f, 0.06f, 0.52f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(C, "Aba", b.pivot, new Vector3(0f, 2.71f, 0.28f), new Vector3(0.36f, 0.04f, 0.2f), new Vector3(10f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(P, "Ombros", b.pivot, new Vector3(0f, 2.14f, 0f), new Vector3(0.24f, 0.46f, 0.24f), new Vector3(0f, 0f, 90f), b.silhouette),
                Etapa3_2.Part(C, "Ombreira E", b.pivot, new Vector3(-0.38f, 2.24f, 0f), new Vector3(0.34f, 0.1f, 0.3f), new Vector3(0f, 0f, 6f), b.silhouette),
                Etapa3_2.Part(C, "Ombreira D", b.pivot, new Vector3(0.38f, 2.24f, 0f), new Vector3(0.34f, 0.1f, 0.3f), new Vector3(0f, 0f, -6f), b.silhouette),
                Etapa3_2.Part(C, "Casaco", b.pivot, new Vector3(0f, 1.5f, -0.15f), new Vector3(0.56f, 1.2f, 0.08f), new Vector3(-3f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(C, "Aba do casaco E", b.pivot, new Vector3(-0.18f, 0.78f, -0.22f), new Vector3(0.26f, 0.9f, 0.07f), new Vector3(-7f, 0f, -5f), b.silhouette),
                Etapa3_2.Part(C, "Aba do casaco D", b.pivot, new Vector3(0.18f, 0.78f, -0.22f), new Vector3(0.26f, 0.9f, 0.07f), new Vector3(-7f, 0f, 5f), b.silhouette),
                Etapa3_2.Part(P, "Braco E", b.pivot, new Vector3(-0.46f, 1.62f, 0.04f), new Vector3(0.14f, 0.55f, 0.14f), new Vector3(0f, 0f, -5f), b.silhouette),
                Etapa3_2.Part(P, "Braco D", b.pivot, new Vector3(0.45f, 1.88f, 0.33f), new Vector3(0.14f, 0.46f, 0.14f), new Vector3(125f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(PrimitiveType.Cylinder, "Emissor", b.pivot, new Vector3(0.45f, 1.64f, 0.76f), new Vector3(0.14f, 0.24f, 0.14f), new Vector3(90f, 0f, 0f), b.silhouette),
                Etapa3_2.Part(P, "Perna Boa", b.pivot, new Vector3(-0.19f, 0.66f, 0f), new Vector3(0.2f, 0.66f, 0.2f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(P, "Canela", badLeg, new Vector3(0f, -0.66f, 0f), new Vector3(0.18f, 0.66f, 0.18f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(C, "Tala de cima", badLeg, new Vector3(0f, -0.5f, 0f), new Vector3(0.34f, 0.09f, 0.3f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(C, "Tala de baixo", badLeg, new Vector3(0f, -0.95f, 0f), new Vector3(0.32f, 0.09f, 0.28f), Vector3.zero, b.silhouette),
                Etapa3_2.Part(C, "Haste da tala", badLeg, new Vector3(0.16f, -0.72f, 0f), new Vector3(0.05f, 0.75f, 0.05f), Vector3.zero, b.silhouette),
            };
            Etapa4_4.AddEye(b, new Vector3(0.07f, 2.56f, 0.22f), 0.08f);
            Etapa3.Set(b.root.GetComponent<BodyTint>(), ("renderers", body.ToArray()));

            MeshFilter Fan(string name)
            {
                var go = new GameObject(name);
                go.transform.SetParent(t, false);
                go.layer = b.root.layer;
                var filter = go.AddComponent<MeshFilter>();
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = warningMat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                go.SetActive(false);
                return filter;
            }
            var strike = Fan(StrikeWarning);
            var sweep = Fan(SweepWarning);
            var beam = Flat(PrimitiveType.Cube, BeamName, t, Vector3.zero, Vector3.one, beamMat).transform;
            beam.gameObject.SetActive(false);

            var order = new GameObject(OrderWarning).transform; // ele levanta a ordem: coluna alta sobre a cabeça
            order.SetParent(t, false);
            Flat(PrimitiveType.Cylinder, "Anel", order, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.005f, 2f), warningMat);
            Flat(PrimitiveType.Cylinder, "Coluna", order, new Vector3(0f, 3.5f, 0f), new Vector3(0.22f, 0.55f, 0.22f), fillMat);
            order.gameObject.SetActive(false);

            var flash = new GameObject(PhaseWarning).transform;
            flash.SetParent(t, false);
            Flat(PrimitiveType.Cylinder, "Anel", flash, new Vector3(0f, 0.03f, 0f), new Vector3(3.4f, 0.005f, 3.4f), warningMat);
            Flat(PrimitiveType.Cylinder, "Coluna", flash, new Vector3(0f, 1.4f, 0f), new Vector3(1.4f, 1.4f, 1.4f), warningMat);
            flash.gameObject.SetActive(false);

            var mark = new GameObject("Marca").transform;
            mark.SetParent(t, false);
            float d = tuning.markRadius * 2f;
            Flat(PrimitiveType.Cylinder, "Anel", mark, Vector3.zero, new Vector3(d, 0.01f, d), ringMat);
            Flat(PrimitiveType.Cylinder, "Miolo", mark, new Vector3(0f, 0.012f, 0f), new Vector3(0.1f, 0.012f, 0.1f), fillMat);
            var burst = Flat(PrimitiveType.Cylinder, "Estouro", mark, new Vector3(0f, 1.1f, 0f), new Vector3(d * 0.45f, 1.1f, d * 0.45f), burstMat);
            burst.gameObject.SetActive(false);
            mark.gameObject.SetActive(false);

            var gait = b.root.AddComponent<LimpGait>();
            Etapa3.Set(gait, ("pivot", b.pivot), ("badLeg", badLeg));
            var brain = b.root.AddComponent<CommanderEnemy>();
            Etapa3.Set(brain, ("tuning", baseTuning), ("commander", tuning), ("waves", waves), ("sightBlockers", b.sight),
                ("strikeWarning", strike), ("sweepWarning", sweep), ("beam", beam), ("orderWarning", order.gameObject),
                ("phaseFlash", flash.gameObject), ("markTemplate", mark));
            AssetDatabase.SaveAssets();
            return brain;
        }

        static Renderer Flat(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var renderer = Etapa3_2.Part(type, name, parent, position, scale, Vector3.zero, material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // ================================================================== Ligação

        /// <summary>O setor 3 passa a ter o comandante por chefão (rótulo neutro e provisório na barra).</summary>
        internal static SectorDefinition Configure(SectorDefinition third, Etapa4_1.EnemyTypes types)
        {
            third.boss = types.commander;
            third.bossName = "Sombra alta (provisório)";
            EditorUtility.SetDirty(third);
            return third;
        }

        // ================================================================== Fumaça

        static void Teleport(PlayerController player, Vector3 point) => Etapa3_4.Teleport(player, point);

        internal static void DamageBelow(BossBrain boss, float threshold)
        {
            var health = boss.Combatant.Health;
            int damage = health.Current - (Mathf.FloorToInt(health.Max * threshold) - 1);
            if (damage > 0) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, damage, Vector3.forward, 0f));
        }

        static bool On(Transform root, string name)
        {
            var node = root.Find(name);
            return node != null && node.gameObject.activeSelf;
        }

        /// <summary>Ponto da malha a <paramref name="distance"/> do chefão, rumo ao centro da arena (nunca atrás da porta).</summary>
        internal static Vector3 SpotNear(Transform boss, float distance)
        {
            Vector3 toCenter = new Vector3(0f, 0f, -1f) - boss.position;
            toCenter.y = 0f;
            Vector3 way = toCenter.sqrMagnitude > 1f ? toCenter.normalized : Vector3.back;
            for (int k = 0; k < 12; k++)
            {
                Vector3 want = boss.position + Quaternion.Euler(0f, (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 30f, 0f) * way * distance;
                if (!NavMesh.SamplePosition(want, out var hit, 0.6f, NavMesh.AllAreas)) continue;
                if (Physics.Linecast(boss.position + Vector3.up, hit.position + Vector3.up, 1, QueryTriggerInteraction.Ignore)) continue;
                return hit.position;
            }
            return NavMesh.SamplePosition(boss.position + way * distance, out var any, 3f, NavMesh.AllAreas) ? any.position : boss.position;
        }

        /// <summary>
        /// Sem -quit. Atalho direto na arena do chefão 3, jogador curado a cada quadro: aviso aceso em cada golpe e nenhum dano durante
        /// ele, os três golpes acertam quem fica na área, nenhuma marca explode antes da hora, as 3 fases (chamado na faixa em cada troca),
        /// a varredura volta na fase 3, reforços do setor 3 sem Atirador, lampejos de rosto, ele fora do vão da porta, e depois da vitória a
        /// porta leva ao corredor e o jogador chega diante da esposa (memória 21).
        /// </summary>
        public static void SmokeTest() => Fight(false, null, null);

        /// <summary>A mesma luta, com o jogo normal ou com o visual novo; <paramref name="look"/> confere a cada quadro e <paramref name="end"/> no fim.</summary>
        internal static void Fight(bool art, System.Action<CommanderEnemy, List<string>> look, System.Action<List<string>> end)
        {
            const float Timeout = 420f, PhaseLimit = 90f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-9-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, phaseStart = 0f, lastPoke = 0f, killedAt = -1f;
            bool done = false, started = false, initDone = false, near = true;
            int stage = 0; // 0,1,2 = fase em curso; 3 = vencido; 4 = porta; 5 = corredor
            int phaseCalls = 0, hitsInWarning = 0, strikeHits = 0, sweepHits = 0, orderHits = 0, maxAdds = 0, faces = 0, marks = 0, early = 0, returns = 0;
            float maxBossZ = -99f;
            bool calledOnBanner = false, sawCut = false;
            var moves = new[] { new HashSet<CommanderMove>(), new HashSet<CommanderMove>(), new HashSet<CommanderMove>() };
            var addNames = new HashSet<string>();
            var missing = new HashSet<string>();
            CommanderEnemy commander = null;
            System.Action<BossBrain, int> onPhase = (boss, phase) => phaseCalls++;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_9", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado (etapa " + stage + ")"); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (!started)
                {
                    if (menu == null || frame < 3) return;
                    Persistence.FolderOverride = folder;
                    TestStart.Activate(TestStartMode.Boss3, folder, art: art);
                    menu.StartTestIfPending();
                    started = true;
                    return;
                }
                if (menu != null || director == null || player == null) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing)
                {
                    if (stage == 5 && memory.CurrentNumber == StoryProgress.WifeMemory) { Finish(errors); return; } // chegou à esposa
                    memory.Skip();
                    return;
                }
                player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);

                if (stage == 4)
                {
                    if (!RunState.InFinal || !director.IsFinal) return;
                    var final = Object.FindAnyObjectByType<FinalScene>();
                    if (final == null || !final.Active) return;
                    Teleport(player, final.Room.Wife.position - Vector3.forward * 3.5f);
                    stage = 5;
                    return;
                }
                if (stage == 5) return;

                if (!initDone)
                {
                    commander = BossBrain.Current as CommanderEnemy;
                    if (commander == null) return;
                    initDone = true;
                    if (RunState.Sector != 3 || !RunState.IsBossRoom) errors.Add("O atalho não caiu na arena do chefão 3");
                    if (director.Sector.bossName.ToLowerInvariant().Contains("comandante")) errors.Add("A barra revela quem ele é: " + director.Sector.bossName);
                    if (Object.FindAnyObjectByType<BossHud>() == null) errors.Add("Sem barra do chefão");
                    if (Object.FindObjectsByType<FloorTrap>(FindObjectsSortMode.None).Length > 0) errors.Add("O chefão 3 não tem placas");
                    if (commander.Combatant.Health.Max != 760) errors.Add("Vida do comandante: " + commander.Combatant.Health.Max);
                    BossBrain.PhaseStarted += onPhase;
                    var boss = commander;
                    commander.MoveStarted += move =>
                    {
                        if (stage > 2) return;
                        moves[stage].Add(move);
                        var t = boss.transform;
                        bool ok = move switch
                        {
                            CommanderMove.Strike => On(t, StrikeWarning),
                            CommanderMove.Sweep => On(t, SweepWarning) && On(t, BeamName),
                            CommanderMove.Order => On(t, OrderWarning),
                            _ => On(t, PhaseWarning),
                        };
                        if (!ok) missing.Add(move.ToString());
                        if (move == CommanderMove.Sweep && boss.LastSweepReachMin < boss.Tuning.sweepRadius - 0.1f) sawCut = true;
                    };
                    Combatant.AnyHit += (target, result) =>
                    {
                        if (target != player.Combatant || result.damageDealt <= 0 || result.hit.source == null || !result.hit.source.StartsWith(boss.name)) return;
                        if (result.hit.source.EndsWith("(ordem de fogo)")) { orderHits++; return; }
                        if (boss != null && boss.IsWarning) hitsInWarning++;
                        if (result.hit.source.EndsWith("(varredura)")) sweepHits++;
                        else strikeHits++;
                    };
                    phaseStart = now;
                    return;
                }

                if (commander != null)
                {
                    look?.Invoke(commander, errors);
                    maxBossZ = Mathf.Max(maxBossZ, commander.transform.position.z);
                    faces = Mathf.Max(faces, commander.FaceFlashes);
                    marks = Mathf.Max(marks, commander.MarksDropped);
                    early = Mathf.Max(early, commander.MarksEarly);
                    returns = Mathf.Max(returns, commander.ReturnSweeps);
                }
                var banner = Object.FindAnyObjectByType<VoiceBanner>();
                if (banner != null && banner.LastEvent == VoiceEvent.BossCall && banner.Current != null && banner.Current.voiceEvent == VoiceEvent.BossCall)
                {
                    calledOnBanner = true;
                    if (ProtagonistName.Fill(banner.Current.text).Contains(ProtagonistName.Token)) errors.Add("Chamado sem nome coberto: " + banner.Current.text);
                }

                var adds = Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None).Where(e => e != commander && !e.Combatant.IsDead).ToArray();
                foreach (var a in adds) addNames.Add(DeathCauseName.Clean(a.name));
                maxAdds = Mathf.Max(maxAdds, adds.Length);

                if (stage == 3)
                {
                    if (killedAt < 0f) { killedAt = now; return; }
                    if (now - killedAt > 1f && GameObject.Find("Marca(Clone)") != null) errors.Add("Marca no chão depois da morte do chefão");
                    if (director.Status != RoomDirector.Outcome.Cleared || now - killedAt < 1.3f) return;
                    if (adds.Length > 0) errors.Add("Reforços sobraram depois da vitória: " + adds.Length);
                    if (!director.Exit.IsOpen) { errors.Add("A porta do corredor não abriu"); Finish(errors); return; }
                    Teleport(player, director.Exit.PassPoint);
                    stage = 4;
                    return;
                }

                // O jogador vai para onde está o que falta ver: colado até o golpe de perto acertar, no meio do leque até a
                // varredura acertar, e depois alternando. Alternar desde o começo, no ritmo dos gestos, pode cair sempre com a
                // ordem de fogo pronta na vez de colar (a pausa dela é quase um ciclo ordem + varredura) e o golpe nunca sair.
                if (commander.Current == CommanderMove.None && now - lastPoke > 2.6f)
                {
                    lastPoke = now;
                    if (!moves[stage].Contains(CommanderMove.Strike) || (stage == 0 && strikeHits == 0)) near = true;
                    else if (!moves[stage].Contains(CommanderMove.Sweep) || (stage == 0 && sweepHits == 0)) near = false;
                    else near = !near;
                    Teleport(player, SpotNear(commander.transform, near ? 1.8f : 4.5f));
                }

                var need = new[] { CommanderMove.Strike, CommanderMove.Sweep, CommanderMove.Order };
                bool have = need.All(moves[stage].Contains);
                if (stage == 0 && (strikeHits == 0 || sweepHits == 0 || orderHits == 0 || faces == 0)) have = false;
                if (stage == 2 && (returns < 1 || addNames.Count < 2)) have = false;
                bool timeout = now - phaseStart > PhaseLimit;
                if (!have && !timeout) return;
                if (!have) errors.Add("Fase " + (stage + 1) + " incompleta em " + PhaseLimit + " s: viu " + string.Join(",", moves[stage])
                    + "; acertos perto/varredura/ordem " + strikeHits + "/" + sweepHits + "/" + orderHits + "; voltas " + returns);
                if (commander.Current == CommanderMove.Order || commander.MarksAlive > 0) return; // deixa as marcas resolverem antes de trocar
                if (stage < 2)
                {
                    DamageBelow(commander, stage == 0 ? 0.65f : 0.32f);
                    stage++;
                    phaseStart = now;
                }
                else
                {
                    commander.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                    stage = 3;
                }
            }, errors => { });

            void Finish(List<string> errors)
            {
                done = true;
                BossBrain.PhaseStarted -= onPhase;
                Time.timeScale = 1f;
                end?.Invoke(errors);
                if (stage != 5) errors.Add("Não chegou à esposa (etapa " + stage + ")");
                if (phaseCalls != 2) errors.Add("O chamado devia sair em 2 trocas de fase, saiu em " + phaseCalls);
                if (!calledOnBanner) errors.Add("O chamado não apareceu na faixa");
                if (missing.Count > 0) errors.Add("Golpes sem aviso: " + string.Join(", ", missing));
                if (hitsInWarning > 0) errors.Add("Dano durante o aviso: " + hitsInWarning);
                if (early > 0) errors.Add("Marcas que explodiram cedo: " + early);
                if (faces == 0) errors.Add("Nenhum lampejo de rosto");
                if (maxBossZ > 7.75f) errors.Add("O comandante entrou no vão da porta (z " + maxBossZ.ToString("F2") + ")");
                if (addNames.Contains("Atirador")) errors.Add("Atirador entre os reforços do setor 3");
                if (maxAdds > 3) errors.Add("Reforços demais vivos: " + maxAdds);
                Debug.Log("[Etapa4_9] Golpes: " + string.Join(" | ", moves.Select(m => string.Join(",", m))) + "; acertos perto/varredura/ordem "
                    + strikeHits + "/" + sweepHits + "/" + orderHits + "; marcas " + marks + "; voltas " + returns + "; lampejos " + faces
                    + "; leque cortado por obstáculo " + sawCut + "; z máx " + maxBossZ.ToString("F2") + "; reforços " + string.Join(",", addNames)
                    + " (máx " + maxAdds + "); erros: " + errors.Count);
                foreach (var e in errors.Distinct()) Debug.Log("[Etapa4_9] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        /// <summary>Capturas da cena final (as mesmas da 4.3) na pasta desta fatia.</summary>
        public static void CapturasFinal()
        {
            Etapa4_3.CaptureDir = Path.Combine(CaptureDir, "final");
            Etapa4_3.Capturas();
        }

        /// <summary>
        /// Capturas do chefão 3 pelo atalho (pasta temporária, vida de sobra, tempo parado só no instante da foto): de perto, andando,
        /// o aviso e o golpe de cada ataque, as marcas, a abertura, o chamado, o lampejo do rosto.
        /// </summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura49-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, lastPoke = 0f, stepAt = -1f, shotAt = -1f;
            bool started = false, done = false, close = false;
            int step = 0, holdFrames = 0;
            CommanderEnemy boss = null;
            string pending = null;
            Vector3 camHome = Vector3.zero;
            float camSize = 0f;
            var plan = new (string file, int phase)[]
            {
                ("01_comandante_de_perto", 0), ("02_andando_mancando", 0), ("03_aviso_golpe_de_perto", 0), ("04_aviso_varredura", 0),
                ("05_varredura_girando", 0), ("06_abertura_curvado", 0), ("07_aviso_ordem", 0), ("08_marcas_no_chao", 0),
                ("09_lampejo_do_rosto", 0), ("10_chamado_na_faixa", 1), ("11_varredura_fase_3_leque_maior", 2), ("12_reforcos_fase_3", 2),
            };

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_9", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 360f)
                {
                    errors.Add("Tempo esgotado no passo " + step + (boss == null ? "" : ": gesto " + boss.Current + ", aviso " + boss.IsWarning
                        + ", fase " + boss.Phase + ", distância " + (boss != null ? Vector3.Distance(Object.FindAnyObjectByType<PlayerController>().transform.position, boss.transform.position) : -1f)
                        + ", tempo " + Time.timeScale + ", varreduras " + boss.Sweeps + ", chefe em " + boss.transform.position));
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
                    TestStart.Activate(TestStartMode.Boss3, folder);
                    menu.StartTestIfPending();
                    started = true;
                    return;
                }
                if (menu != null || director == null || player == null) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                player.Combatant.Health.Reset(100000);
                if (boss == null)
                {
                    boss = BossBrain.Current as CommanderEnemy;
                    if (boss == null) return;
                    var waves = Object.FindAnyObjectByType<BossWaves>();
                    if (waves != null) waves.enabled = false; // os primeiros planos são só do comandante
                    camHome = Camera.main.transform.position;
                    camSize = Camera.main.orthographicSize;
                    lastPoke = stepAt = now;
                    return;
                }
                if (shotAt >= 0f)
                {
                    holdFrames++;
                    if (holdFrames == 4) Capture(pending);
                    if (holdFrames < 9) return;
                    Time.timeScale = 1f;
                    if (close) { Camera.main.transform.position = camHome; Camera.main.orthographicSize = camSize; close = false; }
                    shotAt = -1f;
                    step++;
                    stepAt = now;
                    return;
                }
                if (step >= plan.Length) { if (now - stepAt > 1f) Finish(errors); return; }

                var (file, phase) = plan[step];
                if (boss.Phase < phase)
                {
                    if (boss.Current == CommanderMove.None) DamageBelow(boss, phase == 1 ? 0.65f : 0.32f);
                    stepAt = now;
                    return;
                }
                switch (step)
                {
                    case 0: if (now - stepAt > 0.6f) Freeze(file, 3.2f); return;
                    case 1:
                        Vector3 home = boss.transform.position;
                        if (boss.Current != CommanderMove.None) return;
                        if (Vector3.Distance(player.transform.position, home) < 5.5f) Teleport(player, Etapa3_3.Farthest(home));
                        else if (now - stepAt > 0.9f) Freeze(file, 3.2f);
                        return;
                    case 2:
                        if (boss.IsWarning && boss.Current == CommanderMove.Strike) Freeze(file, 0f);
                        else Keep(player, now, 1.8f);
                        return;
                    case 3:
                        if (boss.IsWarning && boss.Current == CommanderMove.Sweep) Freeze(file, 0f);
                        else Keep(player, now, 4.5f);
                        return;
                    case 4:
                        if (boss.Current == CommanderMove.Sweep && !boss.IsWarning && !boss.IsOpen) { if (now - stepAt > 0.5f) Freeze(file, 0f); }
                        else { stepAt = now; Keep(player, now, 4.5f); }
                        return;
                    case 5:
                        if (boss.IsOpen && boss.Current != CommanderMove.Strike) { if (now - stepAt > 0.5f) Freeze(file, 3.6f); }
                        else { stepAt = now; Keep(player, now, 4.5f); }
                        return;
                    case 6:
                        if (boss.IsWarning && boss.Current == CommanderMove.Order) Freeze(file, 0f);
                        else Keep(player, now, 4f);
                        return;
                    case 7:
                        if (boss.MarksAlive >= 2) Freeze(file, 0f);
                        else if (boss.Current == CommanderMove.None) Keep(player, now, 4f);
                        else if (boss.Current == CommanderMove.Order && now - lastPoke > 0.4f)
                        {
                            lastPoke = now; // anda de lado enquanto as marcas caem: ficam separadas no chão
                            Teleport(player, SpotNear(boss.transform, 2.5f + 1.5f * (boss.MarksDropped % 3)));
                        }
                        return;
                    case 8: if (boss.FaceShowing) Freeze(file, 2.4f); return;
                    case 9:
                        var banner = Object.FindAnyObjectByType<VoiceBanner>();
                        if (banner != null && banner.LastEvent == VoiceEvent.BossCall && now - stepAt > 1.2f) Freeze(file, 0f);
                        return;
                    case 10:
                        if (boss.IsWarning && boss.Current == CommanderMove.Sweep) Freeze(file, 0f);
                        else Keep(player, now, 4.5f);
                        return;
                    default:
                        var reinforcements = Object.FindAnyObjectByType<BossWaves>(FindObjectsInactive.Include);
                        if (reinforcements != null && !reinforcements.enabled) { reinforcements.enabled = true; stepAt = now; }
                        if (reinforcements != null && reinforcements.Alive >= 2 && now - stepAt > 2f) { Freeze(file, 0f); return; }
                        Keep(player, now, 4f);
                        return;
                }

                void Freeze(string name, float size)
                {
                    pending = name;
                    shotAt = now;
                    holdFrames = 0;
                    Time.timeScale = 0f;
                    if (size <= 0f) return;
                    close = true;
                    // A câmera é fixa: desloca-a para o chefe ficar no centro e aproxima.
                    var c = Camera.main;
                    Vector3 f = c.transform.forward;
                    Vector3 look = c.transform.position + f * (-c.transform.position.y / f.y);
                    c.transform.position += boss.transform.position + Vector3.up * 1.4f - look;
                    c.orthographicSize = size;
                }
            }, null);

            void Keep(PlayerController player, float now, float distance)
            {
                if (boss.Current != CommanderMove.None || now - lastPoke < 1.6f) return;
                lastPoke = now;
                Teleport(player, SpotNear(boss.transform, distance));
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
                Debug.Log("[Capturas4_9] Capturas em " + CaptureDir + " (" + step + " de " + plan.Length + "); erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_9] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && step >= plan.Length ? 0 : 1);
            }
        }
    }
}
