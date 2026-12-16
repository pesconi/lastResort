# Teste 3.6: roteiro de observação

Objetivo: ver se outra pessoa joga cerca de 1 hora e **quer continuar**. Você observa; não ensina. Material: `LastResort-teste-3-6.zip` (ver `docs/decisoes.md`, "Etapa 3.6").

## Preparação (5 min)

1. Extrair o zip numa pasta (não rodar de dentro do zip). Abrir `LastResort.exe`. Se o Windows avisar (app sem assinatura), "Mais informações" > "Executar assim mesmo".
2. Teclado e mouse, ou controle ligado antes de abrir o jogo. Tela cheia ou janela, tanto faz.
3. Se for por chamada: peça que a pessoa compartilhe a tela e o som.
4. Abra um bloco de notas com o relógio visível. Anote a hora de início.
5. Se a pessoa jogou antes numa cópia sua: apague a pasta do save (caminho no `LEIA-ME.txt`) para começar do zero.

## O que NÃO explicar

- Não explique os controles, o objetivo, os inimigos nem o que a melhoria faz. Só diga: "Joga como se estivesse sozinho(a). Pode falar o que pensa em voz alta."
- Não ajude quando travar. Espere pelo menos 1 minuto; só então diga "o que você tentaria agora?".
- Não peça desculpa pela arte ou pelos textos provisórios antes de ela jogar.
- Não diga que é difícil de propósito.

## O que anotar (com a hora)

- **Onde trava:** não acha a porta, não entende o que fazer, não acha a esquiva, não vê o aviso do golpe.
- **Onde se perde:** telas de memória, escolha de melhoria, menu, pausa.
- **Cada tentativa:** em que sala morreu e o que disse na hora ("injusto", "foi culpa minha", "que raiva boa").
- **Quantas tentativas** fez e se o ritmo caiu (ficou mais lento, mais curto, mais ansioso).
- **Tempo de sessão** total e quando pareceu cansada ou entediada (olhar para o celular, suspiro).
- **Se quis jogar mais** ao fim da hora: pediu "só mais uma"? Parou antes? Quis continuar depois de desligar?
- Frases soltas que a pessoa disser. Valem mais do que a nota que ela dá.

## 5 perguntas finais (curtas, nesta ordem)

1. Você jogaria de novo amanhã?
2. Qual foi o melhor momento?
3. Qual foi o pior (ou o mais chato)?
4. Quando você morreu, sabia por quê?
5. O que você contaria sobre o jogo para um amigo?

## Lendo `tentativas.jsonl`

A pessoa manda o arquivo `tentativas.jsonl` (pasta `medicao`). Uma linha = uma tentativa, em ordem. Cada linha é um JSON:

| Campo | O que é | O que indica |
| --- | --- | --- |
| `startedAt` | Início da tentativa | A diferença entre uma tentativa e a próxima mostra se voltou na hora ou fez pausa |
| `seed`, `sequenceLength` | Semente e nº de salas (8 a 10, com cápsula e chefão) | Tentativas com mais salas são mais longas |
| `deepestRoom` | Sala mais funda (0 = cápsula) | Principal medida de dificuldade: se fica sempre em 1 a 2, está duro demais no começo; se passa de 5 na 1ª hora, está fácil |
| `roomsCleared` | Salas limpas | Progresso real |
| `realSeconds` | Tempo de relógio (inclui telas) | Duração da tentativa. Meta do plano: uma tentativa completa em cerca de 30 min |
| `playSeconds` | Tempo só de jogo | Se `realSeconds` for muito maior, a pessoa ficou parada em tela ou pausada |
| `damageTaken`, `hitsTaken` | Dano e golpes sofridos | Dano alto por golpe = golpes pesados demais; muitos golpes pequenos = inimigos que não dá para ler |
| `outcome` | `morte`, `setor completo` ou `abandonou` | `abandonou` repetido = desistência ou confusão no menu |
| `deathCause` | Quem deu o golpe final (`(tiro)` e `(rajada)` marcam projéteis) | Se um só inimigo mata quase sempre, é ele o ponto a ajustar |
| `rooms[]` | Por sala: `room`, `seconds`, `damageTaken`, `hitsTaken`, `cleared` | Acha a sala que mais machuca ou que mais demora |

Leitura rápida:

- Mortes todas na mesma sala ou pelo mesmo inimigo: ajuste pontual (ver os botões em `docs/decisoes.md`, 3.5).
- `realSeconds` das mortes abaixo de 3 min repetidas: tentativas curtas demais.
- Tentativas de 30 s ou menos com `abandonou`: a pessoa não entendeu ou largou.
- Cada tentativa nova chega mais longe que a anterior: boa curva de aprendizado.
- Uma tentativa isolada não prova nada; olhe a tendência ao longo da hora.

## Quando você não está junto

Mande o zip: ele já traz `formulario-teste.html` (fonte em `docs/formulario-teste.html`). A pessoa responde no navegador, clica em Exportar e te manda o `respostas-teste.txt` e o `tentativas.jsonl`. Cole o conteúdo dos dois no chat para eu analisar.

## Aceite (do dono)

Critério da etapa 3: a pessoa jogou cerca de 1 hora e **quer continuar** (respondeu sim à pergunta 1 e pediu mais). Anote o resultado e o que ajustar em `docs/decisoes.md`.
