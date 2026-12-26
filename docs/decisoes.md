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

## Etapa 3.6c: sons provisórios

- **Pedido do dono (2026-12-16)**: o jogo não tinha efeito sonoro; um conjunto simples, grátis e provisório, só para exemplificar o que se quer antes de mandar o zip ao amigo. Autorizado fora do teto do plano; **sem música e sem outros sistemas**.
- **Origem dos sons**: todos **gerados por código do próprio projeto** (`Editor/Etapa3_6c.GerarSons`: ondas senoidal/quadrada/serra/triangular, ruído filtrado e envelopes, semente fixa, normalizado a 0,9). Nada baixado, nada de terceiros, nenhuma licença. **São provisórios**: servem para dar a ideia do estilo (retrô, seco); o som final será decidido pelo dono. WAV 16 bits mono 44,1 kHz em `Assets/_Project/Audio/Sfx/` (16 arquivos, ~0,07 s a 1,7 s; os longos são a morte do jogador, ~1,2 s, e a do chefe, ~1,7 s). O gerador é idempotente e não sobrescreve volumes já ajustados no catálogo.
- **Sons**: golpe do jogador, acerto no inimigo, dano no jogador, esquiva, morte de inimigo, morte do jogador, tiro do atirador (também o do chefe), aviso do Aríete, aviso do chefe, morte do chefe, sala limpa (vale como "porta abre"), melhoria escolhida, menu mover, menu confirmar, linha da Voz, memória. Matar um inimigo toca só a morte (não acerto + morte). A porta da cápsula (início da tentativa) não tem som.
- **Serviço** (`Feedback/AudioService`, estático, sem pacote externo): `AudioService.Play(SoundCue)` a partir do código existente; 10 `AudioSource` 2D em pool, num objeto oculto `DontDestroyOnLoad`, com `ignoreListenerPause` (toca com o tempo parado: menus e pausa); o mesmo som repetido em menos de 0,04 s é descartado; sem voz livre, rouba a mais antiga. Acertos e mortes vêm do evento `Combatant.AnyHit` (ligado em `BeforeSceneLoad`, pois é zerado no registro de subsistemas); os avisos de ataque via `EnemyBrain.WarningCue`. **Nenhum número de combate nem comportamento mudou.**
- **Catálogo**: `Data/AudioCatalog` (ScriptableObject) em `Assets/_Project/Dados/Resources/CatalogoAudio.asset`. A pasta `Resources` dentro de `Dados` é a escolha técnica para um serviço estático achar o catálogo sem referência de cena; cada entrada tem clipe, volume e variação de altura (±12% em golpe e acerto, menos nos demais). Trocar um clipe não pede código.
- **Volume mestre**: linha "Volume" na tela Controles (menu e pausa), setas esquerda/direita em passos de 10% (Enter dá a volta); toca um som de amostra ao mudar. Padrão 0,7. Guardado em **`opcoes.json` separado** de `controles.json` (`Core/OptionsStore`, versionado, gravação atômica, leitura tolerante: ausente ou corrompido volta ao padrão e guarda cópia `.corrompido`). "Restaurar teclas padrão" não mexe no volume.
- **Fumaça** `Etapa3_6c.SmokeTest` (sem `-quit`): menu (Jogo novo) → sala de combate → dano no jogador → inimigos mortos → sala limpa → melhoria escolhida → morte do jogador; usa `AudioService.Silent` (só conta, não toca), então não depende de placa de som. Confere cada chamada e que o catálogo tem clipe para todo som. Contagens da última execução: PlayerHurt 1, EnemyDeath 4, RoomCleared 1, UpgradeChosen 1, PlayerDeath 1, MenuConfirm 1, VoiceLine 1.
- **Validação**: compilação, 122 testes EditMode (16 novos em `AudioTests`: volume/ganho/altura, `opcoes.json` ida e volta, ausente e 6 formas corrompidas, resolução de clipes, contagem de sons, catálogo do projeto completo) e fumaças 0, 1, 2, 3, 3_2, 3_3, 3_4, 3_5, 3_6b e 3_6c, todas com saída 0.
- **Build e pacote**: refeitos com `Etapa3_6.Build` (sem erros), pasta de símbolos removida, zip regenerado com Python `zipfile` (arquivos na raiz, caminhos com `/`): jogo, `LEIA-ME.txt` (linha nova dizendo que os sons são provisórios e onde fica o volume; trechos "COMO TESTAR", "FORMULARIO" e Controles preservados) e `formulario-teste.html` (duas perguntas novas: "Os sons do jogo: ajudaram / indiferente / atrapalharam / não percebi" e "Algum som que faltou, incomodou ou gostou?"). O `.exe` abre sem exceções em `-batchmode -nographics` (25 s) e em janela real (14 s). As 4 alterações automáticas de configuração do Unity (`PC_RPAsset`, `UniversalRenderPipelineGlobalSettings`, `GraphicsSettings`, `UnityConnectSettings`) foram descartadas.
- **Não verificado**: como os sons **soam** (nenhum ouvido humano ainda, e o batch não toca áudio), o equilíbrio de volume entre eles e o volume real pela tela de Controles no `.exe`.
- **Aceite pendente do dono**: jogar uma tentativa, ouvir os sons nos momentos principais e dizer se o estilo serve como exemplo (e o que mudar).

## Etapa 3.6d: queda do `.exe` na 3ª sala

- **Sintoma (dono, 2026-12-16)**: o build 3.6c fechou ("Crash!!!") depois de 2 salas vencidas, ao entrar ou jogar a 3ª. `Player.log`: pilha gerenciada termina num quadro `<unknown>` chamado por `EnemyBrain:Update ()`; o minidump é `0xC0000005` (leitura de `0xFFFFFFFFFFFFFFFF`) dentro do `UnityPlayer.dll`, sem exceção nem aviso gerenciado antes. Ou seja, uma chamada nativa com **handle inválido (-1)** feita a partir de `EnemyBrain.Update` (candidatos: `agent.isOnNavMesh`/`speed`/`Move` num `NavMeshAgent` sem registro válido na NavMesh).
- **Não é do áudio da 3.6c**: `AudioService` só usa `AudioSource` do pool, com checagem de nulo; o diff `34802be..947a72e` não toca em navegação.
- **Reprodução**: **não reproduzida.** Piloto automático (`Scripts/Debug/AutoPlay.cs`, só liga com `-lr-autoplay`) num build de teste: ~500 trocas de cena (4 instâncias, tempo ×5, ~6 min) sem queda; verificação de "agente fora da NavMesh" no 1º quadro: 0 ocorrências. A causa **não está provada**.
- **Hipótese mais provável (não confirmada)**: corrida entre o `Awake` do `RoomLoader` (instancia os inimigos, cada um com `NavMeshAgent`) e o registro dos dados de NavMesh do `NavMeshSurface` do layout atual (`OnEnable`), em recargas de cena; um agente criado antes do registro fica com handle inválido e o `Update` chama o nativo.
- **Correção defensiva** (sem mexer em números nem comportamento): `EnemyBrain` desliga o agente no `Awake` e só o liga no `Start` (depois de todos os `NavMeshSurface`), com `Warp` para o ponto mais próximo da NavMesh (4 m) e aviso se não houver; flag `ready` e `AgentUsable` (`ready && agent.enabled && isOnNavMesh`) protegem `Update`, `MoveTo` e `Halt`; `ready=false` na morte antes de desligar o agente; `LumberGait` não lê `agent.speed` com agente desligado.
- **Instrumentação**: aviso `[EnemyBrain] ... fora da NavMesh` (nome, posição, cena) no `Player.log` se o caso reaparecer. Se o dono voltar a ver "Crash!!!", mandar `Player.log` e a pasta `Crashes`; o aviso (ou sua ausência) diz se a hipótese vale.
- **Teste**: `Etapa3_6d.SmokeTest` (sem `-quit`): menu → piloto automático (×4, áudio ligado) por 6 salas com trocas de cena e mortes de inimigos; falha com qualquer erro ou aviso de fora da NavMesh. Passou (6 salas, 7 cargas, 0 erros). `AutoPlay` isola a persistência numa pasta temporária (não toca nos arquivos reais do jogador).
- **Validação**: compilação, 122 testes EditMode e as fumaças 0, 1, 3, 3_2, 3_3, 3_4, 3_5, 3_6b, 3_6c, 3_6d, todas ok. Build e zip refeitos (`LEIA-ME`/formulário mantidos); o `.exe` do zip abre sem exceção.
- **Higiene**: durante a investigação o piloto automático escreveu em `medicao/tentativas.jsonl` e `progresso.json` do dono; foram restaurados ao estado anterior (só as 5 tentativas reais, progresso zerado).
- **Aceite pendente do dono**: jogar o novo zip por 3+ salas; se cair de novo, enviar `Player.log` + `Crashes`. A causa raiz só fica confirmada se a queda não voltar.

## Etapa 3.7a: cápsula e chefão 1 (ajuste depois do primeiro teste externo)

- **Objetivo na cápsula** (`Room/ObjectiveBeacon`): só na cápsula de uma tentativa; a luz da porta pulsa (4→10), uma seta de chevrons frios no chão (raiz "Seta Objetivo", montada em `Etapa3_7.Wire`) acende em sequência rumo à porta e a Voz mostra "A porta à frente está aberta. Vá até ela." (provisória, `voz_porta`, evento novo `VoiceEvent.Objective` no fim do enum). Tudo some a 3,5 u da porta. A fala é uma **dica** (`VoiceBanner.ShowHint/DismissHint`): não muda `LastEvent`, contador de falas nem progresso da história, espera a fala da história terminar e só sai nas 3 primeiras tentativas (depois a seta e a luz bastam).
- **Chefão mais forte** (só o que já existe; armadilhas **não** feitas, D-4a): reforços (perseguidores e atiradores) por 4 pontos "Ponto Add" nos flancos da arena (`RoomLayout.addSpawns`), em ondas por fase (`Core/BossWavePlanner`, lógica pura; `Room/BossWaves`; números em `Dados/AjustesOndasChefe`): fase 1 = 2 perseguidores + 1 atirador a cada 16 s (primeira onda aos 4 s), até 3 vivos; fase 2 = 2+1 a cada 12 s (2,5 s), até 4 vivos; fase 3 = 2+2 a cada 9 s (2 s), até 5 vivos. Com o limite cheio a onda espera vaga (vem encolhida se só couber parte; perseguidores primeiro). Pontos a menos de 4 u do jogador são pulados. Os reforços não contam para limpar a sala e somem quando o chefe morre (nenhum entra depois).
- **Tiro de longe**: `burstFromPhase` 2→0 e `burstCount` virou `burstCountByPhase` {1, 3, 5}: fase 1 = tiro único de longe (alterna com a investida), fase 2 = rajada de 3, fase 3 = rajada de 5 (antes só existia na fase 3, com 3). O asset `AjustesChefe` já existia e o `LoadOrCreate` não sobrescreve, então `Etapa3_7.EnsureAssets` grava os números novos nele.
- **Fumaças antigas**: `Etapa3_3.SmokeTest` não reclama mais de rajada antes da fase 3 (agora é o desenho). Outros números de combate: inalterados.
- **Validação**: compilação, 132 testes EditMode (10 novos, `BossWaveTests`) e `Etapa3_7.SmokeTest` (cápsula: seta/luz/fala e some na porta; 3 fases com reforços e tiro; limite de vivos; chefe morto sem reforços; tela de fim). **Falta o dono jogar** e dizer se o chefão ficou na dificuldade certa (a queixa do teste externo) e aprovar o texto da fala.

## Planejamento da etapa 4 e ajuste 3.7 (2026-12-16)

- **Plano**: seção "Etapa 4 em fatias" em `docs/plano.md` (3.7a, 3.7b, 4.1 a 4.10). A etapa 3 fica com aceite parcial (1 testador, menos de 15 min, nota 7, não pediu para continuar). O dono liberou a etapa 4 em paralelo ao ajuste.
- **Meta de medição** (técnica, decidida pelo maestro): vitória de um setor em 8 a 12 min de tempo real, e o chefão entre as 2 salas que mais matam no setor, medido em `tentativas.jsonl`. É a meta do plano (~30 min por tentativa completa) dividida pelos 3 setores. Números de combate só mudam citando essa medida.
- **Ondas dentro da sala e adds do chefão** (técnica, decidida pelo maestro): são a forma de dar duração e pressão sem passar do teto. Usam os mesmos inimigos e os pontos de surgimento que já existem, então não são mecânica nova. O sorteio fica em 8 a 10 salas, como manda o plano.
- **Melhorias sentidas pela apresentação** (técnica): ícone, número antes e depois e efeito visual (3.7c). Os valores só mudam na 4.10, com medida. Um piso de +20% foi descartado porque mudaria números sem medida.
- **Plano revisado por um segundo modelo (fable)**: a 3.7b foi dividida (3.7c), a 4.5 e a 4.8 podem virar duas sessões cada, e as fatias da D-4b foram adiantadas.
- **Formas dos 6 inimigos novos** (proposta do maestro, o dono pode trocar sem ficha): setor 2 com escudeiro, granadeiro e corredor; setor 3 com civil armado, atirador de precisão e guarda pesado. Cada um tem um papel diferente na luta, o que importa mais que a forma.
- **Ordem** (técnica): esqueleto do ciclo antes do conteúdo (4.1 a 4.3), assim a história e o final ficam jogáveis cedo com material provisório; equilíbrio fino só na 4.10.

### Fichas pendentes do dono (não bloqueiam o plano)

```text
DECISÃO D-4a — Armadilhas no chão da sala do chefão 1

O que você está aprovando: "A sala do chefão 1 ganha armadilhas no chão (placas que
avisam e depois dão dano quando o jogador pisa), além dos robôs extras e dos tiros de
longe que já estão no plano."

Por que agora: o ajuste do chefão (fatia 3.7a) começa já. Sem resposta, ele é feito sem
armadilhas, e elas podem entrar depois numa fatia pequena.

Contexto que você precisa saber:
- O testador achou o chefão "fácil demais e anticlimático", mais fácil que a última sala
  antes dele (fato, docs/teste-3-6-resultado.md). Ele sugeriu três coisas: uns 10 robôs
  surgindo com o tempo, armadilhas ao pisar e mais tiros de longe do chefe.
- Robôs extras e tiros de longe usam o que já existe e já estão no plano (3.7a).
- Armadilha não está no teto do plano ("Escopo fechado"), e o plano só aceita coisa nova
  fora dele se você pedir (fato, docs/plano.md).
- A bíblia cita armadilhas entre o que deixa o segundo ciclo mais difícil ("formação,
  barricadas, armadilhas"). Usá-las já no chefão 1 tira um pouco dessa novidade (fato,
  docs/historia.md; o peso disso é inferência nossa).
- A medição ainda é fraca: o testador não mandou o arquivo de medição, e com 1 ou 2
  jogadores a meta "chefão entre as 2 salas que mais matam" indica pouco (inferência nossa).

Opções:
A) Sem armadilhas agora: o chefão fica mais forte só com robôs e tiros; medimos antes.
   + Fica dentro do teto e não gasta a novidade do segundo ciclo.
   - Riscos: o chefão continuar morno (chance: média; impacto: médio). Mitigação: a meta
     "chefão entre as 2 salas que mais matam" é medida, e se falhar esta ficha volta.
   Custo: zero. Dá para voltar atrás? Sim, fácil.
B) Armadilhas só na sala do chefão 1, já na 3.7a.
   + Mais variedade na luta que o testador pediu.
   - Riscos: abre a porta para mecânica nova fora do teto (chance: alta; impacto: baixo);
     gasta uma ideia do segundo ciclo (chance: média; impacto: baixo).
   Custo: cerca de 1 dia a mais na 3.7a. Dá para voltar atrás? Sim, com algum custo.
C) Armadilhas como sistema para todos os setores.
   + Mais variedade em todo o jogo.
   - Riscos: aumenta o escopo e o equilíbrio de todas as salas (chance: alta; impacto:
     médio).
   Custo: de 3 a 5 dias, mais ajuste. Dá para voltar atrás? Com custo.
D) Sem sistema de armadilhas: um golpe novo do próprio chefão marca áreas no chão com
   aviso e elas explodem depois, como os golpes que ele já tem.
   + Dá o "chão perigoso" pedido sem sistema novo.
   - Riscos: o chefão fica com golpes demais para ler (chance: baixa; impacto: baixo).
   Custo: meio dia na 3.7a. Dá para voltar atrás? Sim, fácil.

Recomendação: A — o chefão ainda nem recebeu os robôs e os tiros; testar isso primeiro é
mais barato. Se ainda ficar morno, D é o próximo passo, antes de B ou C.
Segunda opinião (fable): concorda com A; sugeriu a opção D e apontou que a medição com 1
ou 2 jogadores é fraca (as duas coisas foram incluídas acima).
Se você não responder: a 3.7a segue a opção A.

Responda: A, B ou C, ou "explica melhor".
```

```text
DECISÃO D-4b — Quando entram as 4 armas e as 10 melhorias permanentes

[DECIDIDO em 2026-12-18: A (dono), relatado pelo maestro. As 4 armas e as 10 melhorias permanentes do corpo entram na etapa 4, em duas fatias: 4.1b e 4.3b. Texto aprovado abaixo, sem mudança.]

O que você está aprovando: "As 4 armas (2 de perto, 2 de longe) e as 10 melhorias
permanentes do corpo (compradas entre tentativas) entram na etapa 4, em duas fatias: as
melhorias do corpo logo depois da ligação entre setores (4.1b), e as armas antes dos
inimigos novos (4.3b)."

Por que agora: as duas coisas estão no teto do plano, mas em nenhuma etapa (fato,
docs/plano.md). Elas mudam o equilíbrio, então precisam entrar antes do ajuste final
(fatia 4.10). Sem resposta, o plano as deixa para a etapa 5.

Contexto que você precisa saber:
- Hoje o jogador tem um ataque só e nenhuma progressão entre tentativas além das memórias.
- O testador deu "tanto faz" às melhorias e disse que falta "molho". A sugestão dele foi
  escolher um eixo: montagem de personagem ou movimentação (fato, teste-3-6-resultado.md).
- A meta do plano é o primeiro final em 8 a 10 horas. Se toda morte volta ao setor 1 sem
  nada permanente, chegar ao setor 3 fica muito difícil para a maioria. As melhorias do
  corpo são a regra do mundo "cada corpo novo sai corrigido" (inferência nossa a partir
  da bíblia).
- A bíblia diz que "a primeira árvore é do corpo, dada pelos criadores" e que a árvore de
  memória é a do segundo ciclo, ou seja, as melhorias do corpo pertencem ao primeiro
  ciclo (fato, docs/historia.md).
- As duas estão no teto, mas são sistemas novos (moeda, tela de compra, troca de arma).
  A questão é quando entram. Quanto mais tarde, mais retrabalho: os inimigos e os chefões
  novos seriam desenhados sem armas de longe, e o save teria de mudar de novo
  (inferência nossa).

Opções:
A) Na etapa 4, em duas fatias adiantadas: melhorias do corpo logo após a ligação entre
   setores (4.1b), armas (mais 1 de perto e 1 de longe) antes dos inimigos do setor 2
   (4.3b).
   + Inimigos, chefões e ajuste final já levam em conta a progressão e as armas; o save
     muda uma vez só.
   - Riscos: etapa 4 cresce de 3 a 5 dias (chance: alta; impacto: baixo); 4 armas pedem
     equilíbrio entre si (chance: média; impacto: médio).
   Custo: de 3 a 5 dias. Dá para voltar atrás? Sim.
B) Só as melhorias do corpo na etapa 4; as armas na etapa 5.
   + Resolve a escada até o setor 3 com menos trabalho.
   - Riscos: o "molho" de variedade fica para depois (chance: média; impacto: médio).
   Custo: de 1 a 2 dias. Dá para voltar atrás? Sim.
C) As duas na etapa 5.
   + Etapa 4 menor.
   - Riscos: contradiz a bíblia (o corpo é do primeiro ciclo); inimigos, chefões e o
     ajuste da 4.10 são refeitos na etapa 5 (chance: alta; impacto: médio); sem
     progressão, chegar ao setor 3 fica difícil demais (chance: média; impacto: médio).
   Custo: zero agora, retrabalho depois. Dá para voltar atrás? Sim.

Recomendação: A — as duas já estão no escopo, mexem justamente no que o testador sentiu
falta e, entrando cedo, evitam refazer inimigos e ajuste.
Segunda opinião (fable): concorda com "na etapa 4", mas não com uma fatia única no fim
(3 a 5 dias e retrabalho garantido). Por isso a opção A já foi refeita em duas fatias
adiantadas.
Se você não responder: o plano segue sem as duas fatias; a 4.1 já reserva espaço no save
para não fechar a porta, e a ficha volta antes da 4.4 (armas) e da 4.10.

Responda: A, B ou C, ou "explica melhor".
```

## Resposta do dono sobre D-4a e direção de dificuldade (2026-12-17)

Depois de jogar a 3.7a, o dono respondeu: **armadilhas são necessárias** (D-4a = sim, na sala do chefão 1), e a referência de dificuldade é Returnal/Saros: muitas partículas e ataques diferentes, **muito projétil para desviar**; o jogo melhorou mas ainda peca nisso. "É pra ser difícil, não fácil."
- **Defeito apontado (a corrigir primeiro):** o aviso do chefão mostra 3 linhas de tiro, mas o tiro sai numa linha só (a rajada não bate com o aviso).
- **Direção:** mais densidade de projéteis e variedade de padrões (leques, anéis, linhas cruzadas, cortinas) nos chefes e nas salas; armadilhas com aviso no chão. O teto do plano (mecânicas) é ampliado pelo dono para isso; padrões de projétil não são sistema novo se usarem o projétil existente.
- Próximo passo: fatia de correção e densidade do chefão 1 (rajada igual ao aviso, mais padrões, armadilhas), antes da 3.7b.

## Etapa 3.7d: rajada igual ao aviso, padrões de projéteis e armadilhas no chefão 1

- **Causa do defeito**: o molde do chefe tinha 3 linhas fixas de aviso ("Leque 1..3") e a quantidade de tiros vinha de `burstCountByPhase` (1 na fase 1). Agora o aviso é montado a partir da própria formação: uma linha por projétil (`BossEnemy.ShowVolleyWarning`, linhas clonadas de um molde), com a origem e a direção do disparo (`BulletPattern.WarningLine` / `ToWorld`). No instante do tiro o chefe confere linha a linha (`WarningMismatches`); a fumaça falha se houver diferença.
- **Formações** (`Core/BulletPattern`, lógica pura): leque, anel com casas vazias, linhas cruzadas (braços com fileiras, girados conforme a semente), cortina que avança reta com uma faixa livre. Cada uma sai em 1 a 3 ondas, com a velocidade escalada (mais lenta quando é densa, para dar para ler). Rodízio por fase em `Dados/AjustesPadroesChefe`: fase 1 = leque de 3 e cruz de 4×2; fase 2 = anel 16 (3 casas livres), leque de 7, cortina de 10 e cruz 4×3, em 2 ondas; fase 3 = anel 24 (4 livres) e cortina de 13 em 3 ondas, cruz 8×3 e leque de 9. Maior formação na tela por fase: 8 / 26 / 60 projéteis.
- **Nunca sem brecha**: toda formação é medida a 4 m do chefe; o maior vão, menos o diâmetro do projétil, tem que dar 1,6 m ou mais (`BulletPattern.HasGap`). Testado para todas as formações configuradas e 21 posições de brecha; o chefe conta qualquer saída sem brecha (`GaplessVolleys`).
- **Desempenho**: `ProjectilePool` ganhou teto de vivos (`maxLive`, 140 na cena; pré-aquecido com 48). Acima do teto o tiro é recusado e contado (`Refused`). Na fumaça: pico de 59 vivos, 0 recusados.
- **Armadilhas** (D-4a = sim): 5 placas no chão da sala do chefão (`Room/FloorTrap`, ciclo puro em `Core/TrapCycle`), longe dos pontos de entrada dos reforços. Ciclo: parada → aviso (cor âmbar que pulsa cada vez mais rápido, 1,2 s) → ativa (vermelha, 0,5 s, 18 de dano e empurrão, uma vez por ativação) → parada. A parada encurta por fase (3,5 / 2,6 / 1,8 s) e cada placa começa defasada. Só ligam com o chefe vivo. **Decisão técnica**: ferem só o jogador (ferir os reforços contaria mortes e efeitos de melhoria sem o jogador ter feito nada).
- **Fora do escopo desta fatia**: salas comuns, outros inimigos e outros números de combate não mudaram. O fallback antigo (`burstCountByPhase`) só é usado se o asset de padrões faltar.
- **Validação**: compilação, 144 testes EditMode (12 novos em `BulletPatternTests`), `Etapa3_7d.SmokeTest` e todas as fumaças anteriores. **Falta o dono jogar** o chefão 1 e dizer se a dificuldade está certa.

## Etapa 3.7b: duração e pressão (ondas nas salas e resumo da medição)

- **Medida que justifica**: o teste externo venceu o setor em 166,6 s (cerca de 18 s por sala); a meta é cerca de 60 s por sala e 8 a 12 min por setor. Direção do dono (2026-12-17): difícil como Returnal/Saros, muitos projéteis e pressão. Chefão 1 aprovado, não mexido.
- **Ondas** (`Core/RoomWavePlanner`, lógica pura e determinística pela semente da tentativa e pelo índice da sala; `Room/RoomWaves` no objeto da sala; números em `Dados/AjustesOndasSala`): toda sala de combate tem 2 ou 3 ondas, pelos pontos de inimigo que já existem. A onda 1 é a sala como estava; nas salas com 3 inimigos ou menos entra +1 (um atirador se há mais perseguidores que atiradores, senão um perseguidor). As ondas seguintes têm 80% e 100% do total original (mínimo 2, teto 6, no máximo 1 Aríete), com 15% a mais de atiradores. A cápsula e o chefão não têm ondas (os reforços do chefão seguem em `BossWaves`).
- **Porta**: `RoomDirector.OnEnemyDefeated` só limpa a sala (e abre a porta) quando `RoomWaves.Advance()` diz que não há onda a vir; a onda nova entra 1,5 s depois, num ponto de inimigo a 4,5 m ou mais do jogador (`RoomDirector.Register` conta o inimigo novo).
- **Sem mecânica nova**: só os 3 inimigos existentes; o teto de projéteis vivos (140) continua valendo.
- **Medição**: `RoomReport` ganhou `waves` e `upgrade` (nome da melhoria escolhida na sala, gravada por `UpgradeScreen.Choose`); relatórios antigos continuam legíveis. `Core/AttemptSummary` (lógica pura, tolerante a linha ruim) lê um ou mais `tentativas.jsonl` e mostra tempo por setor e por sala, mortes por sala, causa da morte e melhorias escolhidas. Comando: menu `LastResort/Resumo da medição` ou `-executeMethod LastResort.EditorTools.Etapa3_7b.Summary -lr-jsonl "a.jsonl;b.jsonl"` (grava `resumo-medicao.txt` ao lado do primeiro).
- **Ajuste futuro**: se o próximo teste real ficar abaixo de 8 min, a 4.10 sobe `waveScale`/`maxWaves`; se as mortes se concentrarem nas salas comuns e não no chefão, desce.
- **Validação**: compilação, 232 testes EditMode (novos: `RoomWaveTests`, `AttemptSummaryTests`), `Etapa3_7b.SmokeTest` (sala com 2 ondas: porta fechada até a última, tamanho de cada onda igual ao planejado, melhoria no relatório) e todas as fumaças anteriores (os `KillAll` dos testes pulam as ondas restantes com `RoomWaves.SkipRemaining`). Falta o dono (ou outra pessoa) jogar uma tentativa e rodar o resumo.

## Entrega 3.7e: faixas de luz flutuando nas salas (2026-12-18)

- **Defeito** (relato do dono, com captura): dois quadrados azul-brancos pairavam no meio de todas as salas. Causa confirmada: a `Etapa2.DressRoom` cria uma "Faixa" no topo de cada "Pilar A/B" como filha de `Arena`; a `Etapa3` move só os pilares para o layout da Porão de carga, e as faixas ficavam ativas em todas as salas, sem pilar embaixo. Não eram as "Poça"/"Feixe" das lâmpadas.
- **Correção no gerador** (`Editor/Etapa3.cs`): as "Faixa" filhas de `Arena` vão para o mesmo layout dos pilares (`SetParent` mantendo a posição no mundo). A cena não foi editada à mão; `Setor1` foi regenerada por `Etapa3_5.CreateAll` (o GUID do `.meta` foi mantido).
- **Outros órfãos**: nada mais em `Arena` pertence a uma só sala; o resto é `Cenario` (paredes de fundo, costelas, lâmpadas), comum a todas.
- **Verificação**: teste novo `SectorRoomsTests.PillarStripsFollowTheirPillars` (2 faixas na cena; em cada sala, faixas = pilares, cada uma sobre o seu pilar; nenhuma fora de uma sala). 233 testes EditMode e todas as fumaças (Etapa0, 1, 2, 3, 3_2 a 3_7d, 3_6b/c/d) com saída 0. Capturas conferidas a olho (`Etapa3_7e.Capturas`, saída em `val/capturas-3-7e`, fora do repositório): primeira sala sem quadrados; Porão de carga com a faixa no topo dos dois pilares.
- **Pacote**: `C:\Projects\lastResort-builds\LastResort-teste-3-7e.zip` (198 arquivos, caminhos com `/`, LEIA-ME com título 3.7e e formulário preservados; os zips anteriores ficam). O `.exe` abre sem exceções em `-batchmode -nographics`.
- **Ambiente**: o Unity em batch só tem licença com o **Unity Hub aberto** (o token da conta fica disponível só assim; o Hub é app MSIX: `Start-Process 'shell:AppsFolder\UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub'`). Sem ele: `No valid Unity Editor license found`.
- **Aceite**: o da 3.7b continua pendente e passa a ser feito neste zip novo.

## Entrega 3.7c: melhorias sentidas (2026-12-18)

- **Aceite do dono (2026-12-18, "Aprovado, abrir 3.7c")** para a 3.7e (faixas flutuantes) e para a 3.7b (ondas nas salas).
- **A meta de 8 min por setor da 3.7b continua NÃO medida**: na partida desse dia no pacote novo o dono limpou 1 sala (Câmara fria, 3 ondas, 45 s, sem dano) e saiu na segunda, com 57 s de jogo. Fica para a 4.10 ou para a próxima partida completa.
- **Tela de escolha** (`Room/UpgradeScreen`): cada carta mostra ícone, nome, descrição e uma linha "antes → depois" por número que a melhoria muda (verde se melhora, vermelho se piora: a Fúria de vidro mostra 30 → 44 de dano e 100 → 80 de vida). As linhas vêm de `Data/UpgradeInfo.Describe`, que aplica `UpgradeMath.Apply` duas vezes sobre os números de base do jogador (`PlayerController.BaseTuning`): com o que a tentativa já acumulou, e com a candidata na ponta. Assim o antes é o número real de agora, e o depois respeita os limites do jogo (clamps). Nenhum valor de melhoria nem número de combate mudou.
- **Ícones** (`Data/UpgradeIcons`): desenhados por código, sem arte de terceiros. Uma forma por número do jogador (17 formas), na cor do grupo: golpe = roxo, esquiva = ciano, corpo = verde. A forma vem do primeiro número que a melhoria muda. **Decisão técnica**: derivar do dado (em vez de um campo novo em cada um dos 20 assets) evita editar os assets e mantém o ícone coerente se a 4.10 trocar valores.
- **Efeito visível** (`Feedback/UpgradeEffects`, ligado por `PlayerController.ApplyUpgrades`): o golpe ganha um arco colorido com o alcance e a abertura reais (aparece só na janela de impacto) e o disco do golpe é tingido; a esquiva deixa rastro (ciano; verde se predominam melhorias do corpo). Quanto mais melhorias do grupo, mais grosso e mais longo. Só conta o lado bom de cada melhoria (o −20 de vida da Fúria não liga efeito de corpo). Cores escolhidas longe do laranja dos projéteis e do vermelho/laranja dos avisos (testado por matiz). O arco e o rastro usam o material do golpe, pintado por `MaterialPropertyBlock` (sem procurar shader em tempo de execução). A morte recomeça a tentativa com a cena recarregada: o jogador novo nasce sem o componente, e `ApplyUpgrades` com lista vazia também zera o efeito.
- **Achado para a 4.10 (não mudei o valor)**: a *Pele de fantasma* (+0,08 s de intocável na esquiva) sozinha dá só 0,20 → 0,25 s, porque o jogo limita a invulnerabilidade à duração da esquiva (0,25 s). O texto mostra o número real; o ganho cheio só vem junto com o *Deslize longo*. Vale decidir na 4.10 se o limite sobe junto.
- **Validação**: compilação, 240 testes EditMode (7 novos em `UpgradeTextTests`: antes e depois das 20 conferidos contra uma conta feita à parte, sem nada acumulado e com 5 já acumuladas; troca com lado bom e ruim; ícones; contagem do efeito; cores), `Etapa3_7c.SmokeTest` (a tela mostra antes e depois e o antes bate com o número do jogador; o efeito liga depois da escolha: arco no golpe real, rastro na esquiva real, some depois, zera com lista vazia) e todas as fumaças anteriores. Capturas conferidas a olho em `C:\Projects\lastResort-builds\capturas-3-7c` (`Etapa3_7c.Capturas`: tela de escolha em 1920×1080 com duas melhorias já acumuladas; golpe sem e com melhorias; esquiva com rastro).
- **Limite das capturas**: em batch os quadros passam em milissegundos, então o rastro da esquiva aparece curto na captura; no jogo ele acompanha os 0,25 s reais. Falta o dono ver no jogo.
- **Pacote**: `C:\Projects\lastResort-builds\LastResort-teste-3-7c.zip`.

## Entrega 4.1: ligação entre setores (2026-12-18)

