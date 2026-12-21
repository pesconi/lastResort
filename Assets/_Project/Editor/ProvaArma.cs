using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Style;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Prova da arma (só no atalho <c>-lr-teste arte</c>): o protagonista de capuz, feito em <c>C:\Projects\lastResort-builds\arte\protagonista</c>,
    /// e os punhos, uma arma de três golpes em sequência vinda de dados (<c>Dados/Armas/Punhos.asset</c>).
    /// </summary>
    public static partial class ProvaArma
    {
        const string HeroFolder = ArteA1.Folder + "/Protagonista";
        const string HeroModel = HeroFolder + "/Protagonista.fbx";
        const string HeroController = HeroFolder + "/Protagonista.controller";
        public const string FistsAsset = "Assets/_Project/Dados/Armas/Punhos.asset";

        /// <summary>Ossos que não são do corpo humano e cuja curva precisa ficar no clipe: a arma e as correntes do manto.</summary>
        static readonly string[] ExtraBones = new[] { "Cano" }.Concat(Enumerable.Range(1, 18).Select(i => "Manto" + i.ToString("00"))).ToArray();
        /// <summary>Clipes cujo tempo vem do golpe.</summary>
        static readonly string[] Strikes = { "soco1", "soco2", "soco3", "cano1", "cano2" };

        /// <summary>Importa o protagonista e devolve o modelo pronto, com o cano (da próxima prova) apagado.</summary>
        internal static GameObject BuildHero()
        {
            ArteA1.ImportCharacter(HeroModel, HeroFolder + "/MascaraProtagonista.mask", ExtraBones);
            AddArmLayer(ArteA1.BuildController(HeroModel, HeroController, Strikes));
            var body = Material("Corpo", "Protagonista_Cor.jpg");
            var cloth = Material("Pecas", "ProtagonistaPecas_Cor.jpg");
            var pipe = ArteA1.PersonMaterial(HeroFolder + "/Cano.mat", HeroFolder + "/Cano_Cor.png", false, 1.1f);
            var prefab = ArteA1.BuildPerson(HeroModel, HeroController, HeroFolder + "/ProtagonistaVisual.prefab", 6f, false, r => r.name switch
            {
                "Corpo" => body,
                "Cano" => pipe,
                _ => cloth,
            });
            using (var edit = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(prefab)))
                edit.prefabContentsRoot.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "Cano").enabled = false;
            return prefab;
        }

        static Material Material(string name, string texture)
        {
            var mat = ArteA1.PersonMaterial(HeroFolder + "/" + name + ".mat", HeroFolder + "/" + texture, false);
            mat.SetColor("_FioPessoa", new Color(0.20f, 0.30f, 0.40f)); // um fio frio, só para recortar no chão escuro: mais forte, acende o forro do capuz e parece capacete
            mat.SetColor("_BaseColor", new Color(0.80f, 0.77f, 0.72f)); // o pano cru do conceito, sem estourar para branco
            mat.SetFloat("_Faces", (float)UnityEngine.Rendering.CullMode.Back); // o manto tem avesso próprio na mesma posição: com as duas faces ele pisca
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
