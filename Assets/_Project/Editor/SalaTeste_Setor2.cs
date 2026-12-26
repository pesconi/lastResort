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
    /// Cenário novo do setor 2 (D-ARTE-11, desenho "Vizinhança"), só nos atalhos <c>-lr-teste cenario2|cenario-chefao2</c>.
    /// A tabela das doze salas fica em <c>SalaTeste_Setor2_Salas.cs</c>.
    /// O setor 2 continua com o cenário de hoje no jogo normal; <see cref="SceneryProof"/> só carrega este kit no atalho.
    /// </summary>
    public static partial class SalaTeste
    {
        const string Sector2Folder = "Assets/_Project/Arte/Cenario/Setor2";
        const string Sector2Kit = "Assets/_Project/Dados/Resources/CenarioSetor2.asset";
        static readonly string[] Models2 = { "S2_ParedeA", "S2_ParedeB", "S2_ParedeC", "S2_ParedeD",
            "S2_Porta_Batente", "S2_Porta_Tunel", "S2_Porta_Fechada", "S2_Porta_Fechada_Luz", "S2_Porta_Aberta", "S2_Porta_Aberta_Luz",
            "S2_Haste", "S2_Haste4", "S2_Tapete", "S2_PanoDobrado", "S2_Sapatos2", "S2_Canecas2", "S2_Sacola",
            "S2_Floreira5B", "S2_Floreira5C", "S2_Floreira4A", "S2_Floreira4B", "S2_Floreira4C", "S2_Floreira52A", "S2_Floreira52B", "S2_Canteiro",
            "S2_BelicheA", "S2_BelicheB", "S2_Cama", "S2_Maca", "S2_MacaB", "S2_Armario", "S2_BancoLongo", "S2_Banco", "S2_MesaRefeitorio",
            "S2_Bancada", "S2_BancadaMedica", "S2_Divisoria5", "S2_Divisoria36", "S2_Divisoria3", "S2_Reator", "S2_Poco", "S2_Coluna" };
        static readonly string[] Textures2 = { "S2_Atlas_Cor", "S2_Piso_Cor", "S2_FaixaBeira", "S2_Atlas2_Cor" };

        [MenuItem("LastResort/Cenário do setor 2: montar")]
        public static void MontarSetor2()
        {
            Folder = Sector2Folder;
            try
            {
                var materials = Import(Models2, Textures2, Materials2);
                var kit = Kit(Sector2Kit);
                // O filtro amarelo-esverdeado do setor apagaria o cinza do piso e as cores das paredes do desenho aprovado.
                kit.ownGrade = true;
                kit.colorFilter = new Color(0.955f, 0.985f, 1.04f);
                kit.saturation = -16f;
                kit.rooms = Rooms2.Select(room => new RoomScenery
                {
                    room = room.Index, title = room.Title, keep = room.Keep,
                    dressing = Save(Dressing2(room, materials), "Cenario_" + room.Index.ToString("00")),
                }).ToArray();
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
            ["S2_Atlas2"] = Lit("S2_Atlas2", "S2_Atlas2_Cor", Color.black),
            ["S2_Faixa"] = Strip("S2_Faixa", "S2_FaixaBeira"),
            ["S2_LuzQuente"] = Lit("S2_LuzQuente", null, new Color(1f, 0.66f, 0.32f) * 2.2f),
        };

        static GameObject Dressing2(Room room, Dictionary<string, Material> materials)
        {
            var root = new GameObject("Cenario");
            var t = root.transform;
            Ground(t, materials["S2_Piso"], materials["S2_Faixa"]);
            foreach (var (model, x, z, turn) in room.Pieces.Concat(room.Loose)) Put(model, t, new Vector3(x, 0f, z), turn);
            for (int i = 0; i < room.North.Length; i++)
            {
                float along = -9f + i * 3f;
                Put("S2_Parede" + room.North[i], t, new Vector3(along, 0f, 9.5f));
                Put("S2_Parede" + room.East[i], t, new Vector3(9.5f, 0f, -along), 90f);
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
            ArteA1.RunScript("Cenario2", 1200f, errors => SmokeSector(2, errors), onlyCivilians: false, mode: TestStartMode.Scenery2);
    }
}
