# LastResort: plano de produção

Proposto em 2026-12-15. Estúdio de uma pessoa só: etapas simples, melhor custo/benefício.

## Motor: Unity 6

Unity 6 com URP, projeto 3D, só para PC. Interface, áudio, saves e medição serão feitos neste projeto quando a etapa precisar.

- Custo: o plano Personal é gratuito até US$ 200 mil de receita e financiamento em 12 meses (https://unity.com/en/products/pricing-updates).
- Novo: controle do personagem em vista de cima, combate, IA e navegação dos inimigos, gerador de salas.
- Alternativa descartada: Godot.

## Estilo gráfico: 3D escuro, de silhuetas e luz

Modelos 3D simples com câmera isométrica fixa, pouca cor e iluminação forte.

- **3D e não sprites 2D.** Um único esqueleto humanoide serve ao protagonista e a todos os inimigos, e as animações vêm de bibliotecas prontas.
- **Inimigos.** Silhuetas pretas sem textura, com contorno de luz e um ponto de brilho. O que distingue um tipo do outro é a forma e o jeito de andar.
- **Cenário.** Corredores de nave em peças modulares. Escuridão, neblina e focos de luz escondem a falta de detalhe.
- **Cor como história.** Com o filtro ativo, tudo é frio e quase sem cor. O que é humano entra em tom quente: as memórias, os objetos, os lampejos do setor 3.
- **Sem filtro (segundo ciclo).** Os mesmos modelos trocam o material preto por traje e pele, e a graduação de cor da cena muda. É troca de material e de pós-processamento, não arte nova.
- **Memórias.** Ilustrações 2D paradas, quentes, com narração.

Não é low-poly pastel: contraste alto e paleta curta.

Por decidir na etapa 2: peças do cenário geradas internamente ou compradas num kit pronto; licença da biblioteca de animações.

## Escopo fechado (teto)

| Item | Quantidade | Nota |
| --- | --- | --- |
| Setores | 3 | Porão, anéis habitacionais, criogenia e núcleo |
| Salas feitas à mão | 12 por setor | Cada tentativa sorteia 8 a 10 delas |
| Tipos de inimigo | 9 | 3 por setor, todos no mesmo esqueleto |
| Versões de elite | 9 | Mesmos modelos, comportamento e números diferentes; só no segundo ciclo |
| Chefões | 3 | Chefe de segurança, colega, comandante |
| Armas | 4 | 2 de perto, 2 de longe |
| Melhorias durante a tentativa | 20 | Escolha de 1 entre 3 ao limpar salas |
| Melhorias permanentes do corpo | 10 | Compradas entre tentativas |
| Melhorias de memória | 10 | Árvore do segundo ciclo |
| Memórias ilustradas | 22 | Cada uma com variante sem filtro |
| Finais | 3 desfechos | Trágico, apertar de olhos abertos, recusa |

Metas de duração, a confirmar jogando: uma tentativa completa em cerca de 30 minutos; primeiro final em 8 a 10 horas.

## Etapas

Uma de cada vez. Só se passa à seguinte quando a atual cumpre o critério. Prazos são estimativas grosseiras.

| Nº | Etapa | O que entrega | Pronta quando | Estimativa |
| --- | --- | --- | --- | --- |
| 0 | Preparar | Projeto Unity novo, git | O projeto abre e roda uma cena vazia | 1 a 2 dias |
| 1 | Combate em cinza | Uma sala sem arte: mover, esquivar, atacar, 2 inimigos, morrer e ser reimpresso | Dá vontade de lutar por 10 minutos seguidos | 1 a 2 semanas |
| 2 | Teste de estilo | A mesma sala com o visual final: luz, silhuetas, uma memória ilustrada, o efeito do filtro falhando | Uma captura de tela parece um jogo que se compraria | 1 semana |
| 3 | Setor 1 completo | Gerador de salas, 3 inimigos, chefão 1, melhorias, memórias 1 a 7, falas da Voz | Outra pessoa joga 1 hora e quer continuar | 4 a 6 semanas |
| 4 | Setores 2 e 3 | Os outros 6 inimigos, 2 chefões, memórias 8 a 22, cena da esposa, final trágico | O primeiro ciclo se joga do início ao fim | 6 a 8 semanas |
| 5 | Segundo ciclo | Visual sem filtro, elites, árvore de memória, falas legendadas, a escolha e a recusa | Os três desfechos funcionam | 3 a 4 semanas |
| 6 | Acabamento | Equilíbrio, som, menus, opções, comando, português e inglês, versão para Steam | Três pessoas terminam o jogo sem ajuda | 3 a 4 semanas |

Total: cerca de 5 a 6 meses de trabalho focado.

A etapa 1 decide o projeto: história, arte e conteúdo só valem se o combate for bom.

### Etapa 3 em fatias

A etapa 3 é grande demais para uma sessão. Ela foi dividida em fatias. Cada fatia é jogável e tem um critério verificável em batch. O escopo e o teto continuam os da tabela acima. A etapa só fica pronta com o critério dela ("outra pessoa joga 1 hora e quer continuar"), verificado na 3.6.

| Fatia | O que entrega | Pronta quando |
| --- | --- | --- |
| 3.1 Gerador e sequência de salas | Sorteio de 8 a 10 salas de um conjunto feito à mão; a primeira é sempre a cápsula de impressão. Salas ligadas por porta, com perseguidor e atirador, no visual da etapa 2. A reimpressão volta à cápsula. Primeiro lote de salas (as 12 se completam até a 3.5) | Testes EditMode do gerador (mesma semente, mesma sequência; de 8 a 10 salas; cápsula primeiro) e fumaça `Etapa3.SmokeTest` atravessando salas sem erro |
| 3.2 Terceiro inimigo e melhorias | O 3º inimigo do setor 1 (mesmo esqueleto, outra forma e outro andar). Escolha de 1 entre 3 melhorias da tentativa ao limpar sala | Testes dos efeitos das melhorias; a fumaça escolhe uma melhoria e o efeito aparece |
| 3.3 Chefão 1 | Chefe de segurança em traje pesado, com fases, numa sala de chefão ao fim do setor | Testes das fases; a fumaça vence o chefão sem erro |
| 3.4 Memórias 1 a 7 e falas da Voz | Gatilhos da bíblia (primeira reimpressão, avanço, metade do setor, chefão). Voz por evento. Ilustração e narração provisórias | Testes dos gatilhos e da regra de avanço; a fumaça exibe memória e fala |
| 3.5 Loop completo e ajuste | Menu mínimo, progresso salvo (memórias, recordes), tentativa de ponta a ponta, salas restantes, ajuste de dificuldade e duração | Fumaça de uma tentativa completa |
| 3.6 Teste com outra pessoa | Build para Windows e roteiro de observação | Outra pessoa joga 1 hora e quer continuar (aceite do dono) |

## Regras de corte

**Fica de fora:** celular, consolas, multijogador, dublagem com atores, geração procedural de história, mecânicas novas depois da etapa 3.

**Quando parar e repensar:**

- Se a etapa 1 não ficar divertida em 3 semanas, muda-se o modelo de combate antes de fazer qualquer arte.
- Se a etapa 2 não chegar a um visual convincente, testa-se um kit comprado antes de seguir.

**Ordem de corte, se o prazo apertar:**

1. Narração das memórias vira só texto.
2. Salas por setor caem de 12 para 8.
3. Elites caem de 9 para 3, uma por setor.
4. Inglês fica para depois do lançamento.
5. Setores 2 e 3 fundem-se num só, com 2 chefões.

A história, as memórias e os três desfechos não entram na lista de corte.
