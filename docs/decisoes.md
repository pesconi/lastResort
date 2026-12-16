# Decisões

Técnicas: decididas pelo maestro/sessão. Produto, dinheiro ou irreversível: ficha ao dono.

## Etapa 0

- **Unity 6000.6.7f1** (instalada em Hub/Editor). Projeto a partir do modelo "URP Blank" da própria versão (URP 17.6.0). Gratuito.
- **Câmera isométrica fixa**: ortográfica, 30° de inclinação e 45° de giro, tamanho 8, a 30 unidades do alvo. Cena `Assets/Scenes/Vazia.unity`, criada por `Assets/_Project/Editor/Etapa0.cs` (menu LastResort).
- **Teste de fumaça** `Etapa0.SmokeTest` (batch, sem `-quit`): entra em Play 30 quadros e sai com código 1 se houver erro, ausência de câmera ortográfica ou URP inativo. Ignora a exceção de indexação de busca do próprio Editor em batch (`UnityEditor.Search.SearchInit`), que não é do projeto.
- **Pasta do projeto**: código próprio em `Assets/_Project/`.

## Etapa 1 (combate em cinza)

- **Cena** `Assets/Scenes/Combate.unity` (primeira do build), montada por `Assets/_Project/Editor/Etapa1.cs` (menu LastResort > Criar cena de combate). Recriar a cena não apaga os ajustes: os ScriptableObjects só são criados se não existirem. Sala 18x18 com muretas baixas e 2 pilares (cobertura e obstáculo); câmera fixa no centro.
- **Mira**: mouse projetado no chão. No controle, analógico direito; sem analógico, segue a direção do movimento e, parado, a frente atual. O modo acompanha o último aparelho usado.
- **Controles** (Input System, mapa montado em código em `PlayerInputReader`): mover WASD/setas/analógico esquerdo; atacar botão esquerdo do mouse, X (Oeste) ou RB; esquivar espaço, botão direito do mouse, A (Sul) ou LB.
- **Jogador**: CharacterController. Esquiva com invulnerabilidade curta e recarga; atravessa inimigos (`excludeLayers`) e projéteis enquanto invulnerável. Ataque corpo a corpo com preparação, impacto e recuperação legíveis; a esquiva cancela a recuperação; entrada guardada por 0,15 s. Ao levar golpe: empurrão, atordoamento curto e 0,5 s de invulnerabilidade.
- **Inimigos** (mesma cápsula cinza, NavMesh): perseguidor (aproxima e golpeia com avanço, aviso em disco vermelho) e atirador (mantém distância, procura linha de visão, aviso em linha de mira vermelha). Têm armadura durante preparação e impacto do golpe; fora disso o golpe do jogador cancela o ataque, empurra e atordoa. Dano alto: 3 golpes do perseguidor matam o jogador.
- **Sala**: ao morrer, a cena recarrega (o jogador é "reimpresso"); ao limpar os 2 inimigos, "Sala limpa" e recarrega. Mortes e salas limpas contam na interface (persistem entre recargas).
- **Impacto**: hit stop (timeScale 0 por frações de segundo em tempo real), empurrão, piscar de cor (MaterialPropertyBlock) e tremor leve de câmera; valores em `AjustesImpacto`.
- **Ajustes** em `Assets/_Project/Dados`: `AjustesJogador`, `AjustesPerseguidor`, `AjustesAtirador`, `AjustesImpacto`, `AjustesSala`.
- **NavMesh**: pacote AI Navigation 2.0.16 (gratuito), assada pelo construtor da cena e salva em `Assets/Scenes/Combate_NavMesh.asset`.
- **Camadas**: 8 Jogador, 9 Inimigo, 10 Projetil.
- **Código**: assembly `LastResort.Runtime` (Core lógico puro, Data, Combat, Feedback, Player, Enemies, Room). Sem GetComponent em laço quente (registro colisor→combatente); projéteis em pool; nada alocado por quadro. Interface IMGUI provisória (descartável).
- **Testes**: EditMode (Test Framework 1.8.0) para a lógica pura: recarga, vida, tempos do golpe, esquiva, empurrão, mira relativa à câmera.
- **Teste de fumaça** `Etapa1.SmokeTest`: 10 s de jogo com o jogador parado; exige perseguidor andando, inimigos acertando o jogador e zero erros (passa por golpe, tiro, morte e reimpressão). Base comum em `Editor/SmokeRunner.cs`, que agora conta também os erros dos `Awake` da cena.
- **Armadilha registrada**: no construtor, abrir cena nova em modo Single descarrega assets recém-criados; por isso a cena é criada antes de materiais, ajustes e prefab.