- **Dificuldade das ondas da 3.7b (resposta do dono, 2026-12-18): "Difícil, mas justo".** Medição: 4 partidas com ondas até a morte (36 s a 97 s, no máximo 3 salas limpas, nenhuma vitória); antes das ondas, 2 vitórias em 3. Não mexer nas ondas antes da 4.10.
- **Ambiente: o app do Claude guarda uma cópia privada do que as sessões gravam em `AppData\LocalLow`.** O `progresso.json` lido ali por uma sessão não é o do jogo do dono; para ver o original, copiar pelo terminal do dono.
- **Setor como dado** (`Data/SectorDefinition`, lista na ordem em `Dados/Setores/CatalogoSetores`): salas, tamanho da sequência, inimigos, chefão, gatilhos de memória, falas e a cena que serve de casca. Há uma cena só (`Setor1.unity`) com a casca e os sistemas; cada sala é um prefab em `Assets/_Project/Salas/SetorN`, com a malha de navegação em asset. Acrescentar uma sala é um prefab mais uma linha no setor; a 4.5 e a 4.8 podem apontar outra cena em `sceneName`.
- **Inimigo como dado** (`Data/EnemyDefinition`, com papel leve, de longe, pesado ou chefão): a sala aponta para o tipo; o molde continua na cena, porque usa o `ProjectilePool` dela, e o `RoomLoader` liga um ao outro. As ondas contam por papel e fazem rodízio entre os tipos que a sala tem. O setor 1 tem os mesmos números e o mesmo sorteio de antes.
- **Geração**: `Etapa3_5.CreateAll` refaz a cena e os prefabs das salas, mas não sobrescreve os assets de setor e de inimigo que já existem. Sala nova no gerador precisa entrar na lista do setor.
- **Tentativa** (`RunState`): passar pela porta do chefão mantém vida, melhorias e tentativa, e sorteia o setor seguinte com uma semente derivada da tentativa. A morte e o fim do ciclo voltam à cápsula do setor 1. O chefão continua sem dar melhoria.
- **Profundidade** é setor e depois sala. Cada tentativa libera no máximo uma memória de avanço, na porta do setor seguinte ou na reimpressão, o que vier primeiro.
- **Setores 2 e 3 provisórios**: entrada, 3 salas cinza e o chefão 1 com nome neutro. Sem gatilhos de memória nem falas até a 4.2: um gatilho só pode apontar para memória que existe (teste `EveryMemoryTriggerHasContent`), e memória liberada sem conteúdo fica pendente em vez de ser dada como vista. O fim do ciclo é uma tela provisória; a cena real é a 4.3.
- **Save versão 2**: lê o da versão 1 e guarda uma cópia em `progresso.json.v1`. Versões antigas do jogo não leem o progresso novo. Migração conferida com uma cópia do progresso real do dono (memórias 1 e 2, falas e contagens, 3 tentativas; a sala 4 virou setor 1, sala 4).
- **Fumaças e a pasta do jogador**: o menu lia `persistentDataPath` ao abrir, antes de a fumaça trocar a pasta, e a leitura de um save antigo já gravava a cópia `.v1` ali. Agora, no Editor em batch, `Persistence` usa uma pasta temporária do processo por padrão.
- **Testes automáticos rodam sem som** (pedido do dono, 2026-12-18, passado pelo maestro): em batch ou com `-lr-autoplay`, o `AudioService` só conta os pedidos e a saída fica em volume 0, o que cala também a Voz. Som só com `-lr-som`, quando o teste for de áudio. Nada muda para quem joga, e `opcoes.json` não é tocado.
- **Validação**: 270 testes EditMode; `Etapa4_1.SmokeTest` e as 15 fumaças anteriores com saída 0; o `.exe` com o piloto (`-lr-autoplay`) atravessou os setores 1 a 3 e recomeçou no 1 sem exceções; capturas vistas. Falta o dono jogar.
- **Pacote**: `C:\Projects\lastResort-builds\LastResort-teste-4-1.zip`. Capturas em `C:\Projects\lastResort-builds\capturas-4-1`.

## Entrega 4.1b: melhorias permanentes do corpo (2026-12-18)

- **Escopo**: as 10 melhorias do corpo da D-4b, compradas entre tentativas com uma moeda ganha ao limpar salas e vencer chefões; tela de compra na cápsula; valem desde o começo de toda tentativa, somadas às da tentativa; a morte mantém moeda e compras e zera só as melhorias da tentativa. As 20 melhorias da tentativa, as ondas e os inimigos não mudaram.
- **Moeda (provisória)**: "Fragmentos" (`Dados/Resources/CatalogoCorpo`, campo `currencyName`). A história só diz que a primeira árvore "é do corpo, dada pelos criadores" e que cada corpo "sai corrigido com o que o anterior aprendeu"; o nome e os textos não inventam fato novo.
- **Ganho** (também no catálogo): **5 por sala de combate limpa** e **20 pelo chefão** (a sala do chefão não soma os 5). Entra no saldo na hora, não ao fim da tentativa: morrer não perde o que foi ganho. Cápsula e entradas de setor não rendem.
- **Conta (referência medida: partidas de 36 s a 213 s, 3 a 7 salas limpas, a melhor chegou ao chefão 1)**: uma tentativa comum rende 15 a 35; a melhor, com o chefão, 55. O primeiro nível mais barato custa 20: sai em **1 tentativa de 4+ salas ou em 2 tentativas de 2 a 3 salas**. Cada melhoria tem 3 níveis com preço crescente; o corpo inteiro custa 1565 (soma abaixo), ou seja ~60 tentativas comuns ou ~22 se vencer o setor 1 toda vez, mais os setores 2 e 3 quando tiverem salas de verdade. Isso é só ponto de partida: **a 4.10 ajusta preços e ganho com a medida** (a medição agora grava `currencyEarned`, `bodyLevels` e `currencyBalance` por tentativa).
- **Tamanho do ganho**: cada nível é pequeno e sensível (4% a 10% do número), e o corpo completo fica limitado (teste `AllTenAtMaxLevel_StayInsideSanityBounds`: no máximo +30% de vida e +40% de dano). O chefe e as ondas não mudam, então o jogo continua "Difícil, mas justo".
- **As 10 melhorias propostas** (o dono pode trocar qualquer uma; tudo em `Dados/Corpo/*.asset`, sem tocar no código; preços dos níveis 1/2/3):

| # | Nome | Efeito por nível | Preços |
|---|---|---|---|
| 1 | Casco de série | +10 de vida máxima | 20 / 40 / 70 |
| 2 | Articulação calibrada | atordoamento 15% menor | 20 / 40 / 70 |
| 3 | Lâmina calibrada | +2 de dano do golpe | 30 / 60 / 100 |
| 4 | Reflexo corrigido | recarga da esquiva 8% menor | 25 / 50 / 80 |
| 5 | Passo ajustado | 4% mais rápido | 25 / 50 / 80 |
| 6 | Pele curada | +0,08 s de intocável depois de um golpe | 30 / 55 / 90 |
| 7 | Apoio de golpe | recuperação do golpe 6% menor | 25 / 50 / 80 |
| 8 | Ombro reforçado | empurrão 8% maior | 20 / 40 / 70 |
| 9 | Braço de série | +0,1 m de alcance | 25 / 45 / 75 |
| 10 | Sensor de esquiva | +0,015 s de intocável na esquiva (limitado à duração da esquiva) | 35 / 65 / 100 |

- **Cobertura do corpo**: vida, golpe (dano, alcance, recuperação, empurrão), esquiva (recarga, janela), movimento e reação ao dano. Nada de arma (4.3b) nem de memória (4.2).
- **Como funciona**: `Data/BodyUpgradeData` (nome, texto, preços por nível, modificadores por nível), `Data/BodyCatalog` (lista + ganhos + nome da moeda) em `Resources`, regras puras em `Data/BodyShop` (ganho, compra, modificadores, antes e depois), ligação ao save e à medição em `Room/BodyState`. Os modificadores entram no mesmo `UpgradeMath` das melhorias da tentativa: `PlayerController.ApplyBody` refaz o número de base e as melhorias da tentativa se somam por cima (a tela de escolha da tentativa já mostra o antes e o depois contando o corpo). Moeda e compras ficam em `body` do save versão 2 (a 4.1 já reservava o espaço; nenhum campo novo, sem nova versão); o `Sanitize` do save descarta compra repetida, nível menor que 1 e saldo negativo.
- **Tela de compra** (`Room/BodyShopScreen`): só na cápsula; abre com **B** (teclado) ou **Y/triângulo** (controle) e fecha com Esc, B/Y ou Backspace. Não abre sozinha e não bloqueia a porta; a cápsula só mostra uma linha discreta com o saldo e a dica, abaixo da dica da porta. Cima/baixo escolhe, Enter ou A/X compra, mouse também. Padrão da 3.7c: ícone, texto, "antes → depois" sobre os números reais; preço em verde se dá, vermelho se falta; sem moeda a compra é recusada com a mensagem de quanto falta. A tecla é fixa (como M e 1 a 3), não entra na tela de Controles.
- **Tela de morte**: a mensagem "Morreu. Reimprimindo..." agora diz quanto a tentativa rendeu e o saldo; a cápsula seguinte repete "a tentativa anterior rendeu +N" por 12 s.
- **Medição**: `AttemptReport` ganhou `currencyEarned`, `bodyLevels` (ex. "casco:2;reflexo:1", o que a tentativa levava) e `currencyBalance`; linhas antigas continuam legíveis (campos ausentes = 0 ou vazio; teste `OldMeasurementLine_StillReads...`).
- **Progresso do dono**: nenhum teste grava em `persistentDataPath` (`Persistence.FolderOverride`). Conferido com uma cópia do `progresso-dono-real.json` (versão 1) na fumaça e em teste com um save versão 2 sem compras: memórias, falas e contadores intactos, cópia `.v1` fiel.
- **Validação**: testes EditMode (`BodyTests`: custo e efeito de cada uma das 10 em 3 níveis, compra recusada sem moeda e no nível máximo, compras no save, save de versão 1 e versão 2 sem compras, morte mantém compras, linhas antigas da medição) e `Etapa4_1b.SmokeTest` (ganha 20 limpando 4 salas, morre, o saldo continua, compra sem moeda recusada, compra o casco e o corpo muda na hora, limpa outra sala, morre, e a tentativa seguinte já começa com a melhoria e tudo gravado em disco e na medição). Capturas em `C:\Projects\lastResort-builds\capturas-4-1b`.
- **Para a 4.10**: o dono ainda não jogou com a moeda; medir quantas tentativas ele leva para a primeira compra (meta: 1 ou 2), ajustar `perRoomCleared`, `perBossDefeated` e os preços nos assets.
- **Aprovação do dono (2026-12-18, "Aprovo a lista")**: as 10 melhorias do corpo ficam como propostas acima. Aprovada pela lista, antes de ele jogar com a moeda; preços e tamanho dos ganhos continuam ajustáveis na 4.10.

## Etapa 4.2: memórias 8 a 22 e Voz dos setores 2 e 3 (decisões técnicas do maestro, 2026-12-18)

- **Gatilhos**: já eram dados (`SectorMemories` em cada setor); a 4.2 só preencheu `Setor2` e `Setor3` (2: entrada 8, metade 12, chefão 14, avanço 9, 10, 11, 13; 3: entrada 15, metade 19, sem memória no chefão, avanço 16, 17, 18, 20). A regra de avanço (uma por tentativa, na ordem dos setores) e a de metade (`tamanho / 2`, vale com 12 salas) não mudaram. A 21 e a 22 estão no catálogo (`StoryProgress.WifeMemory`/`FinalMemory`) mas nenhum gatilho as libera: a 4.3 chama `Unlock`.
- **Textos**: só o que a bíblia diz que cada memória mostra, em primeira pessoa como as de 1 a 7; sem nomes (a bíblia os deixa em aberto) e sem números inventados. Tudo marcado provisório nos assets. Lista única para o dono: `docs/textos-provisorios.md`.
- **Ilustrações**: geradas por código (mesmo gerador da 3.4, com paleta por setor: poente avermelhado no 2, azul frio no 3, quente nas duas finais); trocar é apontar `illustration` para a arte nova.
- **Voz nova**: eventos `SectorEntry` (entrada dos setores 2 e 3) e `EnemyNoise` (ao entrar numa sala de combate; só tem falas nos setores 2, palavras soltas, e 3, frases inteiras; no setor 1 não há falas e a Voz fica calada). O texto sai na mesma faixa, com o rótulo RUÍDO, sem dublagem. "Interferência do inimigo, não confie" está na entrada e no chefão do setor 3 e em `MemoryData.doubtLine` das memórias 15 a 20 (a faixa as diz depois que a memória fecha, na fila atrás de qualquer fala em curso).
- **Progresso do dono**: `MemoriesTests.OwnerProgress_NothingLostNothingReappearsAsNew` usa o save dele (memórias 1 e 2 vistas) e confere que nada se perde nem volta como nova. Nenhum teste grava em `persistentDataPath`.
- **Aprovação do dono (2026-12-19, "Aprovo com ajustes")**: textos das memórias 8 a 22 e falas dos setores 2 e 3 aprovados com dois cortes: a memória 10 perde "Não é por socorro. É por mim."; as entradas viram "Setor dois. …" e "Setor três. …", para a Voz não entregar cedo que há gente a bordo. Versão aprovada em `docs/textos-provisorios.md`; a 4.3 aplica nos assets e em `Editor/Etapa4_2.cs` (o gerador) e tira o selo só do texto aprovado. Memórias 1 a 7, falas do setor 1, ilustrações e narrações seguem provisórias.
- **Defeito a corrigir na 4.3**: a barra de vida, o contador de salas e a dica da porta aparecem por cima da tela de memória (visto em `capturas-4-2/01_memoria_08.png`).

## Etapa 4.3 — cena da esposa e final trágico (2026-12-19)

Decisões técnicas (sessão de entrega; nenhuma de produto):
- **Corredor como sala.** O corredor do final é um prefab de sala (`Salas/Final/Corredor.prefab`, `Room/FinalRoom`) que o `RoomLoader` monta no lugar da sala quando `RunState.InFinal`; a cena é a mesma (`Setor1.unity`). A porta do último chefão termina a tentativa como antes (relatório "ciclo completo", save, memórias pendentes) e a antiga tela de fim virou a ponte `CycleEndScreen` → `RoomDirector.BeginFinal`. Nada de cena nova: a navegação, o HUD e a medição ficam como estão.
- **Sequência pura.** `Core/FinalSequence` (corredor → memória 21 → caminho → revelação → memória 22 → créditos → fim) só anda uma etapa por vez e nunca volta; o botão só vale depois da memória 21. `Room/FinalScene` conduz a cena em cima dela.
- **Esposa intocável por construção.** Ela não tem `Combatant` (golpes só acertam `Combatant` registrados) e não tem colisor: o jogador passa por ela. Ela treme e faz um ruído gerado por código (volume pelo mestre; mudo em teste).
- **Botão.** Tecla E ou X do controle, perto do botão, só depois da memória 21. Ao apertar, `ProgressData.firstCycleCompleted = true` (campo novo, opcional: saves das versões 1 e 2 leem falso; versão do save segue 2). "Continuar" segue funcionando depois do final (começa na cápsula); "Continuar jogando" é da etapa 5.
- **Revelação.** Material da silhueta → da pessoa, volume de pós-processamento do filtro cai a zero e um volume quente entra, rosto (sprite desenhado por código) e cápsulas dos filhos aparecem, luzes esquentam e vacilam; a Voz diz "Missão cumprida." (`VoiceBanner.SayText`) e se cala. Tudo provisório e sem asset de terceiros.
- **HUD durante a memória.** `MemoryOverlay.AnyShowing` esconde HUD, dicas, loja e Voz enquanto a memória ocupa a tela; os créditos escondem o HUD também.
- **Selo.** Memórias 8 a 22 e falas aprovadas (setores 2 e 3, dúvida) perdem "texto provisório"; o selo diz "ilustração e narração provisórias" / "áudio provisório".
- **Atalho de teste** `-lr-teste setor1|setor2|setor3|final` (`Core/TestStart`): só com o argumento, pasta própria `teste/` dentro da pasta do jogo (progresso, medição, opções e controles separados; o progresso real nunca é lido nem gravado), vida máxima 400 só nesse modo. Os `.bat` do zip repassam argumentos extras (`%*`).

## Etapa 3.7f — inimigos mais perigosos e Soldador (pedido do dono, aprovado em 2026-12-19)

Números aprovados pelo dono, nos assets de `Assets/_Project/Dados` e nos geradores (`Etapa1.ChaserDefaults/ShooterDefaults`, `Etapa3_2.RamDefaults`), para uma regeração não voltar aos antigos:
- **Perseguidor**: velocidade 4,2 → 6,5 (a do jogador é 6); bote 34 → 25. **Atirador**: tiro único (já era), projétil 11 → 22, aviso 0,8 → 0,6 s, recuperação 0,5 → 0,4 s, pausa 1 → 0,5 s, velocidade 3,5 → 5, dano 25. **Aríete**: dano 28 → 56 (nunca mata quem tem 100), empurrão 12 → 20 (cabe numa sala: 5 m com a desaceleração do jogador, e o corpo do jogador bate nas paredes), impacto sentido: golpe com empurrão ≥ 15 usa `heavy*` em `AjustesImpacto` (congelamento 0,22 s e tremor 0,9 por 0,35 s, contra 0,1 s e 0,35). Valem nos três setores e nos reforços do chefão; ondas, chefão, jogador e melhorias não mudaram.
- **Projétil rápido**: `Projectile.Advance` varre uma esfera do trecho de cada quadro (antes só o gatilho), então a 22 m/s e 30 fps não atravessa jogador, parede nem obstáculo (testes `EnemyNumbersTests`).
- **Soldador** (`Enemies/WelderEnemy`, papel novo `EnemyRole.Welder`, `Etapa3_7f.BuildWelderTemplate`): vida 90, velocidade 3 (`AjustesSoldador`); de média distância (4 a 9 m) marca uma mancha de fogo perto do jogador, recua se ele chega perto (o recuo foi movido para `EnemyBrain.TryRetreat`, comum com o Atirador). Fogo em `AjustesFogo`: raio 1,25 m, aviso 0,8 s, aceso 4 s, 12 por acerto no ritmo do tempo intocável do jogador (0,5 s), no máximo 2 por Soldador. Aviso: anel azul-claro de 24 trechos com um miolo que enche; aceso: disco laranja tremulando (as placas do chefão são quadradas, laranja e vermelhas). Reaproveita `TrapCycle`.
- **Onde a mancha cai** (`Core/FirePatchRules`, `Core/WalkGrid`): a borda fica a 2,5 m ou mais da porta e do ponto de entrada; as manchas não se tocam; e uma grade de 0,5 m do chão da malha confere que, com o corpo do jogador de folga, 97% ou mais do chão continua alcançável da porta (a mancha nunca tampa a única passagem). O Soldador tenta até 8 pontos em volta do jogador e espera 0,4 s se não achou.
- **Quando some**: `Room/FireField` apaga tudo quando a sala é limpa, quando o jogador morre e ao sair da cena (trocar de sala recarrega a cena). Causa da morte na medição: "Fogo do Soldador" (o Soldador não ataca de perto, então não há outra causa com o nome dele).
- **Ondas**: `RoomWavePlanner.Plan(..., welderAllowed)`; só o setor 1 tem o Soldador em `enemies`. Em sala de índice 3 ou mais, 50% de chance (sorteio próprio, o das ondas não muda), 1 por onda da segunda em diante, ocupando a vaga de um perseguidor ou atirador (o total da onda não muda). Não entra nos reforços do chefão (`BossWaves` só chama perseguidor e atirador). Números em `AjustesOndasSala` (`welderMinRoom`, `welderRoomChance`).
- **Atalho de teste** `-lr-teste soldador`: sala 3 do setor 1 com Soldador em toda onda, vida 400, pasta própria (usado por `Teste - Soldador.bat`).
- **Sons** provisórios por código (`soldador-aviso`, `fogo-acende`), no padrão da 3.6c.
- **Dificuldade (indicativo, sem mudar os números aprovados)**: o piloto automático `-lr-autoplay` deixa o jogador invulnerável, então não mede mortes; ele só confirmou a estabilidade (70 salas nos três setores, sem exceções). A conta dos tempos de reação: Atirador, da mira travada ao impacto a 9 m passam ~0,6 s (antes ~1,1 s) e ele atira a cada 1,55 s (antes 2,35 s): apertado, mas dá para sair de lado ou esquivar; Aríete: tempos iguais, 2 acertos matam quem tem 100; Perseguidor: aviso igual (0,55 s), mas não dá mais para fugir em linha reta; fogo: 0,8 s de aviso contra ~0,2 s para sair do círculo andando, no máximo 96 de dano se alguém ficasse parado os 4 s. Nenhum golpe ficou sem tempo de reação.

- **Aceite do dono (2026-12-20)**: "Gostei da dificuldade, atirador da pra desviar, ariete ok, deu tempo de sair do fogo, tudo certo." As partidas dele servem para procurar bugs, não para medir dificuldade: a calibragem usa o que ele relata e os testes com outras pessoas.

## Inimigos por setor (decisão do dono, 2026-12-19)

- **Palavras do dono**: "Para o setor 2 e 3, temos que ter algo diferente, talvez outros inimigos ou a adesão de um ou outro" e "Sim, concordo e civil armado pode aparece em todos os setores, por que é a última luta da humanidade, eles estão desesperados."
- **Mistura**: setor 1 = Perseguidor, Atirador, Aríete e Soldador; setor 2 = Escudeiro e Corredor (novos), Atirador e Soldador; setor 3 = Guarda pesado (novo), Perseguidor e Aríete. O Civil armado está nos três, cada vez mais. São 4 inimigos a fazer em vez dos 6 do plano; um terceiro por setor só se o dono sentir repetição ao jogar.
- **Saem do plano**: Granadeiro (faria o papel do Soldador) e Atirador de precisão (faria o papel do Atirador novo da 3.7f).
- **Civil armado no setor 1**: poucos, só nas salas do fim, como sombra mais fraca que hesita, sem nenhuma explicação; a pista só se entende no fim. Ocupa vaga, não aumenta o total da onda. A bíblia foi ajustada ("Os defensores").
- **Entregas**: 4.4 = Escudeiro, Corredor e Civil armado; 4.7 = Guarda pesado e lampejos de rosto. Os chefões 2 e 3 seguem na 4.6 e na 4.9.

## Etapa 4.4: Escudeiro, Corredor e Civil armado (números e porquês, 2026-12-20)

Números são ponto de partida (assets em `Dados/AjustesEscudeiro|Corredor|Civil`); nenhum número de inimigo, jogador, chefão ou melhoria já existente mudou.

- **Escudeiro**: vida 120, velocidade 3, gira a 110 °/s, escudo de 120° na frente. Golpe de escudo 20 com aviso de 0,7 s e recuperação de 0,95 s: a guarda só abre aí, então a janela de punir é longa de propósito (a outra resposta é dar a volta, porque ele gira devagar). Bloqueio: o escudo (peça cinza) pisca em branco e toca `ShieldBlock`, diferente de acertar (som e clarão de dano).
- **Corredor**: vida 20 (1 golpe de 25 sem melhorias), velocidade 7,5, dano 10, **aviso de 0,4 s** (o pedido mínimo era 0,35 s; a retomada dizia 0,25 s, que a 7,5 m/s o jogador não leria). Bando de 4 ou 5, no máximo 2 atacando, o resto cerca a 3,4 m; o bando conta 2 vagas na onda.
- **Civil armado**: vida 40, velocidade 3,5, dano 12, aviso de 0,55 s, hesita em 50% das vezes antes de atacar (parada ou recuo de 0,35 a 0,9 s). Ocupa vaga, não soma ao total. Nenhum texto novo.
- **Silhuetas**: Escudeiro largo com escudo-torre e capacete; Corredor pequeno, curvado para a frente, braços para trás; Civil magro de casaco longo com um cano na mão. Andares próprios (`LumberGait` com números diferentes). Distinguíveis entre si e dos quatro antigos nas capturas de `capturas-4-4`.
- **Onde aparecem** (`SectorDefinition.mix`): setor 1 = mistura de antes + Civil só da sala 7 em diante (chance 0,5, máx. 1 por onda); as salas sem Civil saem idênticas ao plano antigo (teste com os assets reais). Setor 2 = Escudeiro (máx. 2), bando (máx. 1, 4 a 5), Civil (chance 0,8, máx. 1), Atirador e Soldador (máx. 1); sem Perseguidor nem Aríete nas ondas (continuam na lista do setor só para os reforços do chefão, que não mudam). Setor 3 = Perseguidor, Aríete, Atirador e até 4 Civis por onda em toda sala (o Atirador fica: as salas provisórias têm pontos dele).
- **Causas de morte legíveis**: o nome do objeto do inimigo ("Molde Escudeiro (onda 2)") virava a causa; `Core/DeathCauseName.Clean` guarda só "Escudeiro", "Corredor", "Civil armado" (e "Perseguidor" etc. também, que antes saíam com "Molde ").
- **Onda 1 no `Awake`** (da 4.4 parte 1): `RoomLoader.PlannerOwnsFirstWave` decide; a porta não abre antes da hora (o diretor conta os registrados no `Start`) e nada nasce a menos de 3 m do jogador (conferido na fumaça).
- **Atalho `-lr-teste inimigos`**: sala de combate do setor 1 com Escudeiro, bando de 5, Civil e Atirador em toda onda (2 ondas); pasta `teste/` própria.
- **Fumaça antiga alterada**: só o ajudante `Etapa3_4.KillAll` (usado pela `Etapa4_1.SmokeTest` e outras) e o piloto `AutoPlay` passaram a bater por trás ao limpar a sala: o Escudeiro do setor 2 barra golpe de frente (a `Etapa4_1.SmokeTest` travou na sala 1 do setor 2 por isso); nenhuma verificação mudou. Teste antigo alterado: `WelderTests.WelderRoleExistsInSectors1And2NotIn3` (o Soldador agora também está no setor 2, como pedido).
- **Fica para a 4.5**: objetos humanos pelo chão (contornos de gente caída, pertences) nas salas do setor 2.


## Etapa 4.5: 12 salas do setor 2 (decisões técnicas, 2026-12-20)

- **Salas**: entrada "Eclusa dos anéis", 10 de combate (alojamentos, cabines, refeitório, hidroponia, estufa, anel do reator, casa de bombas, berçário, enfermaria) e a arena "Pátio dos anéis" (chefão 1 provisório, com os mesmos pontos de reforço e placas; canteiros-coluna como cobertura). Prefabs em `Salas/Setor2`, tudo em `Editor/Etapa4_5.cs` (a cena sai de `Etapa3_5.CreateAll`). O setor 2 sorteia 8 a 10 salas como o setor 1; o gerador de salas ganhou `LayoutSpec.kinds`/`items` e o gancho `dress` de `Etapa3.BuildRooms`: a 4.8 só dá peças (`PropKit`) e layouts novos.
- **Peças** (`Editor/PropKit.cs`, só primitivas e materiais em `Materiais/Setor2`): o colisor é do bloco da sala; a peça só o veste (beliche, divisória com vigia, mesa, banco, canteiro com plantas e luz de cultivo, coluna de tubulação, armário, tanque). Sem luzes dinâmicas novas (luz de cultivo é emissiva), então o custo de luz é o do setor 1.
- **Luz própria sem tocar na cena do setor 1**: `Data/SectorLook` (dado do `SectorDefinition`) aplicado por `Room/SectorLookApplier` em `RoomLoader.Awake`: ambiente/névoa, cor das luzes de poça, faixas e névoa (multiplicação), superfícies da casca (cópias de material, nunca o asset) e o filtro do pós-processamento (cor e tom das sombras, mais verde-oliva e âmbar; dessaturação menor). Setor sem `enabled` (1 e 3) não muda. Os inimigos e os avisos ficam fora do tingimento e seguem legíveis (capturas).
- **Objetos humanos**: caneca, mochila, sapato, brinquedo, roupa (2 a 3 por sala, sem colisão, sem texto, longe dos pontos de inimigo, da entrada e da porta; teste confere). Contornos de gente caída ficam de fora: seriam um fato novo além da bíblia.
- **Testes de layout** (`SectorRoomsTests`): 12 salas únicas, malha gravada, pontos válidos, peças sem colisor, e rota: numa grade de 25 cm com os obstáculos engordados em 0,5 m, a entrada alcança todos os pontos e a porta mesmo fechando qualquer disco de 1 m (fora da entrada e da porta), ou seja, nenhuma passagem única e nenhum canto sem saída.
- **Fumaça `Etapa4_5.SmokeTest`**: piloto atravessa o setor 2 em tentativas novas até ver as 12 salas (3 tentativas), confere por sala que todo inimigo nasce na malha e tem caminho até o jogador, que o jogador tem caminho até a porta, sem aviso de NavMesh, e a passagem 2 -> 3 com as memórias 12 e 14.
- **Save**: nada de sala ou setor é gravado no progresso, então um save antigo (inclusive o do dono) abre o setor 2 novo sem problema.

## Entrega 4.6: chefão 2, o colega (decisões do dono e técnicas, 2026-12-20)

- **Decisão do dono (2026-12-20): o nome do protagonista vem coberto pelo ruído.** O protagonista ainda não tem nome. Nas trocas de fase do chefão 2 a faixa da Voz, com o rótulo RUÍDO, mostra uma ou duas palavras soltas e o nome ilegível (blocos no lugar das letras: `■■■■■`); o jogador entende que foi chamado pelo nome, mas não o lê. Nenhum nome foi inventado. A falta do nome mora num lugar só: `Core/ProtagonistName` (`Real` nulo = coberto; as falas escrevem `{nome}`). Quando o dono escolher o nome, basta preencher `Real` e revisar o texto das duas falas `voz2_chamado_a/b` (provisórias, em `docs/textos-provisorios.md`). Também decidido, com o limite semanal em 96%: fazer o chefão 2 agora e clarear os objetos do chão do setor 2 (item 5 abaixo).
- **Base comum extraída**: `Enemies/BossBrain` (máquina de fases `BossPhaseMachine`, `Current` = chefão vivo na sala, evento estático `PhaseStarted`, `WaveTuning` opcional). `BossEnemy` (chefão 1) só passou a herdar dela; números, golpes e testes dele não mudaram. `BossHud`, `BossWaves` e as dicas usam `BossBrain.Current`; `FloorTrap` e a morte sonora continuam no `BossEnemy` (só o chefão 1 tem placas). A 4.9 herda da mesma base.
- **O duelista** (`Enemies/DuelistEnemy`, números em `Dados/AjustesChefe2` e `AjustesChefe2Base`, escolha em `Core/DuelistPlanner`): humano, do tamanho do jogador, magro e inclinado, casaco comprido, barra de ferramenta na mão, andar rápido e leve (o chefão 1 é grande, lento e atira formações). Vida 600 (referência do plano). 3 fases (limiares 66% e 33%). Gestos: sequência de 2 a 3 golpes (golpe + golpe final; cada um com aviso inteiro de 0,45 s e o final com 0,6 s e abertura de 0,8 s; danos 18 e 28, a sequência inteira acertando soma no máximo 64), avanço que atravessa a arena (faixa marcada de 0,75 s, 30 de dano, abertura de 0,85 s, pausa de 5 s entre avanços), recuo com tiro (aviso por raio, 1 tiro e na fase 3 leque de 3, 16 de dano) a cada 3 sequências, e a partir da fase 2 o "eu seguro aqui" (barreiras). Teto de dano: nenhum golpe passa de 40 e três golpes de tipos diferentes somam no máximo 90, então nada mata quem está com 100.
- **Esquiva com teto** (`Core/DodgeBudget`): só depois de levar 3 golpes em 2 s, no máximo 2 por fase, com pausa de 5 s, e nunca no meio de uma sequência. Sem teto ele fugiria de tudo e a luta viraria espera. Testes: 90 s de golpes a cada 0,3 s deixam no máximo 6 esquivas no total.
- **Barreiras "eu seguro aqui"** (`Room/BossBarriers`, regras em `Core/BarrierRules` e `BarrierLife`, números em `Dados/AjustesBarreiras`): paredes de 4,4 m com aviso azul no chão de 1,6 s, de pé por 7 s, até 2 ao mesmo tempo (1 na fase 2, 2 na fase 3, no máximo uma chamada a cada 11 s). A parede é uma fila de círculos sobre a grade de chão da NavMesh (`Room/NavWalkGrid`, a mesma do fogo do Soldador): só vale se não cai perto do jogador, da porta ou de outra barreira e se, com ela, a porta ainda alcança 75% do chão (e o jogador a porta). Se na hora de subir ainda há alguém no lugar, espera até 2 s e cancela: nunca sobe em cima de ninguém. Somem quando o chefão cai. A fumaça confere que nenhuma subiu em cima de alguém e que sempre sobrou rota. O chefão 2 não tem as placas do chefão 1 (`Etapa3.BuildRooms` pula as placas no setor 2).
- **Reforços** (`Dados/AjustesOndasChefe2`): menos que no chefão 1 (1, 2 e 3 por onda contra 3, 3 e 4), do setor 2: Civil armado em todas as fases, Atirador a partir da fase 2 e 1 Escudeiro só na fase 3; no máximo 2 a 3 vivos, primeira onda 4 a 6 s depois da troca de fase e 14 a 22 s entre ondas. `BossWavePlanner` ganhou `civilians` e `shields` (zero nos números antigos, que se comportam igual).
- **Rótulo da barra**: "Sombra (provisório)": neutro, não diz quem é. O chamado: 2 falas do evento novo `VoiceEvent.BossCall` (1ª troca: `…■■■■■…`; 2ª: `…■■■■■… pare…`), na faixa da Voz com o rótulo RUÍDO. É dito por `BossBrain.PhaseStarted`, só pelo chefão 2.
- **Atalho de teste**: `-lr-teste chefao2` abre direto na arena (vida de teste 400); com `-lr-vida-normal` o jogador tem a vida normal (100), que mostra a dificuldade real.
- **Mudança em teste/fumaça antiga**: `MemoriesTests.VoiceOfSectors2And3_HasEveryMomentAndTheNoiseGrows` exigia todo texto do setor 2 aprovado; o chamado é provisório, então a exigência exclui o evento `BossCall`. Nenhuma fumaça antiga mudou.


## Entrega 4.7: Guarda pesado de criogenia e lampejos de rosto (decisões técnicas, 2026-12-20)

Números são ponto de partida (asset `Dados/AjustesGuarda`, seção "Salto (4.7)" do `EnemyTuning`); nenhum número de jogador, melhoria, chefão ou inimigo existente mudou.

- **Guarda pesado** (`Enemies/GuardEnemy`, papel `EnemyRole.Guard`): vida 200, velocidade 2,3 (mais lento que Aríete e Escudeiro), gira a 90 °/s, 2,9 m de altura, tanque de criogenia azul-pálido nas costas e ombros largos; andar de pisada pesada (`LumberGait`). Duas respostas: **golpe de perto** (alcance 2,5, aviso de 0,85 s com a tira no chão, dano 26, recuperação de 0,95 s) para quem fica colado nele, e **salto** de 4,5 a 11 m de distância: marca no chão (anel + miolo que enche) que acompanha o jogador só nos primeiros 35% do aviso e depois fica **fixa** (vermelha), então sobram 0,78 s para sair; voo de 0,5 s em arco, queda com área de 2,6 m (dano 32, empurrão 12, só em quem está na área) e **abertura de 1,7 s** depois. Pausa de 5 s entre saltos. Joga diferente do Aríete (investida em linha, sem marca no chão) e do Escudeiro (guarda de frente que se contorna): aqui a resposta é sair da área marcada e punir a abertura. Nenhum golpe mata quem tem 100 (26 e 32; dois golpes diferentes somam 58).
- **Onde a queda cai** (`Core/GuardJump`, lógica pura): ponto andável da malha (`NavMesh.SamplePosition` a 0,35 m), com folga de 0,5 m nos quatro lados (nada colado em parede ou obstáculo), a 3,5 m ou mais do vão da porta (`RoomDirector.Exit`) e dentro da distância saltável; se a mira (o jogador) não serve, procura em anéis de 1, 2 e 3 m; se nada serve, o Guarda anda em vez de saltar. Durante o voo o agente fica com `updatePosition = false` e o Guarda é movido à mão; ao pousar, `Warp` no ponto marcado. Cortado no ar por uma morte, cai reto no lugar.
- **Mistura do setor 3**: Guarda (máx. 1 por onda, chance 0,6 por onda, ocupa a vaga de um Perseguidor e nunca o último), Perseguidor, Aríete e Civis em toda sala (até 4 por onda, contra 1 no setor 2). **Atirador fora**: a decisão do dono de 2026-12-19 não o lista; na 4.4 ele ficara no setor 3 só porque as salas provisórias têm pontos dele, e agora esses pontos viram Perseguidores (`WaveMix.replaceShooters`). O total de vagas por onda não muda (teste com os assets reais). O Civil, num setor com Guarda, nunca toma o último Perseguidor. Setores 1 e 2 sem mudança (teste: ondas idênticas com os campos novos zerados).
- **Lampejos de rosto** (`Room/FaceFlashDirector`, regras puras em `Core/FaceFlash`, dado do setor em `SectorDefinition.faceFlash`; só o setor 3 liga): de 9 a 16 s depois de entrar na sala e depois a cada 14 a 28 s, no máximo 3 por sala, uma sombra com cabeça humana (qualquer molde com `Visual/Cabeca`: Civil, Escudeiro, Corredor, Guarda) troca a cabeça escura por um rosto por 0,22 a 0,34 s e volta. Nunca com outro em curso, nunca enquanto alguma sombra avisa um golpe, cortado se a sombra ataca ou morre; sala do chefão e o final não têm. Foi implementado como troca de visual da cabeça (a esfera escura some e um sprite de rosto, de frente para a câmera, aparece), não como troca do material da esfera, porque uma textura de rosto numa esfera sai deformada. **Rosto neutro** (`Feedback/FaceArt`, por código, sem lágrimas e sem expressão): não é o da esposa da cena final, para não adiantar a revelação (a bíblia dá o setor 3 como o dos "rostos em lampejos"; o rosto da esposa só aparece no final). Nenhum texto novo, nenhuma explicação.
- **Causa de morte**: o nome do objeto vira "Guarda pesado" (`DeathCauseName`). **Sons** por código no padrão da 3.6c: `GuardWarning` (motor grave que sobe) e `GuardLand` (baque seco), no catálogo.
- **Atalho `-lr-teste guarda`**: sala de combate do setor 1 com o Guarda, 2 Civis, Perseguidor e Aríete em duas ondas (pasta `teste/` própria).
- **Teste/fumaça antiga alterada**: nenhuma.
- **Validação da 4.7**: 428 testes e as 24 fumaças passaram, com uma ressalva que NÃO era da fumaça: `Etapa3_7f.SmokeTest` falhou em 2 de 5 execuções (Soldador sem mancha; Aríete sem acertar em 30 s) e eram defeitos do jogo, achados e corrigidos depois (seção "Correção do Soldador, Atirador e Aríete" abaixo). Pacote `LastResort-teste-4-7.zip` (206 arquivos, 42 MB); `Teste - guarda pesado.bat` e `Teste - setor 3.bat` rodaram do zip extraído, sem janela (`-batchmode -nographics -lr-autoplay`), sem exceções.

