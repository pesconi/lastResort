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
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Entrega 4.3c (melhorias com nível, qualidade e pactos). <c>CreateAssets</c> leva os assets existentes para o formato novo
    /// (degraus dos níveis 2 e 3, pactos, <c>Dados/AjustesMelhorias</c>) sem tocar nos valores do nível 1.
    /// Fumaça (sem <c>-quit</c>): uma tentativa pega a mesma melhoria 3 vezes (nível 3, rara e fraca no caminho), recebe um pacto e
    /// um dilema (e nunca dois seguidos), e a medição grava tudo. Capturas (sem <c>-quit</c>, com gráficos):
    /// <c>C:\Projects\lastResort-builds\capturas-4-3c</c>.
    /// </summary>
    public static class Etapa4_3c
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-3c";

        public static void CreateAssets()
        {
            var catalog = Etapa3_2.EnsureUpgrades();
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa4_3c] Catálogo: " + catalog.upgrades.Length + " melhorias, " + catalog.upgrades.Count(u => u.isPact)
                      + " pactos, regras " + (catalog.rules != null ? catalog.rules.name : "ausentes"));
        }

        // ================================================================== Ajuda

        static readonly FieldInfo CatalogField = typeof(UpgradeScreen).GetField("catalog", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>Troca o catálogo da tela por uma cópia (só na memória; o asset nunca é tocado) com estas regras e melhorias.</summary>
        static void Configure(UpgradeScreen screen, UpgradeCatalog original, Func<UpgradeData, bool> subset, Action<UpgradeRules> tune)
        {
            var catalog = Object.Instantiate(original);
            catalog.upgrades = original.upgrades.Where(u => subset == null || subset(u)).ToArray();
            // Sem fusões: uma fusão liberada entra garantida e, pela regra, tira o dilema da vez; elas têm fumaça própria (4.3d).
            catalog.fusions = new UpgradeData[0];
            catalog.rules = Object.Instantiate(original.RulesOrDefault);
            tune?.Invoke(catalog.rules);
            CatalogField.SetValue(screen, catalog);
        }

        static UpgradeData Named(UpgradeCatalog catalog, string file) => catalog.upgrades.First(u => u.name == file);

        static int IndexOf(UpgradeScreen screen, UpgradeData data)
        {
            for (int i = 0; i < screen.Cards.Count; i++) if (screen.Cards[i].data == data) return i;
            return -1;
        }

        // ================================================================== Fumaça

        public static void SmokeTest()
        {
            bool done = false;
            SmokeRunner.Run(Etapa3.ScenePath, "Etapa4_3c", int.MaxValue, (frame, errors) =>
            {
                if (done || frame < 4) return;
                var screen = UnityEngine.Object.FindAnyObjectByType<UpgradeScreen>();
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                if (screen == null || player == null || AttemptLog.Current == null) { if (frame > 120) { errors.Add("Cena sem tela de escolha, jogador ou medição"); Finish(errors); } return; }
                done = true;
                try { Run(screen, player, errors); }
                catch (Exception e) { errors.Add("Exceção: " + e); }
                Finish(errors);
            }, null);

            void Finish(List<string> errors)
            {
                Debug.Log("[Etapa4_3c] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_3c] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        static void Run(UpgradeScreen screen, PlayerController player, List<string> errors)
        {
            var original = (UpgradeCatalog)CatalogField.GetValue(screen);
            if (original.upgrades.Length != 27 || original.upgrades.Count(u => u.isPact) != 10) errors.Add("Catálogo com " + original.upgrades.Length + " melhorias e " + original.upgrades.Count(u => u.isPact) + " pactos");
            var blade = Named(original, "LaminaAfiada");
            var three = new[] { "LaminaAfiada", "Reflexo", "Calo" };
            int floor = player.BaseTuning.upgradeHealthFloor;
            int room = 0;

            void Offer(string what, Func<UpgradeData, bool> subset, Action<UpgradeRules> tune)
            {
                AttemptLog.EnterRoom("Sala de fumaça " + ++room);
                Configure(screen, original, subset, tune);
                screen.Open();
                if (!screen.IsShowing) errors.Add(what + ": a tela não abriu");
                else Debug.Log("[Etapa4_3c] " + what + " | " + string.Join(" ; ", screen.Cards.Select((c, i) =>
                    c.data.displayName + " " + UpgradeInfo.QualityHeader(c, null) + " nv" + c.level + " [" + string.Join(", ", screen.OfferLines[i].Select(l => l.ToString())) + "]")));
            }

            // 1-3: a mesma melhoria três vezes. Níveis 1, 2 (rara) e 3 (fraca).
            int damage0 = player.Tuning.attack.damage;
            Offer("oferta 1", u => three.Contains(u.name), r => { r.rareChance = 0f; r.weakChance = 0f; r.pactChance = 0f; r.dilemmaChance = 0f; });
            int at = IndexOf(screen, blade);
            if (at < 0) { errors.Add("Lâmina não foi oferecida na oferta 1"); return; }
            if (screen.Cards[at].level != 1 || screen.Cards[at].quality != UpgradeQuality.Common) errors.Add("Oferta 1 devia ser nível 1 comum");
            screen.Choose(at);
            int damage1 = player.Tuning.attack.damage;

            Offer("oferta 2", u => three.Contains(u.name), r => { r.rareChance = 1f; r.weakChance = 0f; r.pactChance = 0f; r.dilemmaChance = 0f; });
            at = IndexOf(screen, blade);
            if (at < 0) { errors.Add("Lâmina voltou a faltar na oferta 2 (devia poder subir de nível)"); return; }
            var card2 = screen.Cards[at];
            if (card2.level != 2 || card2.quality != UpgradeQuality.Rare || Mathf.Abs(card2.strength - 1.5f) > 0.001f) errors.Add("Oferta 2 devia ser nível 2 rara (+50%): " + card2.level + " " + card2.quality);
            if (screen.OfferLines[at].Count == 0 || screen.OfferLines[at][0].before != UpgradeInfo.Format(UpgradeStat.Damage, damage1))
                errors.Add("O antes da carta nível II não é o dano de agora (" + damage1 + ")");
            screen.Choose(at);
            int damage2 = player.Tuning.attack.damage;

            Offer("oferta 3", u => three.Contains(u.name), r => { r.rareChance = 0f; r.weakChance = 1f; r.pactChance = 0f; r.dilemmaChance = 0f; });
            at = IndexOf(screen, blade);
            if (at < 0) { errors.Add("Lâmina faltou na oferta 3"); return; }
            var card3 = screen.Cards[at];
            if (card3.level != 3 || card3.quality != UpgradeQuality.Weak) errors.Add("Oferta 3 devia ser nível 3 fraca: " + card3.level + " " + card3.quality);
            screen.Choose(at);
            int damage3 = player.Tuning.attack.damage;
            if (!(damage0 < damage1 && damage1 < damage2 && damage2 < damage3)) errors.Add("O dano devia subir a cada nível: " + damage0 + ", " + damage1 + ", " + damage2 + ", " + damage3);
            if (RunState.Upgrades.LevelOf(blade) != 3) errors.Add("Nível da Lâmina na tentativa: " + RunState.Upgrades.LevelOf(blade));
            var stack = HudText.Stack(RunState.Upgrades).First(s => s.Upgrade == blade);
            if (stack.Badge != "III") errors.Add("A HUD mostra '" + stack.Badge + "' em vez de III");

            // Com o teto, a Lâmina some das ofertas.
            Offer("oferta 4 (teto)", u => three.Contains(u.name), r => { r.pactChance = 0f; r.dilemmaChance = 0f; });
            if (IndexOf(screen, blade) >= 0) errors.Add("A Lâmina no nível 3 foi oferecida de novo");
            screen.Choose(0);

            // 5: um pacto numa oferta comum (no máximo um).
            Offer("oferta 5 (pacto)", null, r => { r.pactChance = 1f; r.dilemmaChance = 0f; });
            if (screen.IsDilemma) errors.Add("Oferta 5 não devia ser dilema");
            int pacts = screen.Cards.Count(c => c.IsPact);
            if (pacts != 1) errors.Add("Oferta com pacto trouxe " + pacts + " pactos");
            int pactAt = screen.Cards.ToList().FindIndex(c => c.IsPact);
            int maxBefore = player.Tuning.maxHealth;
            if (pactAt >= 0) screen.Choose(pactAt); else screen.Choose(0);

            // 6: dilema (as três cartas são pactos); 7: logo depois, nunca outro dilema.
            Offer("oferta 6 (dilema)", null, r => { r.dilemmaChance = 1f; r.dilemmaFromOffer = 1; });
            if (!screen.IsDilemma) errors.Add("Oferta 6 devia ser dilema");
            if (screen.Cards.Count != 3 || !screen.Cards.All(c => c.IsPact)) errors.Add("O dilema devia ter 3 pactos");
            int worst = 0;
            for (int i = 0; i < screen.Cards.Count; i++)
                if (screen.OfferLines[i].Any(l => !l.better)) worst++;
            if (worst != screen.Cards.Count) errors.Add("Pacto de dilema sem custo à vista na tela");
            screen.Choose(1);
            Offer("oferta 7 (depois do dilema)", null, r => { r.dilemmaChance = 1f; r.dilemmaFromOffer = 1; });
            if (screen.IsDilemma) errors.Add("Dois dilemas seguidos");
            screen.Choose(0);

            // Piso de vida e vida atual viva depois de todos os pactos possíveis.
            Offer("oferta 8 (dilema de novo)", null, r => { r.dilemmaChance = 1f; r.dilemmaFromOffer = 1; });
            if (!screen.IsDilemma) errors.Add("Oferta 8 devia ser dilema de novo (houve uma comum no meio)");
            screen.Choose(0);
            if (player.Tuning.maxHealth < floor) errors.Add("Vida máxima " + player.Tuning.maxHealth + " abaixo do piso " + floor);
            if (player.Combatant.Health.Current < 1) errors.Add("Vida atual zerou por causa de um pacto");
            if (maxBefore <= 0) errors.Add("Vida máxima inválida");

            // Medição: tudo gravado por sala, e legível pelo resumo.
            var report = AttemptLog.End(AttemptReport.Death);
            if (report == null) { errors.Add("Sem relatório"); return; }
            var rooms = report.rooms.Where(r => r.room != null && r.room.StartsWith("Sala de fumaça")).ToList();
            if (rooms.Count != 8) errors.Add("Salas medidas: " + rooms.Count);
            foreach (var r in rooms)
            {
                if (r.offers.Count == 0) errors.Add(r.room + ": sem o que foi oferecido");
                if (r.offers.Count(o => o.chosen) != 1) errors.Add(r.room + ": " + r.offers.Count(o => o.chosen) + " cartas marcadas como escolhidas");
                if (string.IsNullOrEmpty(r.upgrade) || r.upgradeLevel < 1 || string.IsNullOrEmpty(r.upgradeQuality)) errors.Add(r.room + ": escolha sem nome, nível ou qualidade");
            }
            if (rooms.Count == 8)
            {
                if (rooms[0].upgradeLevel != 1 || rooms[1].upgradeLevel != 2 || rooms[2].upgradeLevel != 3) errors.Add("Níveis medidos: " + rooms[0].upgradeLevel + ", " + rooms[1].upgradeLevel + ", " + rooms[2].upgradeLevel);
                if (rooms[1].upgradeQuality != "rara" || rooms[2].upgradeQuality != "fraca") errors.Add("Qualidades medidas: " + rooms[1].upgradeQuality + ", " + rooms[2].upgradeQuality);
                if (!rooms[5].dilemma || rooms[6].dilemma || !rooms[7].dilemma || rooms[4].dilemma) errors.Add("Marcas de dilema nas salas 5 a 8 erradas");
                if (!rooms[4].offers.Any(o => o.pact && o.chosen) && rooms[4].offers.Any(o => o.pact)) errors.Add("O pacto escolhido não foi marcado");
            }
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-3c-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(folder, "tentativas.jsonl");
            try
            {
                if (!report.AppendTo(file)) errors.Add("Não gravou a medição");
                var summary = AttemptSummary.FromFiles(new[] { file });
                if (summary.Attempts != 1 || summary.OffersMeasured != 8 || summary.Dilemmas != 2) errors.Add("Resumo: " + summary.Attempts + " tentativas, " + summary.OffersMeasured + " ofertas, " + summary.Dilemmas + " dilemas");
                if (!summary.ChosenLevels.TryGetValue(3, out int level3) || level3 != 1) errors.Add("Resumo sem a escolha de nível 3");
                if (summary.PactsChosen < 3) errors.Add("Resumo com " + summary.PactsChosen + " pactos escolhidos (esperado 3)");
                Debug.Log("[Etapa4_3c] " + summary.Format().Replace("\n", " | "));
            }
            finally { try { Directory.Delete(folder, true); } catch (Exception) { /* temporária */ } }
            Debug.Log("[Etapa4_3c] Dano " + damage0 + " → " + damage1 + " → " + damage2 + " → " + damage3 + "; vida máxima " + player.Tuning.maxHealth + " (piso " + floor + ")");
        }

        // ================================================================== Capturas

        static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080),
        };

        sealed class Shot
        {
            public string file;
            public string[] taken = new string[0];        // melhorias já pegas (uma entrada por nível)
            public bool open = true;
            public Action<UpgradeRules> rules;
            public Func<UpgradeData, bool> subset;
        }

        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura43c-" + Guid.NewGuid().ToString("N"));
            var plain = new Action<UpgradeRules>(r => { r.rareChance = 0f; r.weakChance = 0f; r.pactChance = 0f; r.dilemmaChance = 0f; });
            var plan = new[]
            {
                new Shot { file = "01_escolha_comum", rules = plain },
                new Shot { file = "02_escolha_nivel_e_qualidade", taken = new[] { "LaminaAfiada", "Reflexo", "Reflexo", "PassoLeve" },
                    subset = u => new[] { "LaminaAfiada", "Reflexo", "PassoLeve" }.Contains(u.name), rules = r => { r.rareChance = 0.5f; r.weakChance = 0.5f; r.pactChance = 0f; r.dilemmaChance = 0f; } },
                new Shot { file = "03_escolha_com_pacto", taken = new[] { "LaminaAfiada", "Calo" }, rules = r => { r.pactChance = 1f; r.dilemmaChance = 0f; r.rareChance = 0.3f; r.weakChance = 0.3f; } },
                new Shot { file = "04_dilema", taken = new[] { "LaminaAfiada", "Calo", "Calo" }, rules = r => { r.dilemmaChance = 1f; r.dilemmaFromOffer = 1; } },
                new Shot { file = "05_hud_com_niveis", open = false,
                    taken = new[] { "LaminaAfiada", "LaminaAfiada", "LaminaAfiada", "Reflexo", "Reflexo", "Calo", "PassoLeve", "Alcance", "Alcance", "Impacto", "FuriaDeVidro", "Frenesi" } },
            };
            var args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-lr-fotos");
            if (arg >= 0 && arg + 1 < args.Length) plan = plan.Where(p => args[arg + 1].Split(',').Any(p.file.StartsWith)).ToArray();
            int shot = 0, size = 0, hold = 0;
            bool done = false, menuPending = true, ready = false;
            float start = -1f, since = 0f;
            Etapa4_3a.GameViewSizes views = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_3c", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = since = now;
                if (now - start > 300f) { errors.Add("Tempo esgotado na captura " + plan[shot].file); Finish(errors); return; }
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
                    if (RunState.Upgrades.Count == 0 && current.taken.Length > 0)
                    {
                        foreach (var name in current.taken) RunState.AddUpgrade(Named(original, name));
                        player.ApplyUpgrades(RunState.Upgrades);
                    }
                    if (current.open)
                    {
                        if (!screen.IsShowing)
                        {
                            Configure(screen, original, current.subset, current.rules);
                            screen.Open();
                            since = now;
                            return;
                        }
                        if (now - since < 0.5f) return;
                    }
                    else if (now - since < 1f) return;
                    ready = true;
                    Time.timeScale = 0f;
                    views.Select(Sizes[size]);
                    hold = 0;
                    return;
                }

                hold++;
                views.Repaint();
                if (hold < 6) return;
                if (hold == 6)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, current.file + "_" + Sizes[size].x + "x" + Sizes[size].y + ".png"));
                    return;
                }
                if (hold < 12) return;
                hold = 0;
                size++;
                if (size < Sizes.Length) { views.Select(Sizes[size]); return; }
                Time.timeScale = 1f;
                shot++;
                if (shot >= plan.Length) { Finish(errors); return; }
                Object.FindAnyObjectByType<LastResort.Room.RoomDirector>().QuitToMenu("Menu");
                menuPending = true;
                since = now;
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                views?.Clean();
                Debug.Log("[Capturas4_3c] Capturas em " + CaptureDir + " (" + shot + " de " + plan.Length + "); erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_3c] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && shot >= plan.Length ? 0 : 1);
            }
        }
    }
}
