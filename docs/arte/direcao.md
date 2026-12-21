# LastResort: direção de arte (proposta)

Escrita em 2026-12-21, a pedido do dono: "inimigos e protagonista são low poly, temos recurso financeiro e do PC pra fazer algo bem melhor [...] temos decisões de história que necessitam de um detalhamento visual bom (saindo filtro e tornando inimigos humanos)".

É uma **proposta**. Nada no jogo, em `docs/plano.md` ou no escopo muda antes da resposta do dono às duas fichas em `docs/decisoes.md` (direção de arte e teto de gasto). Preços e licenças foram lidos nas páginas oficiais em 2026-12-21; o que não deu para confirmar está marcado.

## Resumo em dez linhas

1. A câmera de jogo mostra cada personagem com cerca de **115 px de altura e 22 px de cabeça** em 1080p. Nessa distância, rosto e pele não existem; o que se lê é silhueta, pose, roupa, cabelo e movimento.
2. A história precisa de rosto em poucos momentos, todos previsíveis: os chefões, os lampejos do setor 3, a esposa, a queda do filtro, as cápsulas dos filhos e as memórias.
3. Hoje não há personagem: o protagonista é uma pílula, os inimigos são bonecos de cápsulas pretas, o rosto é um disco de 96 pixels desenhado por código, as memórias são um borrão laranja. O cenário, a luz por setor e a HUD já estão bons.
4. Não existe esqueleto nem animação: o "esqueleto único" do plano nunca foi feito. Não há golpe, esquiva nem morte em forma de pose. Trocar os modelos significa criar essa camada do zero.
5. **Direção recomendada: "Gente pintada sob a sombra"**. Modela-se a pessoa de verdade (estilizada, pintada, proporção levemente heroica) e a sombra passa a ser um efeito por cima dela, controlado por um único número. Sombra, lampejo, queda do filtro e segundo ciclo saem do mesmo modelo.
6. O rosto aparece onde a câmera consegue mostrá-lo: aproximação da câmera em momentos marcados e retratos pintados na faixa de fala, além das memórias.
7. As "sombras sinistras com sangue" (ideia 3 do dono) cabem inteiras: são a aparência do filtro. A mancha escura no chão é a mesma que fica vermelha quando o filtro cai.
8. Primeiro passo sem gasto grande: imagens de conceito (até US$ 50) e uma prova feita em casa, com um inimigo e o protagonista na sala do setor 1, com e sem filtro.
9. Três níveis de orçamento (estimativas): mínimo US$ 300 a 800; recomendado US$ 8 a 16 mil; alto US$ 30 a 60 mil. As 22 ilustrações das memórias ficam à parte (US$ 3 a 9 mil, estimativa sem fonte).
10. O que muda no plano: a frase "sem filtro é troca de material, não arte nova" continua valendo como mecanismo, mas a arte da pessoa precisa ser feita agora, uma vez. A etapa 5 fica mais barata; entra um bloco de arte antes dela.

Imagens desta análise (montagens sobre capturas reais, não são proposta de visual):

- `docs/arte/diagnostico-01-escala.png`: quanto a câmera de jogo mostra de um personagem.
- `docs/arte/diagnostico-02-rostos.png`: os quatro pontos em que a história pede gente e o jogo mostra bonecos.
- `docs/arte/diagnostico-03-camera.png`: a mesma cena com a câmera 1,5 vez mais perto (simulação por recorte).

## 1. O que a história exige do visual

Medida que orienta tudo (câmera ortográfica, tamanho 8, inclinação de 30°, fixa): em 1080p um personagem de 2 m ocupa cerca de 115 px e a cabeça cerca de 22 px. Em 1440p, 160 e 30. Em 4K, 240 e 45. Um rosto precisa de pelo menos 60 a 80 px de cabeça para ter expressão.

| Momento | O que o jogador precisa sentir | O que tem de se ver | Rosto e pele importam? |
| --- | --- | --- | --- |
| Setor 1, sombras puras | "Isso não é gente" | Vulto preto que engole a luz, borda que desfia, olhos apagados; diferença entre tipos só por forma e jeito de andar | Não. Mas o **movimento** já tem de ser humano (medo, hesitação do civil), para que mais tarde faça sentido |
| Setor 2, contornos | Dúvida | Dentro do vulto aparecem linhas: dobra de roupa, alça, ferramenta. Objetos humanos no chão em cor quente | Não. Importam roupa e objetos |
| Setor 3, lampejos | "Eu vi uma pessoa" | Por 0,2 a 0,4 s o filtro rasga num pedaço do corpo e mostra cor de pele, cabelo e tecido, em tom quente | Em parte. A 22 px o que se percebe é cor de pele e cabelo, não feição. O lampejo tem de pegar ombro e cabeça inteiros, não só o rosto |
| Chefão 1 | Um monstro | Traje pesado que só parece monstro | Não, até a memória 7 e o segundo ciclo |
| Chefão 2, o colega | Alguém do tamanho dele, que o chama pelo nome | Corpo ágil, casaco; gesto de quem fala | Sim, na entrada da luta e ao morrer (câmera perto ou retrato) |
| Chefão 3, o comandante | O rosto das memórias vindo no meio da luta | Alto, manco (já funciona em silhueta); lampejos mostram o mesmo homem das memórias 3, 9 e 16 | **Sim, indispensável.** O rosto dele tem de ser o mesmo na ilustração das memórias e no modelo |
| A esposa (ciclo 1) | Uma sombra que não ataca e parece implorar | Gesto: mãos abertas, corpo curvado, tremor. É animação, não detalhe | Não ainda. A animação dela é única e não pode ser de biblioteca genérica |
| A queda do filtro | O golpe do jogo: "eram pessoas, e essa é ela" | O vulto dela se desfaz e fica uma mulher chorando; as sombras caídas viram corpos; as manchas escuras viram sangue; a luz esquenta | **Sim, é o ponto mais alto.** Pede câmera perto e o melhor rosto do jogo |
| As cápsulas | Milhares dormindo; duas são os filhos | Com filtro: vultos atrás do vidro. Sem filtro: pessoas, e duas crianças | Sim nas duas cápsulas dos filhos (câmera perto no final); nas fileiras basta corpo e roupa |
| As memórias (22) | A vida que ele perdeu | Ilustração quente, de gente; o rosto dele nunca aparece | **Sim.** É o lugar barato para ter rosto de qualidade. Hoje é um borrão |
| O protagonista | Um corpo humano fabricado | Proporção humana, traje, algo de "impresso" (pele lisa demais, costuras, sem marcas) | Pouco: é visto de cima e de costas o jogo inteiro. Vale deixá-lo de capacete ou sem rosto visível até o fim (decisão do dono, mais tarde) |
| Segundo ciclo inteiro | "Agora eu sei o que estou fazendo" | Todos os inimigos como pessoas, por horas: roupa por função e setor, cabelo e pele variados, armas improvisadas, fala legendada. Cenário com placas, fotos, brinquedos | Sim em volume: não pode parecer um exército de clones. A variedade vem de cabeça, cabelo, pele e roupa trocáveis, não de modelos únicos |

