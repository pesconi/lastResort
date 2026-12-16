using System;
using System.Collections.Generic;

namespace LastResort.Core
{
    /// <summary>Momentos do setor 1 em que a Voz fala.</summary>
    public enum VoiceEvent
    {
        FirstStart,
        DeathNoAdvance,
        DeathAdvance,
        BossIntro,
        BossDefeated,
        /// <summary>Dica fixa da cápsula: vá até a porta. Não conta como fala da história.</summary>
        Objective,
    }

    /// <summary>
    /// O que o jogador já viu da história. Só dados simples (listas e números), prontos para virar JSON
    /// (<c>JsonUtility</c>) quando o salvamento em disco entrar, na fatia 3.5.
    /// </summary>
    [Serializable]
    public sealed class ProgressData
    {
        public List<int> unlockedMemories = new List<int>();
        public List<int> seenMemories = new List<int>();
        public List<string> voiceIds = new List<string>();
        public List<int> voiceCounts = new List<int>();
        /// <summary>Sala mais profunda (índice na sequência) atingida em qualquer tentativa; -1 = nenhuma terminou.</summary>
        public int bestDepth = -1;
        public int attempts;
        /// <summary>Tentativas que chegaram ao fim do setor (fatia 3.5).</summary>
        public int sectorsCompleted;
        /// <summary>Tentativa completa mais rápida, em segundos de jogo; 0 = nenhuma ainda (fatia 3.5).</summary>
        public float bestClearSeconds;
    }

    /// <summary>Resultado de uma tentativa que acabou (morte ou fim do setor).</summary>
    public readonly struct AttemptResult
    {
        public AttemptResult(bool advanced, int advanceMemory, VoiceEvent? voice)
        {
            Advanced = advanced;
            AdvanceMemory = advanceMemory;
            Voice = voice;
        }

        /// <summary>Foi mais longe que a melhor tentativa anterior (a primeira só fixa a marca).</summary>
        public bool Advanced { get; }
        /// <summary>Memória "Avanço" liberada por isso; 0 = nenhuma (já tinha todas ou não avançou).</summary>
        public int AdvanceMemory { get; }
        /// <summary>Fala da Voz para a reimpressão seguinte; nulo se a tentativa terminou no fim do setor.</summary>
        public VoiceEvent? Voice { get; }
    }

    /// <summary>
    /// Regras da bíblia para as memórias 1 a 7 do setor 1 (lógica pura, sem Unity):
    /// 1 = primeira reimpressão; 2, 3, 5 e 6 = "Avanço" (uma tentativa que foi mais longe que a anterior), nesta ordem;
    /// 4 = metade do setor; 7 = vencer o chefão. Morrer sem avançar não libera memória, só rende fala da Voz.
    /// </summary>
    public sealed class StoryProgress
    {
        public const int FirstReprintMemory = 1;
        public const int MidpointMemory = 4;
        public const int BossMemory = 7;
        public static readonly int[] AdvanceOrder = { 2, 3, 5, 6 };

        public StoryProgress(ProgressData data = null) => Data = data ?? new ProgressData();

        public ProgressData Data { get; }

        /// <summary>Algo do progresso mudou (o salvamento em disco escuta para gravar).</summary>
        public event Action Changed;

        void Notify() => Changed?.Invoke();

        /// <summary>Sala em que o setor chega à metade: a de índice (tamanho / 2) da sequência.</summary>
        public static int MidpointRoom(int sequenceLength) => sequenceLength / 2;

        public bool IsUnlocked(int memory) => Data.unlockedMemories.Contains(memory);
        public bool IsSeen(int memory) => Data.seenMemories.Contains(memory);

        /// <summary>Libera uma memória; falso se já estava liberada.</summary>
        public bool Unlock(int memory)
        {
            if (IsUnlocked(memory)) return false;
            Data.unlockedMemories.Add(memory);
            Notify();
            return true;
        }

        /// <summary>Marca como vista (já foi exibida); falso se já estava.</summary>
        public bool MarkSeen(int memory)
        {
            if (IsSeen(memory)) return false;
            Data.seenMemories.Add(memory);
            Notify();
            return true;
        }

        /// <summary>Memórias liberadas e ainda não exibidas, em ordem de número.</summary>
        public List<int> Pending()
        {
            var list = new List<int>();
            foreach (int memory in Data.unlockedMemories)
                if (!IsSeen(memory)) list.Add(memory);
            list.Sort();
            return list;
        }

        /// <summary>O jogador entrou numa sala da sequência; na metade do setor libera a memória 4.</summary>
        public bool OnRoomEntered(int index, int sequenceLength)
        {
            if (sequenceLength < 2 || index < MidpointRoom(sequenceLength)) return false;
            return Unlock(MidpointMemory);
        }

        /// <summary>O chefão do setor 1 caiu: libera a memória 7.</summary>
        public bool OnBossDefeated() => Unlock(BossMemory);

        /// <summary>
        /// A tentativa acabou. <paramref name="depth"/> é a sala mais funda que ela alcançou. A reimpressão libera a
        /// memória 1; ir além da melhor marca anterior libera a próxima memória de avanço.
        /// </summary>
        public AttemptResult EndAttempt(int depth, bool completedSector)
        {
            Data.attempts++;
            Unlock(FirstReprintMemory);

            bool first = Data.bestDepth < 0;
            bool advanced = !first && depth > Data.bestDepth;
            if (depth > Data.bestDepth) Data.bestDepth = depth;

            int advanceMemory = 0;
            if (advanced)
                foreach (int memory in AdvanceOrder)
                    if (Unlock(memory))
                    {
                        advanceMemory = memory;
                        break;
                    }

            if (completedSector) Data.sectorsCompleted++;
            Notify();
            VoiceEvent? voice = completedSector ? (VoiceEvent?)null : advanced ? VoiceEvent.DeathAdvance : VoiceEvent.DeathNoAdvance;
            return new AttemptResult(advanced, advanceMemory, voice);
        }

        /// <summary>Quantas vezes a fala já foi dita.</summary>
        public int VoiceCount(string id)
        {
            int i = Data.voiceIds.IndexOf(id);
            return i < 0 ? 0 : Data.voiceCounts[i];
        }

        /// <summary>Anota que a fala foi dita.</summary>
        public void RecordVoice(string id)
        {
            int i = Data.voiceIds.IndexOf(id);
            if (i < 0)
            {
                Data.voiceIds.Add(id);
                Data.voiceCounts.Add(1);
            }
            else Data.voiceCounts[i]++;
            Notify();
        }

        /// <summary>Anota o tempo de uma tentativa completa; true se é o novo recorde.</summary>
        public bool RecordClearTime(float seconds)
        {
            if (seconds <= 0f || (Data.bestClearSeconds > 0f && seconds >= Data.bestClearSeconds)) return false;
            Data.bestClearSeconds = seconds;
            Notify();
            return true;
        }

        /// <summary>Escolhe, entre as falas de um evento, a menos dita até agora (empate: a primeira da lista). -1 se vazia.</summary>
        public int PickVoice(IReadOnlyList<string> ids)
        {
            int best = -1, bestCount = int.MaxValue;
            for (int i = 0; i < ids.Count; i++)
            {
                int count = VoiceCount(ids[i]);
                if (count >= bestCount) continue;
                best = i;
                bestCount = count;
            }
            return best;
        }
    }
}
