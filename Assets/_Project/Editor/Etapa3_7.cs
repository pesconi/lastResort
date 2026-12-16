using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.7a (ajuste do setor 1 depois do primeiro teste externo): objetivo claro na cápsula (porta com luz
    /// pulsante, seta no chão e fala da Voz) e chefão 1 mais forte só com o que já existe (reforços por fase pelos
    /// pontos da arena, tiro de longe na fase 1, rajada maior nas fases seguintes; sem armadilhas, ver D-4a).
    /// Os números ficam em <c>Dados/AjustesOndasChefe</c> e <c>Dados/AjustesChefe</c>.
    /// </summary>
    public static class Etapa3_7
    {
        const string DataDir = "Assets/_Project/Dados";
        const string WaveTuningPath = DataDir + "/AjustesOndasChefe.asset";
        const string BossTuningPath = DataDir + "/AjustesChefe.asset";

        /// <summary>Cria (se faltar) os números das ondas e põe o chefe existente nos números novos de tiro.</summary>
        public static BossWaveTuning EnsureAssets()
        {
            var waves = AssetDatabase.LoadAssetAtPath<BossWaveTuning>(WaveTuningPath);
            if (waves == null)
            {
                waves = ScriptableObject.CreateInstance<BossWaveTuning>();
                AssetDatabase.CreateAsset(waves, WaveTuningPath);
            }
            var boss = AssetDatabase.LoadAssetAtPath<BossTuning>(BossTuningPath);
            if (boss != null)
            {
                // O asset do chefe já existia (3.3): LoadOrCreate nunca sobrescreve, então os números novos entram aqui.
                var so = new SerializedObject(boss);
                so.FindProperty("burstFromPhase").intValue = 0;
                var counts = so.FindProperty("burstCountByPhase");
                counts.arraySize = 3;
                counts.GetArrayElementAtIndex(0).intValue = 1;
                counts.GetArrayElementAtIndex(1).intValue = 3;
                counts.GetArrayElementAtIndex(2).intValue = 5;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(boss);
            }
            AssetDatabase.SaveAssets();
            return waves;
        }

        /// <summary>Liga na cena do setor a seta, a luz pulsante e as ondas do chefão. Chamado por <see cref="Etapa3.CreateScene"/>.</summary>
        public static void Wire(GameObject sala, RoomLayout capsuleLayout, RoomExit exit, PlayerController player)
        {
            var tuning = EnsureAssets();
            var loader = sala.GetComponent<RoomLoader>();
            Etapa3.Set(sala.AddComponent<BossWaves>(), ("tuning", tuning), ("loader", loader), ("player", player));

            var cold = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materiais/Estilo/FaixaFria.mat");
            var arrow = BuildArrow(capsuleLayout.transform, cold);
            var doorLight = exit.transform.Find("Aberta/Luz Porta");
            var banner = sala.GetComponent<VoiceBanner>();
            Etapa3.Set(sala.AddComponent<ObjectiveBeacon>(), ("exit", exit), ("player", player.transform), ("voice", banner),
                ("arrow", arrow), ("doorLight", doorLight != null ? doorLight.GetComponent<Light>() : null));
        }

        /// <summary>Chevrons frios no chão, da cápsula até a porta, todos apontando para o norte (a porta).</summary>
        static Transform BuildArrow(Transform parent, Material cold)
        {
            var root = new GameObject("Seta Objetivo").transform;
            root.SetParent(parent, false);
            for (float z = -3.2f; z <= 6.4f; z += 1.6f)
            {
                var chevron = new GameObject("Chevron").transform;
                chevron.SetParent(root, false);
                chevron.localPosition = new Vector3(0f, 0.03f, z);
                foreach (float side in new[] { -1f, 1f })
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = side < 0 ? "Asa E" : "Asa D";
                    Object.DestroyImmediate(bar.GetComponent<Collider>());
                    bar.transform.SetParent(chevron, false);
                    bar.transform.localPosition = new Vector3(0.45f * side, 0f, -0.3f);
                    bar.transform.localRotation = Quaternion.Euler(0f, -40f * side, 0f);
                    bar.transform.localScale = new Vector3(1.0f, 0.02f, 0.16f);
                    if (cold != null) bar.GetComponent<Renderer>().sharedMaterial = cold;
                }
            }
            return root;
        }

        [MenuItem("LastResort/Etapa 3.7a - Ajustar assets e recriar cena")]
        public static void CreateAll() => Etapa3_5.CreateAll();

        // ================================================================== Fumaça

        /// <summary>
        /// Cápsula: seta, luz e fala aparecem e somem ao chegar na porta. Chefão: reforços em cada fase, nunca acima do
        /// limite de vivos, rajada desde a fase 1, e nenhum reforço depois da morte do chefe.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 300f, StepTimeout = 90f;
            int step = 0, capsuleStep = 0;
            float start = -1f, roomStart = 0f, stepStart = 0f, capsuleStart = 0f, deadAt = 0f;
            bool done = false;
            int spawnedAtDeath = 0;
            RoomDirector seen = null, left = null;
            var burstPhases = new HashSet<int>();
            BossEnemy.Move lastMove = BossEnemy.Move.None;
            var waveTuning = AssetDatabase.LoadAssetAtPath<BossWaveTuning>(WaveTuningPath);
            var bossTuning = AssetDatabase.LoadAssetAtPath<BossTuning>(BossTuningPath);

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa3_7", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { Fail("Tempo esgotado no passo " + step + " (sala " + RunState.Index + ")"); return; }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null || director == left) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) memory.Skip();
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) upgrades.Choose(0);

                bool fresh = director != seen;
                if (fresh) { seen = director; roomStart = now; }
                float inRoom = now - roomStart;
                if (!player.IsDead && player.Combatant.Health.Current < player.Combatant.Health.Max)
                    player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);

                // Passo 0: cápsula (objetivo) e travessia das salas até a do chefão.
                if (step == 0)
                {
                    if (fresh && RunState.IsBossRoom) { step = 1; stepStart = now; return; }
                    if (fresh) { if (RunState.Index == 0) capsuleStart = now; return; }
                    if (inRoom < 0.5f) return;
                    if (RunState.Index == 0)
                    {
                        var beacon = Object.FindAnyObjectByType<ObjectiveBeacon>();
                        if (beacon == null) { Fail("Sem objetivo (ObjectiveBeacon) na cápsula"); return; }
                        if (capsuleStep == 0)
                        {
                            if (!beacon.IsShowing) { Fail("A seta e a luz da porta não ligaram na cápsula"); return; }
                            var door = director.Exit.transform.Find("Aberta/Luz Porta");
                            if (door == null || !door.GetComponent<Light>().enabled) { Fail("Porta da cápsula sem luz"); return; }
                            if (!beacon.Hinted)
                            {
                                if (now - capsuleStart > 30f) Fail("A Voz não mandou ir à porta");
                                return;
                            }
                            Etapa3_3.Teleport(player, director.Exit.PassPoint + Vector3.back * 2.2f);
                            capsuleStep = 1;
                            return;
                        }
                        if (capsuleStep == 1)
                        {
                            if (!beacon.Arrived || beacon.IsShowing) { Fail("O objetivo não sumiu ao chegar perto da porta"); return; }
                            var banner = Object.FindAnyObjectByType<VoiceBanner>();
                            if (banner != null && banner.Current != null && banner.Current.voiceEvent == VoiceEvent.Objective)
                                { Fail("A fala da porta continuou na tela depois de chegar"); return; }
                            capsuleStep = 2;
                        }
                    }
                    else Etapa3_3.KillAll();
                    bool canLeave = RunState.Index == 0
                                    || director.Status == RoomDirector.Outcome.Cleared && inRoom > 1f && (upgrades == null || !upgrades.IsShowing);
                    if (canLeave)
                    {
                        left = director;
                        Etapa3_3.Teleport(player, director.Exit.PassPoint);
                    }
                    return;
                }

                var boss = BossEnemy.Active;
                var waves = Object.FindAnyObjectByType<BossWaves>();
                if (waves == null) { Fail("Sem BossWaves na cena"); return; }
                if (waves.Alive > 5) { Fail("Reforços vivos acima do limite: " + waves.Alive); return; }
                if (step >= 1 && step <= 3)
                {
                    if (boss == null) { Fail("Sem chefão vivo (passo " + step + ")"); return; }
                    if (boss.Current != lastMove)
                    {
                        lastMove = boss.Current;
                        if (lastMove == BossEnemy.Move.Burst) burstPhases.Add(boss.Phase);
                    }
                    if (now - stepStart > StepTimeout)
                    {
                        Fail("Passo " + step + " parado: fase " + (boss.Phase + 1) + ", ondas " + waves.TotalSpawned + ", rajadas nas fases " + string.Join(",", burstPhases));
                        return;
                    }
                    // Fica longe para o chefão preferir os tiros.
                    if (boss.Current == BossEnemy.Move.None && Etapa3_3.Flat(player.transform.position - boss.transform.position) < 6f)
                        Etapa3_3.Teleport(player, Etapa3_3.Farthest(boss.transform.position));
                }

                // Passos 1 a 3: uma fase cada. Em cada uma, reforços entram e há rajada; só então a vida desce ao limiar.
                if (step >= 1 && step <= 3)
                {
                    int phase = step - 1;
                    if (boss.Phase < phase) return;
                    if (boss.Phase > phase) { Fail("O chefão pulou a fase " + (phase + 1)); return; }
                    if (waves.SpawnedInPhase(phase) == 0 || !burstPhases.Contains(phase)) return;
                    if (boss.Current != BossEnemy.Move.None) return;
                    if (phase == 2 && waves.MaxAliveSeen > waveTuning.maxAliveByPhase[2]) { Fail("Vivos acima do limite da fase 3"); return; }
                    if (phase < 2)
                    {
                        Etapa3_3.DamageBelow(boss, boss.Threshold(phase));
                        step++;
                        stepStart = now;
                        return;
                    }
                    Debug.Log("[Etapa3_7] Reforços: " + waves.TotalSpawned + " no total, no máximo " + waves.MaxAliveSeen + " vivos; rajadas nas fases " + string.Join(",", burstPhases));
                    spawnedAtDeath = waves.TotalSpawned;
                    boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                    if (!boss.Combatant.IsDead) { Fail("O chefão não morreu"); return; }
                    deadAt = now;
                    step = 4;
                    return;
                }

                // Passo 4: chefe morto → reforços somem, nenhum novo entra, sala limpa, porta aberta.
                if (step == 4)
                {
                    if (now - deadAt < 2.5f) return;
                    int living = 0;
                    foreach (var e in Object.FindObjectsByType<EnemyBrain>())
                        if (e.gameObject.activeInHierarchy && !e.Combatant.IsDead) living++;
                    if (living != 0 || waves.Alive != 0) { Fail("Sobraram " + living + " inimigos vivos depois da morte do chefe"); return; }
                    if (waves.TotalSpawned != spawnedAtDeath) { Fail("Entraram reforços depois da morte do chefe"); return; }
                    if (director.Status != RoomDirector.Outcome.Cleared) { Fail("Sala do chefão não ficou limpa: " + director.Status); return; }
                    if (!director.Exit.IsOpen) { Fail("A porta não abriu depois do chefão"); return; }
                    Etapa3_3.Teleport(player, director.Exit.PassPoint);
                    step = 5;
                    stepStart = now;
                    return;
                }

                // Passo 5: o setor termina como antes.
                if (step == 5)
                {
                    var end = Object.FindAnyObjectByType<SectorEndScreen>();
                    if (end != null && end.IsShowing) { Finish(errors); return; }
                    if (now - stepStart > 15f) Fail("A tela de fim do setor não abriu");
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
                Debug.Log("[Etapa3_7] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_7] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