## Decisão do dono (2026-12-15)

- **Não usar o StudioKit** (kit de jogos mobile): removido do projeto. Interface, áudio, saves e medição serão feitos aqui quando a etapa precisar. No futuro pode haver um kit de jogos PC, mas não agora.

## Etapa 2 (teste de estilo)

- **Cena separada**: `Assets/Scenes/Estilo.unity` é gerada a partir de `Combate.unity` pelo menu "LastResort/Criar cena de estilo" (`Assets/_Project/Editor/Etapa2.cs`). A cena de combate não muda. O visual fica por cima do combate e não altera nenhum comportamento. A cena reaproveita o `Combate_NavMesh`, porque a geometria jogável é a mesma e o cenário decorativo não tem colisores (a visão dos inimigos usa a camada padrão).
- **Arte 100% própria**:
  - shaders próprios em `Assets/_Project/Shaders`: Silhueta (preto com contorno de luz) e Atmosfera (feixes e neblina);
  - texturas e malhas geradas por código em `Assets/_Project/Arte`;
  - primitivas, pós-processamento do URP e a fonte LegacyRuntime da própria Unity.
  Não entrou nenhum asset de terceiros nem serviço externo.
- **Ajustes em ScriptableObject**:
  - contorno, olho, falha do filtro e flash quente ficam em `Dados/AjustesEstilo.asset`;
  - os perfis de pós-processamento ficam em `Dados/Pos/` (base, falha e memória).
- **Memória ilustrada**: `Dados/Memoria01.asset` (MemoryData). Por enquanto a ilustração é **provisória**, gerada por código e marcada na tela com o selo "PLACEHOLDER". Para trocar, basta pôr a ilustração final no campo Sprite `illustration` e desmarcar `illustrationIsPlaceholder`. A memória abre com a tecla M e na reimpressão (morte), com o jogo pausado.
- **Filtro falhando**: o `FilterGlitch` faz aberração cromática, distorção, faixas na tela e um flash quente nos contornos. Dispara a cada inimigo morto e, de vez em quando, sozinho.
- **Validação**:
  - `-executeMethod LastResort.EditorTools.Etapa2.SmokeTest`, sem `-quit`;
  - as capturas em `docs/estilo/` vêm de `-executeMethod LastResort.EditorTools.Etapa2.Capturas`, também sem `-quit`.
- **Continuam abertas com o dono**: comprar ou não um kit de cenário e a licença da biblioteca de animações. Se as capturas convencerem, nenhuma compra é necessária para seguir.

## Etapa 3.1 (gerador e sequência de salas)

