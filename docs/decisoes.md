# Decisões

Técnicas: decididas pelo maestro/sessão. Produto, dinheiro ou irreversível: ficha ao dono.

## Etapa 0

- **Unity 6000.6.7f1** (a mesma do StudioKit, que exige `6000.6`; instalada em Hub/Editor). Projeto a partir do modelo "URP Blank" da própria versão (URP 17.6.0, igual ao que o kit pede). Gratuito.
- **StudioKit como pacote local**: `"com.jungledegree.studiokit": "file:../../studiokit/com.jungledegree.studiokit"` em `Packages/manifest.json`, sem copiar código e sem mexer no repositório do kit. O caminho é relativo a `Packages/`, então exige o kit em `C:/projects/games/studiokit`, ao lado do jogo.
- **Anúncios ficam de fora do jogo, mas não do pacote.** O kit é um pacote único e declara `com.google.ads.mobile` como dependência; para resolver o pacote foi preciso o registro escopado OpenUPM (`com.google`). Nenhum código de anúncio é usado ou inicializado. Para tirar a dependência de vez o kit precisaria ser dividido em pacotes (núcleo / anúncios / runner), mudança no repositório do kit, fora desta etapa. Registrar como pendência para o kit.
- **O que se usa do kit** (a partir das etapas seguintes): UI, áudio e vibração, saves, medição. Runner, multidão, grade, ritmo etc. ficam sem uso. Regra do kit respeitada: o kit nunca cita o jogo (a dependência é só do jogo para o kit).
- **Câmera isométrica fixa**: ortográfica, 30° de inclinação e 45° de giro, tamanho 8, a 30 unidades do alvo. Cena `Assets/Scenes/Vazia.unity`, criada por `Assets/_Project/Editor/Etapa0.cs` (menu LastResort).
- **Teste de fumaça** `Etapa0.SmokeTest` (batch, sem `-quit`): entra em Play 30 quadros e sai com código 1 se houver erro, ausência de câmera ortográfica ou URP inativo. Ignora a exceção de indexação de busca do próprio Editor em batch (`UnityEditor.Search.SearchInit`), que não é do projeto.
- **Pasta do projeto**: código próprio em `Assets/_Project/`.