Três consequências:

- **O detalhe humano fino só rende em quatro lugares**: câmera perto (momentos marcados), retrato na faixa de fala, memórias e tela de reimpressão na cápsula. Gastar em poros e rugas para a câmera de jogo é dinheiro que não aparece.
- **Na câmera de jogo, "humano" é leitura de corpo**: proporção certa, roupa com cor e recorte, cabelo, mãos, e principalmente animação. Um boneco bem animado parece gente; um modelo realista parado não.
- **O mesmo personagem precisa existir nos dois estados desde o começo.** Se a sombra for um modelo e o humano outro, a queda do filtro vira um corte seco e os lampejos viram troca de boneco, como hoje.

Três pontos de história que o visual humano obriga a encarar (não são fichas agora; vêm junto com o elenco):

- O **Corredor** tem 1,2 m e cai com um golpe. Sem filtro, uma pessoa de 1,2 m é uma criança. Sugestão: adultos e adolescentes magros correndo muito abaixados, com cerca de 1,5 m em pose.
- O **Guarda pesado** tem 2,9 m e o **comandante** 2,7 m. Sem filtro, precisam de justificativa: o Guarda dentro de uma armação de carga de criogenia; o comandante com cerca de 2 m. Sugestão: o filtro **aumenta e deforma** os vultos (a sombra é maior que a pessoa), e eles encolhem para o tamanho humano quando ele cai. Fica bonito e explica os tamanhos; as áreas de acerto do combate não mudam.
- O **rosto do protagonista**: a bíblia diz que ele nunca aparece nas memórias. Mostrá-lo ou não no jogo é escolha do dono.

## 2. Diagnóstico do visual atual

A partir das capturas em `C:\Projects\lastResort-builds\capturas-*` e do código.

O que já funciona e deve ficar:

- **Luz e cor por setor**: azul frio no porão, verde e âmbar nos anéis, violeta e vermelho na criogenia. Cada setor se reconhece numa olhada. A regra "frio com filtro, quente quando é humano" está clara e é boa.
- **Leitura de combate**: avisos no chão, números de dano, HUD de visor. É limpo e se lê no meio da luta.
- **Silhuetas por tipo**: o Escudeiro, o Guarda e o comandante com a muleta se distinguem pela forma. A ideia de distinguir por forma e andar está certa.
- **A queda do filtro como troca de luz** (frio para quente, neblina dourada) funciona como clima.

O que não se sustenta:

- **Não há personagens.** O protagonista é uma pílula branca com um visor, sem braços nem pernas, sem pose de golpe nem de esquiva. Os inimigos são bonecos de palito feitos de cápsulas. Morrem sumindo em 0,6 s. Parece um protótipo, e é: o combate em cinza nunca recebeu corpo.
- **A sombra não é sinistra.** Contorno de neon e ponto de luz no olho dão um ar de boneco luminoso, simpático. Não mete medo nem parece uma raça invasora.
- **O rosto é um emoji.** O lampejo do setor 3 troca a cabeça por um disco bege com dois pontos; a esposa, no momento mais forte da história, é uma cabeça-ovo laranja com um traço de lágrima. Hoje esses dois momentos tiram a força da história em vez de dar.
- **As cápsulas** mostram a mesma figura de pino, deitada. Com filtro isso serve; sem filtro (as dos filhos, no final) vira um pino amarelo num tubo.
- **As memórias** são um borrão laranja com o selo de provisório.
- **Os cenários** são bons de luz e pobres de matéria: chão de placas iguais, caixas lisas, paredes de painel. Aguentam bem enquanto tudo é escuro; no segundo ciclo, com luz quente e tudo à vista, vão parecer vazios.
- **A câmera** nunca chega perto. Os closes das capturas (tamanho 3,2) só existem nas rotinas do editor.

Conclusão: o problema não é "low poly". É que falta o personagem inteiro (corpo, animação, rosto) e que o desenho atual trata sombra e humano como duas coisas, trocadas por um interruptor. A parte de ambiente está mais perto do final do que a de personagem.

## 3. Três direções

Em todas, o cenário mantém a base atual (luz por setor, neon, escuridão) e recebe uma passada de material e objetos.

### A. "Vultos" (sem rosto, sempre)

