using System.Collections.Generic;
using System.IO;
using LastResort.Combat;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Style;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Etapa 2 (teste de estilo): copia a sala de combate para <see cref="ScenePath"/> e veste por cima o visual
    /// final (luz forte e contrastada, neblina, poças de luz, corredor de nave, sombras com contorno de luz,
    /// memória ilustrada e o filtro falhando). O combate não muda: mesmos objetos, componentes e ajustes.
    /// Tudo é gerado aqui: primitivas, materiais e texturas próprias, sem nada de terceiros.
    /// </summary>
    public static class Etapa2
    {
        public const string ScenePath = "Assets/Scenes/Estilo.unity";
        const string DataDir = "Assets/_Project/Dados";
        const string MaterialDir = "Assets/_Project/Materiais/Estilo";
        const string TextureDir = "Assets/_Project/Arte/Texturas";
        const string MeshDir = "Assets/_Project/Arte/Malhas";
        const string MemoryDir = "Assets/_Project/Arte/Memorias";
        const string ProfileDir = "Assets/_Project/Dados/Pos";
        const string PrefabDir = "Assets/_Project/Prefabs";
        const string PlaceholderPath = MemoryDir + "/Memoria01_placeholder.png";
        const string CaptureDir = "docs/estilo";

        const string LitShader = "Universal Render Pipeline/Lit";
        const string UnlitShader = "Universal Render Pipeline/Unlit";

        // Paleta curta: preto, azul-petróleo frio e âmbar quente (o humano).
        static readonly Color Cold = new Color(0.55f, 0.85f, 1f);
        static readonly Color Amber = new Color(1f, 0.55f, 0.2f);
        static readonly Color FogColor = new Color(0.02f, 0.035f, 0.05f);

        sealed class Materials
        {
            public Material floor, wall, trim, pipe, stripCold, stripWarm, suit, visor, silhouette, eye,
                warning, swing, projectile, shaft, fog;
        }

        // ================================================================== Cena

        [MenuItem("LastResort/Criar cena de estilo")]
        public static void CreateScene()
        {
            // Cópia da sala de combate: o combate fica idêntico (mesmos componentes, ajustes e NavMesh).
            AssetDatabase.DeleteAsset(ScenePath);
            if (!AssetDatabase.CopyAsset(Etapa1.ScenePath, ScenePath))
            {
                Debug.LogError("[Etapa2] Não consegui copiar " + Etapa1.ScenePath);
                return;
            }
            // A cena abre antes dos assets novos: abrir cena em modo Single descarrega assets recém-criados.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (var dir in new[] { MaterialDir, TextureDir, MeshDir, MemoryDir, ProfileDir, PrefabDir })
                EnsureFolder(dir);

            var tuning = LoadOrCreate<StyleTuning>("AjustesEstilo", null);
            var memory = LoadOrCreate<MemoryData>("Memoria01", MemoryDefaults);
            if (memory.illustration == null)
            {
                memory.illustration = CreatePlaceholderIllustration();
                memory.illustrationIsPlaceholder = true;
                EditorUtility.SetDirty(memory);
            }

            var mats = CreateMaterials(tuning);
            var cam = Object.FindAnyObjectByType<Camera>();

            DressRoom(mats);
            DressPlayer(mats);
            DressEnemy(Find("Perseguidor"), mats, tuning, hunched: true);
            DressEnemy(Find("Atirador"), mats, tuning, hunched: false);
            DressProjectiles(mats);
            Lighting(mats);
            var volumes = CreateVolumes(cam);
            BuildGlitch(tuning, volumes.peak, cam);
            BuildMemory(memory, volumes.warm, cam);

            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa2] Cena criada: " + ScenePath);
        }

        static void MemoryDefaults(MemoryData m)
        {
            m.number = 1;
            m.title = "Café da manhã";
            m.narration = new[]
            {
                "Cheiro de café. Alguém queimou a torrada de novo.",
                "Ela está de costas, cantando alguma coisa que eu não lembro.",
                "As crianças brigam pela última fatia.",
                "Eu deveria ter ficado mais um pouco à mesa.",
            };
        }

        static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
                if (s.path == ScenePath) return;
            // A sala se reimprime pelo índice de build da própria cena; sem isto a reimpressão falharia.
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ================================================================== Materiais

        static Materials CreateMaterials(StyleTuning tuning)
        {
            var panel = SaveTexture(PanelTexture(512), "Painel", TextureWrapMode.Repeat);
            var noise = SaveTexture(NoiseTexture(256), "Ruido", TextureWrapMode.Repeat);

            var m = new Materials();
            m.floor = Lit("Chao", new Color(0.3f, 0.32f, 0.35f), 0.3f, 0.62f, panel, new Vector2(4.5f, 4.5f));
            m.wall = Lit("Parede", new Color(0.22f, 0.24f, 0.27f), 0.25f, 0.45f, panel, new Vector2(3f, 1f));
            m.trim = Lit("Estrutura", new Color(0.07f, 0.075f, 0.085f), 0.6f, 0.5f, null, Vector2.one);
            m.pipe = Lit("Cano", new Color(0.1f, 0.1f, 0.11f), 0.8f, 0.65f, null, Vector2.one);
            m.suit = Lit("Traje", new Color(0.55f, 0.57f, 0.6f), 0.1f, 0.4f, null, Vector2.one);
            m.stripCold = Unlit("FaixaFria", Cold * 2.6f);
            m.stripWarm = Unlit("FaixaQuente", Amber * 3.2f);
            m.visor = Unlit("Visor", Cold * 3f);
            m.eye = Unlit("OlhoSombra", tuning.eyeColor);
            m.warning = Mat("AvisoEstilo", "LastResort/MarcaChao"); // cortada na beira do piso
            m.warning.SetColor("_BaseColor", new Color(1.2f, 0.1f, 0.05f)); // só um halo leve: a marca cobre muito chão, e com brilho 4 o bloom a deixava branca
            m.swing = Unlit("GolpeEstilo", Cold * 1.8f);
            m.projectile = Unlit("ProjetilEstilo", new Color(6f, 2.2f, 0.5f));

            m.silhouette = Mat("Silhueta", "LastResort/Silhueta");
            m.silhouette.SetColor("_BaseColor", Color.black);
            m.silhouette.SetColor("_RimColor", tuning.rimColor);
            m.silhouette.SetFloat("_RimPower", 2.6f);

            m.shaft = Mat("Feixe", "LastResort/Atmosfera");
            m.shaft.SetColor("_BaseColor", new Color(0.7f, 0.85f, 1f, 0.16f));
            m.shaft.SetTexture("_BaseMap", noise);
            m.shaft.SetTextureScale("_BaseMap", new Vector2(0.18f, 0.18f));
            m.shaft.SetFloat("_EdgeSoftness", 2.2f);
            m.shaft.SetFloat("_VerticalFade", 1f);

            m.fog = Mat("Neblina", "LastResort/Atmosfera");
            m.fog.SetColor("_BaseColor", new Color(0.32f, 0.42f, 0.5f, 0.18f));
            m.fog.SetTexture("_BaseMap", noise);
            m.fog.SetTextureScale("_BaseMap", new Vector2(0.07f, 0.07f));
            m.fog.SetFloat("_EdgeSoftness", 0.4f);
            m.fog.SetFloat("_VerticalFade", 0f);
            m.fog.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.fog.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

            foreach (var mat in new[] { m.floor, m.wall, m.trim, m.pipe, m.suit, m.stripCold, m.stripWarm, m.visor,
                         m.eye, m.warning, m.swing, m.projectile, m.silhouette, m.shaft, m.fog })
                EditorUtility.SetDirty(mat);
            return m;
        }

        static Material Lit(string name, Color color, float metallic, float smoothness, Texture tex, Vector2 tiling)
        {
            var mat = Mat(name, LitShader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
            return mat;
        }

        static Material Unlit(string name, Color hdr)
        {
            var mat = Mat(name, UnlitShader);
            mat.SetColor("_BaseColor", hdr);
            return mat;
        }

        static Material Mat(string name, string shaderName)
        {
            string path = MaterialDir + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) Debug.LogError("[Etapa2] Shader não encontrado: " + shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            return mat;
        }

        // ================================================================== Sala (corredor de nave)

        static void DressRoom(Materials m)
        {
            var arena = Find("Arena").transform;
            Paint(arena.Find("Chao"), m.floor);
            foreach (var wall in new[] { "Parede N", "Parede S", "Parede L", "Parede O" })
                Paint(arena.Find(wall), m.wall);
            foreach (var pillar in new[] { "Pilar A", "Pilar B" })
            {
                var p = arena.Find(pillar);
                Paint(p, m.wall);
                // Faixa de luz no alto do pilar: lê a cobertura de longe.
                Deco(PrimitiveType.Cube, "Faixa", arena, p.localPosition + Vector3.up * 0.55f,
                    new Vector3(1.26f, 0.06f, 1.26f), m.stripCold);
            }

            // Cenário só visual (sem colisor, fora da área de jogo): não muda navegação, visão nem física.
            var set = new GameObject("Cenario").transform;
            set.SetParent(arena, false);
            const float h = 6.5f, edge = 9.75f, len = 19.5f;
            // Paredes altas do fundo (as duas que a câmera isométrica vê).
            Deco(PrimitiveType.Cube, "Fundo N", set, new Vector3(0f, h * 0.5f, edge), new Vector3(len, h, 0.5f), m.wall);
            Deco(PrimitiveType.Cube, "Fundo L", set, new Vector3(edge, h * 0.5f, 0f), new Vector3(0.5f, h, len), m.wall);
            // Costelas da nave, a cada 3 m, com lâmpadas.
            for (int i = 0; i < 7; i++)
            {
                float t = -9f + i * 3f;
                Deco(PrimitiveType.Cube, "Costela N" + i, set, new Vector3(t, h * 0.5f, 9.3f), new Vector3(0.45f, h, 0.5f), m.trim);
                Deco(PrimitiveType.Cube, "Costela L" + i, set, new Vector3(9.3f, h * 0.5f, t), new Vector3(0.5f, h, 0.45f), m.trim);
                var lamp = i % 3 == 1 ? m.stripWarm : m.stripCold;
                Deco(PrimitiveType.Cube, "Lampada N" + i, set, new Vector3(t, 2.6f, 9.02f), new Vector3(0.12f, 0.7f, 0.06f), lamp);
                Deco(PrimitiveType.Cube, "Lampada L" + i, set, new Vector3(9.02f, 2.6f, t), new Vector3(0.06f, 0.7f, 0.12f), lamp);
            }
            // Faixa de luz contínua e canos no alto das paredes do fundo.
            Deco(PrimitiveType.Cube, "Faixa N", set, new Vector3(0f, 4.6f, 9.47f), new Vector3(len, 0.07f, 0.05f), m.stripCold);
            Deco(PrimitiveType.Cube, "Faixa L", set, new Vector3(9.47f, 4.6f, 0f), new Vector3(0.05f, 0.07f, len), m.stripCold);
            for (int k = 0; k < 2; k++)
            {
                float y = 5.3f + k * 0.42f, r = 0.32f - k * 0.1f;
                var pn = Deco(PrimitiveType.Cylinder, "Cano N" + k, set, new Vector3(0f, y, 9.2f), new Vector3(r, len * 0.5f, r), m.pipe);
                pn.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var pl = Deco(PrimitiveType.Cylinder, "Cano L" + k, set, new Vector3(9.2f, y, 0f), new Vector3(r, len * 0.5f, r), m.pipe);
                pl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            // Luz-guia no chão, rente às paredes do fundo e da frente.
            Deco(PrimitiveType.Cube, "Guia N", set, new Vector3(0f, 0.01f, 8.85f), new Vector3(17.6f, 0.02f, 0.06f), m.stripCold);
            Deco(PrimitiveType.Cube, "Guia L", set, new Vector3(8.85f, 0.01f, 0f), new Vector3(0.06f, 0.02f, 17.6f), m.stripCold);
            for (int i = 0; i < 9; i++)
                Deco(PrimitiveType.Cube, "Guia S" + i, set, new Vector3(-8f + i * 2f, 0.01f, -8.85f),
                    new Vector3(0.7f, 0.02f, 0.06f), m.stripWarm);
        }

        // ================================================================== Personagens

        static void DressPlayer(Materials m)
        {
            var root = Find("Jogador");
            var body = root.transform.Find("Corpo");
            body.localScale = new Vector3(0.8f, 1f, 0.7f);
            Paint(body, m.suit);
            var visor = root.transform.Find("Frente");
            visor.localPosition = new Vector3(0f, 1.62f, 0.27f);
            visor.localScale = new Vector3(0.34f, 0.1f, 0.12f);
            Paint(visor, m.visor);
            Paint(root.transform.Find("Golpe"), m.swing);

            var tint = root.GetComponent<BodyTint>();
            Set(tint, ("baseColor", m.suit.GetColor("_BaseColor")));
            var visorRenderer = visor.GetComponent<Renderer>();
            // O visor brilha sozinho; fora do tingimento para não apagar no flash.
            var renderers = new List<Renderer>(Get<Renderer[]>(tint, "renderers"));
            renderers.Remove(visorRenderer);
            Set(tint, ("renderers", renderers.ToArray()));

            // Luz própria, fria e fraca: o jogador nunca some no escuro.
            var light = new GameObject("Luz Jogador").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 3.2f, -0.6f);
            light.type = LightType.Point;
            light.color = new Color(0.75f, 0.88f, 1f);
            light.intensity = 14f;
            light.range = 8f;
            light.shadows = LightShadows.None;
        }

        /// <summary>
        /// Sombra: corpo humanoide de primitivas, preto e sem textura, com contorno de luz e um ponto de brilho.
        /// Só visual; o colisor, a navegação e o cérebro ficam como estão.
        /// </summary>
        static void DressEnemy(GameObject root, Materials m, StyleTuning tuning, bool hunched)
        {
            var t = root.transform;
            var renderers = new List<Renderer>();

            var torso = t.Find("Corpo");
            torso.localPosition = new Vector3(0f, hunched ? 1.18f : 1.28f, hunched ? 0.08f : 0f);
            torso.localRotation = Quaternion.Euler(hunched ? 24f : 0f, 0f, 0f);
            torso.localScale = new Vector3(0.62f, 0.42f, 0.4f);
            Paint(torso, m.silhouette);
            renderers.Add(torso.GetComponent<Renderer>());

            var nose = t.Find("Frente").GetComponent<Renderer>();
            nose.enabled = false; // a "frente" agora é o olho

            var headPos = hunched ? new Vector3(0f, 1.66f, 0.38f) : new Vector3(0f, 1.9f, 0.02f);
            var head = Deco(PrimitiveType.Sphere, "Cabeca", t, headPos, new Vector3(0.34f, 0.38f, 0.36f), m.silhouette);
            renderers.Add(head.GetComponent<Renderer>());

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Deco(PrimitiveType.Capsule, side < 0 ? "Perna E" : "Perna D", t,
                    new Vector3(0.15f * side, 0.46f, 0f), new Vector3(0.2f, 0.46f, 0.2f), m.silhouette);
                leg.transform.localRotation = Quaternion.Euler(hunched ? 10f * side : 0f, 0f, 3f * side);
                renderers.Add(leg.GetComponent<Renderer>());

                bool gunArm = !hunched && side > 0;
                var armPos = hunched ? new Vector3(0.38f * side, 1.02f, 0.55f)
                    : gunArm ? new Vector3(0.3f, 1.28f, 0.28f) : new Vector3(0.4f * side, 1.12f, 0f);
                var armRot = hunched ? Quaternion.Euler(-35f, 0f, 6f * side)
                    : gunArm ? Quaternion.Euler(85f, 0f, 0f) : Quaternion.Euler(0f, 0f, 8f * side);
                var arm = Deco(PrimitiveType.Capsule, side < 0 ? "Braco E" : "Braco D", t, armPos,
                    new Vector3(0.15f, hunched ? 0.5f : 0.42f, 0.15f), m.silhouette);
                arm.transform.localRotation = armRot;
                renderers.Add(arm.GetComponent<Renderer>());
            }

            var gun = t.Find("Arma");
            if (gun != null)
            {
                Paint(gun, m.silhouette);
                renderers.Add(gun.GetComponent<Renderer>());
            }
            var warning = t.Find("Aviso");
            if (warning != null) Paint(warning, m.warning);

            // O único ponto de brilho: fora do tingimento (flash e aviso não o apagam) e sem sombra.
            var eyePos = headPos + new Vector3(0.07f, 0.03f, 0.16f);
            var eye = Deco(PrimitiveType.Sphere, "Olho", t, eyePos, Vector3.one * 0.075f, m.eye);
            var eyeRenderer = eye.GetComponent<Renderer>();
            eyeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            Set(root.AddComponent<SilhouetteEye>(), ("owner", root.GetComponent<Combatant>()), ("eye", eyeRenderer));

            renderers.Add(nose);
            Set(root.GetComponent<BodyTint>(), ("renderers", renderers.ToArray()), ("baseColor", Color.black),
                ("warningColor", new Color(2.6f, 0.45f, 0.12f)), ("deadColor", new Color(0.015f, 0.015f, 0.02f)));
        }

        /// <summary>Projétil brilhante: cópia do prefab da etapa 1 com material novo (a original fica intacta).</summary>
        static void DressProjectiles(Materials m)
        {
            string path = PrefabDir + "/Projetil_Estilo.prefab";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CopyAsset(PrefabDir + "/Projetil.prefab", path);
            var contents = PrefabUtility.LoadPrefabContents(path);
            contents.GetComponent<Renderer>().sharedMaterial = m.projectile;
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Projectile>();
            Set(Find("Projeteis").GetComponent<ProjectilePool>(), ("prefab", prefab));
        }

        // ================================================================== Luz, neblina e feixes

        static void Lighting(Materials m)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.07f, 0.09f, 0.12f);
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 56f;

            var sun = Find("Luz Direcional").GetComponent<Light>();
            sun.color = new Color(0.5f, 0.62f, 0.8f);
            sun.intensity = 0.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.9f;

            var cam = Object.FindAnyObjectByType<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;

            // Poças de luz: lâmpadas de teto (fora do quadro), cada uma com seu feixe na neblina.
            var root = new GameObject("Iluminacao").transform;
            var cone = SaveMesh(ConeMesh(), "Feixe");
            Pool(root, cone, m, "Poça A", new Vector3(-3.5f, 7f, 4.5f), new Color(0.7f, 0.88f, 1f), 170f, true);
            Pool(root, cone, m, "Poça B", new Vector3(3.5f, 7f, 1.5f), new Color(0.7f, 0.88f, 1f), 150f, true);
            Pool(root, cone, m, "Poça C", new Vector3(-1f, 7f, -5f), new Color(0.7f, 0.88f, 1f), 130f, false);
            Pool(root, cone, m, "Poça Quente", new Vector3(6.5f, 6f, 6.5f), new Color(1f, 0.6f, 0.28f), 120f, false);

            // Luz rasante nas paredes do fundo: as lâmpadas âmbar "acendem" a parede em volta.
            Wash(root, "Lavagem N", new Vector3(-6f, 2.6f, 8.3f));
            Wash(root, "Lavagem L", new Vector3(8.3f, 2.6f, 3f));

            // Neblina baixa em duas camadas que deslizam devagar.
            for (int i = 0; i < 2; i++)
            {
                var fog = Deco(PrimitiveType.Quad, "Neblina " + i, root, new Vector3(0f, 0.25f + i * 0.55f, 0f),
                    new Vector3(26f, 26f, 1f), m.fog);
                fog.transform.localRotation = Quaternion.Euler(90f, i * 37f, 0f);
                var r = fog.GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        static void Wash(Transform parent, string name, Vector3 position)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.58f, 0.25f);
            light.intensity = 9f;
            light.range = 6f;
            light.shadows = LightShadows.None;
        }

        static void Pool(Transform parent, Mesh cone, Materials m, string name, Vector3 position, Color color,
            float intensity, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = position.y * 1.8f;
            light.spotAngle = 62f;
            light.innerSpotAngle = 30f;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;

            var shaft = new GameObject("Feixe");
            shaft.transform.SetParent(light.transform.parent, false);
            shaft.transform.localPosition = new Vector3(position.x, 0f, position.z);
            shaft.transform.localScale = new Vector3(1f, position.y, 1f);
            shaft.AddComponent<MeshFilter>().sharedMesh = cone;
            var r = shaft.AddComponent<MeshRenderer>();
            var mat = m.shaft;
            if (color.b < color.r)
            {
                // Feixe quente: material próprio, mesma base.
                mat = Mat("FeixeQuente", "LastResort/Atmosfera");
                mat.CopyPropertiesFromMaterial(m.shaft);
                mat.SetColor("_BaseColor", new Color(1f, 0.62f, 0.3f, 0.18f));
                EditorUtility.SetDirty(mat);
            }
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Cone aberto (sem tampas) de altura 1: raio 0.35 no topo, 2.6 na base; uv.y = 1 no topo.</summary>
        static Mesh ConeMesh()
        {
            const int segments = 32;
            const float top = 0.35f, bottom = 2.6f;
            var vertices = new Vector3[(segments + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var slope = new Vector3(dir.x, (bottom - top), dir.z).normalized;
                vertices[i * 2] = dir * bottom;
                vertices[i * 2 + 1] = dir * top + Vector3.up;
                normals[i * 2] = normals[i * 2 + 1] = slope;
                uvs[i * 2] = new Vector2(i / (float)segments, 0f);
                uvs[i * 2 + 1] = new Vector2(i / (float)segments, 1f);
            }
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2, k = i * 6;
                tris[k] = b; tris[k + 1] = b + 1; tris[k + 2] = b + 2;
                tris[k + 3] = b + 2; tris[k + 4] = b + 1; tris[k + 5] = b + 3;
            }
            var mesh = new Mesh { name = "Feixe", vertices = vertices, normals = normals, uv = uvs, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }

        // ================================================================== Pós-processamento

        struct Volumes { public Volume peak, warm; }

        static Volumes CreateVolumes(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            var root = new GameObject("Pos").transform;

            var look = Profile("Estilo_Base");
            look.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom = look.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.4f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(0.85f, 0.95f, 1f));
            var color = look.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.45f);
            color.contrast.Override(32f);
            color.saturation.Override(-30f);
            color.colorFilter.Override(new Color(0.88f, 0.96f, 1.05f));
            var split = look.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.32f, 0.5f, 0.58f));
            split.highlights.Override(new Color(0.6f, 0.52f, 0.42f));
            split.balance.Override(-25f);
            var vignette = look.Add<Vignette>(true);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.42f);
            vignette.color.Override(Color.black);
            var grain = look.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin2);
            grain.intensity.Override(0.28f);
            grain.response.Override(0.75f);
            look.Add<ChromaticAberration>(true).intensity.Override(0.07f);
            Commit(look);
            AddVolume(root, "Visual", look, 0f, 1f);

            // Pico do filtro falhando: os valores vêm de StyleTuning em tempo de execução (FilterGlitch).
            var peak = Profile("Estilo_Falha");
            peak.Add<ChromaticAberration>(true).intensity.Override(1f);
            peak.Add<LensDistortion>(true).intensity.Override(-0.25f);
            var peakColor = peak.Add<ColorAdjustments>(true);
            peakColor.saturation.Override(25f);
            peakColor.colorFilter.Override(new Color(1f, 0.62f, 0.35f));
            peakColor.postExposure.Override(0.6f);
            peak.Add<Bloom>(true).intensity.Override(3f);
            Commit(peak);

            // Memória: quente, saturada e granulada (o oposto do filtro).
            var warm = Profile("Estilo_Memoria");
            var warmColor = warm.Add<ColorAdjustments>(true);
            warmColor.saturation.Override(10f);
            warmColor.colorFilter.Override(new Color(1.12f, 0.95f, 0.8f));
            warmColor.contrast.Override(8f);
            warmColor.postExposure.Override(0.1f);
            var warmSplit = warm.Add<SplitToning>(true);
            warmSplit.shadows.Override(new Color(0.55f, 0.4f, 0.3f));
            warmSplit.highlights.Override(new Color(0.65f, 0.5f, 0.35f));
            var warmVignette = warm.Add<Vignette>(true);
            warmVignette.intensity.Override(0.5f);
            warmVignette.color.Override(new Color(0.12f, 0.05f, 0.02f));
            warm.Add<FilmGrain>(true).intensity.Override(0.5f);
            warm.Add<ChromaticAberration>(true).intensity.Override(0f);
            Commit(warm);

            return new Volumes
            {
                peak = AddVolume(root, "Falha", peak, 10f, 0f),
                warm = AddVolume(root, "Memoria", warm, 20f, 0f),
            };
        }

        static VolumeProfile Profile(string name)
        {
            string path = ProfileDir + "/" + name + ".asset";
            AssetDatabase.DeleteAsset(path); // gerado por código: sempre recriado inteiro
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = name;
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        static void Commit(VolumeProfile profile)
        {
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
        }

        static Volume AddVolume(Transform parent, string name, VolumeProfile profile, float priority, float weight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.weight = weight;
            volume.sharedProfile = profile;
            return volume;
        }

        // ================================================================== Interface (falha e memória)

        static void BuildGlitch(StyleTuning tuning, Volume peak, Camera cam)
        {
            var canvas = MakeCanvas("Filtro", cam, 10);
            var bands = new GameObject("Faixas", typeof(RectTransform), typeof(RawImage));
            bands.transform.SetParent(canvas.transform, false);
            Stretch(bands.GetComponent<RectTransform>(), 0f);
            var image = bands.GetComponent<RawImage>();
            image.texture = SaveTexture(BandsTexture(), "FaixasFalha", TextureWrapMode.Repeat, FilterMode.Point);
            image.raycastTarget = false;
            Set(canvas.gameObject.AddComponent<FilterGlitch>(), ("tuning", tuning), ("peakVolume", peak), ("bands", image));
        }

        static void BuildMemory(MemoryData memory, Volume warm, Camera cam)
        {
            var canvas = MakeCanvas("Memoria", cam, 20);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // O grupo é filho: o objeto com o MemoryOverlay fica sempre ativo para ouvir a tecla.
            var screen = Ui("Tela", canvas.transform);
            Stretch(screen, 0f);
            var group = screen.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var backdrop = screen.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.03f, 0.015f, 0.01f, 1f);
            backdrop.raycastTarget = false;

            var frame = Ui("Moldura", screen);
            frame.anchorMin = new Vector2(0.5f, 0.5f);
            frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.sizeDelta = new Vector2(1500f, 844f);
            frame.anchoredPosition = new Vector2(0f, 70f);
            frame.gameObject.AddComponent<RectMask2D>();
            var art = Ui("Ilustracao", frame);
            Stretch(art, 0f);
            var illustration = art.gameObject.AddComponent<Image>();
            illustration.preserveAspect = true;
            illustration.raycastTarget = false;

            var title = Label("Titulo", screen, font, 26, TextAnchor.UpperLeft, new Color(1f, 0.82f, 0.6f, 0.85f));
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.sizeDelta = new Vector2(-120f, 40f);
            title.rectTransform.anchoredPosition = new Vector2(60f, -28f);

            var narration = Label("Narracao", screen, font, 40, TextAnchor.MiddleCenter, new Color(1f, 0.93f, 0.82f, 1f));
            narration.fontStyle = FontStyle.Italic;
            narration.rectTransform.anchorMin = new Vector2(0f, 0f);
            narration.rectTransform.anchorMax = new Vector2(1f, 0f);
            narration.rectTransform.pivot = new Vector2(0.5f, 0f);
            narration.rectTransform.sizeDelta = new Vector2(-240f, 130f);
            narration.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            var shadow = narration.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);

            // Selo claro de arte provisória (some sozinho quando a ilustração final entrar).
            var stamp = Label("Selo Placeholder", screen, font, 30, TextAnchor.MiddleCenter, new Color(1f, 0.25f, 0.2f, 0.9f));
            stamp.text = "PLACEHOLDER · ilustração provisória";
            stamp.fontStyle = FontStyle.Bold;
            stamp.rectTransform.anchorMin = new Vector2(1f, 1f);
            stamp.rectTransform.anchorMax = new Vector2(1f, 1f);
            stamp.rectTransform.pivot = new Vector2(1f, 1f);
            stamp.rectTransform.sizeDelta = new Vector2(620f, 50f);
            stamp.rectTransform.anchoredPosition = new Vector2(-50f, -24f);
            var outline = stamp.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);

            var hint = Label("Dica", screen, font, 20, TextAnchor.LowerRight, new Color(1f, 0.9f, 0.8f, 0.4f));
            hint.text = "qualquer tecla para voltar";
            hint.rectTransform.anchorMin = new Vector2(1f, 0f);
            hint.rectTransform.anchorMax = new Vector2(1f, 0f);
            hint.rectTransform.pivot = new Vector2(1f, 0f);
            hint.rectTransform.sizeDelta = new Vector2(500f, 30f);
            hint.rectTransform.anchoredPosition = new Vector2(-40f, 14f);

            Set(canvas.gameObject.AddComponent<MemoryOverlay>(), ("memory", memory), ("group", group),
                ("illustration", illustration), ("narration", narration), ("title", title),
                ("placeholderStamp", stamp.gameObject), ("warmVolume", warm));
        }

        static Canvas MakeCanvas(string name, Camera cam, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            // Na tela da câmera (e não por cima de tudo): entra nas capturas e passa pelo pós-processamento.
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static RectTransform Ui(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static Text Label(string name, Transform parent, Font font, int size, TextAnchor anchor, Color color)
        {
            var text = Ui(name, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
        }

        // ================================================================== Texturas procedurais

        /// <summary>Chapas de metal 2x2 com junta, rebites e desgaste. Tons de cinza: a cor vem do material.</summary>
        static Texture2D PanelTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            var rng = new System.Random(7);
            var tone = new float[4];
            for (int i = 0; i < 4; i++) tone[i] = 0.82f + (float)rng.NextDouble() * 0.18f;
            int half = size / 2;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int px0 = x % half, py0 = y % half;
                int panel = (x / half) + (y / half) * 2;
                float v = tone[panel];
                float u = x / (float)size, w = y / (float)size;
                v *= 0.9f + 0.1f * Fbm(u * 8f, w * 8f, 8, 3);
                // Riscos finos na diagonal.
                v *= 1f - 0.08f * Mathf.Pow(Fbm(u * 60f + w * 6f, w * 3f, 60, 2), 6f);
                // Junta escura com chanfro claro.
                int d = Mathf.Min(Mathf.Min(px0, py0), Mathf.Min(half - 1 - px0, half - 1 - py0));
                if (d < 3) v *= 0.28f;
                else if (d < 6) v *= 1.18f;
                // Rebites nos cantos.
                foreach (int cx in new[] { 14, half - 15 })
                foreach (int cy in new[] { 14, half - 15 })
                {
                    float r = Mathf.Sqrt((px0 - cx) * (px0 - cx) + (py0 - cy) * (py0 - cy));
                    if (r < 4.5f) v *= r < 3f ? 1.3f : 0.5f;
                }
                // Grade de piso em uma das chapas.
                if (panel == 3 && d > 16 && (px0 / 6 + py0 / 6) % 2 == 0 && (px0 % 6 == 0 || py0 % 6 == 0)) v *= 0.55f;
                px[y * size + x] = new Color(v, v, v, 1f);
            }
            tex.SetPixels(px);
            return tex;
        }

        static Texture2D NoiseTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = Fbm(x / (float)size * 4f, y / (float)size * 4f, 4, 4);
                v = Mathf.SmoothStep(0.15f, 0.9f, v);
                px[y * size + x] = new Color(v, v, v, 1f);
            }
            tex.SetPixels(px);
            return tex;
        }

        /// <summary>Faixas horizontais da falha: quase todas transparentes, algumas frias, quentes ou brancas.</summary>
        static Texture2D BandsTexture()
        {
            const int w = 8, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            var rng = new System.Random(3);
            for (int y = 0; y < h;)
            {
                int run = 1 + rng.Next(5);
                double pick = rng.NextDouble();
                Color c = pick < 0.62 ? Color.clear
                    : pick < 0.78 ? new Color(0.35f, 0.9f, 1f, 0.55f)
                    : pick < 0.92 ? new Color(1f, 0.55f, 0.2f, 0.65f)
                    : new Color(1f, 1f, 1f, 0.35f);
                for (int k = 0; k < run && y < h; k++, y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = c;
            }
            tex.SetPixels(px);
            return tex;
        }

        // ---------- Ilustração provisória da memória ----------

        /// <summary>
        /// PLACEHOLDER pintado por código: café da manhã à luz da janela (ela de costas no fogão, duas crianças
        /// à mesa, xícaras com vapor). Quente e borrado de propósito. Trocar pelo Sprite final no MemoryData.
        /// </summary>
        static Sprite CreatePlaceholderIllustration()
        {
            const int W = 1280, H = 720;
            var px = new Color[W * H];
            var window = new Vector2(250f, 470f);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var p = new Vector2(x, y);
                float u = x / (float)W, v = y / (float)H;
                // Parede: gradiente quente, mais claro perto da janela.
                Color c = Color.Lerp(new Color(0.42f, 0.22f, 0.13f), new Color(0.86f, 0.6f, 0.38f), v * 0.7f + 0.15f);
                float glow = Mathf.Exp(-(p - window).sqrMagnitude / (2f * 380f * 380f));
                c = Color.Lerp(c, new Color(1f, 0.86f, 0.62f), glow * 0.75f);
                // Janela com caixilho em cruz e o sol estourado.
                float win = Box(p, window, new Vector2(150f, 175f), 6f);
                if (win > 0f)
                {
                    bool mullion = Mathf.Abs(x - window.x) < 7f || Mathf.Abs(y - window.y) < 7f;
                    var sky = Color.Lerp(new Color(1f, 0.97f, 0.86f), new Color(1f, 0.85f, 0.6f), (y - 300f) / 340f);
                    c = Color.Lerp(c, mullion ? new Color(0.5f, 0.3f, 0.18f) : sky, win);
                }
                // Feixe de luz diagonal da janela até a mesa.
                float beam = Mathf.Clamp01(1f - Mathf.Abs((x - window.x) - (window.y - y) * 0.9f - 40f) / 260f);
                c += new Color(0.25f, 0.17f, 0.08f) * (beam * beam * Mathf.Clamp01((window.y + 120f - y) / 400f));

                // Ela, de costas, no fogão à direita.
                var woman = new Color(0.24f, 0.12f, 0.08f);
                float body = Mathf.Max(Ellipse(p, new Vector2(990f, 380f), new Vector2(105f, 170f), 4f),
                    Ellipse(p, new Vector2(990f, 250f), new Vector2(125f, 120f), 4f));
                float head = Ellipse(p, new Vector2(992f, 585f), new Vector2(54f, 62f), 3f);
                float bun = Ellipse(p, new Vector2(1000f, 650f), new Vector2(30f, 26f), 3f);
                float figure = Mathf.Max(body, Mathf.Max(head, bun));
                c = Color.Lerp(c, woman, figure);
                // Contorno de luz da janela no lado esquerdo dela.
                float rim = Mathf.Max(Ellipse(p, new Vector2(984f, 380f), new Vector2(105f, 170f), 4f),
                    Ellipse(p, new Vector2(985f, 585f), new Vector2(54f, 62f), 3f)) - figure;
                c = Color.Lerp(c, new Color(1f, 0.75f, 0.45f), Mathf.Clamp01(rim) * 0.9f);
                // Vapor da panela.
                float steam = Mathf.Clamp01(1f - Mathf.Abs(x - 1150f - Mathf.Sin(y * 0.03f) * 18f) / 22f)
                              * Mathf.Clamp01((y - 330f) / 80f) * Mathf.Clamp01((560f - y) / 120f);
                c = Color.Lerp(c, new Color(1f, 0.92f, 0.8f), steam * 0.35f);

                // Mesa em primeiro plano.
                float table = Box(p, new Vector2(600f, 120f), new Vector2(680f, 125f), 8f);
                var wood = Color.Lerp(new Color(0.32f, 0.16f, 0.08f), new Color(0.55f, 0.3f, 0.14f),
                    0.5f + 0.5f * Mathf.Sin(x * 0.02f + Fbm(u * 6f, v * 30f, 6, 2) * 6f));
                c = Color.Lerp(c, wood, table);
                float edge = Box(p, new Vector2(600f, 238f), new Vector2(680f, 7f), 3f);
                c = Color.Lerp(c, new Color(0.95f, 0.72f, 0.45f), edge * 0.8f);

                // Duas crianças à mesa (cabeça e ombros), contraluz.
                var kid = new Color(0.2f, 0.1f, 0.07f);
                float k1 = Mathf.Max(Ellipse(p, new Vector2(400f, 330f), new Vector2(46f, 52f), 3f),
                    Ellipse(p, new Vector2(400f, 250f), new Vector2(86f, 50f), 3f));
                float k2 = Mathf.Max(Ellipse(p, new Vector2(640f, 350f), new Vector2(50f, 56f), 3f),
                    Ellipse(p, new Vector2(640f, 262f), new Vector2(94f, 56f), 3f));
                c = Color.Lerp(c, kid, Mathf.Max(k1, k2));
                float kidRim = Mathf.Max(Ellipse(p, new Vector2(393f, 334f), new Vector2(46f, 52f), 3f) - k1,
                    Ellipse(p, new Vector2(633f, 354f), new Vector2(50f, 56f), 3f) - k2);
                c = Color.Lerp(c, new Color(1f, 0.78f, 0.5f), Mathf.Clamp01(kidRim) * 0.85f);

                // Prato com a última fatia, entre as duas, e xícaras com vapor.
                float plate = Ellipse(p, new Vector2(520f, 175f), new Vector2(90f, 22f), 3f);
                c = Color.Lerp(c, new Color(0.96f, 0.9f, 0.8f), plate);
                float toast = Box(p, new Vector2(520f, 186f), new Vector2(34f, 18f), 4f);
                c = Color.Lerp(c, new Color(0.45f, 0.22f, 0.08f), toast);
                foreach (float cx in new[] { 300f, 780f })
                {
                    float cup = Box(p, new Vector2(cx, 175f), new Vector2(26f, 28f), 4f);
                    c = Color.Lerp(c, new Color(0.9f, 0.82f, 0.7f), cup);
                    float vapor = Mathf.Clamp01(1f - Mathf.Abs(x - cx - Mathf.Sin(y * 0.045f + cx) * 12f) / 10f)
                                  * Mathf.Clamp01((y - 205f) / 40f) * Mathf.Clamp01((330f - y) / 90f);
                    c = Color.Lerp(c, new Color(1f, 0.95f, 0.85f), vapor * 0.4f);
                }

                // Pintura: manchas grandes, granulado de papel e vinheta quente.
                float blot = Fbm(u * 5f, v * 3f, 5, 4) - 0.5f;
                c *= 1f + blot * 0.22f;
                c *= 0.94f + 0.06f * Hash(x, y);
                float vig = Mathf.Clamp01(1.25f - ((u - 0.5f) * (u - 0.5f) * 1.6f + (v - 0.5f) * (v - 0.5f) * 2.2f) * 2.4f);
                c = Color.Lerp(new Color(0.12f, 0.05f, 0.02f), c, vig);
                c.a = 1f;
                px[y * W + x] = c;
            }

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            File.WriteAllBytes(PlaceholderPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(PlaceholderPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PlaceholderPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderPath);
        }

        static float Ellipse(Vector2 p, Vector2 center, Vector2 radius, float soft)
        {
            var d = new Vector2((p.x - center.x) / radius.x, (p.y - center.y) / radius.y);
            float dist = (d.magnitude - 1f) * Mathf.Min(radius.x, radius.y);
            return Mathf.Clamp01(0.5f - dist / soft);
        }

        static float Box(Vector2 p, Vector2 center, Vector2 halfSize, float soft)
        {
            float dx = Mathf.Abs(p.x - center.x) - halfSize.x, dy = Mathf.Abs(p.y - center.y) - halfSize.y;
            return Mathf.Clamp01(0.5f - Mathf.Max(dx, dy) / soft);
        }

        static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }

        /// <summary>Ruído de valor fractal periódico (período em células na primeira oitava): emenda sem costura.</summary>
        static float Fbm(float x, float y, int period, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * ValueNoise(x, y, period);
                norm += amp;
                x *= 2f; y *= 2f; period *= 2; amp *= 0.5f;
            }
            return sum / norm;
        }

        static float ValueNoise(float x, float y, int period)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float Corner(int cx, int cy) => Hash(((cx % period) + period) % period, ((cy % period) + period) % period);
            float a = Mathf.Lerp(Corner(x0, y0), Corner(x0 + 1, y0), fx);
            float b = Mathf.Lerp(Corner(x0, y0 + 1), Corner(x0 + 1, y0 + 1), fx);
            return Mathf.Lerp(a, b, fy);
        }

        static Texture2D SaveTexture(Texture2D tex, string name, TextureWrapMode wrap,
            FilterMode filter = FilterMode.Trilinear)
        {
            string path = TextureDir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = wrap;
            importer.filterMode = filter;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = filter != FilterMode.Point;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = MeshDir + "/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ================================================================== Utilidades

        static GameObject Find(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) Debug.LogError("[Etapa2] Objeto não encontrado na cena: " + name);
            return go;
        }

        static void Paint(Transform t, Material material)
        {
            if (t == null)
            {
                Debug.LogError("[Etapa2] Peça não encontrada para pintar com " + material.name);
                return;
            }
            t.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>Peça só visual, sem colisor (não afeta navegação, visão dos inimigos nem física).</summary>
        static GameObject Deco(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = parent.gameObject.layer;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static T LoadOrCreate<T>(string name, System.Action<T> init) where T : ScriptableObject
        {
            string path = DataDir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset; // nunca apaga o que o dono já ajustou
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static T Get<T>(Object target, string name) where T : class
        {
            var prop = new SerializedObject(target).FindProperty(name);
            if (typeof(T) == typeof(Renderer[]))
            {
                var list = new Renderer[prop.arraySize];
                for (int i = 0; i < list.Length; i++) list[i] = (Renderer)prop.GetArrayElementAtIndex(i).objectReferenceValue;
                return list as T;
            }
            return prop.objectReferenceValue as T;
        }

        static void Set(Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var prop = so.FindProperty(name);
                if (prop == null)
                {
                    Debug.LogError("[Etapa2] Campo não encontrado: " + target.GetType().Name + "." + name);
                    continue;
                }
                switch (value)
                {
                    case Object obj: prop.objectReferenceValue = obj; break;
                    case bool b: prop.boolValue = b; break;
                    case int i: prop.intValue = i; break;
                    case float f: prop.floatValue = f; break;
                    case Color c: prop.colorValue = c; break;
                    case Object[] array:
                        prop.arraySize = array.Length;
                        for (int k = 0; k < array.Length; k++)
                            prop.GetArrayElementAtIndex(k).objectReferenceValue = array[k];
                        break;
                    default:
                        Debug.LogError("[Etapa2] Tipo não suportado em " + name);
                        break;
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

        // ================================================================== Verificação em batch

        /// <summary>
        /// Roda em batch (sem -quit): joga a cena de estilo por alguns segundos, força uma falha do filtro e abre e
        /// fecha a memória. Confere zero erros, silhuetas no lugar, a falha disparada e o tempo de jogo de volta ao normal.
        /// </summary>
        public static void SmokeTest()
        {
            bool triggered = false, shown = false, skipped = false;
            bool closedOk = false, sawShowing = false;
            float peak = 0f, start = -1f;
            bool done = false;
            // O próprio roteiro decide quando acabar (tempo de jogo relativo ao início do Play).
            SmokeRunner.Run(ScenePath, "Etapa2", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                if (start < 0f) start = Time.unscaledTime;
                float t = Time.unscaledTime - start;
                var glitch = Object.FindAnyObjectByType<FilterGlitch>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (glitch == null || memory == null)
                {
                    if (t > 2f) { errors.Add("Sem FilterGlitch ou MemoryOverlay na cena"); Finish(errors); }
                    return;
                }
                peak = Mathf.Max(peak, glitch.Current);
                if (!triggered && t > 1f) { triggered = true; glitch.Trigger(1f); }
                if (!shown && t > 2.5f) { shown = true; memory.Show(); }
                if (shown && memory.IsShowing) sawShowing |= Time.timeScale == 0f;
                if (!skipped && t > 4.5f) { skipped = true; memory.Skip(); }
                if (skipped && t > 6.5f && !closedOk) closedOk = !memory.IsShowing && Mathf.Approximately(Time.timeScale, 1f);
                if (t < 7.5f) return;

                if (glitch.Count == 0) errors.Add("O filtro nunca falhou");
                if (peak < 0.5f) errors.Add("Falha fraca demais: pico " + peak.ToString("0.00"));
                if (memory.ShowCount == 0) errors.Add("A memória não abriu");
                if (!sawShowing) errors.Add("A memória não pausou o jogo");
                if (!closedOk) errors.Add("A memória não fechou ou o tempo não voltou ao normal");
                foreach (var enemy in Object.FindObjectsByType<EnemyBrain>())
                {
                    if (enemy.GetComponent<Combatant>().IsDead) continue;
                    if (!enemy.GetComponent<NavMeshAgent>().isOnNavMesh) errors.Add(enemy.name + " fora da NavMesh");
                    var torso = enemy.transform.Find("Corpo").GetComponent<Renderer>();
                    if (torso.sharedMaterial.shader.name != "LastResort/Silhueta") errors.Add(enemy.name + " sem silhueta");
                }
                if (Object.FindAnyObjectByType<PlayerController>() == null) errors.Add("Sem jogador");
                Debug.Log("[Etapa2] Falhas: " + glitch.Count + ", pico " + peak.ToString("0.00")
                          + "; memória aberta " + memory.ShowCount + "x");
                Finish(errors);
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa2] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa2] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        // ================================================================== Capturas

        /// <summary>
        /// Roda em batch (sem -quit): joga a cena de estilo e grava em docs/estilo/ (na raiz do projeto) quatro PNG
        /// 1920x1080: a sala em combate, as sombras de perto, o pico do filtro falhando e a memória ilustrada.
        /// </summary>
        public static void Capturas()
        {
            const int width = 1920, height = 1080;
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, CaptureDir);
            Directory.CreateDirectory(dir);
            RenderTexture rt = null;
            Camera cam = null;
            int step = 0;
            float stepAt = 0f, start = -1f;
            SmokeRunner.Run(ScenePath, "Capturas", int.MaxValue, (frame, errors) =>
            {
                if (start < 0f) start = Time.unscaledTime;
                float t = Time.unscaledTime - start;
                var glitch = Object.FindAnyObjectByType<FilterGlitch>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (cam == null)
                {
                    cam = Object.FindAnyObjectByType<Camera>();
                    rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    // Fica no alvo o tempo todo: a interface na tela da câmera já se ajusta ao tamanho da captura.
                    cam.targetTexture = rt;
                }
                switch (step)
                {
                    case 0 when t > 2.6f && glitch.Current < 0.01f:
                        Shoot(cam, rt, dir, "estilo_01_combate.png");
                        step++;
                        break;
                    case 1:
                        // De perto, nas duas sombras.
                        var keep = (cam.transform.position, cam.orthographicSize);
                        var a = Object.FindAnyObjectByType<ChaserEnemy>().transform.position;
                        var b = Object.FindAnyObjectByType<ShooterEnemy>().transform.position;
                        var focus = (a + b) * 0.5f + Vector3.up;
                        cam.transform.position = focus - cam.transform.forward * 30f;
                        cam.orthographicSize = Mathf.Clamp(Vector3.Distance(a, b) * 0.45f + 2f, 3.5f, 6f);
                        Shoot(cam, rt, dir, "estilo_02_sombras.png");
                        cam.transform.position = keep.position;
                        cam.orthographicSize = keep.orthographicSize;
                        glitch.Trigger(1f);
                        stepAt = t;
                        step++;
                        break;
                    case 2 when glitch.Current > 0.8f || t - stepAt > 0.3f:
                        Shoot(cam, rt, dir, "estilo_03_falha.png");
                        step++;
                        break;
                    case 3 when glitch.Current < 0.01f:
                        memory.Show();
                        stepAt = t;
                        step++;
                        break;
                    case 4 when t - stepAt > 6.2f:
                        Shoot(cam, rt, dir, "estilo_04_memoria.png");
                        cam.targetTexture = null;
                        rt.Release();
                        Debug.Log("[Capturas] Gravadas em " + dir + "; erros: " + errors.Count);
                        foreach (var e in errors) Debug.Log("[Capturas] " + e);
                        EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
                        break;
                }
            }, null);
        }

        static void Shoot(Camera cam, RenderTexture rt, string dir, string file)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[Capturas] " + file);
        }
    }
}
