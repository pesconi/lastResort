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
            // 4.11: número de dano na tela. Arquivos antigos não têm os campos: valem os padrões (ligado).
            public bool showDamageTaken = true;
            public bool showDamageDealt = true;
        }

        /// <summary>Todas as opções do jogador. Os padrões valem quando o arquivo falta, quebra ou não traz o campo.</summary>
        public readonly struct Options
        {
            public readonly float masterVolume;
            public readonly bool showDamageTaken;
            public readonly bool showDamageDealt;

            public Options(float masterVolume, bool showDamageTaken, bool showDamageDealt)
            {
                this.masterVolume = AudioMath.ClampVolume(masterVolume);
                this.showDamageTaken = showDamageTaken;
                this.showDamageDealt = showDamageDealt;
            }

            public static Options Default => new Options(AudioMath.DefaultMaster, true, true);
        }

        public static string Serialize(float masterVolume) =>
            Serialize(new Options(masterVolume, true, true));

        public static string Serialize(Options options) =>
            JsonUtility.ToJson(new OptionsFile
            {
                version = CurrentVersion,
                masterVolume = options.masterVolume,
                showDamageTaken = options.showDamageTaken,
                showDamageDealt = options.showDamageDealt,
            }, true);

        /// <summary>Volume do texto de um arquivo de opções; nulo quando o texto não serve.</summary>
        public static float? Deserialize(string json) => DeserializeAll(json)?.masterVolume;

        /// <summary>As opções do texto de um arquivo; nulo quando o texto não serve.</summary>
        public static Options? DeserializeAll(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"masterVolume\"")) return null;
            OptionsFile file;
            try { file = JsonUtility.FromJson<OptionsFile>(json); }
            catch (Exception) { return null; }
            if (file == null || file.version < 1 || file.version > CurrentVersion) return null;
            if (float.IsNaN(file.masterVolume) || float.IsInfinity(file.masterVolume)) return null;
            return new Options(file.masterVolume, file.showDamageTaken, file.showDamageDealt);
        }

        /// <summary>Volume salvo em <paramref name="path"/>; o padrão quando falta ou não serve.</summary>
        public static float LoadVolume(string path, out LoadStatus status) => Load(path, out status).masterVolume;

        /// <summary>Opções salvas em <paramref name="path"/>; os padrões quando faltam ou o arquivo não serve.</summary>
        public static Options Load(string path, out LoadStatus status)
        {
            string json;
            try
            {
                if (!File.Exists(path))
                {
                    status = LoadStatus.Missing;
                    return Options.Default;
                }
                json = File.ReadAllText(path);
            }
            catch (Exception)
            {
                status = LoadStatus.Corrupted;
                return Options.Default;
            }
            var options = DeserializeAll(json);
            if (options.HasValue)
            {
                status = LoadStatus.Loaded;
                return options.Value;
            }
            status = LoadStatus.Corrupted;
            try { File.Copy(path, path + CorruptSuffix, true); }
            catch (Exception) { /* guardar o ruim é só cortesia */ }
            return Options.Default;
        }

        /// <summary>Grava o volume e mantém as demais opções que já estavam no arquivo.</summary>
        public static bool SaveVolume(string path, float masterVolume)
        {
            var current = Load(path, out _);
            return Save(path, new Options(masterVolume, current.showDamageTaken, current.showDamageDealt));
        }

        /// <summary>Grava as opções. Devolve false (sem lançar) se o disco recusou.</summary>
        public static bool Save(string path, Options options)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                string temp = path + ".tmp";
                File.WriteAllText(temp, Serialize(options));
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