### Correção do Soldador, Atirador e Aríete em quina de pilha (pós-4.7)

- **Aríete preso**: na sala Pilha de carga o Aríete ficou parado na borda da malha ao lado da pilha (agente em -2,00; 0,11, "atacando") com o jogador do outro lado da quina (0; -1). A linha de visão estava livre (o raio passa rente ao canto da pilha), mas a malha corta a investida no primeiro quadro (`charging = false` ao bater na borda), então ele repetia aviso e golpe sem nunca acertar. Evidência: log da `Etapa3_7f` com semente 2000213663. Correção: `Enemies/NavLine.IsWalkable` (a investida só começa se a linha reta até o alvo não cruza a borda da malha; senão ele anda pelo caminho até achar a volta). O mesmo teste vale para o golpe de perto do Guarda (`GuardEnemy`).
- **Soldador sem mancha** (causa inferida da geometria, não reproduzida com diagnóstico): Soldador em (-2,28; 2,12) e jogador em (0; -1), a 3,86 m (< `minDistance` 4), com a pilha no meio e sem linha de visão. Abaixo de 4 m ele recuava; passando de 4 m, sem ver, voltava a andar até o jogador; oscilava na fronteira e nunca atacava. O Atirador tem a mesma lógica. Correção: só recua quem enxerga o alvo (`Core/RetreatRules`) e o recuo seguido é limitado (`Core/RetreatLimiter`: 1,5 s recuando, depois 3 s lutando mesmo perto), para o vai-e-volta com visão em torno de uma quina. Nenhum número de inimigo mudou (as duas constantes do limitador são do comportamento, não da dificuldade). Testes em `Retreat48Tests` (a geometria da falha com colisor real, a malha da pilha montada no teste).
- **Risco registrado, não corrigido** (chefões e Duelista): `BossEnemy`/`DuelistEnemy` também investem em linha reta contra o alvo e podem ficar presos do mesmo jeito se a malha cortar a linha perto de uma quina; as salas dos chefões não têm pilhas, então sem evidência de ocorrência. Se aparecer, usar `NavLine`.


## Conferência do maestro: inimigos travados (2026-12-20)

Numa cópia descartável, com a semente fixa, a `Etapa3_7f.SmokeTest` rodou com os scripts de inimigo de antes (`aa6120c`) e de depois (`0fb5238`) da correção:

- **Aríete: causa e correção confirmadas.** Pilha de carga (semente 2000213663): travou em 4 de 8 antes e em 0 de 9 depois. Doca (semente 29796357): travou em 4 de 4 antes (com o Soldador posto na posição da falha) e em 0 de 6 depois. O defeito existia em pelo menos duas salas do setor 1.
- **Soldador parado: causa NÃO confirmada.** Posto na posição da falha original, (-2,28; 2,12) contra (0; -1), na Pilha de carga e na Doca, ele atacou nas duas versões. A sala da falha original não foi registrada. A correção do recuo fica como prevenção, e ele não falhou em nenhuma execução posterior a ela. Se voltar a falhar, a fumaça agora imprime sala e semente: comece por elas.


## Entrega 4.8: 12 salas do setor 3 (decisões técnicas, 2026-12-20)

- **Salas** (`Editor/Etapa4_8.cs`, prefabs em `Salas/Setor3`; a cena sai de `Etapa3_5.CreateAll`): entrada "Antessala da criogenia", 10 de combate (dormitório frio, fileiras de sono, galeria de vigília, berços em escada, casa de refrigeração, triagem do despertar, antecâmara e anel do núcleo, passarela dos dutos, câmara dos lacrados) e a arena "Câmara do núcleo". O setor sorteia 8 a 10 salas. As salas cinza provisórias (`GreySpecs`) saíram.
- **Feitas para a mistura do setor**: nenhum ponto de Atirador; 4 ou 5 pontos de Perseguidor (o Guarda e os Civis ocupam vagas deles) e 1 ou 2 de Aríete, no máximo 6 por sala (teste `Sector3RoomsSuitItsMix`); meios abertos para o salto marcado e vãos retos para a investida. Nenhum número de inimigo, onda, chefão ou mistura mudou.
- **Peças** (`Editor/PropKitCryo.cs`, `PropKit` virou `partial`; materiais em `Materiais/Setor3`): cápsulas deitadas em fileira e em pé com figura escura e sem rosto (como o filtro mostra as pessoas), núcleo com anéis acesos, dutos; coluna e tanque do setor 2 reaproveitados com casco frio. Só visual: o colisor é do bloco.
- **Cor**: violeta puxado ao magenta, para não se confundir com o azul do setor 1 nem com o âmbar do setor 2; avisos de golpe vermelhos seguem legíveis. Setores 1 e 2 sem mudança.
- **Objetos do chão**: poucos (manta, sapato, mochila, brinquedo), os mesmos tipos do setor 2; nenhum texto nem fato novo de história.
- **Arena**: chefão provisório e placas de sempre, meio livre para o comandante da 4.9 (cápsulas em pé como cobertura baixa em largura, fileiras encostadas nas laterais, dois pilares do núcleo ao fundo). A porta segue levando ao corredor do final.
- **Testes**: os da 4.5 passaram a valer para os setores 2 e 3 (rota dupla, peças sem colisor e objetos longe dos pontos); fumaça e capturas da 4.5 viraram `RunSectorSmoke` e `RunCapturas`, usadas pela 4.8. A fumaça `Etapa4_8` vai até o corredor do final.


## Entrega 4.9: chefão 3, o comandante da arca (decisões técnicas, 2026-12-20)

- **Base**: `CommanderEnemy` sobre `BossBrain`, regras puras em `Core/CommanderPlanner`, números em `Dados/AjustesChefe3*` e `AjustesOndasChefe3`, montagem em `Editor/Etapa4_9.cs` (a cena sai de `Etapa3_5.CreateAll`). Chefões 1 e 2 e os números dos outros inimigos não mudaram.
- **Silhueta**: alto (2,8), quepe, barra de ombros, casaco, emissor na mão e perna ruim com tala. `LimpGait` dá o passo manco e o curvado da recuperação.
- **Golpes**: golpe de perto (aviso 0,6 s, 28 de dano); **varredura** (golpe próprio: um facho que gira por um leque de 150/190/210 graus, aviso 1,0 s, 30; volta na direção oposta a partir da fase 2; paredes e objetos fazem sombra, e o aviso desenha essa sombra); **ordem de fogo** (3/4/6 marcas sob o jogador, 1,1 s para sair, 22). O leque é lançado a 0,7 m de altura para parar nas paredes baixas do lado da câmera.
- **Por que é o mais difícil**: vida 760, mais que os outros dois; três ameaças diferentes e reforços. **Abertura**: depois da varredura (1,5 s) e da ordem (1,6 s) ele fica curvado e parado. Nenhum golpe tira mais de 40 (teste).
- **Planner**: a varredura devida (depois de 2 golpes) vem antes da ordem. Na primeira versão a ordem zerava a contagem e, contra quem gruda nele, a varredura nunca saía (achado nas capturas; há teste).
- **Reforços** (ritmo por fase 22/19/16 s, no máximo 2/3/3 vivos): Perseguidor, Civil, um Aríete na fase 2 e um Guarda na fase 3; sem Atirador. `BossWavePlanner` ganhou Guarda e Aríete.
- **Arena**: sem placas no chão no setor 3, para não misturar marcas. Placas seguem só no setor 1.
- **Teste antigo**: saiu de `DuelistTests` a linha que exigia o setor 3 sem chamado de chefão (obsoleta desde esta entrega).
- **Final (anotações antigas)**: rosto da esposa menor e com cabelo; parede do lado da câmera baixa para aparecerem as duas cápsulas; HUD (com a barra de vida) some no corredor.
- **GUID de `Setor1.unity`**: a montagem passou a copiar o conteúdo por cima, preservando o `.meta`; o build settings deixa de ficar com GUID antigo.


## Entrega 4.9: fumaça `Etapa4_9` falhava de vez em quando (2026-12-20)

- **Sintoma** (conferência do maestro em `f1cfd9a`): fase 1 incompleta em 90 s, sem nenhum golpe de perto.
- **Causa, na fumaça e não no jogo** (deduzida do código e do log): ela alternava o jogador entre colado e longe a cada gesto. Um ciclo ordem de fogo + varredura dura perto da pausa da ordem (9 s na fase 1), então a ordem podia estar pronta toda vez que ele colava; como ela vem antes do golpe de perto, o golpe não saía. Quem fica perto com a ordem em pausa leva o golpe.
- **Correção**: a fumaça põe o jogador onde está o que falta ver (colado até o golpe sair, e na fase 1 acertar; no leque até a varredura) e só depois alterna. As verificações não mudaram.
- **Validação**: 6 execuções seguidas com saída 0 e golpe de perto nas 3 fases; 482 testes. O jogo não mudou: o zip 4-9 continua o mesmo.

## HUD antes das armas (decidido pelo dono em 2026-12-20)

- O dono pediu a HUD antes das armas, inspirada (sem copiar) no Hades 2: valor exato da vida, melhorias visíveis, vida do chefão.
- Aprovada a proposta 1 (`docs/hud/proposta-1.png`: "Gostei, registra"), incluindo a ideia de a HUD ser parte do filtro da Voz e cair junto no final. Vira a fatia 4.3a do plano.
- Em aberto, para depois da HUD: como mostrar o dano de cada golpe na tela (vida ou escudo do inimigo).

## Entrega 4.3a: a HUD nova (decisões técnicas, 2026-12-20)

- **uGUI montado por código** no lugar do `OnGUI` para a HUD: Canvas em overlay com `CanvasScaler` (referência 1920x1080, modo Expand), painéis de canto cortado e barra em blocos como malhas próprias (`Scripts/Hud`), sem sprites, prefabs nem pacotes. Escala com a tela e recebe o que vem (armas na 4.3b, número de dano, se o dono quiser). As telas (menu, pausa, escolha, compra, fim) e a legenda continuam em `OnGUI`, que fica sempre por cima.
- **Cenas sem mudança**: `CombatHud` e `BossHud` já estavam na cena e passaram a montar o Canvas em tempo de execução.
- **Posições numa classe pura** (`Hud/HudLayout`), usada pelo Canvas e pelo `OnGUI`; os testes provam que nada se sobrepõe em 1280x720, 1920x1080, 2560x1440 e 2560x1080 com até 30 melhorias. A coluna das melhorias vira duas e encolhe os quadros.
- **Telas cheias escondem a HUD** (memória, pausa, compra, fim do ciclo, créditos); na escolha de melhoria ela fica, porque vida e melhorias ajudam a escolher.
- **Fonte**: a do sistema (Bahnschrift, com Segoe UI e Arial de reserva); nada é distribuído junto.
- **Nomes curtos dos setores** (`SectorDefinition.placeName`): "Porão", "Anéis" e "Núcleo" (os da bíblia, encurtados para caber no painel). Na barra do chefão o selo "(provisório)" não aparece, como no desenho aprovado; os nomes continuam provisórios.
- **Arma**: `PlayerTuning.weaponName` ("Lâmina", do desenho aprovado); a 4.3b troca pela arma equipada.
- **Final**: a HUD passa a aparecer no corredor (antes ficava escondida desde a 4.9) para poder falhar: quando o botão derruba o filtro, treme, pisca e some em 1,6 s junto com `FilterGlitch`. Nenhuma fala nova.
- **Atalho** `-lr-teste chefao1` (começa na arena do chefe de segurança), para ver a barra dele sem atravessar o setor.

## Armas adiadas e melhorias repensadas (decidido pelo dono em 2026-12-20)

- **Armas (4.3b) adiadas**: "só falamos em arma após ter uma versão demo pra Steam". O foco é fechar o básico do jogo (4.10 e depois a demo).
- **Melhorias**: o dono quer níveis, combinações que liberam uma terceira e mais aleatoriedade, inclusive escolhas ruins. Aprovada a proposta do maestro: 4.3c (níveis até 3, qualidade sorteada, pactos e dilema) e 4.3d (8 fusões por pares de melhorias, com efeito novo), ambas antes da 4.10. Hoje as 20 melhorias só mudam números e cada uma só pode ser pega uma vez (`UpgradeMath.Draw`).
- Riscos aceitos: a cura da Armadura muda a dificuldade (a 4.10 reajusta); o custo de um pacto nunca mata na hora; as fusões só entram depois de os níveis estarem firmes.

## 4.3c Melhorias com nível, qualidade e pactos (decididas pelo maestro dentro do que o dono aprovou em 2026-12-20)

- **Nível**: as 17 melhorias comuns vão até o nível 3. Pegar de novo a mesma sobe de nível e ela continua na oferta até o teto. O nível 1 tem os valores de antes (nenhum número de inimigo mudou); os degraus 2 e 3 **somam por cima** do anterior, com o mesmo número e a mesma operação, e ficam em cada asset (`UpgradeData.extraLevels`), não no código (`UpgradeCatalogDefaults.LevelSteps` só os escreve na primeira criação do asset e na migração de `Etapa3_2.EnsureUpgrades`). Valores (nível 1 → 2 → 3): Lâmina ×1,2 → ×1,15 → ×1,12 (acumulado ×1,55); Passo ×1,12 → 1,08 → 1,06; Casco +25 → +20 → +15; Recolher ×0,75 → ×0,82 → ×0,88; Preparo ×0,7 → ×0,8 → ×0,88; Reflexo ×0,7 → ×0,8 → ×0,88; Deslize ×1,25 → 1,15 → 1,1; Pele de fantasma +0,08 → +0,06 → +0,04; Alcance +0,3 → +0,2 → +0,15; Arco +40 → +25 → +15; Impacto ×1,5 → ×1,3 → ×1,2; Investida +0,5 → +0,35 → +0,25; Calo +0,3 → +0,2 → +0,15; Equilíbrio ×0,5 → ×0,7 → ×0,8; Golpe largo +0,25 → +0,15 → +0,1; Impulso ×1,2 → ×1,12 → ×1,08; Golpe demorado ×1,4 → ×1,2 → ×1,12 (cerca de 70% e 50% do efeito do nível 1).
- **Qualidade** (`Dados/AjustesMelhorias`): cada carta comum sorteia comum (70%), rara (15%, efeito ×1,5) ou fraca (15%, efeito ×0,7). O "efeito" é o que o degrau muda (multiplicador 1,2 vira 1,3 na rara; soma +25 vira +37,5). A carta mostra o rótulo em texto ("RARA +50%", "FRACA −30%", "COMUM") além da cor. A qualidade fica gravada na carta pega (`UpgradePick.strength`) e entra na conta dos números.
- **Pactos**: passam a 10 (os 3 de antes e 7 novos: Sangue quente, Sem fôlego, Armadura de chumbo, Mão pesada, Pele fina, Golpe amplo, Frenesi), todos com ganho e custo à vista na carta e no antes → depois (custo em vermelho). **Pacto não tem nível nem qualidade** (sempre nível I comum) e só se pega uma vez por tentativa: o custo tem de ser lido sem variação. Uma oferta comum traz um pacto com 33% e nunca mais de 1 (`maxPactsInCommonOffer`).
- **Dilema**: a cada sala, 1/6 de chance de as 3 cartas serem pactos (não há como pular: a tela nunca teve opção de pular); nunca dois seguidos; só a partir da 2ª oferta da tentativa (`dilemmaFromOffer`); só se sobram 3 pactos que cabem.
- **Piso de vida máxima = 50** (`PlayerTuning.upgradeHealthFloor`, metade da vida base). A conta nunca deixa a vida máxima da tentativa abaixo dele, e um pacto que levaria abaixo **não é oferecido** (`UpgradeMath.PactFits`). Hoje o pior custo somado (Fúria −20 e Sangue quente −25) deixa 55, então o piso só atua se a vida base cair ou pactos novos forem criados. A vida atual só é limitada ao máximo novo: nunca mata na hora.
- **Oferta** (`Data/UpgradeOffers`, pura): sorteio com semente (`Seed ^ Index·7919 ^ nº de cartas ^ nº de ofertas·104729`); uma carta que não mudaria nenhum número visível (degrau já no limite da conta, ex.: Pele de fantasma na esquiva de 0,25 s) não é oferecida.
- **Tela de escolha**: posições em `HudLayout.UpgradeChoice` (unidades da HUD, escala igual): entre a coluna das melhorias e o espelho dela, abaixo do aviso do chefão e acima da legenda da Voz; testes provam que não cobre a HUD em 1280x720, 1920x1080, 2560x1440, 2560x1080 e 3440x1440. Carta: faixa de qualidade/pacto, ícone, nome, "Nível II (sobe de I)", texto (só no nível I e nos pactos) e as linhas antes → depois sobre os números reais. A HUD mostra o nível em algarismo romano (II, III) no lugar do "×n".
- **Medição**: `RoomReport` ganhou `offers` (cada carta: nome, nível, qualidade, pacto, escolhida), `upgradeLevel`, `upgradeQuality` e `dilemma`; o resumo (`AttemptSummary`) conta ofertas, dilemas, pactos oferecidos e escolhidos, escolhas por nível e qualidade e oferecidas × escolhidas por melhoria. Linhas antigas continuam legíveis (campos ausentes ficam vazios; a seção diz "nenhuma medida").
- **Save**: sem migração. O save (`progresso.json`, versão 2) guarda só o corpo, os Fragmentos e a história; as melhorias da tentativa nunca foram gravadas (a tentativa em andamento não sobrevive a fechar o jogo) e o teste `ThePlayerTuningFloorStaysOutOfTheSavedProgress` prende isso.
- **Dificuldade**: os 20 efeitos antigos mantêm os valores no nível 1 e **nenhum número de combate de inimigo mudou**, mas o jogador agora pode ficar bem mais forte (níveis 2 e 3, cartas raras, pactos de ganho grande): a dificuldade total muda e o ajuste é da 4.10. Não medido.
- **Atalho de teste** `-lr-teste melhorias` (4.3c): na cápsula, 10 ofertas seguidas, com pacto (50%) e dilema (35%) mais frequentes (só em memória; os assets não mudam).
- Fora desta entrega: as fusões (4.3d), armas e número de dano na tela.

## Tela de escolha refinada (decidido pelo dono em 2026-12-20)

- O dono achou a tela de escolha da 4.3c com cara de "joguinho de Atari". Aprovada a proposta 1 (`docs/hud/escolha-proposta-1.png`: "Aprovo, registra"). Vira a fatia 4.3e do plano, antes das fusões (a 4.3d usa a carta dourada nessa tela).
- Cores por raridade: comum azul-acinzentado, rara ciano, pacto vermelho; dourado fica para as fusões. O rótulo escrito continua em toda carta (não depender só de cor).

### Como ficou (entrega 4.3e, decisões técnicas)

- **Desenho**: a tela de escolha (`Room/UpgradeChoiceView`) e a de compra do corpo (`Room/BodyShopView`) saíram do IMGUI e são uGUI montado por código, no mesmo visor da HUD (`CutPanel`, `HudUi`, a mesma fonte do sistema `Bahnschrift`/`Segoe UI`/`Arial`). Canvas de ordem 60 (acima da HUD, que é 50). A lógica (sorteio, escolha, entrada, tempo parado) continua em `UpgradeScreen` e `BodyShopScreen` com a mesma API pública; nenhuma regra de sorteio, nível, qualidade, pacto nem número de jogo mudou.
- **Fundo desfocado** (`Room/ChoiceBackdrop`): ao abrir, a câmera principal desenha um quadro numa `RenderTexture` com mipmaps e `mipMapBias` 3,4; mostrada numa `RawImage`, a amostragem trilinear faz o desfoque. Por cima, uma camada azul-escura (60%) e uma textura 1×4 repetida que faz as linhas de varredura (uma a cada 4 pixels, 7% de opacidade). Escolhida por ser a mais barata: sem pacote, sem shader, sem pós-processamento extra no Volume, um quadro desenhado por abertura e a textura solta ao fechar (o custo só existe com a tela aberta). Alternativas descartadas: pós-processamento de desfoque no Volume (precisa de um perfil só para a tela e mexe no filtro do final) e captura do quadro final (`ScreenCapture`, que pegaria a HUD junto e a duplicaria). O fundo fica num Canvas de ordem 49, **abaixo** da HUD, que continua inteira e legível por cima, só mais discreta (`CombatHud.Dim` = 0,55 enquanto a escolha está aberta). Sem câmera ou se o desenho falhar, só escurece (88%) e registra aviso.
- **Cores**: `Hud/ChoiceStyle` guarda as faixas como dado: comum azul-acinzentado, rara ciano, pacto vermelho e **fusão dourada já pronta e sem uso** (a 4.3d a liga). Carta fraca usa a faixa comum e diz "FRACA −30%" no rótulo; o rótulo escrito (COMUM, RARA +50%, FRACA −30%, PACTO) está em toda carta.
- **Conteúdo da carta** (`Hud/ChoiceCardModel`, puro e testado): três quadradinhos de nível (os que já se tinha cheios, o que se ganha com contorno branco e fundo leve, o resto vazio), "SEM NÍVEL" no pacto; "Nível I → II" na linha de nível; números com barrinha antes/depois na mesma escala (o maior dos dois valores com 20% de folga; o pedaço que muda é verde se melhora e vermelho se custa); pacto com os grupos GANHO e CUSTO (ganhos primeiro); prévia discreta do próximo nível (mesma qualidade comum) só quando existe um. `UpgradeLine` ganhou `beforeValue`/`afterValue` (números crus) para isso.
- **Ícones** (`Data/UpgradeIcons`): 128 px, hexágono de linha fina com brilho redondo e vidro leve, e o desenho de cada número em linha fina (distância até o traço, sem arte de terceiros), na cor da categoria. A mesma textura serve à carta, à tela de compra e à coluna de melhorias da HUD.
- **Animação** (`Hud/ChoiceMotion`, funções puras em tempo real, nunca `Time.deltaTime`, para funcionar com `Time.timeScale = 0`): as cartas entram uma depois da outra (0,14 s de intervalo, 0,3 s cada); o número "gira" (conta) do valor antigo ao novo em 0,55 s, ao abrir e de novo ao selecionar a carta; a carta selecionada sobe 16 unidades, brilha e ganha cantos de mira. Total com 3 cartas: ~1,3 s. Qualquer tecla ou botão **pula** a animação (a escolha em si só vale depois da pausa de segurança de 0,35 s, como antes). O dilema usa o mesmo visual, com o título "Dilema: toda carta tem um custo" e sem poder pular a escolha. Sem som (é de outra etapa).
- **Mouse**: passar o mouse seleciona a carta (só quando o mouse se mexe) e clicar escolhe, como antes; na compra, clicar na linha seleciona e clicar no botão compra.
- **Tela de compra do corpo**: coube e ganhou o mesmo visual (lista com nível em quadradinhos e preço à esquerda; detalhe com ícone, números com barrinha e botão de compra à direita; mesmo fundo). A linha de dica da cápsula ("B: melhorias do corpo · saldo") continua como texto simples, como a legenda da Voz, e não foi refeita.
- **Posições**: tudo em `HudLayout` (`UpgradeChoice`, `ChoiceCard`, `BodyShop`, `ShopDetail`), testado nos cinco tamanhos (1280×720, 1920×1080, 2560×1440, 2560×1080 e 3440×1440): nada cobre a HUD nem a legenda da Voz, nem o título encosta na carta que sobe. A altura de desenho é sempre 1080, então a carta é a mesma em todos os tamanhos (largura até 420, altura ~476).
- **Teste de entrada**: a fumaça `Etapa4_3e.SmokeTest` usa teclado e controle virtuais (em batch é preciso `backgroundBehavior = IgnoreFocus` e **não** chamar `InputSystem.Update()` à mão: o `wasPressedThisFrame` se perderia). Se algum dia o dispositivo virtual não chegar, o passo cai no atalho por código e avisa no log.
- **Fora desta entrega**: fusões (4.3d), armas, número de dano na tela. Pendência: nenhuma (a tela de compra coube).

## Entrega 4.3d: fusões (decisões técnicas do maestro, 2026-12-20)

- **Regra**: cada melhoria (as 17 comuns e os 10 pactos) ganhou **etiquetas** (`UpgradeData.tags`: Golpe, Movimento, Esquiva, Corpo; mostradas na carta da fusão). Uma **fusão** é uma melhoria dourada (`isFusion`) que pede **duas melhorias certas**, em qualquer nível (`requires`, nunca pacto): ao pegar a segunda, a fusão fica liberada e **vem garantida na oferta seguinte**, no lugar de uma das 3 cartas (no máximo uma fusão por oferta; as outras esperam as ofertas seguintes; uma oferta com fusão nunca é dilema). Se não for pega naquela oferta, volta nas próximas com a chance `fusionReofferChance` (50%, em `Dados/AjustesMelhorias`). **Sem nível, sem qualidade e uma vez por tentativa** (`RunState.OfferedFusions`, zera junto com as melhorias). Pactos não liberam fusão.
- **Dados**: as 8 fusões são assets em `Dados/Fusoes` (`UpgradeData` com `isFusion`), listadas em `UpgradeCatalog.fusions` (fora da lista comum de 27, então nada do sorteio e dos testes antigos mudou); **os números dos efeitos estão em `Dados/AjustesFusoes`** (`FusionTuning`) e o texto da carta e da HUD é escrito a partir deles (`Data/FusionInfo`). Nenhum número de melhoria existente mudou (teste `ExistingUpgradeNumbersDidNotChange`). Montagem dos assets: `Etapa4_3d.CreateAssets`.
- **As 8 fusões** (par que libera → efeito, números do asset):
  1. **Corrida** (Passo leve + Reflexo): depois de esquivar, o próximo golpe causa **+50%** de dano, por até 2,5 s depois da esquiva; gasta-se no golpe.
  2. **Contra a parede** (Impacto + Investida; o efeito é o "Aríete" do pedido, renomeado porque Aríete já é um inimigo): inimigo empurrado contra a parede (ou o limite da malha) leva **30** de dano; só conta batida com 2,5 m/s ou mais no momento do impacto (o empurrão base de 7 m/s freia a 30 m/s², então só dá com a parede a menos de ~0,7 m, ou ~1,6 m com Impacto; inimigos pesados, como o Aríete e o Guarda, quase não deslizam e quase nunca batem). A batida é detectada por um raio na malha a cada passo do empurrão.
  3. **Armadura** (Casco reforçado + Calo): depois de levar um golpe (que não mata), recupera **6** de vida.
  4. **Lâmina fantasma** (Pele de fantasma + Deslize longo): a esquiva corta quem ela atravessa (**14** de dano, raio 1,1 m, uma vez por inimigo por esquiva).
  5. **Eco** (Lâmina afiada + Golpe demorado): 0,1 s depois do impacto o golpe corta de novo, com **60%** do dano (acerta o mesmo alvo outra vez).
  6. **Ceifa** (Braço comprido + Arco largo): acertar **2 ou mais** inimigos num golpe recarrega a esquiva na hora (uma vez por golpe).
  7. **Combo** (Preparo curto + Recolher rápido): golpe que acerta recupera em **35%** do tempo.
  8. **Revide** (Golpe largo + Equilíbrio): ao levar um golpe (que não mata), uma onda de 3,2 m causa **10** de dano e empurra (10 m/s) quem está em volta; sai no quadro seguinte para não mexer no inimigo no meio do golpe dele.
  Impulso é a única melhoria comum fora de par (16 de 17 entram em fusões).
- **Legível**: a carta da fusão usa a faixa dourada de `Hud/ChoiceStyle` com o rótulo escrito **FUSÃO**, "SEM NÍVEL", a frase do efeito com os números e "Liberada por A + B" mais as etiquetas; ícone dourado próprio por efeito (`UpgradeIcons.ForFusion`); na coluna de melhorias da HUD o quadro da fusão tem moldura dourada que **acende quando o efeito dispara** e fica forte enquanto a Corrida está armada (`FusionState.Glow`); no mundo, um anel dourado/colorido marca onde Revide, Armadura, Lâmina fantasma, Eco, Ceifa e a batida do Contra a parede dispararam (`Feedback/FusionPulse`). Sem número de dano na tela e sem som novo (fora do escopo).
- **Código**: conta pura em `Core/FusionState` (Corrida armada, velocidade da recuperação do Combo, gatilho da Ceifa, dano do Eco, brilho para a HUD; testada sem cena); ganchos em `PlayerController` (esquiva, início do golpe, recuperação, `OnDamaged`, fila de efeitos do quadro seguinte) e em `EnemyBrain.WallSlam` (evento estático disparado quando um empurrão anda menos que a metade do esperado). O dano da batida entra no quadro seguinte, fora do `Update` do inimigo. `FusionState` cria o padrão de `FusionTuning` só quando lê (criar ScriptableObject na construção de um MonoBehaviour é proibido pela Unity).
- **Medição**: `OfferCardReport.fusion`; o resumo não conta fusão em nível nem qualidade.
- **Atalho de teste** `-lr-teste fusoes`: a tentativa começa na cápsula já com as 16 melhorias que liberam as 8 fusões, sem pacto nem dilema, e abre 10 ofertas seguidas; cada uma traz uma fusão nova (8 primeiras); depois joga-se normalmente com o que pegou.
- **Dificuldade (a 4.10 reajusta, não medido)**: a **Armadura cura** e dá fôlego em sala longa; o **Revide** e a **Lâmina fantasma** fazem dano extra defensivo; **Corrida**, **Eco**, **Combo** e **Ceifa** sobem dano e ritmo; o **Contra a parede** pune inimigo encostado na parede. O jogador que pega o par certo fica claramente mais forte: o ajuste fica para a 4.10, com a medição das tentativas.
- Fora desta entrega: armas (adiadas), número de dano na tela, som das fusões.

## Entrega 4.10: ciclo de ponta a ponta e ajuste (decisões técnicas do maestro, 2026-12-21)

- **Piloto do ciclo** (`Scripts/Debug/AutoPlay`, só com `-lr-autoplay` ou ligado pelo Editor): `-lr-ciclo` joga um ciclo inteiro (menu, setores 1 a 3 com os três chefões, corredor do final, memórias 21 e 22, botão, créditos) e volta ao menu em vez de recomeçar; `-lr-lutar` faz o jogador lutar de verdade (anda pela NavMesh até o inimigo mais perto e ataca com o golpe real, entrada pelo `PlayerInputReader.Script`) em vez de derrubar todo mundo com um golpe forte. Os dois usam a pasta própria (nunca a do jogador), `Combatant.GodMode` (ninguém fere o piloto) e ficam mudos. Se a luta não anda por 20 s de jogo, o piloto dá um golpe forte e conta uma "ajuda" (de 1 a 3 por ciclo medido: ele não contorna bem atiradores que fogem).
- **Fumaça `Etapa4_10.SmokeTest`** (sem `-quit`; precisa de placa de vídeo, o `fumacas.sh` já repete com placa; sem placa o `ChoiceBackdrop` derruba o Editor em `Camera.Render`, só no `-nographics`): um ciclo inteiro com o piloto rápido, confere os 3 setores, o save com `firstCycleCompleted`, 1 ciclo completo na medição e **zero erros e zero avisos de jogo no log** (resultado: nenhum aviso). `Etapa4_10.Medir` é a mesma corrida com o piloto que luta e grava o relatório em `val/medicao-piloto-4-10.jsonl`; o resumo sai pelo `AttemptSummary`.
- **O que o ciclo inteiro revelou**: nada quebrou (nenhum erro, aviso, estado preso, falha de save, de transição entre setores ou de créditos). Só o Editor sem placa cai no desfoque da escolha (limitação do `-nographics`, não do jogo). A fumaça `Etapa4_7` falhou uma vez ("o Guarda não ficou aberto depois da queda") e passou duas vezes seguidas na repetição: intermitente, de tempo; fica anotada para quem mexer no Guarda.
- **Medida** (piloto que luta, 5 corridas, tempo de jogo por setor; ele é invulnerável, mira perfeito e não hesita: é um piso, **não** a duração de uma pessoa nem a dificuldade): setor 1 de 3 min 0 s a 3 min 31 s; setor 2 de 3 min 53 s a 6 min 2 s; setor 3 de 1 min 31 s a 3 min 42 s; ciclo de 9 min a 11 min 54 s (meta: 8 a 12 min por setor, cerca de 30 min por ciclo). Salas comuns de 10 a 60 s; chefões de 4 a 13 s (o piloto fica na cara do chefão sem apanhar). A diferença entre corridas vem do sorteio das salas e das melhorias. Os setores 1 e 3 estavam "muito abaixo" por falta de salas; o 2 (4 a 6 min) estava mais perto.
- **Ajuste feito** (só estrutura, sem tocar vida, dano, velocidade nem melhorias): o sorteio do setor 1 passou de 8 a 10 para **10 a 12 salas** e o do setor 3 para **11 a 12** (cada pool tem 12 salas e não repete; o setor 2 fica em 8 a 10). Números em `Dados/Setores/Setor1.asset` e `Setor3.asset` (o setor 3 também em `Editor/Etapa4_10.cs`, que o gerador do setor 3 lê). Depois do ajuste o piloto fez o setor 1 em 3 min 27 s e 3 min 31 s e o setor 3 em 1 min 49 s e 3 min 42 s. **Isto não chega a 8 min com o piloto de propósito**: uma pessoa leva mais que o piloto (esquiva, recua, lê, hesita), e sem medida humana não se sabe quanto mais. Mais um passo agora sairia no escuro e subiria a dificuldade; o próximo número vem do ciclo que o dono jogar (lista abaixo).
- **Pacote**: `LastResort-teste-4-10.zip` (build de `Etapa3_6.Build`, `LEIA-ME` e formulário atualizados, todos os `.bat` de teste e dois novos, `Teste - ciclo completo.bat` e `(vida normal)`, que abrem o setor 1 pela pasta de teste). O `.exe` NÃO foi rodado de ponta a ponta nesta entrega (o ambiente automático barrou abrir o executável): o ciclo foi provado no Editor. **Antes de mandar a outra pessoa, jogue uma tentativa no `.exe`.**

