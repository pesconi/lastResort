using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.3a: a HUD nova (<see cref="CombatHud"/> e <see cref="BossHud"/>). Fumaça (<c>-executeMethod
    /// LastResort.EditorTools.Etapa4_3a.SmokeTest</c>, sem <c>-quit</c>) e capturas em quatro tamanhos de tela
    /// (<c>Etapa4_3a.Capturas</c>). Tudo pelo atalho de teste, numa pasta temporária.
    /// </summary>
    public static class Etapa4_3a
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-3a";

        static UpgradeCatalog Upgrades() =>
            AssetDatabase.LoadAssetAtPath<UpgradeCatalog>("Assets/_Project/Dados/CatalogoMelhorias.asset");

        /// <summary>Põe melhorias na tentativa como se tivessem sido escolhidas.</summary>
        static void Give(PlayerController player, params int[] picks)
        {
            var all = Upgrades().upgrades;
            foreach (int pick in picks) RunState.AddUpgrade(all[pick % all.Length]);
            player.ApplyUpgrades(RunState.Upgrades);
        }

        static void Hurt(BossBrain boss, float fraction)
        {
            var health = boss.Combatant.Health;
            int damage = health.Current - Mathf.FloorToInt(health.Max * fraction);
            if (damage > 0) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, damage, Vector3.forward, 0f));
        }

        // ================================================================== Fumaça

        enum Step { Boss1, Hurt, Upgrades, Pause, Resumed, Death, Capsule, Boss2Memory, Boss2, Boss3, Corridor, WifeMemory, Button, Failing, Gone }

        public static void SmokeTest()
        {
            const float Timeout = 240f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca43a-" + Guid.NewGuid().ToString("N"));
            var step = Step.Boss1;
            bool menuPending = true, done = false, keepAlive = true;
            float start = -1f, since = 0f;
            TestStartMode wanted = TestStartMode.Boss1;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_3a", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = since = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado no passo " + step); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (menuPending)
                {
                    if (menu == null || frame < 3 || now - since < 0.3f) return;
                    TestStart.Activate(wanted, folder);
                    menu.StartTestIfPending();
                    menuPending = false;
                    since = now;
                    return;
                }
                if (menu != null || director == null || player == null) return;
                var hud = Object.FindAnyObjectByType<CombatHud>();
                var bossHud = Object.FindAnyObjectByType<BossHud>();
                if (hud == null || bossHud == null) { errors.Add("Cena sem a HUD"); Finish(errors); return; }
                if (keepAlive) player.Combatant.ExternalInvulnerable = true;
                bool showing = memory != null && memory.IsShowing;
                if (showing)
                {
                    if (now - since < 0.4f) return;
                    if (hud.Visible) errors.Add("A HUD aparece durante a memória (passo " + step + ")");
                    if (step != Step.WifeMemory && step != Step.Boss2Memory) { memory.Skip(); return; }
                }
                float waited = now - since;
                var boss = BossBrain.Current;

                switch (step)
                {
                    case Step.Boss1:
                        if (boss == null || waited < 1.5f) return;
                        CheckBasics(hud, player, errors);
                        if (hud.SectorText != "SETOR 1 · PORÃO") errors.Add("Setor na HUD: " + hud.SectorText);
                        if (hud.WeaponText != "Punhos") errors.Add("Arma na HUD: " + hud.WeaponText);
                        CheckBoss(bossHud, boss, "CHEFE DE SEGURANÇA", errors);
                        CheckVoice(hud, errors);
                        Hurt(boss, 0.85f);
                        Next(Step.Hurt);
                        return;
                    case Step.Hurt:
                        if (waited < 0.15f) return;
                        if (Mathf.Abs(bossHud.HealthShown - boss.HealthFraction) > 0.01f) errors.Add("Barra do chefão: " + bossHud.HealthShown + " x " + boss.HealthFraction);
                        if (bossHud.TrailShown <= bossHud.HealthShown + 0.05f) errors.Add("Sem o trecho claro do dano recente: " + bossHud.TrailShown);
                        Give(player, 0, 1, 0, 2, 0);
                        Next(Step.Upgrades);
                        return;
                    case Step.Upgrades:
                        if (waited < 0.3f) return;
                        var expected = HudText.Stack(RunState.Upgrades).Select(s => s.Upgrade.displayName + s.Badge).ToArray();
                        if (!hud.UpgradeEntries.SequenceEqual(expected) || hud.UpgradeTileCount != 3)
                            errors.Add("Melhorias na HUD: " + string.Join(", ", hud.UpgradeEntries) + " (esperado " + string.Join(", ", expected) + ")");
                        if (!expected[0].EndsWith("III")) errors.Add("A melhoria repetida não mostra o nível III: " + expected[0]);
                        CheckOverlap(hud, errors);
                        CheckBasics(hud, player, errors);
                        var pause = Object.FindAnyObjectByType<PauseScreen>();
                        pause.Open();
                        if (!pause.IsShowing) errors.Add("A pausa não abriu");
                        Next(Step.Pause);
                        return;
                    case Step.Pause:
                        if (waited < 0.4f) return;
                        var paused = Object.FindAnyObjectByType<PauseScreen>();
                        if (hud.Visible) errors.Add("A HUD aparece por baixo da pausa");
                        if (paused.Stats != HudText.PauseStats(RunStats.Clears, RunStats.Deaths)) errors.Add("Contagem na pausa: " + paused.Stats);
                        paused.Resume();
                        Next(Step.Resumed);
                        return;
                    case Step.Resumed:
                        if (waited < 0.3f) return;
                        if (!hud.Visible) errors.Add("A HUD não voltou depois da pausa");
                        keepAlive = false;
                        player.Combatant.ExternalInvulnerable = false;
                        player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                        Next(Step.Death);
                        return;
                    case Step.Death:
                        if (director.Status != RoomDirector.Outcome.PlayerDied)
                        {
                            if (waited > 3f) { errors.Add("O jogador não morreu"); Finish(errors); return; }
                            player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                            return;
                        }
                        if (!hud.CenterMessage.StartsWith("Morreu")) errors.Add("Sem o aviso de morte: " + hud.CenterMessage);
                        if (!hud.HealthText.StartsWith("0 /")) errors.Add("Vida depois de morrer: " + hud.HealthText);
                        Next(Step.Capsule);
                        return;
                    case Step.Capsule:
                        if (!RunState.IsCapsule || director.Status != RoomDirector.Outcome.Cleared || waited < 1f) return;
                        if (hud.UpgradeTileCount != 0) errors.Add("Melhorias da tentativa anterior continuam na HUD");
                        if (!hud.BannerMessage.StartsWith("Porta aberta")) errors.Add("Sem o aviso da porta: " + hud.BannerMessage);
                        if (bossHud.Showing) errors.Add("Barra de chefão sem chefão");
                        keepAlive = true;
                        director.QuitToMenu("Menu");
                        Restart(TestStartMode.Sector2, Step.Boss2Memory);
                        return;
                    case Step.Boss2Memory:
                        // A entrada do setor 2 abre a memória 8: a HUD some (conferido acima). Depois, a arena do chefão 2.
                        if (showing) { if (waited <= 0.8f) return; memory.Skip(); }
                        else if (waited <= 8f) return;
                        else errors.Add("A memória do setor 2 não abriu");
                        director.QuitToMenu("Menu");
                        Restart(TestStartMode.Boss2, Step.Boss2);
                        return;
                    case Step.Boss2:
                        if (boss == null || waited < 1.5f) return;
                        if (!hud.Visible) errors.Add("A HUD não voltou depois da memória");
                        CheckBoss(bossHud, boss, HudText.BossName(director.Sector.bossName), errors);
                        if (!hud.SectorText.StartsWith("SETOR 2")) errors.Add("Setor na HUD: " + hud.SectorText);
                        Hurt(boss, 0.3f);
                        director.QuitToMenu("Menu");
                        Restart(TestStartMode.Boss3, Step.Boss3);
                        return;
                    case Step.Boss3:
                        if (boss == null || waited < 1.5f) return;
                        CheckBoss(bossHud, boss, "SOMBRA ALTA", errors);
                        if (hud.SectorText != "SETOR 3 · NÚCLEO") errors.Add("Setor na HUD: " + hud.SectorText);
                        CheckOverlap(hud, errors);
                        director.QuitToMenu("Menu");
                        Restart(TestStartMode.Final, Step.Corridor);
                        return;
                    case Step.Corridor:
                        var final = Object.FindAnyObjectByType<FinalScene>();
                        if (final == null || !final.Active || waited < 1.5f) return;
                        if (!hud.Visible) errors.Add("Sem HUD no corredor antes do filtro cair");
                        if (hud.Failing) errors.Add("A HUD falha antes do botão");
                        Etapa3_4.Teleport(player, final.Room.Wife.position - Vector3.forward * 3.5f);
                        Next(Step.WifeMemory);
                        return;
                    case Step.WifeMemory:
                        if (showing) { if (waited > 0.8f) { memory.Skip(); Next(Step.Button); } return; }
                        if (waited > 10f) { errors.Add("A memória 21 não abriu"); Finish(errors); }
                        return;
                    case Step.Button:
                        var scene = Object.FindAnyObjectByType<FinalScene>();
                        if (waited < 0.5f) return;
                        if (!hud.Visible) errors.Add("Sem HUD no caminho do botão");
                        if (!scene.PressButton()) errors.Add("O botão não disparou");
                        Next(Step.Failing);
                        return;
                    case Step.Failing:
                        if (waited < 0.3f) return;
                        if (!hud.Failing) errors.Add("A HUD não falha quando o filtro cai");
                        Next(Step.Gone);
                        return;
                    case Step.Gone:
                        if (waited < HudFailure.Seconds + 0.4f) return;
                        if (hud.Visible || hud.Failing) errors.Add("A HUD não sumiu junto com o filtro");
                        Finish(errors);
                        return;
                }
            }, null);

            void Next(Step next)
            {
                Debug.Log("[Etapa4_3a] passo " + next);
                step = next;
                since = Time.unscaledTime;
            }

            void Restart(TestStartMode mode, Step next)
            {
                wanted = mode;
                menuPending = true;
                Next(next);
            }

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                Debug.Log("[Etapa4_3a] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_3a] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && step == Step.Gone ? 0 : 1);
            }
        }

        static void CheckBasics(CombatHud hud, PlayerController player, List<string> errors)
        {
            var health = player.Combatant.Health;
            if (!hud.Visible) errors.Add("A HUD não está na tela");
            if (hud.HealthText != health.Current + " / " + health.Max) errors.Add("Vida na HUD: " + hud.HealthText + " x " + health.Current + "/" + health.Max);
        }

        static void CheckBoss(BossHud hud, BossBrain boss, string name, List<string> errors)
        {
            if (!hud.Showing) { errors.Add("Sem a barra do chefão: " + name); return; }
            if (hud.NameText != name) errors.Add("Nome do chefão: " + hud.NameText + " (esperado " + name + ")");
            if (hud.PhaseMarks != boss.PhaseCount - 1 || hud.PhaseMarks < 1) errors.Add("Marcas de fase: " + hud.PhaseMarks);
            if (hud.LitPhase != boss.Phase) errors.Add("Fase acesa: " + hud.LitPhase + " x " + boss.Phase);
        }

        /// <summary>A área da legenda, na mesma tela em que a HUD está desenhada.</summary>
        static Rect VoiceArea(CombatHud hud) =>
            HudLayout.ToScreen(HudLayout.Voice(hud.CanvasSize), hud.ScreenSize.x, hud.ScreenSize.y);

        static void CheckVoice(CombatHud hud, List<string> errors)
        {
            var banner = Object.FindAnyObjectByType<VoiceBanner>();
            if (banner == null || banner.Current == null) errors.Add("A Voz não fala na arena do chefão");
            CheckOverlap(hud, errors);
        }

        /// <summary>Nenhum painel desenhado cobre a legenda da Voz nem outro painel.</summary>
        static void CheckOverlap(CombatHud hud, List<string> errors)
        {
            foreach (var graphic in hud.Content.GetComponentsInChildren<UnityEngine.UI.Graphic>())
                if (graphic.GetComponent<CanvasRenderer>() == null) { errors.Add("Peça da HUD sem CanvasRenderer (não aparece): " + graphic.name); break; }
            var areas = hud.PanelAreas();
            if (areas.Count < 3) { errors.Add("Painéis da HUD: " + areas.Count); return; }
            var voice = VoiceArea(hud);
            for (int i = 0; i < areas.Count; i++)
            {
                if (areas[i].area.Overlaps(voice)) errors.Add(areas[i].name + " cobre a legenda da Voz: " + areas[i].area + " x " + voice);
                for (int j = i + 1; j < areas.Count; j++)
                    if (areas[i].area.Overlaps(areas[j].area)) errors.Add(areas[i].name + " cobre " + areas[j].name);
            }
        }

        // ================================================================== Capturas

        static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080),
        };

        /// <summary>Tamanhos fixos na janela de jogo do Editor (API interna): criados para as fotos e removidos no fim.</summary>
        internal sealed class GameViewSizes
        {
            readonly object group;
            readonly Type sizeType, kindType;
            readonly EditorWindow window;
            readonly List<int> added = new List<int>();

            public GameViewSizes()
            {
                var editor = typeof(Editor).Assembly;
                var sizes = editor.GetType("UnityEditor.GameViewSizes");
                var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizes);
                var instance = singleton.GetProperty("instance").GetValue(null);
                group = sizes.GetProperty("currentGroup").GetValue(instance);
                sizeType = editor.GetType("UnityEditor.GameViewSize");
                kindType = editor.GetType("UnityEditor.GameViewSizeType");
                window = EditorWindow.GetWindow(editor.GetType("UnityEditor.GameView"));
            }

            public void Select(Vector2Int size)
            {
                var item = Activator.CreateInstance(sizeType, Enum.ToObject(kindType, 1) /* resolução fixa */, size.x, size.y, "lr " + size.x + "x" + size.y);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { item });
                int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
                added.Add(index);
                window.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(window, index);
                window.Repaint();
            }

            public void Repaint() => window.Repaint();

            public void Clean()
            {
                var remove = group.GetType().GetMethod("RemoveCustomSize");
                for (int i = added.Count - 1; i >= 0; i--) remove.Invoke(group, new object[] { added[i] });
                added.Clear();
            }
        }

        sealed class Shot
        {
            public string file;
            public TestStartMode mode;
            public int[] upgrades;
            public float bossHealth = -1f; // fração a que o chefão desce antes da foto
            public float wait = 2.5f;
            public bool pause, pick, final, failing, allSizes = true;
        }

        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura43a-" + Guid.NewGuid().ToString("N"));
            var many = Enumerable.Range(0, 20).Concat(new[] { 0, 0, 3, 3, 7 }).ToArray();
            var plan = new[]
            {
                new Shot { file = "01_luta_comum", mode = TestStartMode.NewEnemies, upgrades = new[] { 0, 6, 0, 12 } },
                new Shot { file = "02_luta_muitas_melhorias", mode = TestStartMode.NewEnemies, upgrades = many },
                new Shot { file = "03_chefao1", mode = TestStartMode.Boss1, upgrades = new[] { 1, 1, 8 }, bossHealth = 0.82f },
                new Shot { file = "04_chefao2", mode = TestStartMode.Boss2, upgrades = new[] { 2, 9 }, bossHealth = 0.5f },
                new Shot { file = "05_chefao3", mode = TestStartMode.Boss3, upgrades = new[] { 0, 0, 5, 11, 11, 11, 14 }, bossHealth = 0.2f },
                new Shot { file = "06_pausa", mode = TestStartMode.NewEnemies, upgrades = new[] { 0, 6 }, pause = true },
                new Shot { file = "07_escolha_de_melhoria", mode = TestStartMode.NewEnemies, upgrades = new[] { 0, 6, 0, 12 }, pick = true },
                new Shot { file = "08_final_corredor", mode = TestStartMode.Final, upgrades = new[] { 0, 6, 12 }, final = true },
                new Shot { file = "09_final_hud_falhando", mode = TestStartMode.Final, upgrades = new[] { 0, 6, 12 }, final = true, failing = true, wait = 0.3f, allSizes = false },
                new Shot { file = "10_final_sem_hud", mode = TestStartMode.Final, final = true, failing = true, wait = HudFailure.Seconds + 1.6f, allSizes = false },
                new Shot { file = "11_capsula", mode = TestStartMode.Sector1 }, // aviso da porta e das melhorias do corpo
            };
            // "-lr-fotos 07,08" refaz só as cenas cujo nome começa por um desses números.
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-lr-fotos");
            if (at >= 0 && at + 1 < args.Length) plan = plan.Where(p => args[at + 1].Split(',').Any(p.file.StartsWith)).ToArray();
            GameViewSizes views = null;
            int shot = 0, size = 0, hold = 0;
            bool done = false, menuPending = true, ready = false;
            float start = -1f, since = 0f, pressedAt = -1f;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_3a", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = since = now;
                if (now - start > 420f) { errors.Add("Tempo esgotado na captura " + plan[shot].file); Finish(errors); return; }
                if (views == null) views = new GameViewSizes();
                var current = plan[shot];
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (menuPending)
                {
                    if (menu == null || frame < 3 || now - since < 0.3f) return;
                    views.Select(Sizes[1]);
                    TestStart.Activate(current.mode, folder);
                    menu.StartTestIfPending();
                    menuPending = false;
                    ready = false;
                    pressedAt = -1f;
                    size = current.allSizes ? 0 : 1;
                    since = now;
                    return;
                }
                if (menu != null || director == null || player == null) return;
                if (!ready)
                {
                    player.Combatant.ExternalInvulnerable = true;
                    if (memory != null && memory.IsShowing) { memory.Skip(); since = now; return; }
                    if (now - since < 0.8f) return;
                    var scene = Object.FindAnyObjectByType<FinalScene>();
                    if (current.failing)
                    {
                        // O botão só vale depois da memória diante da esposa.
                        if (pressedAt < 0f)
                        {
                            if (scene.Sequence.Stage == FinalStage.Corridor) { Etapa3_4.Teleport(player, scene.Room.Wife.position - Vector3.forward * 3.5f); return; }
                            if (!scene.PressButton()) return;
                            pressedAt = now;
                        }
                        if (now - pressedAt < current.wait) return;
                    }
                    else
                    {
                        if (current.upgrades != null && RunState.Upgrades.Count == 0) Give(player, current.upgrades);
                        var boss = BossBrain.Current;
                        if (current.bossHealth >= 0f)
                        {
                            if (boss == null) return;
                            if (boss.HealthFraction > current.bossHealth + 0.08f) { Hurt(boss, current.bossHealth + 0.08f); since = now; return; }
                            if (now - since < current.wait) return;
                            Hurt(boss, current.bossHealth); // o último golpe fica no trecho claro
                        }
                        else if (now - since < current.wait) return;
                        if (current.pause) Object.FindAnyObjectByType<PauseScreen>().Open();
                        if (current.pick)
                        {
                            foreach (var enemy in Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                                if (!enemy.Combatant.IsDead) enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                            var screen = Object.FindAnyObjectByType<UpgradeScreen>();
                            if (!screen.IsShowing) return;
                        }
                    }
                    ready = true;
                    // A falha anda em tempo real: fotografa já, sem trocar de tamanho (o 1920x1080 está selecionado).
                    hold = current.failing ? 5 : 0;
                    if (current.failing) return;
                    Time.timeScale = 0f;
                    views.Select(Sizes[size]);
                    return;
                }

                // Espera a janela redesenhar no tamanho novo, fotografa e passa ao próximo.
                hold++;
                views.Repaint(); // sem isto a janela pode demorar a desenhar, e a foto sai tarde
                if (hold < 6) return;
                if (hold == 6)
                {
                    if (current.failing) Debug.Log("[Capturas4_3a] " + current.file + ": " + (now - pressedAt).ToString("0.00") + " s depois do botão, HUD falhando: " + Object.FindAnyObjectByType<CombatHud>().Failing);
                    ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, current.file + "_" + Sizes[size].x + "x" + Sizes[size].y + ".png"));
                    return;
                }
                if (hold < 12) return;
                hold = 0;
                size++;
                if (current.allSizes && size < Sizes.Length) { views.Select(Sizes[size]); return; }
                Time.timeScale = 1f;
                shot++;
                if (shot >= plan.Length) { Finish(errors); return; }
                director.QuitToMenu("Menu");
                menuPending = true;
                since = now;
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                if (views != null) views.Clean();
                Debug.Log("[Capturas4_3a] Capturas em " + CaptureDir + " (" + shot + " de " + plan.Length + "); erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_3a] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && shot >= plan.Length ? 0 : 1);
            }
        }
    }
}
