using System;
using System.IO;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Como a leitura do progresso terminou.</summary>
    public enum LoadStatus
    {
        /// <summary>Arquivo lido e válido.</summary>
        Loaded,
        /// <summary>Não havia arquivo: progresso novo.</summary>
        Missing,
        /// <summary>Arquivo ilegível (JSON quebrado, versão futura ou vazio): progresso novo, o arquivo ruim vai para o lado.</summary>
        Corrupted,
    }

    /// <summary>
    /// Progresso em disco: um JSON simples com a versão do formato e os dados de <see cref="ProgressData"/>.
    /// A leitura nunca lança: arquivo ausente ou corrompido vira progresso novo (o corrompido é guardado com o
    /// sufixo <see cref="CorruptSuffix"/> para não se perder). A gravação escreve num temporário e troca, para
    /// uma queda no meio não estragar o arquivo bom.
    /// </summary>
    public static class ProgressStore
    {
        /// <summary>Versão atual do formato. Subir quando o formato mudar e migrar em <see cref="Migrate"/>.</summary>
        public const int CurrentVersion = 2;
        public const string FileName = "progresso.json";
        public const string CorruptSuffix = ".corrompido";
        /// <summary>Cópia do arquivo de uma versão antiga, feita uma vez antes de ele ser regravado na atual ("progresso.json.v1").</summary>
        public const string BackupSuffix = ".v";

        [Serializable]
        sealed class SaveFile
        {
            public int version;
            public ProgressData progress;
        }

        public static string Serialize(ProgressData data)
        {
            return JsonUtility.ToJson(new SaveFile { version = CurrentVersion, progress = data ?? new ProgressData() }, true);
        }

        /// <summary>Lê o texto de um arquivo de progresso. Nunca lança; nulo quando o texto não serve.</summary>
        public static ProgressData Deserialize(string json) => Deserialize(json, out _);

        static ProgressData Deserialize(string json, out int version)
        {
            version = 0;
            // JsonUtility cria objetos vazios para campos ausentes: sem a chave "progress" o arquivo não é nosso.
            if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"progress\"")) return null;
            SaveFile file;
            try { file = JsonUtility.FromJson<SaveFile>(json); }
            catch (Exception) { return null; }
            if (file == null || file.progress == null || file.version < 1 || file.version > CurrentVersion) return null;
            version = file.version;
            return Sanitize(Migrate(file.version, file.progress));
        }

        /// <summary>Lê o progresso de <paramref name="path"/>. Nunca lança.</summary>
        public static ProgressData Load(string path, out LoadStatus status)
        {
            string json;
            try
            {
                if (!File.Exists(path))
                {
                    status = LoadStatus.Missing;
                    return new ProgressData();
                }
                json = File.ReadAllText(path);
            }
            catch (Exception)
            {
                status = LoadStatus.Corrupted;
                return new ProgressData();
            }

            var data = Deserialize(json, out int version);
            if (data != null)
            {
                if (version < CurrentVersion) BackUp(path, version);
                status = LoadStatus.Loaded;
                return data;
            }
            status = LoadStatus.Corrupted;
            try { File.Copy(path, path + CorruptSuffix, true); }
            catch (Exception) { /* guardar o ruim é só cortesia */ }
            return new ProgressData();
        }

        /// <summary>Grava o progresso. Devolve false (sem lançar) se o disco recusou.</summary>
        public static bool Save(string path, ProgressData data)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                string temp = path + ".tmp";
                File.WriteAllText(temp, Serialize(data));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool Exists(string path)
        {
            try { return File.Exists(path); }
            catch (Exception) { return false; }
        }

        static void BackUp(string path, int version)
        {
            try
            {
                string copy = path + BackupSuffix + version;
                if (!File.Exists(copy)) File.Copy(path, copy);
            }
            catch (Exception) { /* a migração não depende da cópia */ }
        }

        /// <summary>
        /// Converte versões antigas para a atual. 1 → 2: a marca de profundidade passa a ser do ciclo (na versão 1 só existia
        /// o setor 1); os campos novos começam vazios e o resto vai igual.
        /// </summary>
        static ProgressData Migrate(int version, ProgressData data)
        {
            if (version < 2)
            {
                data.deepestSector = data.bestDepth >= 0 ? 1 : 0;
                data.unlockedMemories?.RemoveAll(m => m > StoryProgress.BossMemory);
                data.bestCycleSeconds = 0f;
                data.body = new BodyProgress();
            }
            return data;
        }

        /// <summary>Corrige o que um arquivo editado à mão pode trazer: listas nulas, repetidas, fora da faixa ou desalinhadas.</summary>
        static ProgressData Sanitize(ProgressData data)
        {
            data.unlockedMemories = Clean(data.unlockedMemories);
            data.seenMemories = Clean(data.seenMemories);
            data.seenMemories.RemoveAll(m => !data.unlockedMemories.Contains(m));
            data.voiceIds ??= new System.Collections.Generic.List<string>();
            data.voiceCounts ??= new System.Collections.Generic.List<int>();
            int pairs = Math.Min(data.voiceIds.Count, data.voiceCounts.Count);
            data.voiceIds.RemoveRange(pairs, data.voiceIds.Count - pairs);
            data.voiceCounts.RemoveRange(pairs, data.voiceCounts.Count - pairs);
            for (int i = 0; i < pairs; i++) data.voiceCounts[i] = Math.Max(0, data.voiceCounts[i]);
            data.bestDepth = Math.Max(-1, data.bestDepth);
            data.deepestSector = data.bestDepth < 0 ? 0 : Math.Max(1, data.deepestSector);
            data.attempts = Math.Max(0, data.attempts);
            data.sectorsCompleted = Math.Max(0, data.sectorsCompleted);
            if (float.IsNaN(data.bestClearSeconds) || data.bestClearSeconds < 0f) data.bestClearSeconds = 0f;
            if (float.IsNaN(data.bestCycleSeconds) || data.bestCycleSeconds < 0f) data.bestCycleSeconds = 0f;
            data.body ??= new BodyProgress();
            data.body.currency = Math.Max(0, data.body.currency);
            data.body.purchases ??= new System.Collections.Generic.List<BodyPurchase>();
            var bought = new System.Collections.Generic.HashSet<string>();
            data.body.purchases.RemoveAll(p => p == null || string.IsNullOrEmpty(p.id) || p.level < 1 || !bought.Add(p.id));
            return data;
        }

        static System.Collections.Generic.List<int> Clean(System.Collections.Generic.List<int> list)
        {
            var clean = new System.Collections.Generic.List<int>();
            if (list == null) return clean;
            foreach (int memory in list)
                if (memory >= 1 && memory <= StoryProgress.TotalMemories && !clean.Contains(memory)) clean.Add(memory);
            return clean;
        }
    }
}
