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
    /// Fatia 3.7d: chefão 1 com formações de projéteis (leque, anel, linhas cruzadas, cortina com brecha) que crescem por
    /// fase, aviso no chão que mostra exatamente o que sai (uma linha por disparo), teto de projéteis vivos no pool e
    /// placas de armadilha na sala do chefão. Números em <c>Dados/AjustesPadroesChefe</c> e <c>Dados/AjustesArmadilhas</c>.
    /// </summary>
    public static class Etapa3_7d
    {
        const string DataDir = "Assets/_Project/Dados";
        const string PatternPath = DataDir + "/AjustesPadroesChefe.asset";
        const string TrapPath = DataDir + "/AjustesArmadilhas.asset";
        const string TrapMaterialPath = "Assets/_Project/Materiais/Armadilha.mat";

        /// <summary>Pré-aquecimento e teto do pool da cena (formações densas + atiradores).</summary>
        const int PoolPrewarm = 48, PoolMaxLive = 140;

        /// <summary>Onde ficam as placas na sala do chefão (fora dos pontos de entrada dos reforços e dos pilares).</summary>
        static readonly Vector3[] PlatePositions =
        {
            new Vector3(-2.5f, 0f, -1.5f), new Vector3(2.5f, 0f, -1.5f), new Vector3(0f, 0f, 2f),
            new Vector3(-3f, 0f, 4.2f), new Vector3(3f, 0f, 4.2f),
        };

        public static (BossPatternTuning patterns, TrapTuning traps) EnsureAssets()
        {
            var patterns = AssetDatabase.LoadAssetAtPath<BossPatternTuning>(PatternPath);
            if (patterns == null)
            {
                patterns = ScriptableObject.CreateInstance<BossPatternTuning>();
                AssetDatabase.CreateAsset(patterns, PatternPath);
            }
            var traps = AssetDatabase.LoadAssetAtPath<TrapTuning>(TrapPath);
            if (traps == null)
            {
                traps = ScriptableObject.CreateInstance<TrapTuning>();
                AssetDatabase.CreateAsset(traps, TrapPath);
            }
            AssetDatabase.SaveAssets();
            return (patterns, traps);
        }

        static Material TrapMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(TrapMaterialPath);
            if (mat != null) return mat;
            var reference = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materiais/Chao.mat");
            mat = new Material(reference != null ? reference.shader : Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.25f, 0.22f, 0.2f));
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            mat.SetColor("_EmissionColor", Color.black);
            AssetDatabase.CreateAsset(mat, TrapMaterialPath);
            return mat;
        }

        /// <summary>
        /// Liga as formações no molde do chefe (uma linha de aviso como molde, as outras duas do leque fixo saem), sobe o
        /// teto do pool. Chamado por <see cref="Etapa3.CreateScene"/>.
        /// </summary>
        public static void Wire(BossEnemy boss)
        {
            var patterns = EnsureAssets().Item1;

            var burst = boss.transform.Find("Aviso Rajada");
            var ray = burst != null ? burst.Find("Leque 1") : null;
            if (ray == null) Debug.LogError("[Etapa3_7d] Linha de aviso 'Aviso Rajada/Leque 1' não encontrada no molde do chefe");
            for (int i = 2; burst != null && i <= 3; i++)
            {
                var extra = burst.Find("Leque " + i);
                if (extra != null) Object.DestroyImmediate(extra.gameObject);
            }
            if (ray != null) ray.name = "Linha";
            var so = new SerializedObject(boss);
            so.FindProperty("patterns").objectReferenceValue = patterns;
            so.FindProperty("burstRay").objectReferenceValue = ray;
            var pool = so.FindProperty("projectiles").objectReferenceValue as ProjectilePool;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (pool != null)
            {
                var poolSo = new SerializedObject(pool);
                poolSo.FindProperty("prewarm").intValue = PoolPrewarm;
                poolSo.FindProperty("maxLive").intValue = PoolMaxLive;
                poolSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else Debug.LogError("[Etapa3_7d] Chefe sem pool de projéteis");

        }

        /// <summary>Põe as placas numa sala de chefão.</summary>
        internal static void BuildTraps(RoomLayout bossLayout)
        {
            var traps = EnsureAssets().Item2;
            var mat = TrapMaterial();
            var root = new GameObject("Armadilhas").transform;
            root.SetParent(bossLayout.transform, false);
            for (int i = 0; i < PlatePositions.Length; i++)
            {
                var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate.name = "Placa " + (i + 1);
                Object.DestroyImmediate(plate.GetComponent<Collider>());
                plate.transform.SetParent(root, false);
                plate.transform.localPosition = PlatePositions[i] + Vector3.up * 0.015f;
                plate.transform.localScale = new Vector3(traps.plateSize, 0.02f, traps.plateSize);
                var renderer = plate.GetComponent<Renderer>();
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var trap = plate.AddComponent<FloorTrap>();
                var trapSo = new SerializedObject(trap);
                trapSo.FindProperty("tuning").objectReferenceValue = traps;
                trapSo.FindProperty("index").intValue = i;
                trapSo.FindProperty("plate").objectReferenceValue = renderer;
                trapSo.FindProperty("targets").intValue = 1 << 8;
                trapSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        [MenuItem("LastResort/Etapa 3.7d - Ajustar assets e recriar cena")]
        public static void CreateAll() => Etapa3_5.CreateAll();

        // ================================================================== Fumaça

        /// <summary>
        /// Chefão nas 3 fases: todas as formações de cada fase saem, o aviso bate com o tiro em toda formação, nenhuma
        /// formação sai sem brecha e o pool nunca passa do teto. Armadilha: uma placa avisa e depois fere o jogador em cima.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 360f, StepTimeout = 120f;
            int step = 0, trapStep = 0, trapTries = 0, lastVolleys = 0;
            float start = -1f, roomStart = 0f, stepStart = 0f, deadAt = 0f;
            bool done = false, staticChecked = false;
            RoomDirector seen = null, left = null;
            FloorTrap trapTarget = null;
            int trapWarningsBefore = 0;
            var firedKinds = new HashSet<(int phase, int index)>();
            var shotsByPhase = new int[3];
            int[] cursorByPhase = new int[3];
            var patterns = AssetDatabase.LoadAssetAtPath<BossPatternTuning>(PatternPath);
            var bossTuning = AssetDatabase.LoadAssetAtPath<BossTuning>("Assets/_Project/Dados/AjustesChefe.asset");

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa3_7d", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { Fail("Tempo esgotado no passo " + step + " (sala " + RunState.Index + ")"); return; }

                if (!staticChecked)
                {
                    staticChecked = true;
                    if (patterns == null || bossTuning == null) { Fail("Assets de padrões ou do chefe ausentes"); return; }
                    string problem = CheckAllPatterns(patterns, bossTuning.burst.radius);
                    if (problem != null) { Fail(problem); return; }
                }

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
                if (player.IsDead) { Fail("O jogador morreu (passo " + step + ")"); return; }

                // Passo 0: atravessa as salas até a do chefão. Nas salas comuns, nenhuma placa pode existir.
                if (step == 0)
                {
                    if (fresh && RunState.IsBossRoom) { step = 1; stepStart = now; return; }
                    if (fresh) return;
                    if (inRoom < 0.5f) return;
                    if (FloorTrap.All.Count > 0) { Fail("Placa de armadilha ativa fora da sala do chefão (sala " + RunState.Index + ")"); return; }
                    if (RunState.Index != 0) Etapa3_3.KillAll();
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
                var pool = Object.FindAnyObjectByType<ProjectilePool>();
                if (pool == null) { Fail("Sem pool de projéteis"); return; }
                if (pool.Live > pool.MaxLive) { Fail("Projéteis vivos acima do teto: " + pool.Live); return; }

                if (step >= 1 && step <= 3)
                {
                    if (boss == null) { Fail("Sem chefão vivo (passo " + step + ")"); return; }
                    if (boss.WarningMismatches > 0) { Fail("O aviso não bateu com o tiro (" + boss.VolleySpec.kind + ", fase " + (boss.Phase + 1) + ")"); return; }
                    if (boss.GaplessVolleys > 0) { Fail("Formação sem brecha: " + boss.VolleySpec.kind + " (brecha " + boss.LastGapMeters.ToString("0.00") + " m)"); return; }
                    if (FloorTrap.All.Count == 0) { Fail("Sala do chefão sem placas de armadilha"); return; }
                    if (boss.Current == BossEnemy.Move.Burst && boss.WarningLines != boss.VolleyShots)
                        { Fail("Aviso com " + boss.WarningLines + " linhas para " + boss.VolleyShots + " disparos"); return; }

                    if (boss.VolleysFired != lastVolleys)
                    {
                        lastVolleys = boss.VolleysFired;
                        int phase = Mathf.Clamp(boss.Phase, 0, 2);
                        firedKinds.Add((phase, cursorByPhase[phase] % Mathf.Max(1, patterns.Patterns(phase).Length)));
                        cursorByPhase[phase]++;
                        shotsByPhase[phase] = Mathf.Max(shotsByPhase[phase], boss.VolleyShots * boss.VolleySpec.Waves);
                    }

                    if (now - stepStart > StepTimeout)
                    {
                        Fail("Passo " + step + " parado: fase " + (boss.Phase + 1) + ", formações " + firedKinds.Count + ", armadilha " + trapStep);
                        return;
                    }

                    // Armadilha: espera uma placa avisar, põe o jogador em cima e confere que ela fere só depois do aviso.
                    if (trapStep == 0)
                    {
                        foreach (var t in FloorTrap.All)
                        {
                            if (t.State != TrapState.Warn) continue;
                            trapTarget = t;
                            trapWarningsBefore = t.Warnings;
                            if (t.HitsDealt > 0) { Fail("A placa feriu antes de alguém pisar nela"); return; }
                            Etapa3_3.Teleport(player, t.transform.position);
                            trapStep = 1;
                            break;
                        }
                    }
                    else if (trapStep == 1)
                    {
                        if (trapTarget.HitsDealt > 0)
                        {
                            if (trapTarget.Warnings < 1) { Fail("A placa feriu sem avisar"); return; }
                            Debug.Log("[Etapa3_7d] Armadilha: avisou e feriu (" + trapTarget.name + ")");
                            trapStep = 2;
                        }
                        else if (trapTarget.State == TrapState.Idle)
                        {
                            // A esquiva ou a invulnerabilidade depois de um tiro podem ter salvado: tenta de novo.
                            if (++trapTries > 6) { Fail("A placa avisou mas nunca feriu o jogador em cima"); return; }
                            trapStep = 0;
                        }
                        else if (Etapa3_3.Flat(player.transform.position - trapTarget.transform.position) > 0.3f)
                            Etapa3_3.Teleport(player, trapTarget.transform.position);
                    }

                    // Fora do teste da placa, fica longe para o chefão preferir o tiro.
                    if (trapStep != 1 && boss.Current == BossEnemy.Move.None
                        && Etapa3_3.Flat(player.transform.position - boss.transform.position) < 6f)
                        Etapa3_3.Teleport(player, Etapa3_3.Farthest(boss.transform.position));

                    int current = step - 1;
                    if (boss.Phase < current) return;
                    if (boss.Phase > current) { Fail("O chefão pulou a fase " + (current + 1)); return; }
                    if (!AllFired(current)) return;
                    if (current == 0 && trapStep != 2) return;
                    if (boss.Current != BossEnemy.Move.None || trapStep == 1) return;
                    if (current < 2)
                    {
                        Etapa3_3.DamageBelow(boss, boss.Threshold(current));
                        step++;
                        stepStart = now;
                        return;
                    }
                    Debug.Log("[Etapa3_7d] Formações: " + boss.VolleysFired + ", projéteis lançados " + boss.ProjectilesFired
                              + ", pico de vivos " + pool.PeakLive + "/" + pool.MaxLive + ", recusados " + pool.Refused
                              + ", maior formação por fase " + string.Join("/", shotsByPhase));
                    if (!(shotsByPhase[0] < shotsByPhase[1] && shotsByPhase[1] < shotsByPhase[2]))
                        { Fail("A densidade não cresce por fase: " + string.Join("/", shotsByPhase)); return; }
                    boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                    if (!boss.Combatant.IsDead) { Fail("O chefão não morreu"); return; }
                    deadAt = now;
                    step = 4;
                    return;
                }

                // Passo 4: chefe morto → placas apagadas e sala limpa.
                if (step == 4)
                {
                    if (now - deadAt < 2.5f) return;
                    foreach (var t in FloorTrap.All)
                        if (t.State != TrapState.Idle) { Fail("Placa continuou ligada depois da morte do chefe"); return; }
                    if (director.Status != RoomDirector.Outcome.Cleared) { Fail("Sala do chefão não ficou limpa: " + director.Status); return; }
                    Finish(errors);
                }

                void Fail(string message)
                {
                    errors.Add(message);
                    Finish(errors);
                }
            }, null);

            bool AllFired(int phase)
            {
                int n = patterns.Patterns(phase).Length;
                for (int i = 0; i < n; i++) if (!firedKinds.Contains((phase, i))) return false;
                return true;
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_7d] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_7d] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>Toda formação configurada, com a brecha em vários lugares, deixa passagem. Devolve o problema ou null.</summary>
        static string CheckAllPatterns(BossPatternTuning patterns, float projectileRadius)
        {
            var shots = new List<Shot>();
            for (int phase = 0; phase < 3; phase++)
            {
                var list = patterns.Patterns(phase);
                if (list.Length == 0) return "Fase " + (phase + 1) + " sem formações";
                foreach (var spec in list)
                    for (int s = 0; s <= 20; s++)
                    {
                        BulletPattern.Build(spec, s / 20f, shots);
                        if (!BulletPattern.HasGap(spec, shots, patterns.referenceDistance, patterns.minGapMeters, projectileRadius))
                            return "Formação sem brecha na fase " + (phase + 1) + ": " + spec.kind + " (semente " + s / 20f + ")";
                    }
            }
            return null;
        }
    }
}
