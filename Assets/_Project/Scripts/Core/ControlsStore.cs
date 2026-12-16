using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Uma tecla ou botão trocado: ação, posição da ligação na ação e o novo caminho do Input System.</summary>
    [Serializable]
    public sealed class ControlOverride
    {
        public string action;
        public int index;
        public string path;
    }

    /// <summary>
    /// Controles remapeados em disco (<c>controles.json</c>, separado do progresso): lista de trocas sobre o padrão.
    /// Lógica pura, sem Input System. A leitura nunca lança: ausente, vazio, quebrado ou de versão futura vira
    /// "sem trocas" (o padrão); gravação atômica (temporário e troca), como o progresso.
    /// </summary>
    public static class ControlsStore
    {
        public const int CurrentVersion = 1;
        public const string FileName = "controles.json";
        public const string CorruptSuffix = ".corrompido";

        [Serializable]
        sealed class ControlsFile
        {
            public int version;
            public List<ControlOverride> overrides = new List<ControlOverride>();
        }

        public static string Serialize(IEnumerable<ControlOverride> overrides)
        {
            var file = new ControlsFile { version = CurrentVersion };
            if (overrides != null) file.overrides.AddRange(overrides);
            return JsonUtility.ToJson(file, true);
        }

        /// <summary>Lê o texto de um arquivo de controles. Nunca lança; nulo quando o texto não serve.</summary>
        public static List<ControlOverride> Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"overrides\"")) return null;
            ControlsFile file;
            try { file = JsonUtility.FromJson<ControlsFile>(json); }
            catch (Exception) { return null; }
            if (file == null || file.overrides == null || file.version < 1 || file.version > CurrentVersion) return null;
            var clean = new List<ControlOverride>();
            foreach (var entry in file.overrides)
            {
                if (entry == null || string.IsNullOrEmpty(entry.action) || entry.index < 0) continue;
                if (string.IsNullOrEmpty(entry.path) || entry.path.Length > 100 || entry.path[0] != '<') continue;
                clean.Add(new ControlOverride { action = entry.action, index = entry.index, path = entry.path });
            }
            return clean;
        }

        /// <summary>Lê as trocas de <paramref name="path"/>; vazio (padrão) quando falta ou não serve.</summary>
        public static List<ControlOverride> Load(string path, out LoadStatus status)
        {
            string json;
            try
            {
                if (!File.Exists(path))
                {
                    status = LoadStatus.Missing;
                    return new List<ControlOverride>();
                }
                json = File.ReadAllText(path);
            }
            catch (Exception)
            {
                status = LoadStatus.Corrupted;
                return new List<ControlOverride>();
            }
            var list = Deserialize(json);
            if (list != null)
            {
                status = LoadStatus.Loaded;
                return list;
            }
            status = LoadStatus.Corrupted;
            try { File.Copy(path, path + CorruptSuffix, true); }
            catch (Exception) { /* guardar o ruim é só cortesia */ }
            return new List<ControlOverride>();
        }

        /// <summary>Grava as trocas. Devolve false (sem lançar) se o disco recusou.</summary>
        public static bool Save(string path, IEnumerable<ControlOverride> overrides)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                string temp = path + ".tmp";
                File.WriteAllText(temp, Serialize(overrides));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