### Para ajustar depois que o dono jogar o ciclo (botões em `Dados/` e o que medir)

Fonte: `medicao/tentativas.jsonl` da pasta do jogo (ou da pasta `teste/`), resumo pelo menu `LastResort/Resumo da medição` ou `Etapa3_7b.Summary -lr-jsonl "arquivo"`. Meta: 8 a 12 min por setor (tempo de relógio), cerca de 30 min por ciclo vencido, chefão entre as 2 salas que mais matam do setor.

| O que o resumo mostra | Botão | Onde |
| --- | --- | --- |
| setor curto demais (abaixo de 8 min) | ondas por sala (`minWaves`, `maxWaves`, `waveScale`), salas sorteadas (`minRooms`, `maxRooms`) | `AjustesOndasSala.asset`, `Setores/SetorN.asset` |
| setor longo demais (acima de 12 min) ou muita morte em sala comum | os mesmos, para baixo; `maxPerWave`, `maxRamsPerWave` | `AjustesOndasSala.asset` |
| chefão não é das 2 salas que mais matam | vida, golpes e reforços do chefão | `AjustesChefe*.asset`, `AjustesOndasChefe*.asset` |
| tempo por sala muito diferente entre salas do mesmo setor | quantos e quais inimigos, mistura por setor | `Setores/SetorN.asset` (`mix`) |
| ciclo vencido sem sofrer (poucas mortes, vida sobrando) | força das melhorias e das fusões (nível, qualidade, cura da Armadura); preço do corpo | `Melhorias/*.asset`, `AjustesMelhorias.asset`, `AjustesFusoes.asset`, `Corpo/*.asset` |
| não consegue comprar a primeira melhoria do corpo em 1 ou 2 tentativas | custo e fragmentos por sala | `Corpo/*.asset`, `BodyShop` |
| morte sempre pela mesma causa | o inimigo ou o golpe dessa causa (aviso, dano) | `Ajustes<inimigo>.asset` |
| a pessoa não acha ou não entende algo (porta, corpo, pacto, fusão) | não é número: anote para o dono decidir |  |

Pendência do dono, sem mudar nada: jogar o ciclo (ou pelo menos o setor 1 até o chefão e o final pelo atalho), mandar o `tentativas.jsonl`, e pedir para 1 ou 2 pessoas fazerem o mesmo (`docs/teste-4-10.md`). Armas continuam adiadas.

## 4.10b — Total de vida da HUD mudava (relato do dono, 2026-12-21)

**Relato:** "tem hora que é 400 de 400, tem hora que muda para 110 de 400". **Causa:** a HUD sempre leu `Combatant.Health.Current/Max` (uma fonte só, sem erro). Quem mudava o máximo era o atalho de teste (`-lr-teste`, vida 400, ou 100 com `-lr-vida-normal`): `RoomLoader.Start` fazia `Health.Reset(400)` só no começo da sala. Ao escolher uma melhoria (ou comprar corpo), `PlayerController.ApplyUpgrades` refazia o máximo a partir do asset (100 + ganhos = 110) e o 400 sumia; a sala seguinte voltava a 400. Fora do atalho (build normal, 100 de vida) o máximo só muda por melhoria, pacto e corpo, como deve.
**Regra única:** o máximo de vida = base (asset, ou a vida de teste no atalho) + corpo + melhorias/pacto da tentativa, com piso de 50 na tentativa (`upgradeHealthFloor`); vem sempre de `Combatant.Health.Max`, e a atual nunca passa dele (`Health.SetCurrent`). Ganho de máximo entra também na atual; perda só limita a atual.
**Correção:** a vida de teste virou parte da base: `UpgradeMath.ApplyBodyWithHealth` e `PlayerController.SetBaseHealth` (chamado em `RoomLoader.Start` no lugar do `Reset`); entra na base que a tela de escolha e as melhorias usam. Nenhum número de jogo mudou (só o atalho de teste deixa de perder a vida de teste). Testes `HealthTotalTests`.
**Nota ao dono:** no atalho de teste o total agora é 400 mais o que as melhorias/pactos somarem (ex. 410); no jogo normal é 100 mais o mesmo. A HUD mostra o número grande (vida atual) e "/ total" ao lado; se algo parecer errado de novo, mande a captura e o `.bat` usado.

## Entrega 4.11: dano na tela (decidido pelo dono em 2026-12-21; decisões técnicas do maestro)

**Do dono:** mostrar o dano que o jogador TOMA e o que ele CAUSA, cada um com interruptor nas opções (Controles, guardado em `opcoes.json` ao lado do volume, padrão ligado); valor exato sem casas decimais (arredonda para o inteiro mais próximo, nunca 0 se houve dano); preparar a distinção armadura x vida do inimigo sem inventar armadura (vem na 4.12).
- **Onde**: `Feedback/DamageNumbers` nasce sozinho antes da primeira cena (como o `AudioService`), escuta `Combatant.AnyHit` e a nova `Combatant.AnyHeal`, e desenha num Canvas de overlay (ordem 60, acima da HUD que é 50) com um pool fixo de `Text` (teto `DamageNumberModel.MaxAlive` = 28; cheio, o mais antigo cede). Usa a fonte e o contorno da HUD (`HudUi.Font`). Anima em tempo real (`unscaledTime`), então o hit stop não congela o número.
- **Regras puras** em `Core/DamageNumberModel` (testadas sem cena): `Round` (inteiro mais próximo, meio ponto sobe, qualquer dano > 0 vira no mínimo 1), `Tier`, `Style`, `ShouldShow`, `Jitter` (desvio determinístico) e `NumberSlots` (o pool). **Camada** (`NumberLayer.Life`/`Armor`): o estilo da armadura (azul-aço) já existe e está testado; hoje todo número é da vida. A 4.12 só precisa passar `Armor` quando o golpe tirar da armadura.
- **O número mostrado** é o dano do golpe (`HitInfo.damage`), não o capado pela vida que sobrava: o golpe que mata mostra o valor cheio, como no Hades. Os números de combate são inteiros hoje, então o arredondamento só aparece quando um dia houver dano decimal.
- **Peso**: comum, alto (tomado ≥ 40, causado ≥ 36; constantes de exibição em `DamageNumberModel`, não afetam combate) e fusão. "Golpe de qualidade rara" e "crítico" **não existem** como atributo do golpe (a qualidade é da carta de melhoria; não há crítico): ficam de fora. Fusão: `HitInfo.flavor = HitFlavor.Fusion` (campo opcional, só exibição) nos golpes de Eco, Lâmina fantasma, Revide e Aríete; a Corrida (que só aumenta o golpe normal) aparece como dano alto quando passa do limite.
- **Cores**: tomado vermelho, causado quase branco, alto causado amarelo claro, fusão dourado da HUD, cura verde do `ChoiceStyle.Gain`. Alto fica 1,6x maior; fonte base 36 a 1080p, escalada pela altura da tela. Sobem cerca de 8% da altura da tela em 0,75 a 0,95 s com leve desvio; vários números no mesmo corpo em 0,35 s sobem em degraus de 40 px; a cura sai deslocada para o lado.
- **Não cobre avisos**: o número nasce em cima da cabeça (`Combatant.HeadPoint`, topo do colisor) e sobe; os avisos de golpe ficam no chão. Capturas 1920x1080 e 2560x1440 conferidas (`C:\Projects\lastResort-builds\capturas-4-11`): ficaram legíveis; uma primeira versão (fonte 30) foi aumentada e ganhou o empilhamento.
- **Opções**: `OptionsStore.Options` (volume + dois interruptores) com a mesma gravação atômica; arquivo antigo sem os campos vale ligado; gravar o volume não apaga os interruptores. Em Controles, seção "Som e tela", duas linhas novas (setas ou Enter alternam). A cura segue o interruptor do "tomado". Leitura em `Feedback/DisplayOptions` (testes usam `Persistence.FolderOverride`).
- **Cura**: a Armadura (fusão) passou a curar por `Combatant.Heal` (mesmo efeito: soma e limita ao máximo; só na prática não ressuscita, o que já não acontecia porque o gancho sai antes quando o golpe mata).
- **Nada de combate mudou** (nenhum número, nenhum dano, nenhuma regra) e **nenhum som novo**.
- **Validação**: `DamageNumberTests`, 594 testes verdes, fumaça `Etapa4_11.SmokeTest` (golpe causado, fusão, alto, tomado, cura, desligar cada tipo, gravação em `opcoes.json`, teto do pool e que os números somem). Atalho `-lr-teste inimigos` (sala com vários inimigos). Pacote `LastResort-teste-4-11.zip` (`Teste - dano na tela.bat`); o `.exe` abre em batch sem exceção nova (as 5 exceções do render graph do URP em `-nographics` já existem no pacote 4-10 e não são deste trabalho).
- **Pendência do dono**: olhar no jogo. Ideias de ajuste se não servir: tamanho/duração em `DamageNumberModel.Style`, limiares `HighTaken`/`HighDealt`, interruptores já permitem desligar.


## Entrega 4.11b: animação dos números de dano (pedido do dono em 2026-12-21; decisões técnicas do maestro)

**Do dono (testando a 4.11):** "o dano está lá, mas fica visível por muito tempo e não tem animação, parece até um texto chapado que aparece do nada e começa a subir muito acima de quem tomou o dano" (referências: Hades, Fortnite). Só a apresentação mudou; nenhum número de combate, e as opções e os tipos (tomado/causado/cura) seguem iguais.
- **Dados, não código**: `Dados/Resources/AjustesNumerosDano.asset` (`Data/DamageNumberTuning`, carregado por `Resources`, com padrão no código se faltar). Vida 0,5 s (alto e fusão 0,6; cura 0,55), pop 0,6 → pico 1,25 (alto 1,55; fusão 1,7) → 1,0 em 0,12 s, brilho branco de 0,1 s no alto e na fusão, nasce 0,5 m abaixo do ponto da cabeça (peito), sobe 0,65 cabeça (0,3 m de cabeça = ~0,2 m) em ease-out cúbico, impulso lateral de 0,28 m no sentido do empurrão do golpe (`HitInfo.direction`; sem direção, sem impulso) que também desacelera, fade e encolhimento a 0,8 nos últimos 0,15 s, degrau de 38 px e espalhamento de 18 px (antes 40 e 34).
- **Curvas puras** em `Core/DamageNumberModel` (`Scale`, `Alpha`, `Travel`, `RiseMeters`, `Flash`), testadas em `DamageNumberCurveTests`; `NumberStyle` trocou `rise` por `popPeak` e `flash`. A subida agora é em metros no mundo (antes, fração da altura da tela), então acompanha a câmera.
- **Validação por imagem**: `Etapa4_11.Quadros` congela um relógio (`DamageNumbers.Clock`, só para captura) e fotografa 10 instantes de um golpe causado (25) e de um dano alto tomado (56): `C:\Projects\lastResort-builds\capturas-4-11b\tira.png`. A tira mostra o nascimento pequeno, o pico maior, o assentar, a subida curta e o fade final.
- **Validação**: 601 testes verdes, fumaça `Etapa4_11.SmokeTest`, pacote `LastResort-teste-4-11.zip` refeito (build novo). Ajuste fino: só editar o asset.


## Direção de arte: duas fichas para o dono (2026-12-21)

Pedido do dono em 2026-12-21: repensar graficamente o jogo, porque inimigos e protagonista são low poly e a história precisa de detalhe visual bom na queda do filtro. Análise completa em `docs/arte/direcao.md`, com três imagens de diagnóstico em `docs/arte/`. Nada no jogo nem em `docs/plano.md` mudou. Segunda opinião: a cargo do maestro, antes de apresentar.

Decisões técnicas tomadas na análise (técnica, decidida pela sessão): a sombra passa a ser um efeito sobre o modelo humano, controlado por um número por personagem; os tempos de combate continuam nos dados e as animações se ajustam a eles; 3D por IA local não entra no caminho por causa da placa AMD.

```text
DECISÃO D-ARTE-1 — Que cara o jogo vai ter: a direção de arte dos personagens

O que você está aprovando: "Os personagens do LastResort passam a ser pessoas modeladas em
estilo pintado (não realista), com esqueleto e animação de verdade. A sombra do primeiro
ciclo vira um efeito escuro e sinistro por cima desse mesmo modelo, e não um boneco
separado. A câmera pode se aproximar por instantes em momentos marcados (entrada de
chefão, a esposa, a queda do filtro, a reimpressão). Uma prova numa sala só vem antes de
fazer o elenco, e eu aprovo essa prova."

Por que agora: o próximo passo é arte (as sombras sinistras com sangue). Feito sobre os
bonecos atuais, esse trabalho seria refeito logo depois.

Contexto que você precisa saber:
- O protagonista hoje é uma pílula sem braços, os inimigos são bonecos de cápsulas e o
  rosto da esposa no final é um disco laranja. Não existe esqueleto nem animação de golpe,
  esquiva ou morte. Cenário, luz e HUD já estão bons. (fato, conferido no código)
- No combate, um personagem ocupa cerca de 115 pixels de altura em Full HD, 160 em 1440p e
  240 em 4K. Ali se lê corpo, roupa, cabelo e movimento; rosto só com a câmera perto, em
  retrato ou nas memórias. (fato, medido)
- O plano dizia que tirar o filtro é "troca de material, não arte nova". Só vale se a
  pessoa já existir por baixo da sombra: ela é modelada uma vez e serve ao primeiro ciclo,
  aos lampejos, ao final e ao segundo ciclo. (inferência nossa)
- Nenhuma opção muda inimigos, mecânicas ou números de combate. As sombras com sangue
  entram em todas: a mancha é preta com filtro e fica vermelha quando ele cai.

Opções:
A) Vultos sem rosto — sem filtro, viram figuras lisas de roupa e cor (como INSIDE).
   + O mais barato; dá para fazer em casa.
   - Riscos: a revelação do final perde força (chance alta; impacto alto); destoa das
     memórias com rosto (média; médio).
   Custo: até US$ 800, 3 a 5 semanas ou mais. Volta atrás? Sim, refazendo os modelos.
B) Gente pintada sob a sombra — pessoas em estilo pintado (como Hades), com a sombra por
   cima; rosto nas aproximações e nas memórias.
   + O inimigo vira gente de forma convincente, com um modelo só para os dois ciclos.
   - Riscos: a animação mudar a sensação do combate que você aceitou, mesmo com os números
     iguais (média; alto; por isso a prova é jogada, não só vista); depender de um bom
     artista (média; médio; contrata-se por etapas); estilo incoerente entre modelo e
     memórias (média; médio; aprova-se uma folha de estilo antes).
   Custo: US$ 8 a 16 mil no nível recomendado, mais US$ 3 a 9 mil das 22 ilustrações das
   memórias, ou seja, até uns US$ 25 mil no total. Há uma versão toda feita em casa por
   US$ 300 a 800, sem as memórias, com elenco genérico. São estimativas. Prazo estimado de
   6 a 10 semanas; o revisor acha otimista, então trate 10 como o começo, não o teto.
   Volta atrás? Fácil até a prova; depois, com custo.
C) Realismo — pessoas realistas de gerador de humanos.
   + O melhor rosto possível de perto.
   - Riscos: rosto realista mal animado fica estranho (alta; alto); destoa do cenário e das
     memórias (alta; médio); pesado para um estúdio de uma pessoa (alta; alto).
   Custo: US$ 15 mil ou mais, 3 meses ou mais (estimativa). Volta atrás? Com custo alto.
D) Adiar — fazer só as sombras com sangue sobre os bonecos atuais.
   + Nenhum gasto agora.
   - Riscos: o trabalho é refeito depois (alta; médio); o final continua fraco (certo; alto).
   Custo: 1 a 2 semanas agora, repetidas depois. Volta atrás? Sim.

Recomendação: B — põe a pessoa onde a câmera mostra (corpo, roupa, gesto) e o rosto onde
ele cabe, sem pagar por detalhe que não aparece. A prova terá também uma tecla para
comparar a câmera de hoje com uma um pouco mais perto; você escolhe jogando.
Segunda opinião (fable): concorda com a B; pediu custo total, prazo menos otimista, o risco
da sensação do combate e a comparação de câmera. Tudo incluído acima.
Se você não responder: a arte não começa e as sombras com sangue esperam.

Responda: letra, ou letra + ajuste, ou "explica melhor".
```

```text
DECISÃO D-ARTE-2 — Quanto gastar agora com a arte (só se a direção for a B)

O que você está aprovando: "Autorizo até US$ 50 em imagens de conceito e, depois de eu
escolher o visual por elas, até US$ 2.500 para um artista fazer um personagem de prova. A
contratação só acontece depois que eu vir o artista, o preço e as condições. O teto para o
elenco inteiro eu decido depois de jogar a prova." (texto da opção B)

Por que agora: sem isto nenhuma imagem é gerada, e você só aprova mudança no jogo depois de
ver imagem.

Contexto que você precisa saber:
- A primeira rodada pode sair sem dinheiro novo: a sua conta do vidIQ tem 114 créditos, e 8
  imagens custam 96. Sobram 18 até a renovação, em 15 de janeiro. (fato, consultado hoje)
- A prova feita em casa mostra se funcionam o efeito da sombra, a animação e a câmera. Não
  mostra a qualidade final: o modelo sai de um gerador gratuito, com cara genérica.
- Preço de artista é estimativa, tirada de sites de fornecedores: folha de desenho do
  personagem US$ 300 a 2.000; modelo 3D estilizado US$ 300 a 1.500 (principal: até 5.000).
- A Steam exige declarar o que é gerado por IA e chega ao jogador. Imagem usada só como
  referência interna não vai no jogo e, na nossa leitura, não entra. Texto também conta:
  se as falas ou memórias tiverem sido escritas com IA, isso terá de ser declarado.

Opções:
A) Só imagens e prova em casa — até US$ 50.
   + Quase nenhum gasto.
   - Riscos: você rejeitar uma boa direção por ver um boneco genérico ao lado de imagens
     bonitas (média; alto); modelagem feita pelas sessões é caminho não testado (média;
     médio).
   Custo: até US$ 50. Volta atrás? Sim, fácil.
B) Imagens, prova em casa e um personagem de artista — até US$ 2.550, em etapas.
   + Você julga a qualidade real dentro do jogo antes de pagar pelo elenco.
   - Riscos: artista atrasar ou decepcionar (média; médio; é um personagem só). Pede tempo
     seu: aprovar o artista, assinar, pagar e comentar as revisões. Eu preparo a busca, o
     pedido e a comparação.
   Custo: até US$ 2.550. Volta atrás? Sim entre as etapas; o que já foi pago não volta.
C) Autorizar já o elenco — até US$ 16 mil, por etapas, sem as memórias.
   + Menos paradas para decidir.
   - Riscos: comprometer o dinheiro antes de ver algo no jogo (média; alto); a estimativa
     estourar (média; médio). Mais tempo seu com artista e revisões.
   Custo: US$ 8 a 16 mil. Volta atrás? Sim entre as etapas; o que já foi pago não volta.
D) Kit comprado com artista só nos 5 personagens principais — corpos e roupas prontos,
   cabeças e pintura sob medida.
   + Pode sair bem mais barato que a C.
   - Riscos: cara de "jogo de peças prontas" (média; alto); não achar kit que combine com a
     história (média; médio). Os kits ainda não foram pesquisados a fundo.
   Custo: não estimado. Volta atrás? Sim, antes de comprar.

Recomendação: B — a prova em casa testa o funcionamento e o personagem do artista testa a
beleza. Enquanto você olha as imagens, pesquiso os kits da D, para compará-los com preço
antes de decidir o elenco.
Segunda opinião (fable): concorda com ajustes; foi quem propôs pagar um personagem de
artista já na prova e lembrar a opção dos kits.
Se você não responder: nada é gerado nem comprado.

Responda: letra, ou letra + valor, ou "explica melhor".
```

### Respostas do dono às duas fichas (2026-12-21)

- **D-ARTE-1: B, "gente pintada sob a sombra"**, com o texto aprovado que está na ficha. Palavras dele: "D1 - B, analise todas as LLMs que temos a disposição, estão no repo youtubegen e memeGen, todas estão disponíveis pra uso."
- **D-ARTE-2: caminho próprio do dono, no lugar das opções da ficha.** Palavras dele: "Não precisamos ter teto, nem usar o vidIQ para isso, é melhor deixar ele apenas para auxiliar no youtubeGen, porém temos OPENAI, Claude, Runway, elevenLabs, fal.ai, não temos intenção de contratar artistas no momento, então é 100% IA com revisão e qualidade humana."
- O que isso fixa: sem artista contratado; arte gerada por IA, com o dono revisando e aprovando; sem teto de gasto nas APIs que ele já tem (OpenAI, Anthropic, Runway, ElevenLabs, fal.ai); vidIQ fora deste projeto. Conta, assinatura ou serviço novo não foi autorizado e continua passando por ele. Cada entrega informa quanto gastou.
- Consequência aceita no caminho: a arte de IA que chega ao jogador tem de ser declarada no formulário da Steam (contexto que estava na ficha).
- Fica superado em `docs/arte/direcao.md`: os níveis de orçamento com artista e a recomendação de não usar IA em personagens e memórias. A ressalva técnica (malha que não dobra bem, rosto instável) continua sendo o maior risco e precisa ser testada antes do elenco.
- Chaves: ficam nos `.env` dos projetos `memesGen` e `youtubeGen`; lidas de lá na hora do uso, nunca copiadas para este repositório nem mostradas.

## Imagens de conceito e caminho de 3D: ficha para o dono (2026-12-21)

A segunda opinião é rodada pelo maestro antes de apresentar.

```text
DECISÃO D-ARTE-3 — Se o visual das imagens vale e como fazer os personagens em 3D

O que você está aprovando: "O estilo das imagens de conceito vale como alvo, com a 1B como
referência principal. As imagens 2, 3, 4 e 7A são refeitas com as correções listadas, e a
5, a 6 e a 8 são ajustadas para ele, a esposa e o comandante terem por volta de 40 a 45
anos. Eu aprovo as novas antes de virarem personagem. Os personagens são feitos pelo Tripo
(IA que transforma imagem em modelo 3D), com esqueleto e ajustes no Blender. A prova numa
sala do jogo começa já, com o Civil armado e o protagonista." (texto da opção A)

Por que agora: a prova dentro do jogo espera esta resposta. É a primeira vez que você verá
isso jogando.

As imagens, uma a uma (pranchas em docs/arte/conceito/):
- 1A (meio sombra, meio gente): vale pelo efeito; a roupa saiu com cara de camuflagem.
- 1B (o mesmo homem como sombra e como pessoa): a melhor; é a referência.
- 2 (tela de jogo): refazer. Mostra homens já revelados no setor 1, onde a história pede só
  sombras; entrega a virada cedo demais. E o preto quase some no chão escuro.
- 3 (protagonista): refazer o traje, que ainda tem facetas de low poly.
- 4 (golpe com sangue): o sangue está ótimo, mas a sombra virou criatura, com garras e pés
  descalços. Tem de ser a mesma pessoa da 1B. O traje também tem facetas.
- 5 (esposa e filhos), 6 (comandante) e 8 (memória): boas, mas as idades não combinam. Ele
  parece ter uns 35 anos, as mãos dele na memória e o melhor amigo uns 60, a esposa uns 50.
- 7A (os 8 inimigos como pessoas): refazer três. O Corredor (homem negro descalço, de
  quatro) e o Aríete (homem negro enorme, punhos no chão) podem ser lidos como estereótipo
  racista. O Guarda virou um robô, grande demais ao lado do chefão.
- 7B (os mesmos como sombras): boa; acompanha as mudanças da 7A. A sombra terá sempre dois
  olhos pálidos (hoje varia entre um e dois).

O que o teste de 3D mostrou (fato, no Blender, ainda fora do jogo):
- O modelo do Civil saiu parecido com a 1B e leve o bastante para o jogo. Andou, golpeou e
  caiu sem a roupa rasgar, e a Unity aceitou o esqueleto.
- Pontos fracos: de perto, os dedos deformam e o cano atravessa a mão; o cano parece de
  madeira; o rosto perdeu o medo. Na distância do jogo isso quase não aparece.
- Um fio de luz fraca na parte de cima do corpo faz a sombra se ler no escuro, sem neon.
- Não testado: animação pronta de biblioteca, casaco longo do comandante, armação do Guarda
  e tudo isso rodando no jogo. O macacão é um dos casos mais fáceis.

Opções:
A) Aprovar o estilo, começar a prova e corrigir as imagens em paralelo.
   + Você joga a prova antes, e nada com defeito vira personagem.
   - Riscos: o efeito no jogo ficar pior que na imagem (média; médio; a prova existe para
     isso); as animações não encaixarem bem nos tempos do combate (média; alto; é a primeira
     coisa que a prova testa).
   Custo: poucos dólares de API. Volta atrás? Sim, fácil.
B) Aprovar todas as imagens como estão e seguir.
   + Nenhuma parada para rever imagem.
   - Riscos: os defeitos acima passarem para o elenco (alta; alto).
   Custo: o mesmo agora, mais retrabalho depois. Volta atrás? Com custo.
C) Refazer as imagens primeiro e só depois começar a prova.
   + O alvo fica fechado antes de mexer no jogo.
   - Riscos: atrasar a resposta mais importante, se funciona jogando (certo; baixo).
   Custo: menos de US$ 0,10 por imagem. Volta atrás? Sim.
D) Como a A, com o Meshy no lugar do Tripo.
   + Rosto e tecido mais nítidos de perto.
   - Riscos: o cabelo vira um capacete liso, pior justo na silhueta da sombra (alta; médio).
   Custo: cerca de US$ 1,20 por modelo, contra 0,50. Volta atrás? Sim, fácil.

Em todas: arte de IA que chega ao jogador é declarada na Steam; antes do lançamento é
preciso confirmar com o fal.ai (o serviço que nos dá acesso ao Tripo) que os modelos são
nossos. Não bloqueia a prova.

Recomendação: A — o estilo está certo, e a dúvida que sobra só se resolve jogando.
Segunda opinião (fable): discordou da primeira versão, que aprovava quase todas as imagens;
os defeitos acima foram apontados por ele e conferidos pelo maestro. Concorda em seguir com
o Tripo para a prova.
Se você não responder: a arte para aqui e o jogo continua com o visual de hoje.

Responda: letra, ou letra + ajuste, ou "explica melhor".
```

**Resposta do dono à D-ARTE-3 (2026-12-21): A.** Palavras dele: "Aprovado, continue com a recomendação." Vale o texto da opção A na ficha: estilo aprovado com a 1B como referência; 2, 3, 4 e 7A refeitas; idades de 5, 6 e 8 entre 40 e 45 anos; o dono aprova as novas imagens antes de virarem personagem; Tripo e Blender; a prova A1 começa já.

## Arte A1, parte 1: o golpe do Civil cabe nos tempos do jogo (2026-12-21, técnica)

- **O tempo do dado manda no clipe.** O clipe de golpe tem marcas fixas (aviso até 50%, impacto até 60%, depois a recuperação) e cada fase do golpe percorre o seu trecho (`Core/StrikeClipTime`). O Animator recebe esse tempo por parâmetro; mudar um número de combate não pede refazer animação.
- **Prova** (`ArteA1.ProvaTempo`, em batch, com os tempos reais de `AjustesCivil`): a 30, 60 e 144 quadros por segundo, a ponta do cano está no alto (1,93 a 2,01 m) quando o impacto começa e embaixo, 1,03 a 1,06 m à frente, quando ele acaba.
- **Animações feitas no Blender por script próprio**, sem Mixamo, Meshy nem conta nova: o cano pede as duas mãos na mesma peça, o que clipe de biblioteca não resolve sem ajuste. Seis clipes: parado, correr, hesitar, golpe, dano e morrer.
- **Esqueleto Humanoid da Unity**, para os clipes servirem a outros corpos. O cano tem osso próprio, filho da mão direita, mantido por uma máscara, para poder cair na morte.
- **Dedos:** cada dedo fecha até encostar no cano, em vez de dobrar um ângulo fixo. A textura de metal com ferrugem do cano está pronta (`Cano_Cor.png`), ainda sem material no jogo.

## Imagens de conceito corrigidas: ficha para o dono (2026-12-21)

```text
DECISÃO D-ARTE-4 — As imagens corrigidas valem? (a do protagonista destrava a prova no jogo)

O que você está aprovando: "Aprovo as imagens de conceito corrigidas como alvo da arte do
jogo. O protagonista passa a ser o da imagem 3: homem de cerca de 43 anos, macacão de tecido
claro e novo, visor escuro, lâmina curta e reta. Ele já pode virar personagem 3D para a prova
numa sala. O elenco dos 8 inimigos é o da imagem 7A." (texto da opção A)

Por que agora: a prova jogável já está sendo montada com o inimigo Civil armado. O
protagonista só entra nela depois do seu sim na imagem 3. As outras imagens não travam a
prova; travam o resto do elenco, que vem depois.

Onde ver: quatro pranchas para celular, em docs/arte/conceito/ (prancha-1 a prancha-4), com
o "antes" pequeno ao lado.

Contexto que você precisa saber:
- Você aprovou o estilo em 2026-12-21, com a imagem 1B (o mesmo homem como sombra e como
  pessoa) de referência, e mandou corrigir as outras. (decisão sua)
- Prancha 1, imagem 3, PROTAGONISTA: o traje de placas com cara de low poly virou um macacão
  de tecido claro, limpo demais para aquele mundo, de propósito: ele acabou de ser impresso.
  Já há a folha de quatro vistas que o gerador de 3D pede, com a lâmina separada.
- Prancha 2, imagem 4, GOLPE: quem leva o golpe agora é uma pessoa vestida e de botas, em
  sombra. O sangue preto no chão e na parede ficou.
- Prancha 2, imagem 2, TELA DE JOGO: no setor 1 só há sombras. O chão clareou para elas se
  lerem, sem contorno de neon. No jogo isso pede clarear um pouco o chão de verdade.
- Prancha 2, imagens 1A e 1B: a 1A perdeu a camuflagem. A 1B só ganhou o segundo olho.
- Prancha 3, imagens 7A e 7B, ELENCO, da esquerda para a direita: Perseguidora do leste
  asiático; Atirador negro de óculos; Aríete, um homem loiro forte, em pé; Soldadora do sul
  da Ásia; Escudeira andina de 60 e poucos anos; Corredor ruivo e magro, vestido e calçado;
  o Civil da 1B; Guarda, uma mulher latina grande, em traje acolchoado com placas amarradas.
  São 4 mulheres e 4 homens. A distribuição é escolha nossa e pode mudar.
- Prancha 4, imagens 5, 8 e 6, FAMÍLIA E COMANDANTE: ele, a esposa e o melhor amigo têm agora
  todos por volta de 43 anos. As crianças da cápsula são as mesmas da mesa do café.
- Para você olhar com atenção: (a) na 5, há um corpo em sombra e manchas de sangue no chão no
  mesmo quadro em que as crianças dormem; elas não participam de nada violento e a
  composição é a que você já tinha visto, mas a escolha é sua; (b) na 7A, a Guarda é muito
  larga por causa do traje, no limite do esqueleto comum; (c) o rosto do protagonista, abaixo
  do visor, é de um homem comum de queixo quadrado, sem marca própria.
- Uma imagem não garante o modelo: no teste do Civil, o 3D perdeu parte da expressão do rosto
  e os dedos pediram ajuste. (fato, teste no Blender)
- Custo desta rodada: US$ 2,26 por 29 imagens geradas, tudo direto na OpenAI, cujos termos passam a imagem ao
  cliente. Nada no fal.ai. (medido)

Opções:
A) Aprovar todas.
   + O protagonista entra na prova já; o elenco fica definido para depois.
   - Riscos: o modelo 3D perder parte do acabamento da imagem (média; médio; a prova mostra
     antes de fazer o elenco); o macacão claro parecer simples demais em movimento (baixa;
     médio; troca-se a roupa sem refazer o corpo).
   Custo: cerca de US$ 0,50 a 1 pelo modelo do protagonista. Volta atrás? Sim, fácil até o
   elenco ser modelado.
B) Aprovar só o protagonista (imagem 3) e comentar as outras com calma.
   + Destrava a prova sem pressa no resto.
   - Riscos: o elenco esperar pelos seus comentários (média; baixo agora).
   Custo: o mesmo. Volta atrás? Sim, fácil.
C) Pedir ajustes antes, dizendo o número da imagem e o que mudar.
   + Nada vira modelo com algo de que você não gostou.
   - Riscos: se for na imagem 3, a prova roda sem o protagonista novo (certa; médio).
   Custo: menos de US$ 0,10 por imagem, minutos. Volta atrás? Sim.

Recomendação (do maestro, depois de olhar as imagens): C só na imagem 3, aprovando todas
as outras. O protagonista está bem feito, mas sem identidade: o visor parece uma venda, a
roupa é lisa demais e sumiu a ideia de corpo impresso. É quem o jogador vê o tempo todo e
quem estará na página da Steam. Três versões novas, com visor de aparelho, linhas de
impressão no traje e um detalhe próprio; a prova segue com o dublê, então nada atrasa.
Segunda opinião (fable): revisou as imagens, não esta ficha. Apontou quatro correções
obrigatórias (lâmina e botas na 4, a sombra do comandante na 6, recorte e legenda de duas
pranchas), todas feitas depois e conferidas por nós, e os pontos (a) e (b) acima. A revisão
da ficha é do maestro, antes de apresentar.
Se você não responder: a prova segue só com o Civil armado; protagonista e elenco esperam.

Responda: letra, ou letra + ajuste (ex.: "A, mas o Corredor mais velho"), ou "explica melhor".
```

**Resposta do dono à D-ARTE-4 (2026-12-21): C** ("Opçao C"). As imagens 1A, 1B, 2, 4, 5, 6, 7A, 7B e 8 valem como alvo da arte, e o elenco dos 8 inimigos é o da 7A. O protagonista (imagem 3) ganha três versões novas para o dono escolher, antes de virar personagem 3D; depois as imagens 2 e 4 recebem o traje escolhido.

## Arte A1, parte 2: ponte de animação e Civil na sala (2026-12-21, decisões técnicas)

