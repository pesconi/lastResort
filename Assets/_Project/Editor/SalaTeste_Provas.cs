using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Core;
using LastResort.Diagnostics;
using LastResort.Room;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>Capturas e fumaça da sala de teste do cenário (sem <c>-quit</c>, com placa).</summary>
    public static partial class SalaTeste
    {
        const string PhotoDir = "C:/Projects/lastResort-builds/capturas-cenario";

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("Cenario", 200f, PhotoScript, onlyCivilians: false, mode: TestStartMode.Scenery);
        }

        static IEnumerator<float> PhotoScript(List<string> errors)
        {
            Directory.CreateDirectory(PhotoDir);
            foreach (var old in Directory.GetFiles(PhotoDir)) File.Delete(old);
            ShaderUtil.allowAsyncCompilation = false; // sem isto o Editor desenha ciano enquanto compila
            var views = new Etapa4_3a.GameViewSizes();
            views.Select(new Vector2Int(1920, 1080));
            while (SceneryProof.Instance == null) yield return 0.2f;
            yield return 2f;
            var run = new GameObject("SceneryRun").AddComponent<SceneryRun>();
            run.Folder = PhotoDir;
            run.Shot = Picture;
            run.StartCoroutine(run.Photos());
            yield return 0.5f;
            while (!run.Finished) yield return 0.5f;
            views.Clean();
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

        public static void SmokeTest() =>
            ArteA1.RunScript("Cenario", 240f, SmokeScript, onlyCivilians: false, mode: TestStartMode.Scenery);

        static IEnumerator<float> SmokeScript(List<string> errors)
        {
            while (SceneryProof.Instance == null) yield return 0.2f;
            yield return 1f;
            var proof = SceneryProof.Instance;
            void Check(bool ok, string what) { if (!ok) errors.Add(what); }
            Check(proof.IsOn, "O cenário novo deveria começar ligado");
            Check(RunState.Index == SceneryProof.FirstRoomIndex, "Altura da sequência: " + RunState.Index);

            string with = Blocks(), mesh = Mesh();
            Check(proof.GetComponentsInChildren<Collider>(true).Length == 0, "Peça nova com colisor");
            var room = Object.FindAnyObjectByType<RoomLayout>();
            var leftover = room.GetComponentsInChildren<Renderer>().Concat(GameObject.Find("Arena").GetComponentsInChildren<Renderer>())
                .Where(r => r.enabled && !IsNew(r.transform)).Select(r => r.name).Distinct().ToArray();
            Check(leftover.Length == 0, "Desenho antigo à mostra: " + string.Join(", ", leftover));

            proof.Set(false);
            yield return 0.2f;
            Check(Blocks() == with, "Os blocos de colisão mudaram com o cenário");
            Check(Mesh() == mesh, "A malha de navegação mudou com o cenário");
            Check(!Object.FindObjectsByType<Renderer>().Any(r => r.enabled && IsNew(r.transform)), "Peça nova à mostra com o cenário antigo");
            proof.Set(true);

            var exit = Object.FindAnyObjectByType<RoomExit>();
            Check(exit.ClosedVisual.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "Porta nova fechada não aparece");
            Debug.Log("[Cenario] blocos " + with.Split('\n').Length + ", vértices da malha " + NavMesh.CalculateTriangulation().vertices.Length);

            // O piloto termina a sala com o cenário novo e chega à seguinte.
            var pilot = AutoPlay.Attach(4f);
            float limit = Time.realtimeSinceStartup + 120f;
            while (pilot.SceneLoads < 1 && Time.realtimeSinceStartup < limit) yield return 0.25f;
            Check(pilot.SceneLoads >= 1, "O piloto não terminou a sala");
            Debug.Log("[Cenario] piloto: salas " + pilot.RoomsCleared + ", ajudas " + pilot.Assists);
            AutoPlay.Detach();
            yield return 0.5f;
            Check(SceneryProof.Instance != null && SceneryProof.Instance != proof && SceneryProof.Instance.IsOn, "A sala seguinte veio sem o cenário novo");
        }

        static bool IsNew(Transform piece)
        {
            for (; piece != null; piece = piece.parent)
                if (piece.name == "Cenario(Clone)" || piece.name == "PortaFechada(Clone)" || piece.name == "PortaAberta(Clone)") return true;
            return false;
        }

        /// <summary>Tudo que barra o passo: o corpo de quem luta fica de fora, porque anda.</summary>
        static string Blocks() => string.Join("\n", Object.FindObjectsByType<Collider>()
            .Where(c => c.enabled && c.GetComponentInParent<LastResort.Combat.Combatant>() == null && c.GetComponentInParent<RoomLayout>() != null || c.enabled && c.transform.root.name == "Arena")
            .Select(c => c.name + " " + c.isTrigger + " " + c.bounds.center.ToString("F3") + c.bounds.size.ToString("F3")).OrderBy(s => s, StringComparer.Ordinal));

        static string Mesh()
        {
            var mesh = NavMesh.CalculateTriangulation();
            return string.Join(";", mesh.vertices.Select(v => v.ToString("F3"))) + string.Join(",", mesh.indices);
        }
    }
}