- **Uma cena para o setor**: `Assets/Scenes/Setor1.unity` é gerada a partir de `Estilo.unity` pelo menu "LastResort/Etapa 3.1 - Criar cena do setor" (`Editor/Etapa3.cs`). A casca da sala (chão, paredes, cenário, luz e pós da etapa 2) é a mesma em todas as salas. Cada sala feita à mão é um objeto "Layout" (`RoomLayout`) com seus obstáculos, seus pontos de inimigo e sua malha de navegação própria, gravada em `Assets/Scenes/Setor1/NavMesh_NN.asset`. Em jogo, `RoomLoader` liga só o layout da sala da vez e cria os inimigos a partir de moldes desligados (o perseguidor e o atirador vestidos da etapa 2).
- **Salas desta fatia**: a cápsula de impressão (índice 0, sem inimigos) e 5 salas de combate em cinza (porão de carga = a sala da etapa 1, corredor de contêineres, doca, esteira, pilha de carga), com misturas diferentes de perseguidores e atiradores. As demais salas e o acabamento visual entram na fatia 3.2.
- **Gerador**: `Core/SectorGenerator` (lógica pura, testada em EditMode). A mesma semente dá sempre a mesma sequência; o setor tem de 8 a 10 salas; a cápsula vem primeiro e só uma vez; as salas de combate saem de um "saco" (todas aparecem antes de alguma repetir) e nunca a mesma duas vezes seguidas.
- **Tentativa**: `Room/RunState` guarda a semente, a sequência e a sala atual entre recargas da cena. A sala troca recarregando a cena (mais simples e sem lixo de estado). Morrer reimprime: nova semente, de volta à cápsula, vida cheia.
- **Porta**: `Room/RoomExit`, na parede norte. Fica fechada (barras quentes) enquanto há inimigos e abre (luz fria) quando a sala é limpa; passar por ela leva à próxima sala. Na cápsula, ela já começa aberta.
- **Vida entre salas**: a vida do jogador vai junto para a próxima sala (não recarrega a cada sala). Isso é regra de setor, não muda o combate aceito na etapa 1: golpe, esquiva, dano e inimigos seguem iguais. As cenas `Combate` e `Estilo` (sem porta) mantêm o comportamento antigo: sala limpa ou morte recarrega a própria sala.
- **Fim do setor por enquanto**: depois da última sala, a porta começa um setor novo. O chefe entra na fatia 3.3.
- **Validação**: testes EditMode `SectorGeneratorTests` e a fumaça `-executeMethod LastResort.EditorTools.Etapa3.SmokeTest` (sem `-quit`). A fumaça atravessa 4 salas e, em cada sala de combate, confere os inimigos na malha, a porta fechada e depois aberta, e a vida levada para a sala seguinte. Por fim mata o jogador e confere a volta à cápsula com uma tentativa nova.

## Etapa 3.2 (terceiro inimigo e melhorias)

- **Terceiro inimigo, o Aríete** (`Enemies/RamEnemy`, ajustes em `Dados/AjustesAriete.asset`): um bruto lento e com armadura enquanto ataca. Usa o mesmo esqueleto dos outros (colisor, agente, combate, tingimento e olho), mas tem corpo próprio: tronco largo e baixo, corcunda, cabeça afundada, braços grossos e uma placa de impacto no peito. Anda pesado e balançando (`Enemies/LumberGait`, que inclina e balança só o visual). O ataque é uma investida em linha reta. O aviso é uma faixa quente no chão, do tamanho exato do caminho da investida, que fica acesa durante a preparação (0,95 s). A investida para ao bater no jogador ou numa parede. O molde é montado por código a partir do perseguidor vestido da etapa 2 (`Editor/Etapa3_2.BuildRamTemplate`). Sem asset de terceiros.
- **Sorteio**: o Aríete entra em 2 das 5 salas. Na esteira, ele substitui o perseguidor do meio (a sala ficou com 2 perseguidores e 1 Aríete). Na pilha de carga, ele é um inimigo a mais. Assim a dificuldade das salas fica parecida com a da 3.1.
- **Melhorias: as 20 do teto foram entregues**, em `Dados/Melhorias/*.asset` (UpgradeData), listadas em `Dados/CatalogoMelhorias.asset`. Cada melhoria é só número: multiplica ou soma um campo do `PlayerTuning` (dano, velocidade, vida máxima, tempos do golpe, alcance, raio, arco, empurrão, avanço, esquiva, invulnerabilidade, atordoamento). Três delas trocam uma coisa por outra (Fúria de vidro, Pesado, Ágil). Os valores padrão estão em `Data/UpgradeCatalogDefaults` e o editor nunca sobrescreve um asset que já existe.
- **Como se aplicam**: `UpgradeMath.Apply` gera uma cópia do `PlayerTuning` com as melhorias da tentativa, com limites que impedem valores absurdos. O asset base nunca muda. Por isso o combate aceito na etapa 1 continua igual: as cenas `Combate` e `Estilo` e a tentativa sem melhorias jogam exatamente como antes. Quando a vida máxima sobe, a vida atual sobe junto. Quando desce, a vida atual fica dentro do novo máximo.
- **Tela de escolha** (`Room/UpgradeScreen`, interface provisória em IMGUI): abre quando a sala é limpa, com 3 melhorias sorteadas que ainda não foram pegas, e pausa o jogo. A escolha é por teclado (1–3, setas ou A/D e Enter), controle (direcional e botão sul) ou mouse. Ela não abre na última sala nem com o jogador morto. A porta abre ao limpar a sala, como antes, e a tela fica na frente até a escolha.
- **Tentativa**: as melhorias ficam em `RunState` e são aplicadas de novo a cada sala, porque trocar de sala recarrega a cena. Morrer (reimpressão) zera tudo. Para os testes, `RunState.NewRun(pool, seed)` aceita uma semente fixa.
- **Validação**:
  - testes EditMode `UpgradeTests` (efeitos, limites, sorteio, reimpressão, catálogo com 20);
  - fumaça `-executeMethod LastResort.EditorTools.Etapa3_2.SmokeTest`, sem `-quit`. Ela entra numa sala com o Aríete e espera ele acertar o jogador depois de mostrar o aviso. Depois mata o Aríete, escolhe a primeira melhoria e confere os números do jogador nesta sala e na seguinte.
  - A fumaça `Etapa3.SmokeTest` escolhe a primeira melhoria quando a tela abre.

