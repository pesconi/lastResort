using System;
using System.IO;
using System.Linq;
using System.Text;
using LastResort.Core;
using LastResort.Data;
using LastResort.Style;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Arte A1 (prova dentro do jogo): importa os modelos com esqueleto e clipes feitos no Blender
    /// (scripts em <c>C:\Projects\lastResort-builds\arte\a1</c>) e monta os controladores de animação.
    /// Os clipes têm marcas fixas; quem dá o tempo é a ponte, a partir dos dados (<see cref="StrikeClipTime"/>).
    /// </summary>
    public static partial class ArteA1
    {
        public const string Folder = "Assets/_Project/Arte";
        public const string CivilFolder = Folder + "/Civil";
        public const string CivilModel = CivilFolder + "/Civil.fbx";
        public const string CivilController = CivilFolder + "/Civil.controller";
        public const string StrikeParameter = "TempoGolpe";

        static readonly string[] Loops = { "parado", "hesitar", "correr", "pedindo", "joelhos" };

        [MenuItem("LastResort/Arte A1/Importar o Civil")]
        public static void ImportCivil()
        {
            AssetDatabase.Refresh();
            ImportCharacter(CivilModel, CivilFolder + "/MascaraCano.mask", "Cano");
            BuildController(CivilModel, CivilController);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Configura o modelo como Humanoid, separa os clipes e mantém a curva do osso extra (a arma), que não é do corpo.</summary>
        internal static void ImportCharacter(string model, string maskPath, params string[] extraBones) => ImportCharacter(model, null, maskPath, extraBones);

        /// <summary><paramref name="body"/>: avatar do modelo, para o arquivo que só traz clipes (sem malha ele não tem pose de repouso própria).</summary>
        internal static void ImportCharacter(string model, Avatar body, string maskPath, params string[] extraBones)
        {
            var importer = ImportHumanoid(model, body);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(model).transform;
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            bool isNew = mask == null;
            if (isNew) mask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++) mask.SetHumanoidBodyPartActive(part, true);
            mask.transformCount = 0;
            mask.AddTransformPath(root);
            for (int i = 0; i < mask.transformCount; i++)
                mask.SetTransformActive(i, extraBones.Any(b => mask.GetTransformPath(i).EndsWith("/" + b, StringComparison.Ordinal)));
            if (isNew) AssetDatabase.CreateAsset(mask, maskPath); else EditorUtility.SetDirty(mask);

            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.loopTime = Loops.Any(l => clip.name.StartsWith(l, StringComparison.Ordinal));
                // Tudo no lugar: quem move o corpo é o jogo. O deslocamento do quadril continua na pose.
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
                clip.maskType = ClipAnimationMaskType.CopyFromOther;
                clip.maskSource = mask;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        /// <summary>Modelo com esqueleto humanoide próprio, sem material, câmera nem luz (serve ao modelo sem clipes e ao arquivo de clipes).</summary>
        internal static ModelImporter ImportHumanoid(string model, Avatar body = null)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = body == null ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.CopyFromOther;
            if (body != null) importer.sourceAvatar = body;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.isReadable = true; // a fumaça nasce da superfície da malha em movimento
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.SaveAndReimport();
            return importer;
        }

        static AnimationClip Clip(string model, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().First(c => c.name == name);

        internal static AnimatorController BuildController(string model, string path, params string[] strikes)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var s in machine.states.ToArray()) machine.RemoveState(s.state);
            foreach (var p in controller.parameters.ToArray()) controller.RemoveParameter(p);
            foreach (string name in strikes.Select(CharacterAnimator.StrikeParameter).Concat(new[] { StrikeParameter, "TempoEsquiva", "TempoTranco", "PassoLado", "PassoFrente" }))
                controller.AddParameter(name, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "RitmoPasso", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>().ToArray()) Object.DestroyImmediate(old, true);
            var clips = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().ToDictionary(c => c.name, c => c);
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__", StringComparison.Ordinal)))
            {
                var state = machine.AddState(clip.name);
                state.motion = clip;
                if (clip.name == "parado") machine.defaultState = state;
                // Os clipes com arma na mão ("_cano") andam no mesmo tempo dos comuns.
                string suffix = clip.name.EndsWith("_cano", StringComparison.Ordinal) ? "_cano" : "", act = clip.name.Substring(0, clip.name.Length - suffix.Length);
                string time = act switch { "golpe" => StrikeParameter, "esquiva" => "TempoEsquiva", "dano" => "TempoTranco", _ => strikes.Contains(clip.name) ? CharacterAnimator.StrikeParameter(clip.name) : null };
                if (time != null)
                {
                    state.timeParameterActive = true;
                    state.timeParameter = time;
                }
                if (act != "correr") continue;
                state.speedParameterActive = true;
                state.speedParameter = "RitmoPasso";
                if (clips.ContainsKey("correr_tras" + suffix)) state.motion = RunInAllDirections(controller, clips, suffix);
            }
            return controller;
        }

        /// <summary>Correr em qualquer direção: clipes misturados pela direção do passo em relação à frente do corpo.</summary>
        static Motion RunInAllDirections(AnimatorController controller, System.Collections.Generic.Dictionary<string, AnimationClip> clips, string suffix)
        {
            var tree = new BlendTree { name = "Correr" + suffix, blendType = BlendTreeType.SimpleDirectional2D, blendParameter = "PassoLado", blendParameterY = "PassoFrente", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(clips["correr" + suffix], new Vector2(0f, 1f));
            tree.AddChild(clips["correr_tras" + suffix], new Vector2(0f, -1f));
            tree.AddChild(clips["correr_dir" + suffix], new Vector2(1f, 0f));
            tree.AddChild(clips["correr_esq" + suffix], new Vector2(-1f, 0f));
            // As diagonais têm clipe próprio no protagonista: misturar a corrida de frente com a de lado encolhe o passo e cruza os pés.
            const float Half = 0.7071f;
            foreach (var (name, at) in new[] { ("correr_fd", new Vector2(Half, Half)), ("correr_fe", new Vector2(-Half, Half)), ("correr_td", new Vector2(Half, -Half)), ("correr_te", new Vector2(-Half, -Half)) })
                if (clips.TryGetValue(name + suffix, out var diagonal)) tree.AddChild(diagonal, at);
            return tree;
        }

        // ================================================================== Prova 1: o golpe cabe nos tempos do dado?

        /// <summary>
        /// Batch: roda o ciclo do golpe do Civil com os tempos reais do dado e mede onde está a ponta do cano no começo e no fim do
        /// impacto, em três taxas de quadros. Falha se o cano já desceu antes do impacto ou não chegou à frente quando ele acaba.
        /// </summary>
        public static void ProvaTempo()
        {
            ImportCivil();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CivilModel);
            var tuning = AssetDatabase.LoadAssetAtPath<EnemyTuning>("Assets/_Project/Dados/AjustesCivil.asset");
            var report = new StringBuilder("[ArteA1] prova de tempo\n");
            var go = Object.Instantiate(prefab);
            var animator = go.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(CivilController);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var pipe = go.GetComponentsInChildren<Transform>().First(t => t.name == "Cano");
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var skin = go.GetComponentsInChildren<SkinnedMeshRenderer>();
            report.AppendLine($"avatar valido={animator.avatar.isValid} humano={animator.avatar.isHuman} ossos={go.GetComponentsInChildren<Transform>().Length} malhas={string.Join(",", skin.Select(s => s.name + ":" + s.bounds.size))}");
            bool ok = animator.avatar.isValid && animator.avatar.isHuman;
            foreach (int fps in new[] { 30, 60, 144 })
            {
                animator.Rebind();
                animator.Play("parado", 0, 0f);
                animator.Update(0.1f);
                animator.CrossFadeInFixedTime("golpe", 0.08f, 0);
                var timeline = new ActionTimeline();
                timeline.Start(tuning.melee.timing);
                float clock = 0f, dt = 1f / fps;
                float raised = 0f, atActive = -1f, atEnd = -1f, endReach = 0f, activeClock = 0f, endClock = 0f;
                while (timeline.IsRunning && clock < 5f)
                {
                    clock += dt;
                    var events = timeline.Tick(dt);
                    animator.SetFloat(StrikeParameter, StrikeClipTime.Evaluate(timeline.Phase, timeline.PhaseProgress));
                    animator.Update(dt);
                    Vector3 tip = Tip(pipe);
                    raised = Mathf.Max(raised, tip.y);
                    if ((events & PhaseEvents.EnteredActive) != 0) { atActive = tip.y; activeClock = clock; }
                    if ((events & PhaseEvents.EnteredRecovery) != 0) { atEnd = tip.y; endReach = go.transform.InverseTransformPoint(tip).z; endClock = clock; }
                }
                report.AppendLine($"{fps} qps: impacto em {activeClock:F3}s, fim {endClock:F3}s, total {clock:F3}s; ponta do cano: mais alta {raised:F2} m, no comeco do impacto {atActive:F2} m, no fim {atEnd:F2} m a {endReach:F2} m a frente");
                ok &= atActive > 1.7f && atEnd < 1.2f && endReach > 0.8f && Mathf.Abs(activeClock - tuning.melee.timing.windup) <= dt * 1.01f;
            }
            report.AppendLine("quadril " + hips.position + " frente do modelo: " + go.transform.InverseTransformDirection(animator.GetBoneTransform(HumanBodyBones.LeftToes).position - animator.GetBoneTransform(HumanBodyBones.LeftFoot).position));
            Object.DestroyImmediate(go);
            Debug.Log(report + (ok ? "PROVA OK" : "PROVA FALHOU"));
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Ponta (cotovelo) do cano: 0,45 m do meio, no eixo dele. O osso aponta em +Y como no Blender, o que o FBX preserva.</summary>
        static Vector3 Tip(Transform pipe)
        {
            var mesh = pipe.root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == "Cano");
            var baked = new Mesh();
            mesh.BakeMesh(baked, true);
            Vector3 best = pipe.position; float far = 0f;
            // A ponta com o cotovelo é a mais distante da mão direita.
            Vector3 hand = pipe.parent.position;
            foreach (var v in baked.vertices)
            {
                Vector3 w = mesh.transform.TransformPoint(v);
                float d = (w - hand).sqrMagnitude;
                if (d > far) { far = d; best = w; }
            }
            Object.DestroyImmediate(baked);
            return best;
        }
    }
}
