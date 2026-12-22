using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Style;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Prova da arma (só no atalho <c>-lr-teste arte</c>): o protagonista de roupa branca, feito em <c>C:\Projects\lastResort-builds\arte\protagonista</c>,
    /// e os punhos, uma arma de três golpes em sequência vinda de dados (<c>Dados/Armas/Punhos.asset</c>).
    /// </summary>
    public static partial class ProvaArma
    {
        const string HeroFolder = ArteA1.Folder + "/Protagonista";
        const string HeroModel = HeroFolder + "/Protagonista.fbx";
        const string HeroController = HeroFolder + "/Protagonista.controller";
        /// <summary>A corrida foi desenhada para 6 m/s a 30 quadros por segundo, mas o arquivo sai do Blender a 24: na Unity ela anda a 4,8 m/s, e o ritmo compensa.</summary>
        const float HeroClipSpeed = 6f * 24f / 30f;
        public const string FistsAsset = "Assets/_Project/Dados/Armas/Punhos.asset";

        /// <summary>Ossos que não são do corpo humano e cuja curva precisa ficar no clipe: a arma.</summary>
        static readonly string[] ExtraBones = { "Cano" };
        /// <summary>Clipes cujo tempo vem do golpe.</summary>
        static readonly string[] Strikes = { "soco1", "soco2", "soco3", "cano1", "cano2" };

        /// <summary>Importa o protagonista e devolve o modelo pronto, com o cano (da próxima prova) apagado.</summary>
        internal static GameObject BuildHero()
        {
            ArteA1.ImportCharacter(HeroModel, HeroFolder + "/MascaraProtagonista.mask", ExtraBones);
            AddArmLayer(ArteA1.BuildController(HeroModel, HeroController, Strikes));
            var body = Material("Corpo", "Protagonista_Cor.png");
            body.SetTexture("_ManchaMapa", ImportStain());
            var pipe = ArteA1.PersonMaterial(HeroFolder + "/Cano.mat", HeroFolder + "/Cano_Cor.png", false, 1.1f);
            var prefab = ArteA1.BuildPerson(HeroModel, HeroController, HeroFolder + "/ProtagonistaVisual.prefab", HeroClipSpeed, false, r => r.name == "Cano" ? pipe : body);
            using (var edit = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(prefab)))
            {
                var root = edit.prefabContentsRoot;
                root.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "Cano").enabled = false;
                var wisps = new SerializedObject(root.GetComponent<PersonLook>());
                wisps.FindProperty("smoke").objectReferenceValue = ArteA1.Wisps(root.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest));
                wisps.FindProperty("smokeRate").floatValue = 9f; // os inimigos soltam 34, maiores e mais escuros
                wisps.ApplyModifiedPropertiesWithoutUndo();
            }
            return prefab;
        }

        /// <summary>A máscara da mancha guarda número, não cor: linear, um canal só.</summary>
        static Texture2D ImportStain()
        {
            const string path = HeroFolder + "/Protagonista_Mancha.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.SingleChannel;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            importer.SetTextureSettings(settings);
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Crescimento provisório da mancha: criado uma vez; depois o asset manda.</summary>
        internal static StainTuning EnsureStain()
        {
            const string path = "Assets/_Project/Dados/AjustesMancha.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<StainTuning>(path);
            if (tuning != null) return tuning;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StainTuning>(), path);
            return AssetDatabase.LoadAssetAtPath<StainTuning>(path);
        }

        static Material Material(string name, string texture)
        {
            var mat = ArteA1.PersonMaterial(HeroFolder + "/" + name + ".mat", HeroFolder + "/" + texture, false);
            mat.SetColor("_FioPessoa", new Color(0.20f, 0.30f, 0.40f)); // um fio frio, só para recortar no chão escuro
            mat.SetColor("_BaseColor", new Color(0.80f, 0.77f, 0.72f)); // o branco da roupa sem estourar na luz da sala
            mat.SetFloat("_Faces", (float)UnityEngine.Rendering.CullMode.Off);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Os punhos: criados uma vez com estes números; depois o asset manda (ajuste sem tocar no código).</summary>
        internal static WeaponData EnsureFists()
        {
            var fists = AssetDatabase.LoadAssetAtPath<WeaponData>(FistsAsset);
            if (fists != null) return fists;
            fists = ScriptableObject.CreateInstance<WeaponData>();
            fists.displayName = "Punhos";
            fists.icon = WeaponIcon.Fist;
            fists.strikes = new[]
            {
                Punch("soco1", new AttackTiming(0.11f, 0.08f, 0.24f), 16, 0.31f, 3f, 0.3f),
                Punch("soco2", new AttackTiming(0.11f, 0.08f, 0.24f), 16, 0.29f, 3f, 0.3f),
                Punch("soco3", new AttackTiming(0.16f, 0.10f, 0.36f), 28, 0.42f, 10f, 0.5f),
            };
            AssetDatabase.CreateAsset(fists, FistsAsset);
            return fists;
        }

        /// <summary>Alcance (<paramref name="reach"/> + 0,55 de raio) = onde a mão chega no clipe; a emenda em 0,70 do clipe é um quarto da recuperação.</summary>
        static WeaponStrike Punch(string clip, AttackTiming timing, int damage, float reach, float knockback, float lunge) => new WeaponStrike
        {
            clip = clip,
            linkAt = 0.25f,
            lungeOnImpact = true,
            attack = new MeleeAttackData { timing = timing, damage = damage, reach = reach, radius = 0.55f, arcDegrees = 120f, knockback = knockback, lungeDistance = lunge },
        };
    }
}