## Etapa 3.3 (chefão 1: chefe de segurança)

- **O chefão** (`Enemies/BossEnemy`) é o chefe de segurança num traje pesado, no mesmo esqueleto dos outros inimigos: colisor, agente, combate, tingimento e olho. O corpo é feito em código, sem asset de terceiros: pernas grossas, tronco de caixa com placa no peito e mochila, ombreiras largas, antebraços com lançadores e capacete com visor (o visor é o olho que acende). Ele anda pesado, como o Aríete (`LumberGait`). O molde é montado em `Editor/Etapa3_3.BuildBossTemplate`.
- **Fases guiadas pela vida** (`Core/BossPhaseMachine`, uma classe pura com testes): limiares em 66% e 33%, o que dá 3 fases. A fase só avança e avança uma por vez, mesmo num golpe grande. Cada troca é uma pausa de 1,2 s com um anel e uma coluna acesos em volta dele. A barra (`Room/BossHud`) mostra o nome, a fase e as marcas dos limiares.
- **Golpes, cada um com aviso no chão que fica aceso durante toda a preparação**:
  - Soco de perto (círculo à frente): desde a fase 1.
  - Investida em linha reta (faixa do tamanho do caminho): de longe, desde a fase 1.
  - Pisão em área (disco em volta dele): a partir da fase 2.
  - Rajada de 5 tiros em leque dos lançadores (lançadores acesos e três raios no chão): a partir da fase 3, de longe.
  - A cada fase ele anda mais rápido e espera menos entre golpes.
  - Ele não cambaleia enquanto ataca: tem armadura nesse momento, como o Aríete.
- **Números** em `Dados/AjustesChefeBase.asset` (EnemyTuning: vida 520, movimento etc.) e `Dados/AjustesChefe.asset` (BossTuning: limiares, golpes, tempos por fase). O editor nunca sobrescreve um asset que já existe.
- **EnemyBrain ganhou três ganchos virtuais** (`MoveSpeed`, `NextCooldown`, `OnAttackEnded`). Os valores padrão são exatamente o comportamento de antes, então perseguidor, atirador e Aríete não mudam. Isto não altera o combate da etapa 1: os ganchos só servem para o chefão trocar velocidade e espera por fase e apagar seus avisos quando o golpe acaba ou é interrompido.
- **Sala do chefão**: é um sétimo layout ("Posto de segurança", arena aberta com dois blocos de cobertura) e é sempre a última sala do sorteio (`SectorGenerator.GenerateWithBoss`). Ela toma o lugar da última sala sorteada, então o setor continua com 8 a 10 salas contando a cápsula. A tela de melhoria não abre nela, porque é a última sala.
- **Fim do setor** (`Room/SectorEndScreen`, interface provisória em IMGUI): com o chefão morto, a porta abre. Passar por ela mostra "Fim do setor 1", diz que a porta do setor 2 ainda está selada, mostra as salas limpas e as mortes, pausa o jogo e oferece recomeçar (Enter, R ou botão sul). Recomeçar abre uma tentativa nova na cápsula. Isso é o provisório pedido no plano até o setor 2 existir. Morrer continua reimprimindo como antes.
- **Ajuste lateral**: `EditorBuildSettings` apontava para um GUID antigo de `Setor1.unity`. Agora aponta para o GUID atual. O `.meta` da cena manteve o GUID que já estava no repositório.
- **Validação**:
  - testes EditMode `BossPhaseMachineTests` e `SectorGeneratorTests` (chefão sempre no fim e só no fim);
  - fumaça `-executeMethod LastResort.EditorTools.Etapa3_3.SmokeTest`, sem `-quit`. Ela atravessa o setor até o chefão e confere a barra e o aviso de cada golpe. Derruba a vida em degraus pelas três fases, esperando ver o pisão na fase 2 e a rajada (com projéteis no ar) na fase 3. Depois mata o chefão e confere a sala limpa sem tela de melhoria, a tela de fim do setor com o jogo parado e o recomeço na cápsula com tentativa nova.

