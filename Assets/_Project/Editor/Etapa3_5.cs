using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Core;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.5: loop completo. Cena do menu (primeira do build), pausa no setor e a fumaça que joga
    /// menu → ciclo inteiro → tela de fim → menu → continuar, conferindo o progresso salvo em disco.
    /// </summary>
    public static class Etapa3_5
    {
        public const string MenuScenePath = "Assets/Scenes/Menu.unity";

        [MenuItem("LastResort/Etapa 3.5 - Criar cena do menu")]
        public static void CreateMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.04f, 0.05f);
            cameraGo.AddComponent<AudioListener>();
            new GameObject("Menu").AddComponent<MainMenu>();
            EditorSceneManager.SaveScene(scene, MenuScenePath);

            // O menu é a primeira cena do build; as outras ficam como estavam, na mesma ordem.
            var others = EditorBuildSettings.scenes.Where(s => s.path != MenuScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuScenePath, true) }.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa3_5] Cena criada: " + MenuScenePath + " (índice 0 do build).");
        }

        /// <summary>Gera de novo o setor (12 salas, pausa) e o menu.</summary>
        [MenuItem("LastResort/Etapa 3.5 - Criar setor e menu")]
        public static void CreateAll()
        {
            Etapa3.CreateScene();
            CreateMenuScene();
        }

        /// <summary>Chamado por <see cref="Etapa3.CreateScene"/>: a pausa (continuar / voltar ao menu).</summary>
        public static void Wire(GameObject sala, RoomDirector director)
        {
            Etapa3.Set(sala.AddComponent<PauseScreen>(), ("director", director));
        }

        // ================================================================== Fumaça

        /// <summary>Setores do ciclo.</summary>
        const int Sectors = 3;

        enum Phase { Menu, Run, BackInMenu, Continued }

        /// <summary>
        /// Sem -quit. Menu → jogo novo → os setores todos com jogador automático → tela de fim → menu → continuar.
        /// Confere o save (lido de novo do disco), o relatório de medição e a pausa. Usa uma pasta temporária.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 420f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + System.Guid.NewGuid().ToString("N"));
            var phase = Phase.Menu;
            float start = -1f, roomStart = 0f, endWait = -1f, phaseStart = 0f;
            bool done = false, doorTaken = false, pauseChecked = false, finalPhase = false;
            RoomDirector seen = null;
            var visited = new List<string>();
            string dbg = "";

            SmokeRunner.Run(MenuScenePath, "Etapa3_5", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado (fase " + phase + "; sala " + RunState.Index + "; " + dbg + ")");
                    Finish(errors);
                    return;
                }

                var menu = Object.FindAnyObjectByType<MainMenu>();
                switch (phase)
                {
                    case Phase.Menu:
                        if (menu == null || frame < 3) return;
                        Persistence.FolderOverride = folder;
                        menu.Refresh();
                        if (menu.CanContinue) errors.Add("Continuar liberado sem save");
                        menu.PlayNew();
                        if (menu.IsConfirming) errors.Add("Jogo novo pediu confirmação sem save");
                        if (!Persistence.Enabled) errors.Add("Jogo novo não ligou o save");
                        if (!File.Exists(Persistence.ProgressPath)) errors.Add("Jogo novo não criou o arquivo de progresso");
                        phase = Phase.Run;
                        return;

                    case Phase.BackInMenu:
                        if (menu == null || now - phaseStart < 0.5f) return;
                        if (Persistence.Enabled) errors.Add("O save continuou ligado no menu");
                        if (!menu.CanContinue) errors.Add("Continuar não liberou com save no disco");
                        if (Time.timeScale != 1f) errors.Add("Menu com o tempo parado");
                        menu.PlayNew();
                        if (!menu.IsConfirming) errors.Add("Jogo novo sobre um save não pediu confirmação");
                        menu.ContinueSaved();
                        phase = Phase.Continued;
                        phaseStart = now;
                        return;

                    case Phase.Continued:
                        var d = Object.FindAnyObjectByType<RoomDirector>();
                        if (d == null || now - phaseStart < 0.5f) return;
                        var data = StoryState.Progress.Data;
                        if (!Persistence.Enabled) errors.Add("Continuar não ligou o save");
                        if (Persistence.LastLoadStatus != LoadStatus.Loaded) errors.Add("Continuar não leu o save (" + Persistence.LastLoadStatus + ")");
                        if (data.attempts != 1 || data.sectorsCompleted != Sectors) errors.Add("Progresso errado ao continuar: " + data.attempts + " tentativas, " + data.sectorsCompleted + " setores");
                        if (!StoryState.Progress.IsUnlocked(StoryProgress.BossMemory)) errors.Add("Memória do chefão perdida ao continuar");
                        if (!RunState.IsCapsule) errors.Add("Continuar não começou na cápsula");
                        Finish(errors);
                        return;
                }

                // Phase.Run: o mesmo jogador automático da Etapa3_4, sem mortes.
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                var end = Object.FindAnyObjectByType<CycleEndScreen>();
                var pause = Object.FindAnyObjectByType<PauseScreen>();
                if (director == null || player == null || memory == null || end == null || pause == null)
                {
                    dbg = "director=" + (director != null) + " player=" + (player != null) + " memory=" + (memory != null)
                          + " end=" + (end != null) + " pause=" + (pause != null);
                    return;
                }
                if (director != seen)
                {
                    seen = director;
                    roomStart = now;
                    doorTaken = false;
                    var loader = Object.FindAnyObjectByType<RoomLoader>();
                    if (!director.IsFinal) visited.Add(loader != null && loader.Current != null ? loader.Current.DisplayName : "?");
                }
                float inRoom = now - roomStart;
                dbg = "inRoom=" + inRoom + " ts=" + Time.timeScale + " fin=" + finalPhase;

                if (memory.IsShowing) { memory.Skip(); return; }
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) { upgrades.Choose(0); return; }

                if (finalPhase)
                {
                    if (director.IsFinal)
                    {
                        CheckSaved(errors, visited);
                        director.QuitToMenu("Menu");
                        phase = Phase.BackInMenu;
                        phaseStart = now;
                    }
                    else if (now - endWait > 20f)
                    {
                        errors.Add("A tela de fim do ciclo não abriu");
                        Finish(errors);
                    }
                    return;
                }

                if (player.IsDead) { errors.Add("O jogador automático morreu"); Finish(errors); return; }
                if (player.Combatant.Health.Current < player.Combatant.Health.Max)
                    player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);
                if (inRoom < 0.6f) return;

                int index = RunState.Index;
                if (!pauseChecked && index == 1 && director.Status == RoomDirector.Outcome.Fighting)
                {
                    pauseChecked = true;
                    pause.Open();
                    if (!pause.IsShowing || Time.timeScale != 0f) errors.Add("A pausa não parou o jogo");
                    pause.Resume();
                    if (pause.IsShowing || Time.timeScale != 1f) errors.Add("Continuar da pausa não soltou o jogo");
                    return;
                }

                if (index > 0 && !doorTaken) Etapa3_4.KillAll();
                bool canLeave = index == 0 || (director.Status == RoomDirector.Outcome.Cleared && inRoom > 1.2f);
                if (!canLeave || doorTaken) return;
                doorTaken = true;
                Etapa3_4.Teleport(player, director.Exit.PassPoint);
                if (RunState.IsBossRoom && director.NextSector == null)
                {
                    finalPhase = true;
                    endWait = now;
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_5] Salas visitadas: " + string.Join(" > ", visited));
                Debug.Log("[Etapa3_5] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_5] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>Lê de novo do disco o progresso e o relatório da tentativa que acabou de vencer o ciclo.</summary>
        static void CheckSaved(List<string> errors, List<string> visited)
        {
            var data = ProgressStore.Load(Persistence.ProgressPath, out var status);
            if (status != LoadStatus.Loaded || data == null)
            {
                errors.Add("Progresso não pôde ser lido do disco (" + status + ")");
                return;
            }
            if (data.attempts != 1) errors.Add("Tentativas salvas: " + data.attempts);
            if (data.sectorsCompleted != Sectors) errors.Add("Setores completos salvos: " + data.sectorsCompleted);
            // Sem morrer, a tentativa libera só a memória da metade e a do chefão (as outras vêm das reimpressões).
            if (!data.unlockedMemories.Contains(StoryProgress.MidpointMemory) || !data.unlockedMemories.Contains(StoryProgress.BossMemory))
                errors.Add("Memórias salvas: " + string.Join(",", data.unlockedMemories));
            if (data.seenMemories.Count != data.unlockedMemories.Count) errors.Add("Memórias vistas salvas: " + string.Join(",", data.seenMemories));
            if (data.bestClearSeconds <= 0f || data.bestCycleSeconds <= data.bestClearSeconds) errors.Add("Tempos do setor 1 e do ciclo salvos: " + data.bestClearSeconds + " e " + data.bestCycleSeconds);
            if (data.voiceIds.Count == 0) errors.Add("Falas vistas não foram salvas");

            if (!File.Exists(Persistence.ReportPath)) { errors.Add("Relatório de medição não foi gravado"); return; }
            var lines = File.ReadAllLines(Persistence.ReportPath).Where(l => l.Trim().Length > 0).ToArray();
            if (lines.Length != 1) { errors.Add("Relatório com " + lines.Length + " linhas (esperada 1)"); return; }
            var report = JsonUtility.FromJson<AttemptReport>(lines[0]);
            if (report.outcome != AttemptReport.CycleComplete) errors.Add("Desfecho no relatório: " + report.outcome);
            if (report.rooms.Count != visited.Count) errors.Add("Relatório com " + report.rooms.Count + " salas; visitadas " + visited.Count);
            if (report.roomsCleared != visited.Count - Sectors) errors.Add("Salas limpas no relatório: " + report.roomsCleared);
            if (report.playSeconds <= 0f) errors.Add("Tempo de jogo zerado no relatório");
            for (int i = 0; i < report.rooms.Count && i < visited.Count; i++)
                if (report.rooms[i].room != visited[i]) errors.Add("Sala " + i + " no relatório: " + report.rooms[i].room + " (era " + visited[i] + ")");
        }
    }
}
