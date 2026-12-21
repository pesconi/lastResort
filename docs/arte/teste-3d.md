# LastResort: teste de personagem 3D feito por IA (entrega A0, parte 3)

Feito em 2026-12-21, no Blender 5.3. **Nenhuma imagem daqui é do jogo.** Personagem do teste: o Civil armado da imagem de conceito 1B.

## Veredito

**Serve com retoque, provado só num macacão e em poses paradas** (de perto, os dedos deformam e o cano atravessa a mão). O modelo do Tripo saiu parecido com o conceito, com número de triângulos de jogo, malha fechada, e dobrou sem rasgar ao andar, golpear e cair. A sombra pode ser um efeito por cima do mesmo corpo, como o dono aprovou. O que ainda não está provado: o efeito e a animação rodando no jogo (é a prova A1), e corpos mais difíceis que um macacão (casaco longo do comandante, armação do Guarda pesado).

![Conceito e modelo](teste-3d/02-conceito-e-modelo.jpg)

![Andar, golpe e queda, com e sem a sombra](teste-3d/05-movimento.gif)

## Os três modelos

![Três modelos](teste-3d/01-tres-modelos.jpg)

| | Tripo H3.5 | Meshy 7.5 | Seed3D 3.0 |
| --- | --- | --- | --- |
| Triângulos | 24.860 | 34.458 | 500.414 |
| Malha | Uma peça, fechada, sem buraco | Uma peça, fechada, sem buraco | Uma peça, fechada, sem buraco |
| Cabelo | Cachos com volume: boa silhueta | Capacete liso com cachos pintados | Cachos com volume, bem detalhados |
| Rosto | Bom de frente; nariz exagerado de perfil | O mais nítido e fiel | Bom, envelhecido |
| Mão | Cinco dedos separados, ponta quadrada | Cinco dedos, mais juntos; veias marcadas demais | A melhor forma |
| Textura | 4K, macia, estilo pintado | 4K, a mais nítida | 4K, com brilho de plástico |
| Ordem | **Escolhido** | Reserva; preferível se o rosto for visto de perto | Só com redução pesada (20 vezes), não testada |

Tripo e Meshy receberam quatro vistas; o Seed3D, só a frente. Escolhi o Tripo porque a sombra vive da silhueta, e nela o cabelo e os dedos contam mais que a nitidez do rosto. Ele já veio na meta de 20 a 25 mil triângulos, então a limpeza foi só soldar pontos repetidos.

## Esqueleto e dobra

![Poses e dobras](teste-3d/03-poses-e-dobras.jpg)

- Esqueleto de 52 ossos feito no Blender por script, com pesos automáticos e no máximo 4 ossos por ponto.
- **A Unity aceitou o esqueleto como Humanoid** (avatar válido), num projeto vazio fora do repositório. Falta testar uma animação de biblioteca nele.
- Ombro, cotovelo, virilha e joelho: sem rasgo nem afinamento visível nas poses testadas.
- Triângulos esticados mais de 3 vezes: no máximo 6 de 24.860 no Tripo e 26 de 34.458 no Meshy.
- **Punho: o ponto fraco.** Na primeira tentativa ele amassou, com o cano na linha do antebraço. Inclinar a pega resolveu. As animações vão precisar de ajuste de mão por arma.
- O cano é uma peça separada, de 228 triângulos, feita em casa e presa à mão por posição. Fica mais liso que o do conceito.
- O rosto não muda de expressão: o Civil tem medo no conceito e cara séria no modelo. A pose carrega o medo; de perto, o retrato pintado resolve.

As poses foram montadas por script, só para testar a malha. Não são as animações finais.

## A sombra se lê no chão escuro?

![Tabela de leitura](teste-3d/04-sombra-no-chao.png)

Brilho do chão medido em capturas do jogo: mediana perto de 22 (de 255), cantos em 5, poças de luz perto de 60. A figura tem cerca de 110 pixels, como no jogo.

| Tratamento | Resultado |
| --- | --- |
| A. Preto puro, como no conceito 2 | Some no canto escuro (só sobra o olho), fraco no chão 15, legível a partir de 25 |
| **B. Preto com um fio de luz fraca só nas bordas viradas para cima** | **Legível nos quatro chãos; continua preto e não fecha contorno** |
| C. B mais névoa clara no chão | Legível, mas parece um holofote embaixo de cada inimigo |
| D. Corpo cinza | Perde a ameaça e se confunde com o chão médio |

**O que fazer:** usar B e manter o chão onde se luta em 25 ou mais. O risco apontado na imagem 2 é real nos cantos. A pessoa revelada também precisa de uma luz fraca própria, senão a roupa apaga no escuro: no teste ela tem essa luz.

A leitura foi julgada em imagem parada e na animação curta, não em combate com oito inimigos. A fumaça é provisória: fios simples, mais duros que os do conceito.

## MPFB, o corpo-base gratuito

Instalado do repositório oficial do Blender, num perfil isolado. Gera na hora um corpo correto (26.756 triângulos), mas é um manequim sem roupa, cabelo nem rosto próprio. Roupa, cabelo e rosto teriam de ser feitos à parte. Fica como reserva se a malha da IA falhar num corpo difícil. Não testei a dobra dele.

## Trabalho por personagem

1. Folha de quatro vistas em pose neutra, com as mãos vazias e a arma à parte (IA de imagem).
2. Modelo no Tripo; se o rosto ou a malha não servir, uma tentativa no Meshy.
3. Medir as juntas e pôr o esqueleto. O script existe, mas as posições das juntas são conferidas por personagem.
4. Olhar ombro, virilha e mãos nas mesmas poses deste teste; acertar a pega da arma.
5. Revisão do dono.

Custo de geração: de US$ 0,50 a 1,70 por personagem, mais as vistas. **Mais trabalho que o Civil, sem teste:** comandante (casaco longo, muleta e aparelho na perna), Guarda pesado (armação rígida), Perseguidor (trança solta) e o soldador (avental e mangueira).

## Gasto e arquivos

Esta parte não gastou API. A A0 inteira ficou entre US$ 3,90 e 5,30, toda no fal.ai: imagens cerca de 1,70, Tripo 0,50, Seed3D cerca de 0,50, Meshy 1,20. A diferença é uma primeira tentativa recusada do Meshy, que não confirmei se foi cobrada.

Modelos, esqueleto (`saida/civil_tripo.fbx`) e scripts: `C:\Projects\lastResort-builds\arte\teste-3d`, fora do repositório.
