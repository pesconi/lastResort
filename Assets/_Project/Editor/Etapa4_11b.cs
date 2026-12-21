using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Entrega 4.11b (animação dos números de dano). <c>CreateAssets</c> cria <c>Dados/Resources/AjustesNumerosDano</c>.
    /// <c>Quadros</c> (sem <c>-quit</c>, com gráficos) congela o relógio dos números e fotografa 10 instantes da vida de um
    /// golpe causado e de um dano tomado; monta a tira em <c>capturas-4-11b/tira.png</c>.
    /// </summary>
    public static partial class Etapa4_11
    {
        const string TuningPath = "Assets/_Project/Dados/Resources/AjustesNumerosDano.asset";
        const string StripDir = @"C:\Projects\lastResort-builds\capturas-4-11b";

        public static void CreateAssets()
        {
            if (AssetDatabase.LoadAssetAtPath<DamageNumberTuning>(TuningPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DamageNumberTuning>(), TuningPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa4_11b] Asset criado/conferido: " + TuningPath);
            EditorApplication.Exit(0);
        }

        const int Frames = 10;

        public static void Quadros()
        {
            Directory.CreateDirectory(StripDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-quadros411-" + Guid.NewGuid().ToString("N"));
            int phase = 0, scenario = 0, frame = 0, wait = 0;
            bool done = false, inGame = false;
            float start = -1f, since = 0f, clock = 0f;
            Etapa4_3a.GameViewSizes views = null;
            var tuning = DamageNumberTuning.Current;
            var cropCenters = new List<Vector2>();
            Vector3 anchor = default;
            var names = new[] { "golpe", "tomado" };

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Quadros4_11b", int.MaxValue, (f, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = since = now;
                if (now - start > 200f) { errors.Add("Tempo esgotado"); Finish(errors, false); return; }
                if (views == null) views = new Etapa4_3a.GameViewSizes();
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || f < 3 || now - since < 0.3f) return;
                    views.Select(new Vector2Int(1920, 1080));
                    Directory.CreateDirectory(folder);
                    TestStart.Activate(TestStartMode.NewEnemies, folder);
                    menu.StartTestIfPending();
                    DamageNumbers.Ensure();
                    DisplayOptions.Reload();
                    inGame = true;
                    since = now;
                    return;
                }
                if (player == null) return;
                player.Combatant.ExternalInvulnerable = true;
                if (memory != null && memory.IsShowing) { memory.Skip(); since = now; return; }
                views.Repaint();
                switch (phase)
                {
                    case 0: // espera a luta e escolhe o alvo
                        if (now - since < 2.5f) return;
                        phase = 1;
                        return;
                    case 1: // novo número: relógio congelado em t=0
                    {
                        DamageNumbers.ClearAll();
                        clock = 0f;
                        DamageNumbers.Clock = () => clock;
                        if (scenario == 0)
                        {
                            var enemy = Object.FindObjectsByType<EnemyBrain>().Where(e => e != null && !e.Combatant.IsDead).OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).FirstOrDefault();
                            if (enemy == null) { errors.Add("Sem inimigo vivo"); Finish(errors, false); return; }
                            anchor = enemy.Combatant.HeadPoint;
                            Vector3 away = (enemy.transform.position - player.transform.position).normalized;
                            DamageNumbers.Show(NumberKind.Dealt, NumberLayer.Life, 25, anchor, false, away);
                        }
                        else
                        {
                            anchor = player.Combatant.HeadPoint;
                            DamageNumbers.Show(NumberKind.Taken, NumberLayer.Life, 56, anchor, false, new Vector3(1f, 0f, 0.3f));
                        }
                        cropCenters.Add(Camera.main.WorldToScreenPoint(anchor + Vector3.down * (tuning.spawnBelowHead * 0.4f)));
                        frame = 0; wait = 0;
                        phase = 2;
                        return;
                    }
                    case 2: // fotografa cada instante (2 quadros de espera para a tela assentar)
                    {
                        float life = DamageNumberModel.Style(scenario == 0 ? NumberKind.Dealt : NumberKind.Taken, NumberLayer.Life, scenario == 0 ? NumberTier.Normal : NumberTier.High, tuning).duration;
                        clock = life * 0.96f * frame / (Frames - 1);
                        if (wait == 0) { wait = 1; return; }
                        if (wait == 1) { wait = 2; ScreenCapture.CaptureScreenshot(Path.Combine(StripDir, names[scenario] + "_" + frame.ToString("00") + ".png")); return; }
                        if (wait < 4) { wait++; return; }
                        wait = 0;
                        frame++;
                        if (frame < Frames) return;
                        scenario++;
                        phase = scenario >= names.Length ? 3 : 1;
                        return;
                    }
                    case 3:
                        BuildStrip(cropCenters, names, tuning, errors);
                        Finish(errors, true);
                        return;
                }
            }, null);

            void Finish(List<string> errors, bool ok)
            {
                done = true;
                DamageNumbers.Clock = null;
                views?.Clean();
                Debug.Log("[Quadros4_11b] Tira em " + StripDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Quadros4_11b] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && ok ? 0 : 1);
            }
        }

        static void BuildStrip(List<Vector2> centers, string[] names, DamageNumberTuning tuning, List<string> errors)
        {
            const int w = 230, h = 200;
            var strip = new Texture2D(w * Frames, h * names.Length, TextureFormat.RGB24, false);
            for (int s = 0; s < names.Length; s++)
                for (int i = 0; i < Frames; i++)
                {
                    string path = Path.Combine(StripDir, names[s] + "_" + i.ToString("00") + ".png");
                    if (!File.Exists(path)) { errors.Add("Falta " + path); continue; }
                    var src = new Texture2D(2, 2);
                    src.LoadImage(File.ReadAllBytes(path));
                    int x = Mathf.Clamp((int)centers[s].x - w / 2, 0, src.width - w);
                    int y = Mathf.Clamp((int)centers[s].y - h / 2 + 30, 0, src.height - h);
                    var px = src.GetPixels(x, y, w, h);
                    // linha 0 do topo = primeiro cenário (a textura cresce de baixo para cima)
                    strip.SetPixels(i * w, (names.Length - 1 - s) * h, w, h, px);
                    Object.DestroyImmediate(src);
                }
            strip.Apply();
            File.WriteAllBytes(Path.Combine(StripDir, "tira.png"), strip.EncodeToPNG());
            Object.DestroyImmediate(strip);
        }
    }
}
