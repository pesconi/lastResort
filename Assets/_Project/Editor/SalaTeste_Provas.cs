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
    /// <summary>Capturas e fumaça do cenário novo nas salas do setor 1 (sem <c>-quit</c>, com placa).</summary>
    public static partial class SalaTeste
    {
        static string PhotoDir => "C:/Projects/lastResort-builds/capturas-cenario" + (SceneryProof.Sector2Test ? "2" : "");

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("Cenario", 900f, PhotoScript, onlyCivilians: false, mode: TestStartMode.Scenery);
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
            run.StartCoroutine(run.Tour());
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
            ArteA1.RunScript("Cenario", 900f, SmokeScript, onlyCivilians: false, mode: TestStartMode.Scenery);

        static IEnumerator<float> SmokeScript(List<string> errors) => SmokeSector(1, errors);

        /// <summary>O setor inteiro pelo piloto e depois as doze salas, uma a uma.</summary>
        static IEnumerator<float> SmokeSector(int sector, List<string> errors)
        {
            while (SceneryProof.Instance == null) yield return 0.2f;
            yield return 1f;
            if (RunState.Sector != sector || RunState.Index != 0) errors.Add("O atalho deveria começar na entrada do setor " + sector + ", não no setor " + RunState.Sector + ", altura " + RunState.Index);

            // O piloto joga o setor da entrada à sala do chefão, sempre com o cenário novo.
            var pilot = AutoPlay.Attach(4f);
            var seen = new List<string>();
            float limit = Time.realtimeSinceStartup + 540f;
            while (!RunState.IsBossRoom && Time.realtimeSinceStartup < limit)
            {
                var here = SceneryProof.Instance;
                if (here != null && here.IsOn && !seen.Contains(here.Scenery.title)) seen.Add(here.Scenery.title);
                yield return 0.25f;
            }
            if (!RunState.IsBossRoom) errors.Add("O piloto não chegou ao chefão: altura " + RunState.Index);
            if (seen.Count < RunState.Index) errors.Add("Sala sem o cenário novo: " + RunState.Index + " alturas, " + string.Join(", ", seen));
            Debug.Log("[Cenario] piloto: salas " + pilot.RoomsCleared + ", ajudas " + pilot.Assists + "; " + string.Join(", ", seen));
            AutoPlay.Detach();
            yield return 1f;

            for (int room = 0; room < SceneryRun.RoomCount; room++)
            {
                var before = SceneryProof.Instance;
                SceneryRun.Load(room);
                yield return 0.2f;
                float wait = Time.realtimeSinceStartup + 20f;
                while ((SceneryProof.Instance == null || SceneryProof.Instance == before) && Time.realtimeSinceStartup < wait) yield return 0.2f;
                yield return 1f;
                foreach (float step in CheckRoom(room, errors)) yield return step;
            }
            SceneryProof.ForcedRoom = -1;
        }

        static IEnumerable<float> CheckRoom(int index, List<string> errors)
        {
            var proof = SceneryProof.Instance;
            void Check(bool ok, string what) { if (!ok) errors.Add("Sala " + index + ": " + what); }
            Check(proof != null && proof.IsOn && proof.Scenery.room == index, "sem o cenário novo");
            if (proof == null) yield break;

            string with = Blocks(), mesh = Mesh();
            Check(proof.GetComponentsInChildren<Collider>(true).Length == 0, "peça nova com colisor");
            var room = Object.FindAnyObjectByType<RoomLayout>();
            var leftover = room.GetComponentsInChildren<Renderer>().Concat(GameObject.Find("Arena").GetComponentsInChildren<Renderer>())
                .Where(r => r.enabled && !IsNew(r.transform) && !proof.IsKept(r.transform)).Select(r => r.name).Distinct().ToArray();
            Check(leftover.Length == 0, "desenho antigo à mostra: " + string.Join(", ", leftover));

            proof.Set(false);
            yield return 0.2f;
            Check(Blocks() == with, "os blocos de colisão mudaram com o cenário");
            Check(Mesh() == mesh, "a malha de navegação mudou com o cenário");
            Check(!Object.FindObjectsByType<Renderer>().Any(r => r.enabled && IsNew(r.transform)), "peça nova à mostra com o cenário antigo");
            proof.Set(true);

            var exit = Object.FindAnyObjectByType<RoomExit>();
            Check(new[] { exit.ClosedVisual, exit.OpenVisual }.Any(v => v.GetComponentsInChildren<Renderer>().Any(r => r.enabled)), "a porta nova não aparece");
            Debug.Log("[Cenario] sala " + index + " " + proof.Scenery.title + ": blocos " + with.Split('\n').Length + ", peças novas " + proof.GetComponentsInChildren<MeshFilter>().Length);
        }

        static bool IsNew(Transform piece)
        {
            for (; piece != null; piece = piece.parent)
                if (piece.name.StartsWith("Cenario_") || piece.name == "PortaFechada(Clone)" || piece.name == "PortaAberta(Clone)") return true;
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
