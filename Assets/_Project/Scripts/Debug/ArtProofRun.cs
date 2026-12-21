using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        const string Arg = "-lr-arte-fotos";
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
