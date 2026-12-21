using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Peças de cenário por código (primitivas e materiais do projeto), reaproveitáveis entre setores: a 4.5 usa beliches,
    /// divisórias, mesas, canteiros e tubulação; as peças de criogenia e núcleo (4.8) estão em <c>PropKitCryo.cs</c>. Tudo é só visual
    /// (sem colisor); o colisor é do bloco da sala, que a peça veste.
    /// </summary>
    internal sealed partial class PropKit
    {
        public Material frame, mattress, blanket, panel, wood, planter, soil, leaf, leafLight, growLight, pipe, window, locker, lockerDoor;
        public Material mug, bag, shoe, toy, cloth;

        const string Lit = "Universal Render Pipeline/Lit", Unlit = "Universal Render Pipeline/Unlit";

        public static PropKit Habitat(string dir)
        {
            Etapa3.EnsureFolder(dir);
            return new PropKit
            {
                frame = Mat(dir, "Estrutura", Lit, new Color(0.2f, 0.19f, 0.17f), 0.4f, 0.35f),
                mattress = Mat(dir, "Colchao", Lit, new Color(0.62f, 0.57f, 0.46f), 0f, 0.1f),
                blanket = Mat(dir, "Cobertor", Lit, new Color(0.5f, 0.43f, 0.24f), 0f, 0.1f),
                panel = Mat(dir, "Divisoria", Lit, new Color(0.4f, 0.38f, 0.32f), 0.1f, 0.25f),
                wood = Mat(dir, "Mesa", Lit, new Color(0.34f, 0.26f, 0.19f), 0f, 0.2f),
                planter = Mat(dir, "Canteiro", Lit, new Color(0.22f, 0.28f, 0.26f), 0.2f, 0.3f),
                soil = Mat(dir, "Terra", Lit, new Color(0.08f, 0.06f, 0.045f), 0f, 0.05f),
                leaf = Mat(dir, "Folha", Lit, new Color(0.14f, 0.42f, 0.17f), 0f, 0.3f),
                leafLight = Mat(dir, "FolhaClara", Lit, new Color(0.34f, 0.52f, 0.14f), 0f, 0.3f),
                growLight = Mat(dir, "LuzDeCultivo", Unlit, new Color(0.9f, 1.4f, 0.45f), 0f, 0f),
                pipe = Mat(dir, "Tubulacao", Lit, new Color(0.3f, 0.32f, 0.3f), 0.7f, 0.5f),
                window = Mat(dir, "JanelaCabine", Unlit, new Color(1.3f, 0.95f, 0.5f), 0f, 0f),
                locker = Mat(dir, "Armario", Lit, new Color(0.3f, 0.34f, 0.36f), 0.3f, 0.3f),
                lockerDoor = Mat(dir, "ArmarioPorta", Lit, new Color(0.08f, 0.09f, 0.1f), 0f, 0.1f),
                // 4.6: objetos humanos do chão em material sem luz e de cor clara e fosca, para não sumirem no escuro (e sem brilho de item de pegar).
                mug = Mat(dir, "Caneca", Unlit, new Color(0.82f, 0.8f, 0.72f), 0f, 0f),
                bag = Mat(dir, "Mochila", Unlit, new Color(0.45f, 0.62f, 0.52f), 0f, 0f),
                shoe = Mat(dir, "Sapato", Unlit, new Color(0.78f, 0.76f, 0.72f), 0f, 0f),
                toy = Mat(dir, "Brinquedo", Unlit, new Color(0.82f, 0.74f, 0.58f), 0f, 0f),
                cloth = Mat(dir, "Roupa", Unlit, new Color(0.64f, 0.68f, 0.76f), 0f, 0f),
            };
        }

        static Material Mat(string dir, string name, string shaderName, Color color, float metallic, float smoothness)
        {
            string path = dir + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Material do bloco (o colisor) para cada tipo de peça.</summary>
        public Material BaseOf(string kind) => kind switch
        {
            "bunk" => frame, "partition" => panel, "table" => wood, "bench" => frame, "planter" => planter, "column" => planter,
            "locker" => locker, "tank" => pipe, "core" => coreBody, _ => frame,
        };

        /// <summary>Veste um bloco: <paramref name="center"/> é o centro no chão (y = 0) e <paramref name="size"/> o tamanho do colisor.</summary>
        public void Dress(Transform root, string kind, Vector3 center, Vector3 size, Renderer block, int seed)
        {
            if (block != null) { block.sharedMaterial = BaseOf(kind); if (kind == "column" || kind == "core") block.enabled = false; }
            switch (kind)
            {
                case "bunk": Bunk(root, center, size); break;
                case "partition": Partition(root, center, size); break;
                case "table": Table(root, center, size, wood); break;
                case "bench": Table(root, center, size, frame); break;
                case "planter": Planter(root, center, size, seed); break;
                case "column": Column(root, center, size, seed); break;
                case "locker": Locker(root, center, size); break;
                case "tank": Tank(root, center, size); break;
                case "pod": Pods(root, center, size); break;
                case "upright": Upright(root, center, size); break;
                case "core": Core(root, center, size); break;
                case "conduit": Conduit(root, center, size); break;
            }
        }

        static void D(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, float yaw = 0f)
        {
            Etapa3.Deco(type, name, parent, pos, scale, mat);
            if (yaw != 0f) parent.GetChild(parent.childCount - 1).localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void Bunk(Transform r, Vector3 c, Vector3 s)
        {
            bool alongX = s.x >= s.z;
            Vector3 slab(float w) => alongX ? new Vector3(s.x + 0.1f, w, s.z + 0.1f) : new Vector3(s.x + 0.1f, w, s.z + 0.1f);
            D(PrimitiveType.Cube, "Colchão baixo", r, c + Vector3.up * 0.5f, slab(0.16f), mattress);
            D(PrimitiveType.Cube, "Colchão alto", r, c + Vector3.up * (s.y + 0.04f), slab(0.14f), blanket);
            float len = alongX ? s.x : s.z, wid = alongX ? s.z : s.x;
            var pillow = alongX ? new Vector3(0.5f, 0.14f, wid * 0.7f) : new Vector3(wid * 0.7f, 0.14f, 0.5f);
            var offset = alongX ? new Vector3(-len * 0.5f + 0.42f, 0f, 0f) : new Vector3(0f, 0f, -len * 0.5f + 0.42f);
            D(PrimitiveType.Cube, "Travesseiro", r, c + offset + Vector3.up * (s.y + 0.14f), pillow, mattress);
            // Escada na lateral: duas hastes e degraus. Cama encostada na parede leste: do lado de dentro.
            bool againstWall = !alongX && c.x + s.x * 0.5f > 8.8f;
            var side = alongX ? new Vector3(0f, 0f, s.z * 0.5f + 0.07f) : new Vector3((againstWall ? -1f : 1f) * (s.x * 0.5f + 0.07f), 0f, 0f);
            D(PrimitiveType.Cube, "Escada", r, c + side + Vector3.up * (s.y * 0.5f), alongX ? new Vector3(0.5f, s.y, 0.05f) : new Vector3(0.05f, s.y, 0.5f), frame);
        }

        void Partition(Transform r, Vector3 c, Vector3 s)
        {
            bool alongX = s.x >= s.z;
            var rail = new Vector3(s.x + 0.06f, 0.08f, s.z + 0.06f);
            D(PrimitiveType.Cube, "Travessa", r, c + Vector3.up * (s.y + 0.04f), rail, frame);
            D(PrimitiveType.Cube, "Base", r, c + Vector3.up * 0.06f, new Vector3(s.x + 0.06f, 0.12f, s.z + 0.06f), frame);
            float len = alongX ? s.x : s.z;
            int slits = Mathf.Max(1, Mathf.FloorToInt(len / 1.4f));
            for (int i = 0; i < slits; i++)
            {
                float t = (i + 0.5f) / slits * len - len * 0.5f;
                foreach (float face in new[] { -1f, 1f })
                {
                    var pos = alongX ? new Vector3(t, 0f, face * (s.z * 0.5f + 0.012f)) : new Vector3(face * (s.x * 0.5f + 0.012f), 0f, t);
                    var scale = alongX ? new Vector3(0.7f, 0.22f, 0.02f) : new Vector3(0.02f, 0.22f, 0.7f);
                    D(PrimitiveType.Cube, "Vigia", r, c + pos + Vector3.up * (s.y * 0.68f), scale, window);
                }
            }
        }

        void Table(Transform r, Vector3 c, Vector3 s, Material top)
        {
            D(PrimitiveType.Cube, "Tampo", r, c + Vector3.up * (s.y + 0.04f), new Vector3(s.x + 0.16f, 0.08f, s.z + 0.16f), top);
        }

        void Planter(Transform r, Vector3 c, Vector3 s, int seed)
        {
            bool alongX = s.x >= s.z;
            D(PrimitiveType.Cube, "Terra", r, c + Vector3.up * (s.y + 0.03f), new Vector3(s.x - 0.16f, 0.06f, s.z - 0.16f), soil);
            float len = alongX ? s.x : s.z, wid = alongX ? s.z : s.x;
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.62f)), rows = wid > 1.1f ? 2 : 1;
            var rng = new System.Random(seed);
            for (int row = 0; row < rows; row++)
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n * (len - 0.4f) - (len - 0.4f) * 0.5f;
                    float w = rows == 1 ? 0f : (row - 0.5f) * wid * 0.45f;
                    float jitter = (float)(rng.NextDouble() - 0.5) * 0.12f;
                    var offset = alongX ? new Vector3(t, 0f, w + jitter) : new Vector3(w + jitter, 0f, t);
                    float size = 0.34f + (float)rng.NextDouble() * 0.2f;
                    var mat = rng.Next(3) == 0 ? leafLight : leaf;
                    D(PrimitiveType.Sphere, "Planta", r, c + offset + Vector3.up * (s.y + 0.06f + size * 0.4f), new Vector3(size, size * 1.2f, size), mat);
                }
            // Luz de cultivo: barra sobre dois postes finos, acima da cabeça da câmera isométrica sem tapar o chão.
            float h = s.y + 1.25f;
            var bar = alongX ? new Vector3(s.x * 0.96f, 0.07f, 0.2f) : new Vector3(0.2f, 0.07f, s.z * 0.96f);
            D(PrimitiveType.Cube, "Luz de cultivo", r, c + Vector3.up * h, bar, growLight);
            foreach (float end in new[] { -1f, 1f })
            {
                var pos = alongX ? new Vector3(end * (s.x * 0.5f - 0.1f), 0f, 0f) : new Vector3(0f, 0f, end * (s.z * 0.5f - 0.1f));
                D(PrimitiveType.Cylinder, "Poste", r, c + pos + Vector3.up * (s.y + (h - s.y) * 0.5f), new Vector3(0.05f, (h - s.y) * 0.5f, 0.05f), frame);
            }
        }

        void Column(Transform r, Vector3 c, Vector3 s, int seed)
        {
            D(PrimitiveType.Cylinder, "Tubo", r, c + Vector3.up * (s.y * 0.5f), new Vector3(s.x, s.y * 0.5f, s.z), pipe);
            D(PrimitiveType.Cylinder, "Flange baixa", r, c + Vector3.up * 0.1f, new Vector3(s.x + 0.14f, 0.1f, s.z + 0.14f), frame);
            D(PrimitiveType.Cylinder, "Flange alta", r, c + Vector3.up * (s.y - 0.1f), new Vector3(s.x + 0.14f, 0.1f, s.z + 0.14f), frame);
            D(PrimitiveType.Cube, "Luz do tubo", r, c + new Vector3(0f, s.y * 0.6f, -s.z * 0.5f - 0.005f), new Vector3(0.12f, 0.5f, 0.03f), growLight);
        }

        void Locker(Transform r, Vector3 c, Vector3 s)
        {
            bool alongX = s.x >= s.z;
            float len = alongX ? s.x : s.z;
            int doors = Mathf.Max(1, Mathf.RoundToInt(len / 0.6f));
            for (int i = 0; i < doors; i++)
                foreach (float face in new[] { -1f, 1f })
                {
                    float t = (i + 0.5f) / doors * len - len * 0.5f;
                    var pos = alongX ? new Vector3(t, 0f, face * (s.z * 0.5f + 0.01f)) : new Vector3(face * (s.x * 0.5f + 0.01f), 0f, t);
                    var scale = alongX ? new Vector3(0.04f, s.y * 0.9f, 0.02f) : new Vector3(0.02f, s.y * 0.9f, 0.04f);
                    D(PrimitiveType.Cube, "Fresta", r, c + pos + Vector3.up * (s.y * 0.5f), scale, lockerDoor);
                }
        }

        void Tank(Transform r, Vector3 c, Vector3 s)
        {
            D(PrimitiveType.Cube, "Cinta", r, c + Vector3.up * (s.y + 0.03f), new Vector3(s.x + 0.1f, 0.06f, s.z + 0.1f), frame);
            D(PrimitiveType.Cube, "Mostrador", r, c + new Vector3(0f, s.y * 0.62f, -s.z * 0.5f - 0.01f), new Vector3(s.x * 0.5f, 0.16f, 0.02f), growLight);
            D(PrimitiveType.Cube, "Mostrador", r, c + new Vector3(0f, s.y * 0.62f, s.z * 0.5f + 0.01f), new Vector3(s.x * 0.5f, 0.16f, 0.02f), growLight);
            D(PrimitiveType.Cylinder, "Cano de ligação", r, c + new Vector3(s.x * 0.3f, s.y + 0.35f, 0f), new Vector3(0.14f, 0.35f, 0.14f), pipe);
        }

        /// <summary>Objetos humanos soltos no chão: pistas pequenas e baixas, sem colisão e sem texto.</summary>
        public void Item(Transform r, string kind, Vector3 pos, float yaw)
        {
            var p = new GameObject("Objeto " + kind).transform;
            p.SetParent(r, false);
            p.localPosition = pos;
            p.localRotation = Quaternion.Euler(0f, yaw, 0f);
            switch (kind)
            {
                case "mug":
                    D(PrimitiveType.Cylinder, "Caneca", p, new Vector3(0f, 0.07f, 0f), new Vector3(0.14f, 0.07f, 0.14f), mug);
                    D(PrimitiveType.Cube, "Alça", p, new Vector3(0.09f, 0.07f, 0f), new Vector3(0.05f, 0.08f, 0.02f), mug);
                    break;
                case "bag":
                    D(PrimitiveType.Cube, "Mochila", p, new Vector3(0f, 0.16f, 0f), new Vector3(0.42f, 0.32f, 0.26f), bag);
                    D(PrimitiveType.Cube, "Bolso", p, new Vector3(0f, 0.12f, 0.14f), new Vector3(0.3f, 0.16f, 0.05f), frame);
                    break;
                case "shoe":
                    D(PrimitiveType.Cube, "Sapato", p, new Vector3(0f, 0.05f, 0f), new Vector3(0.12f, 0.1f, 0.3f), shoe);
                    D(PrimitiveType.Cube, "Sapato", p, new Vector3(0.2f, 0.05f, 0.08f), new Vector3(0.12f, 0.1f, 0.3f), shoe, 35f);
                    break;
                case "toy":
                    D(PrimitiveType.Cube, "Bloco de brinquedo", p, new Vector3(0f, 0.07f, 0f), new Vector3(0.14f, 0.14f, 0.14f), toy, 20f);
                    D(PrimitiveType.Sphere, "Bola", p, new Vector3(0.22f, 0.07f, 0.05f), new Vector3(0.14f, 0.14f, 0.14f), blanket);
                    break;
                case "cloth":
                    D(PrimitiveType.Cube, "Roupa", p, new Vector3(0f, 0.025f, 0f), new Vector3(0.5f, 0.05f, 0.34f), cloth, 12f);
                    break;
            }
            foreach (var renderer in p.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
