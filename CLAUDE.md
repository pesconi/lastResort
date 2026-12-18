# LastResort

Roguelike isométrico de dificuldade alta, com história, para PC (Steam). Nome de projeto provisório.
Estúdio de uma pessoa só (Jungle Degree). Regra geral: etapas simples, sempre o melhor custo/benefício, sem burocracia.

## Leia antes de qualquer trabalho

- `docs/historia.md`: a bíblia da história (o que é verdade, personagens, regras do mundo, memórias, finais).
- `docs/plano.md`: motor, estilo gráfico, escopo fechado, etapas e regras de corte.

## Decisões técnicas

- Unity 6, URP, projeto 3D, só desktop. Git local com o .gitignore da Unity.
- Câmera isométrica fixa. Um único esqueleto humanoide para o protagonista e todos os inimigos.
- Interface, áudio, saves e medição serão feitos neste projeto quando a etapa precisar.
- Novo neste projeto: controle em vista de cima, combate, IA e navegação de inimigos, gerador de salas.

## Como trabalhar

- Uma etapa de cada vez. Só se passa à seguinte quando a atual cumpre o critério "pronta quando" do plano.
- O escopo em `docs/plano.md` é o teto. Não acrescentar mecânicas, inimigos ou sistemas fora dele sem o dono pedir.
- Nada de arte antes de o combate em cinza (etapa 1) ser divertido.
- Responder em português.

## Estado atual

