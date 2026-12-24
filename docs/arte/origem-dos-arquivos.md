# LastResort: origem dos arquivos de arte

A Steam exige declarar o conteúdo feito por IA que chega ao jogador. Cada arquivo de arte que entra em `Assets/` ganha uma linha aqui.

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| `Assets/_Project/Arte/Civil/Civil.fbx`, malha do corpo | Tripo H3.5 pelo fal.ai, a partir de quatro vistas da imagem de conceito 1B; limpeza no Blender | Sim | Saída do Tripo pelo fal.ai; **confirmar por escrito com o fal.ai antes do lançamento** (D-ARTE-3) |
| `Assets/_Project/Arte/Civil/Civil.fbx`, esqueleto, cano e clipes | Scripts próprios no Blender 5.3 (`C:\Projects\lastResort-builds\arte\a1\scripts`), sem captura nem biblioteca de terceiros | Código escrito com assistência de IA | Nossos |
| `Assets/_Project/Arte/Civil/Civil_Cor.jpg` | Textura do mesmo modelo do Tripo, reduzida de 4K para 2K | Sim | Igual à malha |
| `Assets/_Project/Arte/Civil/Cano_Cor.png` | Textura gerada por script próprio (`cano_tex.py`) | Código escrito com assistência de IA | Nossa |
| `Assets/_Project/Arte/Fumaca/Fiapos.png` | Fiapos de fumaça desenhados por script próprio (`fumaca_tex.py`) | Código escrito com assistência de IA | Nossa |
| `Assets/_Project/Arte/Duble/Duble.fbx` e `Duble_Cor.png` | Dublê PROVISÓRIO do protagonista: manequim, lâmina, clipes e paleta de quatro cores feitos por script próprio no Blender (`duble.py`), no esqueleto do Civil | Código escrito com assistência de IA | Nossos |

## Imagens de conceito (não vão para o jogo)

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| `docs/arte/conceito/09-protagonista-*.jpg` (três versões: frente, de cima e na sala) | GPT Image 2.6 (`gpt-image-2.6-sunburst`), direto na OpenAI, com a 1B como referência de estilo e a imagem 2 como sala. Textos em `p5base.py`, `p5a.py` a `p5d.py`; originais `p5-g-*` e `p5-s-*` | Sim | Os termos da OpenAI passam a imagem ao cliente |
| `docs/arte/conceito/prancha-5-protagonista.jpg` | Montagem das imagens acima por script próprio (`p5p.py`); o contorno é recortado da vista de cima | Só nas imagens | Igual às imagens |
| `docs/arte/conceito/10-manto-a-*.jpg` e `10-manto-b-*.jpg` (protagonista de manto sem o óculo: A rosto à mostra, B capuz) | GPT Image 2.6 (`gpt-image-2.6-sunburst`), direto na OpenAI, editando a versão 2 do protagonista; a 1B só como referência de acabamento e a folha do Civil só como referência de pose. A imagem das costas na sala é composta por script (`pm_comp.py`). Textos em `pm_base.py` e `pm_a.py` a `pm_e.py`; originais `pm-*` | Sim | Os termos da OpenAI passam a imagem ao cliente |
| `docs/arte/conceito/10-manto-lamina.jpg` | Desenho por script próprio (`pm_lamina.py`), face e perfil, com medidas | Código escrito com assistência de IA | Nosso |
| `docs/arte/conceito/prancha-6-manto.jpg` | Montagem das imagens acima por script próprio (`pm_prancha.py`) | Só nas imagens | Igual às imagens |
| `docs/arte/conceito/02-tela-de-jogo-manto.jpg` e `04-sombra-com-sangue-manto.jpg` (as imagens 2 e 4 com o traje novo; as antigas ficam) | GPT Image 2.6 (`gpt-image-2.6-sunburst`), direto na OpenAI, só no recorte do protagonista, colado por script sobre a imagem aprovada. Textos em `cenas24.py`, colagem em `cola24.py` (`arte\protagonista\scripts`); originais `hp-cena*` | Sim | Os termos da OpenAI passam a imagem ao cliente |
| `docs/arte/prova-a1/prova-a1.mp4` e `.gif` | Gravação do próprio jogo (`Scripts/Debug/ArtProofRun`, `-lr-arte-video`), recortada com ffmpeg | Sim | Só material do projeto |

