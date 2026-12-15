# Perfil de sessão

## Maestro

- **Branch de trabalho:** `main` (commit e push direto, fast-forward).
- **Plano:** `docs/plano.md`, tabela "Etapas". Cada etapa é uma entrega, na ordem. Painel: `sed -n '47,63p' docs/plano.md`.
- **Entrega:** a linha da etapa na tabela e o critério "Pronta quando" (`grep -n '^| [0-6] ' docs/plano.md`).
- **Validação:** abrir e compilar o projeto no Unity em modo batch (`-batchmode -quit -projectPath .`), sem erros de compilação; a cena vazia roda sem erros no console.
- **Custo:** liberado o que é gratuito (Unity Personal, pacotes oficiais). Compra, licença paga ou asset pago: parar e perguntar.
- **Contexto:** LastResort é um roguelike isométrico de dificuldade alta para Steam, em Unity 6 (URP, 3D, só desktop), estúdio de uma pessoa (Jungle Degree). Leia CLAUDE.md, docs/plano.md e docs/historia.md. O StudioKit (`C:/projects/games/studiokit`) é consumido como pacote, sem copiar código, respeitando as regras dele.
- **Modelo de entrega:** Sonnet para etapa de especificação fechada.
- **Revisor:** fable.
- **Paralelismo:** 1 sessão por vez (as etapas dependem da anterior).
- **Concluída quando:** commit da etapa em `origin/main`, árvore limpa, critério "Pronta quando" da etapa cumprido e "Estado atual" do CLAUDE.md atualizado.
- **Decisões:** registrar em `docs/decisoes.md`.
