using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using LastResort.Core;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Conferência do final dentro do <c>.exe</c>, da esposa à volta ao menu: <c>-lr-teste final -lr-final-provar PASTA</c> grava fotos (e a
    /// queda do filtro quadro a quadro); com <c>-lr-final-custo</c> não tira foto e mede o quadro antes e depois da queda. Roda mudo.
    /// Com <c>-lr-teste maquete</c> passa também pela volta da maquete (<see cref="FinalMockRun"/>).
    /// </summary>
    public sealed class FinalRun : MonoBehaviour
    {
        public const string Arg = AudioMath.FinalRunArg, CostArg = "-lr-final-custo";
        /// <summary>Intervalo entre as fotos da queda (10 por segundo) e até quando gravar, em segundos depois do botão.</summary>
        const float FilmStep = 0.1f, FilmUntil = 14.4f, FlashUntil = 1.5f, StepLimit = 30f, WalkSeconds = 8f;

        string folder;
        bool cost, failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Arg);
            if (at < 0 || at + 1 >= args.Length) return;
            Application.runInBackground = true;
            var run = new GameObject("FinalRun").AddComponent<FinalRun>();
            DontDestroyOnLoad(run.gameObject);
            run.folder = args[at + 1];
            run.cost = Array.IndexOf(args, CostArg) >= 0;
            Directory.CreateDirectory(run.folder);
            run.StartCoroutine(run.Whole());
        }

        IEnumerator Whole()
        {
            FinalScene final = null;
            yield return Until("chegar ao corredor", () => (final = FindAnyObjectByType<FinalScene>()) != null && final.Active);
            if (failed) yield break;
            var hero = FindAnyObjectByType<PlayerController>();
            var memory = FindAnyObjectByType<MemoryOverlay>();
            yield return new WaitForSecondsRealtime(2f);
            yield return Photo("01-inicio");

            Put(hero, final.Room.Wife.position - Vector3.forward * 3.5f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Photo("02-esposa");
            yield return Until("memória 21", () => memory.IsShowing && memory.CurrentNumber == StoryProgress.WifeMemory);
            if (failed) yield break;
            yield return Until("fechar a memória 21", () => { memory.Skip(); return final.Sequence.Stage == FinalStage.Approach && !memory.IsShowing; });
            if (failed) yield break;

            if (FinalMock.Instance != null)
            {
                var errors = new List<string>();
                yield return FinalMockRun.Tour(final, hero, Photo, errors);
                if (errors.Count > 0) { Fail("maquete: " + string.Join("; ", errors)); yield break; }
            }
            if (cost)
                for (int i = 0; i < Tilts; i++)
                {
                    if (FinalMock.Instance != null) FinalMock.Instance.SetTilt(i);
                    yield return Cost("andando" + TiltName, WalkSeconds, frames => FinalMockRun.Walk(final, hero, frames.Add, WalkSeconds));
                }

            Put(hero, final.Room.Button.position - Vector3.forward);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Photo("03-antes-do-botao");
            if (cost)
                for (int i = 0; i < Tilts; i++)
                {
                    if (FinalMock.Instance != null) FinalMock.Instance.SetTilt(i);
                    yield return Cost("antes do botão" + TiltName, 4f);
                }
            if (FinalMock.Instance != null) FinalMock.Instance.SetTilt(FinalMock.Recommended);

            if (!final.PressButton()) { Fail("o botão não respondeu"); yield break; }
            float start = Time.unscaledTime;
            if (cost)
            {
                yield return new WaitForSecondsRealtime(3.4f);
                yield return Cost("depois da queda", 3.2f);
                while (Time.unscaledTime - start < 8.4f) yield return null;
                yield return Cost("explosões", 5f);
            }
            else
            {
                for (int i = 0; i * FilmStep <= FilmUntil; i++)
                {
                    while (Time.unscaledTime - start < i * FilmStep) yield return null;
                    yield return Photo("queda-" + i.ToString("000"));
                }
            }
            Debug.Log("[Final] jogo parado na queda: " + (Time.timeScale == 0f));

            yield return Until("memória 22", () => memory.IsShowing && memory.CurrentNumber == StoryProgress.FinalMemory);
            if (failed) yield break;
            yield return new WaitForSecondsRealtime(1f);
            yield return Photo("04-memoria-22");
            yield return Until("créditos", () => { memory.Skip(); return FinalScene.CreditsShowing; });
            if (failed) yield break;
            // O clarão nasce cheio na abertura dos créditos e se desfaz: grava desde o primeiro quadro.
            float opened = Time.unscaledTime;
            for (int i = 0; !cost && i * FilmStep <= FlashUntil; i++)
            {
                while (Time.unscaledTime - opened < i * FilmStep) yield return null;
                yield return Photo("clarao-" + i.ToString("000"));
            }
            yield return new WaitForSecondsRealtime(1f);
            yield return Photo("05-creditos");
            yield return Until("voltar ao menu", () => FindAnyObjectByType<MainMenu>() != null);
            if (failed) yield break;
            yield return new WaitForSecondsRealtime(1f);
            yield return Photo("06-menu");
            Debug.Log("[Final] fim, ciclo gravado: " + StoryState.Progress.FirstCycleCompleted);
            Application.Quit(0);
        }

        static int Tilts => FinalMock.Instance != null ? FinalMock.Tilts.Length : 1;
        static string TiltName => FinalMock.Instance != null ? " " + FinalMock.Instance.Tilt.ToString("0") + " graus" : "";

        IEnumerator Until(string what, Func<bool> done)
        {
            float limit = Time.realtimeSinceStartup + StepLimit;
            while (!done())
            {
                if (Time.realtimeSinceStartup > limit) { Fail("passou do tempo: " + what); yield break; }
                yield return null;
            }
        }

        void Fail(string why)
        {
            failed = true;
            Debug.LogError("[Final] " + why);
            Application.Quit(1);
        }

        IEnumerator Photo(string name)
        {
            if (cost) yield break;
            yield return ArtProofRun.SavePicture(Path.Combine(folder, name + ".ppm"));
        }

        static IEnumerator Cost(string name, float seconds, Func<List<float>, IEnumerator> during = null)
        {
            int sync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(0.3f);
            var frames = new List<float>();
            float until = Time.realtimeSinceStartup + seconds;
            if (during != null) yield return during(frames);
            else while (Time.realtimeSinceStartup < until) { yield return null; frames.Add(Time.unscaledDeltaTime * 1000f); }
            QualitySettings.vSyncCount = sync;
            frames.Sort();
            Debug.Log(FormattableString.Invariant($"[Final] custo {name}: mediana {frames[frames.Count / 2]:F2} ms, pior1% {frames[(int)(frames.Count * 0.99f)]:F2} ms, {frames.Count} quadros"));
        }

        public static void Put(PlayerController hero, Vector3 at)
        {
            var body = hero.GetComponent<CharacterController>();
            body.enabled = false;
            hero.transform.position = new Vector3(at.x, hero.transform.position.y, at.z);
            hero.transform.rotation = Quaternion.identity;
            body.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
