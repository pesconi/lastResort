# Decisões

Técnicas: decididas pelo maestro/sessão. Produto, dinheiro ou irreversível: ficha ao dono.

## Etapa 0

- **Unity 6000.6.7f1** (instalada em Hub/Editor). Projeto a partir do modelo "URP Blank" da própria versão (URP 17.6.0). Gratuito.
- **Câmera isométrica fixa**: ortográfica, 30° de inclinação e 45° de giro, tamanho 8, a 30 unidades do alvo. Cena `Assets/Scenes/Vazia.unity`, criada por `Assets/_Project/Editor/Etapa0.cs` (menu LastResort).
- **Teste de fumaça** `Etapa0.SmokeTest` (batch, sem `-quit`): entra em Play 30 quadros e sai com código 1 se houver erro, ausência de câmera ortográfica ou URP inativo. Ignora a exceção de indexação de busca do próprio Editor em batch (`UnityEditor.Search.SearchInit`), que não é do projeto.
- **Pasta do projeto**: código próprio em `Assets/_Project/`.

## Decisão do dono (2026-12-15)

- **Não usar o StudioKit** (kit de jogos mobile): removido do projeto. Interface, áudio, saves e medição serão feitos aqui quando a etapa precisar. No futuro pode haver um kit de jogos PC, mas não agora.
