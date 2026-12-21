using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Room;
using LastResort.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Confere a prova de arte dentro do <c>.exe</c> (só com <c>-lr-teste arte -lr-arte-fotos PASTA</c>): aperta F1 e F2 de verdade logo na
    /// primeira sala, fotografa a troca desde o primeiro quadro, mede o quadro com 8 Civis e fecha o jogo. Nada disto existe sem o argumento.
    /// </summary>
    public sealed class ArtProofRun : MonoBehaviour
    {
        const string Arg = AudioMath.ArtProofRunArg;
        /// <summary>Em vez das fotos e da medida, grava um trecho curto (quadros RGB crus) andando na cápsula e trocando o filtro.</summary>
        const string VideoArg = "-lr-arte-video";
        const int VideoFps = 25;
        const int Crowd = 8;
        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Arg);
            if (at < 0 || at + 1 >= args.Length || !ArtProof.Enabled) return;
            Application.runInBackground = true;
            var go = new GameObject("ArtProofRun");
            DontDestroyOnLoad(go);
            go.AddComponent<ArtProofRun>().folder = args[at + 1];
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keys = InputSystem.AddDevice<Keyboard>("prova-teclas");
            while (PersonLook.All.Count(l => l.HasShadow) < 4) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), VideoArg) >= 0)
            {
                yield return Film(keys);
                Debug.Log("[ArtProofRun] fim");
                Application.Quit(0);
                yield break;
            }
            yield return Shot("1-sombra");
            yield return Press(keys, Key.F1);
            yield return Shot("2-primeiro-f1-comeco");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("3-primeiro-f1-meio");
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("4-pessoa");
            yield return Press(keys, Key.F2);
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("5-pessoa-perto");
            yield return Press(keys, Key.F2);
            yield return Press(keys, Key.F1);
            yield return new WaitForSecondsRealtime(2f);

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            foreach (var look in PersonLook.All.ToArray()) look.gameObject.SetActive(false);
            yield return Measure("sem Civis");
            var kit = Resources.Load<ArtProofKit>(ArtProof.KitPath);
            Vector3 center = Camera.main.transform.position + Camera.main.transform.forward * (Camera.main.transform.position.y / -Camera.main.transform.forward.y);
            for (int i = 0; i < Crowd; i++)
                Instantiate(kit.civilian, center + new Vector3(i % 4 * 2f - 3f, 0f, i / 4 * 2.5f - 1f), Quaternion.Euler(0f, 200f + i * 15f, 0f));
            yield return Measure(Crowd + " Civis em sombra");
            yield return Shot("6-oito-sombras");
            ArtProof.Set(false, false);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Measure(Crowd + " Civis como pessoa");
            yield return Shot("7-oito-pessoas");
            Debug.Log("[ArtProofRun] fim");
            Application.Quit(0);
        }

        static IEnumerator Press(Keyboard keys, Key key)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
        }

        IEnumerator Shot(string name)
        {
            // PPM cru: não pede nenhum módulo a mais no jogo.
            yield return new WaitForEndOfFrame();
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            using (var file = File.Create(Path.Combine(folder, name + ".ppm")))
            {
                var head = System.Text.Encoding.ASCII.GetBytes("P6\n" + Screen.width + " " + Screen.height + "\n255\n");
                file.Write(head, 0, head.Length);
                var pixels = picture.GetPixelData<byte>(0).ToArray();
                int row = Screen.width * 3;
                for (int y = Screen.height - 1; y >= 0; y--) file.Write(pixels, y * row, row);
            }
            Destroy(picture);
            yield return null;
        }

        /// <summary>Trecho do vídeo: até quando (s) e que teclas ficam apertadas.</summary>
        static readonly (float until, Key[] keys)[] FilmScript =
        {
            (1.2f, new Key[0]), (2.2f, new[] { Key.D }), (3.0f, new[] { Key.W }), (3.4f, new Key[0]), (3.5f, new[] { Key.F1 }), (5.6f, new Key[0]),
            (6.6f, new[] { Key.A }), (6.7f, new[] { Key.A, Key.Space }), (7.4f, new[] { Key.S }), (8.0f, new Key[0]), (8.1f, new[] { Key.F2 }),
            (9.6f, new Key[0]), (9.7f, new[] { Key.F1 }), (12f, new Key[0]),
        };

        IEnumerator Film(Keyboard keys)
        {
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            using (var file = File.Create(Path.Combine(folder, FormattableString.Invariant($"video-{Screen.width}x{Screen.height}-{VideoFps}.rgb"))))
            {
                float start = Time.realtimeSinceStartup;
                int step = -1, written = 0;
                while (written < FilmScript[FilmScript.Length - 1].until * VideoFps)
                {
                    float now = Time.realtimeSinceStartup - start;
                    int current = Array.FindIndex(FilmScript, s => now < s.until);
                    if (current >= 0 && current != step)
                    {
                        step = current;
                        InputSystem.QueueStateEvent(keys, new KeyboardState(FilmScript[step].keys));
                    }
                    yield return new WaitForEndOfFrame();
                    int due = Mathf.FloorToInt((Time.realtimeSinceStartup - start) * VideoFps) + 1;
                    if (due <= written) continue;
                    picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    var pixels = picture.GetPixelData<byte>(0).ToArray();
                    // Quadro atrasado é repetido: o vídeo mantém o tempo real. De baixo para cima (o ffmpeg vira).
                    for (; written < due; written++) file.Write(pixels, 0, pixels.Length);
                }
            }
            Destroy(picture);
        }

        static IEnumerator Measure(string what)
        {
            yield return new WaitForSecondsRealtime(2f);
            var frames = new List<float>();
            float until = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
            }
            frames.Sort();
            Debug.Log(FormattableString.Invariant($"[ArtProofRun] {what}: media {frames.Average():F2} ms, mediana {frames[frames.Count / 2]:F2} ms, pior 1% {frames[(int)(frames.Count * 0.99f)]:F2} ms, {frames.Count} quadros, {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}"));
        }
    }
}
