using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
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
    /// Entrega 4.11 (dano na tela). Fumaça (sem <c>-quit</c>): numa luta do atalho de teste, um golpe do jogador gera o número
    /// "causado" certo, um de fusão sai dourado, um golpe de inimigo gera o "tomado", a cura gera o verde, o dano alto fica
    /// maior, desligar cada tipo nas opções apaga e fica gravado em <c>opcoes.json</c>, e o teto de números vivos vale.
    /// Capturas (sem <c>-quit</c>, com gráficos): <c>C:\Projects\lastResort-builds\capturas-4-11</c>, em 1920x1080 e 2560x1440.
    /// </summary>
    public static partial class Etapa4_11
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-11";

        sealed class Seen
        {
            public NumberKind kind;
            public NumberLayer layer;
            public NumberTier tier;
            public int amount;
        }

        static bool Shootable(EnemyBrain e) => e != null && !e.Combatant.IsDead && e.GetComponent<ShieldEnemy>() == null;

        // ================================================================== Fumaça

        public static void SmokeTest()
        {
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-4-11-" + Guid.NewGuid().ToString("N"));
            var seen = new List<Seen>();
            int step = 0;
            float start = -1f, since = 0f;
            bool inGame = false, done = false;
            List<EnemyBrain> targets = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_11", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 120f) { errors.Add("Tempo esgotado no passo " + step); Finish(errors); return; }
                try { Tick(frame, now, errors); }
                catch (Exception e) { errors.Add("Exceção no passo " + step + ": " + e); Finish(errors); }
            }, null);

            void Tick(int frame, float now, List<string> errors)
            {
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    Directory.CreateDirectory(folder);
                    TestStart.Activate(TestStartMode.NewEnemies, folder);
                    menu.StartTestIfPending();
                    DamageNumbers.Ensure();
                    DamageNumbers.Spawned += (k, l, t, a) => seen.Add(new Seen { kind = k, layer = l, tier = t, amount = a });
                    DisplayOptions.Reload();
                    inGame = true;
                    since = now;
                    return;
                }
                if (player == null || director == null || now - since < 1.5f) return;
                if (memory != null && memory.IsShowing) { memory.Skip(); since = now; return; }
                var pc = player.Combatant;
                var dir = player.transform.forward;

                switch (step)
                {
                    case 0:
                    {
                        if (!DisplayOptions.ShowTaken || !DisplayOptions.ShowDealt) errors.Add("O padrão devia ser os dois ligados");
                        targets = Object.FindObjectsByType<EnemyBrain>().Where(Shootable).ToList();
                        if (targets.Count < 4) { errors.Add("Poucos inimigos para a fumaça: " + targets.Count); Finish(errors); return; }
                        pc.ExternalInvulnerable = false;
                        seen.Clear();
                        // Golpe do jogador (causado), de fusão (dourado) e alto; golpe de inimigo (tomado) e a cura.
                        targets[0].Combatant.ReceiveHit(new HitInfo(Team.Player, 25, dir, 0f, "fumaca"));
                        targets[1].Combatant.ReceiveHit(new HitInfo(Team.Player, 18, dir, 0f, "fumaca", HitFlavor.Fusion));
                        targets[2].Combatant.ReceiveHit(new HitInfo(Team.Player, 48, dir, 0f, "fumaca"));
                        if (!pc.ReceiveHit(new HitInfo(Team.Enemy, 12, dir, 0f, "fumaca"))) errors.Add("O jogador não levou o golpe de teste");
                        pc.Heal(5);
                        Expect(errors, seen, NumberKind.Dealt, NumberTier.Normal, 25);
                        Expect(errors, seen, NumberKind.Dealt, NumberTier.Fusion, 18);
                        Expect(errors, seen, NumberKind.Dealt, NumberTier.High, 48);
                        Expect(errors, seen, NumberKind.Taken, NumberTier.Normal, 12);
                        Expect(errors, seen, NumberKind.Heal, NumberTier.Normal, 5);
                        if (seen.Any(s => s.layer != NumberLayer.Life)) errors.Add("Todo número de hoje devia ser da camada vida");
                        if (DamageNumbers.AliveCount < 5) errors.Add("Esperava ao menos 5 números vivos, vi " + DamageNumbers.AliveCount);
                        pc.ExternalInvulnerable = true;
                        step = 1;
                        since = now;
                        return;
                    }
                    case 1: // dano alto tomado, depois de a invulnerabilidade de pós-golpe passar
                    {
                        pc.ExternalInvulnerable = false;
                        seen.Clear();
                        if (!pc.ReceiveHit(new HitInfo(Team.Enemy, 56, dir, 0f, "fumaca"))) { pc.ExternalInvulnerable = true; return; }
                        pc.ExternalInvulnerable = true;
                        Expect(errors, seen, NumberKind.Taken, NumberTier.High, 56);
                        step = 2;
                        since = now;
                        return;
                    }
                    case 2: // desligar "causado": o golpe do jogador não gera número; o tomado segue
                    {
                        DisplayOptions.SetShowDealt(false);
                        seen.Clear();
                        targets[3].Combatant.ReceiveHit(new HitInfo(Team.Player, 25, dir, 0f, "fumaca"));
                        if (seen.Count != 0) errors.Add("Com o dano causado desligado ainda saiu número");
                        var saved = OptionsStore.Load(DisplayOptions.OptionsPath, out var status);
                        if (status != LoadStatus.Loaded || saved.showDamageDealt || !saved.showDamageTaken) errors.Add("opcoes.json não guardou 'causado desligado, tomado ligado'");
                        pc.ExternalInvulnerable = false;
                        if (!pc.ReceiveHit(new HitInfo(Team.Enemy, 10, dir, 0f, "fumaca"))) { pc.ExternalInvulnerable = true; seen.Clear(); return; }
                        pc.ExternalInvulnerable = true;
                        Expect(errors, seen, NumberKind.Taken, NumberTier.Normal, 10);
                        step = 3;
                        since = now;
                        return;
                    }
                    case 3: // desligar "tomado" também: nada sai, nem a cura
                    {
                        DisplayOptions.SetShowTaken(false);
                        seen.Clear();
                        pc.ExternalInvulnerable = false;
                        if (!pc.ReceiveHit(new HitInfo(Team.Enemy, 10, dir, 0f, "fumaca"))) { pc.ExternalInvulnerable = true; return; }
                        pc.ExternalInvulnerable = true;
                        pc.Heal(3);
                        if (seen.Count != 0) errors.Add("Com o dano tomado desligado ainda saiu número");
                        var saved = OptionsStore.Load(DisplayOptions.OptionsPath, out _);
                        if (saved.showDamageTaken || saved.showDamageDealt) errors.Add("opcoes.json devia ter os dois desligados");
                        // O volume continua intacto depois de gravar as opções de tela.
                        if (Mathf.Abs(saved.masterVolume - AudioService.Master) > 1e-4f) errors.Add("O volume mudou ao gravar as opções de tela");
                        // Religar e conferir que a leitura do disco devolve o mesmo.
                        DisplayOptions.SetShowTaken(true);
                        DisplayOptions.SetShowDealt(true);
                        DisplayOptions.Reload();
                        if (!DisplayOptions.ShowTaken || !DisplayOptions.ShowDealt) errors.Add("Religar não ficou gravado");
                        // Teto do pool: 100 números de uma vez nunca passam do limite de vivos.
                        for (int i = 0; i < 100; i++) DamageNumbers.Show(NumberKind.Dealt, NumberLayer.Life, 20 + i % 5, player.transform.position);
                        if (DamageNumbers.AliveCount > DamageNumberModel.MaxAlive) errors.Add("Passou do teto de números vivos: " + DamageNumbers.AliveCount);
                        if (DamageNumbers.AliveCount < DamageNumberModel.MaxAlive) errors.Add("O pool devia estar cheio: " + DamageNumbers.AliveCount);
                        seen.Clear();
                        step = 4;
                        since = now;
                        return;
                    }
                    case 4: // os números somem sozinhos
                        if (now - since < 1.2f) return;
                        // A luta segue viva: um número real de um inimigo pode ter nascido agora; só os que ninguém explica contam como erro.
                        if (DamageNumbers.AliveCount > seen.Count) errors.Add("Números não sumiram em 1,2 s: " + DamageNumbers.AliveCount + " (novos desde então: " + string.Join(", ", seen.Select(x => x.kind + "/" + x.amount)) + ")");
                        Finish(errors);
                        return;
                }
            }

            void Expect(List<string> errors, List<Seen> list, NumberKind kind, NumberTier tier, int amount)
            {
                if (!list.Any(s => s.kind == kind && s.tier == tier && s.amount == amount))
                    errors.Add("Faltou o número " + kind + "/" + tier + "/" + amount + " (saíram: " + string.Join(", ", list.Select(s => s.kind + "/" + s.tier + "/" + s.amount)) + ")");
            }

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                Debug.Log("[Etapa4_11] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_11] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        static readonly Vector2Int[] Sizes = { new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) };

        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura411-" + Guid.NewGuid().ToString("N"));
            int size = 0, phase = 0;
            bool done = false, inGame = false, late1 = false, late2 = false;
            float start = -1f, since = 0f, burstAt = 0f;
            Etapa4_3a.GameViewSizes views = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_11", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = since = now;
                if (now - start > 200f) { errors.Add("Tempo esgotado na captura"); Finish(errors, false); return; }
                if (views == null) views = new Etapa4_3a.GameViewSizes();
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3 || now - since < 0.3f) return;
                    views.Select(Sizes[0]);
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
                    case 0: // espera a luta começar e o tamanho assentar
                        if (now - since < 2.5f) return;
                        phase = 1;
                        late1 = late2 = false;
                        burstAt = now;
                        Burst(player);
                        return;
                    case 1: // número em meio de vida; os do jogador saem escalonados, como numa luta de verdade
                        if (!late1 && now - burstAt >= 0.12f) { late1 = true; DamageNumbers.Show(NumberKind.Taken, NumberLayer.Life, 56, player.Combatant.HeadPoint); }
                        if (!late2 && now - burstAt >= 0.22f) { late2 = true; DamageNumbers.Show(NumberKind.Heal, NumberLayer.Life, 6, player.Combatant.HeadPoint); }
                        if (now - burstAt < 0.42f) return;
                        ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, "luta_" + Sizes[size].x + "x" + Sizes[size].y + ".png"));
                        phase = 2;
                        since = now;
                        return;
                    case 2:
                        if (now - since < 1.2f) return;
                        size++;
                        if (size >= Sizes.Length) { Finish(errors, true); return; }
                        views.Select(Sizes[size]);
                        phase = 0;
                        since = now;
                        return;
                }
            }, null);

            // Os três tipos e o dano alto, ao mesmo tempo, sobre o jogador e os inimigos vivos (o caminho real dos golpes é o da fumaça).
            void Burst(PlayerController player)
            {
                var enemies = Object.FindObjectsByType<EnemyBrain>().Where(e => e != null && !e.Combatant.IsDead).Take(4).ToList();
                var plan = new[]
                {
                    (NumberKind.Dealt, 25, false), (NumberKind.Dealt, 48, false), (NumberKind.Dealt, 18, true), (NumberKind.Dealt, 25, false),
                };
                for (int i = 0; i < enemies.Count && i < plan.Length; i++)
                    DamageNumbers.Show(plan[i].Item1, NumberLayer.Life, plan[i].Item2, enemies[i].Combatant.HeadPoint, plan[i].Item3);
                var head = player.Combatant.HeadPoint;
                DamageNumbers.Show(NumberKind.Taken, NumberLayer.Life, 18, head);
            }

            void Finish(List<string> errors, bool ok)
            {
                done = true;
                Time.timeScale = 1f;
                views?.Clean();
                Debug.Log("[Capturas4_11] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Capturas4_11] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 && ok ? 0 : 1);
            }
        }
    }
}