- **Quem manda no tempo é o combate.** `Style/CharacterAnimator` só lê o cérebro ou o jogador (leituras públicas novas, sem escrita) e põe o clipe no ponto certo; regras puras em `Core/CharacterMotion`. Medido em jogo com o modelo novo: aviso 0,550 s, impacto 0,121 s, recuperação 0,699 s (dado: 0,55 / 0,12 / 0,70); dano 12.
- **O corpo no chão é só o desenho.** Na morte o modelo se solta do inimigo, que segue sendo destruído como antes; a contagem da sala não muda e o corpo, sem colisor, some depois de 6 s.
- **Um número por personagem** (`Style/PersonLook`, 0 pessoa, 1 sombra) lido pelo shader `LastResort/Pessoa`. A posição de repouso é gravada na malha na importação (`Editor/ArteImporter`), para o ruído e os olhos ficarem presos ao corpo.
- **Contraste sem mudar o clima:** clarão fraco no chão só em volta de cada sombra (`ClaraoChao`), em vez de clarear a sala.
- **Módulo de partículas da Unity ligado** no manifesto (oficial, gratuito), para a fumaça.
- **Só no atalho `-lr-teste arte`:** o molde do Civil é vestido na carga da sala; a cena e o jogo normal não mudam.

## Arte A1, parte 3: dublê, aviso em contorno e contraste (2026-12-21, decisões técnicas)

- **O aviso do golpe é um contorno por fora do corpo** (passe "Aviso" de `LastResort/Pessoa`), em vez de tinta por cima: o rosto, a roupa e o preto da sombra ficam inteiros. Mesmo tempo e mesma origem (`BodyTint.Warning`); a placa no chão não mudou.
- **Guarda baixa:** parado, o Civil segura o cano para o lado direito, abaixo do queixo; com a câmera de cima, ele não entra mais na frente do rosto. No meio do golpe o cano ainda cruza o rosto por instantes.
- **O clarão do chão segue a câmera, não o corpo:** cobre o chão que aparece atrás da figura inteira. Medido colado ao corpo: 25/255 ou mais em todas as posições, menos na beira da plataforma com a câmera de perto (18 a 19).
- **Dublê do protagonista:** manequim provisório no mesmo esqueleto; trocar o modelo é trocar uma referência em `Dados/Resources/ProvaArte.asset`. Medido em jogo: golpe 0,47 s e dano 25, esquiva 0,25 s, clipe no ponto do combate em todos os quadros. O pé apoiado ainda escorrega cerca de um terço do caminho ao correr de lado.
- **Capturas em ciano** eram o Editor desenhando antes de compilar o shader; as capturas agora esperam a compilação. A conferência no `.exe` (`Scripts/Debug/ArtProofRun`, `-lr-arte-fotos PASTA`) está escrita e ainda não foi rodada.

## Arte A1, parte 4: conferência no `.exe` e pacote (2026-12-21, técnica)

- **No `.exe` a prova sai certa:** a primeira troca do filtro é em brasa, sem ciano; o texto da HUD na cápsula é nítido (o borrado era só das capturas do Editor); F1 e F2 funcionam com teclas de verdade.
- **Tempo de quadro** (1920x1080, Radeon RX 7900 XTX, uma medida de 5 s): sem Civis 1,86 ms; 8 Civis em sombra 2,87 ms (pior 1%: 16,8 ms); 8 Civis como pessoa 2,55 ms (pior 1%: 4,0 ms). A sombra custa cerca de 1 ms nesta placa, que é forte; numa placa fraca não foi medido. O pico do pior 1% não foi investigado.
- **Conferência automática muda:** `-lr-arte-fotos PASTA` roda sem som; com `-lr-arte-video` grava um trecho curto em vez das fotos. O atalho que o dono usa continua com som.
- **`ArteA1.SmokeTest` falhava conforme a sala sorteada** (o roteiro, não o jogo): corria a partir de um ponto colado num bloco (sala Esteira) ou até a parede (Corredor de contêineres). O ponto agora é medido com a física; conferido nas 10 salas de combate do setor 1.

## Três versões do protagonista: ficha para o dono (2026-12-21)

```text
DECISÃO D-ARTE-5 — Quem você vai controlar: qual das três versões vira o protagonista

O que você está aprovando: "O protagonista passa a ser a versão 2, o manto: homem de cerca de
43 anos, roupa clara recém-impressa, manto rígido em degraus só no ombro esquerdo com borda
laranja, visor de duas lentes de tamanhos diferentes e lâmina curta. Ele já pode ganhar a
folha de quatro vistas e virar personagem 3D." (texto da opção 2; nas outras muda a descrição)

Por que agora: a prova jogável já tem o inimigo Civil com o modelo novo. O protagonista só
entra nela depois desta escolha. As imagens da tela de jogo e do golpe também esperam para
trocar a roupa dele.

Onde ver: docs/arte/conceito/prancha-5-protagonista.jpg, feita para o celular. Cada versão
aparece de frente, de cima, na sala e no tamanho real do jogo. No fim, as três lado a lado e
só o contorno.

Contexto que você precisa saber:
- Você aprovou as outras imagens e recusou o protagonista anterior: o visor parecia venda, a
  roupa era lisa demais e não havia ideia de corpo impresso. (decisão sua, 2026-12-21)
- No jogo ele tem cerca de 115 pixels de altura em Full HD. A essa distância o que se vê é cor,
  contorno e movimento; rosto e linhas finas somem. (medido)
- A história esconde do jogador, até o setor 3, que ele é uma cópia fabricada. No começo ele
  tem de passar por soldado humano. (regra da história)
- Comum às três: mesma idade, olhos sempre cobertos, linhas finas de impressão na pele e na
  roupa, tudo novo demais, cor clara, lâmina curta, laranja como cor de destaque.
- As imagens mostram a ideia. A folha de quatro vistas, com as costas, vem depois da escolha:
  ninguém viu ainda nenhuma das três por trás. O modelo 3D perde parte do acabamento. (fato)
- Laranja também é a cor da luz da porta e de lâmpadas da sala. Na imagem parada não
  confundiu, mas não testamos em combate. (inferência nossa)
- Custo desta rodada: US$ 1,76 por 22 imagens, direto na OpenAI, cujos termos passam a imagem
  ao cliente. (medido)

Opções:
1) O anel — um anel grosso e rígido nos ombros, como a gola de um escafandro sem o capacete.
   + O contorno mais original; de cima, a cabeça fica dentro de um círculo. Peça simples de
     modelar, presa ao peito. Parece lacre de cápsula e não entrega a história.
   - Riscos: ficar cômico, com cara de boia ou travesseiro de pescoço, num jogo trágico
     (média; alto; só se vê em movimento); o anel atravessar queixo e braços na esquiva e no
     golpe (média; médio; diminuir o anel).
2) O manto — um manto curto e rígido, em degraus, só no ombro esquerdo; a borda laranja cruza
   o peito.
   + O tom mais sério. A diagonal laranja ainda se vê no tamanho do jogo, embora fina; o
     braço da lâmina fica livre e o segredo está guardado.
   - Riscos: é a ideia menos original, lembra andarilhos de faroeste e de ficção científica
     (alta; baixo a médio; os degraus de impressão e o visor de duas lentes diferenciam); o
     manto grudar no braço no modelo gerado ou atravessar o corpo na esquiva (média; médio;
     modelar o manto como peça separada, presa ao ombro); só pelo contorno, sem cor, parece um
     homem de casaco (média; baixo); de costas, que é metade do tempo de jogo, a diagonal pode
     não aparecer (média; médio; a folha de quatro vistas mostra isso antes do 3D, e a borda
     pode ser engrossada); as duas lentes saltadas ficarem cômicas de perto (baixa; baixo;
     achatar as lentes).
3) O braço cru — o braço esquerdo saiu da máquina sem acabamento, em camadas laranja.
   + A imagem mais marcante e a única que diz "impresso" sozinha. Nenhuma peça extra para
     animar.
   - Riscos: entregar cedo demais que ele foi fabricado (alta; alto; daria para tratar como
     prótese ou curativo, mudando o desenho ou o texto do começo); lembrar personagens de
     braço marcante, como Hellboy e Soldado Invernal (média; médio); só pelo contorno é um
     homem comum (alta; baixo, porque a cor resolve).
4) Pedir ajuste ou mistura (ex.: "2 com o visor da 1") antes de escolher.
   + Sai mais perto do que você imagina.
   - Riscos: a prova continua com o boneco de hoje por mais uma rodada (certa; baixo).

Custo: na 1, 2 ou 3, cerca de US$ 0,30 em imagens (quatro vistas e a troca da roupa nas duas
imagens antigas) e US$ 0,50 a 1 no modelo 3D. Na 4, cerca de US$ 0,10 por imagem refeita.
Dá para voltar atrás? Sim, fácil até o modelo 3D ficar pronto; depois, refaz-se o modelo e
parte das animações.

Recomendação: 2 — é a que mantém o tom e o segredo da história, com um sinal próprio que ainda
se vê no tamanho do jogo. Se de costas ela não funcionar, corrigimos na folha, antes do 3D. A 3 é a mais forte como imagem, mas conta o final no primeiro minuto.
Segunda opinião (fable): também escolhe a 2: "é a única que guarda o segredo sem virar piada, e o
braço do golpe fica livre. O preço é ser a menos original; quem decide se ela funciona é a
vista de costas, que ainda não existe." Na primeira passada pediu três correções (visor do
manto, braço grosso demais na 3, anel mole na sala), todas feitas e conferidas por ele.
Ponto tolerável que sobrou: na 3, a lente parece mudar de olho entre as duas vistas.
Se você não responder: a prova segue só com o Civil armado; o protagonista espera.

Responda: 1, 2 ou 3, ou número + ajuste (ex.: "2, com o manto menor"), ou "explica melhor".
```

## Aceite da prova de arte A1 (dono, 2026-12-21)

O dono jogou o pacote `LastResort-teste-arte-a1.zip` e respondeu às quatro perguntas:
1. Sombra e pessoa: "sombra excelente, é o tom do jogo".
2. Contorno laranja do aviso do golpe: "Sim, ficou ótimo".
3. Câmera: prefere a mais próxima (tamanho ortográfico 6,5 no lugar de 8), que passa a ser a do jogo.
4. Elenco: "sim, siga esse caminho".

A A1 está aceita. O visual do protagonista (D-ARTE-5) continua esperando a escolha dele.
Decisões do maestro para a A2 (técnicas): dividida em A2a (câmera, pico de quadro com muitas sombras,
inimigos do setor 1), A2b (inimigos dos setores 2 e 3) e A2c (chefões e jogador). Os modelos do elenco
aprovado na imagem 7A são gerados em paralelo, fora de `Assets/`. O jogo normal só troca os bonecos
antigos pelos novos quando todos estiverem prontos, para não misturar os dois estilos.

**Resposta do dono à D-ARTE-5 (2026-12-21): 2, o manto, sem o óculo** ("Escolho o manto, mas quero tirar esse óculo estranho do rosto dele, nao combina."). O rosto dele fica visível no jogo; a regra da bíblia de que o rosto dele nunca aparece vale para as 22 memórias e continua valendo. O filtro é da percepção dele e não depende de um aparelho no rosto. A versão corrigida volta ao dono antes de virar modelo 3D.

## Arte A2a, parte 1: câmera mais próxima no jogo todo (2026-12-21, decisões técnicas)

- **Tamanho 6,5 em todos os setores e chefões** (escolha do dono na A1; era 8). A câmera antiga era parada; com 6,5 os cantos da sala de 18 m saem do quadro.
- **A câmera desliza com o jogador só o que falta** para o canto onde ele está caber: em 16:9, até 2,2 m para os lados, 2,3 m para cima e 1,1 m para baixo. Em tela larga o bastante ela não se mexe para os lados. Contas em `Core/CameraFraming`, componente `Feedback/RoomCamera`; o tremor soma por cima. Descartado: centrar no jogador, que esconderia mais do lado oposto da sala.
- **Medido** (`ArteA2a.MedirQuadro`, uma partida do piloto pelos 3 setores, 31 salas, mesma partida nas três câmeras, 16:9): avisos de golpe, tiros do Atirador e inimigos nascendo fora do quadro: 0 com a câmera antiga, 1 (por 0,3 m) com 6,5 parada, 0 com 6,5 que desliza.
- Chefões: o piloto os vence rápido demais para medir; ver a parte 2.
- **Nenhum número de combate mudou.** A tecla F2 da prova de arte saiu: a câmera dela agora é a do jogo.

## Arte A2a, parte 2: chefões na câmera nova, pico de quadro e restos da prova (2026-12-21, decisões técnicas)

- **Chefões medidos nas três fases** (`ArteA2a.MedirChefoes`, 45 s de jogo por fase, jogador imortal andando pelos quatro cantos, 16:9; `-lr-chefao N` mede um só). Avisos de golpe fora do quadro: 0 nos três. Reforços nascendo fora: 0. Projéteis: 0 nos chefões 2 e 3; no chefão 1, 6 de cerca de 360 na fase 3 (e 1 de 159 na fase 2, numa das rodadas), até 2,1 m fora: são as pontas da cortina. Com a câmera antiga, 0.
- **Seta na borda da tela** (`Feedback/EdgeMarks`, contas em `Core/EdgeMarkModel`): laranja do aviso, para inimigo no aviso de um golpe fora do quadro e para projétil inimigo que entra no quadro em até 0,8 s, no ponto por onde ele entra. Fica acesa pelo menos 0,35 s e recua para não cobrir os painéis da HUD. Vale no jogo inteiro. Nenhum número de combate mudou e nenhum chefão precisou disso.
- **Pico de quadro: a fumaça não era a causa.** Em 7 medidas no `.exe`, com as situações intercaladas, a sombra com e sem a fumaça da A1 deu o mesmo (nas 2 primeiras, também com uma fumaça refeita), e os picos de cerca de 30 ms aparecem até com a sala vazia. Um build com os tempos separados mostrou o que são: o jogo trabalha 1 a 3 ms e a placa 1 ms; o resto é espera do Windows para mostrar a imagem, numa janela em segundo plano e sem limite de quadros. A A1 mediu uma rodada só e o acaso caiu na sombra.
- **Custo real de 8 Civis** (tempo do jogo no pior 1%, sem a espera da tela, duas rodadas): em sombra 1,86 e 2,84 ms; como pessoa 2,04 e 2,80 ms. A fumaça que o dono aprovou fica como estava; a refeita foi apagada. `ArtCostRun` agora mede 5 rodadas intercaladas; para separar a espera da tela, ligar "Frame Timing Stats" só no build de diagnóstico.
- **Restos da prova:** o rodapé foi para baixo do painel do setor; o pé do dublê descia rente ao chão ainda indo com o corpo, e agora volta antes de tocar (escorregava de 20% a 29% do caminho para a frente e os lados, agora de 3% a 7%; `volta` em `perna`, `arte/a1/scripts/lib.py`); o dublê ganhou um fio de luz azul (`_FioPessoa` no shader, preto para todos os outros).
- **Achado fora desta fatia, corrigido depois** (ver "Correção: jogador preso na parede", no fim deste arquivo): empurrado contra a parede, o jogador pode subir na base dela, sair da área andável e ficar preso; os inimigos param de atacar. Em 2 casos ele caiu para fora da sala: (8,32; -3,24; 9,26) no chefão 1 e (9,37; -3,09; 7,44) no chefão 3. Outros pontos: (-4,58; 0,34; 8,76), (5,27; 1,04; -9,05), (-8,60; 0,74; -1,07). Visto com o jogo a 4 vezes a velocidade e o jogador imortal; falta confirmar em velocidade normal.

## Arte A2a, parte 3 (item c): os quatro inimigos do setor 1 com modelo e movimento próprios (2026-12-21, decisões técnicas)

- **O que entrou, só no atalho `-lr-teste arte`:** Perseguidora, Atirador, Aríete e Soldadora com os modelos definitivos. Os quatro foram aceitos pela Unity como Humanoid. Cada um tem parado, andar, golpe, tomar golpe e cair; o combate dá o tempo e o clipe só acompanha (aviso até 0,5 do clipe, impacto até 0,6, recuperação até 1). Nenhum número, colisor, alcance ou tempo mudou; o protagonista segue sendo o manequim.
- **Golpes:** a Perseguidora abre os ganchos e salta baixa; o Atirador encara a mira e recua com o tiro; o Aríete se agacha e vai de ombro, com o braço da ombreira sempre baixo (levantado, a peça escorrega); a Soldadora ergue o maçarico e o desce sobre o chão.
- **Tiro pela boca do cano:** a pose foi ajustada até o cano encontrar o ponto onde o combate já criava o projétil. Diferença medida em luta: 0,001 m. O ponto do combate não mudou.
- **Queda:** o tanque da Soldadora termina a 0,31 m do chão, não entra. Parados no chão, todos ficam a no máximo 0,05 m para dentro, menos a ponta da trança da Perseguidora (0,10 m). Durante a queda, por instantes, até 0,14 m (Aríete).
- **Sombra igual à do Civil**, com o mesmo material e a mesma ponte. Duas correções: (1) o avental da Soldadora, liso e grande, acendia inteiro de raspão; nele o fio de luz fica só onde a superfície curva (`_SoCurva`, desligado em todos os outros); (2) quem nascia no meio de um quadro aparecia como pessoa por cerca de 1 s antes de escurecer (`PersonLook.BirthFilter`).
- **Avatar dos clipes:** o FBX só com esqueleto usa o avatar do próprio modelo. Com avatar próprio, a mão ficava 0,56 m fora e os pés entravam no chão.
- **Salas do atalho:** a cápsula mostra um de cada; em cada sala, onda 1 com Perseguidora, Atirador, Soldadora e Civil, onda 2 com os cinco. As fumaças da A1 pedem as salas antigas, só com Civis (`ArtProof.OnlyCivilians`).
- **Refazer a importação** (modelo novo, por exemplo os ganchos da Perseguidora): `bash C:/Projects/lastResort-builds/arte/a2a/scripts/leva.sh` e depois `val/a2a.sh MontarElenco quit`.
- **Falta para a próxima entrega:** corrigir o jogador preso na parede, depois pacote, `.exe` e vídeo. `ArtProofRun` e `ArtCostRun` (fotos e custo no `.exe`) foram feitos para salas só de Civis e não foram revistos.

## Protagonista de manto, sem o óculo: ficha para o dono (2026-12-21)

```text
DECISÃO D-ARTE-6 — O protagonista de manto, agora sem o óculo: rosto à mostra ou com capuz

O que você está aprovando: "O protagonista é a versão A: homem de cerca de 43 anos, rosto à
mostra e sem nenhum aparelho, cabelo curto escuro com grisalho nas têmporas, roupa clara, manto
rígido em degraus só no ombro esquerdo com borda laranja mais larga, lâmina curta. Ele já pode
virar personagem 3D." (na B muda só isto: usa o capuz do próprio manto, com os olhos na sombra)

Por que agora: é o que falta para fazer o modelo 3D dele. Até lá o jogo de prova usa um
boneco provisório no lugar do protagonista.

Onde ver: docs/arte/conceito/prancha-6-manto.jpg, feita para o celular: antes, A e B lado a
lado, rosto de perto, de cima, na sala, de costas e no tamanho real do jogo.

Contexto que você precisa saber:
- Você escolheu o manto e pediu para tirar o óculo. Saiu, e nada entrou no lugar. (decisão
  sua, 2026-12-21)
- Mudou também: borda laranja mais larga, para se ler no tamanho do jogo, e cabelo liso e
  curto, para não parecer o Civil, que tem cachos.
- As costas, que ninguém tinha visto, funcionam: na imagem, a faixa laranja cruza as costas
  e se lê no tamanho do jogo com a câmera mais próxima que você escolheu. Em movimento, não
  testamos.
- O jogador só descobre no setor 3 que ele é uma cópia fabricada. De perto, a única pista é a
  pele lisa demais. O rosto dele continua fora das 22 memórias. (regra da história)
- As quatro vistas para o 3D existem só da A. O modelo 3D perde parte do acabamento.

Opções:
A) Rosto à mostra — o seu pedido ao pé da letra.
   + Parece um soldado comum e guarda o segredo. De cima, o cabelo escuro mostra onde está a
     cabeça e para onde ele olha.
   - Riscos: rosto comum ou bonito demais para um homem exausto (média; baixo; ajusta-se no
     retrato); a gola rígida atravessar o queixo nas animações (média; médio; baixar a gola
     no modelo).
B) Capuz do próprio manto, olhos na sombra.
   + Mais misterioso, e o rosto quase não precisa de detalhe.
   - Riscos: parecer o assassino encapuzado de outros jogos (alta; alto; difícil de evitar);
     avisar cedo que ele esconde algo (média; alto); de cima virar um bloco claro, sem cabeça
     nem direção (alta; médio; escurecer o capuz); o capuz grudar no rosto no modelo 3D (alta;
     médio; modelar à parte).
C) Pedir ajuste (ex.: "A, mais velho" ou "A, com a gola mais baixa").
   + Sai mais perto do que você imagina.
   - Riscos: o protagonista espera mais uma rodada (certa; baixo).
Nas duas, o manto cobre o braço esquerdo e pode deformar nos golpes (média; médio; fazer o
manto como peça separada).

Custo: esta rodada, US$ 1,97 em 23 imagens. Depois do sim, US$ 0,50 a 1 no modelo 3D; na B,
mais cerca de US$ 0,10 para as quatro vistas; na C, cerca de US$ 0,10 por imagem refeita.
Dá para voltar atrás? Sim, fácil até o modelo 3D ficar pronto; depois, refaz-se o modelo e
parte das animações.

Recomendação: A — é o que você pediu, guarda o segredo da história e se lê melhor de cima.
Segunda opinião (fable, sem saber da nossa preferência): também A: "passa por soldado humano e
guarda a surpresa do setor 3; o capuz da B avisa que há um segredo". Achou o rosto de perto
com cara de 35 a 38 anos; se você também achar novo demais, responda "A, mais velho".
Se você não responder: o elenco inimigo segue sendo feito; o protagonista espera.

Responda: A, B, ou letra + ajuste, ou "explica melhor".
```

Notas técnicas: a folha da lâmina é desenho por script, porque o filtro de segurança da OpenAI recusou o pedido da lâmina isolada; medidas de cerca de 38 cm no total, a conferir com o modelo. Vistas separadas para o gerador de 3D em `C:\Projects\lastResort-builds\arte\conceito\pm-vistas`. O manto deve ser modelado como peça à parte, presa ao ombro. O revisor viu a prancha antes das últimas correções (olhos da B na sombra, mão de costas, colar da lâmina), que não voltaram a ele.

**Resposta do dono à D-ARTE-6 (2026-12-21): B, com capuz** ("Prefiro com capuz"). O protagonista usa o capuz do próprio manto, com os olhos na sombra e nenhum aparelho no rosto; já pode virar personagem 3D. Para reduzir os riscos da ficha sem mudar a escolha: abertura do capuz bem marcada (forro laranja e interior escuro) para mostrar de cima para onde ele olha, contorno próprio para não lembrar personagem conhecido, e capuz e manto como peças separadas do corpo.

**Resposta do dono ao modelo 3D do protagonista (2026-12-21):** "Pode fazer tudo que recomendou, porém no lugar de uma lâmina temos que pensar em outra coisa...". Aprovados: o ajuste do capuz (dobras e caimento de pano, sem mudar a abertura) e colocar o protagonista no atalho de teste depois dele. **A lâmina sai** (nem 38 cm nem 70 cm). O que entra no lugar está em estudo, com a ideia dele: a nave tem um escudo que só deixa passar matéria humana identificada, por isso copiaram um homem e ele chega sem arma impressa; ele usaria os punhos, ou armas tomadas de inimigos mortos, por pouco tempo, porque a arma recusa a leitura genética dele e se desgasta mais rápido.

## D-ARMA-1: o que substitui a lâmina do protagonista (DECIDIDA e prova ACEITA em 2026-12-21; ver "Respostas do dono ao pacote de arte A2a", no fim)

**Texto a aprovar (opção A, recomendada pelo maestro):** "O protagonista luta com os punhos. Ele pode tomar a arma de um inimigo morto, que dura poucos golpes e quebra. Primeiro isso vira uma prova no atalho de teste, com os punhos e uma arma só, o cano do Civil. O resto só é feito se eu gostar jogando."
- **História:** o escudo da arca barra máquinas, armas e tudo que não seja corpo humano; por isso os criadores copiaram um homem. A cápsula, presa ao casco, imprime só o que copiou: ele e a roupa que vestia. O escudo faz uma leitura rasa (tecido humano vivo); as portas e o núcleo leem a mente, que é cópia fiel; as armas da tripulação leem o corpo a fundo e o recusam. Na mentira, a arma alienígena recusa um humano; na verdade, a arma humana recusa a cópia. Cano, gancho e clava não têm leitor: quebram porque o corpo impresso bate mais forte do que eles aguentam.
- **Prova:** (1) o golpe atual com punhos e os mesmos números, com avanço do corpo, manto e rastro cobrindo o alcance de cerca de 2 m; (2) o cano do Civil morto, pego ao passar por cima, 4 golpes mais fortes e mais lentos, contador na HUD, quebra.
- **Opções:** A) punhos e arma tomada, com prova antes; B) só punhos; C) manter uma arma própria com outra explicação.
- **Riscos da A:** soco a 2 m parecer falso (média, alto); a arma parar a luta (média, médio) ou ser forte demais, sobretudo o rifle (média, alto); oito armas custarem demais (alta, médio; começar com 2 ou 3).
- **Se aprovada:** substitui a 4.3b (4 armas escolhidas na cápsula), muda a bíblia e os três nomes com "Lâmina". O revisor (fable) sugeriu punhos agora e arma tomada só depois da demo, com uma prova pequena das duas; preferia arma pareada ao dono a trava genética, porque o núcleo aceita o protagonista. O maestro manteve a trava: o núcleo lê a mente, a arma lê o corpo.

**Resposta do dono à D-ARMA-1 (2026-12-21): A, com ajuste.** Palavras dele: "Ok fazemos assim, as armas recusam totalmente o protagonista, ele passa perto tenta pegar, mas diz que o material genético é desconhecido. então é soco ou coisas simples como pedaço de cano. Os ataques precisam ter sequencia e podemos tornar eles mais próximos quando estamos só com o punho, quando pega uma arma branca cada uma pode ter seu tamanho".
- **Armas com trava** (rifle do Atirador, cano curto da Escudeira, maçarico da Soldadora): nunca funcionam com ele. Ao passar perto, ele tenta pegar e aparece "material genético desconhecido".
- **Armas simples** (cano do Civil; depois ganchos, alicate e clava): ele pega, e cada uma tem alcance próprio.
- **Punhos:** ataque de base, em sequência e com alcance MENOR que o de hoje. É a primeira mudança de número de combate autorizada na parte de arte.
- **Interpretação do maestro, a confirmar jogando:** a arma simples dura poucos golpes e quebra, como na ideia original dele; a sequência tem três socos, o terceiro mais forte; a recusa não para a luta e não se repete a cada arma no chão.
- Continua valendo a prova pequena antes: punhos, cano do Civil e um rifle que recusa, só no atalho de teste. Substitui a 4.3b antiga. A bíblia e o plano são atualizados pela sessão que fizer a prova.

## Arte: protagonista com punhos e cano (2026-12-21, técnicas)

Só Blender e imagens; nada em `Assets/`. Modelo, `Cano.fbx`, texturas e LEIA-ME em `C:\Projects\lastResort-builds\arte\protagonista`; prancha e GIF em `docs/arte/modelos/protagonista-punhos.*`; conceitos novos `02-tela-de-jogo-punhos.jpg` e `04-sombra-com-sangue-soco.jpg` (os antigos ficam).
- **Alcance visível** (centro do corpo à ponta): socos 0,92, 0,85 e 1,08 m; cano 1,43 e 1,41 m. Com o avanço desenhado (0,30/0,30/0,50 e 0,40/0,55 m, feito pelo jogo), chega a 1,22, 1,15, 1,58, 1,83 e 1,96 m, contra cerca de 2 m do golpe atual. São medidas para a prova no jogo, não números de combate decididos.
- **Sequência:** em 0,70 do clipe a pose e o manto são iguais ao começo do golpe seguinte; dali se encadeia sem mistura. Convenção de tempo mantida (aviso até 0,5, impacto até 0,6).
- **Cano** é malha separada, ligada ou não pelo jogo, no mesmo osso `Cano`. **Recusa** mexe só no braço direito, para tocar por cima da corrida.
- **Manto** com 18 ossos (eram 12). O pano é calculado quadro a quadro e não é suavizado nos quadros rápidos, senão o braço sai por fora dele.
- **Retoque (2026-12-21, pedido do dono):** capuz com a abertura em ponta do conceito, sem anel sob o queixo; punho cerrado com o polegar por cima e pulso reto; base plantada nos três socos e nos dois golpes com o cano; perna de trás mais baixa ao pegar o cano. Os alcances acima mudaram: socos 0,86, 0,84 e 0,97 m; cano 1,42 e 1,41 m (com o avanço, 1,16, 1,14, 1,47, 1,82 e 1,96 m). Tempos, clipes e ossos iguais; versão anterior em `arte/protagonista-v2`.

## Correção: jogador preso na parede, marca que ofuscava e modelos novos (2026-12-21, decisões técnicas)

- **Reproduzido em velocidade normal, 60 quadros por segundo:** nas 3 arenas, 72 saídas do chão ou da sala em cerca de 7 minutos de jogo, com o jogador imortal e também levando golpes, nos mesmos lugares anotados na A2a (até 2,03 m de altura e para fora da sala). Só com empurrão 20, esquiva e avanço do golpe contra a parede, sem corpo de inimigo por cima, não aconteceu nenhuma vez.
- **Causa principal:** os inimigos andam pela malha e não param no corpo do jogador. Quando um deles terminava por dentro do jogador (investida, salto, fim de esquiva), o `CharacterController` o tirava dali de uma vez pelo caminho mais curto, sem respeitar a parede: através dela ou para cima. Agora o jogador sai de lado, no plano do chão, varrendo o caminho (`PlayerController.MoveBody`, conta em `Core/BodySeparation`).
- **Causa secundária:** o degrau de 0,3 m do jogador somado à base redonda do corpo o fazia subir em blocos de até 0,7 m. O chão é plano, então o degrau foi a zero. A base da cápsula de impressão tinha um colisor deformado (uma cúpula invisível de 1,45 m); virou uma coluna do mesmo diâmetro.
- **Inimigos tinham defeito parecido:** o degrau da malha (0,75 m) os deixava subir em blocos baixos. Passou a 0,2 m, e as 36 malhas foram refeitas só no chão (`Etapa3.BuildFloorMesh`). Efeito no jogo: eles agora dão a volta em mesas e bancos em vez de passar por cima.
- **Esconderijo achado no caminho:** nas "Cabines de tripulação" (setor 2) havia um vão entre a cama e a parede onde o jogador cabia e nenhum inimigo chegava. As duas camas foram encostadas na parede.
- **Rede de segurança** (`Core/FloorGuard`): fora do chão por 0,25 s, ou caindo, o jogador volta ao último ponto válido, com um aviso no registro. Nas medidas finais ela não agiu nenhuma vez.
- **Como conferir:** `CorrecaoParede.SmokeTest` (sem `-quit`; `-lr-sala "S,I"`, `-lr-fps N`, `-lr-segundos N`) força tudo isso nas 36 salas, com jogador e inimigos, e exige que ele saia de cada canto cercado em até 3 s. A 60 e a 30 quadros: 0 saídas do chão, 0 inimigos fora. Testes `PlayerFloorTests` (inclui, por sala, que não há canto fora do alcance dos inimigos). Mudou bloco ou sala: `CorrecaoParede.RefazerMalhas` (com `-quit`).
- **Nenhum número de combate mudou** (dano, velocidade, empurrão, alcance).
- **Marca no chão que ofuscava:** não era a mancha de fogo, era o aviso do golpe. O material `AvisoEstilo` tinha brilho 4 e o bloom o levava ao branco; vale para Perseguidor, Aríete, Civil, mira do Atirador, golpe do Guarda e chefões 1 e 2. Agora o brilho é 1,2: vermelho chapado, com pés e silhuetas inteiros. Tamanho e tempo iguais. Fogo, barreiras, salto do Guarda e chefão 3 já estavam abaixo do estouro. Antes e depois em `docs/arte/marca-antes-depois.jpg`; teste `FloorMarkTests`.
- **Modelos:** Aríete e Perseguidora do atalho de arte eram mais antigos que os do Blender; foram trazidos e remontados.

## Prova da arma, parte 1: protagonista novo e três socos (2026-12-21, técnicas)

Só no atalho `-lr-teste arte`. No jogo normal, nenhum número de combate, tempo ou alcance mudou; a única diferença é visual (última linha).
- **Arma por dados:** `WeaponData` (nome, ícone da HUD e golpes em sequência, cada um com seu `MeleeAttackData`, clipe e ponto de emenda) e `WeaponLoadout` (o golpe da vez, com melhorias, corpo e fusões por cima). A lâmina passa pela mesma porta, como arma de um golpe feita do `AjustesJogador`, que não mudou. Prova de igualdade: `ProvaArma.Rastro` refaz 38 cenários e compara com `Editor/Rastro/lamina.txt`, gravado com o código **antigo** (não regravar para fazer passar).
- **Punhos** (`Dados/Armas/Punhos.asset`; aviso/impacto/recuperação em segundos):

| Golpe | Tempos | Dano | Empurrão | Avanço | Acerta até |
|---|---|---|---|---|---|
| Soco 1 | 0,11 / 0,08 / 0,24 | 16 | 3 | 0,30 m | 1,4 m |
| Soco 2 | 0,11 / 0,08 / 0,24 | 16 | 3 | 0,30 m | 1,4 m |
| Soco 3 | 0,16 / 0,10 / 0,36 | 28 | 10 | 0,50 m | 1,7 m |
| Lâmina (hoje) | sem mudança | sem mudança | sem mudança | sem mudança | 3,0 m |

  "Acerta até" é medido no jogo, de centro a centro com um inimigo real, já com avanço e raio dos corpos. O punho fica com cerca de metade do alcance da lâmina.
- **Dano por segundo:** (16 + 16 + 28) ÷ 1,15 s = 52,2 com a sequência inteira, medido; a lâmina faz 53,2.
- **Sequência:** o soco seguinte emenda em 0,70 do clipe (0,25 s entre o começo de um e do outro); o clique é guardado por 0,3 s; 0,2 s de tolerância depois do fim; passado isso, volta ao soco 1.
- **Melhorias, corpo e fusões** valem sobre o golpe da vez, conferidas uma a uma. Efeitos a lembrar na hora de ajustar: melhoria que **soma** alcance pesa proporcionalmente mais no punho; Combo rende cerca de ×1,3 no punho (×1,53 na lâmina); Golpe rápido, cerca de 12% (15% na lâmina); Corrida vale só para o soco que gastou o bônus; o texto antes → depois mostra o primeiro soco; inimigo de 20 de vida (Corredor) pede 2 socos.
- **Arco do golpe:** com arma de números próprios, um arco fino no chão na beira exata do que acerta (`Feedback/SwingArc`), no lugar do disco da lâmina; o arco das melhorias segue a mesma beira.
- **Manto manchado no jogo:** o pano tem avesso nas mesmas posições e o shader desenhava os dois lados. `LastResort/Pessoa` ganhou `_Faces`; o protagonista usa só a frente, o elenco segue como estava. O tom do pano desceu um pouco para não estourar em branco.
- **Conferido na câmera do jogo:** o manto não estoura nas transições (parado, corrida, esquiva, dano, socos cortados no meio), o corpo cai inteiro antes do recomeço, o rosto aparece no soco 3 de perto. **Fica como limite:** na distância do jogo o rosto quase não se lê; pequeno amassado do pano no peito parado; o manto encosta no chão no fim da queda.
- **O dublê saiu** de `Arte/Duble` (fonte em `C:\Projects\lastResort-builds\arte\a1\saida` e no histórico do git).
- **Marca de golpe cortada na beira do piso (vale também no jogo normal, só visual):** o aviso vermelho perto da parede baixa aparecia solto fora da sala; agora acaba na beira (`Shaders/MarcaChao.shader`, material `AvisoEstilo`). Cor, tamanho e tempo iguais.