## Etapa 3.4: memórias 1 a 7 e falas da Voz

- **Memórias**: `Memoria01..07` em `Dados/`, listadas em `Dados/CatalogoMemorias.asset`. Os textos só repetem o que a bíblia (`docs/historia.md`) diz que cada memória mostra, sem fato novo. Ilustrações (`Arte/Memorias/MemoriaNN_placeholder.png`, geradas) e narrações são **provisórias**: `illustrationIsPlaceholder` e `narrationIsPlaceholder` marcam isso, a tela mostra o carimbo, e `MemoryData` ganhou `narrationAudio` para a voz final entrar no mesmo campo. A tela de memória é a da etapa 2 (`MemoryOverlay`); sem catálogo ela se comporta como antes.
- **Quando cada memória libera** (regra em `Core/StoryProgress`, lógica pura e testada):
  - 1: na primeira reimpressão (primeira morte);
  - 4: ao entrar na metade do setor (sala de índice `tamanho/2`);
  - 7: ao vencer o chefão;
  - 2, 3, 5, 6: uma por "avanço", nessa ordem.
- **"Avanço"** (confirmado pelo dono via maestro): a sala mais profunda atingida na tentativa é maior que o recorde. A primeira tentativa só define o recorde (não conta como avanço). Concluir o setor também conta, se bater o recorde. Ordem 2,3,5,6 é escolha simples minha (a bíblia não define); trocar é editar `StoryProgress.AdvanceOrder`.
- **Quando aparecem**: as pendentes entram em fila e abrem na cápsula da tentativa seguinte ou, as do fim, antes da tela de fim do setor (que espera a fila). Memória vista não repete sozinha; a tecla M revê as liberadas.
- **Voz** (`Room/VoiceBanner`, faixa no pé da tela, texto + áudio opcional): `VoiceLineData` em `Dados/Voz/`, catálogo `Dados/VozSetor1.asset`. Eventos: começo, morte sem avançar, morte com avanço, aviso do chefão, chefão vencido. A fala escolhida é a menos dita do evento. **"Morrer sem avançar só rende fala"**: sem memória nova e sem tela de memória. Todos os 11 textos são provisórios (`textIsPlaceholder`), curtos e escritos por mim; o dono escreve ou aprova os reais.
- **Progresso**: `StoryState` (estático, como `RunState`) guarda um `ProgressData` serializável (liberadas, vistas, contagem de falas, recorde, tentativas). A gravação em disco fica para a 3.5; é só serializar esse objeto.
- **Mudanças em código aceito** (só ganchos, sem mudar números nem combate): `RoomDirector` avisa o `StoryState` (entrada de sala, chefão morto, morte, fim do setor); `SectorEndScreen` espera a fila de memórias; smoke da 3.3 teve o tempo do passo 5 subido de 3 s para 15 s por causa dessa espera.
- **Fato do jogo**: morrer na cápsula não é possível (sala sem inimigos ignora a morte), então a menor profundidade de morte é a sala 1.
- **Ajuste lateral**: regenerar `Setor1.unity` troca o GUID do `.meta`; restaurei o GUID antigo para manter o `EditorBuildSettings`.
- **Validação**: testes EditMode `StoryProgressTests` (57 no total, todos passam); fumaça `Etapa3_4.SmokeTest` (sem `-quit`): quatro tentativas (morre na sala 1, na 2, na 1 sem avançar, e atravessa o setor), confere falas, que só a tentativa que foi mais longe libera memória, que a morte sem avanço só rende fala, que 4 e 7 entram e abrem antes da tela de fim. Etapa0/1/2/3/3_2/3_3 continuam passando.
- **Aceite pendente do dono**: textos reais da Voz e, depois, narração e ilustração das memórias 2 a 7.

