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
    /// Cada situação é medida em três rodadas intercaladas, para um engasgo do Windows não virar conclusão.
    /// </summary>
    public static class ArtCostRun
    {
        public const string Arg = "-lr-arte-medir";
        const int Crowd = 8, Rounds = 3;
        const float Settle = 0.8f, Seconds = 3f;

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
                crowd.Add(UnityEngine.Object.Instantiate(kit.civilian, center + new Vector3(i % 4 * 2f - 3f, 0f, i / 4 * 2.5f - 1f), Quaternion.Euler(0f, 200f + i * 15f, 0f)));
            var fresh = new List<SkinSmoke>();
            foreach (var go in crowd)
            {
                var old = go.transform.Find("Fumaca");
                var copy = UnityEngine.Object.Instantiate(old.gameObject, old.parent).AddComponent<SkinSmoke>();
                var shape = copy.GetComponent<ParticleSystem>().shape;
                shape.enabled = false;
                var emission = copy.GetComponent<ParticleSystem>().emission;
                emission.enabled = false;
                copy.Sample(go.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name != "Cano"), 240, 7);
                fresh.Add(copy);
            }

            var cases = new (string name, bool crowd, bool shadow, bool smoke, bool glow, bool fresh)[]
            {
                ("sem ninguem", false, true, false, false, false), ("sombra como na A1", true, true, true, true, false),
                ("sombra sem fumaca", true, true, false, true, false), ("sombra sem clarao", true, true, true, false, false),
                ("sombra com a fumaca nova", true, true, false, true, true), ("pessoa", true, false, false, false, false),
            };
            var results = cases.ToDictionary(c => c.name, _ => new List<string>());
            for (int round = 0; round < Rounds; round++)
                foreach (var c in cases)
                {
                    ArtProof.Set(c.shadow);
                    for (int i = 0; i < Crowd; i++)
                    {
                        crowd[i].SetActive(c.crowd);
                        crowd[i].GetComponent<PersonLook>().SetFilter(c.shadow ? 1f : 0f, true);
                        crowd[i].transform.Find("Fumaca").gameObject.SetActive(c.smoke);
                        crowd[i].transform.Find("ClaraoChao").gameObject.SetActive(c.glow);
                        fresh[i].gameObject.SetActive(c.fresh);
                        fresh[i].Rate = c.fresh ? 34f : 0f;
                    }
                    yield return new WaitForSecondsRealtime(Settle);
                    var frames = new List<float>();
                    float until = Time.realtimeSinceStartup + Seconds;
                    while (Time.realtimeSinceStartup < until)
                    {
                        yield return null;
                        frames.Add(Time.unscaledDeltaTime * 1000f);
                    }
                    frames.Sort();
                    results[c.name].Add(FormattableString.Invariant($"media {frames.Average():F2} mediana {frames[frames.Count / 2]:F2} pior1% {frames[(int)(frames.Count * 0.99f)]:F2} max {frames[frames.Count - 1]:F2}"));
                }
            foreach (var c in cases) Debug.Log("[ArtCostRun] " + c.name + " (ms): " + string.Join(" | ", results[c.name]));
            Debug.Log("[ArtCostRun] " + Screen.width + "x" + Screen.height + ", " + SystemInfo.graphicsDeviceName);
        }
    }
}