## Modelos do elenco (prontos fora do jogo, em `C:\Projects\lastResort-builds\arte\elenco`)

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| Perseguidora: corpo e ganchos (`perseguidora/Perseguidora.fbx` e texturas; prancha `docs/arte/modelos/perseguidora.jpg`) | Folhas de vistas no GPT Image 2.6 (OpenAI) a partir da 7A; malha e textura no Tripo H3.5 pelo fal.ai; trança, esqueleto e pesos por script próprio no Blender | Sim | OpenAI: a imagem é do cliente. Tripo pelo fal.ai: **confirmar por escrito antes do lançamento** (D-ARTE-3) |
| Atirador: corpo, arma e óculos (`atirador/Atirador.fbx` e texturas; prancha `docs/arte/modelos/atirador.jpg`) | Corpo como o da Perseguidora (GPT Image 2.6, Tripo H3.5, esqueleto por script); arma e óculos modelados e texturizados por script próprio no Blender (`pecas.py`, `feito.py`) | Corpo sim; peças: código escrito com assistência de IA | Corpo igual ao da Perseguidora; peças nossas |
| Aríete: corpo e ombreira (`ariete/Ariete.fbx` e texturas; prancha `docs/arte/modelos/ariete.jpg`) | Como a Perseguidora: folhas no GPT Image 2.6, malhas no Tripo H3.5, esqueleto e pesos por script próprio | Sim | Igual à da Perseguidora |
| Soldadora: corpo, maçarico, tanque e mangueira (`soldadora/Soldadora.fbx` e texturas; prancha `docs/arte/modelos/soldadora.jpg`) | Como a Perseguidora: folhas no GPT Image 2.6, malhas no Tripo H3.5, esqueleto e pesos (avental incluído) por script próprio; mangueira modelada por script | Sim; mangueira: código escrito com assistência de IA | Igual à da Perseguidora; mangueira nossa |

## Protagonista (pronto fora do jogo, em `C:\Projects\lastResort-builds\arte\protagonista`)

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| Corpo e rosto (`Protagonista.fbx`, `Protagonista_Cor.jpg`, `Protagonista_Cor_SemCapuz.jpg`; prancha `docs/arte/modelos/protagonista.jpg` e `.gif`) | Folhas de vistas no GPT Image 2.6 (OpenAI) a partir da B aprovada; malha e textura no Tripo H3.5 pelo fal.ai; esqueleto, pesos e sombra do rosto por script próprio no Blender | Sim | OpenAI: a imagem é do cliente. Tripo pelo fal.ai: **confirmar por escrito antes do lançamento** (D-ARTE-3) |
| Capuz, manto e lâmina (mesmo FBX, `ProtagonistaPecas_Cor.jpg`) | Modelados, pintados e com o movimento do pano calculado por script próprio (`pecas.py`, `pinta.py`, `simula.py`, `ajusta.py`) | Código escrito com assistência de IA | Nossos |
| Movimentos (mesmo FBX) | Os nove clipes do dublê, feitos por script próprio | Código escrito com assistência de IA | Nossos |
| Corredor: corpo e alicate (`corredor/Corredor.fbx` e texturas; prancha `docs/arte/modelos/corredor.jpg`) | Como a Perseguidora: folhas no GPT Image 2.6, malhas no Tripo H3.5, esqueleto e pesos por script próprio | Sim | Igual à da Perseguidora |
| Guarda: corpo, duas ombreiras, cilindro e clava (`guarda/Guarda.fbx` e texturas; prancha `docs/arte/modelos/guarda.jpg`) | Como a Perseguidora: folhas no GPT Image 2.6, malhas no Tripo H3.5, esqueleto e pesos por script próprio; clava modelada por script | Sim; clava: código escrito com assistência de IA | Igual à da Perseguidora; clava nossa |
| Escudeira: corpo, escudo e cano (`escudeira/Escudeira.fbx` e texturas; prancha `docs/arte/modelos/escudeira.jpg`) | Como a Perseguidora: folhas no GPT Image 2.6, malhas no Tripo H3.5, esqueleto e pesos por script próprio; cano modelado por script | Sim; cano: código escrito com assistência de IA | Igual à da Perseguidora; cano nosso |

