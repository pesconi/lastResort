using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Style;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>Montagem do cano que se pega e das armas que ficam no chão. Uma arma nova é mais uma linha em <see cref="BuildDrops"/>.</summary>
    public static partial class ProvaArma
    {
        public const string PipeAsset = "Assets/_Project/Dados/Armas/Cano.asset";

        /// <summary>O cano: criado uma vez com estes números; depois o asset manda.</summary>
        internal static WeaponData EnsurePipe()
        {
            var pipe = AssetDatabase.LoadAssetAtPath<WeaponData>(PipeAsset);
            if (pipe != null) return pipe;
            pipe = ScriptableObject.CreateInstance<WeaponData>();
            pipe.displayName = "Cano";
            pipe.icon = WeaponIcon.Pipe;
            pipe.hitsToBreak = 4;
            pipe.heldPiece = "Cano";
            pipe.clipSuffix = "_cano";
            pipe.pickClip = "pegar_cano";
            pipe.strikes = new[]
            {
                // Alcance (reach + raio) = a ponta do cano no clipe: 1,42 e 1,41 m; com o avanço, 1,82 e 1,96 m.
                Swing("cano1", new AttackTiming(0.18f, 0.10f, 0.34f), 34, 0.72f, 150f, 8f, 0.40f),
                Swing("cano2", new AttackTiming(0.22f, 0.10f, 0.42f), 46, 0.71f, 110f, 14f, 0.55f),
            };
            AssetDatabase.CreateAsset(pipe, PipeAsset);
            return pipe;
        }

        static WeaponStrike Swing(string clip, AttackTiming timing, int damage, float reach, float arc, float knockback, float lunge) => new WeaponStrike
        {
            clip = clip,
            linkAt = 0.25f,
            lungeOnImpact = true,
            attack = new MeleeAttackData { timing = timing, damage = damage, reach = reach, radius = 0.70f, arcDegrees = arc, knockback = knockback, lungeDistance = lunge },
        };

        /// <summary>O que cada inimigo deixa no chão. O cano curto da Escudeira e o maçarico da Soldadora entram aqui do mesmo jeito, sem arma = travados.</summary>
        internal static ArtProofKit.Drop[] BuildDrops(ArtProofKit kit)
        {
            var shooter = kit.cast.FirstOrDefault(c => c.role == EnemyRole.Ranged).model;
            return new[]
            {
                new ArtProofKit.Drop { role = EnemyRole.Civilian, weapon = Drop("ChaoCano", kit.civilian, EnsurePipe(), "Cano") },
                new ArtProofKit.Drop { role = EnemyRole.Ranged, weapon = Drop("ChaoRifle", shooter, null, "Arma") },
            };
        }

        static WeaponDropData Drop(string name, GameObject owner, WeaponData weapon, params string[] pieces)
        {
            string path = "Assets/_Project/Dados/Armas/" + name + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponDropData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WeaponDropData>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.model = FloorModel(name, owner, pieces);
            data.heldPieces = pieces;
            data.weapon = weapon;
            EditorUtility.SetDirty(data);
            return data;
        }

        /// <summary>
        /// Tira as peças do modelo do inimigo (com osso) e faz um modelo parado, deitado: o lado comprido em Z, o fino para cima, o centro na origem.
        /// </summary>
        static GameObject FloorModel(string name, GameObject owner, string[] pieces)
        {
            string folder = ArteA1.Folder + "/Chao";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(ArteA1.Folder, "Chao");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(owner);
            var skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => pieces.Contains(s.name)).ToArray();
            if (skins.Length != pieces.Length) throw new System.InvalidOperationException("Peças de " + name + ": " + skins.Length);
            var parts = skins.Select(s =>
            {
                var baked = new Mesh();
                s.BakeMesh(baked, true);
                return new CombineInstance { mesh = baked, transform = s.transform.localToWorldMatrix };
            }).ToArray();
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts, skins.Length == 1);
            Lay(mesh);
            string meshPath = folder + "/" + name + "Malha.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (saved == null) AssetDatabase.CreateAsset(saved = mesh, meshPath);
            else { EditorUtility.CopySerialized(mesh, saved); }
            saved.name = name + "Malha";
            var made = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            made.GetComponent<MeshFilter>().sharedMesh = saved;
            made.GetComponent<MeshRenderer>().sharedMaterials = skins.Select(s => s.sharedMaterial).ToArray();
            var prefab = PrefabUtility.SaveAsPrefabAsset(made, folder + "/" + name + ".prefab");
            Object.DestroyImmediate(made);
            Object.DestroyImmediate(body);
            Debug.Log($"[ProvaArma] {name}: {saved.vertexCount} pontos, tamanho {saved.bounds.size:F2}");
            return prefab;
        }

        /// <summary>Gira a malha pelos próprios eixos: comprido em Z e o mais fino em Y.</summary>
        static void Lay(Mesh mesh)
        {
            var points = mesh.vertices;
            Vector3 middle = points.Aggregate(Vector3.zero, (a, b) => a + b) / points.Length;
            Vector3 far = points.OrderByDescending(p => (p - middle).sqrMagnitude).First();
            Vector3 other = points.OrderByDescending(p => (p - far).sqrMagnitude).First(), along = (far - other).normalized;
            Quaternion best = Quaternion.identity;
            float thin = float.MaxValue;
            for (int i = 0; i < 90; i++)
            {
                var turn = Quaternion.AngleAxis(i * 2f, Vector3.forward) * Quaternion.FromToRotation(along, Vector3.forward);
                float low = points.Min(p => (turn * p).y), high = points.Max(p => (turn * p).y);
                if (high - low >= thin) continue;
                (thin, best) = (high - low, turn);
            }
            var laid = points.Select(p => best * p).ToArray();
            Vector3 min = laid.Aggregate(Vector3.Min), max = laid.Aggregate(Vector3.Max), centre = (min + max) * 0.5f;
            mesh.vertices = laid.Select(p => p - centre).ToArray();
            mesh.normals = mesh.normals.Select(n => best * n).ToArray();
            if (mesh.tangents.Length > 0) mesh.tangents = mesh.tangents.Select(t => { var v = best * (Vector3)t; return new Vector4(v.x, v.y, v.z, t.w); }).ToArray();
            mesh.RecalculateBounds();
        }

        /// <summary>A camada da recusa: só o braço direito, por cima do corpo, com peso zero até alguém pedir.</summary>
        static void AddArmLayer(AnimatorController controller)
        {
            string path = HeroFolder + "/MascaraBraco.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null) AssetDatabase.CreateAsset(mask = new AvatarMask(), path);
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.RightFingers);
            EditorUtility.SetDirty(mask);

            while (controller.layers.Length > 1) controller.RemoveLayer(1);
            controller.AddLayer(CharacterAnimator.ArmLayer);
            var layers = controller.layers;
            layers[1].avatarMask = mask;
            layers[1].defaultWeight = 0f;
            controller.layers = layers;
            var machine = controller.layers[1].stateMachine;
            machine.defaultState = machine.AddState("vazio");
            var state = machine.AddState("recusa");
            state.motion = AssetDatabase.LoadAllAssetsAtPath(HeroModel).OfType<AnimationClip>().First(c => c.name == "recusa");
            EditorUtility.SetDirty(controller);
        }
    }
}
