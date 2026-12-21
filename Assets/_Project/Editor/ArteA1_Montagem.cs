using System.Linq;
using LastResort.Data;
using LastResort.Style;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>Arte A1: materiais, fumaça e prefabs dos personagens da prova, e o conjunto que o atalho <c>-lr-teste arte</c> carrega.</summary>
    public static partial class ArteA1
    {
        const string KitAsset = "Assets/_Project/Dados/Resources/ProvaArte.asset";
        const string DoubleFolder = Folder + "/Duble";
        const string DoubleModel = DoubleFolder + "/Duble.fbx";
        const string SmokeFolder = Folder + "/Fumaca";

        [MenuItem("LastResort/Arte A1/Montar a prova")]
        public static void Montar()
        {
            ImportCivil();
            var kit = AssetDatabase.LoadAssetAtPath<ArtProofKit>(KitAsset);
            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<ArtProofKit>();
                AssetDatabase.CreateAsset(kit, KitAsset);
            }
            var body = PersonMaterial(CivilFolder + "/Civil.mat", CivilFolder + "/Civil_Cor.jpg", true);
            var pipe = PersonMaterial(CivilFolder + "/Cano.mat", CivilFolder + "/Cano_Cor.png", false, 1.1f);
            kit.civilian = BuildPerson(CivilModel, CivilController, CivilFolder + "/CivilVisual.prefab", 3.5f, true, r => r.name == "Cano" ? pipe : body);
            ImportCharacter(DoubleModel, DoubleFolder + "/MascaraLamina.mask", "Cano");
            BuildController(DoubleModel, DoubleFolder + "/Duble.controller");
            var palette = (TextureImporter)AssetImporter.GetAtPath(DoubleFolder + "/Duble_Cor.png");
            if (palette.filterMode != FilterMode.Point)
            {
                palette.filterMode = FilterMode.Point; // quatro cores lisas, sem mistura entre elas
                palette.mipmapEnabled = false;
                palette.textureCompression = TextureImporterCompression.Uncompressed;
                palette.SaveAndReimport();
            }
            var suit = PersonMaterial(DoubleFolder + "/Duble.mat", DoubleFolder + "/Duble_Cor.png", false, 0.25f);
            suit.SetColor("_BaseColor", new Color(0.62f, 0.62f, 0.64f)); // casca clara sem estourar de branco
            suit.SetColor("_FioPessoa", new Color(0.55f, 0.95f, 1.35f)); // recortado em azul frio até no chão mais escuro; os Civis não têm
            kit.player = BuildPerson(DoubleModel, DoubleFolder + "/Duble.controller", DoubleFolder + "/DubleVisual.prefab", 6f, false, _ => suit);
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            foreach (var skin in kit.civilian.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var rest = new System.Collections.Generic.List<Vector3>();
                skin.sharedMesh.GetUVs(2, rest);
                // Ponto mais à frente do rosto por altura: confere onde ficam os olhos.
                string face = string.Join(" ", Enumerable.Range(0, 7).Select(i => 1.60f + i * 0.02f).Select(y =>
                    y.ToString("F2") + ":" + rest.Where(v => Mathf.Abs(v.y - y) < 0.01f && Mathf.Abs(Mathf.Abs(v.x) - 0.034f) < 0.012f).Select(v => v.z).DefaultIfEmpty(0f).Max().ToString("F3")));
                Debug.Log("[ArteA1] repouso de " + skin.name + ": min " + Min(rest) + " max " + (-Min(rest.Select(v => -v))) + " rosto " + face);
            }
            Debug.Log("[ArteA1] prova montada");
        }

        static Vector3 Min(System.Collections.Generic.IEnumerable<Vector3> points) => points.Aggregate(Vector3.positiveInfinity, Vector3.Min);

        internal static Material PersonMaterial(string path, string texture, bool eyes, float metal = 0f)
        {
            var mat = LoadOrCreate(path, "LastResort/Pessoa");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            // O código é a fonte dos valores: os padrões do shader, mais o que muda por peça.
            foreach (string name in new[] { "_LuzPropria", "_FioPessoa", "_FioDeLuz", "_CorSombra", "_CorBrasa", "_CorOlhos", "_CorAviso", "_OlhoE", "_OlhoD" })
                mat.SetVector(name, mat.shader.GetPropertyDefaultVectorValue(mat.shader.FindPropertyIndex(name)));
            mat.SetFloat("_Desfiar", mat.shader.GetPropertyDefaultFloatValue(mat.shader.FindPropertyIndex("_Desfiar")) * (eyes ? 1f : 0.4f));
            mat.SetFloat("_Contorno", mat.shader.GetPropertyDefaultFloatValue(mat.shader.FindPropertyIndex("_Contorno")));
            mat.SetFloat("_Brilho", metal);
            mat.SetFloat("_RaioOlho", eyes ? 0.011f : 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>O material existe uma vez; os valores afinados à mão ficam.</summary>
        static Material LoadOrCreate(string path, string shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        internal static GameObject BuildPerson(string model, string controller, string prefabPath, float clipSpeed, bool shadow, System.Func<Renderer, Material> material)
        {
            var root = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
            root.name = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
            var animator = root.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(controller);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var skin in skins)
            {
                skin.sharedMaterials = skin.sharedMaterials.Select(_ => material(skin)).ToArray();
                // Folga para os golpes e a queda: a caixa de repouso cortaria o corpo na borda da tela.
                skin.updateWhenOffscreen = true;
            }
            var look = root.AddComponent<PersonLook>();
            var bridge = root.AddComponent<CharacterAnimator>();
            var so = new SerializedObject(bridge);
            so.FindProperty("animator").objectReferenceValue = animator;
            so.FindProperty("look").objectReferenceValue = look;
            so.FindProperty("clipSpeed").floatValue = clipSpeed;
            so.ApplyModifiedPropertiesWithoutUndo();
            Etapa3.Set(look, ("renderers", skins.Cast<Object>().ToArray()));
            so = new SerializedObject(look);
            so.FindProperty("hasShadow").boolValue = shadow;
            if (shadow)
            {
                so.FindProperty("smoke").objectReferenceValue = Smoke(root.transform, skins.FirstOrDefault(s => s.name == "Corpo") ?? skins.First(s => s.name != "Cano"));
                so.FindProperty("groundGlow").objectReferenceValue = GroundGlow(root.transform);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Renderer GroundGlow(Transform parent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "ClaraoChao";
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(3.2f, 5.2f, 1f);
            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = LoadOrCreate(SmokeFolder + "/ClaraoChao.mat", "LastResort/ClaraoChao");
            r.sharedMaterial.SetColor("_BaseColor", new Color(0.19f, 0.225f, 0.275f)); // chão em volta da sombra em 25/255 ou mais
            EditorUtility.SetDirty(r.sharedMaterial);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        /// <summary>Fiapos longos que nascem na pele da sombra, ficam para trás quando ela anda e sobem devagar.</summary>
        static ParticleSystem Smoke(Transform parent, SkinnedMeshRenderer skin)
        {
            string texture = SmokeFolder + "/Fiapos.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(texture);
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var mat = LoadOrCreate(SmokeFolder + "/Fiapos.mat", "LastResort/Fumaca");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            EditorUtility.SetDirty(mat);

            var go = new GameObject("Fumaca");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.prewarm = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.006f, 0.005f, 0.006f, 0.95f), new Color(0.028f, 0.018f, 0.016f, 0.8f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            var emission = ps.emission;
            emission.rateOverTime = 34f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
            shape.skinnedMeshRenderer = skin;
            shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
            shape.normalOffset = 0f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            // Uma brisa constante para o lado esquerdo da tela, como na imagem 1B.
            velocity.x = new ParticleSystem.MinMaxCurve(-0.22f, -0.08f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.75f, 0.55f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.25f));
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 4;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.View;
            r.flip = new Vector3(1f, 0f, 0f); // o fiapo é desenhado com a raiz à esquerda; na tela ele escorre para a esquerda
            r.pivot = new Vector3(-0.42f, 0f, 0f);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }
    }
}
