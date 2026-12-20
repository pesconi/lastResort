using LastResort.Core;
using LastResort.Data;
using LastResort.Room;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.8: as 12 salas do setor 3 (criogenia e núcleo da nave): entrada, 10 salas de combate e a arena do chefão.
    /// Mesmo molde da 4.5; as peças são as de <see cref="PropKit.Cryo"/> e a luz é violeta fria. As salas não têm ponto de
    /// Atirador (o setor não os usa), têm vãos abertos para o salto do Guarda, faixas retas para o Aríete e vários pontos de
    /// Perseguidor, que os Civis e o Guarda ocupam. Só números de sala: os de inimigos, ondas e chefão não mudam.
    /// </summary>
    public static class Etapa4_8
    {
        internal const string MaterialDir = "Assets/_Project/Materiais/Setor3";

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        /// <summary>Bloco com tipo de peça: posição do centro no chão e tamanho do colisor.</summary>
        static (string kind, Vector3 pos, Vector3 size) B(string kind, float x, float z, float sx, float sy, float sz) => (kind, V(x, z), new Vector3(sx, sy, sz));

        static (string kind, Vector3 pos, Vector3 size) Pod(float x, float z, float sx, float sz) => B("pod", x, z, sx, 0.7f, sz);
        static (string kind, Vector3 pos, Vector3 size) Standing(float x, float z) => B("upright", x, z, 1.2f, 2.2f, 1.2f);
        static (string, Vector3, float) Item(string kind, float x, float z, float yaw = 0f) => (kind, V(x, z), yaw);

        static Etapa3.LayoutSpec Room(string name, (string kind, Vector3 pos, Vector3 size)[] blocks, Vector3[] chasers, Vector3[] rams,
            params (string, Vector3, float)[] items)
        {
            var spec = new Etapa3.LayoutSpec
            {
                name = name,
                blocks = new (Vector3, Vector3)[blocks.Length],
                kinds = new string[blocks.Length],
                chasers = chasers, rams = rams, items = items,
            };
            for (int i = 0; i < blocks.Length; i++) { spec.blocks[i] = (blocks[i].pos, blocks[i].size); spec.kinds[i] = blocks[i].kind; }
            return spec;
        }

        /// <summary>Entrada (índice 0), 10 salas de combate e a arena do chefão (última).</summary>
        internal static readonly Etapa3.LayoutSpec[] Specs =
        {
            Room("Antessala da criogenia",
                new[] { Standing(-7.7f, 0.5f), Standing(-7.7f, 3f), Standing(-7.7f, 5.5f), Standing(7.7f, 0.5f), Standing(7.7f, 3f), Standing(7.7f, 5.5f) },
                new Vector3[0], new Vector3[0],
                Item("cloth", -5.6f, 1.2f, 30f), Item("shoe", 5.8f, 4f, 70f)),
            Room("Dormitório frio",
                new[] { Pod(-3.8f, 2.8f, 2.2f, 4.4f), Pod(3.8f, 2.8f, 2.2f, 4.4f) },
                new[] { V(-6.8f, 5.8f), V(6.8f, 5.8f), V(0f, 6.8f), V(-6.8f, 2f), V(6.8f, 2f) }, new[] { V(0f, 4.2f) },
                Item("cloth", -1.6f, 0.6f, 80f), Item("shoe", 6f, -0.8f, 20f)),
            Room("Fileiras de sono",
                new[] { Pod(-4.8f, 1.5f, 4.4f, 2.2f), Pod(4.8f, 1.5f, 4.4f, 2.2f), Pod(0f, 5.1f, 5.5f, 2f) },
                new[] { V(-7f, 6.8f), V(7f, 6.8f), V(-2.5f, 7.4f), V(2.5f, 7.4f), V(-6.4f, 4.2f) }, new[] { V(6.4f, 4.2f) },
                Item("shoe", -1.2f, 2f, 110f), Item("cloth", 1.4f, 0f)),
            Room("Galeria de vigília",
                new[] { Standing(-5.4f, 1f), Standing(5.4f, 1f), Standing(-2.6f, 4.2f), Standing(2.6f, 4.2f), Standing(-6f, 5.8f), Standing(6f, 5.8f) },
                new[] { V(0f, 7f), V(-7.6f, 3.6f), V(7.6f, 3.6f), V(-3.2f, 6.8f), V(3.2f, 6.8f) }, new[] { V(0f, 3f) },
                Item("cloth", -3.8f, 0.2f, 40f), Item("toy", 4f, 3f)),
            Room("Berços em escada",
                new[] { Pod(-5f, 0.6f, 3.4f, 2.2f), Pod(0f, 3f, 3.4f, 2.2f), Pod(5f, 5.4f, 3.4f, 2.2f) },
                new[] { V(-6.2f, 5f), V(-2f, 6.6f), V(2f, 7.3f), V(6.4f, 1.4f), V(7f, -1.6f) }, new[] { V(-3.6f, 3.6f) },
                Item("shoe", 2.8f, 0.4f, 200f), Item("cloth", -7.6f, 2.8f, 15f)),
            Room("Casa de refrigeração",
                new[] { B("column", -4.8f, 1f, 1.2f, 2.2f, 1.2f), B("column", 4.8f, 1f, 1.2f, 2.2f, 1.2f), B("column", -4.8f, 5f, 1.2f, 2.2f, 1.2f),
                    B("column", 4.8f, 5f, 1.2f, 2.2f, 1.2f), B("tank", 0f, 5.2f, 2.8f, 1.2f, 2f) },
                new[] { V(-7f, 7f), V(7f, 7f), V(-7.2f, 3f), V(7.2f, 3f), V(-2.4f, 7.3f) }, new[] { V(0f, 2.4f) },
                Item("mug", -2.6f, 3.6f), Item("cloth", 6f, -1f, 60f)),
            Room("Triagem do despertar",
                new[] { B("conduit", -4.5f, 2.6f, 4f, 0.6f, 0.8f), B("conduit", 4.5f, 2.6f, 4f, 0.6f, 0.8f), Standing(0f, 5.4f) },
                new[] { V(-6f, 6f), V(6f, 6f), V(-2.4f, 7f), V(2.4f, 7f) }, new[] { V(-6.8f, 0.6f), V(6.8f, 0.6f) },
                Item("cloth", -3f, 4.4f, 100f), Item("shoe", -1.6f, 1f, 30f), Item("bag", 3.4f, 4.6f, 20f)),
            Room("Antecâmara do núcleo",
                new[] { B("core", 0f, 3f, 2.8f, 2.4f, 2.8f), B("conduit", -5.2f, 4f, 2.6f, 0.6f, 0.8f), B("conduit", 5.2f, 4f, 2.6f, 0.6f, 0.8f) },
                new[] { V(-5.5f, 6f), V(5.5f, 6f), V(0f, 6.8f), V(-7f, 1.6f), V(7f, 1.6f) }, new[] { V(-2.6f, 6.6f) },
                Item("shoe", -3f, 0.4f, 45f), Item("cloth", 3.6f, 1.2f, 20f)),
            Room("Anel do núcleo",
                new[] { B("core", 0f, 2.4f, 2.4f, 2.4f, 2.4f), Pod(-6.4f, 4f, 2.2f, 3.3f), Pod(6.4f, 4f, 2.2f, 3.3f) },
                new[] { V(-3.6f, 6.6f), V(3.6f, 6.6f), V(0f, 7f), V(-4f, 0.6f), V(4f, 0.6f) }, new[] { V(0f, 5f) },
                Item("mug", -2.2f, -0.6f), Item("cloth", 3f, 3.8f, 75f)),
            Room("Passarela dos dutos",
                new[] { B("conduit", -2.8f, 2.4f, 0.8f, 0.7f, 4.6f), B("conduit", 2.8f, 2.4f, 0.8f, 0.7f, 4.6f),
                    B("conduit", -6f, 3.4f, 0.8f, 0.7f, 3.4f), B("conduit", 6f, 3.4f, 0.8f, 0.7f, 3.4f) },
                new[] { V(0f, 7f), V(-4.4f, 6.6f), V(4.4f, 6.6f), V(-7.7f, 3f), V(7.7f, 3f) }, new[] { V(0f, 3.4f) },
                Item("shoe", -4.4f, 0.4f, 10f), Item("bag", 4.4f, 1.6f, 140f)),
            Room("Câmara dos lacrados",
                new[] { Pod(-7.7f, 2.4f, 2f, 5.5f), Pod(7.7f, 2.4f, 2f, 5.5f), Pod(-2.8f, 1.8f, 2.2f, 2.4f), Pod(2.8f, 4.4f, 2.2f, 2.4f) },
                new[] { V(0f, 6.8f), V(-4.6f, 5.8f), V(5.6f, 6.6f), V(5.2f, 1f), V(-5f, -0.8f) }, new[] { V(0f, 3.4f) },
                Item("cloth", -0.4f, 0.8f, 55f), Item("toy", 3.2f, 1.4f), Item("shoe", -5.4f, 2.6f, 80f)),
            // A arena do chefão (o comandante é da 4.9; aqui o chefão provisório): o núcleo em dois pilares ao fundo, duas
            // cápsulas em pé como cobertura, fileiras encostadas nos lados e o meio inteiro livre. As placas e os pontos de
            // reforço são os da arena de sempre.
            new Etapa3.LayoutSpec
            {
                name = "Câmara do núcleo (arena)",
                blocks = new[]
                {
                    (V(-5.2f, 1.5f), new Vector3(1.2f, 2.2f, 1.2f)), (V(5.2f, 1.5f), new Vector3(1.2f, 2.2f, 1.2f)),
                    (V(-4f, 8f), new Vector3(1.6f, 2.6f, 1.6f)), (V(4f, 8f), new Vector3(1.6f, 2.6f, 1.6f)),
                    (V(-8.2f, 1f), new Vector3(1.4f, 0.7f, 4.4f)), (V(8.2f, 1f), new Vector3(1.4f, 0.7f, 4.4f)),
                },
                kinds = new[] { "upright", "upright", "core", "core", "pod", "pod" },
                bosses = new[] { V(0f, 5.5f) },
                adds = new[] { V(-6.5f, 5f), V(6.5f, 5f), V(-6.5f, -3f), V(6.5f, -3f) },
                items = new[] { Item("cloth", -6.6f, 1.6f, 40f), Item("shoe", 6.8f, -0.6f, 100f) },
            },
        };

        /// <summary>Veste os blocos de uma sala do setor 3 com as peças e põe os objetos do chão.</summary>
        internal static void Dress(RoomLayout layout, Etapa3.LayoutSpec spec) => Etapa4_5.Dress(PropKit.Cryo(MaterialDir), layout, spec);

        /// <summary>Liga as salas novas ao setor 3 (o asset já existe, vindo da 4.1) e dá a ele a cor de luz própria.</summary>
        internal static SectorDefinition Configure(SectorDefinition sector, RoomLayout[] rooms)
        {
            sector.rooms = rooms;
            sector.minRooms = SectorGenerator.DefaultMinRooms;
            sector.maxRooms = SectorGenerator.DefaultMaxRooms;
            sector.look = new SectorLook
            {
                enabled = true,
                ambient = new Color(0.11f, 0.06f, 0.115f),
                fog = new Color(0.05f, 0.022f, 0.055f),
                lightColor = new Color(0.88f, 0.52f, 0.95f),
                lightMix = 0.65f,
                glowTint = new Color(1.9f, 0.55f, 1.05f),
                surfaceTint = new Color(1.35f, 0.9f, 1.12f),
                colorFilter = new Color(1.06f, 0.86f, 1.04f),
                shadowTone = new Color(0.55f, 0.32f, 0.56f),
                saturation = -22f,
            };
            EditorUtility.SetDirty(sector);
            return sector;
        }

        internal static string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-8";

        /// <summary>Capturas das 12 salas (setor 3 pelo atalho de teste), com a mistura do setor nos pontos e o chefão na arena.</summary>
        [MenuItem("LastResort/Etapa 4.8 - Capturas das salas")]
        public static void Capturas() =>
            Etapa4_5.RunCapturas("Capturas4_8", CaptureDir, TestStartMode.Sector3, (role, k) =>
                role != EnemyRole.Light ? role : k == 0 ? EnemyRole.Guard : k <= 2 ? EnemyRole.Civilian : EnemyRole.Light);

        /// <summary>
        /// Fumaça da 4.8 (sem <c>-quit</c>): o piloto atravessa o setor 3 até passar pelas 12 salas e pela porta do chefão, que
        /// leva ao corredor do final; confere as rotas de <see cref="Etapa4_5.RunSectorSmoke"/> e as memórias 15 e 19.
        /// </summary>
        public static void SmokeTest() =>
            Etapa4_5.RunSectorSmoke("Etapa4_8", 3, TestStartMode.Sector3, () => RunState.InFinal, new[] { 15, 19 }, "o final");
    }
}
