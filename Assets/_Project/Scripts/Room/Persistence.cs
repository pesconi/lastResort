using System.IO;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Liga o progresso da história e a medição ao disco. Só fica ativo quando o jogo começa pelo menu
    /// (<see cref="StartNew"/> ou <see cref="Continue"/>): abrir a cena do setor direto (Editor, fumaças) não toca o disco.
    /// Arquivos em <see cref="Folder"/>: <c>progresso.json</c> e <c>medicao/tentativas.jsonl</c>.
    /// </summary>
    public static class Persistence
    {
        public const string ReportFile = "medicao/tentativas.jsonl";

        /// <summary>Gravar no disco a cada mudança do progresso e a cada tentativa terminada.</summary>
        public static bool Enabled { get; private set; }

        /// <summary>Pasta no lugar de <c>Application.persistentDataPath</c> (testes e fumaças). Não zera ao entrar em Play.</summary>
        public static string FolderOverride { get; set; }

        /// <summary>
        /// A pasta do jogador. No Editor em batch (testes, fumaças, capturas) é uma pasta temporária do processo: o menu já lê
        /// o disco ao abrir, antes de a fumaça escolher a pasta dela, e essa leitura migra o save e grava a cópia dele.
        /// </summary>
        static string DefaultFolder
        {
            get
            {
#if UNITY_EDITOR
                if (Application.isBatchMode)
                    return Path.Combine(Path.GetTempPath(), "lastresort-batch-" + System.Diagnostics.Process.GetCurrentProcess().Id);
#endif
                return Application.persistentDataPath;
            }
        }

        public static LoadStatus LastLoadStatus { get; private set; } = LoadStatus.Missing;

        public static string Folder => string.IsNullOrEmpty(FolderOverride) ? DefaultFolder : FolderOverride;
        public static string ProgressPath => Path.Combine(Folder, ProgressStore.FileName);
        public static string ReportPath => Path.Combine(Folder, ReportFile);
        public static bool HasSave => ProgressStore.Exists(ProgressPath);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Enabled = false;
            LastLoadStatus = LoadStatus.Missing;
        }

        /// <summary>Jogo novo: progresso zerado, gravado na hora (substitui o anterior).</summary>
        public static void StartNew()
        {
            Enabled = true;
            StoryState.Reset();
            Save();
        }

        /// <summary>Continua do progresso salvo (ausente ou corrompido vira progresso novo).</summary>
        public static void Continue()
        {
            Enabled = true;
            var data = ProgressStore.Load(ProgressPath, out var status);
            LastLoadStatus = status;
            if (status == LoadStatus.Corrupted)
                Debug.LogWarning("[Persistence] Progresso ilegível; começando do zero (cópia em " + ProgressStore.CorruptSuffix + ").");
            StoryState.Reset(data);
            if (status != LoadStatus.Loaded) Save();
        }

        /// <summary>Volta ao menu: deixa de gravar até o próximo começo.</summary>
        public static void Stop() => Enabled = false;

        /// <summary>Grava o progresso atual, se ativo. Chamado a cada mudança (<see cref="StoryProgress.Changed"/>).</summary>
        public static void Save()
        {
            if (!Enabled) return;
            if (!ProgressStore.Save(ProgressPath, StoryState.Progress.Data))
                Debug.LogWarning("[Persistence] Não foi possível gravar " + ProgressPath);
        }

        /// <summary>Acrescenta a tentativa ao relatório de medição, se ativo.</summary>
        public static void WriteReport(AttemptReport report)
        {
            if (!Enabled || report == null) return;
            if (!report.AppendTo(ReportPath)) Debug.LogWarning("[Persistence] Não foi possível gravar " + ReportPath);
        }
    }
}
