using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LastResort.Data;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Mede o tempo de quadro com 8 personagens da prova de arte, no <c>.exe</c> (<c>-lr-teste arte -lr-arte-fotos PASTA -lr-arte-medir</c>).
    /// Cada situação é medida em cinco rodadas intercaladas, e vale a mediana delas: um engasgo do Windows ou de
    /// outro programa cai em qualquer situação, até sem ninguém na tela. Uma rodada só já fez a A1 culpar a fumaça à toa.
    /// </summary>
    public static class ArtCostRun
    {
        public const string Arg = "-lr-arte-medir";
        const int Crowd = 8, Rounds = 5;
        const float Settle = 0.6f, Seconds = 2.2f, Spike = 8f;

        /// <summary>A multidão é mista como as salas de hoje: o Civil e todo o elenco, em rodízio (só o Civil na A1).</summary>
        static GameObject Model(ArtProofKit kit, int i)
        {
            int turn = i % (1 + kit.cast.Length);
            return turn == 0 || kit.cast[turn - 1].model == null ? kit.civilian : kit.cast[turn - 1].model;
        }

        public static IEnumerator Run()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            foreach (var look in PersonLook.All.ToArray()) look.gameObject.SetActive(false);
            var kit = Resources.Load<ArtProofKit>(ArtProof.KitPath);
            var cam = Camera.main.transform;
            Vector3 center = cam.position + cam.forward * (cam.position.y / -cam.forward.y);
            var crowd = new List<GameObject>();
            for (int i = 0; i < Crowd; i++)
                crowd.Add(UnityEngine.Object.Instantiate(Model(kit, i), center + new Vector3(i % 4 * 2f - 3f, 0f, i / 4 * 2.5f - 1f), Quaternion.Euler(0f, 200f + i * 15f, 0f)));
            // O protagonista fica de fora da multidão; entra manchado por inteiro, o pior caso dele, em situações próprias.
            GameObject hero = null;
            PersonLook heroLook = null;
            if (kit.player != null)
            {
                hero = UnityEngine.Object.Instantiate(kit.player, center + new Vector3(0f, 0f, -3f), Quaternion.Euler(0f, 200f, 0f));
                heroLook = hero.GetComponent<PersonLook>();
            }
            var cases = new (string name, bool crowd, bool shadow, bool smoke, bool hero)[]
            {
                ("sem ninguem", false, true, false, false), ("sombra", true, true, true, false), ("sombra sem fumaca", true, true, false, false), ("pessoa", true, false, false, false),
                ("sombra e heroi manchado", true, true, true, true), ("pessoa e heroi manchado", true, false, false, true),
            };
            var results = cases.ToDictionary(c => c.name, _ => new List<string>());
            var worst = cases.ToDictionary(c => c.name, _ => new List<float>());
            var timing = new FrameTiming[1];
            var causes = new List<string>();
            ulong seen = 0;
            var work = cases.ToDictionary(c => c.name, _ => new List<float>());
            for (int round = 0; round < Rounds; round++)
                foreach (var c in cases)
                {
                    ArtProof.Set(c.shadow);
                    for (int i = 0; i < Crowd; i++)
                    {
                        crowd[i].SetActive(c.crowd);
                        var look = crowd[i].GetComponent<PersonLook>();
                        if (look != null) look.SetFilter(c.shadow ? 1f : 0f, true);
                        var smoke = crowd[i].transform.Find("Fumaca");
                        if (smoke != null) smoke.gameObject.SetActive(c.smoke);
                    }
                    if (hero != null) hero.SetActive(c.hero);
                    if (heroLook != null && c.hero)
                    {
                        heroLook.SetStain(1f, true);
                        heroLook.SetStainFilter(c.shadow ? 1f : 0f, true);
                    }
                    yield return new WaitForSecondsRealtime(Settle);
                    var frames = new List<float>();
                    int spikes = 0, withCollection = 0, collections = GC.CollectionCount(0), first = collections;
                    float until = Time.realtimeSinceStartup + Seconds;
                    while (Time.realtimeSinceStartup < until)
                    {
                        yield return null;
                        float ms = Time.unscaledDeltaTime * 1000f;
                        int now = GC.CollectionCount(0);
                        frames.Add(ms);
                        if (ms > Spike)
                        {
                            spikes++;
                            if (now != collections) withCollection++;
                        }
                        collections = now;
                        // Onde o pico foi gasto; só com "Frame Timing Stats" ligado nas opções do Player (fica desligado no jogo).
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timing) == 1 && timing[0].frameStartTimestamp != seen)
                        {
                            seen = timing[0].frameStartTimestamp;
                            work[c.name].Add((float)timing[0].cpuMainThreadFrameTime);
                            if (timing[0].cpuFrameTime > Spike) causes.Add(FormattableString.Invariant($"{c.name}: quadro {timing[0].cpuFrameTime:F1}, principal {timing[0].cpuMainThreadFrameTime:F1}, espera da tela {timing[0].cpuMainThreadPresentWaitTime:F1}, desenho {timing[0].cpuRenderThreadFrameTime:F1}, placa {timing[0].gpuFrameTime:F1}"));
                        }
                    }
                    frames.Sort();
                    worst[c.name].Add(frames[(int)(frames.Count * 0.99f)]);
                    results[c.name].Add(FormattableString.Invariant($"media {frames.Average():F2} mediana {frames[frames.Count / 2]:F2} pior1% {frames[(int)(frames.Count * 0.99f)]:F2} max {frames[frames.Count - 1]:F2} picos {spikes} (coleta {withCollection} de {collections - first})"));
                }
            foreach (var c in cases)
            {
                float middle = worst[c.name].OrderBy(v => v).ElementAt(Rounds / 2);
                Debug.Log(FormattableString.Invariant($"[ArtCostRun] {c.name}: pior1% mediana das rodadas {middle:F2} ms; ") + string.Join(" | ", results[c.name]));
            }
            foreach (var c in cases)
            {
                var own = work[c.name];
                if (own.Count == 0) continue;
                own.Sort();
                Debug.Log(FormattableString.Invariant($"[ArtCostRun] trabalho do jogo, sem a espera da tela | {c.name}: mediana {own[own.Count / 2]:F2} pior1% {own[(int)(own.Count * 0.99f)]:F2} max {own[own.Count - 1]:F2} ms, {own.Count} quadros"));
            }
            foreach (string cause in causes) Debug.Log("[ArtCostRun] pico | " + cause);
            Debug.Log("[ArtCostRun] " + Screen.width + "x" + Screen.height + ", " + SystemInfo.graphicsDeviceName);
        }
    }
}
