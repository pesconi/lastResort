using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    public static partial class Etapa4_3d
    {
        static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080), new Vector2Int(3440, 1440),
        };

        sealed class Shot
        {
            public string file;
            public string[] taken = new string[0];
            public string[] fusionsTaken = new string[0];
            public string select;
        }

        /// <summary>Capturas (sem <c>-quit</c>, com gráficos): a tela de escolha com uma fusão dourada e a HUD com as fusões já pegas.</summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura43d-" + Guid.NewGuid().ToString("N"));
            var plan = new[]
            {
                new Shot { file = "01_escolha_com_fusao", taken = new[] { "PassoLeve", "Reflexo", "LaminaAfiada" }, select = "Corrida" },
                new Shot { file = "02_escolha_com_fusoes_na_hud", taken = new[] { "PassoLeve", "Reflexo", "CascoReforcado", "Calo", "Impacto", "Investida", "Alcance" },
                    fusionsTaken = new[] { "Corrida", "Cicatriz" }, select = "Contra a parede" },
            };
            var args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-lr-fotos");
            if (arg >= 0 && arg + 1 < args.Length) plan = plan.Where(p => args[arg + 1].Split(',').Any(p.file.StartsWith)).ToArray();
            int shot = 0, size = 0, hold = 0;
            bool done = false, menuPending = true, ready = false;
            float start = -1f, since = 0f;
            Etapa4_3a.GameViewSizes views = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_3d", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = since = now;
                if (now - start > 400f) { errors.Add("Tempo esgotado na captura " + plan[shot].file); Finish(errors); return; }
                if (views == null) views = new Etapa4_3a.GameViewSizes();
                var current = plan[shot];
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var screen = Object.FindAnyObjectByType<UpgradeScreen>();
                if (menuPending)
                {
                    if (menu == null || frame < 3 || now - since < 0.3f) return;
                    views.Select(Sizes[1]);
                    TestStart.Activate(TestStartMode.Sector1, folder);
                    menu.StartTestIfPending();
                    menuPending = false;
                    ready = false;
                    size = 0;
                    since = now;
                    return;
                }
                if (menu != null || screen == null || player == null) return;
                if (!ready)
                {
                    player.Combatant.ExternalInvulnerable = true;
                    var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                    if (memory != null && memory.IsShowing) { memory.Skip(); since = now; return; }
                    if (now - since < 0.8f) return;
                    var original = (UpgradeCatalog)CatalogField.GetValue(screen);
                    if (RunState.Upgrades.Count == 0 && (current.taken.Length > 0 || current.fusionsTaken.Length > 0))
                    {
                        foreach (var name in current.taken) RunState.AddUpgrade(original.upgrades.First(u => u.name == name));
                        foreach (var name in current.fusionsTaken) RunState.AddUpgrade(original.fusions.First(f => f.displayName == name));
                        player.ApplyUpgrades(RunState.Upgrades);
                    }
                    if (!screen.IsShowing)
                    {
                        var copy = Object.Instantiate(original);
                        copy.rules = Object.Instantiate(original.RulesOrDefault);
                        copy.rules.rareChance = 0f; copy.rules.weakChance = 0f; copy.rules.pactChance = 0f; copy.rules.dilemmaChance = 0f;
                        CatalogField.SetValue(screen, copy);
                        screen.Open();
                        for (int i = 0; i < screen.Cards.Count; i++)
                            if (screen.Cards[i].IsFusion && screen.Cards[i].data.displayName == current.select) screen.Select(i);
                        since = now;
                        return;
                    }
                    if (!screen.AnimationDone || now - since < 0.9f) return;
                    ready = true;
                    Time.timeScale = 0f;
                    views.Select(Sizes[size]);
                    hold = 0;
                    return;
                }

                hold++;
                views.Repaint();
                if (hold < 8) return;
                if (hold == 8)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, current.file + "_" + Sizes[size].x + "x" + Sizes[size].y + ".png"));
                    return;
                }
                if (hold < 14) return;
                hold = 0;
                size++;
                if (size < Sizes.Length) { views.Select(Sizes[size]); return; }
                Time.timeScale = 1f;
                shot++;
                if (shot >= plan.Length) { Finish(errors); return; }
                Object.FindAnyObjectByType<RoomDirector>().QuitToMenu("Menu");
                menuPending = true;
                since = now;
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                views?.Clean();
                Debug.Log("[Capturas4_3d] Capturas em " + CaptureDir + " (" + shot + " de " + plan.Length + "); erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_3d] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && shot >= plan.Length ? 0 : 1);
            }
        }
    }
}
