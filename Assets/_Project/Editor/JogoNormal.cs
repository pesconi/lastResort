using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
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
    /// O jogo normal com o visual novo, do menu aos créditos, sem atalho nenhum: é o ciclo da <see cref="Etapa4_10"/> (piloto automático) conferindo a
    /// cada quadro que o jogador está de punhos ou com uma arma do chão (nunca a lâmina), que todo inimigo e todo chefão tem modelo, que as formas cinza
    /// dele estão apagadas, que as salas do setor 1 (e só elas) usam o cenário novo, que F1, F2 e F3 não fazem nada e que o filtro cai de verdade no final. Sem <c>-quit</c>, sem som.
    /// </summary>
    public static class JogoNormal
    {
        const int HoldFrames = 6;

        public static void SmokeTest()
        {
            var weapons = new SortedDictionary<string, int>();
            var roles = new SortedDictionary<int, SortedSet<string>>();
            var reported = new HashSet<string>();
            var seen = new Dictionary<EnemyBrain, int>();
            var scenery = new SortedSet<int>();
            Keyboard keys = null;
            int keyFrame = 0, watched = -1;
            float stainBefore = 0f, maxStain = 0f;
            bool keyArrived = false, finalSeen = false, fellInTheEnd = false, bloodInTheEnd = false;

            Etapa4_10.Run("JogoNormal", fight: false, timeout: 900f, eachFrame: Watch, atEnd: Report);

            void Fail(string what)
            {
                if (reported.Add(what)) Debug.LogError(what); // o SmokeRunner conta todo erro do log
            }

            void Watch()
            {
                if (!RunState.HasRun) return;
                if (TestStart.Active || ArtProof.Tools || ArtProof.ArtRooms) Fail("O jogo normal abriu com ferramentas de teste");
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (player == null) return;
                int room = RunState.Sector * 100 + RunState.Index;
                if (room != watched) { watched = room; keyFrame = 0; seen.Clear(); return; } // o primeiro quadro da sala ainda está montando

                string weapon = player.Weapon != null ? player.Weapon.displayName : "Lâmina";
                weapons[weapon] = weapons.TryGetValue(weapon, out int n) ? n + 1 : 1;
                if (player.Weapon == null) Fail("O jogador está com a lâmina no setor " + RunState.Sector + " sala " + RunState.Index);
                if (player.GetComponentInChildren<PersonLook>() == null) Fail("O jogador está sem modelo no setor " + RunState.Sector + " sala " + RunState.Index);

                string wrong = SceneryError();
                if (wrong != null) Fail(wrong);
                else if (SceneryProof.Instance != null) scenery.Add(RunState.CurrentRoom);

                foreach (var enemy in EnemyBrain.Active)
                {
                    if (enemy == null || !enemy.isActiveAndEnabled || enemy.Combatant.IsDead) continue; // ao cair, o modelo se solta do inimigo e fica no chão
                    seen.TryGetValue(enemy, out int frames);
                    seen[enemy] = frames + 1;
                    if (frames != 1) continue; // uma vez por inimigo, já montado
                    string name = enemy.GetType().Name;
                    if (!roles.TryGetValue(RunState.Sector, out var set)) roles[RunState.Sector] = set = new SortedSet<string>();
                    set.Add(name);
                    var look = enemy.GetComponentInChildren<PersonLook>();
                    if (look == null) { Fail(name + " sem modelo no setor " + RunState.Sector); continue; }
                    var grey = enemy.transform.Find("Visual");
                    if (grey != null && grey.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.GetComponentInParent<PersonLook>() == null))
                        Fail(name + " ainda mostra as formas cinza no setor " + RunState.Sector);
                    foreach (var r in enemy.GetComponentsInChildren<Renderer>(true))
                        if (r.name == "Coluna" && r.enabled && r.transform.parent.name is "Aviso Fase" or "Aviso Seguro") // as que cobrem o corpo; a da ordem do comandante fica acima da cabeça
                            Fail(name + " ainda tem a coluna vermelha (" + r.transform.parent.name + ")");
                }

                maxStain = Mathf.Max(maxStain, ArtProof.Stain.Value);
                PressTestKeys();
                WatchTheEnd(player);
            }

            // F1, F2 e F3 na primeira sala de cada setor, antes de qualquer morte.
            void PressTestKeys()
            {
                if (RunState.Index != 0 || Object.FindAnyObjectByType<FinalScene>() is { Active: true }) return;
                keys ??= InputSystem.AddDevice<Keyboard>("jogo-normal-teclas");
                keyFrame++;
                if (keyFrame == 2) { stainBefore = ArtProof.Stain.Value; InputSystem.QueueStateEvent(keys, new KeyboardState(Key.F1, Key.F2, Key.F3)); }
                if (keyFrame > 2 && keyFrame < 2 + HoldFrames && Keyboard.current == keys && keys.f1Key.isPressed && keys.f2Key.isPressed && keys.f3Key.isPressed) keyArrived = true;
                if (keyFrame != 2 + HoldFrames) return;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                if (!ArtProof.FilterOn) Fail("F1 tirou o filtro no jogo normal");
                if (!Mathf.Approximately(ArtProof.Stain.Value, stainBefore)) Fail("F3 mudou a mancha no jogo normal");
                if (SceneryError() != null) Fail("F2 trocou o cenário no jogo normal");
            }

            void WatchTheEnd(PlayerController player)
            {
                var scene = Object.FindAnyObjectByType<FinalScene>();
                if (scene == null || !scene.Active) { if (!ArtProof.FilterOn) Fail("O filtro caiu antes do final"); return; }
                finalSeen = true;
                if (scene.Sequence.Stage == FinalStage.Corridor && !ArtProof.FilterOn) Fail("O filtro caiu antes do botão");
                if (scene.Sequence.Stage != FinalStage.Credits) return;
                var hero = player.GetComponentInChildren<PersonLook>();
                if (hero == null) return;
                fellInTheEnd |= !ArtProof.FilterOn && PersonLook.All.Where(l => l.HasShadow).All(l => l.Filter < 0.01f);
                bloodInTheEnd |= hero.StainFilter < 0.01f && hero.Stain > 0.5f;
            }

            void Report()
            {
                Debug.Log("[JogoNormal] Quadros por arma: " + string.Join(", ", weapons.Select(w => w.Key + " " + w.Value)));
                foreach (var s in roles) Debug.Log("[JogoNormal] Setor " + s.Key + ", com modelo: " + string.Join(", ", s.Value));
                Debug.Log("[JogoNormal] Mancha máxima " + maxStain.ToString("0.00") + "; F1, F2 e F3 chegaram ao jogo: " + keyArrived);
                Debug.Log("[JogoNormal] Salas do setor 1 com o cenário novo: " + string.Join(", ", scenery));
                if (scenery.Count < 10) Fail("Poucas salas do setor 1 com o cenário novo: " + scenery.Count);
                if (!weapons.ContainsKey("Punhos")) Fail("O jogador nunca esteve de punhos");
                if (!weapons.ContainsKey("Cano")) Fail("O jogador nunca pegou o cano do Civil");
                if (!keyArrived) Fail("As teclas F1, F2 e F3 não chegaram ao jogo: a conferência não vale");
                if (!finalSeen) Fail("O corredor final não apareceu");
                if (!fellInTheEnd) Fail("O filtro não caiu nas pessoas até os créditos");
                if (!bloodInTheEnd) Fail("A mancha do protagonista não virou sangue até os créditos");
                if (keys != null) InputSystem.RemoveDevice(keys);
            }
        }

        /// <summary>Nulo quando o cenário está certo para o lugar: ligado e da própria sala no setor 1, ausente nos setores 2 e 3 e no corredor final.</summary>
        static string SceneryError()
        {
            var proof = SceneryProof.Instance;
            string where = " no setor " + RunState.Sector + " sala " + RunState.CurrentRoom + (RunState.InFinal ? " (final)" : "");
            if (RunState.Sector != 1 || RunState.InFinal) return proof == null ? null : "O cenário do setor 1 apareceu" + where;
            if (proof == null || !proof.IsOn) return "Sem o cenário novo" + where;
            if (SceneryProof.Tools) return "Ferramentas do cenário ligadas" + where;
            return proof.Scenery.room == RunState.CurrentRoom ? null : "Cenário da sala " + proof.Scenery.room + where;
        }

        enum Back { Menu, Buy, Fight, Reborn, Menu2, Continued }

        /// <summary>
        /// Recomeçar e continuar no jogo normal: compra do corpo com punhos, morte com o cano na mão e a roupa manchada, cápsula limpa e de punhos, menu e
        /// "Continuar" pelo save. Sem <c>-quit</c>, sem som, em pasta temporária.
        /// </summary>
        public static void RecomecoSmokeTest()
        {
            AudioListener.volume = 0f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-recomeco-" + System.Guid.NewGuid().ToString("N"));
            var step = Back.Menu;
            float start = -1f, since = 0f;
            int place = -1;
            bool done = false, left = false;
            RoomDirector seen = null;
            WeaponData fists = null;
            WeaponData pipe = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "JogoNormalRecomeco", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 120f) { errors.Add("Tempo esgotado (" + step + ", " + RunState.Depth + ")"); Finish(errors); return; }

                if (step is Back.Menu or Back.Menu2)
                {
                    var menu = Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3 || now - since < 0.5f) return;
                    if (step == Back.Menu)
                    {
                        Directory.CreateDirectory(folder);
                        Persistence.FolderOverride = folder;
                        menu.Refresh();
                        menu.PlayNew(true);
                        step = Back.Buy;
                    }
                    else
                    {
                        if (!menu.CanContinue) errors.Add("O menu não deixa continuar depois da morte");
                        menu.ContinueSaved();
                        step = Back.Continued;
                    }
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (director != seen) { seen = director; since = now; left = false; }
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                if (left || now - since < 0.6f) return;
                // Carregadas aqui a cada vez: guardadas de antes da troca de cena, a Unity as descarrega e viram "sem arma".
                fists = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Project/Dados/Armas/Punhos.asset");
                pipe = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Project/Dados/Armas/Cano.asset");

                switch (step)
                {
                    case Back.Buy:
                        CheckClean(errors, player, 0);
                        BodyShop.Earn(BodyState.Data, 200);
                        if (BodyState.Buy("lamina") != BuyResult.Bought) errors.Add("A melhoria do corpo não foi comprada");
                        player.ApplyBody(BodyState.Modifiers());
                        CheckStrikes(errors, player, fists, 2, "depois da compra");
                        Etapa3_4.Teleport(player, director.Exit.PassPoint);
                        left = true;
                        step = Back.Fight;
                        return;

                    case Back.Fight:
                        if (director.Status != RoomDirector.Outcome.Fighting) { errors.Add("A primeira sala não abriu em combate: " + director.Status); Finish(errors); return; }
                        CheckStrikes(errors, player, fists, 2, "na sala seguinte");
                        player.SetWeapon(pipe);
                        CheckStrikes(errors, player, pipe, 2, "com o cano");
                        var enemy = EnemyBrain.Active.First(e => e != null && !e.Combatant.IsDead);
                        enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, enemy.transform.forward, 0f));
                        if (ArtProof.Stain.Value <= 0f) errors.Add("A morte de um inimigo não manchou a roupa");
                        place = ArtProof.Stain.Place;
                        player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                        if (!player.IsDead) errors.Add("O jogador não morreu");
                        left = true;
                        step = Back.Reborn;
                        return;

                    case Back.Reborn:
                        CheckClean(errors, player, 2);
                        if (ArtProof.Stain.Place == place) errors.Add("A mancha voltou no mesmo lugar da tentativa anterior");
                        director.QuitToMenu("Menu");
                        since = now;
                        step = Back.Menu2;
                        return;

                    case Back.Continued:
                        if (!Persistence.Enabled || Persistence.LastLoadStatus != LoadStatus.Loaded) errors.Add("Continuar não leu o save (" + Persistence.LastLoadStatus + ")");
                        CheckClean(errors, player, 2);
                        Finish(errors);
                        return;
                }
            }, null);

            // A cápsula de uma tentativa: punhos com o corpo comprado, roupa limpa, modelo e filtro no lugar.
            void CheckClean(List<string> errors, PlayerController player, int bodyDamage)
            {
                string where = step + ": ";
                if (!RunState.IsCapsule) errors.Add(where + "não começou na cápsula (" + RunState.Depth + ")");
                if (ArtProof.Tools || !ArtProof.FilterOn) errors.Add(where + "filtro desligado ou ferramentas de teste ligadas");
                if (ArtProof.Stain.Value != 0f) errors.Add(where + "a roupa começou manchada: " + ArtProof.Stain.Value);
                var look = player.GetComponentInChildren<PersonLook>();
                if (look == null || look.Stain > 0.001f || look.StainFilter < 0.99f) errors.Add(where + "modelo do protagonista ausente, manchado ou com a mancha sem o filtro");
                if (SceneryError() is { } wrong) errors.Add(where + wrong);
                CheckStrikes(errors, player, fists, bodyDamage, step.ToString());
                Debug.Log("[JogoNormalRecomeco] " + where + "arma " + (player.Weapon != null ? player.Weapon.displayName : "Lâmina") + ", dano " + player.BaseTuning.attack.damage
                          + ", mancha " + ArtProof.Stain.Value + " no lugar " + ArtProof.Stain.Place + ", tentativa " + RunState.Runs);
            }

            void CheckStrikes(List<string> errors, PlayerController player, WeaponData want, int bodyDamage, string where)
            {
                if (want == null || player.Weapon != want) { errors.Add(where + ": arma errada, " + (player.Weapon != null ? player.Weapon.displayName : "Lâmina")); return; }
                int damage = player.BaseTuning.attack.damage, expected = want.strikes[0].attack.damage + bodyDamage;
                if (damage != expected) errors.Add(where + ": dano " + damage + " (esperado " + expected + ")");
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[JogoNormalRecomeco] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[JogoNormalRecomeco] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        enum Again { Menu, First, Final, Credits, MenuAgain, Continued, MenuNew, Second, Fight }

        /// <summary>
        /// A partida depois do final, no jogo normal e sem ferramenta de teste: o botão derruba o filtro, os créditos correm inteiros e voltam sozinhos ao
        /// menu; daí "Continuar" e "Jogar" têm de abrir a cápsula com o filtro ligado, a roupa limpa e os punhos, e a primeira sala com as sombras de volta.
        /// O caminho até o corredor é encurtado (a <see cref="SmokeTest"/> joga o ciclo inteiro). Sem <c>-quit</c>, sem som, em pasta temporária.
        /// </summary>
        public static void SegundaPartidaSmokeTest()
        {
            AudioListener.volume = 0f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-segunda-" + System.Guid.NewGuid().ToString("N"));
            var step = Again.Menu;
            float start = -1f, since = 0f;
            bool done = false, left = false;
            RoomDirector seen = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "JogoNormalSegunda", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 180f) { errors.Add("Tempo esgotado (" + step + ", " + RunState.Depth + ")"); Finish(errors); return; }

                var menu = Object.FindAnyObjectByType<MainMenu>();
                if (menu != null)
                {
                    if (step == Again.Credits) { step = Again.MenuAgain; since = now; }
                    if (frame < 3 || now - since < 0.5f) return;
                    switch (step)
                    {
                        case Again.Menu:
                            Directory.CreateDirectory(folder);
                            Persistence.FolderOverride = folder;
                            menu.Refresh();
                            menu.PlayNew(true);
                            step = Again.First;
                            return;
                        case Again.MenuAgain:
                            if (ArtProof.FilterOn) errors.Add("O filtro voltou antes de outra partida começar: a prova não vale");
                            if (!menu.CanContinue) errors.Add("O menu não deixa continuar depois do final");
                            if (!ProgressStore.Load(Persistence.ProgressPath, out _).firstCycleCompleted) errors.Add("O save não marcou o fim do ciclo");
                            menu.ContinueSaved();
                            step = Again.Continued;
                            return;
                        case Again.MenuNew:
                            menu.PlayNew(true);
                            step = Again.Second;
                            return;
                    }
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (director != seen) { seen = director; since = now; left = false; }
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                if (left || now - since < 0.6f) return;

                switch (step)
                {
                    case Again.First:
                        CheckStart(errors, player);
                        var campaign = AssetDatabase.LoadAssetAtPath<SectorCatalog>("Assets/_Project/Dados/Setores/CatalogoSetores.asset");
                        for (int number = 2; number <= 3; number++) RunState.EnterSector(campaign.Find(number).Plan, -1);
                        while (!RunState.IsLastRoom) RunState.Advance(-1);
                        RunState.EnterFinal(-1);
                        left = true;
                        step = Again.Final;
                        UnityEngine.SceneManagement.SceneManager.LoadScene(campaign.Find(3).sceneName);
                        return;

                    case Again.Final:
                        var final = Object.FindAnyObjectByType<FinalScene>();
                        if (final == null || !director.IsFinal) { errors.Add("Não chegou ao corredor do final"); Finish(errors); return; }
                        if (SceneryError() is { } leftover && !errors.Contains(leftover)) errors.Add(leftover);
                        if (final.Sequence.Stage == FinalStage.Corridor)
                        {
                            ArtProof.Stain.Set(0.5f);
                            Etapa3_4.Teleport(player, final.Room.Wife.position - Vector3.forward * 3.5f);
                            return;
                        }
                        if (final.Sequence.Stage != FinalStage.Approach) return;
                        if (!ArtProof.FilterOn) errors.Add("O filtro já estava caído antes do botão");
                        Etapa3_4.Teleport(player, final.Room.Button.position - Vector3.forward);
                        if (!final.PressButton()) errors.Add("O botão não disparou");
                        if (ArtProof.FilterOn) errors.Add("O botão não derrubou o filtro");
                        step = Again.Credits; // a cena segue sozinha até o menu
                        return;

                    case Again.Continued:
                        CheckStart(errors, player);
                        left = true;
                        since = now;
                        step = Again.MenuNew;
                        director.QuitToMenu("Menu");
                        return;

                    case Again.Second:
                        CheckStart(errors, player);
                        left = true;
                        step = Again.Fight;
                        Etapa3_4.Teleport(player, director.Exit.PassPoint);
                        return;

                    case Again.Fight:
                        if (director.Status != RoomDirector.Outcome.Fighting) { errors.Add("A primeira sala não abriu em combate: " + director.Status); Finish(errors); return; }
                        var enemies = EnemyBrain.Active.Where(e => e != null && !e.Combatant.IsDead).ToList();
                        if (enemies.Count == 0) errors.Add("Nenhum inimigo na primeira sala");
                        foreach (var enemy in enemies)
                        {
                            var look = enemy.GetComponentInChildren<PersonLook>();
                            if (look == null || look.Filter < 0.99f || look.Target < 0.99f) errors.Add(enemy.name + ": sem modelo ou sem a sombra na segunda partida");
                        }
                        Debug.Log("[JogoNormalSegunda] Segunda partida: " + enemies.Count + " inimigos em sombra, filtro " + ArtProof.FilterOn);
                        Finish(errors);
                        return;
                }
            }, null);

            void CheckStart(List<string> errors, PlayerController player)
            {
                string where = step + ": ";
                if (!RunState.IsCapsule) errors.Add(where + "não começou na cápsula (" + RunState.Depth + ")");
                if (ArtProof.Tools || !ArtProof.FilterOn) errors.Add(where + "filtro desligado ou ferramentas de teste ligadas");
                if (ArtProof.Stain.Value != 0f) errors.Add(where + "a roupa começou manchada: " + ArtProof.Stain.Value);
                var look = player.GetComponentInChildren<PersonLook>();
                if (look == null || look.Stain > 0.001f || look.StainFilter < 0.99f) errors.Add(where + "modelo do protagonista ausente, manchado ou com a mancha sem o filtro");
                if (SceneryError() is { } wrong) errors.Add(where + wrong);
                var fists = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Project/Dados/Armas/Punhos.asset");
                if (fists == null || player.Weapon != fists) errors.Add(where + "arma errada, " + (player.Weapon != null ? player.Weapon.displayName : "Lâmina"));
                Debug.Log("[JogoNormalSegunda] " + where + "filtro " + ArtProof.FilterOn + ", mancha " + ArtProof.Stain.Value + ", tentativa " + RunState.Runs);
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[JogoNormalSegunda] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[JogoNormalSegunda] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
