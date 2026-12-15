# LastResort

Roguelike isométrico de dificuldade alta, com história, para PC (Steam). Nome de projeto provisório.
Estúdio de uma pessoa só (Jungle Degree). Regra geral: etapas simples, sempre o melhor custo/benefício, sem burocracia.

## Leia antes de qualquer trabalho

- `docs/historia.md`: a bíblia da história (o que é verdade, personagens, regras do mundo, memórias, finais).
- `docs/plano.md`: motor, estilo gráfico, escopo fechado, etapas e regras de corte.

## Decisões técnicas

- Unity 6, URP, projeto 3D, só desktop. Git local com o .gitignore da Unity.
- Câmera isométrica fixa. Um único esqueleto humanoide para o protagonista e todos os inimigos.
- O StudioKit (Unity, em `C:/projects/games/studiokit`) é a base a reaproveitar: interface, áudio, saves, medição. Anúncios e tudo o que é de runner ficam de fora.
- Novo neste projeto: controle em vista de cima, combate, IA e navegação de inimigos, gerador de salas.

## Como trabalhar

- Uma etapa de cada vez. Só se passa à seguinte quando a atual cumpre o critério "pronta quando" do plano.
- O escopo em `docs/plano.md` é o teto. Não acrescentar mecânicas, inimigos ou sistemas fora dele sem o dono pedir.
- Nada de arte antes de o combate em cinza (etapa 1) ser divertido.
- Responder em português.

## Estado atual

Etapa 0 (preparar) concluída: projeto Unity 6000.6.7f1 (URP, 3D) na raiz, StudioKit como pacote local, cena `Assets/Scenes/Vazia.unity` com câmera isométrica fixa. Decisões em `docs/decisoes.md`. Validação em batch: `Unity.exe -batchmode -quit -projectPath .` compila; `-executeMethod LastResort.EditorTools.Etapa0.SmokeTest` (sem `-quit`) roda a cena sem erros.
Próxima: etapa 1, uma sala sem arte com mover, esquivar, atacar, 2 inimigos, morrer e ser reimpresso.

Atualize esta seção sempre que uma etapa for concluída.