## Etapa 3.5: loop completo e ajuste

- **Menu mínimo** (`Room/MainMenu`, cena `Assets/Scenes/Menu.unity`, gerada por `Editor/Etapa3_5.CreateMenuScene`, índice 0 do build): Jogar, Continuar (só com save) e Sair. Teclado (setas/WASD, Enter/Espaço, Esc) e controle (direcional/analógico, botão sul, botão leste), em `Room/MenuInput`. Jogar sobre um save existente pede confirmação (o progresso recomeça). O menu mostra tentativas, memórias X/7, sala mais funda e melhor tempo.
- **Fluxo**: menu → setor → morte (reimpressão automática, como antes) ou vitória (tela de fim: Recomeçar ou Menu) → menu. **Pausa** (`Room/PauseScreen`, Esc ou Start durante a luta): Continuar ou Voltar ao menu. Voltar ao menu no meio registra a tentativa como "abandonou" e larga a tentativa (`RunState.Abandon`). Interface IMGUI provisória, como as outras telas.
- **Save** (`Core/ProgressStore`, lógica pura e testada): JSON simples `progresso.json` em `Application.persistentDataPath`, com `version` (hoje 1). Gravação atômica (arquivo `.tmp` e troca). Leitura nunca lança: arquivo ausente → progresso novo; arquivo ilegível, truncado, sem o bloco de progresso ou de versão desconhecida → progresso novo, e o arquivo ruim é guardado como `progresso.json.corrompido` (com aviso no log) para não se perder. Valores absurdos de um arquivo editado à mão são saneados (memórias fora de 1..7, vistas não liberadas, contagens negativas). Guardado: memórias liberadas e vistas, contagem de falas, recorde de sala, tentativas, setores completos e melhor tempo do setor. Grava a cada mudança do progresso (`StoryProgress.Changed`).
- **Disco só pelo menu** (`Room/Persistence`): o save liga quando o jogo começa pelo menu (Jogar ou Continuar). Abrir `Setor1.unity` direto no Editor continua jogando sem save, como nas fatias anteriores; assim as fumaças antigas, que pressupõem progresso zerado, não tocam no disco.
- **Relatório de medição** (`Core/AttemptReport`, `Room/AttemptLog`): uma linha JSON por tentativa em `<persistentDataPath>/medicao/tentativas.jsonl`, só local, nada enviado. Tem data, semente, salas da sequência, sala mais funda, salas limpas, tempo real e de jogo, dano e golpes sofridos, desfecho (morte, setor completo, abandonou) e causa da morte (quem deu o último golpe: nome do inimigo, com "(tiro)" ou "(rajada)" para projéteis), mais tempo, dano e golpes por sala. Para isso `HitInfo` ganhou o campo opcional `source` (só um rótulo; não muda dano, empurrão nem nenhum número do combate).
- **As 12 salas do setor 1** = cápsula + 10 salas de combate + chefão. Novas, no mesmo visual cinza da 3.1 e com os mesmos três inimigos: pátio de guindastes (2 perseguidores, 1 atirador, 1 Aríete), câmara fria (3 atiradores e 1 perseguidor entre três blocos baixos), linha de inspeção (3 perseguidores e 1 atirador, barreira baixa no meio), depósito de lacres (2 Aríetes e 1 atirador) e antecâmara (2 perseguidores, 2 atiradores e 1 Aríete, a mais cheia). Cada tentativa continua sorteando de 8 a 10 salas (cápsula, combate, chefão por último), agora de um saco de 10 salas de combate.
- **Dificuldade e duração**: nenhum número de combate mudou nesta fatia (o combate da etapa 1 foi aceito pelo dono e não há medição real para justificar mexer). A dificuldade sobe pela composição: as salas novas têm 3 a 5 inimigos (as antigas têm 2 a 4), então uma tentativa média fica mais cheia. A meta de ~30 minutos não dá para confirmar em batch (o jogador automático mata tudo na hora); o relatório de medição existe para isso e a 3.6 mede com gente jogando. Se a medição mostrar tentativas curtas demais, os botões são, nesta ordem: tamanho do sorteio (`SectorGenerator`, hoje 8 a 10 pelo plano), inimigos por sala (os `Specs` em `Editor/Etapa3.cs`) e os ajustes em `Dados/`.
- **Ajuste lateral**: regenerar `Setor1.unity` troca o GUID do `.meta`; restaurei o GUID antigo (`bf4522ed…`) para manter o `EditorBuildSettings`. As malhas das salas são gravadas por índice (`NavMesh_NN`), então `NavMesh_06` agora é o pátio de guindastes e o chefão é `NavMesh_11`.
- **Validação**: testes EditMode `ProgressStoreTests` (ida e volta, ausente, corrompido em 6 formas, truncado, versão futura, sanear, arquivo antigo, relatório) e `SectorRoomsTests` (12 salas únicas, cápsula vazia, chefão por último, cada sala com malha gravada e pontos de inimigo válidos); fumaça `Etapa3_5.SmokeTest` (sem `-quit`): menu sem save → Jogar → setor inteiro com jogador automático (passando pela pausa) → tela de fim → confere no disco o progresso e o relatório (1 linha, salas iguais às visitadas) → Menu → Continuar libera e recarrega o progresso. Usa uma pasta temporária, apagada no fim.