**O que a parte 2 (cano, recusa, textos, pacote) precisa saber:**
- `PlayerController.SetWeapon` é pública e troca a arma no meio da sala. O cano é um `WeaponData` novo com dois golpes (`cano1`, `cano2`); os estados e os parâmetros `Tempo_cano1/2` já existem no controller. Falta o ícone dele em `WeaponIcon` e na HUD, e a contagem de golpes.
- A malha `Cano` existe no prefab, desligada; ligar ao pegar.
- Falta no `CharacterAnimator` usar os clipes `_cano` de parado, correr e dano.
- `pegar_cano` dura 0,6 s e a mão fecha em 0,5 do clipe; `recusa` dura 0,7 s e precisa de máscara do ombro direito para baixo, para tocar por cima da corrida.
- Alcance visível do cano com o avanço: 1,82 e 1,96 m.
- Montagem: `ArteA1.Montar` (com `-quit`) chama `ProvaArma.BuildHero`. Ela também reescreve os arquivos do Civil sem mudança real: devolva-os com `git checkout` antes do commit.

## Prova da arma, parte 2: cano, rifle que recusa e aparência (2026-12-21, técnicas)

Só no atalho `-lr-teste arte`. No jogo normal nada mudou: `ProvaArma.Rastro` dá os 38 cenários da lâmina iguais aos de antes.

**Cano** (`Dados/Armas/Cano.asset`; aviso/impacto/recuperação em segundos):

| Golpe | Tempos | Dano | Empurrão | Avanço | Acerta até |
|---|---|---|---|---|---|
| Cano 1 | 0,18 / 0,10 / 0,34 | 34 | 8 | 0,40 m | 2,0 m |
| Cano 2 | 0,22 / 0,10 / 0,42 | 46 | 14 | 0,55 m | 2,1 m |

- **Dano por segundo:** 71 medido, contra 52 dos punhos. "Acerta até" é de centro a centro com um inimigo real, como na parte 1.
- **Pegar:** o Civil morto deixa o cano no chão, com um anel fino. Passar a menos de 0,95 m pega. A troca vale no toque; o gesto é só desenho, e ele não perde velocidade nem controle.
- **Quebra:** 4 golpes que acertam (`WeaponData`, em dados). Golpe no vazio não gasta; um golpe em vários inimigos gasta 1; golpe barrado por escudo gasta; o eco da fusão não gasta. No quarto, o cano quebra no impacto, com cacos e som, e ele volta aos punhos no ponto de emenda.
- **Regras:** com cano na mão, os outros ficam no chão. O cano vai para a sala seguinte com os golpes que restam e se perde na morte. O que está no chão some com a sala.
- **HUD:** nome, ícone e quatro marcas; a última fica laranja.

**Rifle que recusa:**
- O Atirador morto deixa o rifle. A menos de 1,35 m, ele estende a mão (só o braço direito, por cima da corrida), a arma e o anel ficam vermelhos e aparece "MATERIAL GENÉTICO DESCONHECIDO" abaixo da arma, do lado oposto ao jogador.
- Cada arma recusa uma vez, com pelo menos 8 s entre recusas. Não acontece durante golpe ou esquiva, nem com o cano na mão. Um golpe ou esquiva corta o gesto; se cortado antes do toque, não conta.
- **Outra arma com trava** (Escudeira, Soldadora): mais uma linha em `ProvaArma.BuildDrops`, sem `weapon`. Não montada.

**Aparência:** pano cor de areia com variação, botas marrons, borda do capuz irregular e luz mais fria no contorno. Continua a figura mais clara da tela. Esqueleto, clipes e alcances iguais. **Limites:** o rosto quase não se lê na distância do jogo; pano amassado no peito quando parado; manto rasgado no antebraço esquerdo nos golpes de cano, visto de perto.

### Contradições com textos já aprovados (FECHADA em 2026-12-23 pela D-TEXTO-1, no fim deste arquivo)

| Onde está hoje | Problema | Proposta |
|---|---|---|
| Segundo ciclo: ele "usa equipamento humano" | As armas humanas o recusam | "Opera painéis e máquinas da nave, que leem a mente" |
| Cápsula "cravada" ou "fundida ao casco" | O escudo barra máquina | "Presa por fora"; ele cruza o escudo pela porta da sala inicial |
| O filtro troca o que ele lê, mas o aviso da arma aparece legível | Quem traduz? | No primeiro ciclo, a HUD/Voz traduz; no segundo, a própria arma fala |
| Memória 2: "a mesma que abre as portas da nave" | Sugere que a leitura das portas e a das armas são iguais | "A mesma da tripulação: o código identifica, a mente abre" |
| Ilustrações 16 e 19: roupa impressa | O protagonista agora usa manto com capuz | Manto com capuz nas duas |
| Por que o último soldado chega desarmado | Ninguém explica no jogo | Uma fala curta da Voz, a escrever e aprovar |

### Nomes com "Lâmina" no jogo normal (FECHADA em 2026-12-23 pela D-TEXTO-1, no fim deste arquivo)

| Hoje | Sugestão | Onde |
|---|---|---|
| Lâmina afiada (melhoria) | Pulso firme | `Melhorias/LaminaAfiada.asset`, `UpgradeCatalogDefaults.cs` |
| Lâmina calibrada (corpo) | Força calibrada | `Corpo/LaminaCalibrada.asset`, `BodyUpgradeDefaults.cs` |
| Lâmina fantasma (fusão) | Rastro fantasma | `Fusoes/FusaoLaminaFantasma.asset`, `FusionDefaults.cs` |
| "A esquiva corta quem ela atravessa" | "A esquiva fere quem ela atravessa" | `FusionInfo.cs` |
| Eco: "O golpe corta de novo ao fim" | "O golpe se repete ao fim" | `FusionInfo.cs` |
| Ceifa (fusão) | Varredura | `FusionDefaults.cs` |
| Arma "Lâmina" na HUD | Punhos | `PlayerTuning.cs` |

- Trocar só o texto visível e manter ids e nomes de arquivo. Acompanham `ChoiceScreenTests`, `HudTests` e a fumaça `Etapa4_3a`.
- Também esbarram na regra do escudo: "Sensor de esquiva" (sugestão: Instinto de esquiva) e "Armadura de chumbo" (Corpo de chumbo). Mais leves: "Casco de série" e "Casco reforçado".

## Pacote de arte A2a: conferência no .exe (2026-12-21, decisões técnicas)

- **Pacote** `C:/Projects/lastResort-builds/LastResort-teste-arte-a2a.zip` (64 MB; montagem em `val/pacote-a2a.py`): `Teste - arte.bat`, os atalhos de sempre e um `LEIA-ME.txt` com o que é novo, as teclas, seis perguntas ao dono e o que é provisório. Aberto de uma pasta nova pelo `.bat`, mudo, rodou a conferência inteira sem erro.
- **Conferência automática** (`Scripts/Debug/ArtProofScenario`, só com `-lr-teste arte -lr-arte-fotos PASTA -lr-arte-conferir`): joga com a entrada de piloto e confere por log (`[Conferir] ok/FALHOU`, saída 1 se algo falha): arma inicial Punhos, os três socos vistos (0, 1, 2), F1 tirando e devolvendo o filtro, troca de sala, o cano pego com 4 golpes, o cano quebrando, o rifle recusando com o texto, a morte e o recomeço de punhos. Tira 8 fotos em tamanho cheio (`c01` a `c08`). Passou no `.exe` quatro vezes seguidas e a partir do zip.
- **Vídeo** (`-lr-arte-video` junto): grava só os trechos que o roteiro marca (socos, F1, do cano no chão até 5 s depois da recusa), a 25 quadros, e o ffmpeg monta `docs/arte/prova-a2a/prova-a2a.mp4` (20,5 s, 0,9 MB; os últimos 1,5 s são o quadro final parado).
- **Custo de quadro** (`ArtCostRun` agora usa 8 personagens mistos: Civil e os quatro do elenco; 1080p, RX 7900 XTX, mediana de 5 rodadas do pior 1%): sem ninguém 1,72 ms, sombra 2,31, sombra sem fumaça 2,25, pessoa 2,31. A A2a registrou 1,86 a 2,84 (sombra) e 2,04 a 2,80 (pessoa) com 8 Civis: não piorou. Picos de ~27 ms continuam sendo a espera do Windows (também aparecem com a sala vazia).
- **Jogo normal no mesmo .exe** (`-lr-autoplay -lr-lutar` pelo menu, 8 salas): arma "Lâmina", bonecos cinza, aviso e HUD de sempre; foto em `-lr-auto-foto ARQUIVO.ppm` (novo, só no piloto).
- **Visto nas fotos, para o dono julgar:** o texto vermelho da recusa cruza a linha de luz da parede quando o rifle cai perto da borda; a leitura fica boa mas não é limpa.
- Gasto de API: US$ 0. Nenhum número de combate, arte ou texto aprovado mudou.

## Respostas do dono ao pacote de arte A2a (DECIDIDO, 2026-12-21)

- **Protagonista: roupa branca simples, sem manto, sem capuz e sem nada no rosto.** Palavras dele: "muito estranho o manto e capuz, vamos deixar ele só com a roupa branca sem nenhum adereço no rosto, pra ele parecer o mais humano e limpo possível (ele acabou de ser impresso)". Substitui a D-ARTE-5 (manto) e a D-ARTE-6 (capuz). O dono aprova a imagem antes de virar modelo.
- **A roupa branca existe para sujar com o que sai dos inimigos.** Com o filtro, é uma névoa negra que parece consumi-lo aos poucos; sem o filtro, ele percebe que é só o sangue dos humanos que é obrigado a matar. É a mesma mancha nos dois casos, só a cor e o movimento mudam. Entra na fatia de sombras e sangue (A3), e o modelo novo já nasce preparado para isso.
- **Punhos e cano ficam** (D-ARMA-1 aceita jogando). **Quebrar em 4 golpes que acertam: mantido.**
- **Pegar o cano está lento e precisa mudar:** ele passa por cima, o gesto só começa uns 10 quadros depois, quando já está longe, e o cano aparece na mão. O cano tem de sair do chão para a mão na hora em que ele passa.
- **A recusa do rifle se entende só "um pouco"** ("talvez porque eu saiba o porquê"): precisa ficar clara para quem não conhece a história.
- **Cinco inimigos do setor 1: aprovados** ("ficaram ótimos"). **Leitura da luta: aprovada** ("ficou mais claro"). Não ficou preso em parede, mas jogou pouco.
- Efeito nas contradições listadas acima: as ilustrações 16 e 19 voltam à roupa impressa, agora esta roupa branca. As outras cinco e os nomes com "Lâmina" seguem esperando o dono.

## Protagonista de roupa branca (ficha, 2026-12-21, RESPONDIDA pelo dono em 2026-12-21)

**Resposta do dono (2026-12-21): "Pode fazer"**, à pergunta "Posso fazer o modelo 3D com a roupa A e a mancha cobrindo no máximo metade da roupa, e montar o pacote para você jogar?". Vale: roupa **A** (camisa branca lisa de manga comprida por dentro da calça branca reta, sapatos brancos, rosto e mãos à mostra, nada na cabeça) e mancha **S** (como na prancha, com teto de cerca de metade da roupa). Quando a mancha cresce e se sai entre salas continua em aberto (fatia A3).

```text
DECISÃO D-ARTE-7 — A roupa branca do protagonista e a mancha que a suja

O que você está aprovando: "O protagonista usa a roupa A: camisa branca lisa de manga
comprida, por dentro de uma calça branca reta, sapatos brancos, rosto e mãos à mostra, nada
na cabeça. Ela suja com o que sai dos inimigos: névoa negra enquanto o
filtro o engana, sangue vermelho quando o filtro cai, a mesma mancha nos mesmos lugares.
Ele já pode virar personagem 3D."

Por que agora: você rejeitou o manto e pediu para aprovar a imagem antes do modelo. Sem a
escolha, o modelo novo dele não começa.

Onde ver (as duas foram feitas para o celular):
- docs/arte/conceito/11-heroi-branco-prancha-roupas.jpg: A, B e C de frente, de costas,
  correndo, socando e no tamanho real da tela.
- docs/arte/conceito/11-heroi-branco-prancha-mancha.jpg: limpo, pouco e muito, com e sem o
  filtro.
- docs/arte/conceito/11-heroi-branco-cena.jpg: a A um pouco manchada contra dois inimigos.

Contexto que você precisa saber:
- Você pediu só a roupa branca, sem nada no rosto, "o mais humano e limpo possível", e feita
  para sujar com o que sai dos inimigos. (suas palavras, 2026-12-21)
- É o mesmo homem de cerca de 43 anos nas três; só muda o corte. O branco é levemente
  quebrado, para não estourar na luz da sala.
- No tamanho do jogo as três se leem bem contra o chão escuro e as sombras pretas, e quase não
  se distinguem entre si. A escolha é pela cara de perto e por onde a mancha aparece melhor.
- Pela história, a cápsula imprime o homem "e a roupa que vestia". Logo, a roupa escolhida é
  também a que o soldado original usava ao ser copiado, e as memórias devem mostrá-lo assim.
- São imagens de IA: as do jogo foram pintadas sobre capturas reais, não são o jogo rodando.
  Em movimento, ainda não testamos.
- No "muito" da prancha, a névoa cobre cerca de 60% da roupa. Ele ainda se distingue das
  sombras pelo rosto, pelo cabelo e pelo que sobrou de branco, mas é o limite.
- Defeitos das imagens, a acertar no modelo: nas imagens manchadas a barra da camisa parece de
  moletom (vale a da roupa limpa), as mãos muito sujas parecem luvas e o sangue cobre um
  pouco mais que a névoa. No jogo será uma mancha só, que muda de cor.

Nos riscos, a ordem é: chance; tamanho do problema; o que fazer.

Pergunta 1, a roupa:
A) Camisa por dentro da calça (recomendada).
   + A mais humana e a mais lisa: sem gola nem costura no peito, a mancha aparece inteira.
   - Riscos: parecer simples demais ou roupa de dormir (média; baixo; tecido firme e calça
     reta, como na imagem).
B) Macacão inteiriço, com gola e fecho.
   + Uma peça só; parece roupa que já saiu pronta com ele.
   - Riscos: lembrar mecânico ou técnico (alta; médio; difícil de evitar); a costura do meio
     corta a mancha (certa; baixo).
C) Casaco curto reto, de gola alta.
   + A silhueta mais marcada de longe.
   - Riscos: lembrar farda, dentista ou cozinheiro (alta; médio; difícil de evitar); a barra
     do casaco atravessar a perna ao correr (média; médio; ajustar no modelo).

Pergunta 2, a mancha está certa?
S) Sim, com o desenho da prancha e um teto: cobre no máximo cerca de metade da roupa, um pouco
   menos que o "muito", e sempre sobram partes claras nos ombros, braços e lados. (recomendada)
   - Riscos: na luta escura, a névoa no máximo ainda confundir (média; alto; baixar o teto no
     jogo); o jogador achar que a mancha é a vida dele (média; médio; não ligar as duas
     coisas); sangue forte subir a classificação de idade na loja (média; médio; reduzir).
M) Menos: o máximo passa a ser perto do "pouco" da prancha.
   + Ele se lê sempre. - Risco: perde a sensação de ser consumido (alta; médio).
O sangue da prancha é forte de propósito. Se achar demais, responda "S, com menos sangue".

O que esta ficha não decide: quando a mancha aumenta, se ela sai entre as salas e a que ritmo.
Isso fica para a etapa de arte que faz as sombras e o sangue.

Custo: esta rodada, US$ 1,88 em 20 imagens. Depois do sim, de US$ 0,50 a 1 no modelo 3D
(estimativa pela rodada do modelo anterior).
Dá para voltar atrás? Sim, fácil até o modelo ficar pronto. Depois, refaz-se o corpo; os
movimentos se aproveitam.

Recomendação: A e S. É o que você pediu ao pé da letra e a roupa em que a mancha mais aparece.
Segunda opinião (fable, viu as imagens antes de ler esta ficha): também A, "a mais humana e a
única sem gola nem costura cortando a mancha", embora a ache perto de pijama. Aprovou a mancha,
mas pediu teto menor para a névoa, de 40 a 50%; por isso baixamos de 60% para metade.
Se você não responder: o modelo novo espera; o jogo de prova segue com o protagonista de
manto, e o resto da arte continua.

Responda: por exemplo "A e S", outra letra, letra + ajuste, ou "explica melhor".
```

Nota para o modelo 3D (técnica, não é pergunta):
- **Mancha:** uma máscara única em tons de cinza no mapa do corpo, em que cada ponto diz em que momento suja (peito e mão direita primeiro, sapatos por último), e um número de 0 a 1 por personagem que o shader `LastResort/Pessoa` compara com ela. Preto ou vermelho sai do número do filtro que já existe, sem segunda textura de mancha. Com o filtro, a borda se move devagar e solta fiapos de névoa; sem ele, fica parada, com brilho de molhado. O teto fica na própria máscara: o que nunca suja (ombros, faixas dos braços, lados, rosto e cabelo) não recebe valor.
- **Mapa do corpo:** a máscara exige que frente, costas, braços e pernas não dividam o mesmo pedaço da textura (sem espelhar), senão a mancha se repete nos dois lados.
- **Reaproveita do modelo atual:** os 52 ossos do esqueleto e o osso do cano, os 22 movimentos (sem as curvas do manto), os alcances medidos dos golpes, o `Cano.fbx`, os scripts e o processo. Cabeça e mãos são candidatas; o rosto sem capuz já existe em `Protagonista_Cor_SemCapuz.jpg`.
- **Sai:** capuz, manto e os 18 ossos do manto. **Não basta esconder o manto:** a camisa embaixo dele está afundada; o corpo vestido é refeito, com pesos novos.
- **Referência da camisa:** `11-heroi-branco-a-camisa.jpg` (por dentro da calça, sem punho nem barra canelada), não as imagens manchadas.
- **A conferir no jogo:** o branco do herói contra o arco claro do golpe e os números de dano; os fiapos de névoa, mais fracos que os dos inimigos para não parecer um deles; o branco sob a luz da sala (nas imagens nada estourou), a névoa no máximo nos cantos escuros e o rosto, que agora fica à mostra em todas as cenas.

## Cano na hora e recusa clara (2026-12-21, decisões técnicas)

Só no atalho `-lr-teste arte`; responde aos dois pontos do dono sobre o pacote A2a (pegar lento, recusa entendida "um pouco"). No jogo normal nada mudou: `ProvaArma.Rastro` dá os 38 cenários da lâmina iguais aos de antes.

**Pegar o cano, correndo a 6 m/s** (`ProvaArma.MedirPegar`, 60 quadros por segundo, contados a partir de entrar no alcance):

| | Antes | Agora |
|---|---|---|
| Gesto começa | 1 quadro (0,10 m), mas a mão subia primeiro | 1 quadro (0,10 m) |
| Mão no ponto mais baixo | 23 quadros (2,30 m) | 6 quadros (0,60 m) |
| Cano na mão | sumia do chão e aparecia nela no quadro seguinte | 8 quadros (0,80 m), em voo visível de 0,12 s |
| Maior salto do cano num quadro | 0,88 m | 0,34 m reto, 0,24 m na diagonal |

- **Causa:** o clipe `pegar_cano` era de corpo inteiro, com preparação e agachamento, e o cano do chão era apagado no toque.
- **Como ficou:** o cano voa do chão até o osso que o segura (`Core/WeaponFlight`); tronco e braço descem por cálculo, por cima da corrida, sem clipe (`Style/HandReach`). Só usa os ossos humanoides, então vale para o protagonista de roupa branca com o mesmo esqueleto.
- **A arma vale no toque**, como antes. Golpe ou esquiva cortam o gesto, e o cano continua até a mão. Trocar de sala no meio do voo não perde nem duplica.

**Recusa do rifle:** a mão chega (0,08 s), um anel e um fio ciano leem a mão, tudo fica vermelho e a arma a repele (0,30 s); fim em 0,70 s, sem perder velocidade (`Core/RefusalBeat`, `Room/HandScan`). Depois a arma fica apagada no chão. As regras de não repetir são as mesmas.

**Aviso:** fundo escuro, perto da arma, em 8 posições possíveis (`Hud/RefusalSpot`, `Room/RefusalPanel`): nunca fora da tela, em cima da arma ou do jogador, e de preferência sobre o chão. Conferido com o rifle nas quatro paredes e nos quatro cantos.

**APROVADA pelo dono em 2026-12-22 ("pode sim"):** segunda linha do aviso, "ARMA TRAVADA", embaixo de "MATERIAL GENÉTICO DESCONHECIDO" (que não mudou). Diz o efeito a quem não conhece a história. Fica em `WeaponDropData.lockedText`; vazio tira a linha.

Nenhum número de combate, alcance, texto aprovado ou os 4 golpes do cano mudou. Gasto: US$ 0. Sem pacote: sai junto com o protagonista novo.

## Modelo 3D do protagonista de roupa branca (2026-12-22, decisões técnicas)

Resposta à D-ARTE-7 (roupa A, mancha com teto de cerca de metade da roupa). Prancha e GIF em `docs/arte/modelos/protagonista-branco.jpg` e `.gif`; arquivos e modo de importar no `LEIA-ME.txt` de `C:\Projects\lastResort-builds\arte\protagonista` (a versão de manto está inteira em `protagonista-v4`). Nada no jogo mudou.

- **Corpo novo:** 24.904 triângulos com o cano (a de manto tinha 42.382), 1,80 m, sem capuz, manto nem os 18 ossos do manto.
- **Movimentos:** os mesmos 52 ossos, osso do cano e 22 clipes, com os mesmos nomes, durações e alcances. As juntas mudaram até 1,2 cm, então o avatar da Unity precisa ser refeito.
- **Mancha:** uma textura cinza diz quando cada ponto suja, e um número de 0 a 1 por personagem a revela. Preto ou vermelho sai do número do filtro que já existe. A conta exata está no LEIA-ME.
- **Área suja medida** (número em 0, 33, 66 e 100%): roupa 0, 3,0, 9,6 e 20,5%; camisa até 28,5%; calça até 16,6%; mão direita até 35%; rosto sempre limpo. Fica bem abaixo do teto de metade.
- **O que falta para igualar o conceito:** o rosto é um pouco mais anguloso, a borda da mancha é mais dura que a fumaça desenhada e a mancha máxima cobre menos que o "muito" do desenho. Cobrir mais é só refazer a textura, sem mexer no modelo.
- **Pequenos encostos de braço e corpo** (até 5 cm, por poucos quadros, em golpes de cano, soco 3 e corrida de lado), parecidos com os da versão anterior.
- **Não feito aqui:** movimento da borda e fiapos da névoa, brilho molhado do sangue (são do shader), teste na Unity e a regra de quando a mancha cresce ou sai (A3).

Gasto: cerca de US$ 1,46 (imagens, malhas e pinturas).

## Protagonista de roupa branca no jogo, com a mancha (2026-12-22, decisões técnicas)

Só no atalho `-lr-teste arte`. O jogo normal não mudou (`ProvaArma.Rastro`: 38 cenários da lâmina iguais). Nenhum número de combate, alcance, texto aprovado ou os 4 golpes do cano mudou.

- **Corpo trocado:** modelo de roupa branca com avatar refeito, os 22 movimentos, cano na mão, voo do cano e leitura da mão na recusa. Capuz e manto saíram do projeto (cópia em `C:\Projects\lastResort-builds\arte\protagonista-v4`).
- **Mancha:** um número de 0 a 1 por personagem (`PersonLook.SetStain`) revela a máscara no shader `LastResort/Pessoa`. Com o filtro é névoa preta, com a borda mexendo devagar e fiapos mais fracos que os dos inimigos. Sem o filtro (F1) é sangue vermelho parado, com brilho de molhado, exatamente no mesmo lugar. A troca acompanha a do filtro.
- **Área suja no máximo:** 45,0% da roupa, dentro do teto de metade (a 33 e 66%: 3,0 e 14,9%). O rosto nunca suja. Estes números substituem os da seção anterior.
- **Crescimento PROVISÓRIO, só no atalho:** cada inimigo morto soma 1/40 (`killsToMax` em `Dados/AjustesMancha.asset`), passa de sala em sala e volta a zero ao recomeçar. **F3** percorre 0, 33, 66 e 100% para olhar. A regra de verdade (quando cresce, quando sai) é da fatia A3.
- **Visto na câmera do jogo:** o branco não estoura; o herói se destaca do arco do golpe e dos números de dano; a 100% continua diferente dos inimigos, que são pretos por inteiro; aparece no canto escuro; o rosto fica à mostra.

**O que ficou abaixo do desenho:**

- A borda no peito agora se desfaz em névoa, mas é mais recortada que a fumaça do desenho. Nas costas, a 66 e 100%, sobram veios claros finos dentro da massa escura.
- Os fiapos que saem do herói quase não se veem com a câmera do jogo.
- A 33% a mancha é só um véu cinza (ou rosado, sem filtro); de longe, quase não se percebe.
- O herói tem pouca sombra no chão e por isso parece um pouco solto dele.

**Custo do quadro** (`.exe`, 1920x1080, RX 7900 XTX, oito inimigos mistos, pior 1% dos quadros, mediana das rodadas, os dois jogos medidos um logo depois do outro). O `-lr-arte-medir` ganhou duas situações com o protagonista manchado por inteiro, o pior caso dele.

| Situação | `.exe` da A2a | `.exe` novo |
|---|---|---|
| Sala sem ninguém | 2,80 ms | 2,80 ms |
| Oito sombras | 3,37 ms | 3,46 ms |
| Oito pessoas (sem filtro) | 3,40 ms | 3,53 ms |
| Oito sombras e o herói manchado | não havia | 3,58 ms |
| Oito pessoas e o herói manchado | não havia | 3,46 ms |

O herói manchado não pesa de forma que se meça: a diferença (cerca de 0,1 ms) é do tamanho da variação entre rodadas. Os números estão acima dos 2,3 ms anotados na A2a porque o PC estava mais carregado nesta medida; a sala vazia subiu igual (de 1,72 para 2,80 ms), por isso só vale comparar as duas colunas entre si.

**Validação:** 709 testes EditMode, `ProvaArma.Rastro` (38 cenários, 0 diferenças: o jogo normal não mudou), fumaças `ProvaArma` (com F1 e F3 apertadas num teclado virtual) e `ArteA2a`. Falta o que só uma pessoa vê: ritmo do crescimento e gosto. Gasto: US$ 0.

## Pacote do protagonista de roupa branca (2026-12-22, decisões técnicas)

`C:\Projects\lastResort-builds\LastResort-teste-heroi-branco.zip` (62 MB), aberto pelo `Teste - arte.bat`. Nenhum número de combate, arte ou texto mudou; só a conferência automática (`Scripts/Debug/ArtProofScenario` e `ArtProofRun`) ganhou passos.

- **Conferência no `.exe`** (`-lr-teste arte -lr-arte-fotos PASTA -lr-arte-conferir`), tudo passou: três socos; cano pego correndo a 6,0 m/s, a velocidade normal da corrida; cano quebrado em 4 golpes; recusa do rifle; mancha de 22,5% depois de 9 mortes e igual ao trocar de sala; F3 em 0, 33, 66 e 100%; F1 trocando névoa por sangue e voltando; roupa limpa ao morrer e recomeçar.
- **Zip testado de pasta nova**, pelo `.bat`, com a mesma conferência: tudo passou, sem erro no log. Os 4 avisos de shader de pós-processamento retirado do build são antigos, iguais aos do pacote A2a.
- **Jogo normal no mesmo `.exe`:** entra pelo menu e passa por 5 salas de combate com a lâmina e os bonecos antigos.
- **Custo do quadro** (mesma medida da seção anterior, pior 1%): sala vazia 3,02 ms, oito sombras 3,32, oito pessoas 3,34, oito sombras com o herói manchado 3,41, oito pessoas com o herói manchado 3,39. Igual ao registrado, dentro da variação entre rodadas.
- **Vídeo:** `docs/arte/prova-heroi-branco/prova-heroi-branco.mp4` (30 s, 1,3 MB). O trecho da mancha está ampliado duas vezes, porque no tamanho do jogo ela fica pequena.
- **Para o dono reparar:** com poucas mortes (por volta de 20%) a mancha mal se vê na câmera do jogo; o ritmo é a pergunta 2 do `LEIA-ME`. A dica pequena de teclas (F1 e F3), no alto à direita, fica em parte encoberta pelas luzes da sala; é só do atalho de teste.

**Validação:** 709 testes EditMode, fumaças `ProvaArma`, `ArteA2a` e `Etapa3_5`, todos sem erro. Gasto: US$ 0.

## Andar do protagonista refeito (2026-12-22, decisões técnicas)

Pedido do dono: "O andar do personagem principal ta bem estranho, com as pernas e braços arreganhado". Só aparece no atalho `-lr-teste arte`. Nenhum número de combate ou de velocidade mudou. Antes e depois: `docs/arte/modelos/protagonista-andar.gif`.

**Causa:** o desenho dos clipes, não a conversão para a Unity (os ossos medem o mesmo no Blender e no jogo). Os cotovelos eram puxados para fora, as mãos ficavam longe do corpo, os pés e joelhos corriam afastados, a passada era longa com o quadril baixo e a corrida de lado abria em espacate. Além disso, o pé patinava cerca de 15%: o FBX sai a 24 quadros por segundo, o clipe ficava mais lento e o jogo achava que ele andava a 6 m/s.

| Medido na Unity | Antes | Depois |
|---|---|---|
| Braço aberto, correndo (médio / máximo) | 65° / 79° | 13° / 15° |
| Cotovelo para fora, correndo | 16 cm | 4 cm |
| Pés afastados de lado, correndo (médio) | 24 cm | 13 cm |
| Maior distância entre os pés, correndo | 111 cm | 79 cm |
| O mesmo, correndo de lado | 120 a 122 cm | 70 cm |
| Pés afastados, parado | 46 cm | 29 cm |
| Braço aberto, parado | 44° | 17° |
| Chão percorrido pelo clipe / valor usado pelo jogo | 5,1 / 6,0 m/s | 4,8 / 4,8 m/s |

- **Clipes refeitos:** `parado`, `correr`, `correr_dir`, `correr_esq`, `correr_tras` e os cinco com o cano. Entraram oito novos, as diagonais (com e sem o cano), porque misturar "frente" com "lado" cruzava as pernas. Golpes, esquiva, dano, recusa e morte não mudaram, e os alcances são os mesmos.
- **Ritmo:** `HeroClipSpeed` = 4,8 (6 x 24/30) em `ProvaArma.cs`. Ele só acerta o passo do clipe com o chão; o herói continua a 6 m/s.
- **Emendas olhadas quadro a quadro na Unity:** partir, parar, virar, soco parado e correndo, esquiva e diagonais. Sem salto visível.
- **Feito à mão no Blender**, sem captura de movimento. Fontes em `C:\Projects\lastResort-builds\arte\protagonista`; versão anterior em `protagonista-antes-andar`.
- **Medir de novo:** `ProvaArma.Andar` (sem `-quit`, com placa, `-lr-andar NOME`), capturas em `C:\Projects\lastResort-builds\capturas-andar`.

**Inimigos: têm parte do mesmo defeito, só registrado (não corrigido).** Imagem: `docs/arte/modelos/inimigos-corrida.jpg`. O caso mais visível é a Perseguidora, com os braços em asa.

| Correndo | Braço aberto | Pés de lado | Entre os pés | Chão do clipe / valor do jogo |
|---|---|---|---|---|
| Perseguidora | 53° | 24 cm | 107 cm | 7,5 / 6,5 m/s |
| Atirador | 52° (segura o rifle) | 27 cm | 104 cm | 5,6 / 5,0 m/s |
| Aríete | 51° | 38 cm | 96 cm | 3,2 / 2,6 m/s |
| Soldadora | 58° | 31 cm | 92 cm | 3,6 / 3,0 m/s |
| Civil | 53° | 29 cm | 102 cm | 4,1 / 3,5 m/s |

No Aríete e no Atirador a pose aberta combina com o corpo e com a arma. O ritmo dos cinco difere do chão em 12 a 25%.

**Pacote:** `C:\Projects\lastResort-builds\LastResort-teste-andar.zip` (62 MB), extraído numa pasta nova e aberto pelo `Teste - arte.bat`.

- **Conferência automática no `.exe`:** tudo passou (três socos, cano pego correndo a 6,0 m/s sem frear, quebra em 4 golpes, recusa do rifle, mancha, F1, F3 e recomeço).
- **Jogo normal no mesmo `.exe`:** o piloto passou do setor 1 ao 2 com a lâmina e os bonecos antigos.
- **Validação:** 709 testes EditMode; `ProvaArma.Rastro` com 38 cenários iguais; fumaças `ProvaArma`, `ArteA2a` e `Etapa3_5` sem erro.

**Aguardando o dono:** jogar `Teste - arte.bat` e dizer se o andar ficou natural. Se quiser, a corrida dos inimigos recebe o mesmo tratamento.

Gasto: US$ 0.

## 2026-12-22: Corredor, Escudeira e Guarda pesado com movimentos próprios, e a corrida dos cinco refeita (arte A2b)

Só em `-lr-teste arte`. O jogo normal e os números de combate não mudaram (`ProvaArma.Rastro`: 38 cenários iguais). Os chefões e a troca no jogo normal ficam para a A2c.

**Corrida dos cinco (antes → depois).** Imagem: `docs/arte/modelos/inimigos-andar.gif`.

| Correndo | Pés de lado | Entre os pés | Braço aberto | Chão do clipe | Velocidade no jogo |
|---|---|---|---|---|---|
| Perseguidora | 24 → 14 cm | 107 → 72 cm | 53 → 11° | 7,19 → 6,56 m/s | 6,5 m/s |
| Atirador | 27 → 15 cm | 104 → 64 cm | 52 → 21° | 6,07 → 4,97 m/s | 5,0 m/s |
| Aríete | 38 → 19 cm | 96 → 58 cm | 51 → 24° | 3,16 → 2,59 m/s | 2,6 m/s |
| Soldadora | 31 → 15 cm | 92 → 54 cm | 58 → 18° | 3,56 → 2,99 m/s | 3,0 m/s |
| Civil | 29 → 17 cm | 102 → 63 cm | 53 → 22° | 4,02 → 3,48 m/s | 3,5 m/s |

A pose parada dos cinco também foi fechada (pés e braços mais perto do corpo).

**Os três novos.** Imagem: `docs/arte/modelos/elenco-2-3.gif` (imagem clareada e inimigos posicionados para a gravação).

- **Chão do clipe / jogo:** Corredor 7,56 / 7,5 m/s; Escudeira 2,91 / 3,0; Guarda 2,28 / 2,3.
- **Tempos de aviso, golpe e recuperação:** os mesmos de antes. O clipe segue o combate, nunca o contrário.
- **Escudo:** fica a até 18° da frente no aviso e no golpe e só abre (87°) na recuperação, quando o combate também abre a guarda. Ao bloquear, só o escudo clareia por 0,15 s (`PersonLook.FlashShield`).
- **Salto do Guarda:** clipe próprio, escolhido por `EnemyBrain.StrikeClip` (propriedade só de leitura). Morto no ar, o corpo cai até o chão.
- **Cano e rifle:** continuam caindo só de quem já os deixava (Civil e Atirador).

