# Textos provisórios (para o dono aprovar ou reescrever)

**Aprovação do dono (2026-12-19, "Aprovo com ajustes")**: memórias 8 a 22, falas dos setores 2 e 3 e falas que desmentem as memórias, com os dois cortes (memória 10 sem a última linha; entradas dos setores sem "anéis habitacionais" nem "criogenia"). **Aplicado no jogo na 4.3**: assets e gerador com a versão aprovada; o selo da tela de memória e o rótulo da Voz agora dizem só o que ainda é provisório (nas memórias 8 a 22: "ilustração e narração provisórias"; nas falas aprovadas: "áudio provisório"). Continuam provisórios, com selo inteiro: memórias 1 a 7, falas do setor 1, todas as ilustrações e narrações. Os textos da 4.3 (Voz do final e créditos) estão no fim deste arquivo.

O texto desta lista foi escrito só com o que `docs/historia.md` diz que cada memória mostra, sem fato novo. Para aprovar, basta dizer "aprovado" (o selo PLACEHOLDER sai); para reescrever, mande o texto novo. Nomes de personagens não aparecem porque a bíblia os deixa em aberto.

Onde mora cada texto: a memória `N` é o asset `Assets/_Project/Dados/MemoriaNN.asset` (campo `narration`; título em `title`; catálogo em `CatalogoMemorias.asset`). A ilustração provisória é `Assets/_Project/Arte/Memorias/MemoriaNN_placeholder.png` (gerada por código; para trocar, aponte `illustration` para a arte nova). Cada fala da Voz é um asset em `Assets/_Project/Dados/Voz/<id>.asset` (campo `text`); os catálogos por setor são `VozSetor1.asset`, `VozSetor2.asset` e `VozSetor3.asset` em `Dados/`. Os gatilhos de cada memória estão em `Dados/Setores/SetorN.asset` (campo `memories`). Quando o texto for aprovado, desmarque `narrationIsPlaceholder` (memória) ou `textIsPlaceholder` (fala).

## Memórias 1 a 22

| Nº | Título | Quando aparece | Texto (uma linha por quadro) |
| --- | --- | --- | --- |
| 1 | Café da manhã | Primeira reimpressão (1ª morte) | Cheiro de café. Alguém queimou a torrada de novo. / Ela está de costas, cantando alguma coisa que eu não lembro. / As crianças brigam pela última fatia. / Eu deveria ter ficado mais um pouco à mesa. |
| 2 | Bicicleta | Avanço | Eu ensino meu filho a andar de bicicleta. / No meu pulso, uma pulseira com um código. |
| 3 | Aniversário | Avanço | É o aniversário da minha filha. / Minha esposa chega atrasada, de uniforme escuro. / O padrinho, um homem alto que manca, traz o bolo. |
| 4 | O painel | Metade do setor 1 | Minhas mãos num painel. / Um corredor metálico. |
| 5 | Varanda | Avanço | Nós dois na varanda, olhando o céu. / Ela diz alguma coisa. Só chega ruído. |
| 6 | A promessa | Avanço | Meu filho pergunta: você vem com a gente? / Eu prometo que sim. |
| 7 | Vestiário | Vencer o chefão 1 | Eu e um homem grande, rindo num vestiário. / Os trajes pesados pendurados. |
| 8 | Sirenes | Entrar no setor 2 | Sirenes. Luzes riscando o céu. / A cidade inteira parou para olhar. |
| 9 | Em casa | Avanço | Figuras escuras entram em casa e levam as crianças no colo. / Elas não resistem. / Uma abraça a figura. A figura manca. |
| 10 | A mão dela | Avanço | Uma sombra puxa minha esposa pela mão. / Ela olha para trás e grita. Só chega ruído. |
| 11 | O veículo | Avanço | Eu corro atrás de um veículo que parte. / Não alcanço. / Na lateral dele, um símbolo pintado. |
| 12 | Sala de controle | Metade do setor 2 | Uma sala de controle. / Eu fecho as portas por um painel, uma a uma. |
| 13 | Eu seguro aqui | Avanço | Um colega ao meu lado. / "Vai. Eu seguro aqui." |
| 14 | O brinde | Vencer o chefão 2 | Nós dois, brindando. / Ele diz o meu nome. |
| 15 | A mesma noite | Entrar no setor 3 | A mesma noite. As figuras que levam minha família. / Mas agora vejo: capacete, braçadeira. / São soldados. |
| 16 | A partida | Avanço | Uma nave sobe, vista do chão. Estou sozinho. / Pelo rádio, a voz do meu amigo pede perdão. / Ele dá a ordem de partir. |
| 17 | Luz branca | Avanço | Luz branca. Uma mesa. / Formas que não são humanas, nem sombras. |
| 18 | Gravação | Avanço | O café da manhã outra vez. / A imagem falha, como uma gravação. / Uma contagem: padrão íntegro. |
| 19 | A mesa | Metade do setor 3 | Vejo, de fora, um corpo sobre a mesa. / É o meu. |
| 20 | A cápsula | Avanço | A sala inicial, vista de dentro da cápsula. / Um corpo se forma. |
| 21 | A varanda | Diante da esposa (disparo na 4.3) | Nós dois na varanda, olhando o céu. / Agora eu ouço o que ela diz: / "Se der errado, você sabe o que tem que fazer." |
| 22 | Você vem? | Depois de apertar o botão (disparo na 4.3) | Meu filho pergunta: / "Você vem com a gente?" |