## Etapa 3.6: teste com outra pessoa

- **Build** (`Editor/Etapa3_6.Build`, `-executeMethod`, sem `-quit`): Windows 64 bits, cenas de `EditorBuildSettings` com o Menu primeiro. Saída fora do repositório, em `C:\Projects\lastResort-builds\teste-3-6\LastResort.exe` (opção `-buildOutput` muda o caminho). Binários nunca entram no git. Resultado: 109 MB, 0 erros, 0 avisos, 133 s. Removida a pasta `LastResort_BackUpThisFolder_ButDontShipItWithYourGame` (símbolos de depuração) antes de zipar.
- **Pacote**: `C:\Projects\lastResort-builds\LastResort-teste-3-6.zip` (cerca de 40 MB), com `LEIA-ME.txt` em português (abrir, controles de teclado e controle, jogo de teste com arte e textos provisórios, onde ficam os arquivos, como mandar o relatório). Nada é enviado automaticamente. Caminho dos dados: `C:\Users\<usuário>\AppData\LocalLow\Jungle Degree\LastResort` (`progresso.json`, `medicao\tentativas.jsonl`); vem de `companyName` Jungle Degree e `productName` LastResort, que já estavam preenchidos. O Windows pode avisar "app não reconhecido" (sem assinatura); o LEIA-ME explica.
- **Roteiro**: `docs/teste-3-6.md` (preparação, o que não explicar, o que anotar, 5 perguntas, leitura de `tentativas.jsonl`).
- **Código de jogo, números, textos e PlayerSettings**: nada alterado. Só foi adicionado o método de editor da build.
- **Validação antes da build** (cópia `lr-batch-31`, pois o Editor do dono estava aberto): compilação, 89 testes EditMode e fumaças 0, 1, 2, 3, 3_2, 3_3, 3_4, 3_5, todos com saída 0.
- **Verificado na build**: abre sem exceções com `-batchmode -nographics` (15 s) e em janela com GPU real (12 s, log sem erros). **Não verificado**: jogar uma tentativa dentro do executável, entrada de teclado e controle, e a gravação em disco no player (só testadas no Editor pela fumaça 3.5). O dono deve fazer uma tentativa no `.exe` antes de mandar a outra pessoa.
- **Aceite pendente do dono**: outra pessoa joga cerca de 1 hora e quer continuar. A etapa 3 só fica concluída com isso.

## Etapa 3.6b: controles no menu e remapeamento

