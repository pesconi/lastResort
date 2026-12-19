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
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader) { name = "Esposa" };
            mat.SetColor("_BaseColor", new Color(0.78f, 0.55f, 0.46f));
            mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, HumanMaterialPath);
            return mat;
        }

        /// <summary>O corredor: duas paredes, a esposa (sombra), o botão, as cápsulas dos filhos e luzes. Salvo como prefab.</summary>
        static RoomLayout BuildCorridor()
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
                wall.transform.localPosition = new Vector3(side, 1.4f, 0f);
                wall.transform.localScale = new Vector3(0.5f, 2.8f, 17f);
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
            faceGo.transform.localPosition = new Vector3(0f, 1.8f, 0.05f);
            faceGo.transform.localScale = Vector3.one * 0.62f;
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
                Etapa3.Deco(PrimitiveType.Capsule, "Corpo", capsule, new Vector3(0f, girl ? 0.8f : 0.72f, 0f), girl ? new Vector3(0.34f, 0.5f, 0.3f) : new Vector3(0.3f, 0.45f, 0.26f), human);
                Etapa3.Deco(PrimitiveType.Sphere, "Cabeca", capsule, new Vector3(0f, girl ? 1.45f : 1.3f, 0f), Vector3.one * (girl ? 0.3f : 0.28f), human);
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
                ("capsules", capsules.ToArray()), ("lights", lights.ToArray()));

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
                            if (r.Reveal >= 1f && (!r.WifeIsHuman || !r.FaceVisible || r.CapsulesVisible != 2)) errors.Add("Filtro caído sem rosto, pessoa ou cápsulas");
                            if (final.Sequence.Stage == FinalStage.FinalMemory)
                            {
                                if (!spoke) errors.Add("A Voz não disse \"missão cumprida\"");
                                if (!silenced) errors.Add("A Voz não se calou");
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

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_3] Memórias vistas: " + string.Join(",", seenMemories));
                Debug.Log("[Etapa4_3] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_3] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
