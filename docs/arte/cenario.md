# Cenário dos três setores: nota técnica

Conceito de 2026-12-22, **escolhido pelo dono em 2026-12-23** (setor 1: A; setor 2: B; setor 3: A). Só a sala de teste do setor 1 está na Unity, num atalho de teste; o dono a aceitou em 2026-12-24. As outras 12 peças do setor 1 estão prontas fora da Unity (`docs/arte/modelos/setor1-pecas.jpg`), à espera do aceite. Imagens em `docs/arte/conceito/15-setorN-*.jpg`: `A` e `B` são as duas propostas, `pecas` é a folha e `prancha` junta tudo. Originais e scripts em `C:\Projects\lastResort-builds\arte\cenario`.

| Setor | Sala do jogo usada | A | B | Peças desenhadas no jeito da |
|---|---|---|---|---|
| 1 Carga e máquinas | Corredor de contêineres | Doca em serviço | Porão ferido | A |
| 2 Anéis habitacionais e hidroponia | Hidroponia A | Jardim que alimenta todos | Vizinhança | B |
| 3 Criogenia e núcleo | Anel do núcleo | Frio limpo | Coração da máquina | A |

Se o dono escolher a outra proposta de um setor, só a folha desse setor é refeita (cerca de US$ 0,15).

## O que as imagens provam e o que não provam

- Claridade do chão, medida em seis pontos por imagem (0 a 255): de 56 a 135. O ponto de 39 na `setor3-B` cai sobre uma cápsula ou a sombra dela. O mínimo da regra é 25 (`docs/arte/teste-3d.md`).
- As imagens são pintura, não captura: o tamanho dos personagens é aproximado. As medidas que valem são as escritas na folha, tiradas do código.
- A luz do jogo é que decide se o chão fica assim. Só a prova confirma.
- A folha do setor 3 saiu lilás porque a luz violeta entrou na pintura. A textura de verdade deve ser cinza-clara neutra, com o violeta vindo da luz da cena: na sala iluminada o resultado é o da imagem A.
- As folhas dos setores 2 e 3 mostram a porta sem as barras quentes de "fechada". No jogo elas continuam.

## O que não pode mudar no jogo

1. **Colisão e rota.** Cada sala é feita de blocos invisíveis com colisor. As peças (`PropKit.Dress`) são só visuais, sem colisor. Troca-se o visual e ficam os blocos, as 36 malhas de navegação, os pontos de entrada e as portas.
2. **O bloco cheio.** A peça nova preenche o bloco e não passa dele no chão. Se for menor, o jogador esbarra no ar e o tiro para no nada; se for maior, ele entra na peça. Gelo e panos podem passar poucos centímetros, acima da altura do joelho.
3. **Altura.** A mesma de hoje, para não esconder inimigo. A parte dura segue o bloco. Folhas e barra de luz dos canteiros já passam dele no jogo atual: a peça nova não passa da altura que elas têm hoje. Nas pinturas algumas plantas estão mais altas que isso.
4. **Chão de luta.** Liso, sem desenho forte, 25/255 ou mais inclusive nos cantos, com contraste baixo. Há também um máximo, porque o herói é branco: proposta de 130/255 na área de luta, a confirmar na prova (as imagens têm mediana de 80 a 128). Nada vermelho nem laranja vivo no chão ou nos objetos, porque são as cores do aviso de golpe. A única exceção são as barras da porta fechada, que já existem e ficam na parede.
5. **Parede do fundo.** 19,5 m por 6,5 m, sem colisor, em dois lados. Módulo de 3 m por 6,5 m, no passo das costelas atuais; a sobra de 1,5 m vai para os cantos.
6. **Porta.** Conjunto de 3,1 m por 2,95 m, vão de cerca de 2,5 m por 2,6 m. Fechada mostra barras quentes; aberta mostra luz fria no chão. O sinal é igual nos três setores.
7. **Objetos soltos no chão** continuam sem colisão e baixos.
8. **História.** Nada de placa legível nem foto no primeiro ciclo. A cápsula de impressão fica como está. Gente nas cápsulas só como silhueta borrada.

## Quantas peças

| | Setor 1 | Setor 2 | Setor 3 | Total |
|---|---|---|---|---|
| Chão, parede e porta | 3 | 3 | 3 | 9 |
| Objetos com bloco | 11 | 11 | 11 | 33 |
| Conjunto de coisas de chão | 1 | 1 | 1 | 3 |
| Pilares do Porão de carga (fora da folha) | 2 | | | 2 |
| **Total** | **17** | **15** | **15** | **47** |

Os outros tamanhos que as salas usam (beliche, mesa, canteiro, fileira de cápsulas, duto) saem das mesmas peças: repete-se o módulo do meio. Esticar só até cerca de 15%, para não deformar a textura.

## Como virar peça