Etapa 0 (preparar) concluída: projeto Unity 6000.6.7f1 (URP, 3D) na raiz, cena `Assets/Scenes/Vazia.unity` com câmera isométrica fixa. Decisões em `docs/decisoes.md`. Validação em batch: `Unity.exe -batchmode -quit -projectPath .` compila; `-executeMethod LastResort.EditorTools.Etapa0.SmokeTest` (sem `-quit`) roda a cena sem erros.
Etapa 1 (combate em cinza) concluída: o dono aceitou em 2026-12-15 ("muito massa, amei"). Cena `Assets/Scenes/Combate.unity`, ajustes em `Assets/_Project/Dados`, decisões em `docs/decisoes.md`. Validação: testes EditMode (`-runTests -testPlatform EditMode`) e `-executeMethod LastResort.EditorTools.Etapa1.SmokeTest` (sem `-quit`).
Etapa 2 (teste de estilo) feita e validada em batch, **aguardando o aceite do dono** ("uma captura parece um jogo que se compraria"): cena `Assets/Scenes/Estilo.unity` (gerada por `LastResort.EditorTools.Etapa2.CreateScene`), capturas em `docs/estilo/` (`Etapa2.Capturas`), fumaça `Etapa2.SmokeTest` (sem `-quit`). A etapa 3 foi liberada pelo maestro e dividida em fatias 3.1 a 3.6 (ver `docs/plano.md`).
Etapa 3.1 (gerador e sequência de salas) concluída e validada em batch: cena `Assets/Scenes/Setor1.unity` (gerada por `LastResort.EditorTools.Etapa3.CreateScene`), cápsula + 5 salas de combate, porta para a sala seguinte, vida levada entre salas; testes `SectorGeneratorTests` e fumaça `Etapa3.SmokeTest` (sem `-quit`).
Etapa 3.2 (terceiro inimigo e melhorias) concluída e validada em batch: Aríete (`RamEnemy`, montado em `Editor/Etapa3_2.cs`) na esteira e na pilha de carga; as 20 melhorias em `Dados/Melhorias` com tela de escolha (1 de 3) ao limpar sala; testes `UpgradeTests` e fumaça `Etapa3_2.SmokeTest` (sem `-quit`).
Etapa 3.3 (chefão 1) concluída e validada em batch: chefe de segurança (`BossEnemy`, montado em `Editor/Etapa3_3.cs`, números em `Dados/AjustesChefe*.asset`) com 3 fases pela vida (`BossPhaseMachine`), aviso em cada golpe, barra própria, sala própria como última do sorteio e tela de fim do setor com recomeço; testes `BossPhaseMachineTests` e fumaça `Etapa3_3.SmokeTest` (sem `-quit`). Próxima: 3.4.
Etapa 3.4 (memórias e Voz) concluída e validada em batch, **aguardando o dono escrever/aprovar os textos reais da Voz** (e narração/ilustração das memórias 2 a 7, hoje provisórias): memórias 1 a 7 (`Dados/Memoria0*.asset`, `CatalogoMemorias`), falas em `Dados/Voz` (`VozSetor1`), progresso em `Core/StoryProgress` + `Room/StoryState` (pronto para o save da 3.5), `VoiceBanner`; testes `StoryProgressTests` e fumaça `Etapa3_4.SmokeTest` (sem `-quit`). Próxima: 3.5.
Etapa 3.5 (loop completo e ajuste) concluída e validada em batch: menu (`Assets/Scenes/Menu.unity`, índice 0 do build, `Room/MainMenu`) com Jogar/Continuar/Sair por teclado e controle, pausa (`Room/PauseScreen`), save JSON versionado e tolerante (`Core/ProgressStore`, `Room/Persistence`, ligado só quando se entra pelo menu), relatório de medição local por tentativa (`medicao/tentativas.jsonl`), 12 salas do setor 1 (cápsula + 10 + chefão; cena gerada por `LastResort.EditorTools.Etapa3_5.CreateAll`); números de combate inalterados (duração real medida na 3.6). Testes `ProgressStoreTests` e `SectorRoomsTests`, fumaça `Etapa3_5.SmokeTest` (sem `-quit`). Próxima: 3.6.
Etapa 3.6 (teste com outra pessoa) com o material pronto, **aguardando o teste do dono** (outra pessoa joga 1 hora e quer continuar; a etapa 3 só fica concluída com esse aceite): build Windows via `LastResort.EditorTools.Etapa3_6.Build` (fora do repositório, `C:\Projects\lastResort-builds\teste-3-6\`), zip com `LEIA-ME.txt`, roteiro em `docs/teste-3-6.md`. Antes de mandar, jogue uma tentativa no `.exe` (só abertura foi verificada).
Etapa 3.6b (controles no menu) concluída e validada em batch, **aguardando o aceite do dono** (abrir o jogo, ver Controles no menu e trocar uma tecla; legenda da Voz inteira): dica fixa removida do HUD, tela `Room/ControlsScreen` no menu e na pausa, troca de teclas com troca em conflito, `controles.json` (`Core/ControlsStore`, `Player/ControlScheme`); testes `ControlsTests` e fumaça `Etapa3_6b.SmokeTest` (sem `-quit`); pacote de teste refeito.

Etapa 3.6c (sons provisórios) concluída e validada em batch, **aguardando o aceite do dono** (jogar uma tentativa, ouvir os sons nos momentos principais e dizer se o estilo serve como exemplo): 16 efeitos gerados por código (`Editor/Etapa3_6c.GerarSons`, WAVs em `Assets/_Project/Audio/Sfx`), catálogo `Dados/Resources/CatalogoAudio.asset`, serviço `Feedback/AudioService` chamado do código existente, volume mestre na tela Controles guardado em `opcoes.json` (`Core/OptionsStore`); sem música; testes `AudioTests` e fumaça `Etapa3_6c.SmokeTest` (sem `-quit`); pacote de teste refeito com LEIA-ME e formulário atualizados.
Etapa 3.6d (queda na 3ª sala) corrigida de forma defensiva e validada em batch, **causa nativa não reproduzida** (detalhes em `docs/decisoes.md`), **aguardando o dono jogar 3+ salas no novo zip**: `EnemyBrain` liga o `NavMeshAgent` só no `Start` (com `Warp`/aviso `fora da NavMesh`), piloto `Scripts/Debug/AutoPlay` (só com `-lr-autoplay`) e fumaça `Etapa3_6d.SmokeTest` (sem `-quit`); pacote de teste refeito.
Etapa 3 com **aceite parcial** (teste externo em `docs/teste-3-6-resultado.md`); etapa 4 liberada pelo dono em 2026-12-16 em paralelo ao ajuste do setor 1: fatias 3.7a a 3.7c e 4.1 a 4.10 em `docs/plano.md` ("Etapa 4 em fatias"), fichas D-4a e D-4b pendentes em `docs/decisoes.md`. Próxima: 3.7b.
Etapa 3.7a (cápsula e chefão 1) concluída e validada em batch, **aguardando o dono jogar** (a seta, a luz e a fala da porta na cápsula; o chefão mais difícil, com reforços por fase e tiro de longe, é a dificuldade certa?): `Room/ObjectiveBeacon` (seta + luz pulsante + fala `VoiceEvent.Objective` como dica de `VoiceBanner`), reforços em ondas (`Core/BossWavePlanner`, `Room/BossWaves`, números em `Dados/AjustesOndasChefe`), `burstCountByPhase` {1,3,5} desde a fase 1 em `Dados/AjustesChefe`; sem armadilhas (D-4a). Montagem em `Editor/Etapa3_7.cs` (a cena sai de `Etapa3_5.CreateAll`); testes `BossWaveTests` e fumaça `Etapa3_7.SmokeTest` (sem `-quit`). Próxima: 3.7b.

Etapa 3.7d (rajada certa, padrões e armadilhas no chefão 1) concluída e validada em batch, **aguardando o dono jogar o chefão 1** (aviso = tiro, formações densas com brecha, placas no chão; a dificuldade está certa?): aviso com uma linha por projétil e conferência no tiro, formações leque/anel/cruz/cortina por fase (`Core/BulletPattern`, números em `Dados/AjustesPadroesChefe`), teto de vivos no `ProjectilePool`, placas `Room/FloorTrap` (ciclo `Core/TrapCycle`, números em `Dados/AjustesArmadilhas`) só na sala do chefão. Montagem em `Editor/Etapa3_7d.cs` (a cena sai de `Etapa3_5.CreateAll`); testes `BulletPatternTests` e fumaça `Etapa3_7d.SmokeTest` (sem `-quit`). Próxima: 3.7b.

Etapa 3.7b (duração e pressão) concluída e validada em batch, **aguardando o dono jogar uma tentativa e rodar o resumo** (as salas agora têm 2 a 3 ondas e a porta só abre depois da última; o setor passa de 8 min? se não, a 4.10 ajusta): `Core/RoomWavePlanner` + `Room/RoomWaves` (números em `Dados/AjustesOndasSala`), +1 inimigo nas salas vazias, relatório com melhoria escolhida e ondas por sala, resumo da medição em `Core/AttemptSummary` (`Etapa3_7b.Summary -lr-jsonl "a;b"` ou menu `LastResort/Resumo da medição`). Montagem em `Editor/Etapa3_7b.cs` (a cena sai de `Etapa3_5.CreateAll`); testes `RoomWaveTests` e `AttemptSummaryTests`, fumaça `Etapa3_7b.SmokeTest` (sem `-quit`); pacote `LastResort-teste-3-7b.zip`. Próxima: 3.7c.
Etapa 3.7e (faixas flutuantes) concluída e validada em batch, **aguardando o dono abrir o zip novo** (sem quadrados soltos nas salas; o aceite da 3.7b passa a ser neste zip): a "Faixa" do topo de cada pilar agora é filha do layout dos pilares (`Editor/Etapa3.cs`), só na Porão de carga; teste `SectorRoomsTests.PillarStripsFollowTheirPillars`, capturas por `Etapa3_7e.Capturas`; pacote `LastResort-teste-3-7e.zip`. O batch do Unity só tem licença com o Unity Hub aberto. Próxima: 3.7c.

Atualize esta seção sempre que uma etapa for concluída.