A pessoa nunca ganha feições. Com filtro é um vulto de tinta e fumaça; sem filtro é uma figura lisa, de roupa e cor, com cabeça sem rosto.

- **Referências**: INSIDE e LIMBO (corpo e gesto contam tudo), Ashen (personagens sem rosto por estilo), Othercide (preto, branco e vermelho), Somerville.
- **Na câmera de jogo**: muito bom. Limpo, forte, barato.
- **Na aproximação**: fraco de propósito. A esposa chora com o corpo, não com o rosto.
- **Sombra e humano**: quase iguais; o que muda é cor e fumaça. A transição é sutil.
- **Produção**: dá para fazer em casa no Blender, com um corpo-base gratuito, sem artista.
- **Riscos**: a revelação do final perde impacto ("continuam bonecos", risco alto, é justamente o que o dono quer evitar); as memórias com rosto destoariam do jogo sem rosto.

### B. "Gente pintada sob a sombra" (recomendada)

Modela-se a pessoa de verdade, em estilo pintado: proporção um pouco heroica (cabeça e mãos levemente maiores, para ler de longe), formas simples, textura pintada à mão, sem realismo de pele. A sombra é um efeito que cobre esse mesmo modelo.

- **Referências**: Hades e Hades II (personagem 3D pintado que se lê a 150 px, com o rosto entregue em retrato na fala), Curse of the Dead Gods (escuridão e luz como regra de jogo), Ruiner (corpo a corpo de cima, neon, retrato no canto), Arcane (pintura sobre 3D nos closes), Disco Elysium (retrato pintado carregando a pessoa que o cenário isométrico não mostra).
- **Na câmera de jogo**: silhueta de gente, roupa por função e por setor, cabelo e pele variados, animação de verdade (golpe, esquiva, medo, queda). É onde se ganha mais.
- **Na aproximação**: o modelo aguenta ser visto com 400 a 600 px de altura, com rosto pintado e expressão simples. O rosto fino vem em **retrato pintado** na faixa de fala e nas memórias, feitos pelo mesmo artista da folha de personagem, para o comandante do jogo ser o comandante da memória.
- **Sombra e humano**: é o centro desta direção, descrito abaixo.
- **Produção**: um corpo-base com esqueleto humanoide padrão, roupas e cabeças trocáveis, cinco personagens com cabeça própria. Um artista de personagem por contrato, ou feito em casa com resultado mais simples.
- **Riscos**: depende de achar um bom artista (médio; mitiga-se contratando por marcos, começando por um personagem); o estilo pintado pede coerência entre modelo, retrato e memória (médio; uma folha de estilo aprovada antes resolve); mais trabalho de código que a A (certo, mas é o mesmo da C).

### C. "Realismo"

Pessoas realistas, de gerador de humanos, com pele e tecido físicos.

- **Referências**: Alien: Dark Descent, Diablo IV, The Ascent, Lost Ark.
- **Na câmera de jogo**: quase não se nota a diferença para a B a 115 px. Realismo sem contraste de forma lê pior de longe.
- **Na aproximação**: o melhor rosto possível, se a animação facial acompanhar. Se não acompanhar, cai no "vale da estranheza": rosto realista parado é pior que rosto pintado.
- **Sombra e humano**: funciona igual à B.
- **Produção**: MetaHuman (grátis até US$ 1 milhão por ano e liberado para outros motores, mas criado dentro do Unreal e pesado) ou Character Creator 5 (US$ 299, com licença por item para elenco). Pede captura de movimento e de rosto para não parecer manequim.
- **Riscos**: destoa do cenário de neon e das memórias ilustradas (alto); custo e manutenção fora do tamanho de um estúdio de uma pessoa (alto); cada animação fraca aparece mais (alto).

### Comparação

| | A. Vultos | B. Gente pintada | C. Realismo |
| --- | --- | --- | --- |
| Câmera de jogo | Muito bom | Muito bom | Bom |
| Revelação do final | Fraca | Forte | Forte, se a animação facial for boa |
| Segundo ciclo (horas de gente na tela) | Monótono | Bom, com variedade por peças | Bom, caro |
| Combina com cenário e memórias | Sim | Sim | Pouco |
| Custo de personagens (estimativa) | US$ 0 a 800 | US$ 300 a 16 mil, conforme o nível | US$ 15 mil ou mais |
| Risco de ficar com cara de protótipo | Alto | Baixo | Médio (vale da estranheza) |

**Recomendação: B.** É a única que entrega o que o dono pediu (inimigos que viram gente de forma convincente) no lugar em que a câmera mostra, e põe o rosto onde ele cabe. A C gasta muito num detalhe que a câmera de jogo não exibe. A A é a mais barata, mas esvazia o final.

### O ponto central: o mesmo personagem como sombra e como humano

Na direção B (e na C), cada personagem é **um modelo humano só**, com um número de 0 a 1 chamado aqui de **filtro**:

- **Filtro 1 (sombra)**: o corpo fica preto fosco e não recebe luz; a borda desfia em fiapos de fumaça que ficam para trás no movimento; o vulto é um pouco maior e mais esticado que a pessoa; os olhos são dois pontos pálidos; nada de contorno de neon. É a "sombra sinistra" pedida pelo dono (a referência dele: o Sentinela da Marvel tomado pelo lado sombrio).
- **Filtro 0 (humano)**: o modelo como ele é.
- **Entre 0 e 1**: um ruído decide, ponto a ponto, onde a sombra ainda cobre. A borda entre os dois acende em tom quente.

Com esse único controle:

| Momento | Como se faz |
| --- | --- |
| Setor 1 | Filtro 1 em todos |
| Setor 2 | Filtro perto de 0,85: dentro do preto aparecem linhas de dobra e de equipamento |
| Lampejos do setor 3 | O filtro de um inimigo abre um rasgo por 0,2 a 0,4 s em cabeça e ombro e volta. É o próprio modelo aparecendo, não uma troca de cabeça |
| Lampejos do comandante | O mesmo, com a câmera um pouco mais perto: o rosto é o das memórias |
| A queda do filtro | O filtro de tudo vai de 1 a 0 numa onda que parte do botão: a esposa primeiro, depois os corpos, as cápsulas, as manchas do chão |
| Segundo ciclo | Filtro 0 desde a cápsula |

O sangue da ideia 3 segue a mesma regra: a gota e a mancha são sempre as mesmas, e a **cor** delas lê o filtro. Preta com filtro, vermelha sem. No final, as manchas que o jogador deixou pela sala mudam de cor diante dele.

A armadura (ideia 2) também: com filtro, é uma casca dura e brilhante sobre o vulto, que racha e cai; sem filtro, são as placas e coletes de verdade.

## 4. Caminho de produção da direção B

### O que tem de existir

| Peça | Quantidade | Nota |
| --- | --- | --- |
| Corpo-base com esqueleto humanoide padrão da Unity | 2 (homem, mulher) | Um esqueleto para todos, como o plano já dizia |
| Roupas por função e setor | cerca de 6 | Carga (setor 1), segurança, civil recém-acordado, hidroponia e alojamento (setor 2), criogenia (setor 3), comando |
| Equipamento | cerca de 10 | Escudo, maçarico, arma, armas improvisadas, armação pesada, tanque de criogenia, tala e muleta |
| Cabeças e cabelos trocáveis | 10 a 12 | Variedade do segundo ciclo |
| Personagens com cabeça própria | 5 | Protagonista, esposa, chefe de segurança, colega, comandante |
| Dormentes das cápsulas | 4 a 6, com 2 crianças | Parados; os dois filhos com cuidado |
| Animações | cerca de 40 clipes | Andar, correr, golpes, avisos, tomar golpe, cair, esquivar, por família de inimigo; mais as únicas (manco, esposa, medo do civil) |
| Retratos pintados (opcional, pede ok) | 5 a 11 | Para a faixa de fala |
| Ilustrações das memórias | 22, cada uma com variante sem filtro | Já estavam no escopo |

### Como obter os modelos

