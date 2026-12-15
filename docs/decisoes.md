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
