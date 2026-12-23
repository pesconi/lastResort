using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// O corredor do final no visual novo (D-ARTE-9 e D-ARTE-10): importa a esposa, as crianças, a cápsula, o botão e
    /// as muretas, e monta a camada <see cref="FinalScenery"/> que <see cref="Etapa4_3"/> põe dentro do corredor.
    /// As posições são as da imagem aprovada (docs/arte/conceito/14-corredor-prancha.jpg).
    /// </summary>
    public static class CenaFinal
    {
        internal const string Folder = "Assets/_Project/Arte/Final";
        internal const string Scenery = "Assets/_Project/Arte/Cenario";
        internal const string Source = "C:/Projects/lastResort-builds/arte";
        const float Half = 9.3f;

        static readonly string[] Pieces = { "Botao", "Capsula", "MuretaAlta_A", "MuretaAlta_B", "MuretaBaixa" };
        static readonly string[] Kids = { "Menino", "Menina" };

        static readonly Color Violet = new Color(0.76f, 0.68f, 1f), Amber = new Color(1f, 0.62f, 0.28f), Red = new Color(1f, 0.05f, 0.02f);

        /// <summary>Com -quit: importa, monta e refaz só o Corredor.prefab (as cenas e as outras salas não mudam).</summary>
        public static void Montar()
        {
            Etapa4_3.BuildCorridor();
            AssetDatabase.SaveAssets();
            Debug.Log("[CenaFinal] Montado.");
        }

        // ================================================================== Importação

        static void Import()
        {
            Directory.CreateDirectory(Folder);
            foreach (string piece in Pieces.Concat(Kids)) Bring("final/fbx/" + piece + ".fbx");
            foreach (string texture in new[] { "Botao_Cor", "Botao_Disco_Cor", "Capsula_Cor", "Capsula_Emissao", "Capsula_Vidro", "Menina_Cor", "Menino_Cor", "Muretas_Cor", "Sangue" })
                Bring("final/tex/" + texture + ".png");
            Bring("esposa/modelo/Esposa.fbx");
            Bring("esposa/modelo/Esposa_Cor.png");
            FinalNovo.BringAll();
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Folder, "*.png")) ImportTexture(path.Replace('\\', '/'));
        }

        internal static void Bring(string relative)
        {
            string from = Source + "/" + relative, to = Folder + "/" + Path.GetFileName(relative);
            if (!File.Exists(from)) return; // os originais ficam fora do repositório; a cópia importada basta
            var a = new FileInfo(from);
            var b = new FileInfo(to);
            if (!b.Exists || a.Length != b.Length || a.LastWriteTimeUtc != b.LastWriteTimeUtc) File.Copy(from, to, true);
        }

        internal static void ImportTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool alpha = path.EndsWith("Vidro.png") || path.EndsWith("Sangue.png");
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = alpha;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        static void ImportPiece(string name, Dictionary<string, Material> materials)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "/" + name + ".fbx");
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.addCollider = false;
            importer.importAnimation = importer.importCameras = importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var used = AssetDatabase.LoadAllAssetsAtPath(importer.assetPath).OfType<Material>().Select(m => m.name)
                .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)).Distinct().ToArray();
            foreach (string material in used)
            {
                if (!materials.TryGetValue(material, out var own)) { Debug.LogError("[CenaFinal] Material sem par em " + name + ": " + material); continue; }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material), own);
            }
            importer.SaveAndReimport();
        }

        internal static AnimatorController ImportKid(string name)
        {
            string path = Folder + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = "dormindo";
                clip.loopTime = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return Controller(name, path, "dormindo");
        }

        /// <summary>Um estado por clipe, cada um levando ao seguinte.</summary>
        static AnimatorController Controller(string name, string model, params string[] clips)
        {
            string path = Folder + "/" + name + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var old in machine.states.ToArray()) machine.RemoveState(old.state);
            Chain(controller, model, clips);
            return controller;
        }

        static void Chain(AnimatorController controller, string model, params string[] clips)
        {
            var machine = controller.layers[0].stateMachine;
            var all = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().ToArray();
            AnimatorState before = null;
            foreach (string clip in clips)
            {
                var state = machine.AddState(clip);
                state.motion = all.First(c => c.name == clip);
                if (before == null) { if (machine.states.Length == 1) machine.defaultState = state; }
                else
                {
                    var next = before.AddTransition(state);
                    next.hasExitTime = true;
                    next.exitTime = 1f;
                    next.duration = 0f; // o fim da chegada é igual ao começo de pedindo
                }
                before = state;
            }
            EditorUtility.SetDirty(controller);
        }

        // ================================================================== Materiais

        internal static Texture2D Tex(string path) => path == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        internal static Material Lit(string name, string texture, float smoothness = 0.12f)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smoothness);
            material.SetTexture("_BaseMap", Tex(texture));
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material Glow(string name, string texture, Color glow, string map = null, float smoothness = 0.12f)
        {
            var material = Lit(name, texture, smoothness);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.SetTexture("_EmissionMap", Tex(map));
            material.SetColor("_EmissionColor", glow);
            return material;
        }

        internal static Material Clear(string name, string texture, float smoothness, int queue)
        {
            var material = Lit(name, texture, smoothness);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            // Sem brilho onde a imagem é transparente: senão a folha aparece como um quadrado claro no chão e a luz estoura no vidro.
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = queue;
            return material;
        }

        // ================================================================== Montagem

        /// <summary>Monta a camada nova dentro do corredor. Nasce desligada; o <see cref="FinalRoom"/> a liga.</summary>
        internal static FinalScenery Build(Transform corridor)
        {
            Import();
            var floor = Lit("Final_Piso", Scenery + "/S1_Piso_Cor.png", 0.3f);
            var wall = Lit("Final_Parede", Scenery + "/S1_Atlas_Cor.png");
            var lamp = Glow("Final_Lampada", null, Violet);
            var alarm = Glow("Final_LampadaAlarme", null, Violet);
            var strip = Glow("MuretaAlta_Faixa", null, Color.white);
            var railing = Lit("Muretas", Folder + "/Muretas_Cor.png");
            var disc = Glow("Botao_Disco", Folder + "/Botao_Disco_Cor.png", Red);
            var body = Lit("Botao_Corpo", Folder + "/Botao_Cor.png", 0.35f);
            var pod = Glow("Capsula_Corpo", Folder + "/Capsula_Cor.png", Color.white, Folder + "/Capsula_Emissao.png", 0.35f);
            var podLight = Glow("Capsula_Luz", null, new Color(1f, 0.62f, 0.2f) * 4f);
            var glass = Clear("Capsula_Vidro", Folder + "/Capsula_Vidro.png", 0.7f, 3000);
            var blood = Clear("Sangue", Folder + "/Sangue.png", 0.72f, 2950);
            var materials = new Dictionary<string, Material>
            {
                ["Botao"] = body, ["Botao_Disco"] = disc, ["Capsula"] = pod, ["Capsula_Luz"] = podLight, ["Capsula_Vidro"] = glass,
                ["Muretas"] = railing, ["Faixa"] = strip,
            };
            foreach (string piece in Pieces) ImportPiece(piece, materials);

            var root = new GameObject("Cenario do final");
            root.SetActive(false);
            var t = root.transform;
            t.SetParent(corridor, false);
            var lights = new List<FinalScenery.LightTint>();

            Flat(t, "Piso", Vector3.zero, new Vector2(Half * 2f, Half * 2f), 0f, floor, 6f);
            for (int i = 0; i < 7; i++)
            {
                float along = -9f + i * 3f;
                foreach (bool north in new[] { true, false })
                {
                    var piece = Put(Scenery + "/S1_Parede.fbx", t, north ? new Vector3(along, 0f, 9.5f) : new Vector3(9.5f, 0f, -along), north ? 0f : 90f);
                    foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterials = renderer.sharedMaterials
                            .Select(m => m != null && m.name.StartsWith("S1_Luz") ? (i == 1 || i == 4 ? alarm : lamp) : wall).ToArray();
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float z = 6.375f - 4.25f * i, edge = -7f + 4.25f * i;
                Put(Folder + (i % 2 == 0 ? "/MuretaAlta_A.fbx" : "/MuretaAlta_B.fbx"), t, new Vector3(3f, 0f, z), 90f);
                Put(Folder + "/MuretaBaixa.fbx", t, new Vector3(-3f, 0f, z), 90f);
                Put(Folder + "/MuretaBaixa.fbx", t, new Vector3(-Half, 0f, edge), 90f);
                Put(Folder + "/MuretaBaixa.fbx", t, new Vector3(edge, 0f, -Half), 0f);
                lights.Add(Point(t, "Luz da faixa", new Vector3(2.45f, 0.3f, z), 2.6f, new Color(0.55f, 0.75f, 1f), Amber, 1.6f, 1.6f));
            }

            var wide = new[] { new Vector4(-1f, 5f, 7f, 110f), new Vector4(1f, 0f, 7f, 95f), new Vector4(-6f, 2f, 7f, 60f), new Vector4(6f, 4f, 7f, 60f), new Vector4(-2f, -6f, 7f, 80f) };
            foreach (var w in wide)
                lights.Add(Point(t, "Luz ampla", new Vector3(w.x, w.z, w.y), 14f, new Color(0.9f, 0.85f, 0.97f), new Color(1f, 0.9f, 0.72f), w.w * WideBefore, w.w * WidePower));
            foreach (float at in new[] { -6f, 0f, 6f })
            {
                lights.Add(Point(t, "Luz de parede", new Vector3(at, 3f, 8.5f), 6f, Violet, Amber, 8f, 8f));
                lights.Add(Point(t, "Luz de parede", new Vector3(8.5f, 3f, at), 6f, Violet, Amber, 8f, 8f));
            }
            lights.Add(Point(t, "Luz de alarme", new Vector3(-6f, 2.2f, 8.6f), 5f, Red, Red, 0f, 8f));
            lights.Add(Point(t, "Luz de alarme", new Vector3(8.6f, 2.2f, 3f), 5f, Red, Red, 0f, 8f));

            // Botão: o único aceso com o filtro, apagado depois.
            var button = Holder(t, "Botao", new Vector3(0f, 0f, 7f), 45f);
            Put(Folder + "/Botao.fbx", button, Vector3.zero, 0f);
            Body(button.gameObject, 0.34f, 1f);
            lights.Add(Point(t, "Luz do botao", new Vector3(-0.2f, 1.2f, 6.8f), 3f, Red, Red, 2.2f, 0f));

            var capsules = new List<Object>();
            foreach (string kid in Kids)
            {
                bool boy = kid == "Menino";
                var capsule = Holder(t, "Capsula (" + kid + ")", boy ? new Vector3(-1.7f, 0f, 2.9f) : new Vector3(1.7f, 0f, 4.2f), 45f);
                Body(capsule.gameObject, 0.6f, 2.3f);
                foreach (var renderer in Put(Folder + "/Capsula.fbx", capsule, Vector3.zero, 0f).GetComponentsInChildren<Renderer>())
                    if (renderer.sharedMaterials.Contains(glass)) renderer.shadowCastingMode = ShadowCastingMode.Off;
                Kid(kid, capsule);
                lights.Add(Point(capsule, "Luz de dentro", new Vector3(0f, 1.92f, -0.23f), 1.4f, new Color(1f, 1f, 0.5f), new Color(1f, 0.92f, 0.5f), 0f, 1.6f));
                lights.Add(Point(capsule, "Luz da frente", new Vector3(0f, 0.7f, -1.3f), 3f, new Color(1f, 0.66f, 0.3f), new Color(1f, 0.66f, 0.3f), 0f, 1.6f));
                capsules.Add(capsule.gameObject);
            }

            // Sangue só no caminho do herói: longe da esposa e das cápsulas.
            var trail = Holder(t, "Sangue", Vector3.zero, 0f);
            Flat(trail, "Mancha A", new Vector3(-0.5f, 0.008f, -6.3f), new Vector2(1.3f, 1.3f), 20f, blood, 1f);
            Flat(trail, "Mancha B", new Vector3(0.4f, 0.008f, -4.2f), new Vector2(0.9f, 0.9f), 140f, blood, 1f);
            var drips = Flat(trail, "Pingos", new Vector3(0f, 0.008f, 6f), new Vector2(0.75f, 0.75f), 250f, blood, 1f);

            var wife = Wife(t, out var animator, out var look);
            var scenery = root.AddComponent<FinalScenery>();
            Etapa3.Set(scenery, ("wife", wife), ("wifeAnimator", animator), ("wifeLook", look), ("button", button),
                ("capsules", capsules.ToArray()), ("blood", trail.gameObject), ("drips", drips));
            var so = new SerializedObject(scenery);
            Write(so.FindProperty("tints"), new[]
            {
                Tint(floor, Color.black, Color.black, Color.white, new Color(1.2f, 0.88f, 0.7f)),
                Tint(wall, Color.black, Color.black, Color.white, new Color(1f, 0.85f, 0.72f)),
                Tint(lamp, Violet * 2.6f, Amber * 3.5f, Violet, Amber),
                Tint(alarm, Violet * 2.6f, Red * 5f, Violet, Red),
                Tint(strip, new Color(0.55f, 0.75f, 1f) * 4f, Amber * 4f, Color.white, Amber),
                Tint(disc, Red * 3f, Color.black, Red, Color.white),
            });
            var list = so.FindProperty("lights");
            list.arraySize = lights.Count;
            for (int i = 0; i < lights.Count; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("light").objectReferenceValue = lights[i].light;
                item.FindPropertyRelative("before").colorValue = lights[i].before;
                item.FindPropertyRelative("after").colorValue = lights[i].after;
                item.FindPropertyRelative("powerBefore").floatValue = lights[i].powerBefore;
                item.FindPropertyRelative("powerAfter").floatValue = lights[i].powerAfter;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            FinalNovo.Build(t, floor);
            return scenery;
        }

        const float WideBefore = 0.72f, WidePower = 0.45f;

        static void Write(SerializedProperty list, FinalScenery.Tint[] tints)
        {
            list.arraySize = tints.Length;
            for (int i = 0; i < tints.Length; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("material").objectReferenceValue = tints[i].material;
                item.FindPropertyRelative("glowBefore").colorValue = tints[i].glowBefore;
                item.FindPropertyRelative("glowAfter").colorValue = tints[i].glowAfter;
                item.FindPropertyRelative("colorBefore").colorValue = tints[i].colorBefore;
                item.FindPropertyRelative("colorAfter").colorValue = tints[i].colorAfter;
            }
        }

        static FinalScenery.Tint Tint(Material material, Color glowBefore, Color glowAfter, Color before, Color after) =>
            new FinalScenery.Tint { material = material, glowBefore = glowBefore, glowAfter = glowAfter, colorBefore = before, colorAfter = after };

        static Transform Wife(Transform parent, out Animator animator, out PersonLook look)
        {
            string model = Folder + "/Esposa.fbx";
            ArteA1.ImportCharacter(model, Folder + "/Esposa.mask");
            var controller = Controller("Esposa", model, "chegada", "pedindo");
            // O corpo vem do arquivo da queda (mesma malha e mesmos ossos); os dois clipes de pé continuam vindo do primeiro.
            model = Folder + "/Esposa_Queda.fbx";
            ArteA1.ImportCharacter(model, Folder + "/Esposa_Queda.mask");
            Chain(controller, model, "queda", "joelhos");
            var material = ArteA1.PersonMaterial(Folder + "/Esposa.mat", Folder + "/Esposa_Cor.png", true);
            material.SetVector("_OlhoE", new Vector4(-0.035f, 1.552f, 0.115f, 0f));
            material.SetVector("_OlhoD", new Vector4(0.035f, 1.552f, 0.115f, 0f));

            var holder = Holder(parent, "Esposa", new Vector3(0.5f, 0f, 1.2f), 180f);
            Body(holder.gameObject, 0.28f, 1.7f);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model), holder);
            animator = Unscaled(body, controller);
            var skins = body.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var skin in skins)
            {
                skin.sharedMaterials = skin.sharedMaterials.Select(_ => material).ToArray();
                skin.updateWhenOffscreen = true;
            }
            look = body.AddComponent<PersonLook>();
            var smoke = ArteA1.Smoke(body.transform, skins[0]);
            var main = smoke.main;
            main.useUnscaledTime = true; // some com o filtro, que cai com o jogo parado
            Etapa3.Set(look, ("renderers", skins.Cast<Object>().ToArray()), ("smoke", smoke), ("groundGlow", ArteA1.GroundGlow(body.transform)));
            return holder;
        }

        static void Kid(string name, Transform capsule)
        {
            var controller = ImportKid(name);
            var material = ArteA1.PersonMaterial(Folder + "/" + name + ".mat", Folder + "/" + name + "_Cor.png", false);
            material.SetFloat("_Filtro", 0f); // sempre gente: só existem depois da queda
            var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".fbx"), Holder(capsule, name, new Vector3(0f, 0.3f, 0f), 180f));
            Unscaled(body, controller);
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                skin.sharedMaterials = skin.sharedMaterials.Select(_ => material).ToArray();
        }

        internal static Animator Unscaled(GameObject body, AnimatorController controller)
        {
            var animator = body.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        internal static Transform Holder(Transform parent, string name, Vector3 at, float turn)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            return holder;
        }

        static void Body(GameObject go, float radius, float height)
        {
            var body = go.AddComponent<CapsuleCollider>();
            body.radius = radius;
            body.height = Mathf.Max(height, radius * 2f);
            body.center = new Vector3(0f, height / 2f, 0f);
        }

        internal static GameObject Put(string model, Transform parent, Vector3 at, float turn)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model), parent);
            piece.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            return piece;
        }

        internal static FinalScenery.LightTint Point(Transform parent, string name, Vector3 at, float range, Color before, Color after, float powerBefore, float powerAfter)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.range = range;
            light.color = before;
            light.intensity = powerBefore;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            return new FinalScenery.LightTint { light = light, before = before, after = after, powerBefore = powerBefore, powerAfter = powerAfter };
        }

        internal static Transform Flat(Transform parent, string name, Vector3 at, Vector2 size, float turn, Material material, float repeat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            go.transform.localScale = new Vector3(size.x, 1f, size.y);
            go.GetComponent<MeshFilter>().sharedMesh = Plane(repeat);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        internal static Mesh Plane(float repeat)
        {
            string path = Folder + "/Plano" + repeat.ToString("0") + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = new Mesh
            {
                name = "Plano",
                vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) },
                uv = new[] { Vector2.zero, new Vector2(0f, repeat), new Vector2(repeat, repeat), new Vector2(repeat, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
