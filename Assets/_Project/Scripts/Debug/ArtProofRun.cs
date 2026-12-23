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
    /// Confere a prova de arte dentro do <c>.exe</c> (só com <c>-lr-teste arte -lr-arte-fotos PASTA</c>): aperta F1 de verdade logo na
    /// primeira sala, fotografa a troca desde o primeiro quadro e fecha o jogo. Nada disto existe sem o argumento.
    /// </summary>
    public sealed class ArtProofRun : MonoBehaviour
    {
        const string Arg = AudioMath.ArtProofRunArg;
        /// <summary>Em vez das fotos e da medida, grava um trecho curto (quadros RGB crus) andando na cápsula e trocando o filtro.</summary>
        const string VideoArg = "-lr-arte-video";
        const int VideoFps = 25;
        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Arg);
            if (at < 0 || at + 1 >= args.Length || !LastResort.Core.TestStart.Active) return; // com -lr-visual-antigo: a mesma luta com as formas cinza, para comparar o custo
            Application.runInBackground = true;
            var go = new GameObject("ArtProofRun");
            DontDestroyOnLoad(go);
            go.AddComponent<ArtProofRun>().folder = args[at + 1];
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (!ArtProof.ArtRooms) // atalho direto para um chefão, com o visual novo
            {
                yield return BossCostRun.Run(this);
                yield break;
            }
            var keys = InputSystem.AddDevice<Keyboard>("prova-teclas");
            while (PersonLook.All.Count(l => l.HasShadow) < 4) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), VideoArg) >= 0 && Array.IndexOf(Environment.GetCommandLineArgs(), ArtProofScenario.Arg) < 0)
            {
                yield return Film(keys);
                Debug.Log("[ArtProofRun] fim");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), ArtProofScenario.Arg) >= 0)
            {
                if (Array.IndexOf(Environment.GetCommandLineArgs(), VideoArg) >= 0)
                {
                    ArtProofScenario.Speed = 1f;
                    StartCoroutine(Record());
                }
                yield return ArtProofScenario.Run(this, keys);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), ArtCostRun.Arg) >= 0)
            {
                yield return ArtCostRun.Run();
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
            Debug.Log("[ArtProofRun] fim");
            Application.Quit(0);
        }

        internal static IEnumerator Press(Keyboard keys, Key key)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
        }

        internal IEnumerator Shot(string name) => SavePicture(Path.Combine(folder, name + ".ppm"));

        internal static IEnumerator SavePicture(string path)
        {
            // PPM cru: não pede nenhum módulo a mais no jogo.
            yield return new WaitForEndOfFrame();
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            using (var file = File.Create(path))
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
            (6.6f, new[] { Key.A }), (6.7f, new[] { Key.A, Key.Space }), (7.4f, new[] { Key.S }),
            (9.6f, new Key[0]), (9.7f, new[] { Key.F1 }), (12f, new Key[0]),
        };

        /// <summary>Grava, no ritmo do jogo, só enquanto o roteiro da conferência diz <see cref="ArtProofScenario.Keep"/>.</summary>
        IEnumerator Record()
        {
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            using (var file = File.Create(Path.Combine(folder, FormattableString.Invariant($"video-{Screen.width}x{Screen.height}-{VideoFps}.rgb"))))
            {
                float kept = 0f;
                int written = 0;
                bool rolling = false;
                while (!ArtProofScenario.Finished)
                {
                    yield return new WaitForEndOfFrame();
                    if (rolling != ArtProofScenario.Keep)
                    {
                        rolling = ArtProofScenario.Keep;
                        Debug.Log("[ArtProofRun] vídeo: trecho " + (rolling ? "começa" : "acaba") + " em " + (written / (float)VideoFps).ToString("F1") + " s");
                    }
                    if (!rolling) continue;
                    kept += Time.unscaledDeltaTime;
                    int due = Mathf.FloorToInt(kept * VideoFps) + 1;
                    if (due <= written) continue;
                    picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    var pixels = picture.GetPixelData<byte>(0).ToArray();
                    for (; written < due; written++) file.Write(pixels, 0, pixels.Length);
                }
                Debug.Log("[ArtProofRun] vídeo: " + written + " quadros (" + (written / (float)VideoFps).ToString("F1") + " s)");
            }
            Destroy(picture);
        }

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
    }
}
