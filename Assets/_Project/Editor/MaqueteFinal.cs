using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Diagnostics;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>Capturas e fumaça da maquete cinza do final novo (sem <c>-quit</c>; as capturas com placa).</summary>
    public static class MaqueteFinal
    {
        const string PhotoDir = "C:/Projects/lastResort-builds/capturas-maquete-final";

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("Maquete", 200f, errors => Script(errors, Picture), onlyCivilians: false, mode: TestStartMode.FinalMock);
        }

        /// <summary>78 caixas, sem colisor, nada tapado nas três inclinações, corredor andável e botão respondendo.</summary>
        public static void SmokeTest() =>
            ArteA1.RunScript("Maquete", 200f, errors => Script(errors, _ => null), onlyCivilians: false, mode: TestStartMode.FinalMock);

        static IEnumerator<float> Script(List<string> errors, Func<string, IEnumerator> shot)
        {
            void Check(bool ok, string what) { if (!ok) errors.Add(what); }
            bool photos = shot("") != null;
            Etapa4_3a.GameViewSizes views = null;
            if (photos)
            {
                Directory.CreateDirectory(PhotoDir);
                foreach (var old in Directory.GetFiles(PhotoDir)) File.Delete(old);
                ShaderUtil.allowAsyncCompilation = false;
                views = new Etapa4_3a.GameViewSizes();
                views.Select(new Vector2Int(1920, 1080));
            }
            FinalScene final = null;
            while ((final = Object.FindAnyObjectByType<FinalScene>()) == null || !final.Active) yield return 0.2f;
            yield return 1f;
            var mock = FinalMock.Instance;
            Check(mock != null, "A maquete não apareceu no atalho dela");
            if (mock == null) yield break;
            Check(mock.Pods.Count == FinalMock.Total, "Cápsulas: " + mock.Pods.Count);
            Check(mock.Pods.Count(p => p.near && !p.front) == 4 && mock.Pods.Count(p => p.near && p.front) == 3, "Destaques fora de 4 atrás e 3 na frente");
            Check(mock.GetComponentsInChildren<Collider>(true).Length == 0 && mock.GetComponentsInChildren<Light>(true).Length == 0, "Maquete com colisor ou luz");
            Check(mock.GetComponentsInChildren<Combatant>(true).Length == 0, "Alguém da maquete pode ser ferido");

            var hero = Object.FindAnyObjectByType<PlayerController>();
            var memory = Object.FindAnyObjectByType<MemoryOverlay>();
            FinalRun.Put(hero, final.Room.Wife.position - Vector3.forward * 3.5f);
            float limit = Time.realtimeSinceStartup + 20f;
            while (final.Sequence.Stage != FinalStage.Approach && Time.realtimeSinceStartup < limit)
            {
                if (memory.IsShowing) memory.Skip();
                yield return 0.1f;
            }
            Check(final.Sequence.Stage == FinalStage.Approach, "A memória 21 não tocou ou não fechou: " + final.Sequence.Stage);

            bool finished = false;
            IEnumerator Whole()
            {
                yield return FinalMockRun.Tour(final, hero, shot, errors);
                float farthest = float.MinValue; // no fim ele pode ter acabado de voltar ao começo
                yield return FinalMockRun.Walk(final, hero, _ => farthest = Mathf.Max(farthest, hero.transform.position.z), 4f);
                Check(farthest > final.Room.Button.position.z - 1.5f, "O jogador não atravessou o corredor: parou em z " + farthest);
                finished = true;
            }
            mock.StartCoroutine(Whole());
            limit = Time.realtimeSinceStartup + 120f;
            while (!finished && Time.realtimeSinceStartup < limit) yield return 0.2f;
            Check(finished, "A volta pela maquete não terminou");

            FinalRun.Put(hero, final.Room.Button.position - Vector3.forward);
            yield return 0.5f;
            Check(final.PressButton(), "O botão não respondeu com a maquete");
            if (photos)
            {
                yield return 3.5f;
                var last = shot("d-depois-do-botao");
                bool taken = false;
                IEnumerator Last() { yield return last; taken = true; }
                mock.StartCoroutine(Last());
                while (!taken) yield return 0.2f;
                views.Clean();
            }
        }

        static IEnumerator Picture(string name)
        {
            yield return new WaitForSecondsRealtime(0.25f);
            string path = Path.Combine(PhotoDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            float limit = Time.realtimeSinceStartup + 5f;
            while (!File.Exists(path) && Time.realtimeSinceStartup < limit) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
        }
    }
}