## Protagonista de roupa branca (conceito, 2026-12-21)

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| `docs/arte/conceito/11-heroi-branco-*.jpg` | GPT Image 2.6 (OpenAI) a partir das imagens aprovadas do protagonista; as `-jogo-*` são edição de capturas reais do jogo; pranchas montadas por script (`hb_prancha.py`) | Sim | Termos da OpenAI: a imagem gerada é do cliente |

Scripts em `C:\Projects\lastResort-builds\arte\ferramentas`; originais em `C:\Projects\lastResort-builds\arte\conceito`.

## Protagonista de roupa branca (modelo 3D, 2026-12-22)

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| Corpo, rosto e cor (`Protagonista.fbx`, `Protagonista_Cor.png`; prancha `docs/arte/modelos/protagonista-branco.jpg` e `.gif`) | Vistas no GPT Image 2.6 (OpenAI) a partir da roupa A aprovada; malha e textura no Tripo H3.5 pelo fal.ai; limpeza, esqueleto, pesos e textura final por script próprio. Pessoa inventada | Sim | Igual à do protagonista anterior |
| Mancha (`Protagonista_Mancha.png`) | Pintura no GPT Image 2.6 sobre fotos do modelo, projetada e ordenada por script próprio (`textura.py`) | Sim | Termos da OpenAI |
| Movimentos e cano (mesmo FBX, `Cano.fbx`) | Os da versão anterior, refeitos por script no corpo novo | Código escrito com assistência de IA | Nossos |

Arquivos e scripts em `C:\Projects\lastResort-builds\arte\protagonista`.

## Peças do cenário do setor 1 (2026-12-24)

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| Malha das 12 peças (`S1_*.fbx`; imagem `docs/arte/modelos/setor1-pecas.jpg`) | Modelada por script próprio no Blender | Código escrito com assistência de IA | Nossos |
| Textura (`S1_Atlas2_Cor.png`) | Assada por script próprio, a partir das amostras de tinta e metal da sala de teste, geradas por IA (GPT Image, OpenAI) | Sim | Termos da OpenAI |
| 3 vistas de referência (`bruto/obj-*.png`) | GPT Image (OpenAI); só orientaram o desenho, não entram nas peças | Sim | Termos da OpenAI |

Arquivos e scripts em `C:\Projects\lastResort-builds\arte\cenario\setor1`.

## Cenário das 12 salas do setor 1 (2026-12-24)

| Arquivo | Como foi feito | IA? | Licença |
| --- | --- | --- | --- |
| 12 objetos soltos do chão (`S1_Solto_*.fbx`, `S1_Solto_Cor.png`) e parede rasgada (`S1_Parede_Rasgada.fbx`) | Modelados e assados por script próprio no Blender, com as amostras de tinta e metal da sala de teste | Código escrito com assistência de IA; amostras do GPT Image (OpenAI) | Nossos; termos da OpenAI para as amostras |
| Variação ocre das peças (`S1_Atlas2_Ocre.png`) | Troca de cor por script próprio (`ocre_atlas2.py`) sobre `S1_Atlas2_Cor.png` | Como a textura de origem | Termos da OpenAI |

Os conjuntos antigos do chão (`S1_Chao_T*`) saíram do projeto. Scripts em `C:\Projects\lastResort-builds\arte\cenario\setor1`.
