using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LastResort.Data;
using LastResort.Style;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Arte A2a, parte 3: os inimigos com modelo e movimentos próprios (os quatro do setor 1, mais Corredor, Escudeira e Guarda pesado). Para refazer depois de um modelo ou clipe
    /// novo: <c>arte\a2a\scripts\leva.sh</c> copia os arquivos e <see cref="MontarElenco"/> monta tudo de novo, no mesmo lugar.
    /// </summary>
    public static partial class ArteA2a
    {
        const string CastFolder = ArteA1.Folder + "/Elenco";
        const string KitAsset = "Assets/_Project/Dados/Resources/ProvaArte.asset";

        sealed class Member
        {
            public string name;
            public EnemyRole role;
            public float clipSpeed;
            /// <summary>Só nos chefões: o inimigo que o modelo veste (<c>Dados/Setores</c>).</summary>
            public string boss;
            /// <summary>Olho direito do modelo em repouso (m, na raiz); o esquerdo é o espelho.</summary>
            public Vector3 eye;
            /// <summary>Material da peça onde os olhos acendem (capacete fechado); nulo = no corpo.</summary>
            public string eyePiece;
            /// <summary>Tem um pano grande e liso (avental) que de raspão acenderia inteiro na sombra.</summary>
            public bool flatCloth;
            /// <summary>Malha → material, para as peças; o resto usa o material do corpo.</summary>
            public (string mesh, string material)[] pieces;
            /// <summary>Golpes além do comum, cada um com clipe e estado próprios.</summary>
            public string[] strikes = new string[0];

            public string Folder => CastFolder + "/" + name;
            public string Model => Folder + "/" + name + ".fbx";
            public string Clips => Folder + "/" + name + "Clipes.fbx";
            public string Prefab => Folder + "/" + name + "Visual.prefab";
        }

        /// <summary>Velocidade do clipe = velocidade do inimigo no combate: o passo não patina.</summary>
        static readonly Member[] Cast =
        {
            new Member { name = "Perseguidora", role = EnemyRole.Light, clipSpeed = 6.5f, eye = new Vector3(0.032f, 1.567f, 0.070f),
                pieces = new[] { ("GanchoDir", "Gancho"), ("GanchoEsq", "Gancho") } },
            new Member { name = "Atirador", role = EnemyRole.Ranged, clipSpeed = 5f, eye = new Vector3(0.032f, 1.641f, 0.062f),
                pieces = new[] { ("Arma", "Arma"), ("Oculos", "Arma") } },
            new Member { name = "Ariete", role = EnemyRole.Heavy, clipSpeed = 2.6f, eye = new Vector3(0.030f, 1.773f, 0.087f),
                pieces = new[] { ("Ombreira", "Ombreira") } },
            new Member { name = "Soldadora", role = EnemyRole.Welder, clipSpeed = 3f, flatCloth = true, eye = new Vector3(0.030f, 1.615f, 0.072f),
                pieces = new[] { ("MacaricoDir", "Macarico"), ("Tanque", "Tanque"), ("Mangueira", "Mangueira") } },
            new Member { name = "Corredor", role = EnemyRole.Swarm, clipSpeed = 7.5f, eye = new Vector3(0.031f, 1.613f, 0.060f),
                pieces = new[] { ("AlicateDir", "Alicate") } },
            new Member { name = "Escudeira", role = EnemyRole.Shield, clipSpeed = 3f, eye = new Vector3(0.031f, 1.546f, 0.076f),
                pieces = new[] { ("Escudo", "Escudo"), ("Cano", "Cano") } },
            new Member { name = "Guarda", role = EnemyRole.Guard, clipSpeed = 2.3f, eye = new Vector3(0.030f, 1.871f, 0.086f),
                strikes = new[] { "salto" },
                pieces = new[] { ("OmbreiraDir", "Ombreira"), ("OmbreiraEsq", "Ombreira"), ("Cilindro", "Cilindro"), ("Clava", "Clava") } },
        };

        /// <summary>Chefões com modelo (Arte A2c). Os outros entram aqui, com os arquivos na pasta do elenco, e o atalho deles já veste.</summary>
        static readonly Member[] Bosses =
        {
            // o visor fica no capacete, à frente do corpo: os olhos acendem nele
            new Member { name = "Chefe", boss = "Inimigo_ChefeSeguranca", clipSpeed = 3f, eye = new Vector3(0.034f, 1.785f, 0.34f), eyePiece = "Capacete",
                strikes = new[] { "investida", "pisao", "tiro", "fase" },
                pieces = new[] { ("Capacete", "Capacete"), ("Mochila", "Mochila"), ("OmbreiraDir", "Ombreira"), ("OmbreiraEsq", "Ombreira"),
                    ("Boneco", "Boneco"), ("Faixa", "Boneco"), ("Gola", "Boneco"), ("LancadorDir", "Boneco"), ("LancadorEsq", "Boneco") } },
            new Member { name = "Comandante", boss = "Inimigo_Comandante", clipSpeed = 2.9f, eye = new Vector3(0.031f, 1.84f, 0.075f),
                strikes = new[] { "varredura", "varredura_esq", "ordem", "fase" },
                pieces = new[] { ("Casaco", "Casaco"), ("Muleta", "Muleta") } },
            new Member { name = "Colega", boss = "Inimigo_Colega", clipSpeed = 5f, eye = new Vector3(0.031f, 1.69f, 0.124f),
                strikes = new[] { "golpe_volta", "final", "investida", "recuo", "barreira", "fase", "esquiva_dir", "esquiva_esq", "esquiva_tras" },
                pieces = new[] { ("Casaco", "Casaco"), ("Cachecol", "Cachecol"), ("Barra", "Barra") } },
        };

        /// <summary>Ossos fora do Humanoid que os clipes também mexem.</summary>
        static readonly string[] ExtraBones =
        {
            "PecaDir", "PecaEsq", "Tranca1", "Tranca2", "Tranca3",
            "SaiaFE1", "SaiaFE2", "SaiaLE1", "SaiaLE2", "SaiaTE1", "SaiaTE2", "SaiaTD1", "SaiaTD2", "SaiaLD1", "SaiaLD2", "SaiaFD1", "SaiaFD2",
            "CachF1", "CachF2", "CachF3", "CachA1", "CachA2", "CachA3", "CachB1", "CachB2", "CachB3",
        };

        [MenuItem("LastResort/Arte A2a/Montar o elenco")]
        public static void MontarElenco()
        {
            AssetDatabase.Refresh();
            var kit = AssetDatabase.LoadAssetAtPath<ArtProofKit>(KitAsset);
            var report = new StringBuilder();
            bool ok = true;
            var built = new List<ArtProofKit.CastModel>();
            foreach (var m in Cast)
            {
                var prefab = Build(m);
                built.Add(new ArtProofKit.CastModel { role = m.role, model = prefab });
                ok &= Check(m, prefab, report);
            }
            kit.cast = built.ToArray();
            ok &= BuildBosses(kit, report);
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            foreach (string line in report.ToString().Split('\n').Where(l => l.Length > 0)) Debug.Log("[ArteA2a] " + line);
            Debug.Log("[ArteA2a] elenco " + (ok ? "OK" : "COM FALHA"));
            if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>Só os chefões (o elenco comum fica como está): <c>-executeMethod LastResort.EditorTools.ArteA2a.MontarChefoes -quit</c>.</summary>
        [MenuItem("LastResort/Arte A2a/Montar os chefões")]
        public static void MontarChefoes()
        {
            AssetDatabase.Refresh();
            var kit = AssetDatabase.LoadAssetAtPath<ArtProofKit>(KitAsset);
            var report = new StringBuilder();
            bool ok = BuildBosses(kit, report);
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            foreach (string line in report.ToString().Split('\n').Where(l => l.Length > 0)) Debug.Log("[ArteA2a] " + line);
            Debug.Log("[ArteA2a] chefões " + (ok ? "OK" : "COM FALHA"));
            if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
        }

        static bool BuildBosses(ArtProofKit kit, StringBuilder report)
        {
            bool ok = true;
            var built = new List<ArtProofKit.BossModel>();
            foreach (var m in Bosses)
            {
                var prefab = Build(m);
                var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Dados/Setores/" + m.boss + ".asset");
                if (definition == null) { report.Append($"{m.name}: falta o inimigo {m.boss}\n"); ok = false; }
                built.Add(new ArtProofKit.BossModel { boss = definition, model = prefab });
                ok &= Check(m, prefab, report);
            }
            kit.bosses = built.ToArray();
            return ok;
        }

        static GameObject Build(Member m)
        {
            ArteA1.ImportHumanoid(m.Model);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(m.Model).OfType<Avatar>().First();
            ArteA1.ImportCharacter(m.Clips, avatar, m.Folder + "/MascaraPecas.mask", ExtraBones);
            ArteA1.BuildController(m.Clips, m.Folder + "/" + m.name + ".controller", m.strikes);
            var materials = new Dictionary<string, Material> { [""] = ArteA1.PersonMaterial(m.Folder + "/" + m.name + ".mat", m.Folder + "/" + m.name + "_Cor.jpg", true) };
            materials[""].SetFloat("_SoCurva", m.flatCloth ? 1f : 0f);
            foreach (string piece in m.pieces.Select(p => p.material).Distinct())
                materials[piece] = ArteA1.PersonMaterial(m.Folder + "/" + piece + ".mat", m.Folder + "/" + piece + "_Cor.jpg", piece == m.eyePiece, 0.8f);
            foreach (string face in new[] { "", m.eyePiece }.Where(f => f != null))
            {
                materials[face].SetVector("_OlhoD", m.eye);
                materials[face].SetVector("_OlhoE", new Vector3(-m.eye.x, m.eye.y, m.eye.z));
            }
            var prefab = ArteA1.BuildPerson(m.Model, m.Folder + "/" + m.name + ".controller", m.Prefab, m.clipSpeed, true,
                r => materials[m.pieces.FirstOrDefault(p => p.mesh == r.name).material ?? ""]);
            if (m.name == "Comandante") PoseCrutch(prefab);
            if (m.name == "Chefe") LightMuzzles(prefab);
            return prefab;
        }

        /// <summary>Liga o acerto do passo manco e da varredura, com a ponta da muleta medida na malha.</summary>
        static void PoseCrutch(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            var bone = root.GetComponentsInChildren<Transform>().First(t => t.name == "PecaEsq");
            var skin = root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == "Muleta");
            var points = World(skin);
            float floor = points.Min(p => p.y);
            var foot = points.Where(p => p.y < floor + 0.02f).ToArray();
            root.AddComponent<CommanderPose>().Set(bone, bone.InverseTransformPoint(foot.Aggregate(Vector3.zero, (a, b) => a + b) / foot.Length));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Liga os clarões do aviso do tiro à boca dos lançadores, medida na malha: a ponta deles no rumo do cotovelo para a mão.</summary>
        static void LightMuzzles(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            var animator = root.GetComponent<Animator>();
            var arms = new[] { HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerArm }.Select(animator.GetBoneTransform).ToArray();
            var hands = new[] { HumanBodyBones.RightHand, HumanBodyBones.LeftHand }.Select(animator.GetBoneTransform).ToArray();
            var mouths = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                var points = World(root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == (i == 0 ? "LancadorDir" : "LancadorEsq")));
                Vector3 axis = (hands[i].position - arms[i].position).normalized;
                float end = points.Max(p => Vector3.Dot(p, axis));
                var mouth = points.Where(p => Vector3.Dot(p, axis) > end - 0.02f).ToArray();
                mouths[i] = arms[i].InverseTransformPoint(mouth.Aggregate(Vector3.zero, (a, b) => a + b) / mouth.Length);
            }
            root.AddComponent<MuzzleGlow>().Set(arms, mouths);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Humanoid válido e, clipe a clipe, o ponto mais baixo de cada malha; no Atirador, onde fica a boca do cano no disparo.</summary>
        static bool Check(Member m, GameObject prefab, StringBuilder report)
        {
            var go = Object.Instantiate(prefab);
            var animator = go.GetComponent<Animator>();
            var clips = animator.runtimeAnimatorController.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            var skins = go.GetComponentsInChildren<SkinnedMeshRenderer>();
            bool ok = animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman && animator.runtimeAnimatorController.animationClips.All(c => c.isHumanMotion);
            string[] needed = new[] { "parado", "correr", "golpe", "dano", "morrer" }.Concat(m.strikes).ToArray();
            ok &= needed.All(clips.Contains);
            if (!needed.All(clips.Contains)) { Object.DestroyImmediate(go); return false; }
            report.Append($"{m.name}: humanoide={(animator.avatar != null && animator.avatar.isHuman && animator.avatar.isValid)} clipes={animator.runtimeAnimatorController.animationClips.All(c => c.isHumanMotion)} [{string.Join(",", clips)}] malhas {string.Join(", ", skins.Select(s => s.name + ">" + s.sharedMaterial.name))}\n");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (string state in needed)
            {
                float length = animator.runtimeAnimatorController.animationClips.First(c => c.name == state).length;
                var low = skins.ToDictionary(s => s.name, _ => (y: 9f, at: 0f));
                for (int i = 0; i <= 20; i++)
                {
                    Sample(animator, state, i / 20f, length);
                    foreach (var s in skins)
                    {
                        float y = World(s).Min(v => v.y);
                        if (y < low[s.name].y) low[s.name] = (y, i / 20f);
                    }
                }
                report.Append($"{m.name} {state} ({length:F2} s): ponto mais baixo {string.Join(", ", low.Select(l => $"{l.Key} {l.Value.y:F2} em {l.Value.at:F2}"))}\n");
            }
            if (m.boss == null && m.role == EnemyRole.Ranged)
            {
                Sample(animator, "golpe", 0.5f, 1f);
                report.Append($"{m.name}: mão direita no disparo {animator.GetBoneTransform(HumanBodyBones.RightHand).position:F3}, esquerda {animator.GetBoneTransform(HumanBodyBones.LeftHand).position:F3}\n");
                Vector3 tip = GunTip(go);
                report.Append($"{m.name}: boca do cano no disparo {tip:F3}, tiro nasce em {ShotPoint:F3}, diferença {Vector3.Distance(tip, ShotPoint):F3} m\n");
                ok &= Vector3.Distance(tip, ShotPoint) < 0.08f;
            }
            var glow = go.GetComponent<MuzzleGlow>();
            if (glow != null)
                foreach (float at in new[] { 0.3f, 0.5f, 0.6f })
                {
                    Sample(animator, "tiro", at, 1f);
                    report.Append($"{m.name}: bocas no tiro em {at:F1}: direita {glow.Mouth(0):F2}, esquerda {glow.Mouth(1):F2} (tiro nasce a 0,9 m do centro e 1,2 m do chão)\n");
                }
            Object.DestroyImmediate(go);
            return ok;
        }

        /// <summary>De onde o tiro nasce no combate (a "Boca" do molde, em <c>Etapa1</c>). Quem se ajusta é a pose, nunca este ponto.</summary>
        static readonly Vector3 ShotPoint = new Vector3(0.25f, 1.2f, 0.9f);

        static void Sample(Animator animator, string state, float at, float length)
        {
            animator.Rebind();
            foreach (int p in new[] { CharacterAnimator.StrikeTime, CharacterAnimator.HurtTime }) animator.SetFloat(p, at);
            int own = Animator.StringToHash(CharacterAnimator.StrikeParameter(state));
            if (animator.parameters.Any(p => p.nameHash == own)) animator.SetFloat(own, at);
            animator.SetFloat(CharacterAnimator.MoveRate, 1f);
            animator.Play(state, 0, Mathf.Min(at, 0.999f));
            animator.Update(0f);
        }

        static Vector3[] World(SkinnedMeshRenderer skin)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var matrix = skin.transform.localToWorldMatrix;
            var points = baked.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
            Object.DestroyImmediate(baked);
            return points;
        }

        /// <summary>Boca do cano que se vê: o meio dos vértices mais longe da mão direita, no eixo da arma.</summary>
        internal static Vector3 GunTip(GameObject body)
        {
            var skin = body.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == "Arma");
            Vector3 hand = body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand).position;
            var points = World(skin);
            Vector3 far = points.OrderByDescending(p => (p - hand).sqrMagnitude).First(), axis = (far - hand).normalized;
            float reach = points.Max(p => Vector3.Dot(p - hand, axis));
            var mouth = points.Where(p => Vector3.Dot(p - hand, axis) > reach - 0.02f).ToArray();
            return mouth.Aggregate(Vector3.zero, (a, b) => a + b) / mouth.Length;
        }
    }
}