As memórias 15 a 20 (setor 3) fecham com uma fala da Voz que as desmente (ver "Voz, setor 3"). A 21 e a 22 já existem no catálogo e só aparecem quando a etapa 4.3 as disparar.

## Voz, setor 1 (VozSetor1)

**Aprovação do dono (2026-12-23, D-TEXTO-1):** as falas `voz_inicio` e `voz_morte_a` trocadas pelo texto abaixo; a do começo já não tem selo de provisória e fica 7 s na tela.

| id | Quando aparece | Texto |
| --- | --- | --- |
| `voz_inicio` | Primeira vez que o jogo começa | Bem-vindo de volta. O escudo da nave barra armas, então use as mãos. Elimine os invasores e aperte o botão de autodestruição. |
| `voz_morte_a` | Depois de morrer sem ir mais longe | Acontece. Você está inteiro de novo. Foco na missão. |
| `voz_morte_b` | Depois de morrer sem ir mais longe | Ainda estou aqui. A Terra conta com você. |
| `voz_morte_c` | Depois de morrer sem ir mais longe | Respire. Recomece. |
| `voz_morte_d` | Depois de morrer sem ir mais longe | Sem pressa, mas sem parar. A missão não espera. |
| `voz_avanco_a` | Depois de morrer indo mais longe que antes | Você foi mais longe desta vez. Continue. |
| `voz_avanco_b` | Depois de morrer indo mais longe que antes | Isso. Mais fundo na nave. |
| `voz_chefe_a` | Ao entrar na sala do chefão | Mais um invasor entre você e o botão. |
| `voz_chefe_b` | Ao entrar na sala do chefão | Este é grande. Você consegue. |
| `voz_vitoria_a` | Ao vencer o chefão | Muito bem. Não olhe para trás. |
| `voz_porta` | Na cápsula, dica fixa até a porta | A porta à frente está aberta. Vá até ela. |
| `voz_vitoria_b` | Ao vencer o chefão | Um a menos. Siga em frente. |

## Voz, setor 2 (VozSetor2): o ruído vira palavras soltas

| id | Quando aparece | Texto |
| --- | --- | --- |
| `voz2_entrada` | Ao entrar no setor | Setor dois. Os ruídos que você ouve são só do inimigo. |
| `voz2_chefe_a` | Ao entrar na sala do chefão | Mais um entre você e o botão. Ignore o que ele disser. |
| `voz2_chefe_b` | Ao entrar na sala do chefão | Ele vai tentar falar com você. É só ruído. |
| `voz2_vitoria_a` | Ao vencer o chefão | Muito bem. Siga para o próximo setor. |
| `voz2_vitoria_b` | Ao vencer o chefão | Sem olhar para trás. |
| `voz2_ruido_a` | Ao entrar numa sala de combate (ruído dos inimigos) | …pare… |
| `voz2_ruido_b` | Ao entrar numa sala de combate (ruído dos inimigos) | …ele… |
| `voz2_ruido_c` | Ao entrar numa sala de combate (ruído dos inimigos) | …volta… |
| `voz2_ruido_d` | Ao entrar numa sala de combate (ruído dos inimigos) | …nome… |
| `voz2_chamado_a` | Na 1ª troca de fase do chefão 2 (provisório, 4.6) | …■■■■■… |
| `voz2_chamado_b` | Na 2ª troca de fase do chefão 2 (provisório, 4.6) | …■■■■■… pare… |