**Salas do atalho em ciclo de três** (`RoomWaves.ArtWaves`): a primeira com os cinco de antes, a segunda com Escudeira e bando e depois o Guarda, a terceira mistura os dois grupos.

**Custo no `.exe`** (pior 1%, 1080p, mediana de 5, as duas versões medidas no mesmo dia): 8 sombras 2,20 → 2,32 ms; 8 pessoas 2,25 → 2,31 ms; com o herói manchado 2,26 → 2,39 e 2,33 → 2,41 ms. Cerca de 0,1 ms a mais, sem picos.

**Luta que não andava com o Guarda: era o piloto de teste, não o inimigo.** No teste automático (4 min, velocidade 2x), o piloto precisou de 3 ajudas, todas com o Guarda pesado. Causa: com punhos ele só batia a até cerca de 1,2 m do centro do alvo, e os corpos se encostam a 1,25 m. O piloto (`Scripts/Debug/AutoPlay`, só de teste) agora soma o raio do corpo do alvo; nova rodada igual: 0 ajudas, do setor 1 inteiro até a sala 7 do setor 2, sem erro nem inimigo fora da malha.

**Pontos fracos conhecidos:**

- Corredor e Perseguidora se parecem na sombra.
- Na sala escura a sombra quase some contra o chão.
- O herói cobre parte do Corredor no ataque e a cabeça do Guarda na queda.
- Corpo caído ao lado de uma parede a atravessa; o escudo afunda 9 cm no chão na morte.
- O Aríete parece um homem curvado andando; o Civil que hesita fica um pouco "sentado no ar"; a Soldadora parada é rígida; a coronha do Atirador parado fica perto do rosto.
- O clarão do escudo foi conferido na Unity, não numa foto do `.exe`.

**Feito à mão no Blender**, sem captura de movimento e sem IA paga. Gasto: US$ 0.

**Pacote:** `C:\Projects\lastResort-builds\LastResort-teste-elenco.zip`, extraído numa pasta nova e aberto pelo `Teste - arte.bat`. Refazer com `val/pacote-elenco.py`.

**Aguardando o dono:** jogar `Teste - arte.bat` e responder às perguntas do `LEIA-ME`.

## Desenhos dos chefões 1 e 2 (2026-12-22)

DECISÃO D-ARTE-8 — A cara dos chefões 1 e 2

O que você está aprovando: "O chefe de segurança (chefão 1) e o colega (chefão 2) terão o
desenho que eu escolher aqui, e já podem virar personagem 3D."

Por que agora: você pediu para testar os chefões com o visual novo. O comandante (chefão 3) já
tinha imagem aprovada e está sendo feito. Estes dois não tinham imagem nenhuma, e sem a sua
escolha o modelo deles não começa. Nada mais espera por isso.

Onde ver (feitas para o celular):
- docs/arte/conceito/12-chefe-seguranca-prancha.jpg: chefão 1, A e B, sombra e pessoa.
- docs/arte/conceito/13-colega-prancha.jpg: chefão 2, A e B, sombra e pessoa.

Contexto que você precisa saber:
- Direção que você já aprovou (D-ARTE-1): por baixo da sombra há gente. O chefão 1 é "um traje
  pesado que só parece monstro", e o rosto dele fica escondido até a memória 7 e o segundo
  ciclo. O chefão 2 tem o tamanho do herói, corpo ágil, casaco, gesto de quem fala, e o rosto
  aparece. (docs/arte/direcao.md)
- Pela história, o chefe trabalhava no porão de carga e ria com o protagonista num vestiário de
  trajes pesados (memória 7). O colega é o amigo que disse "vai, eu seguro aqui" (memória 13).
- Na luta, o chefão 1 dá soco, investe, pisa e atira pelos dois antebraços: os lançadores do
  desenho estão ali. O chefão 2 luta com uma barra na mão direita, investe e esquiva.
- Dois inimigos comuns também são grandes: o Aríete, que divide o setor 1 com o chefe, e o
  Guarda pesado, do setor 3. Os dois desenhos do chefe são bem maiores e têm outra cabeça.
- Os colegas A e B são homens diferentes. A escolha também define o rosto do amigo nas
  memórias 13 e 14. Dá para juntar o rosto de um com a roupa do outro: é só dizer.
- Os dois colegas saíram com um coldre na cintura. É erro da imagem: ele só luta com a barra,
  e o modelo não terá coldre.
- São imagens de IA, não são o jogo rodando. Em movimento, nada foi testado.
- A luta não muda: nenhum tempo, alcance ou dano depende desta escolha.

Nos riscos, a ordem é: chance; tamanho do problema; o que fazer.

Pergunta 1, o chefe de segurança:
A) O escafandrista: capacete redondo com uma fenda, mangueiras nas costas, em pé e reto.
   + Lê-se logo como um homem dentro de um traje. Mais simples de animar.
   - Riscos: parecer mergulhador, e não segurança (média; baixo; a braçadeira e as
     ferramentas ajudam); menos monstro na sombra (média; médio; difícil de evitar).
B) O gorila: ombros enormes, capacete afundado no peito, braços até o joelho (recomendada).
   + O que mais parece monstro na sombra, e o mais fácil de reconhecer de longe. De perto, o
     boneco no cinto mostra que ali há alguém.
   - Riscos: as ombreiras atravessarem o capacete quando ele levanta o braço (média; médio;
     fazê-las como peças separadas do corpo); lembrar o Aríete, que também tem ombreira
     (baixa; médio; comparar os dois lado a lado antes de fechar o modelo).

Pergunta 2, o colega:
A) Jaqueta curta verde com gola de pele, suéter claro.
   + Mais simples de animar: não há pano solto.
   - Riscos: de longe, parecer um inimigo comum (alta; médio; difícil de evitar).
B) Casaco comprido e cachecol azul que voa (recomendada).
   + O pano mostra a esquiva e a investida, e só o comandante, do setor 3, também usa
     casaco comprido. O azul do cachecol só aparece quando o filtro cai: na sombra é preto.
   - Riscos: o casaco atravessar a perna ao correr (média; médio; o casaco do comandante,
     feito agora, testa isso antes); o cachecol parecer duro (média; baixo; precisa de
     movimento próprio, feito à mão).

C) Nas duas perguntas: nenhuma serve. Diga o que mudar e faço outras imagens.

Custo: cada modelo custa menos de US$ 2 de IA, dentro do que você já liberou, mais o trabalho
desta equipe. É o mesmo em A e B, fora o pano do casaco, que dá mais trabalho.
Dá para voltar atrás? Antes do modelo, de graça. Depois, só refazendo o personagem.

Recomendação: 1B e 2B. São os dois que se reconhecem de longe, e na tela do jogo cada um tem o
tamanho de uma unha.

Segunda opinião (fable): concorda com 1B e 2B. Apontou que o azul do cachecol não se vê com o
filtro, que o Aríete também usa ombreira, que os dois colegas têm rostos diferentes e que o
coldre está sobrando. Tudo isso já está corrigido acima.

Se você não responder: os dois continuam com as formas cinza de hoje, também no
atalho de teste da arte. O comandante e o resto seguem sem depender disto.

**Resposta do dono (2026-12-22):** "Gorila e casaco". Ou seja, 1B (o gorila) e 2B (casaco comprido e cachecol), com o rosto da imagem B do colega.

Responda: "1A" ou "1B", e "2A" ou "2B" (ou o que mudar, por exemplo "2B com o rosto do A").

## Respostas do dono ao pacote do elenco (DECIDIDO, 2026-12-22)

- **Pacote do elenco aceito** (os oito inimigos comuns com modelo).
- **"ARMA TRAVADA" aprovada** ("pode sim"): deixa de ser provisória.
- **Corrida dos inimigos aceita**, com um refino das animações para antes de publicar (anotado em `docs/plano.md`).
- **Mancha do herói:** "só queria que o sangue não fosse sempre no mesmo lugar". Feito abaixo.
- **Chefões:** quer testar com o visual novo e ir direto para a luta. Feito para o comandante; os outros dois esperam a D-ARTE-8.

## Comandante com modelo e atalho direto (2026-12-22, decisões técnicas)

Só no modo de arte. Nenhum número de combate mudou e o jogo normal segue igual (`ProvaArma.Rastro`).

- **Atalho combinável:** `-lr-arte` liga o visual novo em cima de qualquer atalho de luta (`-lr-teste chefao3 -lr-arte`, e com `-lr-vida-normal`). Os chefões 1 e 2 entram depois só com dados: uma linha em `bosses` de `ProvaArte.asset`.
- **Defeito antigo corrigido:** `-lr-vida-normal` nunca valia no `.exe`. Os atalhos "vida normal" dos pacotes anteriores abriam com vida 400.
- **A animação só lê o combate:** o clipe segue a fração do golpe, a varredura do corpo acompanha o ângulo do facho (erro medido 0,0°) e o passo manco segue o ritmo do andar manco do jogo.
- **Lampejo de rosto:** usa o rosto verdadeiro do modelo, e não o disco desenhado por código.
- **Coluna vermelha da troca de fase** escondida só no modo de arte: cobria o personagem. O anel e o contorno ficam.

**Pontos fracos, para o refino:**

- A muleta alcança de 2,1 a 2,5 m e o golpe acerta até 3,2 m. Quem mostra o resto é o aviso no chão; mudar o alcance seria mexer no combate.
- Na ordem de fogo, a sacudida do braço não coincide com cada marca que cai.

## Mancha do herói em lugares diferentes (2026-12-22, decisões técnicas)

- **Quatro desenhos**, um por canal da máscara `Protagonista_Mancha.png`: (1) ombro esquerdo e peito até a cintura direita, o que já existia; (2) ombro e flanco direitos, descendo pelas costas; (3) pernas e barriga, de baixo para cima; (4) costas e braço esquerdo.
- **Mesmo teto e mesmo ritmo:** 3,0, 14,9 e 45,0% da roupa a 33, 66 e 100% nos quatro. O rosto nunca suja.
- **O lugar varia por tentativa.** Não repete o da tentativa anterior, não muda no meio nem entre salas, e é o mesmo com e sem filtro.
- **Não varia pelo lado do golpe,** de propósito: o herói quase sempre está de frente para quem mata, e a mancha voltaria a cair sempre na frente.
- **F3** passa para o lugar seguinte ao voltar para limpo.
- O ritmo (40 mortos para encher) continua provisório até a A3.

## Comandante e mancha: custo e validação (2026-12-22)

**Custo na luta do comandante** (`.exe`, 1080p, RX 7900 XTX, três fases, até 4 inimigos com o chefão, com e sem filtro):

- **Trabalho do jogo por quadro:** mediana de 1,4 a 1,5 ms e pior 1% de 2,0 a 2,1 ms no visual novo; 0,9 a 1,0 e 1,4 a 1,5 ms no antigo. Placa de vídeo: 0,6 ms.
- **Com sincronização vertical (160 quadros por segundo):** pior 1% de 6,25 ms nos dois visuais, em duas rodadas de cada. O novo perde de 0 a 4 quadros por trecho de 14 s, e o antigo de 0 a 2.
- **Sem sincronização, que é como o jogo abre hoje:** o visual novo tem de 26 a 70 quadros acima de 16,7 ms por trecho, e o pior 1% variou de 2,5 a 26 ms. Quase todos são espera para mostrar a imagem (exemplo: 26,4 ms, com 1,3 de trabalho), sem coleta de lixo. O antigo tem o mesmo tipo de quadro, mas muito menos. **Não se sabe por que é mais comum no novo**, nem se o dono percebe: as medidas foram com a janela fora de foco e outros programas abertos.
- **Sugestão para depois, não feita:** ligar a sincronização vertical por padrão. Muda o jogo normal, então fica para o dono ou para a etapa de opções de vídeo.
- `-lr-vsync` liga a sincronização só no medidor (`BossCostRun`).

**Validação:** 714 testes EditMode; `ProvaArma.Rastro` igual nos 38 cenários; fumaças `ProvaArma`, `ArteA2a`, `ArteA2a.FumacaComandante`, `Etapa4_9` e `Etapa3_5`; conferência da sala de arte (`-lr-arte-conferir`) e da luta no `.exe`. As fumaças e o Rastro rodaram antes de duas mudanças que só tocam os medidores (`BossCostRun`, `ArtProofRun`); os testes e o `.exe`, depois. Pacote `LastResort-teste-comandante.zip` testado de pasta nova pelos três `.bat` de arte (vida 400 no direto, 100 no de vida normal).

**Gasto da entrega:** cerca de US$ 1,15 (US$ 0,65 em imagens e US$ 0,50 no modelo da Tripo).

## Chefões 1 e 2 com modelo e movimentos próprios (2026-12-22, decisões técnicas)

Só no modo de arte, com os desenhos que o dono escolheu ("Gorila e casaco"). Nenhum número de combate mudou.

- **Chefe de segurança (chefão 1):** gigante de 2,02 m com ombreiras largas, mochila e um lançador em cada antebraço. Soco, investida, pisão, rajadas, troca de fase e morte.
- **Colega (chefão 2):** 1,88 m, casaco comprido e cachecol com ossos próprios. Os golpes da sequência alternam de lado; há golpe final, investida, recuo com tiro, barreiras, esquiva para três lados, troca de fase e morte.
- **De onde sai o tiro do colega:** da ponta da barra, que ele aponta. O desenho não tem arma nem coldre, e nada foi inventado. A ponta fica a 3 cm do ponto em que o projétil já nascia.
- **Coluna vermelha do aviso das barreiras** ("Aviso Seguro") escondida só no modo de arte: cobria o corpo inteiro do colega. O anel e o contorno ficam. É o mesmo ajuste feito na troca de fase.
- **O desenho do colega também define o rosto do amigo nas memórias 13 e 14.** Elas não foram mexidas; ficam para a etapa das ilustrações.

**O que se vê e o que acerta:**

- **Soco do chefe:** o punho chega a cerca de 1,3 m e o golpe acerta até 2,4 m, fora o avanço de 0,8 m.
- **Barra do colega:** a ponta chega a 1,4 m no golpe, 1,35 m no de volta e 1,6 m no final; os golpes acertam até 2,3 e 2,5 m, fora o avanço de 1,4 e 1,8 m.
- Nos dois, quem mostra o resto é o aviso no chão. Mudar o alcance seria mexer no combate.
- **Rajada do chefe:** o projétil nasce a 0,9 m do centro e a 1,2 m do chão; a boca dos lançadores está a cerca de 0,6 m e 1,37 m. O clarão na boca disfarça a diferença.

**Passo do comandante corrigido:** o andar dele às vezes entrava fora do ritmo da perna que manca, porque a Unity convertia o ponto de entrada pela velocidade do momento. Agora entra na fração certa do passo (`Style/CharacterAnimator`). Só visual e só no modo de arte.

**Custo nas duas lutas** (`.exe`, 1080p, RX 7900 XTX, sincronização vertical a 160 quadros por segundo, três fases com e sem filtro, duas rodadas de cada visual):

- **Colega:** pior 1% de 6,25 ms nos dois visuais, com 0 ou 1 quadro acima de 16,7 ms por trecho de 14 s.
- **Chefe de segurança (até 6 inimigos com ele):** mediana de 6,25 ms nos dois visuais. No novo, o pior 1% foi de 6,25 ms, menos na fase 3 com filtro: 12,5 ms, com 13 e 20 quadros acima de 16,7 ms. No antigo, de 6,25 a 6,38 ms e no máximo 1 quadro.
- **De onde vêm esses quadros** (build de diagnóstico, mais duas rodadas de cada visual): o trabalho do jogo é de 2,0 a 2,3 ms no novo e de 1,6 a 1,7 ms no antigo, com pior 1% de até 2,9 e 2,3 ms. Fora os quadros da foto do próprio medidor, os lentos têm cerca de 2 ms de trabalho e o resto de espera para mostrar a imagem, sem coleta de lixo. O trecho lento mudou de lugar entre as rodadas, e o visual antigo também teve dezenas deles.
- **Conclusão:** o modelo novo custa cerca de 0,5 ms por quadro e não é o que segura a imagem. A causa da espera continua desconhecida, como na luta do comandante. As medidas foram com a janela fora de foco e outros programas abertos.
- O medidor (`BossCostRun`) agora faz o herói trocar de lugar, perto e longe. Parado e colado no chefe, só apareciam o soco e a pisada.

**Gasto da entrega:** cerca de US$ 2,51 (chefe US$ 1,93 e colega US$ 0,58).

**Validação:** 714 testes EditMode; `ProvaArma.Rastro` igual nos 38 cenários; fumaças `ProvaArma`, `ArteA2a`, `ArteA2a.FumacaChefe1`, `FumacaChefe2`, `FumacaComandante`, `Etapa3_3`, `Etapa3_7d`, `Etapa4_6` e `Etapa3_5`; conferência da sala de arte e das lutas no `.exe`. As fumaças e o Rastro rodaram antes da mudança no `BossCostRun`, que só toca o medidor; os testes e o `.exe`, depois. Pacote `LastResort-teste-chefoes.zip` testado de pasta nova pelos `.bat` de arte: os três chefões com vida 400, os dois primeiros também com vida normal (100) e as salas. O `Teste - chefao 3 (arte, vida normal).bat` não foi aberto neste pacote.
## Chefões aceitos e visual novo autorizado no jogo normal (2026-12-22)

O dono jogou os três chefões no modo de arte e respondeu: "Os 3 passaram, vamos para o próximo passo." O próximo passo é a troca no jogo normal, que ficava travada até o aceite dele.

**Já aceito antes, e que vai junto:** punhos e cano (D-ARMA-1), com quebra em 4 golpes que acertam; a recusa das armas travadas com "ARMA TRAVADA"; o herói de roupa branca com a mancha; os oito inimigos comuns.

**O que a troca faz:** herói, inimigos comuns e chefões com modelo e movimentos próprios, punhos como arma de base e cano que se pega e quebra, nas ondas, salas e misturas por setor que já existem. A lâmina sai do jogo normal.

**O que não muda:** números de combate dos inimigos, vida, melhorias e ondas. Os textos com "Lâmina" também não são trocados sem o dono. F1, F2 e F3 continuam só nos atalhos de teste.

## Quadros lentos: causa medida e sincronia ligada por padrão (2026-12-23, decisão técnica)

**O que foi medido:** a luta do chefão 1 (a que mais engasgava), no `.exe` de antes da troca, sem som, tela cheia, RX 7900 XTX, seis trechos de 14 s por rodada. Visual antigo e novo, com e sem sincronia vertical.

**Com a janela em foco e o PC ocioso** (foco conferido o tempo todo, uma rodada de cada; a tela estava a 60 Hz):

| Caso | Quadros perdidos | Trabalho e pior caso |
| --- | --- | --- |
| Novo, sem sincronia | 99 acima de 16,7 ms em 84 s | mediana de 1,7 a 1,9 ms, máximo de 37 ms |
| Antigo, sem sincronia | 97 acima de 16,7 ms em 84 s | mediana de 1,3 a 1,4 ms, máximo de 37 ms |
| Novo, com sincronia | **nenhum** | todo quadro entre 16,7 e 17,2 ms |
| Antigo, com sincronia | **1** | o mesmo, fora um quadro de 33 ms |

**Causa:** não é o modelo novo nem coleta de lixo. O jogo gasta cerca de 2 ms por quadro. Nos quadros lentos, fora os da foto do próprio medidor, o resto é espera do Windows para mostrar a imagem. Sem sincronia o jogo entregava mais de 500 quadros por segundo, a fila de imagens enchia e a espera saía irregular.

**Correção:** `vSyncCount` passou de 0 a 1 nos dois níveis de `ProjectSettings/QualitySettings.asset`. O jogo segue o ritmo da tela, e a placa trabalha menos. Os medidores continuam podendo desligar.

**O que não ficou resolvido:** com a janela **fora de foco** os engasgos aparecem nos dois visuais, mesmo com sincronia. Foram oito rodadas. No visual antigo com sincronia, uma teve de 95 a 135 quadros perdidos em cinco dos seis trechos, e a outra só 1 no total. O Windows dá menos prioridade à janela de trás, e havia outros programas abertos. Quem joga está com a janela em foco, então isso foi só registrado. Por isso as medidas antigas, todas sem foco, não servem para julgar engasgo.

**Limites:** um só PC, e só a luta do chefão 1. A 160 Hz não houve medida com foco.

## Visual novo, punhos e cano no jogo normal (2026-12-23, decisões técnicas)

Quem entra pelo menu vê agora o herói de roupa branca com a mancha, os oito inimigos comuns e os três chefões com modelo próprio, e luta com punhos e cano. A lâmina e as formas cinza saíram. Nenhum número de inimigo, vida, melhoria ou onda mudou.

- **Um interruptor só:** o visual novo vale sempre (`ArtProof.Enabled`). O argumento de teste `-lr-visual-antigo` devolve a lâmina e as formas cinza, só para comparar custo e para o Rastro.
- **Ferramentas de prova** (vitrine, F1, F3 e rótulo na tela) só existem no atalho de teste. No jogo normal essas teclas não fazem nada.
- **Queda do filtro:** o botão do corredor final agora derruba o filtro de verdade. As sombras viram pessoas e a mancha vira sangue, até os créditos.
- **Colunas vermelhas:** escondidas as da troca de fase e das barreiras, como no modo de arte. A coluna fina da ordem de fogo do comandante fica, porque o dono já a viu e aceitou lá.
- **O que o Rastro prova agora:** a lâmina antiga continua idêntica nos 38 cenários, com o interruptor. Ele não prova os números dos punhos; isso é dos testes `WeaponTests` e das fumaças abaixo.

**Melhorias, corpo e fusões com punhos e cano:** nenhuma quebrou. Dano, alcance e ritmo sobem em cada um dos três socos e nos golpes do cano, sem tocar nos arquivos.

**Só força, sem correção** (para o ajuste de dificuldade):

- **Contra a parede** (fusão): os socos 1 e 2 empurram 3 e a lâmina empurrava 7. A fusão pede batida de 2,5 m/s, então rende quase só no terceiro soco (10) e no cano (8 e 14), ou com o inimigo já encostado.
- Ganhos fixos de dano, como +2 por nível do corpo, valem mais em socos de 16 do que no golpe antigo de 25.

**Fumaças novas:**

- `JogoNormal.SmokeTest` (com placa, cerca de 5 min): do menu aos créditos e de volta, com modelos conferidos por setor, arma, mancha, F1 e F3 mortos e filtro no final.
- `JogoNormal.RecomecoSmokeTest`: compra do corpo, sala seguinte, cano, morte, recomeço limpo e Continuar pelo save.

**Fumaças antigas ajustadas ao visual novo:** `Etapa4_3a` e `Etapa4_3d` (esperavam a lâmina) e `Etapa4_7` (o Guarda andava porque o agente continuava ligado no cenário).

**Falta:** a esposa do corredor final ainda é o boneco antigo. O desenho dela espera a resposta do dono.

**Validação:** 715 testes EditMode; `ProvaArma.Rastro` igual; `JogoNormal.SmokeTest` com 28 salas, três chefões, final e créditos, sem erro e sem ajuda ao piloto; `JogoNormal.RecomecoSmokeTest`; `Etapa3_2`, `3_4`, `3_5`, `3_7c`, `4_1`, `4_1b`, `4_2`, `4_3`, `4_3a`, `4_3c`, `4_3d`, `4_4`, `4_7` (quatro vezes), `ArteA2a` e `ProvaArma`. Depois, na entrega do pacote, passaram também todas as outras do perfil: `Etapa0`, `CorrecaoParede`, `Etapa1`, `Etapa2`, `Etapa3`, `3_3`, `3_6b`, `3_6c`, `3_6d`, `3_7`, `3_7d`, `3_7b`, `3_7f`, `4_5`, `4_6`, `4_8`, `4_9`, `4_3e`, `4_11`, `ArteA1`, `Etapa4_3.AtalhoSmokeTest`, `Etapa4_10` (três setores, 31 salas, 34 cargas de cena, sem ajuda ao piloto) e as três dos chefões. `ArteA1` agora precisa de placa de vídeo.

**Segunda partida depois do final:** provada por `JogoNormal.SegundaPartidaSmokeTest`. O botão derruba o filtro, os créditos voltam sozinhos ao menu, e tanto "Continuar" quanto "Jogar" abrem a cápsula com o filtro ligado, a roupa limpa e os punhos; na primeira sala os inimigos estão em sombra de novo. O caminho até o corredor é encurtado nesta prova; o ciclo inteiro é da `JogoNormal.SmokeTest`.

**Fumaça do chefão 2 ajustada:** falhou uma vez por "clipe não visto: investida". O roteiro punha o herói a 5,5 m, exatamente o mínimo da investida do colega (`dashMinDistance`), e um passo dele já a impedia. O roteiro agora usa 6,5 m; o chefão e os números dele não mudaram, e a prova continua exigindo todos os golpes.

**No `.exe` novo:** aberto pelo menu com o piloto lutando por 2 min e meio (sete cargas de cena, até a sala 6), sem erro no registro; a foto mostra o herói branco, os inimigos com modelo e "Punhos" na tela. Quadros lentos na luta do chefão 1, com foco e sincronia, a 60 Hz: nenhum acima de 16,7 ms em 84 s, tanto no visual novo quanto no antigo (uma rodada de cada).

**Pacote:** `LastResort-teste-jogo-novo.zip` (mesmo código de jogo do commit `a9e991e`), extraído em pasta nova. De lá, no `.exe`: aberto pelo menu; o ciclo inteiro com o piloto lutando em tempo acelerado (três setores, final, créditos e menu; 32 cargas de cena, nenhuma ajuda, nenhum erro); e os argumentos dos 11 atalhos, que abrem no lugar certo sem erro. Vídeo de 30 s, sem som, em `docs/arte/jogo-novo/`. Quem julga dificuldade e diversão é o dono: nada disso foi medido.

## D-TEXTO-1: história e nomes sem lâmina (DECIDIDO, 2026-12-23)

O dono respondeu "Tudo como recomendado": opção A, os 16 itens, mais a fala 5A. Aplicado em `docs/historia.md`, `docs/textos-provisorios.md`, nos geradores e nos assets. Fecha as duas tabelas de 2026-12-21 ("Contradições com textos já aprovados" e "Nomes com Lâmina no jogo normal").

**História (`docs/historia.md`):**
- **Segundo ciclo:** ele opera os painéis e as máquinas da nave, que leem a mente; não usa mais "equipamento humano".
- **Cápsula:** acoplada por fora do casco e blindada. A sala inicial fica dentro dela, e é pela porta dessa sala que ele cruza o escudo.
- **Aviso da arma:** no primeiro ciclo a Voz o traduz na tela; no segundo, a própria arma fala. Os dois avisos do jogo não mudam.
- **Pulseira (memória 2):** a mesma da tripulação; o código identifica, a mente abre.
- **Roupa branca:** a roupa simples de quem trabalhava na sala de controle da partida. Gente viva passa pelo escudo vestida. As ilustrações 12, 16 e 19 seguem essa roupa, e não o manto com capuz proposto antes.

**Fala que abre o jogo (5A, `voz_inicio`, texto aprovado, sem selo de provisório):** "Bem-vindo de volta. O escudo da nave barra armas, então use as mãos. Elimine os invasores e aperte o botão de autodestruição." Fica 7 s na tela em vez de 5, por ser mais longa (decisão técnica).

**Nomes e frases do jogo:**

| Antes | Agora |
|---|---|
| Lâmina afiada (melhoria) | Pulso firme |
| Lâmina calibrada (corpo) | Força calibrada |
| Lâmina fantasma (fusão) | Rastro fantasma: "A esquiva fere quem ela atravessa" |
| Eco (fusão) | Eco: "O golpe se repete ao fim" |
| Ceifa (fusão) | Varredura |
| Sensor de esquiva (corpo) | Instinto de esquiva |
| Armadura de chumbo (pacto) | Ossos de chumbo |
| Armadura (fusão) | Cicatriz |
| Casco reforçado (melhoria) | Couro grosso |
| Casco de série (corpo) | Tronco de série: "O corpo volta mais resistente onde cedeu" |
| "Imprimimos você de novo." (Voz, morte) | "Você está inteiro de novo." |
| "Morreu. Reimprimindo..." | "Morreu. Voltando ao início..." |

- Força calibrada, Instinto de esquiva e Tronco de série trocam nomes de melhorias do corpo que o dono tinha aprovado em 2026-12-18.
- Nenhum número mudou. Ids, nomes de arquivo, enums e chaves do save continuam os antigos (`lamina`, `sensor`, `casco`, `Ceifa`...), para o progresso e as medições antigas seguirem legíveis.
- **Ícones redesenhados por código** (`Data/UpgradeIcons`): Cicatriz (risco com pontos), Rastro fantasma (pessoa com rastro), Eco (punho com duas ondas) e Varredura (braço e arco). O punhal das melhorias de dano virou um punho.

## D-ARTE-9: a esposa (DECIDIDO, 2026-12-23)

Roupa da proposta B (casaco de tricô mostarda) com as duas mãos da A. Imagem final aprovada pelo dono em 2026-12-23 ("Aprovo a imagem"): `docs/arte/conceito/14-esposa-final.jpg`. Teto de US$ 3.

**O modelo 3D está feito (commit `67502cd`), aceito pelo dono em 2026-12-23 ("Aceito o modelo") e ainda fora do jogo.** Para olhar: `docs/arte/modelos/esposa.jpg` e `esposa.gif`.

## D-ARTE-10: o corredor final (DECIDIDO, 2026-12-23)

Opção A, como está na ficha e em `docs/arte/conceito/14-corredor-prancha.jpg`. Antes do botão: sombra e botão aceso. Depois: a esposa, o sangue e as duas crianças dormindo em pé nas cápsulas. Teto de US$ 5. **Em aberto:** o que acontece com ela depois do botão.

## D-ARTE-11: cenário dos três setores (DECIDIDO, 2026-12-23)

- **Setor 1:** 1A, Doca em serviço. A parede rasgada do "Porão ferido" vai para a sala da cápsula inicial.
- **Setor 2:** 2B, Vizinhança, sem placas, fotos nem nomes na primeira partida.
- **Setor 3:** 3A, Frio limpo.

Liberada **só a sala de teste do setor 1**, com teto de US$ 6. Os três setores completos não estão liberados. Pranchas em `docs/arte/conceito/15-setor1-prancha.jpg`, `15-setor2-prancha.jpg` e `15-setor3-prancha.jpg`.

## Sala de teste do setor 1 com o cenário novo (2026-12-23)

Só a sala "Corredor de contêineres", só no atalho `-lr-teste cenario`. Nada gasto nesta entrega (seguem US$ 1,94 dos US$ 6 da ficha D-ARTE-11).

- **A cena, as salas prontas e as malhas de navegação não foram tocadas.** Um componente esconde o visual antigo, põe as peças novas sem colisor e troca as luzes quando a sala carrega. Assim a colisão e a rota dos inimigos são as mesmas de hoje por construção (a fumaça confere 7 blocos e 84 vértices).
- **No atalho, toda sala de combate vira essa sala.** A do chefão continua com o cenário de hoje.
- **F2** troca entre hoje e novo no meio da luta, só no atalho.
- **Brilho do chão medido em cinco pontos** (mínimo, mediana e máximo, de 255; alvo de 25 a 130):

| Ponto | Hoje | Novo |
|---|---|---|
| Centro | 18 / 29 / 39 | 53 / 85 / 95 |
| Oeste, embaixo | 29 / 40 / 46 | 107 / 116 / 128 |
| Leste, embaixo | 17 / 23 / 28 | 55 / 72 / 88 |
| Oeste, em cima | 25 / 30 / 39 | 55 / 77 / 90 |
| Leste, em cima | 24 / 35 / 50 | 56 / 74 / 88 |

- **Custo de quadro no `.exe`** (1920x1080, duas rodadas): mediana de 1,57 para 1,62 ms e de 1,50 para 1,58 ms; pior 1% de 2,20 para 2,28 ms e de 2,15 para 2,19 ms. Limite combinado: 1 ms a mais. **Medido só na placa do dono (RX 7900 XTX);** numa placa fraca a diferença será maior e não foi medida.
- **Piloto automático:** duas salas terminadas sem ajuda.
- **Som:** a prova da sala no `.exe` entrou na lista dos testes mudos.
- **Fumaça `Etapa4_3c` instável:** às vezes o sorteio trazia uma fusão na oferta 8 e a regra do jogo, corretamente, impedia o dilema que o teste esperava. O teste agora usa uma cópia do catálogo sem fusões; a regra do jogo não mudou. Passou 3 de 3.

Também pronto, à espera do olhar do dono e fora do jogo: crianças, cápsulas e peças do corredor final (commit `a763069`, imagem `docs/arte/modelos/final-corredor.jpg`).

**Validação:** 715 testes EditMode; `ProvaArma.Rastro` igual; todas as fumaças do perfil (visual novo, jogo normal, três chefões e etapas 0 a 4.11) e `SalaTeste.SmokeTest` (3 salas com o piloto, sem ajuda e sem erro).

## Cena final na Unity: corredor, esposa e crianças (2026-12-23)

Aceite do dono em 2026-12-23 ("Aceito os modelos"): as duas crianças e as cápsulas, como estão. A cena segue a imagem aprovada da D-ARTE-10 (opção A) e já está no jogo normal.

- **Sequência igual à da história:** memória 21, botão (E ou X), queda do filtro, "Missão cumprida.", memória 22, créditos, menu, save. Nenhum texto, regra ou número de combate mudou.
- **Antes do botão:** luz fria, a esposa é só sombra com a mão estendida, botão aceso, nenhuma cápsula nem criança. **Depois:** luz âmbar, ela aparece como é, as crianças dormem nas cápsulas e o botão apaga. As cápsulas surgem num apagão breve no começo da queda, para ninguém ver peça brotar do chão.
- **O corredor antigo continua no mesmo prefab.** A camada nova (`Room/FinalScenery`) entra por cima quando o visual novo está ligado; `-lr-visual-antigo` mostra o final de antes.
- **Jogo parado, gente viva:** na queda e nos créditos o tempo do jogo é zero, então a respiração da esposa e das crianças corre em tempo real.
- **Esposa e crianças não podem ser feridas:** não têm `Combatant`. As cápsulas não tapam o botão na câmera do jogo nem prendem o jogador (testes em `FinalTests`).
- **Sangue:** só no herói e em poucos pingos no chão, onde ele está quando o filtro cai; nada nela, nas crianças nem perto das cápsulas. No corredor a mancha da roupa fica sempre cheia: no jogo ela enche com 40 mortes, e o atalho de teste, que começa sem nenhuma, mostrava uma roupa quase limpa. O lugar da mancha continua sorteado por tentativa, então em algumas ela aparece menos deste ângulo.
- **Brilho do chão (0 a 255, meta 53 a 128), antes e depois da queda:** perto do botão 73 e 140; meio 95 e 116; perto da esposa 125 e 101; frente 94 e 89. Só o ponto ao lado do botão passa um pouco da meta depois da queda, e o herói continua legível ali.
- **Custo no `.exe` (duas rodadas, 1920x1080):** antes do botão 1,34 ms por quadro contra 1,11 a 1,19 do final antigo; depois da queda 1,33 a 1,42 contra 1,04 a 1,09. No pior 1%, no máximo 2,06 ms. Folga grande para 60 quadros por segundo (16,7 ms).
- **Conferência no `.exe`:** `-lr-teste final -lr-final-provar PASTA` (muda; fotos da sequência inteira) e, com `-lr-final-custo`, a medida. Montagem `CenaFinal.Montar` (com `-quit`; refaz só o corredor).
- **Em aberto, do dono:** o que acontece com a esposa depois do botão. Hoje ela só fica parada, pedindo, até a memória 22 cobrir a tela.
- **Validação final (2026-12-23):** 719 testes EditMode e todas as fumaças do perfil com saída 0, com o jogo normal intacto (`ProvaArma.Rastro`). No `.exe`, três rodadas seguidas mostraram a mancha bem visível; os dois atalhos do `LastResort-teste-final.zip` rodaram de uma pasta nova até gravar o ciclo, sem erro. Imagens em `docs/arte/final/` (`antes-e-depois.jpg` e `queda-do-filtro.gif`).

