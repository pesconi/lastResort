# Ideias do dono depois da 4.10 (registradas em 2026-12-21)

Ditas pelo dono antes de dormir, com a 4.10 em andamento. Ainda não estão no plano de fatias: entram depois da 4.10, uma de cada vez, com o ok dele. Quando virarem fatias, passar para `docs/plano.md`. Armas continuam adiadas até existir uma demo para a Steam.

## 1. Dano na tela (inspiração: Hades, Fortnite)
- Mostrar o valor do dano **tomado** pelo jogador na tela, em número flutuante. A ideia anterior (dano causado por golpe, com diferença entre vida e escudo) vai junto, como opção a ligar e desligar nas opções, se o dono confirmar.
- Mostrar o dano **causado** ao inimigo também foi pedido antes (2026-12-20, na HUD): confirmar com o dono se entra nesta fatia.
- Depende de: HUD nova (4.3a, feita). Tem de ser legível no meio da luta e não cobrir o que se precisa ver.
- Fatia proposta: **4.11 Dano na tela**.

## 2. Armadura para os inimigos
- Uma camada de proteção a mais (dificuldade extra, só onde fizer falta): o golpe comum tira da armadura primeiro, e a vida só depois de ela cair, ou algum tipo de golpe/fusão ignora parte dela.
- Pontos a decidir (ficha para o dono): quais inimigos têm, se quebra e volta, como o jogador lê a armadura (ligação com o número de dano da ideia 1 e com a barra do inimigo), e o efeito nas melhorias e fusões (o Escudeiro já bloqueia de frente).
- Muda a dificuldade: só ajustar depois de o dono jogar o ciclo da 4.10.
- Fatia proposta: **4.12 Armadura dos inimigos** (começa por uma ficha de decisão).

## 3. Inimigos como sombras sinistras, com sangue que suja o mapa
- Trocar as "bolinhas low poly" por **sombras sinistras**, um ar mais dark (referência dada: o Sentinela da Marvel quando desperta o lado sombrio).
- Ao apanhar, **gotas sombrias** saem do inimigo. Quando o filtro começa a cair (final trágico e segundo ciclo, ver `docs/historia.md`: o filtro é a razão de verem sombras), percebe-se que **eram sangue**.
- O sangue **suja o mapa de forma natural**: a direção e a distância dos respingos vêm da energia do golpe (um soco forte espirra mais longe, na direção do golpe), e fica no chão e nas paredes próximas.
- Combina com a bíblia: o filtro já explica as sombras. A 4.7 já tem lampejos de rosto no setor 3.
- Limites a decidir: tom e rotina (sombra uniforme, borda, partículas), quanto sangue fica no chão (desempenho e legibilidade da luta), e se no ciclo 1 as gotas escuras já são o "sangue com filtro" visualmente (sugestão: sim, mesma mancha, só a cor muda quando o filtro cai).
- Regra do projeto: **antes de mexer, gerar uma imagem** e o dono aprovar (como foi com a HUD).
- Fatia proposta: **4.13 Inimigos sombra e sangue** (primeiro o desenho, depois o código; um esqueleto humanoide para todos, como já decidido).

## 4. Armas (sem decisão, só ideia)
- A impressora da nave só imprime **matéria orgânica**, então o jogador **não imprime armas**.
- Armas **jogadas pela nave**, ou encontradas **abrindo um baú** ou **matando um inimigo**.
- Continua adiado (2026-12-20: "só falamos em arma após ter uma versão demo pra Steam"). Quando voltar, entra na 4.3b junto com a decisão D-4b (4 armas, 3 novas).

## Ordem sugerida
4.10 (em andamento) → 4.11 dano na tela → 4.13 sombras e sangue (começa pelo desenho) → 4.12 armadura (depois de o dono jogar o ciclo e de ver o dano na tela). Cada uma só abre com o ok do dono.
