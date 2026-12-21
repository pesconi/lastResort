# LastResort: plano de produção

Proposto em 2026-12-15. Estúdio de uma pessoa só: etapas simples, melhor custo/benefício.

## Motor: Unity 6

Unity 6 com URP, projeto 3D, só para PC. Interface, áudio, saves e medição serão feitos neste projeto quando a etapa precisar.

- Custo: o plano Personal é gratuito até US$ 200 mil de receita e financiamento em 12 meses (https://unity.com/en/products/pricing-updates).
- Novo: controle do personagem em vista de cima, combate, IA e navegação dos inimigos, gerador de salas.
- Alternativa descartada: Godot.

## Estilo gráfico: gente pintada sob a sombra

Direção aprovada pelo dono em 2026-12-21 (`docs/arte/direcao.md`; imagens em `docs/arte/conceito/`). Substitui as silhuetas com contorno de neon.

- **3D pintado e não sprites 2D.** Câmera isométrica fixa no combate, um único esqueleto humanoide para o protagonista e todos os inimigos.
- **Inimigos.** Pessoas de verdade, modeladas em estilo pintado. A sombra é um efeito por cima do mesmo modelo: preto que engole a luz, borda que desfia em fumaça, olhos pálidos, sem contorno de neon. O que distingue um tipo do outro continua sendo a forma e o jeito de andar.
- **Um número por personagem, o filtro (1 a 0).** Setor 1, sombra pura; setor 2, linhas de roupa dentro do preto; setor 3, rasgos que mostram a pessoa; na queda do filtro e no segundo ciclo, a pessoa inteira. Não há segundo modelo.
- **Cor como história.** Com o filtro, tudo é frio; o que é humano entra em tom quente. O sangue é preto com filtro e vermelho sem.
- **Cenário.** A base de luz por setor fica; entram materiais e objetos com mais matéria.
- **Memórias.** Ilustrações 2D paradas, quentes, com narração, com os mesmos rostos dos modelos.
- **Produção.** 100% IA com revisão do dono, sem artista contratado; a Steam exige declarar isso na página da loja.

Contraste alto e paleta curta continuam valendo.

## Escopo fechado (teto)

| Item | Quantidade | Nota |
| --- | --- | --- |
| Setores | 3 | Porão, anéis habitacionais, criogenia e núcleo |
| Salas feitas à mão | 12 por setor | Cada tentativa sorteia 8 a 10 delas |
| Tipos de inimigo | 9 | 3 por setor, todos no mesmo esqueleto |
| Versões de elite | 9 | Mesmos modelos, comportamento e números diferentes; só no segundo ciclo |
| Chefões | 3 | Chefe de segurança, colega, comandante |
| Armas | 4 | 2 de perto, 2 de longe |
| Melhorias durante a tentativa | 20 | Escolha de 1 entre 3 ao limpar salas |
| Melhorias permanentes do corpo | 10 | Compradas entre tentativas |
| Melhorias de memória | 10 | Árvore do segundo ciclo |
| Memórias ilustradas | 22 | Cada uma com variante sem filtro |
| Finais | 3 desfechos | Trágico, apertar de olhos abertos, recusa |

Metas de duração, a confirmar jogando: uma tentativa completa em cerca de 30 minutos; primeiro final em 8 a 10 horas.

## Etapas

Uma de cada vez. Só se passa à seguinte quando a atual cumpre o critério. Prazos são estimativas grosseiras.

| Nº | Etapa | O que entrega | Pronta quando | Estimativa |
| --- | --- | --- | --- | --- |
| 0 | Preparar | Projeto Unity novo, git | O projeto abre e roda uma cena vazia | 1 a 2 dias |
| 1 | Combate em cinza | Uma sala sem arte: mover, esquivar, atacar, 2 inimigos, morrer e ser reimpresso | Dá vontade de lutar por 10 minutos seguidos | 1 a 2 semanas |
| 2 | Teste de estilo | A mesma sala com o visual final: luz, silhuetas, uma memória ilustrada, o efeito do filtro falhando | Uma captura de tela parece um jogo que se compraria | 1 semana |
| 3 | Setor 1 completo | Gerador de salas, 3 inimigos, chefão 1, melhorias, memórias 1 a 7, falas da Voz | Outra pessoa joga 1 hora e quer continuar | 4 a 6 semanas. **Aceite parcial (2026-12-16)**: 1 testador, menos de 15 min, nota 7, não pediu para continuar. Ajuste na fatia 3.7, em paralelo à etapa 4 |
| 4 | Setores 2 e 3 | Os outros 6 inimigos, 2 chefões, memórias 8 a 22, cena da esposa, final trágico | O primeiro ciclo se joga do início ao fim | 6 a 8 semanas. **Liberada pelo dono em 2026-12-16** sem esperar mais testes |
| 5 | Segundo ciclo | Visual sem filtro, elites, árvore de memória, falas legendadas, a escolha e a recusa | Os três desfechos funcionam | 3 a 4 semanas |
| 6 | Acabamento | Equilíbrio, som, menus, opções, comando, português e inglês, versão para Steam | Três pessoas terminam o jogo sem ajuda | 3 a 4 semanas |

Total: cerca de 5 a 6 meses de trabalho focado.

### Arte em fatias

Só visual: nenhuma mecânica, número de combate ou conteúdo muda. Uma de cada vez, na ordem; detalhes em `docs/arte/direcao.md`.

| Fatia | O que entrega | Pronta quando |
| --- | --- | --- |
| A0 Conceito e teste de 3D | Análise das IAs, imagens de conceito, teste de personagem 3D fora do jogo | O dono responde a ficha D-ARTE-3 |
| A1 Prova numa sala | Civil armado e protagonista com esqueleto e animação na sala do setor 1, com o efeito de sombra e tecla que liga e desliga o filtro | Testes antigos passam e o dono aprova jogando |
| A2 Animação em todos | Todos os inimigos, chefões e o jogador no esqueleto único, com morte em queda | Fumaças passam, com os mesmos tempos de aviso e golpe |
| A3 Sombras e sangue (4.13) | Sombra final nos três graus, lampejos pelo filtro, manchas no chão e na parede, queda do filtro em onda | O dono aprova no jogo; manchas com teto, sem queda de quadros |
| A4 Elenco | Os 8 tipos de inimigo com corpo, roupa e rosto próprios | Uma captura por setor, com e sem filtro, em que cada tipo se distingue |
| A5 Principais e closes | Esposa, três chefões, protagonista de perto, cena final, cápsulas dos filhos | O dono joga o final e os três chefões |
| A6 Cenário | Materiais e objetos por setor | Uma captura por setor que "parece um jogo que se compraria" |
| Em paralelo | As 22 ilustrações das memórias, com variante sem filtro | O dono aprova uma a uma |

A etapa 1 decide o projeto: história, arte e conteúdo só valem se o combate for bom.

### Etapa 3 em fatias

A etapa 3 é grande demais para uma sessão. Ela foi dividida em fatias. Cada fatia é jogável e tem um critério verificável em batch. O escopo e o teto continuam os da tabela acima. A etapa só fica pronta com o critério dela ("outra pessoa joga 1 hora e quer continuar"), verificado na 3.6.

| Fatia | O que entrega | Pronta quando |
| --- | --- | --- |
| 3.1 Gerador e sequência de salas | Sorteio de 8 a 10 salas de um conjunto feito à mão; a primeira é sempre a cápsula de impressão. Salas ligadas por porta, com perseguidor e atirador, no visual da etapa 2. A reimpressão volta à cápsula. Primeiro lote de salas (as 12 se completam até a 3.5) | Testes EditMode do gerador (mesma semente, mesma sequência; de 8 a 10 salas; cápsula primeiro) e fumaça `Etapa3.SmokeTest` atravessando salas sem erro |
| 3.2 Terceiro inimigo e melhorias | O 3º inimigo do setor 1 (mesmo esqueleto, outra forma e outro andar). Escolha de 1 entre 3 melhorias da tentativa ao limpar sala | Testes dos efeitos das melhorias; a fumaça escolhe uma melhoria e o efeito aparece |
| 3.3 Chefão 1 | Chefe de segurança em traje pesado, com fases, numa sala de chefão ao fim do setor | Testes das fases; a fumaça vence o chefão sem erro |
| 3.4 Memórias 1 a 7 e falas da Voz | Gatilhos da bíblia (primeira reimpressão, avanço, metade do setor, chefão). Voz por evento. Ilustração e narração provisórias | Testes dos gatilhos e da regra de avanço; a fumaça exibe memória e fala |
| 3.5 Loop completo e ajuste | Menu mínimo, progresso salvo (memórias, recordes), tentativa de ponta a ponta, salas restantes, ajuste de dificuldade e duração | Fumaça de uma tentativa completa |
| 3.6 Teste com outra pessoa | Build para Windows e roteiro de observação | Outra pessoa joga 1 hora e quer continuar (aceite do dono) |

### Etapa 4 em fatias

Proposto em 2026-12-16, depois do primeiro teste externo (`docs/teste-3-6-resultado.md`). O dono liberou a etapa 4 em paralelo ao ajuste do setor 1. Cada fatia cabe em uma sessão (1 a 3 dias). O critério de cada uma é verificável em batch: testes EditMode e uma fumaça `EtapaX_Y.SmokeTest`, rodada sem `-quit`. O teto continua o da tabela "Escopo fechado". Nenhuma fatia acrescenta mecânica, inimigo ou sistema fora dele.

Ordem: primeiro o ajuste do setor 1, depois o esqueleto do ciclo inteiro (setores ligados, memórias, final), depois o conteúdo dos setores 2 e 3, e o equilíbrio fino só no fim. Textos, ilustrações e narrações entram provisórios, como na 3.4, e são marcados assim. Nenhuma fatia espera o dono: o que ele fornece substitui o provisório depois.

**Meta de medição** (usada na 3.7b e na 4.10). Uma tentativa vencedora de um setor deve durar de 8 a 12 min de tempo real (hoje: 2 min 47 s). O chefão deve ser a sala com mais mortes do setor ou a segunda com mais. A fonte é `medicao/tentativas.jsonl`. Nenhum número de combate muda sem citar a medida que o justifica.

| Fatia | O que entrega | Pronta quando | O dono fornece |
| --- | --- | --- | --- |
| 3.7a Cápsula e chefão 1 | **Objetivo claro**: na cápsula, a porta tem luz pulsante e uma seta no chão, e a Voz diz uma linha curta mandando ir até a porta. Some quando o jogador chega a ela. **Chefão mais forte**, só com o que já existe: adds (perseguidores e atiradores entram por pontos da arena em ondas, por fase, com limite de vivos), rajada desde a fase 2 e tiro de longe na fase 1 (a arena mantém os 2 blocos de cobertura que já tem). Armadilhas só com aceite (D-4a) | Testes: ondas do chefão por fase, sem passar do limite de vivos, e sem adds depois da morte dele. Fumaça `Etapa3_7.SmokeTest`: o indicador aparece na cápsula e some na porta; nas 3 fases surgem adds e a rajada sai na fase 2; ao matar o chefe, os adds somem e a tela de fim abre | Nada. D-4a (armadilhas) é opcional |
| 3.7d Rajada certa, padrões e armadilhas (pedido do dono depois da 3.7a) | **Aviso = tiro**: o aviso do chefão 1 desenha uma linha por projétil, com a mesma origem e direção. **Padrões** com o projétil existente (leque, anel, linhas cruzadas, cortina com brecha), por fase: leve na 1, denso na 3 (dezenas na tela), sempre com aviso e sempre com brecha; números em `Dados/AjustesPadroesChefe`; teto de projéteis vivos no pool. **Armadilhas** só na sala do chefão 1: placas no chão que avisam (cor e pulso) e depois ferem quem está em cima, em ciclo; números em `Dados/AjustesArmadilhas` | Testes: formações, brecha em todas, densidade crescente, aviso na posição do tiro, ciclo da placa. Fumaça `Etapa3_7d.SmokeTest`: as 3 fases sem erro, todas as formações saem com aviso igual ao tiro e com brecha, o pool não passa do teto, uma placa avisa e depois fere | Jogar o chefão 1 e dizer se a dificuldade está certa |
| 3.7b Duração e pressão (feita; aceita pelo dono em 2026-12-18; meta de 8 min NÃO medida: fica para a 4.10) | **Resumo da medição**: comando de editor que lê um ou mais `tentativas.jsonl` e mostra o tempo por setor e por sala, a taxa de morte por sala e a causa da morte. O relatório passa a registrar também a melhoria escolhida em cada sala. **Pressão**: salas de combate com 2 a 3 ondas, usando os pontos de inimigo que já existem, e +1 inimigo nas salas mais vazias. O sorteio continua com 8 a 10 salas. Cada mudança cita a medida (166,6 s numa vitória, cerca de 18 s por sala; meta de cerca de 60 s por sala) | Testes: o resumo lê um jsonl de exemplo e dá os números certos; ondas (ordem e contagem). Fumaça `Etapa3_7b.SmokeTest`: uma sala com 2 ondas e a porta só abre depois da última. Teste real: o dono vence o setor e o resumo mostra 8 min ou mais (se der menos, a 4.10 ajusta) | Jogar 1 tentativa e mandar o `tentativas.jsonl` (pode andar sem: o critério de batch basta para fechar a fatia) |
| 3.7e Faixas flutuantes (pedido do dono, 2026-12-18) | Remover os dois quadrados de luz que flutuavam nas salas: a faixa de cada pilar passa a ser filha do layout dos pilares, só na Porão de carga | Teste `SectorRoomsTests.PillarStripsFollowTheirPillars`; capturas da primeira sala e da Porão (feita e validada em batch) | Abrir o zip `LastResort-teste-3-7e` e ver que não há quadrados soltos (o aceite da 3.7b passa a ser neste zip) |
| 3.7f Inimigos mais perigosos e Soldador (pedido do dono, 2026-12-19) | Perseguidor 6,5 de velocidade e bote 25; Atirador de tiro único rápido (projétil 22, aviso 0,6 s); Aríete 56 de dano com empurrão 20 e impacto sentido; inimigo novo, o Soldador, só no setor 1 (marca fogo no chão perto do jogador). Números nos assets e nos geradores | Testes dos números, do projétil rápido a 30 fps, do Soldador (ciclo, posição válida, ondas); fumaça `Etapa3_7f.SmokeTest`; capturas; comparação com o piloto automático (feita e validada em batch) | Jogar o setor 1 com o zip `LastResort-teste-3-7f` (e o `Teste - Soldador.bat`): a dificuldade serve? o aviso do fogo é legível? |
| 3.7c Melhorias sentidas (feita e validada em batch; falta o dono jogar) | As 20 melhorias ganham ícone, o número antes e depois na tela de escolha, e um efeito visível no golpe ou na esquiva (cor ou rastro). Os valores delas não mudam aqui: só mudam na 4.10, com a medida de quais são escolhidas e de quanto mudam o tempo por sala | Testes: o texto de antes e depois sai certo para as 20 melhorias. Fumaça `Etapa3_7c.SmokeTest`: a tela mostra antes e depois e o efeito visual liga depois da escolha | Nada |
| 4.1 Ligação entre setores (feita e validada em batch; falta o dono jogar) | Setor vira dado (`SectorDefinition`: salas, inimigos, chefão, memórias, falas). A porta do fim do setor leva ao setor seguinte com vida e melhorias. A morte volta sempre à cápsula do setor 1. Os setores 2 e 3 começam com 3 salas cinza provisórias e um chefão provisório (o do setor 1 renomeado). O save passa para a versão 2, com memórias de 1 a 22, setor mais fundo e recorde de profundidade em todo o ciclo, e lê o save da versão 1 sem perder nada. A memória de "avanço" também abre na porta do setor seguinte, como diz a bíblia. O menu mostra "Memórias X/22" | Testes: gerador com o setor como dado; save v1 → v2; regra de avanço entre setores; memória na porta do setor. Fumaça `Etapa4_1.SmokeTest`: o piloto automático vai do setor 1 ao 3, morre e volta à cápsula do setor 1; o save gravado tem o setor 3 como mais fundo | Nada |
| 4.1b Melhorias permanentes do corpo (D-4b) (FEITA, aguarda o dono jogar) | As 10 melhorias do corpo, compradas entre tentativas com uma moeda ganha ao limpar salas e ao vencer chefões (a regra do mundo "cada corpo novo sai corrigido"): tela de compra na cápsula, números em `Dados/`, aplicadas no começo de toda tentativa junto com as melhorias da tentativa. A moeda e as compras ficam no save da versão 2 da 4.1 (que já reserva o espaço) | Testes: custo e efeito de cada uma das 10, compra recusada sem moeda, compras persistem no save, a morte mantém as compras e zera as melhorias da tentativa. Fumaça `Etapa4_1b.SmokeTest`: ganhar moeda, comprar uma melhoria, morrer e começar a tentativa seguinte já com ela | Aprovar ou trocar as 10 melhorias propostas (opcional) |
| 4.2 Memórias 8 a 22 e Voz dos setores 2 e 3 (FEITA; textos aprovados com dois cortes em 2026-12-19; aguarda o dono jogar; lista em `docs/textos-provisorios.md`) | As 15 memórias com os gatilhos da bíblia: 8 e 15 ao entrar no setor, 12 e 19 na metade do setor, 14 ao vencer o chefão 2 e 9 a 11, 13, 16 a 18 e 20 por avanço. A 21 fica pronta para a 4.3 e a 22 para os créditos. Texto, ilustração e narração provisórios e marcados como tais, sem fato novo além da bíblia. Falas da Voz dos setores 2 e 3, incluindo "interferência do inimigo, não confie" no setor 3. O ruído vira palavras soltas no setor 2 e frases inteiras no setor 3 (texto na faixa da Voz, sem dublagem) | Testes: os gatilhos das 22 memórias, cada uma liberada uma única vez e na ordem de avanço. Fumaça `Etapa4_2.SmokeTest`: entrar no setor 2 abre a 8 e o setor 3 abre a 15; a Voz fala no setor 3 | Textos reais das memórias e da Voz (ou aprovar os provisórios), ilustrações e narração. Pode andar sem ele. Corte nº 1: narração vira só texto |
| 4.3 Cena da esposa e final trágico (FEITA; aguarda o dono jogar o final e os atalhos de teste) | Depois do chefão 3: corredor até o botão; a esposa (sombra que não ataca, fica na frente, faz ruído) toca a memória 21. Passar por ela e apertar o botão: o filtro cai (troca de material e de pós-processamento, como no plano), aparecem o rosto dela e as cápsulas, a Voz diz "missão cumprida", vem a memória 22 e os créditos. O save marca "primeiro ciclo concluído" (a opção de menu "Continuar jogando" é da etapa 5). O jogador não consegue atacar a esposa. Vindos da 4.2: aplicar no jogo os dois cortes de texto aprovados (`docs/textos-provisorios.md`) e tirar o selo só do texto aprovado; esconder a barra de vida e as dicas durante a tela de memória | Testes: sequência do final como máquina de estados pura (não volta, não pula). Fumaça `Etapa4_3.SmokeTest`: vence o chefão provisório do setor 3, a esposa não recebe dano, o botão dispara o final, a 21 e a 22 aparecem, os créditos aparecem e o save fica marcado | Ilustração e texto finais da cena (provisórios até lá). Nomes dos personagens (bíblia: "em aberto") |
| 4.3a HUD (pedido do dono, 2026-12-20; **antes da 4.3b**) (FEITA; aguarda o dono olhar a HUD no jogo: pacote 4-3a) | HUD no desenho aprovado (`docs/hud/proposta-1.png`), visual de visor com painéis escuros de canto cortado: vida com valor exato (atual/máxima), barra em blocos e recarga da esquiva embaixo à esquerda; melhorias da tentativa à esquerda, com ícone e "×n"; chefão em cima (nome, barra com as fases e trecho claro do último dano); setor, salas, chefão e Fragmentos em cima à direita; lugar da arma embaixo à direita; a área da legenda da Voz fica sempre livre. "Salas limpas" e "Mortes" passam para a pausa. No final, a HUD falha e some junto com o filtro. Números e ícones do desenho são de exemplo. O dano mostrado em cada golpe **não entra aqui**: o dono decide depois | Testes dos textos e valores da HUD. Fumaça `Etapa4_3a.SmokeTest`: a HUD mostra vida atual/máxima, as melhorias escolhidas e o chefão, some na memória e no final e não cobre a legenda; capturas conferidas | Olhar a HUD no jogo |
| 4.3c Melhorias com nível, qualidade e pactos (pedido do dono, 2026-12-20; antes da 4.10) (FEITA; aguarda o dono jogar com `Teste - melhorias.bat` do pacote 4-3c: decisões e números em `docs/decisoes.md`, seção 4.3c) | **Níveis**: cada melhoria vai até o nível 3; pegar de novo a mesma sobe de nível (a carta mostra antes → depois; a HUD mostra o nível no "×n"). **Qualidade sorteada** em cada carta: comum, rara (+50% no efeito) ou fraca (−30%), mostrada na carta. **Pactos**: cartas com ganho grande e custo claro (hoje 3; passam a cerca de 10), em torno de 1 em cada 3 ofertas. **Dilema**: em cerca de 1 sala em 6 as 3 cartas são pactos, sem poder pular; o custo nunca mata na hora e há piso de vida máxima. Regras de aparição (no máximo 1 pacto por oferta comum, nunca 2 dilemas seguidos) e todos os números em `Dados/`; sorteio com semente. A medição passa a registrar o que foi oferecido, o escolhido, o nível e a qualidade. Os 20 efeitos atuais mantêm os valores do nível 1 | Testes: sorteio com semente, níveis e teto, qualidade, regras de pacto e dilema, texto antes → depois. Fumaça `Etapa4_3c.SmokeTest`: uma tentativa pega a mesma melhoria 3 vezes (nível 3), recebe um pacto e um dilema, e a medição grava tudo | Jogar e dizer se as escolhas ruins são justas |
| 4.3e Tela de escolha refinada (pedido do dono, 2026-12-20; **antes da 4.3d**; **concluída e validada em batch, aguardando o dono olhar no jogo**) | A tela de escolha de melhoria ganha o desenho aprovado (`docs/hud/escolha-proposta-1.png`), no mesmo visor da HUD: fundo da sala desfocado e escurecido com linhas finas de varredura; cartas de vidro escuro com cantos cortados e borda fina brilhante; cor pela raridade (comum azul-acinzentado, rara ciano, pacto vermelho, dourado reservado às fusões da 4.3d) sempre com o rótulo escrito; nível em três quadradinhos (o que se ganha ao escolher com contorno branco); ícones em linha fina dentro de hexágono com brilho; nome grande, descrição suave e números em destaque; cada número com uma barrinha antes/depois (verde ganho, vermelho custo); pacto dividido em GANHO e CUSTO; prévia discreta do próximo nível; teclas desenhadas; carta selecionada sobe e brilha, com cantos de mira. Animação: as cartas entram uma depois da outra e o número gira do valor antigo para o novo. Vale também para a tela de compra do corpo (`Room/BodyShopScreen`) se couber, para as duas ficarem do mesmo jeito. Textos, valores e ícones do desenho são de exemplo; os do jogo vêm dos dados. Sem lógica nova de sorteio | Testes: posições sem sobreposição (`HudLayout`) em 1280x720, 1920x1080, 2560x1440, 2560x1080 e 3440x1440; textos e barras certos para comum, rara, pacto e dilema. Fumaça `Etapa4_3e.SmokeTest`: as telas abrem, navegam e escolhem como antes; capturas conferidas | Olhar a tela no jogo |
| 4.3d Fusões (pedido do dono, 2026-12-20; depois da 4.3c; **concluída e validada em batch, aguardando o dono jogar**: as 8 fusões, números em `Dados/AjustesFusoes`, lista e porquês em `docs/decisoes.md`; atalho `-lr-teste fusoes`) | Cada melhoria ganha etiquetas (golpe, movimento, esquiva, corpo). Ter duas certas libera uma **fusão** dourada, garantida na oferta seguinte, com **efeito novo** (não só número). 8 fusões, por exemplo: Corrida (depois de esquivar, o próximo golpe causa +50% de dano), Aríete (inimigo empurrado contra a parede leva dano), Armadura (depois de levar golpe, recupera um pouco de vida). Regras e números em `Dados/`; efeitos legíveis na HUD e na tela de escolha. A cura da Armadura muda a dificuldade: a 4.10 reajusta | Testes: regras de desbloqueio e cada efeito. Fumaça `Etapa4_3d.SmokeTest`: pegar as duas melhorias libera a fusão, ela aparece na oferta seguinte e o efeito acontece | Jogar e dizer se dá para sentir as fusões |
| 4.3b Armas (D-4b; **ADIADA pelo dono em 2026-12-20: só depois de uma versão demo para a Steam**) | Troca de arma na cápsula, com as armas montadas no mesmo esqueleto e aviso/leitura própria de cada golpe, números em `Dados/`. São 4 armas, 2 de perto e 2 de longe: o golpe atual mais 3 novas (decidido pelo maestro pelo texto aprovado da D-4b) | Testes: cada arma com seu tempo de golpe, alcance e dano; troca de arma não perde a tentativa. Fumaça `Etapa4_3b.SmokeTest`: equipar cada arma, golpear e acertar um inimigo | Aprovar ou trocar as formas das armas (opcional) |
| 4.4 Inimigos do setor 2 (2) e Civil armado | Decidido pelo dono em 2026-12-19. Três tipos no mesmo esqueleto, com forma e andar próprios e aviso legível em cada golpe, montados em código como o Aríete: **escudeiro** (bloqueia de frente, obriga a flanquear), **corredor** (cai com 1 golpe, vem em bando de 4 ou 5) e **civil armado** (arma improvisada, fraco, hesita antes de atacar). O civil entra nos três setores, ocupando vaga e sem somar ao total: poucos no setor 1 (só nas salas do fim, silhueta pura), mais no 2, muitos no 3. No setor 2 voltam o Atirador e o Soldador; o Perseguidor e o Aríete ficam de fora dele. Contornos e objetos humanos pelo chão, como diz a bíblia | Testes do comportamento de cada um (bloqueio de frente, bando, hesitação) com números em `Dados/`. Fumaça `Etapa4_4.SmokeTest`: cada tipo mostra o aviso, acerta o jogador e morre | Nada |
| 4.5 Salas do setor 2 (12) | Se não couber em 3 dias, vira 4.5a e 4.5b, com 6 salas cada (o mesmo vale para a 4.8). Entrada, 10 salas de combate e a arena do chefão, em anéis habitacionais e hidroponia, com as peças da etapa 2 e outra cor de luz. As salas misturam Escudeiro, Corredor e Civil armado com Atirador e Soldador. Ondas como na 3.7b. **Vindo da 4.4:** objetos humanos pelo chão (contornos de gente caída, pertences) entram aqui, e as salas devem combinar papéis (por exemplo Escudeiro na frente de Atirador) | `SectorRoomsTests` para o setor 2 (12 salas únicas, malha gravada, pontos válidos, chefão por último). Fumaça `Etapa4_5.SmokeTest`: o piloto atravessa o setor 2 sem erro nem aviso de NavMesh | Nada |
| 4.6 Chefão 2 (o colega) (FEITA; aguarda o dono jogar a luta: `Teste - chefao 2.bat` e `Teste - chefao 2 (vida normal).bat` do pacote 4-6) | Duelista ágil do tamanho do jogador (sequência de golpes, avanço, recuo com tiro, esquiva com teto, barreiras "eu seguro aqui" a partir da fase 2), com o nome do protagonista coberto pelo ruído (decisão do dono, 2026-12-20; ver `docs/decisoes.md`). Fases pela vida (reusa `BossPhaseMachine`), golpes com aviso, ondas de adds como no 3.7a. Na troca de fase, "chama pelo nome": texto na faixa, com o nome provisório (reusa `BossPhaseMachine`), golpes com aviso, ondas de adds como no 3.7a. Na troca de fase, "chama pelo nome": texto na faixa, com o nome provisório | Testes das fases e dos golpes. Fumaça `Etapa4_6.SmokeTest`: vence as 3 fases, a memória 14 abre e a porta do setor 3 abre | Nome do protagonista (provisório até lá) e a forma do colega (opcional) |
| 4.7 Inimigo novo do setor 3 (FEITA; aguarda o dono jogar) | Como a 4.4. Decidido pelo dono em 2026-12-19: **guarda pesado de criogenia** (salto com área de queda marcada), com muitos **civis armados** (da 4.4) e a volta do Perseguidor e do Aríete. Lampejos de rosto: troca de material por instantes, como no plano | Como a 4.4. Fumaça `Etapa4_7.SmokeTest` | Como a 4.4 |
| 4.8 Salas do setor 3 (12) (FEITA; aguarda o dono jogar o setor 3: `Teste - setor 3.bat` do pacote 4-8) | Como a 4.5, em criogenia e núcleo, com cápsulas de gente dormindo (peças repetidas) | Como a 4.5. Fumaça `Etapa4_8.SmokeTest` | Nada |
| 4.9 Chefão 3 (o comandante) (FEITA; aguarda o dono jogar: `Teste - chefao 3.bat` do pacote 4-9) | Alto e manco (andar próprio, legível em silhueta), fases pela vida, adds e golpes com aviso. Lampejos do rosto das memórias na luta (troca de material). Ao morrer, abre o corredor da 4.3 | Testes das fases. Fumaça `Etapa4_9.SmokeTest`: vence o comandante e chega à esposa | Nada |
| 4.10 Ciclo de ponta a ponta e ajuste (FEITA em batch; aguarda o dono jogar o ciclo com `Teste - ciclo completo.bat` do pacote 4-10: medida, ajuste e lista de botões em `docs/decisoes.md`, seção 4.10; roteiro em `docs/teste-4-10.md`) | Build para Windows, piloto automático do ciclo inteiro, ajuste dos números com o resumo de medição (meta: 8 a 12 min por setor, cerca de 30 min por ciclo vencido, chefão entre as 2 salas que mais matam), e um teste com 1 ou 2 pessoas | Fumaça `Etapa4_10.SmokeTest`: um ciclo inteiro até os créditos, sem erro. Critério da etapa: "o primeiro ciclo se joga do início ao fim", com aceite do dono num ciclo jogado por ele | Jogar o ciclo e organizar o teste com outra pessoa |
| 4.11 Dano na tela (pedido do dono, 2026-12-21; inspirada no Hades e no Fortnite; **concluída e validada em batch, aguardando o dono olhar no jogo**; ordem das ideias novas: 4.11 → 4.13 sombras e sangue → 4.12 armadura, ver `docs/ideias-pos-4-10.md`) | Número flutuante no ponto do acerto: **dano tomado** (vermelho, sobre o jogador) e **dano causado** (claro, sobre o inimigo), valor exato em inteiro (arredonda para o mais próximo, no mínimo 1), cura em verde; maior para dano alto, dourado para efeito de fusão; sobe e some em 0,6 a 0,9 s com leve desvio e teto de números vivos. **Dois interruptores** (tomado e causado) em Controles, guardados em `opcoes.json`, padrão ligado. O modelo já tem a **camada** (vida ou armadura) com estilo próprio para a armadura da 4.12; hoje só a vida é usada. Nenhum número de combate muda | Testes: arredondamento e mínimo de 1, opção desligada não mostra, tipo e estilo, teto do pool, opções gravadas e lidas. Fumaça `Etapa4_11.SmokeTest`: numa luta o jogador toma e causa dano, saem os números certos e desligar apaga | Olhar no jogo (`Teste - dano na tela.bat`): lê na luta? cobre algo? |

As 4 armas e as 10 melhorias permanentes do corpo entram na etapa 4 em duas fatias (D-4b, decidido em 2026-12-18: A, pelo dono), 4.1b e 4.3b.

Estimativa: 15 fatias (incluindo 4.1b e 4.3b), mais as 3.7d e 3.7e já feitas, de 4 a 6 semanas, dentro das 6 a 8 previstas. Se o prazo apertar, valem as regras de corte abaixo: narração vira texto, salas caem para 8 por setor, setores 2 e 3 se fundem.

## Regras de corte

**Fica de fora:** celular, consolas, multijogador, dublagem com atores, geração procedural de história, mecânicas novas depois da etapa 3.

**Quando parar e repensar:**

- Se a etapa 1 não ficar divertida em 3 semanas, muda-se o modelo de combate antes de fazer qualquer arte.
- Se a etapa 2 não chegar a um visual convincente, testa-se um kit comprado antes de seguir.

**Ordem de corte, se o prazo apertar:**

1. Narração das memórias vira só texto.
2. Salas por setor caem de 12 para 8.
3. Elites caem de 9 para 3, uma por setor.
4. Inglês fica para depois do lançamento.
5. Setores 2 e 3 fundem-se num só, com 2 chefões.

A história, as memórias e os três desfechos não entram na lista de corte.