## Voz, setor 3 (VozSetor3): o ruído vira frases inteiras

| id | Quando aparece | Texto |
| --- | --- | --- |
| `voz3_entrada` | Ao entrar no setor | Setor três. Se vir rostos ou ouvir vozes, é interferência do inimigo. Não confie. |
| `voz3_chefe_a` | Ao entrar na sala do chefão | O último obstáculo antes do botão. Ele vai tentar enganar você. Interferência do inimigo. Não confie. |
| `voz3_chefe_b` | Ao entrar na sala do chefão | Ele vai parecer alguém que você conhece. Não é. Não confie. |
| `voz3_vitoria_a` | Ao vencer o chefão | Falta pouco. Siga até o botão. |
| `voz3_vitoria_b` | Ao vencer o chefão | Missão quase cumprida. Não pare agora. |
| `voz3_ruido_a` | Ao entrar numa sala de combate (ruído dos inimigos) | É ele de novo. |
| `voz3_ruido_b` | Ao entrar numa sala de combate (ruído dos inimigos) | Por favor, pare. |
| `voz3_ruido_c` | Ao entrar numa sala de combate (ruído dos inimigos) | Ele voltou de novo. |
| `voz3_ruido_d` | Ao entrar numa sala de combate (ruído dos inimigos) | Não, por favor, pare. |

## Voz que desmente as memórias do setor 3

Dita quando a memória 15, 16, 17, 18, 19 ou 20 fecha (15, 17 e 19 usam a primeira; 16, 18 e 20 a segunda). Moram no campo `doubtLine` de cada memória.

| id | Texto |
| --- | --- |
| `voz_duvida_a` | Interferência do inimigo. Não confie no que viu. |
| `voz_duvida_b` | O inimigo mexe com a sua cabeça. Não confie nessas imagens. |

## Final trágico (fatia 4.3) — provisório

Só o que a bíblia traz ("Final trágico" em `docs/historia.md`). Os textos das memórias 21 e 22 já estão na tabela de memórias acima. Nomes de personagens não aparecem.

| Onde | Quando | Texto | Onde mora |
| --- | --- | --- | --- |
| Voz | Logo depois de apertar o botão, quando o filtro cai; some em seguida e a Voz não fala mais | Missão cumprida. | `FinalScene.VoiceText` (`Scripts/Room/FinalScene.cs`) |
| Dica do botão | Perto do botão, depois da memória 21 | Apertar o botão  [E / X] | `FinalScene.OnGUI` |
| Créditos | Depois da memória 22 | LASTRESORT / (nome provisório) / Um jogo da / JUNGLE DEGREE / Fim do primeiro ciclo / Créditos provisórios | `FinalScene.Credits` |

A esposa é uma sombra que treme e faz um ruído de choro abafado gerado por código (`FinalRoom`); o rosto dela, as cápsulas dos filhos e o "filtro caído" são figuras simples feitas por código. Tudo isso é arte e som provisórios.

## Chamado do chefão 2 (fatia 4.6) — provisório

O colega chama o protagonista pelo nome, mas o filtro tapa a fala: aparecem uma ou duas palavras soltas e o nome vira blocos (`■■■■■`), com o rótulo RUÍDO na faixa da Voz. O nome real não existe ainda (decisão do dono, 2026-12-20): mora em `Core/ProtagonistName` (as falas escrevem `{nome}`). Rótulo da barra de vida do chefão: "Sombra (provisório)".

## Chamado do chefão 3 (fatia 4.9) — provisório

Mesmo tratamento do chefão 2 (ruído na faixa da Voz, rótulo RUÍDO, nome em blocos). O melhor amigo aparece como "Sombra alta (provisório)" na barra de vida. Nenhum fato novo de história.

- voz3_chamado_a: "É você de novo, {nome}."
- voz3_chamado_b: "{nome}… por favor, pare."
