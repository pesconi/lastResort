using System;
using System.Collections.Generic;

namespace LastResort.Core
{
    /// <summary>Momentos em que a Voz fala.</summary>
    public enum VoiceEvent
    {
        FirstStart,
        DeathNoAdvance,
        DeathAdvance,
        BossIntro,
        BossDefeated,
        /// <summary>Dica fixa da cápsula: vá até a porta. Não conta como fala da história.</summary>
        Objective,
        /// <summary>Entrada de um setor depois do primeiro (a Voz comenta onde o jogador chegou).</summary>
        SectorEntry,
        /// <summary>Ruído dos inimigos virando palavras (setor 2) ou frases (setor 3), na faixa da Voz, ao entrar numa sala de combate.</summary>
        EnemyNoise,
        /// <summary>O chefão 2 chama o protagonista pelo nome (coberto pelo ruído) em cada troca de fase; o texto usa <see cref="ProtagonistName.Token"/>.</summary>
        BossCall,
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
        /// <summary>Setor mais fundo atingido em qualquer tentativa; 0 = nenhuma terminou (save versão 2).</summary>
        public int deepestSector;
        /// <summary>Sala mais profunda (índice na sequência) atingida dentro de <see cref="deepestSector"/>; -1 = nenhuma.</summary>
        public int bestDepth = -1;
        public int attempts;
        /// <summary>Setores vencidos, somando todas as tentativas (fatia 3.5).</summary>
        public int sectorsCompleted;
        /// <summary>Setor 1 vencido mais rápido, em segundos de jogo; 0 = nenhum ainda (fatia 3.5).</summary>
        public float bestClearSeconds;
        /// <summary>Ciclo inteiro mais rápido, em segundos de jogo; 0 = nenhum ainda (save versão 2).</summary>
        public float bestCycleSeconds;
        /// <summary>Moeda e melhorias permanentes do corpo (fatia 4.1b).</summary>
        public BodyProgress body = new BodyProgress();
        /// <summary>O final trágico foi visto (fatia 4.3). Ausente nos saves antigos: lê como falso.</summary>
        public bool firstCycleCompleted;
    }

    /// <summary>Moeda e compras das melhorias do corpo (fatia 4.1b).</summary>
    [Serializable]
    public sealed class BodyProgress
    {
        public int currency;
        public List<BodyPurchase> purchases = new List<BodyPurchase>();
    }

    /// <summary>Uma melhoria do corpo comprada e quantas vezes.</summary>
    [Serializable]
    public sealed class BodyPurchase
    {
        public string id;
        public int level;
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
    /// Regras da bíblia para as memórias (lógica pura, sem Unity). A 1 sai na primeira reimpressão; as outras vêm dos
    /// gatilhos de cada setor (<see cref="SectorMemories"/>): entrar, metade, vencer o chefão e "Avanço". Uma tentativa que
    /// foi mais longe que a melhor anterior libera a próxima memória de avanço, uma só, na porta do setor seguinte ou na
    /// reimpressão, o que vier primeiro. Morrer sem avançar não libera memória, só rende fala da Voz.
    /// </summary>
    public sealed class StoryProgress
    {
        public const int FirstReprintMemory = 1;
        public const int MidpointMemory = 4;
        public const int BossMemory = 7;
        /// <summary>A esposa, diante dela a caminho do botão (a fatia 4.3 dispara; nenhuma regra de avanço a libera).</summary>
        public const int WifeMemory = 21;
        /// <summary>Depois de apertar o botão: fecha o primeiro ciclo (os créditos da fatia 4.3 disparam).</summary>
        public const int FinalMemory = 22;
        /// <summary>Memórias do primeiro ciclo inteiro.</summary>
        public const int TotalMemories = 22;

        // A melhor marca quando a tentativa em curso teve a primeira conferência; nula entre tentativas.
        CycleDepth? baseline;
        bool advancedThisAttempt;

        public StoryProgress(ProgressData data = null, IReadOnlyList<SectorMemories> sectors = null)
        {
            Data = data ?? new ProgressData();
            Sectors = sectors ?? SectorMemories.FirstSectorOnly();
        }

        public ProgressData Data { get; }

        /// <summary>Gatilhos de memória de cada setor, na ordem (posição 0 = setor 1).</summary>
        public IReadOnlyList<SectorMemories> Sectors { get; set; }

        /// <summary>O mais longe que qualquer tentativa foi.</summary>
        public CycleDepth Best => Data.bestDepth < 0 || Data.deepestSector <= 0 ? CycleDepth.None : new CycleDepth(Data.deepestSector, Data.bestDepth);

        SectorMemories MemoriesOf(int sector) => Sectors != null && sector >= 1 && sector <= Sectors.Count ? Sectors[sector - 1] : null;

        /// <summary>Algo do progresso mudou (o salvamento em disco escuta para gravar).</summary>
        public event Action Changed;

