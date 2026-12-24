using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Core;
using LastResort.Room;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Monta o final novo (D-ARTE-12) por cima do cenário do corredor: 78 cápsulas deitadas em três andares, sete com
    /// gente nítida, o piso cortado e as explosões. Chamado por <see cref="CenaFinal.Montar"/> (<c>-quit</c>), que
    /// regrava o prefab do corredor. Capturas e fumaça em <c>FinalNovo_Provas.cs</c>.
    /// </summary>
    public static partial class FinalNovo
    {
        const string Folder = CenaFinal.Folder;
        const float Tilt = 35f, FirstZ = 7.9f, StepZ = 1.32f, FloorEdge = 3.4f, Half = 9.3f;

        static readonly string[] Adults = { "Adulto1", "Adulto2", "Adulto3" };
        static readonly string[] Looks = { "Adulto1_Escuro", "Adulto1_Grisalho", "Adulto2_Escuro", "Adulto2_Loira", "Adulto2_Morena", "Adulto3_Claro", "Adulto3_Negro" };

        /// <summary>Coluna e aparência das sete nítidas, todas no andar de baixo.</summary>
        static readonly (bool front, int column, string look)[] Near =
        {
            (false, 4, "Adulto1_Escuro"), (false, 5, "Adulto2_Escuro"), (false, 7, "Adulto3_Negro"), (false, 9, "Adulto3_Claro"),
            (true, 2, "Adulto1_Grisalho"), (true, 4, "Adulto2_Morena"), (true, 5, "Adulto2_Loira"),
        };

        // ================================================================== Importação
        internal static void BringAll()
        {
            foreach (string model in Adults.Concat(new[] { "Deitada", "Estante", "Esposa_Queda" })) CenaFinal.Bring("final/fbx/" + model + ".fbx");
            foreach (string look in Looks) CenaFinal.Bring("final/tex/" + look + ".png");
            foreach (string piece in new[] { "Deitada_Cor", "Deitada_Leito_Cor", "Estante_Guarda_Cor", "Estante_Poste_Cor", "Estante_Saia_Cor", "Estante_Vao_Cor", "Vulto_0", "Vulto_1", "Vulto_2" })
                CenaFinal.Bring("final/tex/" + piece + ".png");
            SoftDot(Folder + "/Fumaca_Final.png");
        }

        /// <summary>Bola macia para fogo e fumaça, com a borda irregular.</summary>
        static void SoftDot(string path)
        {
            if (File.Exists(path)) return;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float noise = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.6f + Mathf.PerlinNoise(x * 0.15f + 9f, y * 0.15f) * 0.4f;
                    float alpha = Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * 1.6f) * Mathf.Lerp(0.45f, 1f, noise);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha * (3f - 2f * alpha)));
                }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static Dictionary<string, (Mesh mesh, Vector3 at, Quaternion turn, Vector3 scale)> Pieces(string name)
        {
            string path = Folder + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = importer.addCollider = false;
            importer.SaveAndReimport();
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path).transform;
            return root.GetComponentsInChildren<MeshFilter>().ToDictionary(f => f.name, f => (f.sharedMesh,
                root.InverseTransformPoint(f.transform.position), Quaternion.Inverse(root.rotation) * f.transform.rotation, f.transform.lossyScale));
        }

        // ================================================================== Materiais
        static Material Paint(string name, Color linear, float smoothness, string texture = null)
        {
            var material = CenaFinal.Lit(name, texture, smoothness);
            material.SetColor("_BaseColor", linear.gamma);
            return material;
        }

        static Material Shine(string name, Color glow, string texture = null, float smoothness = 0.3f) =>
            CenaFinal.Glow(name, texture, glow, texture, smoothness);

        static string Png(string name) => Folder + "/" + name + ".png";

        // ================================================================== Montagem
        internal static void Build(Transform t, Material floor)
        {
            var old = t.Find("Final novo");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var root = CenaFinal.Holder(t, "Final novo", Vector3.zero, 0f);
            var shelves = root.gameObject.AddComponent<FinalShelves>();
            root.gameObject.SetActive(false);

            var pod = Pieces("Deitada");
            var shelf = Pieces("Estante");
            foreach (string adult in Adults) CenaFinal.ImportKid(adult);

            var body = CenaFinal.Lit("Deitada_Corpo", Png("Deitada_Cor"), 0.3f);
            var bed = CenaFinal.Lit("Deitada_Leito", Png("Deitada_Leito_Cor"), 0.15f);
            var frozen = Paint("Deitada_Congelada", new Color(0.2f, 0.32f, 0.42f), 0.5f);
            var clear = CenaFinal.Clear("Deitada_Clara", null, 0.92f, 3000);
            clear.SetColor("_BaseColor", WithAlpha(new Color(0.75f, 0.62f, 0.55f).gamma, 0.1f));
            var deadLid = Paint("Deitada_Apagada", new Color(0.012f, 0.011f, 0.014f), 0.84f);
            var dull = Enumerable.Range(0, 3).Select(k =>
            {
                var material = Shine("Deitada_Fosca" + k, Color.white * 0.38f, Png("Vulto_" + k), 0.58f);
                material.SetColor("_BaseColor", new Color(0.5f, 0.385f, 0.325f).gamma);
                return material;
            }).ToArray();
            var lightOn = Shine("Deitada_Luz", new Color(1f, 0.46f, 0.1f) * 4f);
            lightOn.SetColor("_BaseColor", Color.black);
            var deadLight = Paint("Deitada_LuzMorta", new Color(0.1f, 0.075f, 0.06f), 0.2f);
            var rack = new[] { "Vao", "Guarda", "Poste", "Saia" }.ToDictionary(n => "Estante_" + n, n => CenaFinal.Lit("Estante_" + n, Png("Estante_" + n + "_Cor"), 0.2f));

            Renderer Piece(Dictionary<string, (Mesh mesh, Vector3 at, Quaternion turn, Vector3 scale)> from, string name, Transform parent, Material material, Vector3 offset = default)
            {
                var (mesh, at, turn, scale) = from[name];
                var piece = new GameObject(name);
                piece.transform.SetParent(parent, false);
                piece.transform.SetLocalPositionAndRotation(at + offset, turn);
                piece.transform.localScale = scale;
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = Enumerable.Repeat(material, mesh.subMeshCount).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return renderer;
            }

            var pods = new List<FinalShelves.Pod>();
            var lights = new List<FinalShelves.ShelfLight>();
            var random = new System.Random(7);
            foreach (bool front in new[] { false, true })
                for (int tier = 0; tier < 3; tier++)
                    for (int i = 0; i < FinalTimeline.Columns; i++)
                    {
                        Vector2 foot = FinalMock.Foot(front, tier, Tilt);
                        var at = new Vector3(foot.x, foot.y, FirstZ - StepZ * i);
                        string look = tier == 0 ? Near.FirstOrDefault(n => n.front == front && n.column == i).look : null;
                        bool near = look != null, dead = random.NextDouble() < 0.14 && !near;

                        var frame = CenaFinal.Holder(root, $"Estante {(front ? "frente" : "fundo")} {tier} {i}", at, 90f); // a peça cresce em +z: a cabeça vai para +x
                        Piece(shelf, "Estante_Vao", frame, rack["Estante_Vao"]);
                        Piece(shelf, "Estante_Guarda", frame, rack["Estante_Guarda"]);
                        if (!front && tier == 0) Piece(shelf, "Estante_Saia", frame, rack["Estante_Saia"]);
                        if (i % 3 == 1)
                        {
                            var side = new Vector3(StepZ / 2f, 0f, 0f);
                            Piece(shelf, "Estante_Poste", frame, rack["Estante_Poste"], side);
                            lights.Add(new FinalShelves.ShelfLight { column = i, renderer = Piece(shelf, "Estante_Luz", frame, lightOn, side) });
                        }

                        var holder = CenaFinal.Holder(root, $"Deitada {(front ? "frente" : "fundo")} {tier} {i}", at, 0f);
                        holder.localRotation = Quaternion.Euler(0f, 0f, Tilt) * Quaternion.Euler(0f, 90f, 0f);
                        Piece(pod, "Deitada_Corpo", holder, body);
                        var item = new FinalShelves.Pod
                        {
                            column = i, tier = tier, front = front, near = near, dead = dead, shade = random.Next(3),
                            lid = Piece(pod, "Deitada_Tampa", holder, frozen), light = Piece(pod, "Deitada_Luz", holder, lightOn),
                        };
                        if (near)
                        {
                            var inside = CenaFinal.Holder(holder, "Dentro", Vector3.zero, 0f);
                            Piece(pod, "Deitada_Leito", inside, bed);
                            Sleeper(look, CenaFinal.Holder(inside, "Pessoa", Vector3.zero, 180f)); // o FBX de gente cresce em -z
                            item.inside = inside.gameObject;
                            item.lamp = CenaFinal.Point(inside, "Luz de dentro", new Vector3(0f, 1.1f, 1.4f), 2.2f, Amber, Amber, 0f, 0f).light;
                            inside.gameObject.SetActive(false);
                        }
                        pods.Add(item);
                    }

            Floor(root, floor);
            var fires = Fires(root);
            var hole = Hole(root);
            Etapa3.Set(shelves, ("frozen", frozen), ("clear", clear), ("deadLid", deadLid), ("deadLight", deadLight), ("lightOn", lightOn),
                ("hole", hole), ("boy", t.Find("Capsula (Menino)")), ("boyPlace", new Vector3(-2.1f, 0f, 3.1f)));
            Save(shelves, pods, lights, fires, dull);
        }

        static readonly Color Amber = new Color(1f, 0.62f, 0.3f);

        static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }

        static void Sleeper(string look, Transform parent)
        {
            string model = look.Split('_')[0];
            var material = ArteA1.PersonMaterial(Folder + "/" + look + ".mat", Png(look), false);
            material.SetFloat("_Filtro", 0f); // sempre gente: só existe depois da queda
            var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + model + ".fbx"), parent);
            CenaFinal.Unscaled(body, AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "/" + model + ".controller"));
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.sharedMaterials = skin.sharedMaterials.Select(_ => material).ToArray();
                skin.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void Save(FinalShelves shelves, List<FinalShelves.Pod> pods, List<FinalShelves.ShelfLight> lights, List<FinalShelves.Fire> fires, Material[] dull)
        {
            var data = new SerializedObject(shelves);
            Fill(data, "pods", pods, (cell, pod) =>
            {
                cell("column").intValue = pod.column;
                cell("tier").intValue = pod.tier;
                cell("shade").intValue = pod.shade;
                cell("front").boolValue = pod.front;
                cell("near").boolValue = pod.near;
                cell("dead").boolValue = pod.dead;
                cell("lid").objectReferenceValue = pod.lid;
                cell("light").objectReferenceValue = pod.light;
                cell("inside").objectReferenceValue = pod.inside;
                cell("lamp").objectReferenceValue = pod.lamp;
            });
            Fill(data, "shelfLights", lights, (cell, item) =>
            {
                cell("column").intValue = item.column;
                cell("renderer").objectReferenceValue = item.renderer;
            });
            Fill(data, "fires", fires, (cell, fire) =>
            {
                var lamps = cell("lights");
                lamps.arraySize = fire.lights.Length;
                for (int i = 0; i < fire.lights.Length; i++) lamps.GetArrayElementAtIndex(i).objectReferenceValue = fire.lights[i];
                cell("power").floatValue = fire.power;
                var list = cell("particles");
                list.arraySize = fire.particles.Length;
                for (int i = 0; i < fire.particles.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = fire.particles[i];
            });
            var shades = data.FindProperty("dull");
            shades.arraySize = dull.Length;
            for (int i = 0; i < dull.Length; i++) shades.GetArrayElementAtIndex(i).objectReferenceValue = dull[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Fill<T>(SerializedObject data, string field, List<T> items, Action<Func<string, SerializedProperty>, T> write)
        {
            var list = data.FindProperty(field);
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                write(name => element.FindPropertyRelative(name), items[i]);
            }
        }

        static T Asset<T>(string file, Func<T> create) where T : UnityEngine.Object
        {
            string path = Folder + "/" + file;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ================================================================== Piso
        /// <summary>O mesmo piso, só até a beira: dos dois lados abre o vão das fileiras. Sem colisor (o do corredor segue valendo).</summary>
        static void Floor(Transform root, Material floor)
        {
            const float repeat = 6f, from = (Half - FloorEdge) / (Half * 2f) * repeat;
            var mesh = Asset("PisoCortado.asset", () => new Mesh());
            mesh.Clear();
            mesh.vertices = new[] { new Vector3(-FloorEdge, 0f, -Half), new Vector3(-FloorEdge, 0f, Half), new Vector3(FloorEdge, 0f, Half), new Vector3(FloorEdge, 0f, -Half) };
            mesh.uv = new[] { new Vector2(from, 0f), new Vector2(from, repeat), new Vector2(repeat - from, repeat), new Vector2(repeat - from, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var top = new GameObject("Piso cortado", typeof(MeshFilter), typeof(MeshRenderer));
            top.transform.SetParent(root, false);
            top.GetComponent<MeshFilter>().sharedMesh = mesh;
            top.GetComponent<MeshRenderer>().sharedMaterial = floor;

            var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(edge.GetComponent<Collider>());
            edge.name = "Beira do piso";
            edge.transform.SetParent(root, false);
            edge.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            edge.transform.localScale = new Vector3(FloorEdge * 2f, 0.38f, Half * 2f);
            edge.GetComponent<Renderer>().sharedMaterial = Paint("Final_Beira", new Color(0.03f, 0.032f, 0.038f), 0.25f);
        }

        // ================================================================== Explosões
        /// <summary>
        /// Uma linha por explosão de <see cref="FinalTimeline.Blasts"/>: cada uma estoura dos dois lados da sala, das
        /// pontas para o centro, dentro do quadro da câmera do final e longe da esposa e das crianças.
        /// </summary>
        static readonly (float power, float size, Vector3 back, Vector3 front)[] FirePlaces =
        {
            (0f, 0f, Vector3.zero, Vector3.zero), // a primeira é longe: só tremor
            (220f, 0.8f, new Vector3(5.4f, 2.6f, -3.9f), new Vector3(-5.6f, 1f, 7.4f)),
            (240f, 0.95f, new Vector3(5.2f, 2f, 7.4f), new Vector3(-5f, 0.8f, -4.2f)),
            (250f, 1.1f, new Vector3(5.8f, 3.6f, -2.2f), new Vector3(-5.2f, 1.4f, 5.2f)),
            (260f, 1.2f, new Vector3(5.4f, 2f, 5.4f), new Vector3(-5f, 1f, -2.6f)),
            (300f, 1.5f, new Vector3(5.8f, 3.4f, 1f), new Vector3(-6.4f, 1.6f, 1.8f)),
        };

        static readonly Color FireLight = new Color(1f, 0.5f, 0.18f);

        static List<FinalShelves.Fire> Fires(Transform root)
        {
            var fire = Cloud("Final_Fogo", true);
            var smoke = Cloud("Final_Fumaca", false);
            var fires = new List<FinalShelves.Fire>();
            for (int i = 0; i < FinalTimeline.Blasts.Length; i++)
            {
                var (power, size, back, front) = FirePlaces[i];
                var lights = new List<Light>();
                var particles = new List<ParticleSystem>();
                if (power > 0f)
                    foreach (var at in new[] { back, front })
                    {
                        var holder = CenaFinal.Holder(root, "Explosao " + i + (at == back ? " tras" : " frente"), at, 0f);
                        // Para dentro da sala e acima do fogo: o clarão pega o chão e as caixas em volta.
                        var inward = new Vector3(-1.3f * Mathf.Sign(at.x), 1.4f, 0f);
                        lights.Add(CenaFinal.Point(holder, "Luz", inward, 16f, FireLight, FireLight, 0f, 0f).light);
                        particles.Add(Puff(holder, "Fumaca", smoke, size, 14, 8f, 2.8f, 1.5f, new Color(0.32f, 0.20f, 0.14f, 0.55f), new Color(0.12f, 0.11f, 0.12f, 0f)));
                        particles.Add(Puff(holder, "Fogo", fire, size, 24, 16f, 0.95f, 2.6f, new Color(1f, 0.62f, 0.25f, 0.9f), new Color(0.7f, 0.12f, 0.02f, 0f)));
                        particles.Add(Embers(holder, fire, size));
                    }
                fires.Add(new FinalShelves.Fire { lights = lights.ToArray(), power = power, particles = particles.ToArray() });
            }
            return fires;
        }

        /// <summary>As brasas que sobem do estouro e caem devagar.</summary>
        static ParticleSystem Embers(Transform parent, Material material, float size)
        {
            var embers = Puff(parent, "Brasas", material, size, 40, 9f, 2.6f, 4.2f, new Color(1f, 0.7f, 0.3f, 1f), new Color(1f, 0.2f, 0.04f, 0f));
            var main = embers.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.gravityModifier = 0.25f;
            return embers;
        }

        static Material Cloud(string name, bool add)
        {
            var material = Asset(name + ".mat", () => new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")));
            material.SetTexture("_BaseMap", CenaFinal.Tex(Png("Fumaca_Final")));
            material.SetColor("_BaseColor", add ? new Color(2.2f, 2.2f, 2.2f, 1f) : Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", add ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = add ? 3110 : 3100;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Um estouro e mais uns segundos de resto, em tempo real: o jogo está parado quando isto toca.</summary>
        static ParticleSystem Puff(Transform parent, string name, Material material, float size, int burst, float rate, float life, float speed, Color from, Color to)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.useUnscaledTime = true;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f * size, speed * size);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f * size, 1.7f * size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;
            var emission = particles.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(rate, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.45f));
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.5f * size;
            var grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1.5f));
            var color = particles.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(from.a, 0.12f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        // ================================================================== Rombo
        /// <summary>O casco aberto no alto da parede de trás: escuro com estrelas e a beira em brasa.</summary>
        static GameObject Hole(Transform root)
        {
            const int sides = 17;
            var random = new System.Random(11);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            var at = new List<Vector3> { Vector3.zero };
            var space = new List<int>();
            var ember = new List<int>();
            var stars = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides, radius = Range(0.72f, 1.15f);
                var way = new Vector3(0f, Mathf.Sin(angle) * 1.1f, Mathf.Cos(angle) * 1.7f);
                at.Add(way * radius);
                at.Add(way * (radius + Range(0.04f, 0.13f)));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = 1 + i * 2, b = 1 + (i + 1) % sides * 2;
                space.AddRange(new[] { 0, a, b });
                ember.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
            for (int i = 0; i < 42; i++)
            {
                float angle = Range(0f, Mathf.PI * 2f), radius = Mathf.Sqrt(Range(0f, 0.45f)), size = Range(0.012f, 0.03f);
                var center = new Vector3(-0.02f, Mathf.Sin(angle) * 1.1f * radius, Mathf.Cos(angle) * 1.7f * radius);
                int first = at.Count;
                at.AddRange(new[] { center + new Vector3(0f, -size, -size), center + new Vector3(0f, -size, size), center + new Vector3(0f, size, size), center + new Vector3(0f, size, -size) });
                stars.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            var mesh = Asset("Rombo.asset", () => new Mesh());
            mesh.Clear();
            mesh.SetVertices(at);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(space, 0);
            mesh.SetTriangles(ember, 1);
            mesh.SetTriangles(stars, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var hole = new GameObject("Rombo no casco", typeof(MeshFilter), typeof(MeshRenderer));
            hole.transform.SetParent(root, false);
            hole.transform.localPosition = new Vector3(8.9f, 6.4f, 6f);
            hole.GetComponent<MeshFilter>().sharedMesh = mesh;
            hole.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                Bare("Rombo_Espaco", new Color(0.006f, 0.008f, 0.016f)), Bare("Rombo_Brasa", new Color(3.2f, 0.9f, 0.18f)), Bare("Rombo_Estrelas", new Color(1.6f, 1.8f, 2.2f)),
            };
            hole.SetActive(false);
            return hole;
        }

        static Material Bare(string name, Color color)
        {
            var material = Asset(name + ".mat", () => new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Cull", 0f);
            material.doubleSidedGI = true;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
