# Perfil de sessão

## Maestro

- **Branch de trabalho:** `main` (commit e push direto, fast-forward).
- **Plano:** `docs/plano.md`, tabela "Etapas". Cada etapa é uma entrega, na ordem. Painel: `sed -n '47,63p' docs/plano.md`.
- **Entrega:** a linha da etapa na tabela e o critério "Pronta quando" (`grep -n '^| [0-6] ' docs/plano.md`).
- **Validação:** no Unity em batch, compilar com `-quit` sem erros; testes com `-runTests -testPlatform EditMode`; fumaça com `-executeMethod LastResort.EditorTools.Etapa0.SmokeTest` e `Etapa1.SmokeTest` e `Etapa2.SmokeTest` e `Etapa3.SmokeTest` e `Etapa3_2.SmokeTest` e `Etapa3_3.SmokeTest` e `Etapa3_4.SmokeTest` e `Etapa3_5.SmokeTest` e `Etapa3_6b.SmokeTest` e `Etapa3_6c.SmokeTest` e `Etapa3_6d.SmokeTest` e `Etapa3_7.SmokeTest` e `Etapa3_7d.SmokeTest` e `Etapa3_7b.SmokeTest` e `Etapa3_7c.SmokeTest` e `Etapa4_1.SmokeTest` e `Etapa4_1b.SmokeTest` e `Etapa4_2.SmokeTest` e `Etapa4_3.SmokeTest` e `Etapa4_3.AtalhoSmokeTest` e `Etapa3_7f.SmokeTest` e `Etapa4_4.SmokeTest` e `Etapa4_5.SmokeTest`, `Etapa4_6.SmokeTest`, `Etapa4_7.SmokeTest`, `Etapa4_8.SmokeTest`, `Etapa4_9.SmokeTest`, `Etapa4_3a.SmokeTest` e `Etapa4_3c.SmokeTest`, `Etapa4_3e.SmokeTest`, `Etapa4_3d.SmokeTest`, `Etapa4_10.SmokeTest` (sem `-quit`, saída 0; esta precisa de placa de vídeo) e `Etapa4_11.SmokeTest`. Uma instância do Unity por vez; com o Editor do dono aberto no repositório, rode o batch numa cópia do projeto e traga de volta os arquivos gerados (com os `.meta`).
- **Foco do PC (2026-12-20):** o Unity roubava o foco do PC do dono (a causa era a janela de console do `Unity.exe`, invisível mas em primeiro plano; medido em `val/foco.log`). Por isso NUNCA chame `Unity.exe` direto: use `bash /c/Projects/lastResort-builds/val/unity.sh [-t SEGUNDOS] <argumentos do Unity>` (lança sem janela e devolve o foco em ~50 ms se uma janela do Unity o pegar), ou os scripts `fumacas.sh`, `testes.sh` e `maestro-conferir.sh`, que já o usam. Esses scripts rodam sem placa de vídeo (`-nographics`); se uma fumaça falhar sem placa, repetem com placa e anotam em `precisa-placa.txt`. Capturas (`Capturas`) e builds precisam de placa: rode todas juntas, numa rodada só, no fim da entrega.
- **Custo:** liberado o que é gratuito (Unity Personal, pacotes oficiais). Compra, licença paga ou asset pago: parar e perguntar.
- **Contexto:** LastResort é um roguelike isométrico de dificuldade alta para Steam, em Unity 6 (URP, 3D, só desktop), estúdio de uma pessoa (Jungle Degree). Leia CLAUDE.md, docs/plano.md e docs/historia.md.
- **Modelo de entrega:** Sonnet para etapa de especificação fechada.
- **Revisor:** fable.
- **Paralelismo:** 1 sessão por vez (as etapas dependem da anterior).
- **Concluída quando:** commit da etapa em `origin/main`, árvore limpa, critério "Pronta quando" da etapa cumprido e "Estado atual" do CLAUDE.md atualizado.
- **Decisões:** registrar em `docs/decisoes.md`.
