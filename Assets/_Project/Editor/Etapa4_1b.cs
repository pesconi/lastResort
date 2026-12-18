using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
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
    /// <summary>
    /// Fatia 4.1b (melhorias permanentes do corpo): as 10 melhorias e o catálogo como assets (<c>Dados/Corpo</c> e
    /// <c>Dados/Resources/CatalogoCorpo.asset</c>) e a tela de compra na cena do setor. Asset que já existe não é sobrescrito:
    /// vale o que está nele. A conta dos números está em <c>docs/decisoes.md</c> (D-4b, fatia 4.1b).
    /// </summary>
    public static class Etapa4_1b
    {
        public const string BodyDir = "Assets/_Project/Dados/Corpo";
        public const string CatalogPath = "Assets/_Project/Dados/Resources/CatalogoCorpo.asset";
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-1b";

        /// <summary>Cria o que faltar das 10 melhorias e do catálogo.</summary>
        public static BodyCatalog EnsureAssets()
        {
            Etapa3.EnsureFolder(BodyDir);
            Etapa3.EnsureFolder("Assets/_Project/Dados/Resources");
            var list = new List<BodyUpgradeData>();
            foreach (var entry in BodyUpgradeDefaults.Entries)
            {
                string path = BodyDir + "/" + entry.file + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<BodyUpgradeData>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<BodyUpgradeData>();
                    BodyUpgradeDefaults.Fill(asset, entry);
                    AssetDatabase.CreateAsset(asset, path);
                }
                list.Add(asset);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<BodyCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BodyCatalog>();
                catalog.upgrades = list.ToArray();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            AssetDatabase.SaveAssets();
            return catalog;
        }

        /// <summary>Liga na cena do setor a tela de compra da cápsula. Chamado por <see cref="Etapa3.CreateScene"/>.</summary>
        public static void Wire(GameObject sala, RoomDirector director, PlayerController player)
        {
            EnsureAssets();
            Etapa3.Set(sala.AddComponent<BodyShopScreen>(), ("director", director), ("player", player));
        }

        [MenuItem("LastResort/Etapa 4.1b - Criar melhorias do corpo")]
        public static void CreateAssets() => EnsureAssets();

        // ================================================================== Fumaça

        enum Step { Menu, Attempt1, Capsule2, Attempt2, Capsule3 }

        /// <summary>
        /// Sem -quit. Continua de um save versão 1 (o da linha de comando, <c>-lr-save arquivo</c>, ou um embutido), limpa 4 salas
        /// (ganha 20) e morre; na cápsula seguinte o saldo continua, a compra sem moeda é recusada, compra a primeira melhoria e
        /// confere o corpo; limpa mais uma sala e morre na seguinte; a tentativa seguinte já começa com a melhoria e com tudo no disco.
        /// Pasta temporária; nada toca a pasta do jogador.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 300f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + Guid.NewGuid().ToString("N"));
            var args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, Etapa4_1.OldSaveArg);
            string oldSave = arg >= 0 && arg + 1 < args.Length ? File.ReadAllText(args[arg + 1]) : Etapa4_1.OldSave;
            var old = JsonUtility.FromJson<Etapa4_1.SaveFile>(oldSave).progress;

            var step = Step.Menu;
            float start = -1f, roomStart = 0f;
            int runsAtDeath = 0, cleared = 0, currencyBefore = 0;
            bool done = false, left = false;
            RoomDirector seen = null;
            BodyCatalog catalog = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_1b", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado (" + step + ", " + RunState.Depth + ")"); Finish(errors); return; }

                if (step == Step.Menu)
                {
                    var menu = Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3) return;
                    Directory.CreateDirectory(folder);
                    Persistence.FolderOverride = folder;
                    File.WriteAllText(Persistence.ProgressPath, oldSave);
                    menu.Refresh();
                    menu.ContinueSaved();
                    catalog = BodyState.Catalog;
                    if (catalog == null || catalog.upgrades.Length != 10) errors.Add("Catálogo do corpo: " + (catalog == null ? "não carregou" : catalog.upgrades.Length + " melhorias"));
                    if (BodyState.Currency != 0 || BodyState.Data.purchases.Count != 0) errors.Add("O save antigo veio com moeda ou compras");
                    if (StoryState.Progress.Data.attempts != old.attempts || StoryState.Progress.Data.bestDepth != old.bestDepth) errors.Add("O save antigo perdeu números");
                    currencyBefore = BodyState.Currency;
                    step = Step.Attempt1;
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (director != seen)
                {
                    seen = director;
                    roomStart = now;
                    left = false;
                }
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) { upgrades.Choose(0); return; }
                if (left || now - roomStart < 0.5f) return;
                if (director.Status == RoomDirector.Outcome.PlayerDied) return;
                var shop = Object.FindAnyObjectByType<BodyShopScreen>();
                if (shop == null) { errors.Add("A cena não tem a tela de compra"); Finish(errors); return; }

                switch (step)
                {
                    case Step.Attempt1:
                    case Step.Attempt2:
                        if (RunState.IsCapsule)
                        {
                            Etapa3_4.Teleport(player, director.Exit.PassPoint);
                            left = true;
                            return;
                        }
                        player.Combatant.ExternalInvulnerable = true;
                        if (cleared == (step == Step.Attempt1 ? 4 : 1)) { Die(); return; } // só se morre com a sala em combate
                        Etapa3_4.KillAll();
                        if (director.Status != RoomDirector.Outcome.Cleared || now - roomStart < 1f) return;
                        cleared++;
                        int expected = currencyBefore + (step == Step.Attempt1 ? cleared : 1) * 5;
                        if (BodyState.Currency != expected) errors.Add("Moeda depois de limpar a sala " + cleared + ": " + BodyState.Currency + " (esperado " + expected + ")");
                        Etapa3_4.Teleport(player, director.Exit.PassPoint);
                        left = true;
                        return;

                    case Step.Capsule2:
                        CheckCapsule(errors, player, 20 + currencyBefore, 100, 0);
                        BuyAndCheck(errors, shop, player);
                        step = Step.Attempt2;
                        currencyBefore = BodyState.Currency;
                        cleared = 0;
                        return;

                    case Step.Capsule3:
                        CheckCapsule(errors, player, 5, 110, 1);
                        CheckDisk(errors);
                        Finish(errors);
                        return;
                }

                void Die()
                {
                    runsAtDeath = RunState.Runs;
                    left = true;
                    step = step == Step.Attempt1 ? Step.Capsule2 : Step.Capsule3;
                    player.Combatant.ExternalInvulnerable = false;
                    player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                    if (!player.IsDead) errors.Add("O jogador não morreu");
                    var report = AttemptLog.Last;
                    int earned = step == Step.Capsule2 ? 20 : 5;
                    if (report == null || report.currencyEarned != earned) errors.Add("Moeda na medição da morte: " + (report != null ? report.ToJsonLine() : "nenhuma") + " (esperada " + earned + ")");
                    runsAtDeath = RunState.Runs; // Reprint já sorteou a tentativa nova
                }

                void CheckCapsule(List<string> errs, PlayerController p, int currency, int maxHealth, int casco)
                {
                    if (RunState.Runs != runsAtDeath || !RunState.IsCapsule) errs.Add("A tentativa nova começou em " + RunState.Depth);
                    if (RunState.Upgrades.Count != 0) errs.Add("As melhorias da tentativa passaram para a seguinte");
                    if (BodyState.Currency != currency) errs.Add("Saldo na cápsula: " + BodyState.Currency + " (esperado " + currency + ")");
                    if (BodyShop.Level(BodyState.Data, "casco") != casco) errs.Add("Nível do casco: " + BodyShop.Level(BodyState.Data, "casco") + " (esperado " + casco + ")");
                    if (p.Combatant.Health.Max != maxHealth || p.Combatant.Health.Current != maxHealth) errs.Add("Vida na cápsula: " + p.Combatant.Health.Current + "/" + p.Combatant.Health.Max + " (esperada " + maxHealth + ")");
                    Debug.Log("[Etapa4_1b] Cápsula da tentativa " + RunState.Runs + ": saldo " + BodyState.Currency + ", vida " + p.Combatant.Health.Current + "/" + p.Combatant.Health.Max + ", corpo " + BodyShop.Snapshot(BodyState.Data));
                }
            }, null);

            void BuyAndCheck(List<string> errors, BodyShopScreen shop, PlayerController player)
            {
                shop.Open();
                if (!shop.IsShowing) { errors.Add("A tela de compra não abriu na cápsula"); return; }
                if (shop.Lines.Count == 0 || shop.Lines[0].before != "100" || shop.Lines[0].after != "110") errors.Add("Antes e depois do casco: " + string.Join(" | ", shop.Lines));
                var bought = shop.BuySelected();
                if (bought != BuyResult.Bought) errors.Add("Compra com moeda: " + bought);
                if (BodyState.Currency != currencyAfter(20)) errors.Add("Saldo depois da compra: " + BodyState.Currency);
                if (player.Combatant.Health.Max != 110) errors.Add("O corpo comprado não valeu na hora: " + player.Combatant.Health.Max);
                var refused = shop.BuySelected();
                if (refused != BuyResult.NoCurrency || BodyShop.Level(BodyState.Data, "casco") != 1 || BodyState.Currency != currencyAfter(20))
                    errors.Add("Compra sem moeda: " + refused + ", nível " + BodyShop.Level(BodyState.Data, "casco") + ", saldo " + BodyState.Currency);
                shop.Close();
                CheckDisk(errors, expectLevel: 1, expectCurrency: currencyAfter(20));
            }

            // O save antigo começa sem moeda, então o saldo depois da compra é o ganho menos o preço do casco.
            int currencyAfter(int earned) => earned - 20;

            void CheckDisk(List<string> errors, int expectLevel = -1, int expectCurrency = -1)
            {
                var data = ProgressStore.Load(Persistence.ProgressPath, out var status);
                if (status != LoadStatus.Loaded) { errors.Add("Save ilegível: " + status); return; }
                int level = expectLevel >= 0 ? expectLevel : 1, currency = expectCurrency >= 0 ? expectCurrency : 5;
                if (BodyShop.Level(data.body, "casco") != level || data.body.currency != currency)
                    errors.Add("No disco: casco " + BodyShop.Level(data.body, "casco") + ", moeda " + data.body.currency + " (esperados " + level + " e " + currency + ")");
                Debug.Log("[Etapa4_1b] No disco: " + JsonUtility.ToJson(data.body));
            }

            void Finish(List<string> errors)
            {
                done = true;
                string report = Persistence.ReportPath;
                if (File.Exists(report))
                {
                    var rows = File.ReadAllLines(report);
                    if (rows.Length != 2 || !rows[1].Contains("\"bodyLevels\":\"casco:1\"") || !rows[1].Contains("\"currencyEarned\":5") || !rows[0].Contains("\"currencyEarned\":20"))
                        errors.Add("Medição: " + string.Join(" || ", rows));
                }
                else errors.Add("Sem relatório de medição");
                Debug.Log("[Etapa4_1b] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_1b] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        /// <summary>Rodar sem -quit e sem -nographics: a tela de compra, a tela de morte com o rendimento e a cápsula depois dela.</summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-capturas-" + Guid.NewGuid().ToString("N"));
            var files = new[] { "01_tela_de_compra.png", "02_tela_de_morte.png", "03_capsula_apos_morte.png" };
            int shot = 0;
            float start = -1f, sceneAt = 0f;
            bool taken = false, done = false, started = false, died = false;
            RoomDirector seen = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_1b", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 120f) { errors.Add("Tempo esgotado na captura " + shot); Finish(errors); return; }
                if (!started)
                {
                    var menu = Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3) return;
                    Directory.CreateDirectory(folder);
                    Persistence.FolderOverride = folder;
                    var data = new ProgressData { attempts = 6, deepestSector = 1, bestDepth = 7, unlockedMemories = new List<int> { 1, 2 }, seenMemories = new List<int> { 1, 2 } };
                    data.body.currency = 45;
                    data.body.purchases.Add(new BodyPurchase { id = "casco", level = 1 });
                    data.body.purchases.Add(new BodyPurchase { id = "reflexo", level = 2 });
                    ProgressStore.Save(Persistence.ProgressPath, data);
                    menu.Refresh();
                    menu.ContinueSaved();
                    started = true;
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (director != seen) { seen = director; sceneAt = now; taken = false; }
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); sceneAt = now; return; }
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) { upgrades.Choose(0); return; }
                var shop = Object.FindAnyObjectByType<BodyShopScreen>();
                if (now - sceneAt < 1.2f) return;

                if (shot == 0)
                {
                    if (!shop.IsShowing && !taken)
                    {
                        shop.Open();
                        shop.GetType().GetField("selected", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(shop, 2);
                        shop.GetType().GetMethod("Refresh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(shop, null);
                        sceneAt = now;
                        return;
                    }
                    if (!taken) { Snap(); sceneAt = now; return; }
                    if (now - sceneAt < 0.8f) return;
                    shop.Close();
                    Etapa3_4.Teleport(player, director.Exit.PassPoint);
                    shot = 1;
                    return;
                }
                if (shot == 1)
                {
                    if (!RunState.IsCapsule && director.Status == RoomDirector.Outcome.Fighting && !died)
                    {
                        died = true;
                        BodyShop.Earn(BodyState.Data, 15);
                        AttemptLog.CurrencyEarned(15);
                        player.Combatant.ExternalInvulnerable = false;
                        player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                        sceneAt = now - 1f; // a mensagem de morte dura só 1,5 s: a captura sai logo
                        return;
                    }
                    if (died && director.Status == RoomDirector.Outcome.PlayerDied)
                    {
                        if (!taken) { Snap(); shot = 2; }
                    }
                    return;
                }
                if (shot == 2 && RunState.IsCapsule && died && director.Status == RoomDirector.Outcome.Cleared)
                {
                    if (!taken) { Snap(); sceneAt = now; return; }
                    if (now - sceneAt < 0.8f) return;
                    shot = 3;
                    Finish(errors);
                }

                void Snap()
                {
                    var window = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
                    window.position = new Rect(0, 0, 1920, 1110);
                    window.Repaint();
                    ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, files[shot]));
                    taken = true;
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_1b] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_1b] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