1. **Textura de chão e parede:** imagem de frente (já existe na folha), corrigida para repetir sem emenda e sem a luz pintada. Relevo e brilho feitos no Blender. No chão do setor 1, tirar a moldura amarela da textura e pôr as faixas só na beira.
2. **Peças retas** (contêiner, caixas, divisórias, banco, mesa, armário, colunas, dutos, paredes, porta; cerca de 27): modelar no Blender por script, na medida exata, usando a textura do setor. Sem custo de API e sem surpresa na medida.
3. **Peças orgânicas ou complicadas** (pilha de carga, guindaste, câmara fria, gaiola, plantas, beliche com pano, tanques, cápsulas, núcleo, coisas de chão; cerca de 20): Tripo H3.5 com 4 vistas; Meshy 7.5 de reserva. Depois, Blender: escalar para o bloco, cortar o que não se vê, reduzir e refazer a textura.
4. **Conferência automática:** script que compara a caixa de cada modelo com a medida do bloco e recusa diferença acima de 5 cm no chão.
5. **Unity:** a peça entra em `PropKit`/`PropKitCryo` no lugar das formas atuais, primeiro só no modo de arte. Peças imóveis marcadas como estáticas; um material por setor sempre que der.

## Orçamento de desempenho (proposta, a confirmar na prova)

| Item | Teto |
|---|---|
| Objeto pequeno / médio / grande | 1.500 / 4.000 / 8.000 triângulos |
| Módulo de parede (cerca de 13 por sala) | 1.500 |
| Sala inteira, com paredes | 120 mil triângulos |
| Textura por setor | 1 conjunto de 4096 para parede e peças retas, 1 de 2048 para o chão |
| Textura por peça de IA | 1024; 2048 só no núcleo e nas cápsulas |
| Luz com sombra | nenhuma a mais que hoje |

Os personagens já têm teto próprio de 300 mil triângulos. A câmera mostra uma pessoa com cerca de 115 pixels: detalhe menor que 3 cm não aparece e não deve ser modelado.

## Tempo e custo (estimativa)

| Fase | API | Tempo de sessão |
|---|---|---|
| Prova: uma sala do setor 1 e um canteiro | US$ 3 a 6 | 3 a 4 horas |
| Resto do setor 1 | US$ 7 a 14 | 3 a 5 horas |
| Resto do setor 2 | US$ 7 a 15 | 3 a 5 horas |
| Setor 3 | US$ 7 a 14 | 3 a 5 horas |
| **Total** | **US$ 24 a 49** | **12 a 19 horas** |

Conta da API: cerca de 20 peças, 4 vistas cada (US$ 0,06 a 0,09 por imagem), Tripo de US$ 0,30 a 0,75, e em média duas tentativas por peça; mais texturas e folga. O tempo é das sessões do Claude, não de pessoa, e é inferência: os chefões 1 e 2, com esqueleto e movimentos, saíram em 40 a 80 minutos cada pelo horário dos commits; o cenário não tem animação, mas tem mais peças. Não inclui as rodadas de aceite do dono.

O conceito custou US$ 1,49 em imagens.

## A prova: Corredor de contêineres, setor 1

É a sala mais simples: dois contêineres iguais, paredes, porta e chão. Por ser fácil, ela sozinha não mostra o que pode dar errado depois; por isso a prova leva também uma peça difícil e um chão claro.

- **Fazer:** textura de chão, módulo de parede, porta (aberta e fechada), contêiner em duas cores (azul e ocre) e um conjunto de coisas de chão. São 5 peças. Mais o canteiro longo do setor 2 (plantas são o caso difícil para a IA), posto num canto só para a foto. São 6. O conjunto de chão e o canteiro passam pelo Tripo; o contêiner é feito dos dois jeitos (Blender e Tripo) para comparar.
- **Chão claro:** uma captura a mais com o chão na claridade do setor 3, para ver se o herói branco ainda se destaca.
- **Onde:** só no modo de arte, numa sala. O jogo normal fica igual.
- **Passa se:**
  1. o chão mede 25/255 ou mais no centro e nos quatro cantos, no máximo 130 na área de luta, e o herói se destaca também no chão claro;
  2. sombras, herói e aviso vermelho se leem numa captura reduzida para o tamanho de um celular;
  3. blocos e malha de navegação são idênticos aos de antes (comparação por script) e o piloto automático termina a sala;
  4. o quadro não custa mais que 1 ms a mais que hoje no `.exe`;
  5. o dono olha e diz que parece um jogo que ele compraria.
- **Se falhar:** no visual, muda-se textura e luz antes de fazer mais peças; no custo, cortam-se triângulos e texturas. As outras 41 peças só começam depois do aceite.

## Fora desta conta

- O segundo ciclo da história (setores vistos sem o filtro, com placas legíveis e fotos). As mesmas peças servem, com outra textura e objetos a mais.
- As placas do chão do chefão 1, as barreiras do chefão 2 e o corredor final.
