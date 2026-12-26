using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Data;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Cenário novo do setor 1 (D-ARTE-11): importa as peças, monta o prefab de cada sala (tabela em <c>SalaTeste_Salas</c>) e o <see cref="SceneryKit"/>.
    /// Nada da cena, das salas ou da navegação é tocado; a troca acontece em jogo, só nos atalhos <c>-lr-teste cenario|cenario-chefao1</c>.
    /// </summary>
    public static partial class SalaTeste
    {
        const string Sector1Folder = "Assets/_Project/Arte/Cenario";
        /// <summary>Pasta das peças do setor que está sendo montado.</summary>
        static string Folder = Sector1Folder;
        const string KitAsset = "Assets/_Project/Dados/Resources/CenarioSetor1.asset";
        static readonly string[] Sources = { "C:/Projects/lastResort-builds/arte/cenario/prova", "C:/Projects/lastResort-builds/arte/cenario/setor1",
            "C:/Projects/lastResort-builds/arte/cenario/setor2" };
        static readonly string[] Models = { "S1_Conteiner_Azul", "S1_Conteiner_Ocre", "S1_Parede", "S1_Porta", "S1_Parede_Rasgada",
            "S1_Pilar_A", "S1_Pilar_B", "S1_Caixa_Doca", "S1_Caixote_Longo", "S1_Esteira", "S1_Pilha_Carga", "S1_Base_Guindaste", "S1_Camara_Fria",
            "S1_Linha_Inspecao", "S1_Gaiola_Lacres", "S1_Coluna_Antecamara", "S1_Barricada",
            "S1_Solto_Mangueira", "S1_Solto_Chave", "S1_Solto_Pecas", "S1_Solto_Pano", "S1_Solto_Cinta", "S1_Solto_Corrente", "S1_Solto_Lacres",
            "S1_Solto_Papeis", "S1_Solto_Tabuas", "S1_Solto_Luvas", "S1_Solto_Gelo", "S1_Solto_Cobertor" };
        static readonly string[] Textures = { "S1_Atlas_Cor", "S1_Piso_Cor", "S1_FaixaBeira", "S1_Atlas2_Cor", "S1_Atlas2_Ocre", "S1_Solto_Cor" };

        /// <summary>Copia as peças aprovadas da pasta de arte (só quando elas mudam) e monta tudo.</summary>
        [MenuItem("LastResort/Sala de teste do cenário/Montar")]
        public static void Montar()
        {
            var materials = Import(Models, Textures, Materials);
            var kit = Kit(KitAsset);
            kit.rooms = Rooms.Select(room => new RoomScenery
            {
                room = room.Index, title = room.Title, keep = room.Keep,
                dressing = Save(Dressing(room, materials), "Cenario_" + room.Index.ToString("00")),
            }).ToArray();
            kit.doorClosed = Save(DoorPart("Fechada", "Fechada_Luz"), "PortaFechada");
            kit.doorOpen = Save(DoorPart("Aberta", "Aberta_Luz"), "PortaAberta");
            Finish(kit, Models);
        }

        /// <summary>Traz as peças de um setor para <see cref="Folder"/> e devolve os materiais delas.</summary>
        static Dictionary<string, Material> Import(string[] models, string[] textures, System.Func<Dictionary<string, Material>> make)
        {
            Directory.CreateDirectory(Folder);
            foreach (var name in models) Bring("fbx/" + name + ".fbx");
            foreach (var name in textures) Bring("tex/" + name + ".png");
            AssetDatabase.Refresh();
            foreach (var name in textures) ImportTexture(name);
            var materials = make();
            foreach (var name in models) ImportModel(name, materials);
            return materials;
        }

        static SceneryKit Kit(string path)
        {
            var kit = AssetDatabase.LoadAssetAtPath<SceneryKit>(path);
            if (kit != null) return kit;
            kit = ScriptableObject.CreateInstance<SceneryKit>();
            AssetDatabase.CreateAsset(kit, path);
            return kit;
        }

        static void Finish(SceneryKit kit, string[] models)
        {
            kit.replacedLights = new[] { "Poça A", "Poça B", "Poça C", "Poça Quente" };
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            CheckSizes(models);
        }

        static void Bring(string relative)
        {
            string from = Sources.Select(source => Path.Combine(source, relative)).FirstOrDefault(File.Exists), to = Path.Combine(Folder, Path.GetFileName(relative));
            if (from == null) return; // sem a pasta de arte vale o que já está no projeto
            if (!File.Exists(to) || new FileInfo(from).Length != new FileInfo(to).Length || File.GetLastWriteTimeUtc(from) > File.GetLastWriteTimeUtc(to))
                File.Copy(from, to, true);
        }

        static void ImportTexture(string name)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + "/" + name + ".png");
            bool repeats = name.EndsWith("_Piso_Cor") || name.EndsWith("_FaixaBeira");
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.anisoLevel = repeats ? 8 : 4;
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = name.EndsWith("_FaixaBeira");
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        static void ImportModel(string name, Dictionary<string, Material> materials)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "/" + name + ".fbx");
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.addCollider = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = false;
            importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var used = AssetDatabase.LoadAllAssetsAtPath(importer.assetPath).OfType<Material>().Select(m => m.name)
                .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)).Distinct().ToArray();
            foreach (var material in used)
            {
                if (!materials.ContainsKey(material)) { Debug.LogError("[SalaTeste] Material sem par em " + name + ": " + material); continue; }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material), materials[material]);
            }
            importer.SaveAndReimport();
        }

        static Dictionary<string, Material> Materials() => new Dictionary<string, Material>
        {
            ["S1_Atlas"] = Lit("S1_Atlas", "S1_Atlas_Cor", Color.black),
            ["S1_Piso"] = Lit("S1_Piso", "S1_Piso_Cor", Color.black),
            ["S1_Atlas2"] = Lit("S1_Atlas2", "S1_Atlas2_Cor", Color.black, 0.2f),
            ["S1_Atlas2_Ocre"] = Lit("S1_Atlas2_Ocre", "S1_Atlas2_Ocre", Color.black, 0.2f),
            ["S1_Solto"] = Lit("S1_Solto", "S1_Solto_Cor", Color.black),
            ["S1_Faixa"] = Strip("S1_Faixa", "S1_FaixaBeira"),
            ["S1_LuzFria"] = Lit("S1_LuzFria", null, new Color(0.62f, 0.86f, 1f) * 2.2f),
            ["S1_LuzQuente"] = Lit("S1_LuzQuente", null, new Color(1f, 0.66f, 0.32f) * 2.2f),
            ["S1_Barra"] = Lit("S1_Barra", null, new Color(0.35f, 0.9f, 1f) * 2f),
        };

        static Material Lit(string name, string texture, Color glow, float smooth = 0.12f)
        {
            var material = Asset(name);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smooth);
            material.SetTexture("_BaseMap", texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture + ".png"));
            bool glows = glow.maxColorComponent > 0f;
            material.SetColor("_BaseColor", glows ? glow / glow.maxColorComponent : Color.white);
            if (glows)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor", glow);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Strip(string name, string texture)
        {
            var material = Lit(name, texture, Color.black);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 2950; // antes dos avisos de golpe, que são transparentes comuns
            return material;
        }

        static Material Asset(string name)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".fbx");

        static GameObject Put(string model, Transform parent, Vector3 at, float turn = 0f)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(Model(model), parent);
            piece.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            return piece;
        }

        static GameObject Dressing(Room room, Dictionary<string, Material> materials)
        {
            var root = new GameObject("Cenario");
            var t = root.transform;
            Ground(t, materials["S1_Piso"], materials["S1_Faixa"]);
            for (int i = 0; i < room.Pieces.Length; i++)
            {
                var (model, x, z, turn) = room.Pieces[i];
                var piece = Put(model, t, new Vector3(x, 0f, z), turn);
                if (i == room.Ochre) Swap(piece, materials["S1_Atlas2"], materials["S1_Atlas2_Ocre"]);
            }
            foreach (var (model, x, z, turn) in room.Loose) Put(model, t, new Vector3(x, 0f, z), turn);
            for (int i = 0; i < 7; i++)
            {
                float along = -9f + i * 3f;
                foreach (bool north in new[] { true, false })
                {
                    var wall = Put(north && i == room.TornWall ? "S1_Parede_Rasgada" : "S1_Parede", t, north ? new Vector3(along, 0f, 9.5f) : new Vector3(9.5f, 0f, -along), north ? 0f : 90f);
                    if (i % 3 == 1 || room.Warm) Swap(wall, materials["S1_LuzFria"], materials["S1_LuzQuente"]);
                }
            }
            KeepOnly(Put("S1_Porta", t, new Vector3(0f, 0f, 8.2f)), "Batente", "Tunel");
            Lights(t, room);
            return root;
        }

        /// <summary>O chão da arena (placas de 6 m) e a faixa da beira, os dois sem projetar sombra.</summary>
        static void Ground(Transform t, Material floor, Material strip)
        {
            Flat(t, "Piso", Vector3.zero, new Vector2(18f, 18f), 0f, floor, new Vector2(3f, 3f));
            for (int side = 0; side < 4; side++)
                Flat(t, "Faixa " + side, Quaternion.Euler(0f, side * 90f, 0f) * new Vector3(0f, 0.006f, 8.1f), new Vector2(16.4f, 0.2f), side * 90f,
                    strip, new Vector2(4f, 1f));
        }

        static void Swap(GameObject piece, Material from, Material to)
        {
            foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == from ? to : m).ToArray();
        }

        static void Flat(Transform parent, string name, Vector3 at, Vector2 size, float turn, Material material, Vector2 repeat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            go.GetComponent<MeshFilter>().sharedMesh = FlatMesh(name.StartsWith("Faixa") ? "Faixa" : name, size, repeat);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Mesh FlatMesh(string name, Vector2 size, Vector2 repeat)
        {
            string path = Folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            float x = size.x / 2f, z = size.y / 2f;
            mesh.Clear();
            mesh.vertices = new[] { new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z) };
            mesh.uv = new[] { Vector2.zero, new Vector2(0f, repeat.y), repeat, new Vector2(repeat.x, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static void Lights(Transform root, Room room)
        {
            var white = new Color(1f, 0.94f, 0.85f);
            // O âmbar rende menos claridade que o branco: o ganho devolve a mesma leitura do chão.
            var amber = room.Warm ? new Color(1f, 0.64f, 0.32f) : white;
            float level = room.Level, warm = level * (room.Warm ? 1.3f : 1f);
            Spot(root, "Foco A", new Vector3(-3.5f, 7f, 4.5f), 94f * warm, amber, 100f, 48f, 12.6f, true);
            Spot(root, "Foco B", new Vector3(3.5f, 7f, 1.5f), 83f * level, white, 100f, 48f, 12.6f, true);
            Spot(root, "Foco C", new Vector3(-1f, 7f, -5f), 72f * level, white, 100f, 48f, 12.6f, false);
            Spot(root, "Foco D", new Vector3(6f, 7f, -6f), 86f * warm, amber, 100f, 48f, 12.6f, false);
            Spot(root, "Foco E", new Vector3(-7f, 7f, -1f), 72f * warm, amber, 100f, 48f, 12.6f, false);
            Spot(root, "Foco F", new Vector3(-6.5f, 7f, -7f), 72f * level, white, 100f, 48f, 12.6f, false);
            Spot(root, "Foco quente", new Vector3(6.5f, 6f, 6.5f), 66f * room.Corner, new Color(1f, 0.72f, 0.45f), 62f, 30f, 10.8f, false);
            var walls = new[] { new Vector3(-4.5f, 4.2f, 7.6f), new Vector3(4.5f, 4.2f, 7.6f), new Vector3(7.6f, 4.2f, 5f), new Vector3(7.6f, 4.2f, -3.5f) };
            foreach (var at in walls)
            {
                var light = NewLight(root, "Luz de parede", at, 16f * room.Walls, new Color(1f, 0.9f, 0.76f), 7f);
                light.type = LightType.Point;
            }
        }

        static void Spot(Transform root, string name, Vector3 at, float intensity, Color color, float angle, float inner, float range, bool shadow)
        {
            var light = NewLight(root, name, at, intensity, color, range);
            light.type = LightType.Spot;
            light.spotAngle = angle;
            light.innerSpotAngle = inner;
            light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            light.shadows = shadow ? LightShadows.Soft : LightShadows.None;
        }

        static Light NewLight(Transform root, string name, Vector3 at, float intensity, Color color, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light>();
            light.intensity = intensity;
            light.color = color;
            light.range = range;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            return light;
        }

        static GameObject DoorPart(params string[] parts)
        {
            var root = new GameObject(parts[0]);
            KeepOnly(Put("S1_Porta", root.transform, new Vector3(0f, 0f, 8.2f)), parts);
            return root;
        }

        static void KeepOnly(GameObject model, params string[] parts)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                renderer.enabled = parts.Contains(renderer.name.Replace("S1_Porta_", ""));
            if (model.GetComponentsInChildren<Renderer>().Count(r => r.enabled) != parts.Length)
                Debug.LogError("[SalaTeste] Partes da porta: " + string.Join(", ", model.GetComponentsInChildren<Renderer>().Select(r => r.name)));
        }

        static GameObject Save(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void CheckSizes(string[] models)
        {
            foreach (var name in models)
            {
                var model = Object.Instantiate(Model(name));
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                    Debug.Log($"[SalaTeste] {name}/{r.name} tam {r.bounds.size:F2} centro {r.bounds.center:F2} mats {string.Join("|", r.sharedMaterials.Select(m => m == null ? "nulo" : m.name))}");
                if (model.GetComponentsInChildren<Collider>().Length > 0) Debug.LogError("[SalaTeste] Colisor na peça " + name);
                Object.DestroyImmediate(model);
            }
        }
    }
}
