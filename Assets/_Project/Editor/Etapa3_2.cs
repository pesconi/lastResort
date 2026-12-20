using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.2: as 20 melhorias (assets em Dados/Melhorias), o terceiro inimigo do setor 1 (Aríete) e a fumaça que
    /// prova os dois. A cena Setor1 continua sendo montada por <see cref="Etapa3.CreateScene"/>, que chama daqui.
    /// </summary>
    public static class Etapa3_2
    {
        const string DataDir = "Assets/_Project/Dados";
        const string UpgradeDir = DataDir + "/Melhorias";

        // ================================================================== Melhorias

        /// <summary>Cria o asset de cada melhoria que ainda não existe e o catálogo com todas (assets existentes ficam).</summary>
        public static UpgradeCatalog EnsureUpgrades()
        {
            EnsureFolder(UpgradeDir);
            var list = new List<UpgradeData>();
            foreach (var entry in UpgradeCatalogDefaults.Entries)
            {
                string path = UpgradeDir + "/" + entry.file + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<UpgradeData>();
                    UpgradeCatalogDefaults.Fill(asset, entry);
                    AssetDatabase.CreateAsset(asset, path);
                }
                // 4.3c: níveis e pactos entram nos assets que já existiam, sem tocar nos valores do nível 1.
                bool changed = asset.isPact != entry.pact;
                asset.isPact = entry.pact;
                if (asset.extraLevels == null || asset.extraLevels.Length == 0)
                {
                    var steps = UpgradeCatalogDefaults.StepsFor(entry);
                    if (steps.Length > 0) { asset.extraLevels = steps; changed = true; }
                }
                if (changed) EditorUtility.SetDirty(asset);
                list.Add(asset);
            }

            string catalogPath = DataDir + "/CatalogoMelhorias.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
                catalog.upgrades = list.ToArray();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
            bool catalogChanged = false;
            if (!catalog.upgrades.SequenceEqual(list)) { catalog.upgrades = list.ToArray(); catalogChanged = true; }
            string rulesPath = DataDir + "/AjustesMelhorias.asset";
            var rules = AssetDatabase.LoadAssetAtPath<UpgradeRules>(rulesPath);
            if (rules == null)
            {
                rules = ScriptableObject.CreateInstance<UpgradeRules>();
                AssetDatabase.CreateAsset(rules, rulesPath);
            }
            if (catalog.rules != rules) { catalog.rules = rules; catalogChanged = true; }
            if (catalogChanged) EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        // ================================================================== Aríete

        static void RamDefaults(EnemyTuning t)
        {
            t.maxHealth = 160;
            t.staggerTime = 0.25f;
            t.knockbackTaken = 0.35f;
            t.armoredWhileAttacking = true;
            t.moveSpeed = 2.6f;
            t.acceleration = 18f;
            t.turnSpeed = 300f;
            t.attackRange = 6.5f;
            t.attackCooldown = 1.2f;
            t.trackFraction = 0.75f;
            t.firstAttackDelay = 1.2f;
            t.melee = new MeleeAttackData
            {
                timing = new AttackTiming(0.95f, 0.45f, 1.2f),
                damage = 56, // 3.7f: nunca mata quem está com a vida cheia (100)
                reach = 0.9f,
                radius = 0.75f,
                arcDegrees = 120f,
                knockback = 20f,
                lungeDistance = 6f,
            };
        }

        /// <summary>
        /// Molde inativo do Aríete feito a partir do molde do perseguidor (mesmo esqueleto: colisor, agente, combate,
        /// tingimento), com corpo, aviso e jeito de andar próprios.
        /// </summary>
        public static RamEnemy BuildRamTemplate(EnemyBrain chaserTemplate)
        {
            var tuning = LoadOrCreateTuning("AjustesAriete", RamDefaults);
            var source = chaserTemplate.transform;
            var silhouette = source.Find("Corpo").GetComponent<Renderer>().sharedMaterial;
            var eyeMat = source.Find("Olho").GetComponent<Renderer>().sharedMaterial;
            var warningMat = source.Find("Aviso").GetComponent<Renderer>().sharedMaterial;
            var chaserSo = new SerializedObject(chaserTemplate);
            int sight = chaserSo.FindProperty("sightBlockers").intValue;
            int targets = chaserSo.FindProperty("targetMask").intValue;

            var root = Object.Instantiate(chaserTemplate.gameObject, source.parent);
            root.name = "Molde Ariete";
            root.SetActive(false);
            Object.DestroyImmediate(root.GetComponent<SilhouetteEye>());
            Object.DestroyImmediate(root.GetComponent<ChaserEnemy>());
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var t = root.transform;

            const float Radius = 0.58f;
            var hurtbox = root.GetComponent<CapsuleCollider>();
            hurtbox.radius = Radius;
            var agent = root.GetComponent<NavMeshAgent>();
            agent.radius = Radius;
            agent.speed = tuning.moveSpeed;
            agent.acceleration = tuning.acceleration;

            // Corpo de bruto: tronco largo e baixo, corcunda, cabeça afundada entre os ombros, braços grossos pendurados
            // à frente e uma placa de impacto no peito. Tudo num pivô que balança ao andar (LumberGait).
            var pivot = new GameObject("Visual").transform;
            pivot.SetParent(t, false);
            pivot.gameObject.layer = root.layer;
            var renderers = new List<Renderer>
            {
                Part(PrimitiveType.Sphere, "Tronco", pivot, new Vector3(0f, 1.02f, 0.05f), new Vector3(1.05f, 0.8f, 0.75f), Vector3.zero, silhouette),
                Part(PrimitiveType.Sphere, "Corcunda", pivot, new Vector3(0f, 1.42f, -0.12f), new Vector3(0.78f, 0.5f, 0.6f), Vector3.zero, silhouette),
                Part(PrimitiveType.Sphere, "Cabeca", pivot, new Vector3(0f, 1.3f, 0.36f), new Vector3(0.32f, 0.3f, 0.32f), Vector3.zero, silhouette),
                Part(PrimitiveType.Cube, "Placa", pivot, new Vector3(0f, 0.98f, 0.43f), new Vector3(0.72f, 0.42f, 0.14f), new Vector3(-8f, 0f, 0f), silhouette),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                string s = side < 0 ? " E" : " D";
                renderers.Add(Part(PrimitiveType.Capsule, "Perna" + s, pivot, new Vector3(0.26f * side, 0.36f, 0f),
                    new Vector3(0.3f, 0.36f, 0.3f), new Vector3(0f, 0f, 6f * side), silhouette));
                renderers.Add(Part(PrimitiveType.Capsule, "Braco" + s, pivot, new Vector3(0.6f * side, 0.82f, 0.22f),
                    new Vector3(0.28f, 0.46f, 0.28f), new Vector3(-22f, 0f, 10f * side), silhouette));
            }

            var eye = Part(PrimitiveType.Sphere, "Olho", pivot, new Vector3(0.05f, 1.33f, 0.51f), Vector3.one * 0.08f, Vector3.zero, eyeMat);
            eye.shadowCastingMode = ShadowCastingMode.Off;
            Set(root.AddComponent<SilhouetteEye>(), ("owner", root.GetComponent<Combatant>()), ("eye", eye));

            // Aviso: a faixa no chão por onde a investida vai passar (fica fora do pivô, colada no chão).
            var melee = tuning.melee;
            float length = melee.lungeDistance + melee.reach + melee.radius;
            var warning = Part(PrimitiveType.Cube, "Aviso", t, new Vector3(0f, 0.03f, length * 0.5f),
                new Vector3(melee.radius * 2f, 0.01f, length), Vector3.zero, warningMat);
            warning.shadowCastingMode = ShadowCastingMode.Off;
            warning.gameObject.SetActive(false);

            Set(root.GetComponent<BodyTint>(), ("renderers", renderers.ToArray()));
            var brain = root.AddComponent<RamEnemy>();
            Set(brain, ("tuning", tuning), ("warningVisual", warning.gameObject), ("sightBlockers", sight), ("targetMask", targets));
            Set(root.AddComponent<LumberGait>(), ("pivot", pivot));
            return brain;
        }

        internal static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
            Vector3 euler, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = parent.gameObject.layer;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        internal static EnemyTuning LoadOrCreateTuning(string name, System.Action<EnemyTuning> init)
        {
            string path = DataDir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<EnemyTuning>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<EnemyTuning>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ================================================================== Fumaça

        /// <summary>
        /// Começa uma tentativa cuja primeira sala tem o Aríete, deixa ele investir contra o jogador parado, derruba
        /// ele, escolhe a primeira melhoria oferecida e confere os números do jogador nesta sala e na seguinte.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 90f, RamTimeout = 25f;
            float start = -1f, roomStart = 0f, killedAt = -1f;
            int step = 0; // 0 cápsula, 1 sala do aríete, 2 sala seguinte
            bool sawWarning = false, rammed = false, chose = false, done = false;
            int healthBefore = -1, expectedMax = -1, expectedDamage = -1;
            float expectedSpeed = 0f, expectedCooldown = 0f;
            RoomDirector seen = null, left = null; // left: a sala de onde o jogador saiu (a cena ainda vai recarregar)

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa3_2", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado no passo " + step);
                    Finish(errors);
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var screen = Object.FindAnyObjectByType<UpgradeScreen>();
                if (director == null || player == null || director == left) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) memory.Skip();

                bool fresh = director != seen;
                if (fresh)
                {
                    seen = director;
                    roomStart = now;
                }
                float inRoom = now - roomStart;

                if (step == 0)
                {
                    if (screen == null) { errors.Add("Sem tela de melhorias na cena"); Finish(errors); return; }
                    if (inRoom < 0.5f) return;
                    int seed = FindSeedWithRamFirst(RunState.Plan);
                    if (seed < 0) { errors.Add("Nenhuma semente com o Aríete na primeira sala"); Finish(errors); return; }
                    RunState.NewRun(RunState.Plan, seed);
                    left = director;
                    Teleport(player, director.Exit.PassPoint);
                    step = 1;
                    return;
                }

                if (step == 1)
                {
                    if (fresh)
                    {
                        if (RunState.Index != 1) errors.Add("Esperava a primeira sala, está na " + RunState.Index);
                        return;
                    }
                    if (inRoom < 0.5f) return;
                    RamEnemy ram = null;
                    foreach (var r in Object.FindObjectsByType<RamEnemy>()) if (r.gameObject.activeInHierarchy) ram = r;
                    if (ram == null && killedAt < 0f) { errors.Add("Sala " + RunState.CurrentRoom + " sem Aríete"); Finish(errors); return; }

                    if (healthBefore < 0)
                    {
                        // Só o Aríete fica: os outros caem na hora.
                        Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining(); // 3.7b
                        foreach (var enemy in Object.FindObjectsByType<EnemyBrain>())
                            if (enemy.gameObject.activeInHierarchy && enemy != ram && !enemy.Combatant.IsDead)
                                enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                        healthBefore = player.Combatant.Health.Current;
                        return;
                    }

                    if (!rammed)
                    {
                        var warning = ram.transform.Find("Aviso");
                        if (warning != null && warning.gameObject.activeSelf) sawWarning = true;
                        if (player.Combatant.Health.Current < healthBefore)
                        {
                            rammed = true;
                            if (!sawWarning) errors.Add("O Aríete acertou sem mostrar o aviso");
                            Debug.Log("[Etapa3_2] Aríete acertou: vida " + healthBefore + " -> " + player.Combatant.Health.Current);
                            ram.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                            if (!ram.Combatant.IsDead) errors.Add("O Aríete não morreu");
                            killedAt = now;
                        }
                        else if (inRoom > RamTimeout)
                        {
                            errors.Add("O Aríete não acertou o jogador em " + RamTimeout + " s");
                            Finish(errors);
                        }
                        return;
                    }

                    if (!chose && now - killedAt > 0.3f)
                    {
                        if (director.Status != RoomDirector.Outcome.Cleared) errors.Add("Sala não ficou limpa: " + director.Status);
                        if (!screen.IsShowing || screen.Offers.Count != 3)
                        {
                            errors.Add("A tela de melhorias não abriu com 3 opções");
                            Finish(errors);
                            return;
                        }
                        if (Time.timeScale != 0f) errors.Add("O jogo não pausou na escolha");

                        var pick = screen.Offers[0];
                        var expected = UpgradeMath.Apply(player.Tuning, new[] { pick });
                        expectedMax = expected.maxHealth;
                        expectedDamage = expected.attack.damage;
                        expectedSpeed = expected.moveSpeed;
                        expectedCooldown = expected.dodgeCooldown;
                        Object.DestroyImmediate(expected);

                        screen.Choose(0);
                        chose = true;
                        Debug.Log("[Etapa3_2] Escolhida: " + pick.displayName);
                        if (screen.IsShowing) errors.Add("A tela não fechou depois da escolha");
                        if (Time.timeScale != 1f) errors.Add("O jogo não voltou depois da escolha");
                        if (RunState.Upgrades.Count != 1) errors.Add("A melhoria não ficou na tentativa");
                        CheckNumbers(player, errors, "nesta sala");
                        return;
                    }

                    if (chose && now - killedAt > 0.8f)
                    {
                        left = director;
                        Teleport(player, director.Exit.PassPoint);
                        step = 2;
                    }
                    return;
                }

                if (step == 2 && !fresh && inRoom > 0.5f)
                {
                    if (RunState.Index != 2) errors.Add("Não passou para a sala seguinte");
                    if (RunState.Upgrades.Count != 1) errors.Add("A melhoria não foi para a sala seguinte");
                    CheckNumbers(player, errors, "na sala seguinte");
                    Finish(errors);
                }
            }, null);

            void CheckNumbers(PlayerController player, List<string> errors, string where)
            {
                var t = player.Tuning;
                if (t.maxHealth != expectedMax || t.attack.damage != expectedDamage
                    || !Mathf.Approximately(t.moveSpeed, expectedSpeed) || !Mathf.Approximately(t.dodgeCooldown, expectedCooldown))
                    errors.Add("Números do jogador " + where + " sem a melhoria: vida " + t.maxHealth + "/" + expectedMax
                               + ", dano " + t.attack.damage + "/" + expectedDamage);
                if (player.Combatant.Health.Max != expectedMax)
                    errors.Add("Vida máxima do combate " + where + ": " + player.Combatant.Health.Max + " em vez de " + expectedMax);
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_2] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_2] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>Sala com Aríete logo depois da cápsula (Esteira = 4, Pilha de carga = 5).</summary>
        static int FindSeedWithRamFirst(SectorPlan plan)
        {
            for (int seed = 1; seed < 10000; seed++)
            {
                var seq = SectorGenerator.Generate(seed, plan);
                if (seq.Length > 2 && (seq[1] == 4 || seq[1] == 5)) return seed;
            }
            return -1;
        }

        static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = point + Vector3.up * 0.05f;
            body.enabled = true;
        }

        // ================================================================== Utilidades

        static void Set(Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var prop = so.FindProperty(name);
                if (prop == null)
                {
                    Debug.LogError("[Etapa3_2] Campo não encontrado: " + target.GetType().Name + "." + name);
                    continue;
                }
                switch (value)
                {
                    case Object[] array:
                        prop.arraySize = array.Length;
                        for (int i = 0; i < array.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                        break;
                    case Object obj: prop.objectReferenceValue = obj; break;
                    case int number: prop.intValue = number; break;
                    case string text: prop.stringValue = text; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
