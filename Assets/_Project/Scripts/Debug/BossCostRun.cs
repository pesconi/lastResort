using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Confere e mede a luta de um chefão com o visual novo, dentro do <c>.exe</c> (<c>-lr-teste chefao3 -lr-arte -lr-arte-fotos PASTA</c>): o herói não
    /// morre e troca de lugar entre um golpe e outro (perto e longe, para o chefão usar tudo o que tem), o chefão luta de verdade nas três fases, com reforços, com e sem o filtro. Diz o tempo de quadro de cada fase,
    /// fotografa os golpes (sem <c>-lr-arte</c>, mede a mesma luta com o visual antigo) e falha (saída 1) se alguém na sala estiver sem o visual novo.
    /// </summary>
    public static class BossCostRun
    {
        const float StageSeconds = 14f, Deadline = 60f, StaySeconds = 2.6f, Near = 1.8f, Far = 5.5f;

        public static IEnumerator Run(ArtProofRun run)
        {
            var problems = new HashSet<string>();
            BossBrain boss = null;
            PlayerController hero = null;
            for (float end = Time.realtimeSinceStartup + Deadline; (boss == null || hero == null) && Time.realtimeSinceStartup < end;)
            {
                foreach (var memory in UnityEngine.Object.FindObjectsByType<MemoryOverlay>()) if (memory.IsShowing) memory.Skip();
                boss = BossBrain.Current;
                hero = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                yield return null;
            }
            if (boss == null || hero == null)
            {
                Debug.LogError("[BossCostRun] a luta não começou");
                Application.Quit(1);
                yield break;
            }
            Debug.Log("[BossCostRun] luta aberta: " + boss.name + ", vida do herói " + hero.Combatant.Health.Max);
            hero.Combatant.GodMode = true;
            QualitySettings.vSyncCount = Environment.GetCommandLineArgs().Contains("-lr-vsync") ? 1 : 0; // com 1, mede no ritmo da tela
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(2f);

            EnemyBrain brain = boss; // a fase do golpe; a de chefão é outra
            var clips = new HashSet<string>();
            var timing = new FrameTiming[1];
            var causes = new List<string>();
            ulong seen = 0;
            for (int phase = 0; phase < boss.PhaseCount; phase++)
            {
                if (phase > 0)
                {
                    int goal = Mathf.FloorToInt(boss.Combatant.Health.Max * boss.Threshold(phase - 1)) - 1;
                    int cut = boss.Combatant.Health.Current - goal;
                    if (cut > 0) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, cut, Vector3.forward, 0f));
                    for (float end = Time.realtimeSinceStartup + 8f; boss.Phase != phase && Time.realtimeSinceStartup < end;) yield return null; // termina o golpe antes
                    yield return new WaitForSecondsRealtime(3f); // chegada dos reforços
                    if (boss.Phase != phase) problems.Add("a fase " + (phase + 1) + " não começou");
                }
                foreach (bool filter in new[] { true, false })
                {
                    string stage = "fase " + (phase + 1) + (filter ? " sombra" : " pessoa");
                    ArtProof.Set(filter);
                    yield return new WaitForSecondsRealtime(2f);
                    var frames = new List<float>();
                    var work = new List<float>();
                    int collections = GC.CollectionCount(0);
                    int most = 0;
                    bool shot = false, skip = false;
                    float left = StageSeconds, stay = 0f;
                    bool near = false;
                    while (left > 0f)
                    {
                        yield return null;
                        float ms = Time.unscaledDeltaTime * 1000f;
                        left -= Time.unscaledDeltaTime;
                        if (!skip) frames.Add(ms); // o quadro logo depois da foto carrega o custo da foto
                        skip = false;
                        // Onde o quadro lento foi gasto; só com "Frame Timing Stats" ligado nas opções do Player (fica desligado no jogo).
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timing) == 1 && timing[0].frameStartTimestamp != seen)
                        {
                            seen = timing[0].frameStartTimestamp;
                            work.Add((float)timing[0].cpuMainThreadFrameTime);
                            if (timing[0].cpuFrameTime > 8f) causes.Add(FormattableString.Invariant($"{stage} aos {StageSeconds - left:F2} s, {brain.Phase} {brain.StrikeClip}: quadro {timing[0].cpuFrameTime:F1}, principal {timing[0].cpuMainThreadFrameTime:F1}, espera da tela {timing[0].cpuMainThreadPresentWaitTime:F1}, desenho {timing[0].cpuRenderThreadFrameTime:F1}, placa {timing[0].gpuFrameTime:F1}, coletas {GC.CollectionCount(0) - collections}"));
                            collections = GC.CollectionCount(0);
                        }
                        stay -= Time.unscaledDeltaTime;
                        if (stay <= 0f && brain.Phase == AttackPhase.Idle)
                        {
                            near = !near;
                            stay = StaySeconds;
                            Move(hero, boss.transform.position, near ? Near : Far);
                        }
                        if (brain.Phase == AttackPhase.Active) clips.Add(brain.StrikeClip ?? "golpe");
                        if (Time.frameCount % 30 != 0) continue;
                        var foes = Alive();
                        most = Mathf.Max(most, foes.Count);
                        if (ArtProof.Enabled) foreach (var foe in foes) if (foe.GetComponentInChildren<PersonLook>() == null) problems.Add("sem visual novo: " + foe.name);
                        if (!shot && left < StageSeconds * 0.7f && brain.Phase == AttackPhase.Windup)
                        {
                            shot = skip = true;
                            yield return run.Shot(stage.Replace(' ', '-'));
                        }
                    }
                    frames.Sort();
                    Debug.Log(FormattableString.Invariant($"[BossCostRun] {stage}: {most} inimigos no máximo, {frames.Count} quadros, media {frames.Average():F2} mediana {frames[frames.Count / 2]:F2} pior1% {frames[(int)(frames.Count * 0.99f)]:F2} max {frames[frames.Count - 1]:F2} ms, acima de 16,7 ms {frames.Count(f => f > 16.7f)}"));
                    if (work.Count == 0) continue;
                    work.Sort();
                    Debug.Log(FormattableString.Invariant($"[BossCostRun] {stage}, trabalho do jogo sem a espera da tela: mediana {work[work.Count / 2]:F2} pior1% {work[(int)(work.Count * 0.99f)]:F2} max {work[work.Count - 1]:F2} ms"));
                }
            }
            if (ArtProof.Enabled && hero.GetComponentInChildren<PersonLook>() == null) problems.Add("o herói está sem o visual novo");
            if (ArtProof.Enabled && clips.Count < 3) problems.Add("poucos golpes vistos: " + string.Join(", ", clips));
            Debug.Log("[BossCostRun] golpes vistos: " + string.Join(", ", clips));
            ArtProof.Set(true);
            boss.Combatant.ReceiveHit(new HitInfo(Team.Player, boss.Combatant.Health.Current, Vector3.forward, 0f));
            yield return new WaitForSecondsRealtime(1.2f);
            yield return run.Shot("morte");
            foreach (string cause in causes) Debug.Log("[BossCostRun] lento | " + cause);
            foreach (string problem in problems) Debug.LogError("[BossCostRun] falhou: " + problem);
            Debug.Log("[BossCostRun] " + Screen.width + "x" + Screen.height + ", " + SystemInfo.graphicsDeviceName + (problems.Count == 0 ? ", tudo ok" : ", com falhas"));
            Application.Quit(problems.Count == 0 ? 0 : 1);
        }

        /// <summary>Põe o herói a esta distância do chefão, no chão livre e com a linha de visão aberta, de preferência para o lado do meio da sala.</summary>
        static void Move(PlayerController hero, Vector3 boss, float distance)
        {
            Vector3 way = new Vector3(-boss.x, 0f, -boss.z);
            way = way.sqrMagnitude > 1f ? way.normalized : Vector3.back;
            for (int k = 0; k < 12; k++)
            {
                Vector3 want = boss + Quaternion.Euler(0f, (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 30f, 0f) * way * distance;
                if (!NavMesh.SamplePosition(want, out var hit, 0.6f, NavMesh.AllAreas)) continue;
                if (Physics.Linecast(boss + Vector3.up, hit.position + Vector3.up, 1, QueryTriggerInteraction.Ignore)) continue;
                var body = hero.GetComponent<CharacterController>();
                body.enabled = false;
                hero.transform.position = hit.position + Vector3.up * 0.05f;
                body.enabled = true;
                return;
            }
        }

        static List<EnemyBrain> Alive() => UnityEngine.Object.FindObjectsByType<EnemyBrain>().Where(e => !e.Combatant.IsDead).ToList();
    }
}
