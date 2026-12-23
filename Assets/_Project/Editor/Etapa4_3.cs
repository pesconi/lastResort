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
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.3: cena da esposa e final trágico. Monta o corredor (prefab) e liga a cena do final no setor. A cena do
    /// setor sai de <c>Etapa3_5.CreateAll</c>, que chama <see cref="Wire"/>. Peças e figuras simples geradas por código.
    /// </summary>
    public static class Etapa4_3
    {
        const string FinalDir = "Assets/_Project/Salas/Final";
        const string HumanMaterialPath = "Assets/_Project/Materiais/Estilo/Esposa.mat";

        /// <summary>Material da "pessoa de verdade": o que o filtro escondia (cor quente, provisória).</summary>
        static Material EnsureHumanMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(HumanMaterialPath);
            if (mat != null) { mat.SetColor("_BaseColor", new Color(0.5f, 0.42f, 0.42f)); EditorUtility.SetDirty(mat); return mat; }
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader) { name = "Esposa" };
            mat.SetColor("_BaseColor", new Color(0.5f, 0.42f, 0.42f));
            mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, HumanMaterialPath);
            return mat;
        }

        /// <summary>O corredor: duas paredes, a esposa (sombra), o botão, as cápsulas dos filhos e luzes. Salvo como prefab.</summary>
        internal static RoomLayout BuildCorridor()
        {
            Etapa3.EnsureFolder(FinalDir);
            var trim = Etapa3.LoadMat("Estrutura");
            var cold = Etapa3.LoadMat("FaixaFria");
            var warm = Etapa3.LoadMat("FaixaQuente");
            var silhouette = Etapa3.LoadMat("Silhueta");
            var human = EnsureHumanMaterial();

            var root = new GameObject("Corredor final");
            var layout = root.AddComponent<RoomLayout>();
            Etapa3.Set(layout, ("displayName", "Corredor final"));
            var t = root.transform;

            // Paredes longas (com colisor) e a faixa fria no pé delas.
            foreach (float side in new[] { -3f, 3f })
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Parede do corredor";
                wall.transform.SetParent(t, false);
                // A câmera olha de -x: essa parede é baixa, senão tapa a cápsula do filho daquele lado.
                float height = side < 0f ? 0.5f : 2.8f;
                wall.transform.localPosition = new Vector3(side, height * 0.5f, 0f);
                wall.transform.localScale = new Vector3(0.5f, height, 17f);
                wall.GetComponent<Renderer>().sharedMaterial = trim;
                Etapa3.Deco(PrimitiveType.Cube, "Faixa", t, new Vector3(side * 0.9f, 0.05f, 0f), new Vector3(0.12f, 0.04f, 16.5f), cold);
            }

            // A esposa: silhueta de braços erguidos, sem colisor e sem Combatant (nada a alcança).
            var wife = new GameObject("Esposa").transform;
            wife.SetParent(t, false);
            wife.localPosition = new Vector3(0f, 0f, 2f);
            wife.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var parts = new List<Renderer>();
            Part(PrimitiveType.Capsule, "Tronco", new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 0.6f, 0.4f), Vector3.zero);
            Part(PrimitiveType.Sphere, "Cabeca", new Vector3(0f, 1.78f, 0f), new Vector3(0.34f, 0.38f, 0.36f), Vector3.zero);
            Part(PrimitiveType.Capsule, "Braco E", new Vector3(-0.38f, 1.35f, 0.1f), new Vector3(0.14f, 0.4f, 0.14f), new Vector3(-25f, 0f, 20f));
            Part(PrimitiveType.Capsule, "Braco D", new Vector3(0.38f, 1.35f, 0.1f), new Vector3(0.14f, 0.4f, 0.14f), new Vector3(-25f, 0f, -20f));
            Part(PrimitiveType.Capsule, "Perna E", new Vector3(-0.14f, 0.35f, 0f), new Vector3(0.16f, 0.36f, 0.16f), Vector3.zero);
            Part(PrimitiveType.Capsule, "Perna D", new Vector3(0.14f, 0.35f, 0f), new Vector3(0.16f, 0.36f, 0.16f), Vector3.zero);
            void Part(PrimitiveType type, string name, Vector3 at, Vector3 scale, Vector3 euler)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(wife, false);
                go.transform.localPosition = at;
                go.transform.localScale = scale;
                go.transform.localRotation = Quaternion.Euler(euler);
                var renderer = go.GetComponent<Renderer>();
                renderer.sharedMaterial = silhouette;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                parts.Add(renderer);
            }
            var faceGo = new GameObject("Rosto");
            faceGo.transform.SetParent(wife, false);
            faceGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            faceGo.transform.localScale = Vector3.one * 0.48f; // pouco maior que a cabeça (0,34 x 0,38)
            var faceSprite = faceGo.AddComponent<SpriteRenderer>();

            // O botão: pedestal e disco quente (some quando apertado).
            var button = new GameObject("Botao").transform;
            button.SetParent(t, false);
            button.localPosition = new Vector3(0f, 0f, 7f);
            Etapa3.Deco(PrimitiveType.Cylinder, "Pedestal", button, new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.4f, 0.9f), trim);
            Etapa3.Deco(PrimitiveType.Cylinder, "Disco", button, new Vector3(0f, 0.84f, 0f), new Vector3(0.6f, 0.05f, 0.6f), warm);
            var glow = button.Find("Disco").GetComponent<Renderer>();

            // As cápsulas dos filhos, uma de cada lado, com a figura dentro.
            var capsules = new List<GameObject>();
            foreach (float side in new[] { -2.3f, 2.3f })
            {
                var capsule = new GameObject("Capsula do filho").transform;
                capsule.SetParent(t, false);
                capsule.localPosition = new Vector3(side, 0f, 5f);
                Etapa3.Deco(PrimitiveType.Cylinder, "Base", capsule, new Vector3(0f, 0.12f, 0f), new Vector3(1.2f, 0.12f, 1.2f), trim);
                Etapa3.Deco(PrimitiveType.Cylinder, "Topo", capsule, new Vector3(0f, 2.3f, 0f), new Vector3(1.2f, 0.08f, 1.2f), trim);
                for (int i = 0; i < 4; i++)
                {
                    float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                    Etapa3.Deco(PrimitiveType.Cube, "Haste", capsule, new Vector3(Mathf.Cos(angle) * 0.5f, 1.2f, Mathf.Sin(angle) * 0.5f), new Vector3(0.06f, 2.1f, 0.06f), cold);
                }
                bool girl = side < 0f;
                Etapa3.Deco(PrimitiveType.Capsule, "Corpo", capsule, new Vector3(0f, girl ? 0.8f : 0.72f, 0f), girl ? new Vector3(0.34f, 0.5f, 0.3f) : new Vector3(0.3f, 0.45f, 0.26f), warm);
                Etapa3.Deco(PrimitiveType.Sphere, "Cabeca", capsule, new Vector3(0f, girl ? 1.45f : 1.3f, 0f), Vector3.one * (girl ? 0.3f : 0.28f), warm);
                capsules.Add(capsule.gameObject);
            }

            var lights = new List<Light>();
            foreach (float z in new[] { -4f, 1f, 6f })
            {
                var light = new GameObject("Luz").AddComponent<Light>();
                light.transform.SetParent(t, false);
                light.transform.localPosition = new Vector3(0f, 2.5f, z);
                light.type = LightType.Point;
                light.color = new Color(0.55f, 0.85f, 1f);
                light.intensity = 3f;
                light.range = 8f;
                lights.Add(light);
            }

            var room = root.AddComponent<FinalRoom>();
            Etapa3.Set(room, ("wife", wife), ("button", button), ("wifeParts", parts.ToArray()), ("filtered", silhouette), ("human", human),
                ("buttonGlow", glow), ("face", faceGo.transform), ("faceSprite", faceSprite),
                ("capsules", capsules.ToArray()), ("lights", lights.ToArray()), ("scenery", CenaFinal.Build(t)));

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, FinalDir + "/Corredor.prefab").GetComponent<RoomLayout>();
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Chamado por <see cref="Etapa3.CreateScene"/>: monta o corredor e liga a cena do final à sala.</summary>
        public static void Wire(GameObject sala, RoomDirector director, PlayerController player, RoomLoader loader)
        {
            var corridor = BuildCorridor();
            Etapa3.Set(loader, ("finalRoom", corridor));
            var overlay = Object.FindAnyObjectByType<MemoryOverlay>();
            var visual = GameObject.Find("Pos/Visual");
            Etapa3.Set(sala.AddComponent<FinalScene>(),
                ("director", director), ("loader", loader), ("player", player), ("memory", overlay),
                ("voice", sala.GetComponent<VoiceBanner>()), ("filterVolume", visual != null ? visual.GetComponent<Volume>() : null));
        }

        [MenuItem("LastResort/Etapa 4.3 - Criar setor, menu e final")]
        public static void CreateAll() => Etapa3_5.CreateAll();

        // ================================================================== Fumaça

        enum Step { Menu, ToBoss, Boss, Final, Wife, Button, Reveal, FinalMemory, Credits, BackInMenu }

        /// <summary>
        /// Sem -quit. Menu → jogo novo → vai direto à sala do chefão do setor 3 → vence o chefão provisório → memórias
        /// pendentes → corredor do final: a esposa não pode ser ferida, a 21 toca diante dela, o botão só vale depois,
        /// o filtro cai (material, pós, rosto, cápsulas), a Voz diz "missão cumprida" e se cala, a 22 aparece, os
        /// créditos aparecem, o save fica marcado e "Continuar" segue funcionando. Pasta temporária.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 240f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + System.Guid.NewGuid().ToString("N"));
            var step = Step.Menu;
            float start = -1f, stepStart = 0f;
            bool done = false, spoke = false, silenced = false, sawCredits = false;

            var seenMemories = new List<int>();
            float breathAt = -1f, breath = 0f, moved = 0f;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_3", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado (etapa " + step + ")");
                    Finish(errors);
                    return;
                }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                var final = Object.FindAnyObjectByType<FinalScene>();
                var voice = Object.FindAnyObjectByType<VoiceBanner>();
                if (memory != null && memory.IsShowing && memory.CurrentNumber != 0 && !seenMemories.Contains(memory.CurrentNumber)) seenMemories.Add(memory.CurrentNumber);

                switch (step)
                {
                    case Step.Menu:
                        if (menu == null || frame < 3) return;
                        Persistence.FolderOverride = folder;
                        menu.Refresh();
                        menu.PlayNew();
                        step = Step.ToBoss;
                        stepStart = now;
                        return;

                    case Step.ToBoss:
                        if (director == null || player == null || now - stepStart < 0.5f) return;
                        // Pula para a sala do chefão do setor 3, com vida cheia (a progressão até lá é de outras fumaças).
                        var third = AssetDatabase.FindAssets("t:SectorCatalog").Select(g => AssetDatabase.LoadAssetAtPath<SectorCatalog>(AssetDatabase.GUIDToAssetPath(g))).First().Find(3);
                        RunState.EnterSector(third.Plan, player.Combatant.Health.Max);
                        while (!RunState.IsLastRoom) RunState.Advance(player.Combatant.Health.Max);
                        UnityEngine.SceneManagement.SceneManager.LoadScene(third.sceneName);
                        step = Step.Boss;
                        stepStart = now;
                        return;

                    case Step.Boss:
                        if (director == null || player == null || now - stepStart < 0.8f) return;
                        if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                        if (RunState.InFinal) { step = Step.Final; stepStart = now; return; }
                        if (director.IsFinal) return;
                        if (!RunState.IsBossRoom || director.NextSector != null) { errors.Add("Não chegou à sala do último chefão"); Finish(errors); return; }
                        if (director.Status == RoomDirector.Outcome.Fighting)
                        {
                            Etapa3_4.KillAll();
                            return;
                        }
                        if (director.Status == RoomDirector.Outcome.Cleared && now - stepStart > 1.5f)
                            Etapa3_4.Teleport(player, director.Exit.PassPoint);
                        return;

                    case Step.Final:
                        if (final == null || !final.Active || now - stepStart < 0.6f) { if (now - stepStart > 10f) { errors.Add("Corredor do final não montou"); Finish(errors); } return; }
                        if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                        if (!director.IsFinal || !RunState.InFinal) errors.Add("Cena do final sem o modo final");
                        if (final.Sequence.Stage != FinalStage.Corridor) errors.Add("Final não começou no corredor: " + final.Sequence.Stage);
                        var room = final.Room;
                        if (room.Wife.GetComponentInChildren<LastResort.Combat.Combatant>() != null) errors.Add("A esposa tem Combatant (poderia ser ferida)");
                        foreach (var hit in Physics.OverlapSphere(room.Wife.position + Vector3.up, 2f))
                            if (LastResort.Combat.CombatantRegistry.TryGet(hit, out _) && hit.GetComponentInParent<PlayerController>() == null)
                                errors.Add("Há combatente perto da esposa: " + hit.name);
                        if (room.FaceVisible || room.CapsulesVisible != 0 || room.WifeIsHuman) errors.Add("O filtro já estava caído no começo");
                        if ((room.GetComponentInChildren<FinalScenery>() != null) != ArtProof.Enabled) errors.Add("O corredor não abriu com o visual pedido");
                        if (final.PressButton()) errors.Add("O botão disparou antes da esposa");
                        // Diante da esposa: toca a memória 21.
                        Etapa3_4.Teleport(player, room.Wife.position - Vector3.forward * 3.5f);
                        step = Step.Wife;
                        stepStart = now;
                        return;

                    case Step.Wife:
                        if (final.Sequence.Stage == FinalStage.WifeMemory && memory.IsShowing)
                        {
                            if (memory.CurrentNumber != StoryProgress.WifeMemory) { errors.Add("Memória diante da esposa: " + memory.CurrentNumber); }
                            if (final.PressButton()) errors.Add("O botão disparou durante a memória da esposa");
                            if (now - stepStart < 1f) return;
                            memory.Skip();
                            return;
                        }
                        if (final.Sequence.Stage == FinalStage.Approach)
                        {
                            if (!seenMemories.Contains(StoryProgress.WifeMemory)) errors.Add("A memória 21 não apareceu");
                            // Passa pela esposa (sem colisão) e chega ao botão.
                            Etapa3_4.Teleport(player, final.Room.Button.position - Vector3.forward * 1.0f);
                            if (!final.NearButton) errors.Add("O jogador não chegou ao botão");
                            if (!final.PressButton()) errors.Add("O botão não disparou no caminho certo");
                            if (!final.Sequence.FilterDown) errors.Add("O filtro não caiu ao apertar o botão");
                            step = Step.Reveal;
                            stepStart = now;
                            return;
                        }
                        if (now - stepStart > 15f) { errors.Add("Memória 21 não abriu (etapa " + final.Sequence.Stage + ")"); Finish(errors); }
                        return;

                    case Step.Reveal:
                        {
                            var r = final.Room;
                            if (!StoryState.Progress.FirstCycleCompleted) errors.Add("Save não foi marcado ao apertar o botão");
                            if (voice != null && voice.Current != null && voice.Current.text == FinalScene.VoiceText) spoke = true;
                            if (spoke && voice.Current == null) silenced = true;
                            if (ArtProof.Enabled && r.Reveal >= 1f)
                            {
                                if (Time.timeScale != 0f) errors.Add("O jogo não parou na revelação");
                                if (breathAt < 0f) { breathAt = now; breath = Pose(r); }
                                else moved = Mathf.Max(moved, Mathf.Abs(Pose(r) - breath));
                            }
                            if (r.Reveal >= 1f && (!r.WifeIsHuman || !r.FaceVisible || r.CapsulesVisible != 2)) errors.Add("Filtro caído sem rosto, pessoa ou cápsulas");
                            if (final.Sequence.Stage == FinalStage.FinalMemory)
                            {
                                if (!spoke) errors.Add("A Voz não disse \"missão cumprida\"");
                                if (!silenced) errors.Add("A Voz não se calou");
                                if (ArtProof.Enabled && moved < 0.01f) errors.Add("As crianças não respiram com o jogo parado");
                                step = Step.FinalMemory;
                                stepStart = now;
                            }
                            else if (now - stepStart > 30f) { errors.Add("A revelação não terminou"); Finish(errors); }
                            return;
                        }

                    case Step.FinalMemory:
                        if (memory.IsShowing)
                        {
                            if (memory.CurrentNumber != StoryProgress.FinalMemory) errors.Add("Memória depois do botão: " + memory.CurrentNumber);
                            if (now - stepStart > 1f) memory.Skip();
                            return;
                        }
                        if (final.Sequence.Stage == FinalStage.Credits)
                        {
                            sawCredits = true;
                            if (!seenMemories.Contains(StoryProgress.FinalMemory)) errors.Add("A memória 22 não apareceu");
                            step = Step.Credits;
                            stepStart = now;
                            return;
                        }
                        if (now - stepStart > 15f) { errors.Add("Memória 22 não abriu"); Finish(errors); }
                        return;

                    case Step.Credits:
                        if (now - stepStart < 1f) return;
                        // Save marcado em disco antes de sair.
                        var saved = ProgressStore.Load(Persistence.ProgressPath, out var status);
                        if (status != LoadStatus.Loaded || !saved.firstCycleCompleted) errors.Add("Save sem 'primeiro ciclo concluído' no disco (" + status + ")");
                        if (!saved.unlockedMemories.Contains(StoryProgress.WifeMemory) || !saved.unlockedMemories.Contains(StoryProgress.FinalMemory)) errors.Add("Memórias 21 e 22 não salvas");
                        final.EndCredits();
                        step = Step.BackInMenu;
                        stepStart = now;
                        return;

                    case Step.BackInMenu:
                        if (menu == null || now - stepStart < 0.5f) return;
                        if (!menu.CanContinue) errors.Add("Continuar sumiu depois do final");
                        if (Time.timeScale != 1f) errors.Add("Menu com o tempo parado depois do final");
                        menu.ContinueSaved();
                        step = Step.Menu + 100;
                        stepStart = now;
                        return;
                }

                // Depois de Continuar: a tentativa nova começa na cápsula e o marcador segue no progresso.
                if (director == null || now - stepStart < 0.5f) return;
                if (!RunState.IsCapsule) errors.Add("Continuar depois do final não começou na cápsula");
                if (RunState.InFinal) errors.Add("Continuar depois do final voltou ao corredor");
                if (!StoryState.Progress.FirstCycleCompleted) errors.Add("O marcador do primeiro ciclo se perdeu ao continuar");
                if (!sawCredits) errors.Add("Os créditos não apareceram");
                Finish(errors);
            }, null);

            // Soma dos giros dos ossos das crianças: muda enquanto elas respiram.
            float Pose(FinalRoom room)
            {
                float sum = 0f;
                foreach (var animator in room.GetComponentsInChildren<Animator>())
                    if (animator.transform.parent.name.StartsWith("Menin"))
                        foreach (var bone in animator.GetComponentsInChildren<Transform>())
                            sum += Quaternion.Angle(Quaternion.identity, bone.localRotation) + bone.localPosition.sqrMagnitude * 100f;
                return sum;
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_3] Visual " + (ArtProof.Enabled ? "novo" : "antigo") + ", respiração " + moved.ToString("0.00"));
                Debug.Log("[Etapa4_3] Memórias vistas: " + string.Join(",", seenMemories));
                Debug.Log("[Etapa4_3] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_3] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>
        /// Sem -quit. O atalho de teste (<c>-lr-teste</c>) começa no setor 2, no setor 3 e no corredor do final; confere a vida de
        /// sobra, a memória de entrada, a pasta própria (nada na pasta real) e o save separado. Pasta temporária.
        /// </summary>
        public static void AtalhoSmokeTest()
        {
            const float Timeout = 120f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-atalho-" + System.Guid.NewGuid().ToString("N"));
            var modes = new[] { TestStartMode.Sector2, TestStartMode.Sector3, TestStartMode.Final };
            int index = 0;
            float start = -1f, since = 0f;
            bool inGame = false, done = false;
            var seen = new List<int>();

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_3a", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado (modo " + index + ")"); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3 || now - since < 0.5f) return;
                    var arg = new[] { "jogo.exe", TestStart.Argument, new[] { "setor2", "setor3", "final" }[index] };
                    if (!TestStart.Parse(arg, out var parsed) || parsed != modes[index]) errors.Add("O argumento não foi lido: " + arg[2]);
                    TestStart.Activate(modes[index], folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || now - since < 1f) return;
                if (memory != null && memory.IsShowing && memory.CurrentNumber != 0 && !seen.Contains(memory.CurrentNumber)) seen.Add(memory.CurrentNumber);
                var mode = modes[index];
                if (Persistence.Folder != folder) errors.Add("O atalho não usou a pasta própria: " + Persistence.Folder);
                if (!File.Exists(Path.Combine(folder, ProgressStore.FileName))) errors.Add("O atalho não criou o save na pasta própria");
                if (player.Combatant.Health.Max != TestStart.Health) errors.Add("Vida do atalho: " + player.Combatant.Health.Max);
                int sector = mode == TestStartMode.Sector2 ? 2 : 3;
                if (RunState.Sector != sector) errors.Add(mode + ": setor " + RunState.Sector);
                if (mode == TestStartMode.Final)
                {
                    if (!director.IsFinal || Object.FindAnyObjectByType<FinalScene>() == null || !Object.FindAnyObjectByType<FinalScene>().Active) errors.Add("O atalho do final não abriu o corredor");
                }
                else
                {
                    if (!RunState.HasRun || RunState.Index != 0 || director.IsFinal) errors.Add(mode + ": não começou na entrada do setor");
                    int entry = mode == TestStartMode.Sector2 ? 8 : 15;
                    if (!seen.Contains(entry)) { if (now - since < 4f) return; errors.Add("A memória de entrada " + entry + " não abriu"); }
                }
                index++;
                if (index >= modes.Length) { Finish(errors); return; }
                director.QuitToMenu("Menu");
                inGame = false;
                since = now;
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_3a] Memórias vistas: " + string.Join(",", seen));
                Debug.Log("[Etapa4_3a] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_3a] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        internal static string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-3";

        /// <summary>Capturas do final (pelo atalho de teste, pasta temporária): corredor, memória 21, esposa, filtro caído, memória 22 e créditos.</summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura-" + System.Guid.NewGuid().ToString("N"));
            var files = new[] { "01_corredor_inicio.png", "02_memoria_21_sem_hud.png", "03_esposa_de_frente.png", "04_filtro_caido.png", "05_memoria_22.png", "06_creditos.png" };
            float start = -1f, shotAt = -1f, since = 0f;
            int shot = 0;
            bool done = false, started = false, pressed = false;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Capturas4_3", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 150f) { errors.Add("Tempo esgotado na captura " + shot); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var final = Object.FindAnyObjectByType<FinalScene>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!started)
                {
                    if (menu == null || frame < 3) return;
                    started = true;
                    TestStart.Activate(TestStartMode.Final, folder);
                    menu.StartTestIfPending();
                    since = now;
                    return;
                }
                if (final == null || !final.Active || player == null || now - since < 1.5f) return;
                player.Combatant.ExternalInvulnerable = true;
                var stage = final.Sequence.Stage;
                switch (shot)
                {
                    case 0: // corredor, de longe
                        if (shotAt < 0f) shotAt = now;
                        if (now - shotAt > 0.8f) { Capture(files[shot]); shot++; shotAt = -1f; Etapa3_4.Teleport(player, final.Room.Wife.position - Vector3.forward * 3.5f); }
                        return;
                    case 1: // memória 21 (sem barra de vida nem dicas por cima)
                        if (memory.IsShowing && memory.CurrentNumber == StoryProgress.WifeMemory)
                        {
                            if (shotAt < 0f) shotAt = now;
                            if (now - shotAt > 4.5f) { Capture(files[shot]); shot++; shotAt = -1f; }
                        }
                        else if (memory.IsShowing) memory.Skip();
                        return;
                    case 2: // esposa de frente, filtro de pé
                        if (stage == FinalStage.WifeMemory) { if (memory.IsShowing && now - shotAt > 0f) memory.Skip(); return; }
                        if (memory.IsShowing) return;
                        if (shotAt < 0f) shotAt = now;
                        if (now - shotAt > 1.2f) { Capture(files[shot]); shot++; shotAt = -1f; }
                        return;
                    case 3: // filtro caído
                        if (!pressed)
                        {
                            Etapa3_4.Teleport(player, final.Room.Button.position - Vector3.forward * 1.0f);
                            pressed = final.PressButton();
                            shotAt = -1f;
                            return;
                        }
                        if (stage == FinalStage.Reveal)
                        {
                            if (shotAt < 0f) shotAt = now;
                            if (now - shotAt > 3.6f) { Capture(files[shot]); shot++; shotAt = -1f; }
                        }
                        return;
                    case 4: // memória 22
                        if (memory.IsShowing && memory.CurrentNumber == StoryProgress.FinalMemory)
                        {
                            if (shotAt < 0f) shotAt = now;
                            if (now - shotAt > 4.5f) { Capture(files[shot]); shot++; shotAt = -1f; memory.Skip(); }
                        }
                        return;
                    case 5: // créditos
                        if (memory.IsShowing) return;
                        if (stage == FinalStage.Credits)
                        {
                            if (shotAt < 0f) shotAt = now;
                            if (now - shotAt > 4f) { Capture(files[shot]); shot++; shotAt = now; }
                        }
                        return;
                    default:
                        if (now - shotAt > 1.5f) Finish(errors); // a captura é gravada no fim do quadro
                        return;
                }
            }, null);

            void Capture(string name)
            {
                var window = EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.position = new Rect(0, 0, 1920, 1110);
                window.Repaint();
                ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, name));
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_3c] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_3c] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
