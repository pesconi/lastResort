using System;
using System.IO;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Opções do jogador em disco (<c>opcoes.json</c>; hoje só o volume mestre). Leitura nunca lança: ausente, vazio,
    /// quebrado ou de versão futura vira o padrão; o arquivo ruim é guardado como <c>.corrompido</c>.
    /// Gravação atômica (temporário e troca), como o progresso e os controles.
    /// </summary>
    public static class OptionsStore
    {
        public const int CurrentVersion = 1;
        public const string FileName = "opcoes.json";
        public const string CorruptSuffix = ".corrompido";

        [Serializable]
        sealed class OptionsFile
        {
            public int version;
            public float masterVolume = AudioMath.DefaultMaster;
        }

        public static string Serialize(float masterVolume) =>
            JsonUtility.ToJson(new OptionsFile { version = CurrentVersion, masterVolume = AudioMath.ClampVolume(masterVolume) }, true);

        /// <summary>Volume do texto de um arquivo de opções; nulo quando o texto não serve.</summary>
        public static float? Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"masterVolume\"")) return null;
            OptionsFile file;
            try { file = JsonUtility.FromJson<OptionsFile>(json); }
            catch (Exception) { return null; }
            if (file == null || file.version < 1 || file.version > CurrentVersion) return null;
            if (float.IsNaN(file.masterVolume) || float.IsInfinity(file.masterVolume)) return null;
            return AudioMath.ClampVolume(file.masterVolume);
        }

        /// <summary>Volume salvo em <paramref name="path"/>; o padrão quando falta ou não serve.</summary>
        public static float LoadVolume(string path, out LoadStatus status)
        {
            string json;
            try
            {
                if (!File.Exists(path))
                {
                    status = LoadStatus.Missing;
                    return AudioMath.DefaultMaster;
                }
                json = File.ReadAllText(path);
            }
            catch (Exception)
            {
                status = LoadStatus.Corrupted;
                return AudioMath.DefaultMaster;
            }
            var volume = Deserialize(json);
            if (volume.HasValue)
            {
                status = LoadStatus.Loaded;
                return volume.Value;
            }
            status = LoadStatus.Corrupted;
            try { File.Copy(path, path + CorruptSuffix, true); }
            catch (Exception) { /* guardar o ruim é só cortesia */ }
            return AudioMath.DefaultMaster;
        }

        /// <summary>Grava o volume. Devolve false (sem lançar) se o disco recusou.</summary>
        public static bool SaveVolume(string path, float masterVolume)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                string temp = path + ".tmp";
                File.WriteAllText(temp, Serialize(masterVolume));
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
