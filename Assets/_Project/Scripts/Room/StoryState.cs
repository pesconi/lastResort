using System.Collections.Generic;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// O que a história já liberou nesta sessão de jogo. Vive em estática porque a sala recarrega a cena a cada troca,
    /// como <see cref="RunState"/>. O salvamento em disco (fatia 3.5) grava e lê <see cref="Progress"/>.Data.
    /// </summary>
    public static class StoryState
    {
        public static StoryProgress Progress { get; private set; } = new StoryProgress();

        static IReadOnlyList<SectorMemories> sectors;

        /// <summary>Fala da Voz a dizer ao começar a próxima cena (a que a morte ou o fim do setor deixou).</summary>
        public static VoiceEvent? PendingVoice { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            sectors = null;
            Reset();
        }

        public static void Reset(ProgressData data = null)
        {
            if (Progress != null) Progress.Changed -= Persistence.Save;
            Progress = new StoryProgress(data, sectors);
            Progress.Changed += Persistence.Save;
            PendingVoice = null;
        }

        /// <summary>Entrou numa sala da sequência (a metade do setor libera a memória dela).</summary>
        public static void RoomEntered(CycleDepth at, int sequenceLength) => Progress.OnRoomEntered(at, sequenceLength);

        public static void BossDefeated(int sector) => Progress.OnBossDefeated(sector);

        /// <summary>Passou pela porta para o setor <paramref name="next"/>, na mesma tentativa.</summary>
        public static void SectorPassed(int next) => Progress.OnSectorDoor(next);

        /// <summary>A tentativa foi largada pelo menu, sem morte nem fim.</summary>
        public static void AttemptAbandoned() => Progress.AbandonAttempt();

        /// <summary>Gatilhos de memória dos setores da campanha (valem também para progressos carregados depois).</summary>
        public static void UseSectors(IReadOnlyList<SectorMemories> campaign)
        {
            sectors = campaign;
            Progress.Sectors = campaign;
        }

        /// <summary>A tentativa acabou em <paramref name="depth"/> (morte, ou fim do último setor com <paramref name="completed"/>).</summary>
        public static AttemptResult AttemptEnded(CycleDepth depth, bool completed)
        {
            var result = Progress.EndAttempt(depth, completed);
            PendingVoice = result.Voice;
            return result;
        }

        /// <summary>Entrega e limpa a fala pendente.</summary>
        public static VoiceEvent? TakeVoice()
        {
            var voice = PendingVoice;
            PendingVoice = null;
            return voice;
        }
    }
}