| Caminho | Para quê serve | Preço e licença (2026-12-21) | Avaliação |
| --- | --- | --- | --- |
| **Artista de personagem por contrato** | Corpo-base, roupas, cabeças e os 5 principais, no estilo aprovado | Estimativa de mercado: folha de personagem US$ 300 a 2.000; modelo estilizado pronto para jogo US$ 300 a 1.500 (médio) e US$ 1.500 a 5.000 (principal). Fontes: [Pixune](https://pixune.com/blog/how-much-does-a-character-design-cost), [RocketBrush](https://rocketbrush.com/blog/character-concept-art-cost-a-full-guide), [Fiverr](https://www.fiverr.com/resources/guides/costs/3d-artist). São blogs de fornecedores, não pesquisa neutra | **O que mais muda o resultado.** Contrato tem de dar ao estúdio todos os direitos de uso comercial e proibir o uso de IA sem aviso |
| **Feito em casa no Blender** (MPFB, gerador de humanos gratuito) | Corpo-base correto, roupas simples | Gratuito. Malha, formas e peles do MPFB em CC0 (domínio público); [pode vender os modelos](https://static.makehumancommunity.org/mpfb/faq/can_i_sell_models.html). Blender 5.3 instalado no PC | Serve para a prova e para o nível mínimo. Rostos e roupas ficam genéricos |
| **Mixamo** (Adobe) | Esqueleto automático e animações | Gratuito, [uso comercial em jogos permitido](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) | Usar. Só não se pode redistribuir os arquivos soltos |
| **Kits da Unity Asset Store** | Animações de combate; peças de cenário | [Licença da loja](https://unity.com/legal/as-terms): uso em jogo comercial liberado, proibido redistribuir solto. Pacote de animações de RPG da Explosive: € 110,40. Kits Synty de ficção científica: € 46 a 138, com termos próprios da Synty a ler antes | Animações sim. Personagens de kit não: têm estilo próprio (boneco de blocos) e a cara de "jogo de asset pronto" |
| **Character Creator 5** | Gerar humanos com roupa | US$ 299 ([preço](https://www.reallusion.com/plan-and-pricing/individual/perpetual?product=cc)). Atenção: a [licença padrão do conteúdo](https://www.reallusion.com/license/content.html) cobre um personagem por jogo; elenco pede licença estendida por item | Só para a direção C. O custo real fica no conteúdo |
| **MetaHuman** | Humanos realistas | Grátis abaixo de US$ 1 milhão por ano e [liberado para qualquer motor](https://www.metahuman.com/license); cria-se dentro do Unreal | Só para a direção C |
| **Daz 3D** | Humanos e roupas | Uso em jogo exige [licença interativa por item](https://www.daz3d.com/interactive-license-info) (US$ 50 no item conferido) | Não recomendado: caro por peça e pesado |
| **3D gerado por IA** (Meshy, Tripo, Rodin) | Objetos de cenário (caixas, máquinas, brinquedos, placas) | [Meshy Pro](https://www.meshy.ai/pricing) € 19 por mês; [Tripo Pro](https://www.tripo3d.ai/pricing) US$ 20 por mês; os planos grátis não servem (Tripo: não comercial; Meshy: licença com crédito obrigatório e modelo público). [Rodin Creator](https://hyper3d.ai/subscribe) US$ 30 por mês | Para objetos, sim. **Para personagens, não**: a malha não dobra bem com esqueleto e o rosto sai instável. Tudo o que for para o jogo entra na declaração de IA da Steam |
| **3D por IA rodando no PC** (Hunyuan3D, TRELLIS) | O mesmo, sem mensalidade | Hunyuan3D 2.1: [licença](https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1/blob/main/LICENSE) permite uso comercial, mas exclui União Europeia, Reino Unido e Coreia do Sul. TRELLIS.2: [código em MIT](https://github.com/microsoft/TRELLIS.2), pede placa NVIDIA de 24 GB | **Não contar com isso na placa AMD.** Só há adaptações da comunidade, sem caminho oficial no Windows. E a exclusão de território do Hunyuan3D é um risco para um jogo vendido na Europa. Usar serviço na nuvem |

Placa do dono (AMD Radeon RX 7900 XTX, sem CUDA): o Blender renderiza nela pelo [HIP](https://docs.blender.org/manual/en/latest/render/cycles/gpu_rendering.html); a Unity não depende de NVIDIA; as ferramentas de IA locais são o único ponto fraco, resolvido com serviço na nuvem. Suporte do Cascadeur e do Character Creator a AMD: não confirmado.

### Animações

- **Base**: Mixamo (grátis) mais um pacote de combate comprado (cerca de € 110). O esqueleto humanoide da Unity reaproveita qualquer clipe em qualquer personagem.
- **Regra que protege o combate aceito**: os tempos de aviso, golpe e recuperação vivem nos dados (`Assets/_Project/Dados`). O clipe é esticado ou encurtado para caber no tempo do dado, nunca o contrário. Nenhum número de combate muda.
- **Únicas** (não existem em biblioteca do jeito certo): o manco do comandante, a esposa implorando, o civil que hesita, o corpo se formando na cápsula. Caminhos: [Cascadeur Indie](https://cascadeur.com/plans) (US$ 96 por ano, válido abaixo de US$ 100 mil de receita anual) para fazer em casa; captura por vídeo ([Rokoko Vision](https://www.rokoko.com/pricing), de grátis a US$ 12 por mês; [Move One](https://docs.move.ai/knowledge/move-one-pricing), a partir de US$ 18 por mês), gravando o próprio dono ou alguém fazendo o gesto; ou um animador por contrato.
- **Rosto**: nada de animação facial em tempo real. Duas ou três expressões por cabeça principal (neutra, dor, choro), trocadas por forma pronta do modelo. O resto fica com retrato e ilustração.

### Roupa por facção e setor

A roupa é a principal leitura na câmera de jogo sem filtro, e conta a história do desgaste da tripulação:

- **Setor 1**: macacões de carga, coletes de segurança. Gente de serviço, equipada.
- **Setor 2**: roupa de alojamento e de estufa, aventais, escudos improvisados de porta. Menos equipamento.
- **Setor 3**: técnicos de criogenia e, cada vez mais, civis recém-acordados de roupa de dormir térmica, descalços, com o que acharam na mão. É a imagem mais dura do jogo e custa pouco: uma roupa.
- Cor: quente e apagada, para se destacar do cenário frio e não brigar com os avisos (laranja e vermelho ficam reservados ao perigo).

### Cenários

A base fica. Entram, por setor: materiais com mais matéria (metal riscado, piso gasto, vidro), um jogo pequeno de objetos próprios (feitos em casa, comprados ou gerados por IA) e, para o segundo ciclo, placas legíveis, fotos e brinquedos, que o plano já previa. É a parte que mais aceita kit comprado e IA, porque objeto não precisa dobrar nem ter rosto.

### Compatibilidade com o jogo atual

O que o código mostra hoje:

- **Não há esqueleto, animador nem malha com pele** em lugar nenhum. O corpo é feito de formas básicas por código em `Assets/_Project/Editor` (`Etapa1`, `Etapa2`, `Etapa3_2`, `Etapa4_4`, `Etapa4_7`, `Etapa4_9` e outros). O único movimento é um balanço (`LumberGait`, `LimpGait`).
- **O visual nunca foi a fonte da verdade**: colisão, navegação, vida, cérebros dos inimigos, ondas e projéteis não dependem dele. Tudo isso fica como está.

O que a troca exige:

1. Os construtores de visual passam a colocar um modelo pronto sob o ponto "Visual" de cada inimigo, em vez de montar formas.
2. Uma **ponte de animação** nova: lê o que o cérebro já expõe (avisando, atacando, tomou golpe, morreu, curvado) e o estado do jogador (golpe, esquiva) e aciona os clipes.
3. A morte hoje apaga o inimigo em 0,6 s; passa a ter queda e corpo no chão por alguns segundos (só visual, sem colisão).
4. O efeito de sombra ganha versão para malha com esqueleto, mantendo o controle global de falha que já existe (`_LR_Falha`).
5. Lampejo de rosto e cena final hoje procuram a peça "Visual/Cabeca" e trocam material; passam a mexer no número do filtro.
6. Uma **câmera de momento** nova e pequena: aproxima por alguns segundos em pontos marcados (entrada de chefão, a esposa, a queda do filtro, a reimpressão). É sistema novo e por isso pede o ok do dono.

Unity 6 com URP atende a tudo: o efeito de dissolver é feito com o recorte por transparência do Shader Graph, e as manchas no chão com o recurso oficial de [decalques do URP](https://docs.unity.com/en-us/engine/6000.0/manual/visual-effects/decals/renderer-feature-decal/decal).

### Desempenho

O número real na tela é baixo: no máximo 6 inimigos por onda (cerca de 9 com o bando de Corredores) e, nos chefões, o chefe mais 3 a 5. Com modelos de 15 a 25 mil triângulos e um ou dois materiais cada, são menos de 300 mil triângulos de personagem, leve até em placa de entrada. Os pontos a vigiar são outros:

- **Fumaça da sombra**: partículas por inimigo, com teto.
- **Manchas de sangue**: decalque sem limite pesa. Solução técnica a decidir na fatia: teto por sala com as mais velhas se fundindo, ou pintar as manchas numa única textura do chão da sala (custo fixo).
- **Alvo de máquina mínima**: definir na prova (o PC do dono não serve de medida, é muito acima da média).

### Licença para vender na Steam e declaração de IA

- A Steam exige declarar, no formulário de conteúdo, o que foi **gerado por IA e chega ao jogador**: arte, modelos, texturas, som, texto. A declaração aparece na página da loja. Desde janeiro de 2026 o formulário deixa claro que ferramentas de eficiência (assistente de código, por exemplo) não são o foco. Fontes: [formulário](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) e [anúncio de 2024](https://store.steampowered.com/news/group/4145017/view/3862463747997849618).
- Leitura nossa (não é parecer jurídico): imagem de conceito usada só como referência interna para orientar um artista não vai no jogo e não entra na declaração; ilustração de memória, textura ou modelo gerado por IA que vá no jogo, entra.
- Recomendação: IA para conceito e protótipo; o que o jogador vê de personagem e de memória, feito por gente ou com ferramenta própria. Assim a página da loja fica sem o aviso, ou com um aviso pequeno (objetos de cenário). Parte do público de jogos independentes reage mal ao aviso; é decisão do dono quando chegar a hora.
- Em todo contrato com artista: cessão total de direitos para uso comercial, e cláusula de que o artista avisa se usar IA.

## 5. Dinheiro e tempo

Valores em dólar, porque é como os serviços cobram; em real variam com o câmbio do dia. **Tudo o que é serviço de artista é estimativa** tirada das faixas de mercado citadas acima. Preços de ferramenta foram lidos na página oficial em 2026-12-21.

| | Mínimo | Recomendado | Alto |
| --- | --- | --- | --- |
| **Total (estimativa)** | **US$ 300 a 800** | **US$ 8 a 16 mil** | **US$ 30 a 60 mil** |
| Quem faz os personagens | Em casa, no Blender, com corpo-base gratuito | Um artista de conceito e um artista de personagem 3D, por marcos | Estúdio de arte terceirizado |
| Conceito | Imagens geradas por IA (até US$ 50) | Folhas de personagem de artista: 5 principais e 3 facções (US$ 2,5 a 5 mil) | Bíblia de arte completa |
| Modelos | Corpo-base, roupas simples, cabeças genéricas | Corpo-base, 6 roupas, 10 a 12 cabeças, 5 principais com cabeça própria (US$ 5 a 10 mil) | Modelo único por tipo de inimigo, principais com detalhe de close |
| Animação | Mixamo mais um pacote (€ 110); únicas no Cascadeur (US$ 96 por ano) | O mesmo, mais 8 a 12 clipes únicos de animador ou captura por vídeo (US$ 0,5 a 1,5 mil) | Captura de movimento com ator, animação sob medida |
| Cenário | Materiais e objetos feitos em casa; IA para objetos (cerca de US$ 20 por mês) | O mesmo, mais um ou dois kits comprados | Passada de arte de ambiente nos 3 setores |
| Retratos na fala | Não | 5 dos principais (dentro do conceito) | 11, com expressões |
| **O que o dono vê** | Gente de proporção certa, bem animada, de roupa simples. Sombra, lampejo e queda do filtro funcionam por inteiro. Os closes ficam medianos e o elenco, genérico | O visual da direção B como descrito: elenco com identidade, comandante e esposa reconhecíveis, closes que seguram a cena | Acabamento de estúdio em tudo, inclusive cenário. O ganho sobre o recomendado aparece pouco na câmera de jogo |
| Tempo (estimativa) | 4 a 6 semanas de sessões | 6 a 10 semanas, parte delas esperando o artista | 3 a 5 meses, com gestão de fornecedor |

À parte, porque já estava no escopo: **as 22 ilustrações das memórias, cada uma com variante sem filtro**. Estimativa nossa, sem fonte de mercado conferida: US$ 3 a 9 mil com ilustrador. Geradas por IA custam poucos dólares, mas entram na declaração da Steam e arriscam o rosto do comandante mudar de uma para outra.

Ferramentas citadas, para referência (2026-12-21):

- Imagem para conceito: [Midjourney](https://docs.midjourney.com/hc/en-us/articles/27870484040333-Comparing-Midjourney-Plans) US$ 10, 30, 60 ou 120 por mês (imagens ficam públicas abaixo do plano de US$ 60; o usuário [é dono das imagens](https://docs.midjourney.com/hc/en-us/articles/27870375276557-Using-Images-Videos-Commercially)). Por imagem, sem mensalidade: [Gemini](https://aistudio.google.com/docs/pricing) US$ 0,03 a 0,24; [OpenAI](https://developers.openai.com/api/docs/pricing) cerca de US$ 0,05 a 0,21 em 1024 px; [FLUX](https://bfl.ai/pricing) US$ 0,015 a 0,28.
- Gerador de humanos pago para Blender, se o MPFB não bastar: [Human Generator](https://www.humgen3d.com/pricing), US$ 128 na licença comercial (estilo realista).

Como gastar com segurança no nível recomendado: **por marcos**. Primeiro só a folha de dois personagens e os dois modelos da prova (cerca de US$ 2 a 4 mil, estimativa). O resto só depois de o dono ver esses dois dentro do jogo.

## 6. O que muda no que já está decidido

| Hoje no plano | Com esta proposta |
| --- | --- |
| "Modelos 3D simples", silhueta preta com contorno de luz e ponto de brilho | Pessoa modelada, estilo pintado; a sombra é efeito por cima, sem contorno de neon |
| "Um único esqueleto humanoide" (nunca feito) | Passa a existir de verdade, com animações de biblioteca |
| "Sem filtro é troca de material e de pós-processamento, não arte nova" | O mecanismo continua (um número por personagem), mas a arte da pessoa é feita agora, uma vez. A etapa 5 perde quase todo o custo visual de personagem |
| Lampejo = troca da cabeça por um rosto desenhado | Lampejo = rasgo no filtro do próprio modelo |
| Câmera fixa sempre | Câmera fixa no combate, com aproximação em momentos marcados (**sistema novo, pede ok**) |
| Memórias em ilustração parada | Igual. Passam a seguir a mesma folha de personagem dos modelos |
| Sem retratos | Retrato pintado na faixa de fala (**opcional, pede ok**) |
| Escopo: 9 tipos de inimigo, 3 chefões | Igual. Nenhum inimigo, mecânica ou número de combate novo |
| "Nada de arte antes de o combate ser divertido" | Cumprido: o combate foi aceito em 2026-12-15 |
| Regra de corte "se o visual não convencer, testa-se um kit comprado" | Continua valendo para cenário; para personagem, o teste passa a ser a prova da fatia A1 |

A dificuldade e os números não mudam em nenhuma fatia de arte. Os testes e fumaças existentes continuam valendo, com ajuste só onde procuram peças pelo nome.

### Fatias propostas, em ordem

Nomes provisórios (A0 a A6), para não se confundir com a numeração 4.x. Viram linhas de `docs/plano.md` só depois do ok.

| Fatia | O que entrega | Pronta quando | Custo |
| --- | --- | --- | --- |
| **A0. Imagens de conceito** | 6 a 8 imagens geradas a partir dos prompts abaixo: o inimigo como sombra e como pessoa, o protagonista, uma tela de jogo alvo, a queda do filtro, a sombra com sangue | O dono escolhe uma imagem de cada par, ou pede outra rodada | Até US$ 50. **Precisa do ok** |
| **A1. Prova numa sala** | Um inimigo (o Civil armado) e o protagonista como modelos com esqueleto, feitos em casa (corpo-base gratuito, roupa simples), com andar, golpe, tomar golpe e cair; efeito de sombra com o número do filtro; uma tecla de teste que alterna com e sem filtro; uma aproximação de câmera. Na sala do setor 1, na câmera de jogo | Capturas com e sem filtro, de longe e de perto, e um pacote de teste; todos os testes antigos passam; **o dono aprova antes de qualquer gasto grande** | Zero |
| **A2. Ponte de animação em todos** | Todos os inimigos, chefões e o jogador usando o esqueleto e a ponte, com o modelo da prova como dublê onde ainda não há modelo próprio; morte com queda | Fumaças de todos os tipos passam; avisos e golpes nos mesmos tempos dos dados | Pacote de animações (cerca de € 110) |
| **A3. Sombras e sangue (a 4.13 do dono)** | A sombra sinistra final, com os três graus por setor; lampejos pelo filtro; gotas escuras ao acertar, manchas que ficam no chão e nas paredes conforme a força e a direção do golpe; cor ligada ao filtro; a queda do filtro em onda no final | O dono aprova a imagem (vem da A0) e depois o jogo; teto de manchas medido sem queda de quadros | Zero |
| **A4. Elenco** | Corpo-base, roupas por setor, cabeças e cabelos, equipamento; os 10 tipos vestidos | Uma captura por setor, com e sem filtro, em que cada tipo se distingue pela silhueta e pela roupa | Conforme o nível escolhido |
| **A5. Principais e closes** | Protagonista, esposa, chefe, colega e comandante; câmera de momento; cena final refeita; cápsulas com dormentes e os dois filhos | O dono joga o final e os três chefões | Conforme o nível escolhido |
| **A6. Cenário** | Materiais e objetos por setor | Uma captura por setor que "parece um jogo que se compraria" | Conforme o nível |
| Em paralelo | As 22 ilustrações das memórias, na mesma folha de personagem | Aprovação do dono, uma a uma | À parte |

Onde entram as ideias do dono:

- **Sombras e sangue (4.13)**: é a fatia A3. Vem depois da A1 e da A2 porque a sombra nova é um efeito sobre o modelo novo; feita sobre os bonecos atuais, seria refeita em seguida. A imagem que o dono aprova antes de mexer no jogo sai já na A0.
- **Armadura (4.12)**: continua começando por uma ficha própria e depois de o dono jogar o ciclo. Para o visual, o melhor ponto é depois da A3 (lê-se como casca que racha) e antes ou junto da A4 (as placas entram nas roupas). O número de dano por camada da 4.11 já está pronto para ela.
- **Armas (4.3b)**: seguem adiadas. O esqueleto humanoide deixa a troca de arma na mão barata quando voltarem.

A etapa 5 (segundo ciclo) passa a depender da A4 e da A5 para o visual; elites, falas, árvore de memória e a recusa não dependem.

## Prompts das imagens de conceito (para gerar depois do ok)

Ferramenta sugerida: um modelo de imagem cobrado por uso (Gemini 3 Pro Image, cerca de US$ 0,13 por imagem, ou equivalente), porque não exige assinatura e as imagens não ficam públicas. Para 8 prompts com 3 variações cada: cerca de US$ 3 a 6; o teto de US$ 50 cobre rodadas extras. Alternativa: Midjourney Standard, US$ 30 por um mês (imagens públicas na galeria deles). Nenhuma imagem do projeto precisa ser enviada: são só textos.

Os prompts vão em inglês, que é como esses modelos respondem melhor. São imagens de **conceito**, para escolher direção; não vão para o jogo.

1. **Par sombra e pessoa (o centro da proposta)**
   `Character concept sheet, split down the middle. Left half: a tall humanoid shadow, matte pitch-black body that absorbs all light, edges fraying into thin wisps of dark smoke, two small pale eyes, slightly elongated and larger than a person, sinister, no outline glow. Right half: the exact same pose revealed as a frightened ordinary man, a spaceship cargo worker in a worn orange-grey jumpsuit holding a length of pipe as an improvised weapon. Where the halves meet, the shadow tears away in a ragged glowing warm edge. Stylized hand-painted 3D game character, slightly heroic proportions, readable from a distance, dark cold blue spaceship cargo bay background, cinematic rim light.`

2. **O mesmo par, vista de jogo**
   `Isometric top-down game screenshot, fixed 30-degree camera, dark spaceship cargo bay lit by cold blue neon strips. One player character in a pale fabricated bodysuit fighting six enemies: four are pitch-black smoke-edged humanoid shadows with pale eyes, two are mid-transition with patches of the shadow torn away showing human skin and worn work clothes in warm colour. Characters about one tenth of the screen height. Stylized painted 3D, high contrast, minimal HUD, readable silhouettes.`

3. **O protagonista**
   `Character turnaround, front, side, back and top-down three-quarter view. A man with a fabricated, printed body: athletic human proportions, skin too smooth and slightly pale, faint seam lines along limbs like a 3D-printed object, short featureless hair, a simple pale grey bodysuit grown onto the body, a short blade. Face mostly hidden by a thin visor. Stylized hand-painted 3D game character, neutral dark background.`

4. **A sombra sinistra com sangue (ideia 3 do dono)**
   `Isometric game screenshot, dark spaceship corridor, cold blue light. A humanoid shadow being struck by a blade: black droplets spray from it in the direction of the blow and stain the metal floor and the nearby wall in dark splatters. Older black stains across the room show where earlier fights happened. The shadow is matte black with smoke-like fraying edges and two pale eyes. Stylized painted 3D, high contrast.`

5. **A queda do filtro**
   `Wide cinematic frame inside a spaceship corridor near a red self-destruct button. A wave of warm light sweeps across the scene from right to left: on the right side everything is warm and human, a woman in a dark crew uniform on her knees, crying, hands open; on the left side, still untouched by the wave, the same space is cold blue with a black smoke-edged shadow figure. Black stains on the floor turn red where the wave has passed. Two cryogenic pods with sleeping children in the background. Stylized hand-painted 3D, emotional, restrained.`

6. **O comandante, sombra e homem**
   `Character concept, two figures side by side in the same pose. Left: a very tall black smoke-edged shadow leaning on a crutch, one leg in a brace, a cap-shaped head, pale eyes, larger than a human. Right: the same man revealed, about fifty, tall, tired kind face, grey beard, ark commander uniform in muted warm tones, leg brace and crutch. Stylized hand-painted 3D game character, violet and red cryogenics hall behind.`

7. **Elenco por setor**
   `Line-up of nine stylized game characters on a dark background, three groups of three. Group one, cargo deck crew: heavy loader worker, security guard with a rifle, welder with a torch. Group two, habitat ring: guard with a shield improvised from a door panel, thin fast runner crouched low, civilian with a kitchen tool. Group three, cryogenics: technician in a bulky cryo-loader frame with a tank on the back, barefoot civilian in thermal sleepwear just woken, medic. Worn, muted warm clothing, varied ages, skin tones and hair. Hand-painted stylized 3D, slightly heroic proportions, clear silhouettes.`

8. **Estilo das memórias e do retrato**
   `Warm painted illustration, soft morning light, a kitchen breakfast table seen from the doorway: a woman seen from behind at the counter, two children at the table, a man's hands in the foreground holding a cup, his face never visible. Slightly faded, like a remembered photograph, restrained colour, painterly brushwork, same character design language as a stylized 3D game.`

## O que esta proposta não decide

- O nível de gasto e a própria direção: são as duas fichas em `docs/decisoes.md`.
- Nomes, rosto do protagonista, altura dos Corredores, se o aviso de IA na loja é aceitável: perguntas do dono, feitas quando a fatia chegar.
- Detalhes técnicos de cada fatia (como pintar as manchas, como organizar os prefabs): ficam com a sessão que executar.

## Conferência dos links (2026-12-21)

Todos os endereços citados foram abertos nesta data. Vinte e quatro respondem a uma consulta automática simples; quatro (Midjourney, Adobe Mixamo, Meshy e Tripo) recusam consulta automática e foram lidos pelo navegador. Não confirmados na página oficial e marcados no texto como estimativa ou "não confirmado": preços de artistas (blogs de fornecedores), suporte do Cascadeur e do Character Creator a placa AMD, e o funcionamento do 3D por IA local na placa do dono.

## Ajustes da segunda opinião (2026-12-21)

O revisor (Fable, independente) concordou com a direção B, com ajustes já incorporados às fichas em `docs/decisoes.md`, que valem sobre o texto acima quando divergirem:

- O total da B, com as ilustrações das memórias, chega a uns US$ 25 mil; o prazo de 6 a 10 semanas é otimista.
- A animação pode mudar a sensação do combate mesmo com os números iguais: a prova A1 pede novo aceite jogando.
- A A1 ganha uma tecla para comparar a câmera de hoje (tamanho 8) com uma mais perto (cerca de 6,5).
- A A1 feita em casa julga o mecanismo, não o estilo. O estilo é julgado com um personagem feito por artista (opção B da D-ARTE-2).
- Pesquisar kits modulares de corpo e roupa, além da Synty, antes de fixar o teto do elenco.
- A declaração de IA da Steam inclui texto e narrativa: conferir a autoria das falas e memórias antes da página da loja.
