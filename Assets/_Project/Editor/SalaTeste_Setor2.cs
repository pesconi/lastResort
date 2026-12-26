using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Diagnostics;
using LastResort.Room;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Sala de teste do setor 2 (D-ARTE-11, desenho "Vizinhança"): só a Hidroponia A, só no atalho <c>-lr-teste cenario2</c>.
    /// O setor 2 continua com o cenário de hoje no jogo normal; <see cref="SceneryProof"/> só carrega este kit no atalho.
    /// </summary>
    public static partial class SalaTeste
    {
        const string Sector2Folder = "Assets/_Project/Arte/Cenario/Setor2";
        const string Sector2Kit = "Assets/_Project/Dados/Resources/CenarioSetor2.asset";
        static readonly string[] Models2 = { "S2_ParedeA", "S2_ParedeB", "S2_ParedeC", "S2_ParedeD",
            "S2_Porta_Batente", "S2_Porta_Tunel", "S2_Porta_Fechada", "S2_Porta_Fechada_Luz", "S2_Porta_Aberta", "S2_Porta_Aberta_Luz",
            "S2_Floreira_T", "S2_Haste", "S2_Sapatos", "S2_Tapete", "S2_PanoDobrado", "S2_Canecas" };
        static readonly string[] Textures2 = { "S2_Atlas_Cor", "S2_Piso_Cor", "S2_FaixaBeira", "S2_Floreira_T_Cor" };

        /// <summary>Módulos das paredes de 3 m, da esquerda para a direita: A vasos, B cortina azul, C varal, D cortina ocre.</summary>
        const string NorthWall = "ABDACBA", EastWall = "CADBACB";

        static readonly Room Hydroponics = new Room
        {
            Index = SceneryProof.Sector2Room, Title = "Hidroponia A",
            Pieces = new[] { ("S2_Floreira_T", -4.5f, 2.4f, 0f), ("S2_Floreira_T", 4.5f, 2.4f, 180f), ("S2_Haste", -4.5f, 2.4f, 0f), ("S2_Haste", 4.5f, 2.4f, 0f) },
            Loose = new[] { ("S2_Sapatos", -4.6f, -1f, 25f), ("S2_Tapete", 5.6f, -2.6f, 8f), ("S2_PanoDobrado", -7.4f, -4.6f, 70f), ("S2_Canecas", -2.6f, -7.2f, 30f) },
            Level = 0.78f, Walls = 2.6f, Corner = 0.35f,
        };

        [MenuItem("LastResort/Sala de teste do setor 2: montar")]
        public static void MontarSetor2()
        {
            Folder = Sector2Folder;
            try
            {
                var materials = Import(Models2, Textures2, Materials2);
                var kit = Kit(Sector2Kit);
                // O filtro amarelo-esverdeado do setor apagaria o cinza do piso e as cores das paredes do desenho aprovado.
                kit.ownGrade = true;
                kit.colorFilter = new Color(1.02f, 0.99f, 0.95f);
                kit.saturation = -5f;
                kit.rooms = new[] { new RoomScenery
                {
                    room = Hydroponics.Index, title = Hydroponics.Title, keep = Hydroponics.Keep,
                    dressing = Save(Dressing2(Hydroponics, materials), "Cenario_" + Hydroponics.Index.ToString("00")),
                } };
                kit.doorClosed = Save(Door2("S2_Porta_Fechada", "S2_Porta_Fechada_Luz"), "PortaFechada");
                kit.doorOpen = Save(Door2("S2_Porta_Aberta", "S2_Porta_Aberta_Luz"), "PortaAberta");
                Finish(kit, Models2);
            }
            finally { Folder = Sector1Folder; }
        }

        static Dictionary<string, Material> Materials2() => new Dictionary<string, Material>
        {
            ["S2_Atlas"] = Lit("S2_Atlas", "S2_Atlas_Cor", Color.black),
            ["S2_Piso"] = Lit("S2_Piso", "S2_Piso_Cor", Color.black),
            ["S2_Floreira_T"] = Lit("S2_Floreira_T", "S2_Floreira_T_Cor", Color.black),
            ["S2_Faixa"] = Strip("S2_Faixa", "S2_FaixaBeira"),
            ["S2_LuzQuente"] = Lit("S2_LuzQuente", null, new Color(1f, 0.66f, 0.32f) * 2.2f),
        };

        static GameObject Dressing2(Room room, Dictionary<string, Material> materials)
        {
            var root = new GameObject("Cenario");
            var t = root.transform;
            Ground(t, materials["S2_Piso"], materials["S2_Faixa"]);
            foreach (var (model, x, z, turn) in room.Pieces.Concat(room.Loose)) Put(model, t, new Vector3(x, 0f, z), turn);
            for (int i = 0; i < NorthWall.Length; i++)
            {
                float along = -9f + i * 3f;
                Put("S2_Parede" + NorthWall[i], t, new Vector3(along, 0f, 9.5f));
                Put("S2_Parede" + EastWall[i], t, new Vector3(9.5f, 0f, -along), 90f);
            }
            foreach (var part in new[] { "S2_Porta_Batente", "S2_Porta_Tunel" }) Put(part, t, new Vector3(0f, 0f, 8.2f));
            Lights(t, room);
            return root;
        }

        static GameObject Door2(params string[] parts)
        {
            var root = new GameObject("Porta");
            foreach (var part in parts) Put(part, root.transform, new Vector3(0f, 0f, 8.2f));
            return root;
        }

        public static void CapturasSetor2()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("Cenario2", 900f, PhotoScript, onlyCivilians: false, mode: TestStartMode.Scenery2);
        }

        public static void SmokeTestSetor2() =>
            ArteA1.RunScript("Cenario2", 600f, SmokeScript2, onlyCivilians: false, mode: TestStartMode.Scenery2);

        static IEnumerator<float> SmokeScript2(List<string> errors)
        {
            while (SceneryProof.Instance == null) yield return 0.2f;
            yield return 1f;
            if (RunState.Sector != 2 || RunState.Index != SceneryProof.Sector2Index)
                errors.Add("O atalho deveria começar no setor 2, altura " + SceneryProof.Sector2Index + ", e não no setor " + RunState.Sector + ", altura " + RunState.Index);
            foreach (float step in CheckRoom(SceneryProof.Sector2Room, errors)) yield return step;

            // O piloto limpa a sala de teste e passa a porta: a sala seguinte do setor 2 segue com o cenário de hoje.
            AutoPlay.Attach(4f);
            float limit = Time.realtimeSinceStartup + 240f;
            while (RunState.Index == SceneryProof.Sector2Index && Time.realtimeSinceStartup < limit) yield return 0.25f;
            yield return 2f;
            if (RunState.Index != SceneryProof.Sector2Index + 1) errors.Add("O piloto não passou da sala de teste: altura " + RunState.Index);
            if (SceneryProof.Instance != null) errors.Add("O cenário novo apareceu fora da sala de teste, na altura " + RunState.Index);
            AutoPlay.Detach();
        }
    }
}