        void Notify() => Changed?.Invoke();

        /// <summary>Quem mexeu em <see cref="ProgressData.body"/> (moeda, compras) avisa para o salvamento gravar.</summary>
        public void NotifyChanged() => Notify();

        /// <summary>Sala em que o setor chega à metade: a de índice (tamanho / 2) da sequência.</summary>
        public static int MidpointRoom(int sequenceLength) => sequenceLength / 2;

        /// <summary>O primeiro ciclo foi concluído (final trágico visto).</summary>
        public bool FirstCycleCompleted => Data.firstCycleCompleted;

        /// <summary>Marca "primeiro ciclo concluído" e avisa o salvamento.</summary>
        public void CompleteFirstCycle()
        {
            if (Data.firstCycleCompleted) return;
            Data.firstCycleCompleted = true;
            Notify();
        }

        public bool IsUnlocked(int memory) => Data.unlockedMemories.Contains(memory);
        public bool IsSeen(int memory) => Data.seenMemories.Contains(memory);

        /// <summary>Libera uma memória; falso se já estava liberada (ou se o número não existe: 0 = gatilho sem memória).</summary>
        public bool Unlock(int memory)
        {
            if (memory < 1 || memory > TotalMemories || IsUnlocked(memory)) return false;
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

        /// <summary>O jogador entrou numa sala da sequência do setor; na metade libera a memória dela.</summary>
        public bool OnRoomEntered(CycleDepth at, int sequenceLength)
        {
            if (sequenceLength < 2 || at.Room < MidpointRoom(sequenceLength)) return false;
            return Unlock(MemoriesOf(at.Sector)?.midpoint ?? 0);
        }

        /// <summary>O chefão do setor caiu: libera a memória dele.</summary>
        public bool OnBossDefeated(int sector) => Unlock(MemoriesOf(sector)?.boss ?? 0);

        /// <summary>
        /// O jogador passou pela porta para <paramref name="nextSector"/> sem morrer. Conta o setor vencido, guarda a marca e
        /// libera a memória de entrada e, se a tentativa já foi mais longe que a melhor anterior, a de avanço.
        /// </summary>
        public AttemptResult OnSectorDoor(int nextSector)
        {
            Data.sectorsCompleted++;
            int advance = Reach(new CycleDepth(nextSector, 0));
            Unlock(MemoriesOf(nextSector)?.entry ?? 0);
            Notify();
            return new AttemptResult(advancedThisAttempt, advance, null);
        }

        /// <summary>
        /// A tentativa acabou em <paramref name="depth"/>, por morte ou por vencer o último setor (<paramref name="completed"/>).
        /// A reimpressão libera a memória 1; ir além da melhor marca anterior libera a próxima de avanço, se a porta de um
        /// setor ainda não a liberou nesta mesma tentativa.
        /// </summary>
        public AttemptResult EndAttempt(CycleDepth depth, bool completed)
        {
            Data.attempts++;
            Unlock(FirstReprintMemory);
            int advance = Reach(depth);
            bool advanced = advancedThisAttempt;
            AbandonAttempt();
            if (completed) Data.sectorsCompleted++;
            Notify();
            VoiceEvent? voice = completed ? (VoiceEvent?)null : advanced ? VoiceEvent.DeathAdvance : VoiceEvent.DeathNoAdvance;
            return new AttemptResult(advanced, advance, voice);
        }

        /// <summary>A tentativa em curso foi largada (menu): a próxima se compara com a marca como ela está.</summary>
        public void AbandonAttempt()
        {
            baseline = null;
            advancedThisAttempt = false;
        }

        /// <summary>
        /// Registra a marca e devolve a memória de avanço liberada (0 = nenhuma). A comparação é com a melhor marca de ANTES
        /// da tentativa; a primeira tentativa de todas só fixa a marca.
        /// </summary>
        int Reach(CycleDepth depth)
        {
            baseline ??= Best;
            if (depth > Best)
            {
                Data.deepestSector = depth.Sector;
                Data.bestDepth = depth.Room;
            }
            if (advancedThisAttempt || baseline.Value.IsNone || !(depth > baseline.Value)) return 0;
            advancedThisAttempt = true;
            for (int sector = 1; sector <= depth.Sector; sector++)
                foreach (int memory in MemoriesOf(sector)?.advance ?? Array.Empty<int>())
                    if (Unlock(memory)) return memory;
            return 0;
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

        /// <summary>Anota o tempo de um ciclo inteiro vencido; true se é o novo recorde.</summary>
        public bool RecordCycleTime(float seconds)
        {
            if (seconds <= 0f || (Data.bestCycleSeconds > 0f && seconds >= Data.bestCycleSeconds)) return false;
            Data.bestCycleSeconds = seconds;
            Notify();
            return true;
        }

        /// <summary>Anota o tempo até vencer o setor 1; true se é o novo recorde.</summary>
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