- **Pedido do dono (2026-12-16)**: a dica de controles fixa no pé da tela cobria a legenda da Voz. Saiu da tela de jogo; os controles passaram para o menu, com troca de teclas (o dono autorizou, mesmo fora do teto do plano).
- **Tela de jogo**: `CombatHud` não desenha mais a dica. Conferidas as telas de melhoria, pausa, fim do setor e memória: nenhuma tem texto fixo no pé da tela (a faixa da Voz é a única); a memória é uma tela uGUI própria.
- **Tela "Controles"** (`Room/ControlsScreen`, classe simples sem cena nova): aberta pelo item "Controles" do menu e da pausa; mesma navegação (setas/WASD/direcional, Enter/botão sul, Esc/Start ou botão leste voltam). Lista cada ação com a tecla ou o botão atual, em "Teclado e mouse" e "Controle". Selecionar uma ação e apertar a nova tecla ou botão troca (`PerformInteractiveRebinding`); Esc (teclado) ou Start (controle) cancela a escuta. Há "Restaurar padrão" e "Voltar". Interface IMGUI provisória, como o resto.
- **Ações trocáveis** (`Player/ControlScheme`, 11 casas): mover cima/baixo/esquerda/direita (teclado), atacar e esquivar (teclado/mouse, mais a 2ª opção de esquivar), atacar e esquivar (controle, mais a 2ª opção de cada). **Fixas**: setas, mira com mouse e analógico direito, analógico esquerdo, pausa (Esc/Start), M (rever memórias) e 1/2/3 (melhorias). Os padrões são os de antes (WASD, mouse, Espaço/botão direito, controle igual).
- **Conflito = troca**: se outra casa do mesmo tipo de aparelho já usa a tecla, as duas trocam de tecla e a tela avisa ("Esquivar e Atacar trocaram"). Mais simples e claro que bloquear; teclado e controle nunca conflitam entre si.
- **Arquivo**: `controles.json` em `Application.persistentDataPath`, ao lado de `progresso.json`, versionado (hoje 1), gravação atômica, só guarda o que difere do padrão (sem trocas, o arquivo some). Leitura nunca lança: ausente, ilegível, truncado, sem bloco ou de versão desconhecida → padrões, e o ruim é guardado como `controles.json.corrompido`; entradas absurdas são descartadas. Formato próprio `{action, index, path}` em vez de `SaveBindingOverridesAsJson`, porque os mapas são montados em código e os IDs das ligações mudam a cada execução. Carrega no início do jogo (`BeforeSceneLoad`), inclusive ao abrir uma cena de jogo direto no Editor.
- **Combate e números**: nada mudou. `PlayerInputReader` agora pede o mapa a `ControlScheme.CreateMap` (mesmo mapa de antes mais as trocas) e reaplica ao receber a troca.
- **Fumaça** `Etapa3_6b.SmokeTest` (sem `-quit`): menu → Controles → troca real de "Esquivar" por um teclado virtual (tecla Q) → grava → apaga da memória e recarrega → confere a tecla efetiva no mapa, a troca por conflito, "Restaurar padrão" e o arquivo removido. Em batch o Editor não processa eventos de teclado por padrão; a fumaça liga `IgnoreFocus`, `ProcessEventsInDynamicUpdate` e `AllDeviceInputAlwaysGoesToGameView` e restaura tudo no fim. Usa pasta temporária (`Persistence.FolderOverride`).
- **Validação**: 106 testes EditMode (17 novos, `ControlsTests`: ida e volta, ausente, corrompido em 7 formas, entradas absurdas, padrões iguais ao mapa antigo, troca, aparelhos distintos, voltar ao padrão remove a troca) e fumaças 0, 1, 2, 3, 3_2, 3_3, 3_4, 3_5 e 3_6b, todas com saída 0. O asmdef de testes passou a referenciar `Unity.InputSystem`.
- **Build e pacote**: refeitos com `Etapa3_6.Build` (sem erros), pasta de símbolos removida, zip regenerado com o jogo, `LEIA-ME.txt` (agora diz que os controles ficam no menu em "Controles" e podem ser trocados; parágrafos "COMO TESTAR" e "FORMULARIO" mantidos) e `formulario-teste.html` na raiz. Abre sem exceções com `-batchmode -nographics` e em janela (12 s).
- **Não verificado**: a troca com teclado e controle reais e o fluxo da pausa dentro do `.exe` (só a troca virtual no Editor). O build regenera sozinho 4 arquivos de configuração do Unity (`PC_RPAsset`, `UniversalRenderPipelineGlobalSettings`, `GraphicsSettings`, `UnityConnectSettings`); foram descartados, não fazem parte da entrega.
- **Aceite pendente do dono**: abrir o jogo, ver "Controles" no menu e trocar uma tecla; conferir que a legenda da Voz aparece inteira.
