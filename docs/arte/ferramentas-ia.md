# LastResort: as IAs que temos e para que cada uma serve

Levantado em 2026-12-21. Regra do dono: arte 100% por IA, com revisão dele; sem teto nas APIs que ele já tem; sem conta, assinatura ou licença nova sem perguntar. As chaves ficam nos `.env` de `memesGen` e `youtubeGen` e são lidas na hora do uso.

Marcas: **medido** = cobrado nesta entrega; **oficial** = lido na página do fornecedor nesta data; **não confirmado** = não deu para ler a página ou ela não diz.

## Escolha por tarefa

| Tarefa | Escolha | Preço | Por quê |
| --- | --- | --- | --- |
| Imagem de conceito, folha de personagem, rosto consistente | **GPT Image 2.6 (Sunburst)** com as imagens aprovadas como referência | US$ 0,05 a 0,09 por imagem em 2K (medido) | Venceu o teste do tema 1; manteve rosto, roupa e pose de uma imagem para outra |
| Ilustrações das memórias e retratos (vão no jogo) | O mesmo modelo, chamado **direto na OpenAI** | Mesma tabela por token | Os termos da OpenAI passam a propriedade da imagem ao cliente; os do fal.ai não dizem isso com clareza |
| Rascunho rápido e barato | FLUX 3.1 ou Seedream 5.5 no fal.ai | US$ 0,03 a 0,06 (oficial) | Servem para variar ideia; o FLUX errou a composição pedida no teste |
| Segunda opção de imagem | Nano Banana 3 (Google) no fal.ai | US$ 0,08 (medido) | Limpo e obediente, mas saiu com cara de desenho 2D |
| Imagem para 3D (personagem e objeto) | **Tripo H3.5** com 4 vistas; reserva: Meshy 7.5 | US$ 0,50 e 1,20 (medido) | Venceu o teste: silhueta fiel, 24.860 triângulos, malha fechada que dobrou bem. Meshy tem o rosto mais nítido. Ver `docs/arte/teste-3d.md` |
| Esqueleto | **Script nosso no Blender** (52 ossos, com dedos) | Zero | A Unity aceitou como Humanoid. O Meshy Rigging (US$ 0,20) recusou `unity_humanoid` com dedos na malha do Civil; fica de reserva |
| Limpeza de malha | Blender 5.3 (grátis); Tripo Remesh se precisar | Zero; US$ 0,01 por unidade | O Blender já está no PC |
| Trocar a textura de um modelo | Meshy 7 Retexture no fal.ai | US$ 0,30 (oficial) | Várias roupas e peles sobre a mesma malha |
| Animação | **Mixamo** (grátis) como base; presets do Meshy (US$ 0,12 cada) e Hunyuan Motion por texto (US$ 0,08) para os gestos que faltarem | ver ao lado | Testar na A1. Hunyuan: ver o aviso de licença abaixo |
| Remoção de fundo | Fundo transparente do próprio gerador de imagem; Bria no fal.ai | US$ 0,018 (oficial) | Bria foi treinado com dados licenciados |
| Vídeo (trailer, não o jogo) | Kling, Veo ou Seedance, pelo fal.ai ou Runway | US$ 0,05 a 0,40 por segundo | As memórias são ilustração parada; vídeo só no trailer |
| Voz e efeitos sonoros | **ElevenLabs** | Voz US$ 0,08 por mil caracteres; efeito US$ 0,12 por minuto; música US$ 0,15 por minuto (oficial) | Substitui os sons provisórios quando chegar a hora |
| Código, revisão, textos | **Claude** | Opus 5.5 US$ 4 e 20, Sonnet 5.5 US$ 2 e 10 por milhão de tokens (oficial) | Não gera imagem; serve para conduzir e criticar |

## Serviço por serviço

**fal.ai** (chave em `memesGen`). É a porta para quase tudo: uma conta só, sem mensalidade, com imagem, 3D, esqueleto, animação, vídeo e som. Cada modelo publica preço e parâmetros em `https://fal.ai/models/<nome>/llms.txt`. Modelos de 3D lidos hoje:

| Modelo | Preço por modelo (oficial) | Observação |
| --- | --- | --- |
| [Meshy 7.5, várias vistas](https://fal.ai/models/meshy/v7.5/multi-image-to-3d) | US$ 0,80 sem textura, 1,20 com; esqueleto + 0,20 | Aceita 4 vistas, malha em quadrados, contagem alvo |
| [Tripo H3.5, várias vistas](https://fal.ai/models/tripo3d/h3.5/multiview-to-3d) | US$ 0,30 a 0,75 | Limite de faces; sem esqueleto |
| [Tripo P2](https://fal.ai/models/tripo3d/p2/image-to-3d) | US$ 1,00 a 1,30 | Uma imagem só; malha em quadrados |
| [Seed3D 3.0](https://fal.ai/models/bytedance/seed3d/v3) | cerca de US$ 0,50 | Textura 4K |
| [Rodin 2.5](https://fal.ai/models/fal-ai/hyper3d/rodin/v2.5) | US$ 0,40 | Reserva |
| [Hi3D 3.0](https://fal.ai/models/hitem3d/hi3d/v3.0/multi-view-to-3d) | US$ 2,10 a 9,10 | Caro para o que precisamos |
| [Hunyuan 3D 3.6](https://fal.ai/models/hunyuan-3d/v3.6/image-to-3d) | US$ 1,40 a 2,00 | **Não usar por ora** (licença, abaixo) |

**OpenAI** (chave em `youtubeGen`). [Preço](https://developers.openai.com/api/docs/pricing): imagem US$ 8 de entrada e US$ 30 de saída por milhão de tokens, igual ao fal.ai; pela metade em lote.

**Runway** (chave nos dois). [Preço](https://docs.dev.runwayml.com/guides/pricing/): crédito de US$ 0,01; vídeo a partir de US$ 0,05 por segundo; também revende modelos de imagem. Não gera 3D. Fica para o trailer.

**ElevenLabs** (chave nos dois). [Preço da API](https://elevenlabs.io/pricing/api). Uso comercial só em plano pago; confirmar qual é o plano da conta antes do primeiro som definitivo.

**Anthropic** (chave em `youtubeGen`). [Preço](https://platform.claude.com/docs/en/about-claude/pricing).

**MiniMax** (chave em `memesGen`). Vídeo, imagem, voz e música. O dono não a citou: analisada, não usada. Nada nela falta nos outros serviços.

## Licença para vender na Steam

Leitura nossa das páginas, não é parecer jurídico.

| Serviço | O que diz | Situação |
| --- | --- | --- |
| [OpenAI](https://openai.com/policies/services-agreement/) | O cliente é dono da saída; dado de API não treina modelo sem consentimento | Oficial, o mais claro de todos |
| [fal.ai](https://fal.ai/terms) | Não reivindica propriedade sobre a saída, mas não a transfere com todas as letras; os modelos usados têm selo de uso comercial, que os termos não definem | Oficial; ponto em aberto |
| [Runway](https://runway.com/terms-of-use) | Não reivindica propriedade nem restringe uso comercial; pode treinar com o conteúdo | Oficial |
| [ElevenLabs](https://elevenlabs.io/terms-of-use) | Comercial em plano pago, proibido no grátis | Oficial; regra específica para jogo não confirmada |
| [Meshy](https://help.meshy.ai/en/articles/9992001-can-i-use-my-generated-assets-for-commercial-projects) | Quem paga é dono do modelo, inclusive pela API | Página de ajuda; os termos não abriram |
| [Tripo](https://www.tripo3d.ai/help/privacy-policy/how-to-use-tripo-models-commercially) | Quem paga pode usar, modificar e vender | Página de ajuda; os termos não abriram |
| Seed3D, Rodin | Só o selo comercial do fal.ai | Não confirmado |
| Hunyuan 3D e Hunyuan Motion | A [licença aberta do Hunyuan3D-2](https://huggingface.co/tencent/Hunyuan3D-2/blob/main/LICENSE) exclui União Europeia, Reino Unido e Coreia do Sul. Não se sabe se vale para o serviço pago, nem qual é a licença do Motion | **Evitar** no que vai ao jogo |
| [Mixamo](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) | Gratuito, uso comercial em jogo; não redistribuir os arquivos soltos | Lido pelo navegador na proposta de direção; hoje a página recusou leitura automática |

Meshy e Tripo valem para quem é cliente direto deles; nós chegamos pelo fal.ai. Antes de lançar, confirmar por escrito com o fal.ai a propriedade das saídas. Não bloqueia a prova.

**Declaração na Steam** ([formulário](https://partner.steamgames.com/doc/gettingstarted/contentsurvey), oficial): arte, som, narrativa e tradução geradas por IA que vão no jogo têm de ser descritas como conteúdo "pré-gerado". Para nós é certa.

## Comparação feita no tema 1

O mesmo pedido (metade sombra, metade homem, mesma pose) em três modelos:

| Modelo | Resultado |
| --- | --- |
| **GPT Image 2.6** | Sombra sinistra, fumaça convincente, rosto com medo, matéria de 3D pintado. Defeito: roupa com manchas de camuflagem, corrigido na edição seguinte |
| Nano Banana 3 | Divisão exata e mãos certas, mas contorno de quadrinho e pouca ameaça |
| FLUX 3.1 | Bonito, mas transformou o personagem em dois corpos |

## Como gerar de novo

Os scripts ficam fora do repositório, em `C:\Projects\lastResort-builds\arte\ferramentas`: `gerar.py` manda um lote de pedidos em paralelo e anota o gasto em `gastos.jsonl`; os `lote*.py` guardam os textos finais; `montar_prancha.py` refaz as pranchas. Regra que funcionou: gerar uma imagem boa, usá-la como referência em todas as outras e pedir correções por edição, dizendo o que não pode mudar.

Desde a rodada de correção (2026-12-21), as imagens saem direto da OpenAI por `openai_img.py` (`gpt-image-2.6-sunburst`, mesma qualidade e preço parecido: US$ 0,05 a 0,11 por imagem, medido); as pranchas, por `pranchas2.py`.