## D-ARTE-12: o final novo, cápsulas em três andares, a esposa de joelhos e a arca explodindo (DECIDIDO, 2026-12-23)

Resposta do dono: "Vamos co ma opção A." (pedido original dele: a esposa cai de joelhos, o lugar explode e o vazio em volta vira fileiras de cápsulas inclinadas com gente dormindo, "pra dar noção de quantas vidas ele destruiu apertando esse botão").

- **Cápsulas:** três andares dos dois lados do corredor, 78 no total: 7 com pessoa nítida perto dela (4 atrás, 3 na frente) e 71 genéricas, de vidro fosco com luz. Do lado de trás os andares sobem; do lado da câmera eles descem abaixo do piso, para não tapar o jogador, ela nem o botão. As imagens usam cerca de 22° de inclinação, que se lê pouco: testar mais. Caminho, botão, crianças (nas cápsulas em pé já aceitas) e textos não mudam. Pranchas: `docs/arte/conceito/17-final-tres-andares.jpg` e `17-final-capsula.jpg`.
- **Antes do botão:** tudo frio e azul, cápsulas como caixas congeladas, ninguém visível, ela só uma sombra.
- **Depois do botão (cerca de 14 s):** 0 a 3 s o filtro cai e as fileiras aparecem; 3 a 5 s primeiro tremor, ela cai de joelhos, a câmera aproxima um pouco; 5 a 8,5 s "Missão cumprida." e a Voz se cala; 8,5 a 14 s as explosões chegam perto e as fileiras se apagam das pontas para o centro; aos 14 s o som corta e vem a última memória. Ao fechar: clarão curto, preto, créditos. Nenhuma morte é mostrada.
- **Três entregas:** (1) maquete cinza no jogo, sem gasto, que o dono olha; (2) modelos e a queda de joelhos, até US$ 3,21, **só depois do ok dele na maquete**, e ele vê tudo antes de entrar no jogo; (3) montagem no jogo, com o final de hoje guardado.
- **Se ficar pesado ou estranho:** cortar primeiro as que mal aparecem; plano reserva é três andares atrás e uma fileira na frente (52 cápsulas).
- Fecha o ponto em aberto da D-ARTE-10 e da seção "Cena final" (o que acontece com a esposa depois do botão).

## Maquete cinza do final novo (2026-12-23, entrega 1 da D-ARTE-12)

Só no atalho `-lr-teste maquete`, que começa direto no corredor. O jogo normal e o final de hoje não mudam (teste `FinalTests.TheMockOnlyExistsInItsOwnTestShortcut` e, no `.exe`, o atalho do final de hoje roda sem nenhuma cápsula da maquete). Prancha: `docs/arte/final/maquete.jpg`.

- **O que tem:** 78 caixas cinza (13 por andar, três andares, dois lados), as 7 de destaque mais claras (4 atrás, 3 na frente) e um marcador da esposa de joelhos. Sem colisor e sem luz própria (`Room/FinalMock`).
- **Inclinação recomendada: 35°.** F2 alterna entre 22°, 35° e 50°. A 22° as de trás ficam deitadas demais e se leem pouco; a 50° as de trás ficam ótimas, mas as da frente escurecem.
- **Quantas aparecem de fato (35°):** 60 de 78 no começo, 59 perto da esposa, 60 perto do botão; as 7 de destaque sempre. As outras inclinações dão de 60 a 62. A conta é por enquadramento: não desconta a escuridão nem a HUD, que cobre algumas no canto superior direito.
- **Nada cobre** o jogador, a esposa nem o botão nas nove capturas (três pontos, três inclinações).
- **Custo no `.exe` (duas rodadas, 1920x1080, na placa do dono), hoje contra maquete a 35°:** andando, 1,34 contra 1,38 a 1,39 ms por quadro; perto do botão, 1,33 contra 1,41 a 1,42 ms. No pior 1%, até 1,91 contra até 2,19 ms. São caixas simples: os modelos e o vidro da entrega 2 precisam ser medidos de novo.
- **Se precisar cortar:** primeiro o terceiro andar de trás (só 4 a 7 das 13 aparecem), depois o terceiro da frente (6 a 8 das 13, quase preto antes do botão).
- **Pontos fracos:** o terceiro andar da frente some no escuro antes do botão; o marcador da esposa é grosseiro, e o jogador passa na frente dela em um dos pontos.
- **Conferência:** fumaça `MaqueteFinal.SmokeTest`, capturas `MaqueteFinal.Capturas` (sem `-quit`), prova no `.exe` por `-lr-teste maquete -lr-final-provar PASTA` (muda; `-lr-final-custo` mede).
- **Fumaça `JogoNormal` com sorte no meio:** falhou uma vez no lote ("O jogador nunca pegou o cano do Civil", 29 salas só de punhos) e passou nas duas repetições seguidas, sem mudança no código (0 erros; cano em 52086 e 60775 quadros). Causa provável, não provada: o piloto não procura o cano, só o pega se ele cair no caminho até a porta. A checagem não foi afrouxada; fazer o piloto buscar o cano fica para depois.
- **Aguardando o dono:** jogar o `LastResort-teste-maquete-final.zip` e responder as 5 perguntas. A entrega 2 (modelos, até US$ 3,21) só começa depois do ok dele.

## Modelos do final novo (entrega 2 da D-ARTE-12), 2026-12-23

O dono aprovou a maquete a 35° em 2026-12-23 ("Aprovo, pode abrir"). Esta entrega fez os modelos no Blender, **fora do jogo**: `Assets/` não mudou e nada foi testado na Unity. Imagens em `docs/arte/modelos/`: `final-capsulas.jpg`, `final-conjunto.jpg`, `esposa-queda.gif` e `esposa-queda.jpg`. Peças, medidas e modo de importar no `LEIA-ME.txt` de `C:\Projects\lastResort-builds\arte\final` (seção "Final novo").

- **Cápsula deitada, uma malha e três materiais:** vidro claro (7, com leito e pessoa), fosco com vulto pintado na tampa e apagada. Só as 7 claras são transparentes, para poupar a placa. Clara com 2.597 triângulos, as outras com 2.121.
- **Todas com os pés para o mesmo lado:** o mesmo módulo serve à frente e atrás. A estante não inclina, só a cápsula.
- **Três adultos, sete pessoas:** muda a textura (pele e cabelo). Quatro ossos, só respiram. Roupa e pose repetem.
- **Peso medido no Blender:** 240.122 triângulos nas 78 cápsulas e estantes, mais 54.660 nas sete pessoas: 294.782. Não é medida de custo no jogo.
- **Queda da esposa:** clipe `queda` de 2,2 s e pose `joelhos` de 4 s em laço: sentada sobre as pernas, uma mão no chão, a outra estendida para a cápsula do menino. Rosto, roupa e forma iguais aos aceitos; mudaram só os pesos de 476 vértices do colo e do pescoço, que esticavam na queda. A entrega 3 precisa usar a malha de `Esposa_Queda.fbx`.
- **Conferência:** pontos de apoio a no máximo 3 mm do chão, mão de apoio a até 1 cm, laços e emendas sem salto visível (até 4 mm), arquivo exportado reaberto e comparado, imagens olhadas de perto e na câmera do jogo.
- **Gasto:** US$ 1,75 de US$ 3,21 (folhas dos adultos 0,25, três modelos no Tripo 1,50).
- **Falta medir na entrega 3:** custo do vidro no `.exe`, luz e encaixe na sala. Se pesar, sai primeiro o terceiro andar de trás.
- **Aguardando o dono:** olhar as imagens e dizer se as cápsulas, as pessoas e a queda podem entrar no jogo. A entrega 3 (montagem, explosões e sons) só começa depois disso.

## Braço da esposa corrigido e homem grisalho (entrega 3 da D-ARTE-12, etapa 1), 2026-12-23

O dono viu os modelos e respondeu: "Pode usar até o ultimo token, na animação da esposa o braço dela ficou ao contrário quando ela cai de joelho." Com isso, a montagem no jogo está liberada. Antes e depois em `docs/arte/modelos/esposa-braco.jpg`; animação em `esposa-queda.gif`.

- **Causa medida:** o antebraço da mão estendida estava torcido em 147° a 162° (uma pessoa faz cerca de 90°), de 0,5 s até o fim e em todo o laço `joelhos`. A mão de apoio girava pelo lado errado, com saltos de até 30,9° por quadro.
- **Correção:** só as poses mudaram. A mão estendida termina com 5° de torção e a palma voltada para a cápsula do menino; o braço de apoio fica quase reto, com a palma no chão. Maior salto: 14° por quadro. Arquivo exportado reaberto e igual ao original em ossos, triângulos e duração.
- **Conferência:** todos os quadros medidos e um revisor independente, sem saber a conclusão, não achou articulação ao contrário. Ele apontou detalhes leves, aceitos: joelhos já dobrados nos primeiros quadros, ombro do casaco alto no meio da queda, mão estendida um pouco em garra vista de cima.
- **Homens parecidos:** um dos dois de cabeça raspada ganhou barba e sobrancelhas grisalhas. Sem gasto. Escurecer a pele do outro foi testado e descartado (ficava manchado).
- **Falta:** conferir o braço depois da importação na Unity, na montagem (etapa 2).

## Final novo montado no jogo (entrega 3 da D-ARTE-12, parte 1 de 3), 2026-12-23

O corredor final do jogo normal agora tem as 78 cápsulas em três andares, sete pessoas dormindo, a queda da esposa e as explosões. **Ainda sem som, sem pacote e sem medida de custo no `.exe`** (partes 2 e 3).

- **Sequência depois do botão (14 s):** 0 a 3 s o filtro cai e as fileiras acendem; 3,3 s o primeiro tremor e a queda; 5 s "Missão cumprida."; 8,5 s a Voz se cala e seis explosões vêm das pontas para o centro, apagando as colunas; 14 s a última memória; ao fechar, clarão curto, preto e créditos. Tempos em `Core/FinalTimeline`.
- **Ninguém morre em cena:** as pessoas só somem no escuro junto com a coluna delas. As explosões ficam atrás das estantes e não piscam rápido.
- **Jogo parado:** queda, tremor, câmera, fileiras e explosões usam o tempo real, porque o tempo do jogo está congelado nesse momento. A fumaça `FinalNovo.SmokeTest` confere isso.
- **O braço da esposa continua certo na Unity:** oito momentos entre 3,5 e 11 s, seis ângulos cada, olhados de perto depois da importação Humanoid. A palma de apoio fica no chão e a mão estendida aponta para as crianças, sem torção.
- **Final anterior guardado:** `-lr-final-antigo` abre o corredor de antes desta entrega; `-lr-visual-antigo` segue com o visual cinza. Saem só depois do aceite do dono.
- **Menino fora do lugar:** ele aparecia no meio do corredor e tapava a esposa, porque `Etapa3.Set` ignorava posições sem avisar. Agora grava a posição e acusa erro em tipo não tratado.
- **Não mudaram:** memórias, falas, créditos, save e números de combate.
- **Conferência:** 727 testes EditMode; fumaças `FinalNovo.SmokeTest`, `Etapa4_3.SmokeTest` (normal, com `-lr-final-antigo` e com `-lr-visual-antigo`), `Etapa4_3.AtalhoSmokeTest` e `Etapa4_10.SmokeTest` (3 setores, 32 salas), todas com zero erros.
- **Não rodado nesta parte:** as fumaças das outras etapas, o `.exe` e o custo de quadro. Montagem `CenaFinal.Montar` (com `-quit`), capturas `FinalNovo.Capturas` (sem `-quit`, com placa) em `C:\Projects\lastResort-builds\capturas-final-novo`.

## Sons, explosões mais presentes e custo do final novo (entrega 3 da D-ARTE-12, parte 2 de 3), 2026-12-23

As explosões agora aparecem no quadro da câmera do jogo, o final tem som e o custo foi medido no `.exe`. **Ninguém ouviu os sons ainda:** os testes rodam mudos; só a ordem e o momento de cada som foram conferidos. O pacote e o vídeo ficam para a parte 3.

- **Explosões:** cinco momentos (8,7, 10,2, 11,6, 12,8 e 13,6 s), cada um dos dois lados ao mesmo tempo: dez focos com clarão laranja, fogo, fumaça e brasas, maiores e mais perto do centro a cada vez. Os dez caem dentro do quadro (medido na captura). Substituem as seis explosões da parte 1, que ficavam quase todas escondidas atrás das estantes.
- **Continua valendo:** ninguém morre em cena (a coluna apaga e as pessoas somem no escuro), nada pisca rápido, a esposa e as crianças ficam legíveis e "Missão cumprida." já saiu da tela antes da primeira explosão. Quadros de 8,4 a 13,85 s olhados um a um.
- **Sete sons por código, sem gasto** (`Etapa3_6c.GerarSons`, `Audio/Sfx/final-*.wav`): tremor, queda da esposa, silêncio da Voz, ronco contínuo, estouro longe, estouro perto e clarão. Os estouros sobem de volume conforme chegam perto. Tudo é cortado antes da última memória e o clarão toca quando ela fecha. Não dependem do tempo do jogo (parado nesse momento) e respeitam o volume mestre. Volumes em `Dados/Resources/CatalogoAudio`.
- **Custo no `.exe`** (uma rodada cada, 1920x1080, na placa do dono), final novo contra `-lr-final-antigo`, em ms por quadro:

| Trecho | Mediana novo | Mediana antigo | Pior 1% novo | Pior 1% antigo |
|---|---|---|---|---|
| Andando | 1,61 | 1,39 | 2,23 | 2,22 |
| Antes do botão | 1,61 | 1,38 | 2,34 | 1,96 |
| Depois da queda | 1,88 | 1,46 | 2,95 | 2,17 |
| Explosões | 1,93 | 1,45 | 2,84 | 2,02 |

- **As 78 cápsulas ficam:** um quadro a 60 por segundo tem 16,7 ms, então não foi preciso cortar nenhum andar. Em placa mais fraca não foi medido; se pesar, sai primeiro o terceiro andar de trás.
- **Telas mais quadradas:** a conferência é em 16:9. Em 4:3, dois focos do primeiro momento e um do terceiro saem do quadro.
- **Conferência:** 728 testes EditMode e todas as fumaças do perfil passam. `FinalNovo.SmokeTest` falhou na primeira vez porque o batch mede numa janela 4:3; a checagem agora usa sempre 16:9 e passou na repetição (correção só na prova, feita depois dos testes EditMode). A cena não mudou por causa disso.
- **Falta (parte 3):** pacote, vídeo e o dono jogar e ouvir.

## Pacote e vídeo do final novo (entrega 3 da D-ARTE-12, parte 3 de 3), 2026-12-24

Com esta parte a D-ARTE-12 está entregue por inteiro. **Falta o aceite do dono:** jogar com som e responder as 6 perguntas do `LEIA-ME`.

- **Pacote:** `C:\Projects\lastResort-builds\LastResort-teste-final-novo.zip`, com `Teste - final.bat` (começa direto no corredor), `Teste - final (anterior).bat` (para comparar) e `LEIA-ME.txt`. Leva também o jogo normal inteiro.
- **Ninguém ouviu os sons ainda:** todo teste automático roda mudo. O `LEIA-ME` diz isso e pergunta de cada som.
- **Vídeo:** `docs/arte/final/final-novo.mp4` (20 s, sem som): antes do botão, a cena inteira de 14 s, a última memória, o clarão e os créditos. Nos quadros olhados, a esposa fica de joelhos com o braço no lugar, as fileiras aparecem dos dois lados e as explosões também.
- **Conferência no `.exe`:** zip extraído em pasta nova. O final foi até o fim, com o ciclo gravado na pasta de teste. O jogo aberto pelo menu passou por 53 salas dos três setores com o piloto automático, sem erro no log e sem mexer no save do jogador.
- **Código:** só a ferramenta de filmagem mudou (`Scripts/Debug/FinalRun.cs` agora filma até 14,4 s e o clarão). Testes repetidos depois disso: 728 testes EditMode e as fumaças `FinalNovo`, `Etapa4_3`, `Etapa4_3.AtalhoSmokeTest` e `Etapa4_10`, todos passam.
- **`-lr-final-antigo` continua no jogo** até o aceite; removê-lo é tarefa para depois.

## Final novo aceito e final anterior retirado (D-ARTE-12), 2026-12-24

- **Aceite do dono em 2026-12-24:** "Aprovo o final". A D-ARTE-12 está encerrada. O dono aprovou o final como um todo; não respondeu às 6 perguntas do `LEIA-ME` uma a uma nem falou dos sons em separado.
- **O que saiu:** o atalho `-lr-final-antigo` (`TestStart.OldFinal`), que abria o corredor sem as cápsulas em três andares, a condição dele em `FinalShelves.Install` e o teste que só conferia esse argumento. No jogo normal nada muda.
- **Nenhum arquivo foi apagado.** O final anterior era o mesmo corredor com a estante desligada, então não tinha peça só dele: o final novo é montado em cima de `FinalScenery`, e a maquete (`-lr-teste maquete`) roda sobre esse corredor sem a estante, com o piso e a mureta antigos.
- **Continuam valendo:** `-lr-visual-antigo` (corredor cinza, usado por `ProvaArma.Rastro`) e o atalho da maquete.
- **Pacote não refeito:** o `LastResort-teste-final-novo.zip` é de antes desta retirada e ainda traz `Teste - final (anterior).bat`, que funciona nele. O próximo pacote que partir de `pacote-final-novo.py` precisa tirar esse `.bat`: num `.exe` novo ele abriria o final novo.
- **Conferência:** 727 testes EditMode (um a menos, o do argumento retirado), todas as fumaças do perfil, `FinalNovo.SmokeTest` e `ProvaArma.Rastro` passam. O `.exe` não foi refeito nem rodado nesta entrega.

## Sala de teste aceita e as 12 peças que faltavam do setor 1 (D-ARTE-11), 2026-12-24

- **Aceite do dono em 2026-12-24 para a sala de teste** ("Corredor de contêineres"): "gostei, vamos prosseguir." Ele não respondeu às 5 perguntas do `LEIA-ME` uma a uma.
- **Autorização do dono no mesmo dia:** "Pode abrir", para o resto do setor 1, até **US$ 14 somando peças e montagem**. Os setores 2 e 3 seguem não liberados.
- **Entregue:** as 12 peças que faltavam, para o dono aprovar em `docs/arte/modelos/setor1-pecas.jpg`. **Nada entrou na Unity**; a montagem nas salas é a próxima entrega, só depois do aceite.
- **Gasto:** US$ 0,20 (3 imagens de referência). Sobram US$ 13,80 para a montagem.

| Peça | Sala | Bloco L x P x A (m) |
| --- | --- | --- |
| Pilar com nichos; pilar com painel e canos | Porão de carga | 1,2 x 1,2 x 1,6 |
| Contêiner pequeno (2) | Doca | 2 x 2 x 1,2 |
| Caixote comprido | Doca | 4 x 1 x 1 |
| Esteira de carga (2) | Esteira | 7 x 0,8 x 0,8 |
| Pilha de carga | Pilha de carga | 3 x 3 x 2 |
| Base de guindaste (2) | Pátio de guindastes | 1,5 x 1,5 x 2 |
| Câmara fria com gelo (3) | Câmara fria | 1,6 x 1,6 x 1,2 |
| Linha de inspeção | Linha de inspeção | 8 x 0,6 x 0,6 |
| Gaiola de lacres (2) | Depósito de lacres | 2 x 2 x 1,6 |
| Coluna com luz (2) | Antecâmara | 1 x 1 x 2 |
| Barricada (2) | Posto de segurança (chefão 1) | 1,3 x 1,3 x 1,6 |

- **As 12 salas ficam cobertas com as 17 peças:** o Corredor de contêineres já estava pronto e a cápsula inicial recebe só chão, parede e porta, com a base da cápsula de hoje.
- **Parede rasgada em aberto:** a D-ARTE-11 previa uma na sala da cápsula, mas ela não está entre as 17 peças. É uma variação do módulo de parede; fica para decidir na montagem.
- **Caminho trocado:** a pilha de carga, a base de guindaste e a câmara fria iriam pelo Tripo (fal.ai, US$ 1,50), mas o modo automático bloqueou o envio. Não foi contornado: as três foram modeladas por script no Blender, como as outras nove.
- **Conferência:** arquivos exportados reabertos e medidos, 12 de 12 dentro dos limites. A maior sobra para fora do bloco é o volante da câmara fria, 4,4 cm; nenhuma peça fica recuada a ponto de deixar parede invisível. As 12 somam cerca de 17,4 mil triângulos. Vistas de perto e nas posições reais das salas, com a câmera do jogo e a luz da sala de teste, ao lado do contêiner aceito.
- **Não conferido:** nada na Unity, nem custo de quadro. As prévias são do Blender.
- Peças, medidas, posições e modo de importar no `LEIA-ME.md` de `C:\Projects\lastResort-builds\arte\cenario\setor1`.

## Cenário novo nas 12 salas do setor 1, só no atalho de teste (D-ARTE-11), 2026-12-24

- **Aceite do dono em 2026-12-24 para as 12 peças:** "Aprova, mas pq tem isso em todo mapa?", com setas para o monte de ferramentas no chão. A mesma resposta autorizou montar as 12 salas no atalho. O jogo normal segue com o cenário de hoje; a troca e os setores 2 e 3 esperam o dono.
- **Por que o monte se repetia:** só existia um conjunto (mangueira, chave, peças e pano) numa malha única. Virou 12 objetos soltos, e cada sala tem combinação, lugar e giro próprios, ligados ao que ela é: cinta e tábuas no Porão, mangueira e pano no Corredor, papéis e cinta na Doca, peças e chave na Esteira, corrente e luvas no Pátio, gelo e cobertor na Câmara fria, papéis e luvas na Inspeção, lacres no Depósito. Cápsula inicial, Pilha de carga, Antecâmara e Posto de segurança não têm nada no chão. Todos com 11 cm de altura no máximo, junto de paredes e cantos, sem colisão.
- **Salas quase só azuis:** luz âmbar em metade dos focos e nas lâmpadas de parede de seis salas (Doca, Esteira, Pilha de carga, Câmara fria, Linha de inspeção, Antecâmara), e uma peça pintada de ocre em quatro delas (Doca, Pilha de carga, Câmara fria, Antecâmara). O contêiner ocre já aceito não cabe nos blocos dessas salas (6 m contra 2 m) e pôr um a mais exigiria colisão nova; por isso a tinta ocre foi levada às peças que já estão lá.
- **Parede rasgada da cápsula inicial:** feita, como variação do módulo de parede, sem textura nova e sem mudar a colisão.
- **O que não mudou:** colisão, malhas de navegação, entradas, portas, ondas e números de combate. As peças são só visuais, por cima dos blocos de sempre; F2 troca entre os dois cenários em qualquer sala.
- **Validação:** 727 testes EditMode, todas as fumaças do perfil, as três dos chefões, `SalaTeste.SmokeTest` (cápsula ao chefão 1) e `ProvaArma.Rastro` passam. `ArteA1.SmokeTest` falhou de início: o herói do roteiro pegava um cano largado por um Civil e a prova media o cano (34) em vez do punho (16); o defeito era do roteiro, foi corrigido e a exigência de 16 ficou igual. O zip foi extraído em pasta nova: as 12 salas percorridas sem erro, e cada `.bat` abre na sala certa. Chão de luta entre 53 e 128 de 255, com exceções pontuais registradas: um canto da sala 2 chega a 51, dois cantos da arena do chefão a 131 e 137, e o centro da cápsula passa disso por causa do brilho das setas e da porta. Os sons não foram ouvidos (provas mudas) e nenhuma pessoa jogou ainda.
- **Custo de quadro no `.exe`:** 1080p, RX 7900 XTX, sem sincronia vertical, por sala: a mediana foi de 1,26 a 2,09 ms (cenário de hoje) para 1,38 a 2,29 ms (novo), de 0 a 0,3 ms a mais. O pior 1% do novo ficou entre 2,1 e 3,5 ms em 11 salas. Picos de cerca de 30 ms apareceram em oito salas do cenário de hoje e em uma do novo (sala 7); são compatíveis com a espera do Windows já medida antes, mas não foram investigados de novo aqui, e por causa deles o pior 1% não serve para comparar os dois cenários.
- **Gasto:** US$ 0 nesta entrega (tudo por script). Do teto de US$ 14 do setor 1 foram usados US$ 0,20.
- Atalhos `-lr-teste cenario` (setor inteiro) e `-lr-teste cenario-chefao1`; montagem `SalaTeste.Montar` (com `-quit`), tabela das salas em `Editor/SalaTeste_Salas.cs`; prancha em `docs/arte/cenario-setor1/doze-salas.jpg`; pacote `LastResort-teste-setor1.zip`.

## Cenário novo do setor 1 no jogo normal e setas da impressora corrigidas (D-ARTE-11), 2026-12-24

- **Aceite do dono em 2026-12-24:** "Na saída da impressora as setas parecem apontar para o lado errado de resto tudo aprovado." Isso aceita as 12 salas e autoriza o cenário no jogo normal. Setores 2 e 3 seguem não liberados.
- **Causa das setas:** o caminho e a ordem de acender estavam certos (da cápsula para a porta), mas o bico de cada seta do chão estava virado para trás desde a 3.7a, nos dois cenários. Corrigido em `Etapa3_7.BuildArrow` e em `Setor1.unity`. O teste `ObjectiveArrowTests` cobra o bico e a ordem, e falha com a cena antiga. Não há outra seta na sala, só faixas ocre e hachuras de perigo. Antes e depois em `docs/arte/cenario-setor1/setas-antes-e-depois.jpg`.
- **O que liga o cenário:** `SceneryProof` agora vale sempre que o visual antigo não foi pedido, e só no setor 1. Ao entrar no setor 2 ele sai. F2 fica só em `-lr-teste cenario` e `cenario-chefao1`; `-lr-visual-antigo` devolve o visual antigo.
- **O que não mudou:** colisão, malhas, ondas, números de combate, textos e save.
- **Validação:** 728 testes EditMode, todas as fumaças do perfil (com `Etapa4_10`), as três dos chefões, `SalaTeste`, `JogoNormal` (mais recomeço e segunda partida, que agora cobram o cenário certo por setor) e `ProvaArma.Rastro` passam. No `.exe`, de pasta nova, o piloto entrou pelo menu, passou do setor 1 ao 2 e ao 3 sem erro, e os dois `.bat` abriram sem erro. O piloto mata tudo com um golpe: isso não diz nada sobre dificuldade.
- **Custo de quadro:** medido com o Minecraft aberto no PC, por isso os números absolutos não se comparam com os registrados antes (medianas de 2,5 a 4,1 ms nos dois cenários, contra 1,3 a 2,3 ms). Rodados alternados nas mesmas condições, nas salas 1, 4 e 8, o `.exe` da entrega anterior deu medianas de 2,8 a 3,2 ms e este, de 2,9 a 3,3 ms: sem diferença que se destaque da variação entre rodadas. Os picos apareceram nos dois e não foram investigados.
- **Gasto:** US$ 0. Pacote `LastResort-teste-setor1-normal.zip`.

## Sala de teste do setor 2 com o cenário novo (D-ARTE-11), 2026-12-26

**Autorização do dono (2026-12-25):** "Pode abrir", com teto de **US$ 15 para o setor 2 inteiro**. O setor 3 segue não liberado.

- **O que mudou:** só a **Hidroponia A (sala 4 do setor 2)**, no estilo Vizinhança (`docs/arte/conceito/15-setor2-B.jpg`), e só em `-lr-teste cenario2`; F2 alterna com o cenário de hoje. Antes e depois em `docs/arte/cenario-setor2/antes-e-depois.jpg`.
- **O que não mudou:** o jogo normal, o setor 1, o setor 3, colisão, malha de navegação, ondas, números de combate, textos e save. Sem placas, fotos nem nomes.
- **Código:** o kit de cenário passou a ser por setor (`Data/SceneryKit`, `Dados/Resources/CenarioSetor2.asset`); montagem em `Editor/SalaTeste_Setor2.cs` (`SalaTeste.MontarSetor2`, com `-quit`); peças em `Assets/_Project/Arte/Cenario/Setor2`.
- **Cor própria:** o filtro amarelo-esverdeado do setor 2 apagava o cinza do piso e as cores das paredes. O kit traz o seu (`ownGrade`), que vale só com o cenário novo ligado; F2 devolve o do setor.
- **Chão legível:** no `.exe`, médias de 86 a 110 de 255 nos cinco pontos medidos (o cenário de hoje mede de 26 a 59) e extremos de 78 a 128, dentro da faixa de 53 a 128. Nas capturas em batch, um único ponto junto de uma luz chegou a 129.
- **Validação:** 730 testes EditMode; `SalaTeste.SmokeTestSetor2`, `SalaTeste.SmokeTest`, `ProvaArma.Rastro` e as demais fumaças do perfil passam. A `JogoNormal` falhou uma vez no lote ("O jogador nunca pegou o cano do Civil") e passou na repetição, sem mudança no código: é a mesma sorte do piloto já registrada numa entrega anterior; a checagem não foi afrouxada.
- **Custo de quadro no `.exe`:** 1080p, RX 7900 XTX, uma rodada: mediana de 2,35 ms (cenário de hoje) para 2,41 ms (novo). O pior 1% deu 35,46 e 7,24 ms, com picos na primeira medida também na sala do setor 1 usada como comparação (33,76 e 7,29 ms); não foram investigados e, por causa deles, o pior 1% não serve para comparar. Placa mais fraca não foi medida.
- **Gasto:** US$ 0 (tudo por script no Blender). Restam os US$ 15.
- **Pacote:** `C:\Projects\lastResort-builds\LastResort-teste-sala-setor2.zip`, com `Teste - sala setor 2.bat`. Testado de pasta nova: o `.bat` abre direto na sala e a prova muda termina sem erro; no mesmo `.exe`, a prova de uma sala do setor 1 e seis minutos de piloto pelo menu também terminam sem erro.

**O que ainda difere do desenho aprovado:** as plantas são todas do mesmo tipo (repolho verde-amarelado), canecas e sapatos somem de tão pequenos, o tom geral é mais quente que o cinza do desenho e a parte alta das paredes fica escura.

**Ponto em aberto:** quatro salas do setor 2 (Cabines de passagem, Refeitório, Cabines de tripulação e Berçário de mudas) já têm um bloco cinza de brinquedo no chão. Nada foi acrescentado nem tirado; o dono decide se ele continua quando o setor 2 for feito.

**Peças que faltam para o resto do setor 2 (não feitas, não liberadas):**

| Peça | Salas |
|---|---|
| Banco comprido e armário | Eclusa dos anéis, Cabines de passagem |
| Beliche (três tamanhos) | Alojamento das fileiras, Cabines de tripulação |
| Maca | Enfermaria |
| Divisória baixa com cortina (três tamanhos) | Cabines de passagem, Cabines de tripulação |
| Mesa de refeitório e banco | Refeitório |
| Mesa de trabalho pequena | Berçário de mudas, Enfermaria |
| Floreira em dois tamanhos novos e plantas variadas | Estufa, Berçário de mudas |
| Tanque grande e tanque baixo | Anel do reator, Casa de bombas |
| Coluna de bomba | Casa de bombas |
| Canteiro-coluna da arena | Pátio dos anéis |
| Sacola, e canecas e sapatos maiores | várias |

São cerca de 12 peças novas mais variações. **Custo estimado: US$ 0,20 a 0,50** pelo mesmo caminho do setor 1 (12 peças por US$ 0,20, modeladas por script a partir de poucas imagens), com folga até US$ 2 se alguma precisar de serviço de 3D. É estimativa, não medida.

## Cenário novo nas 12 salas do setor 2 (D-ARTE-11), 2026-12-26

**Autorização do dono (2026-12-26):** "Pode fazer", em resposta a "Depois de jogar: posso fazer o setor 2 inteiro nesse estilo?". Ele não comentou a sala de teste nem disse se a jogou. Leitura adotada: as outras 11 salas, só no atalho; o jogo normal espera o aceite das salas. O setor 3 segue não liberado.

- **O que mudou:** as 12 salas do setor 2 têm o cenário Vizinhança em `-lr-teste cenario2`, que agora começa na entrada do setor, e em `-lr-teste cenario-chefao2` (novo, direto na arena); F2 alterna com o cenário de hoje. Prancha em `docs/arte/cenario-setor2/doze-salas.jpg`. Cinco salas ficaram sem nada novo no chão.
- **O que não mudou:** o jogo normal, os setores 1 e 3, colisão, malha de navegação, ondas, números de combate, textos e save. Sem placas, fotos nem nomes.
- **Código:** tabela das salas em `Editor/SalaTeste_Setor2_Salas.cs`, peças e montagem em `Editor/SalaTeste_Setor2.cs` (`SalaTeste.MontarSetor2`, com `-quit`), 29 peças em `Assets/_Project/Arte/Cenario/Setor2`. O filtro de cor do kit foi esfriado: o conjunto estava amarelado demais.
- **Chão legível:** no `.exe`, 60 pontos medidos (cinco por sala), medianas de 70 a 108 e máximo de 126 de 255. Duas exceções abaixo de 53: 19 num ponto da sala de índice 6 que cai em cima de uma cama, não no chão, e um mínimo de 51 num canto da entrada (mediana 88 ali), de causa não conferida.
- **Validação:** 730 testes EditMode; `SalaTeste.SmokeTestSetor2`, `SalaTeste.SmokeTest`, `ProvaArma.Rastro` e as demais fumaças do perfil passam. A `JogoNormal` falhou uma vez ("O jogador nunca pegou o cano do Civil", sorte do piloto já registrada) e passou na repetição, sem mudança no código nem na checagem.
- **Custo de quadro no `.exe`:** 1080p, RX 7900 XTX, uma rodada: medianas de 1,23 a 1,61 ms no cenário de hoje e de 1,14 a 1,71 ms no novo (no máximo 0,19 ms a mais numa sala); pior 1% do novo entre 1,68 e 2,33 ms. O antigo teve picos na primeira medida de duas rodadas (10,13 e 24,47 ms), não investigados. Placa mais fraca não foi medida.
- **Gasto:** US$ 0 (tudo por script no Blender). Restam os US$ 15 do setor 2.
- **Pacote:** `C:\Projects\lastResort-builds\LastResort-teste-setor2.zip`, com `Teste - setor 2.bat` e `Teste - chefao 2 (cenario novo).bat`. Testado de pasta nova: os dois `.bat`, a prova das 12 salas, uma sala do setor 1 e o piloto pelo menu, que passou pelos três setores, terminam sem erro. O piloto não julga se a luta ficou boa.

**Ponto em aberto:** o bloco cinza de brinquedo que já existia em quatro salas (Cabines de passagem, Refeitório, Cabines de tripulação e Berçário de mudas) não foi mexido; o dono decide se fica ou sai.
