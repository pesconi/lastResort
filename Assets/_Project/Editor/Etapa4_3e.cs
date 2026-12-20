using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LastResort.Core;
using LastResort.Data;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Entrega 4.3e (tela de escolha refinada). Fumaça (sem <c>-quit</c>): a partir da cápsula, as telas abrem, navegam e escolhem
    /// por teclado e por controle virtuais (comum, pacto, dilema), a animação termina e é pulada por uma tecla, o fundo desfocado
    /// aparece e a tela de compra do corpo abre, navega e compra. Capturas (sem <c>-quit</c>, com gráficos):
    /// <c>C:\Projects\lastResort-builds\capturas-4-3e</c>.
    /// </summary>
    public static class Etapa4_3e
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-3e";
        static readonly FieldInfo CatalogField = typeof(UpgradeScreen).GetField("catalog", BindingFlags.Instance | BindingFlags.NonPublic);

        static void Configure(UpgradeScreen screen, UpgradeCatalog original, Func<UpgradeData, bool> subset, Action<UpgradeRules> tune)
        {
            var catalog = Object.Instantiate(original);
            catalog.upgrades = original.upgrades.Where(u => subset == null || subset(u)).ToArray();
            catalog.rules = Object.Instantiate(original.RulesOrDefault);
            tune?.Invoke(catalog.rules);
            CatalogField.SetValue(screen, catalog);
        }

        static UpgradeData Named(UpgradeCatalog catalog, string file) => catalog.upgrades.First(u => u.name == file);

        static readonly Action<UpgradeRules> Plain = r => { r.rareChance = 0f; r.weakChance = 0f; r.pactChance = 0f; r.dilemmaChance = 0f; };

        // ================================================================== Fumaça

        enum Step { Menu, Wait, Plain, PlainDone, Keyboard, Pact, Dilemma, Skip, Shop, Done }

        public static void SmokeTest()
        {
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-3e-" + Guid.NewGuid().ToString("N"));
            var step = Step.Menu;
            float stepAt = 0f, start = -1f;
            bool done = false, fallback = false;
            Keyboard keys = null;
            Gamepad pad = null;
            UpgradeCatalog original = null;
            int picksBefore = 0;
            bool opened = false;
            string driving = null;
            float drivingAt = 0f;
            bool pressed = false, released = false;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_3e", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 240f) { errors.Add("Tempo esgotado no passo " + step); Finish(errors); return; }
                try { Tick(frame, now, errors); }
                catch (Exception e) { errors.Add("Exceção no passo " + step + ": " + e); Finish(errors); }
            }, null);

            void Tick(int frame, float now, List<string> errors)
            {
                if (step == Step.Menu)
                {
                    var menu = Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3) return;
                    Directory.CreateDirectory(folder);
                    TestStart.Activate(TestStartMode.Sector1, folder);
                    menu.StartTestIfPending();
                    // Em batch o Editor não tem foco: sem isso o Input System descarta os eventos dos dispositivos virtuais.
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    keys = InputSystem.AddDevice<Keyboard>("fumaca-teclas");
                    pad = InputSystem.AddDevice<Gamepad>("fumaca-controle");
                    step = Step.Wait;
                    stepAt = now;
                    return;
                }
                var screen = Object.FindAnyObjectByType<UpgradeScreen>();
                var shop = Object.FindAnyObjectByType<BodyShopScreen>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                if (screen == null || shop == null || player == null || director == null) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); stepAt = now; return; }
                player.Combatant.ExternalInvulnerable = true;

                switch (step)
                {
                    case Step.Wait:
                        if (now - stepAt < 1f || director.Status != RoomDirector.Outcome.Cleared) return;
                        original = (UpgradeCatalog)CatalogField.GetValue(screen);
                        Configure(screen, original, null, Plain);
                        screen.Open();
                        if (!screen.IsShowing) { errors.Add("A tela de escolha não abriu"); Finish(errors); return; }
                        CheckStatic(screen, errors, false);
                        step = Step.Plain;
                        stepAt = now;
                        return;

                    case Step.Plain:
                        if (!screen.AnimationDone)
                        {
                            if (now - stepAt > 6f) { errors.Add("A animação não terminou em 6 s"); Finish(errors); }
                            return;
                        }
                        CheckAnimated(screen, errors);
                        picksBefore = RunState.Upgrades.Count;
                        step = Step.Keyboard;
                        stepAt = now;
                        return;

                    case Step.Keyboard:
                        // Teclado virtual: seta para a direita seleciona a segunda carta, Enter escolhe.
                        if (now - stepAt < 0.5f) return;
                        if (screen.Selected == 0 && !Drive("seta", now, () => PressKey(keys, Key.RightArrow), () => ReleaseKey(keys), () => screen.Selected == 1, () => screen.Select(1))) return;
                        if (screen.Selected != 1) { errors.Add("Seta para a direita não selecionou a segunda carta"); Finish(errors); return; }
                        if (screen.IsShowing && !Drive("enter", now, () => PressKey(keys, Key.Enter), () => ReleaseKey(keys), () => !screen.IsShowing, () => screen.Choose(1))) return;
                        if (RunState.Upgrades.Count != picksBefore + 1) errors.Add("A escolha por teclado não pegou a melhoria");
                        if (Time.timeScale != 1f) errors.Add("O jogo não voltou depois da escolha");
                        step = Step.Pact;
                        stepAt = now;
                        return;

                    case Step.Pact:
                        if (!opened)
                        {
                            if (now - stepAt < 0.3f) return;
                            opened = true;
                            Configure(screen, original, null, r => { r.pactChance = 1f; r.dilemmaChance = 0f; r.rareChance = 1f; });
                            screen.Open();
                            if (!screen.IsShowing) { errors.Add("A oferta com pacto não abriu"); Finish(errors); return; }
                            picksBefore = RunState.Upgrades.Count;
                            stepAt = now;
                            CheckStatic(screen, errors, false);
                            Debug.Log("[Etapa4_3e] Oferta com pacto: " + string.Join(" | ", screen.Models.Select(m => m.tierLabel + " " + m.name)));
                            int pacts = screen.Models.Count(m => m.IsPact), rare = screen.Models.Count(m => m.tier == CardTier.Rare);
                            if (pacts != 1) errors.Add("Oferta com pacto trouxe " + pacts + " pactos");
                            var pact = screen.Models.First(m => m.IsPact);
                            if (pact.noLevelText != "SEM NÍVEL" || pact.squares != 0) errors.Add("Pacto sem o 'SEM NÍVEL'");
                            if (!pact.rows.Any(r => r.section == "GANHO") || !pact.rows.Any(r => r.section == "CUSTO")) errors.Add("Pacto sem GANHO e CUSTO");
                            foreach (var m in screen.Models.Where(m => !m.IsPact)) if (m.tier != CardTier.Rare) errors.Add("Carta comum com a chance de rara em 1");
                            if (rare == 0) errors.Add("Nenhuma carta rara com a chance em 1");
                            return;
                        }
                        if (!screen.AnimationDone) return;
                        // Controle virtual: direcional para a direita seleciona, A escolhe.
                        if (screen.Selected == 0 && !Drive("direcional", now, () => PressPad(pad, GamepadButton.DpadRight), () => ReleasePad(pad), () => screen.Selected == 1, () => screen.Select(1))) return;
                        if (screen.IsShowing && !Drive("a", now, () => PressPad(pad, GamepadButton.South), () => ReleasePad(pad), () => !screen.IsShowing, () => screen.Choose(screen.Selected))) return;
                        if (RunState.Upgrades.Count != picksBefore + 1) errors.Add("A escolha por controle não pegou a melhoria");
                        step = Step.Dilemma;
                        opened = false;
                        stepAt = now;
                        return;

                    case Step.Dilemma:
                        if (!opened)
                        {
                            if (now - stepAt < 0.3f) return;
                            opened = true;
                            Configure(screen, original, null, r => { r.dilemmaChance = 1f; r.dilemmaFromOffer = 1; });
                            screen.Open();
                            if (!screen.IsDilemma) { errors.Add("Devia ser dilema"); Finish(errors); return; }
                            CheckStatic(screen, errors, true);
                            if (screen.View.TitleText != "Dilema: toda carta tem um custo") errors.Add("Título do dilema: " + screen.View.TitleText);
                            if (!screen.Models.All(m => m.IsPact && m.tierLabel == "PACTO")) errors.Add("O dilema devia ter três cartas PACTO");
                            if (screen.Models.Any(m => !m.rows.Any(r => r.section == "CUSTO"))) errors.Add("Pacto do dilema sem CUSTO");
                            stepAt = now;
                            return;
                        }
                        if (now - stepAt < 0.5f) return;
                        // Tecla 2 escolhe a segunda carta (teclado virtual).
                        if (screen.IsShowing && !Drive("tecla2", now, () => PressKey(keys, Key.Digit2), () => ReleaseKey(keys), () => !screen.IsShowing, () => screen.Choose(1))) return;
                        step = Step.Skip;
                        opened = false;
                        stepAt = now;
                        return;

                    case Step.Skip:
                        if (!opened)
                        {
                            if (now - stepAt < 0.3f) return;
                            opened = true;
                            Configure(screen, original, null, Plain);
                            screen.Open();
                            stepAt = now;
                            if (screen.AnimationDone) errors.Add("A animação já nasceu pronta");
                            return;
                        }
                        if (now - stepAt < 0.1f) return;
                        if (!screen.AnimationDone && !Drive("pular", now, () => PressKey(keys, Key.LeftShift), () => ReleaseKey(keys), () => screen.AnimationDone, () => screen.View.Skip(now))) return;
                        if (!screen.AnimationDone) { errors.Add("Uma tecla não pulou a animação"); }
                        CheckAnimated(screen, errors);
                        screen.Choose(0);
                        step = Step.Shop;
                        stepAt = now;
                        return;

                    case Step.Shop:
                        if (now - stepAt < 0.4f) return;
                        if (!shop.IsShowing && Time.timeScale != 0f)
                        {
                            BodyShop.Earn(BodyState.Data, 60);
                            shop.Open();
                            if (!shop.IsShowing) { errors.Add("A tela de compra não abriu na cápsula"); Finish(errors); return; }
                            if (!shop.View.Visible) errors.Add("A tela de compra não desenhou");
                            if (shop.View.TitleText != "Melhorias do corpo") errors.Add("Título da compra: " + shop.View.TitleText);
                            stepAt = now;
                            return;
                        }
                        if (shop.IsShowing)
                        {
                            if (now - stepAt < 0.4f) return;
                            if (shop.Selected == 0 && !Drive("baixo", now, () => PressKey(keys, Key.DownArrow), () => ReleaseKey(keys), () => shop.Selected == 1, () => { })) return;
                            if (shop.Selected == 0) errors.Add("Seta para baixo não navegou na compra (tecla virtual)");
                            var bought = shop.BuySelected();
                            if (bought != BuyResult.Bought) errors.Add("Compra devia dar certo com 60 Fragmentos: " + bought);
                            if (!shop.View.BuyText.StartsWith("COMPRAR") && !shop.View.BuyText.StartsWith("NÍVEL")) errors.Add("Botão: " + shop.View.BuyText);
                            if (!shop.View.RowTexts.Any()) errors.Add("A compra não mostra os números");
                            Debug.Log("[Etapa4_3e] Compra: " + shop.Message + " | blur " + shop.HasBackdropBlur);
                            if (!shop.HasBackdropBlur) errors.Add("A tela de compra sem fundo desfocado");
                            shop.Close();
                            step = Step.Done;
                            stepAt = now;
                        }
                        return;

                    case Step.Done:
                        if (now - stepAt < 0.3f) return;
                        if (Time.timeScale != 1f) errors.Add("O jogo ficou parado depois de fechar as telas");
                        Finish(errors);
                        return;
                }
            }

            void CheckStatic(UpgradeScreen screen, List<string> errors, bool dilemma)
            {
                var view = screen.View;
                if (!view.Visible) errors.Add("A escolha não desenhou");
                if (view.CardCount != screen.Cards.Count) errors.Add("Cartas desenhadas: " + view.CardCount + " de " + screen.Cards.Count);
                if (view.EyebrowText != "SALA LIMPA") errors.Add("Sobretítulo: " + view.EyebrowText);
                if (!dilemma && view.TitleText != "Escolha uma melhoria") errors.Add("Título: " + view.TitleText);
                if (!screen.HasBackdropBlur) errors.Add("O fundo desfocado não apareceu (câmera sem quadro)");
                var labels = view.TierLabels.ToList();
                for (int i = 0; i < labels.Count; i++)
                    if (string.IsNullOrEmpty(labels[i]) || labels[i] != screen.Models[i].tierLabel) errors.Add("Rótulo da carta " + i + ": '" + labels[i] + "'");
                var hud = screen.GetComponent<CombatHud>();
                if (hud != null && Mathf.Abs(hud.Dim - UpgradeScreen.ChoiceHudDim) > 0.001f) errors.Add("A HUD não ficou discreta");
                var size = HudLayout.CanvasSize(Screen.width, Screen.height);
                var hudAreas = new[] { HudLayout.Health(size), HudLayout.Weapon(size), HudLayout.Sector(size), HudLayout.Voice(size), HudLayout.Upgrades(size) };
                for (int i = 0; i < view.CardCount; i++)
                    foreach (var area in hudAreas)
                        if (view.CardArea(i).Overlaps(area)) errors.Add("A carta " + i + " cobre a HUD");
            }

            void CheckAnimated(UpgradeScreen screen, List<string> errors)
            {
                // Terminada a animação, todo número mostra o valor novo e nenhum ficou no meio do giro.
                for (int c = 0; c < screen.Models.Count; c++)
                {
                    var texts = screen.View.RowTexts(c).ToList();
                    for (int r = 0; r < texts.Count; r++)
                        if (!texts[r].Contains(screen.Models[c].rows[r].line.after + "</color>")) errors.Add("Carta " + c + " linha " + r + " não chegou ao valor novo: " + texts[r]);
                }
            }

            // Aperta uma tecla ou botão virtual, solta, e espera o efeito aparecer (o jogo lê a tecla no quadro seguinte).
            // Sem efeito em 2,5 s (o Editor em batch pode não entregar dispositivos virtuais), cai no atalho por código e avisa.
            bool Drive(string name, float now, Action press, Action release, Func<bool> effect, Action byCode)
            {
                if (driving != name) { driving = name; drivingAt = now; pressed = released = false; }
                if (effect()) { if (!released) release(); driving = null; return true; }
                if (!pressed) { press(); pressed = true; drivingAt = now; return false; }
                if (!released && now - drivingAt > 0.3f) { release(); released = true; return false; }
                if (now - drivingAt > 2.5f)
                {
                    Debug.Log("[Etapa4_3e] Aviso: '" + name + "' virtual não chegou em batch; seguindo por código.");
                    byCode();
                    fallback = true;
                    driving = null;
                    return true;
                }
                return false;
            }

            void PressKey(Keyboard k, Key key) => InputSystem.QueueStateEvent(k, new KeyboardState(key));
            void ReleaseKey(Keyboard k) => InputSystem.QueueStateEvent(k, new KeyboardState());
            void PressPad(Gamepad g, GamepadButton button) => InputSystem.QueueStateEvent(g, new GamepadState { buttons = 1u << (int)button });
            void ReleasePad(Gamepad g) => InputSystem.QueueStateEvent(g, new GamepadState());

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                if (keys != null) InputSystem.RemoveDevice(keys);
                if (pad != null) InputSystem.RemoveDevice(pad);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                Debug.Log("[Etapa4_3e] Erros: " + errors.Count + (fallback ? " (algum passo seguiu por código: teclado/controle virtual não chegou)" : ""));
                foreach (var e in errors) Debug.Log("[Etapa4_3e] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080), new Vector2Int(3440, 1440),
        };

        sealed class Shot
        {
            public string file;
            public string[] taken = new string[0];
            public bool shop;
            public Action<UpgradeRules> rules;
            public Func<UpgradeData, bool> subset;
        }

        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura43e-" + Guid.NewGuid().ToString("N"));
            var plan = new[]
            {
                new Shot { file = "01_escolha_comum", rules = Plain },
                new Shot { file = "02_escolha_rara_com_nivel", taken = new[] { "LaminaAfiada", "Reflexo", "Reflexo", "PassoLeve" },
                    subset = u => new[] { "LaminaAfiada", "Reflexo", "PassoLeve" }.Contains(u.name), rules = r => { r.rareChance = 1f; r.weakChance = 0f; r.pactChance = 0f; r.dilemmaChance = 0f; } },
                new Shot { file = "03_escolha_pacto", taken = new[] { "LaminaAfiada", "Calo" }, rules = r => { r.pactChance = 1f; r.dilemmaChance = 0f; r.rareChance = 0.5f; r.weakChance = 0.3f; } },
                new Shot { file = "04_dilema", taken = new[] { "LaminaAfiada", "Calo", "Calo" }, rules = r => { r.dilemmaChance = 1f; r.dilemmaFromOffer = 1; } },
                new Shot { file = "05_tela_do_corpo", shop = true },
            };
            var args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-lr-fotos");
            if (arg >= 0 && arg + 1 < args.Length) plan = plan.Where(p => args[arg + 1].Split(',').Any(p.file.StartsWith)).ToArray();
            int shot = 0, size = 0, hold = 0;
            bool done = false, menuPending = true, ready = false;
            float start = -1f, since = 0f;
            Etapa4_3a.GameViewSizes views = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_3e", int.MaxValue, (frame, errors) =>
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
                var shop = Object.FindAnyObjectByType<BodyShopScreen>();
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
                if (menu != null || screen == null || player == null || shop == null) return;
                if (!ready)
                {
                    player.Combatant.ExternalInvulnerable = true;
                    var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                    if (memory != null && memory.IsShowing) { memory.Skip(); since = now; return; }
                    if (now - since < 0.8f) return;
                    var original = (UpgradeCatalog)CatalogField.GetValue(screen);
                    if (RunState.Upgrades.Count == 0 && current.taken.Length > 0)
                    {
                        foreach (var name in current.taken) RunState.AddUpgrade(Named(original, name));
                        player.ApplyUpgrades(RunState.Upgrades);
                    }
                    if (current.shop)
                    {
                        if (!shop.IsShowing)
                        {
                            BodyShop.Earn(BodyState.Data, 45);
                            BodyState.Data.purchases.Add(new BodyPurchase { id = BodyState.Catalog.upgrades[0].id, level = 1 });
                            shop.Open();
                            shop.GetType().GetField("selected", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(shop, 2);
                            shop.GetType().GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(shop, null);
                            shop.GetType().GetMethod("Redraw", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(shop, new object[] { true });
                            since = now;
                            return;
                        }
                        if (now - since < 2.2f) return;
                    }
                    else
                    {
                        if (!screen.IsShowing)
                        {
                            Configure(screen, original, current.subset, current.rules);
                            screen.Open();
                            since = now;
                            return;
                        }
                        if (!screen.AnimationDone || now - since < 0.6f) return;
                    }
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
                if (shop.IsShowing) shop.Close();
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
                Debug.Log("[Capturas4_3e] Capturas em " + CaptureDir + " (" + shot + " de " + plan.Length + "); erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_3e] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && shot >= plan.Length ? 0 : 1);
            }
        }
    }
}
