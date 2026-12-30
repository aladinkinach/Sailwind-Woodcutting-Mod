# Sailwind Woodcutting — TO DO

Versão disponível: 0.2.2 (compilada e executada pelo jogador; 9 de 15 testes confirmados, 6 não confirmados). A 0.2.1 permanece com todos os seus 9 testes confirmados, inclusive bloqueio urbano à noite.  
Última atualização: 30/12/2026

**Regra de desenvolvimento:** analisar os resultados e apresentar propostas ao Aladin; aguardar sugestões e autorização expressa antes de alterar o código ou criar qualquer nova versão. Este documento é apenas uma lista de trabalho.

## Resumo atual — versão 0.2.2

### Configuração atual de teste (atualizada pelo jogador)

- WoodPerTree = 20 lenhas: padrão fixo aprovado pelo jogador, mantido até eventual implementação do rendimento proporcional ao tamanho do tronco.
- MinNpcDistance = 50 m. O jogador alterou diretamente o .cfg, pois distâncias maiores estavam impedindo o corte das árvores. O valor anterior de 200 m permanece registrado somente como configuração histórica observada no Player(7).log; 50 m é o valor de teste atual, ainda não declarado definitivo.
- RegrowMinPlayerDistance = 200 m: parâmetro independente, distância mínima da árvore ao jogador para regeneração discreta. Não foi solicitada alteração desta configuração.
- Verificar em futuras sessões se 50 m protege adequadamente as áreas urbanas sem restringir excessivamente a coleta fora das cidades.

### Alterações implementadas na 0.2.2 — validação em andamento

- [x] Mensagens urbanas (nova mensagem confirmada pelo jogador): dica "No tree cutting in town" e notificação "Tree cutting is prohibited within town limits."; manter distância de NPC no log técnico.
- [x] Regeneração discreta (implementação; teste pendente): após RegrowHours, manter árvore cortada até jogador estar a pelo menos 200 m e fora do campo visual; distância configurável por RegrowMinPlayerDistance = 200. Preservar estado pendente no save e evitar geração duplicada. A ilha realmente descarregada pode apresentar árvores elegíveis naturalmente quando voltar.

### Conversão de madeira e recipientes a bordo (implementação experimental)

- [x] Lumber confirmado pelo Player(7).log: prefab 217, (47) lumber(Clone). Corte confirmado no jogo: 12 lenhas, rendimento provisório.
- [x] Barril de sal vazio: prefab 385, ShipItemSalt e nome exato, 3 lenhas aprovadas. Rendimento confirmado no jogo; barril cheio não pode ser cortado.
- [x] Identificação de logs confirmada pelo Player(8).log: prefab 205, nome 205 (35) logs, ShipItem=True, Good=True, SaveablePrefab=True, native wood=0, verified logs candidate=True. A 0.2.2 já reconhece o item pelo diagnóstico em execução. Chip log M/E (92/93) excluídos.
- [ ] Testar corte de logs no jogo (rendimento configurado provisório 20 lenhas); ainda não houve teste de uma instância comprada.
- [x] Corte de madeira a bordo confirmado com barco parado e durante navegação; lenha permanece após recarregar o save. Fluxo nativo reutilizado, sem modificar a proteção de movimento ou enchimento automático de caixas para esses itens.
- [x] Lenha gerada a bordo utilizada e consumida no fogão, confirmado pelo jogador.
- [x] Consumo da carga original (lumber) confirmado: o item desapareceu após o corte.
- [ ] Ausência de duplicação da lenha/carga não confirmada; validar contagem e persistência após salvar/recarregar.

### Implementado e confirmado

- [x] Corte com e sem collider e remoção visual sem esconder árvores vizinhas.
- [x] Dica nativa Chop tree.
- [x] Preenchimento automático de caixa vazia.
- [x] Persistência das árvores cortadas ao recarregar o save na 0.2.0.
- [x] Sem perda perceptível de FPS relatada na 0.2.0.
- [x] Bloqueio em cidades mesmo à noite, na 0.2.1.
- [x] Produção efetiva de 20 lenhas por árvore, na 0.2.1.
- [x] Preenchimento de caixas parcialmente ocupadas, na 0.2.1.
- [x] Distribuição entre múltiplas caixas e excedente no chão, na 0.2.1.
- [x] Regeneração após uma hora de jogo, na 0.2.1.
- [x] Persistência das árvores cortadas após recarregar o save, na 0.2.1.
- [x] Persistência das lenhas dentro das caixas após salvar e recarregar na 0.2.1.
- [x] Utilização das lenhas nos fogões.
- [x] Corte permitido fora da área urbana protegida.
- [x] Ausência de redução perceptível de FPS na 0.2.1.

### Testes complementares (além dos checklists das versões)
- [ ] Casos específicos adicionais: regeneração ao atravessar meia-noite, retorno à ilha, ausência de duplicação de lenha, interações originais. Testar também a regra de distância/visão já implementada na 0.2.2.

### Nova pendência — machado preso no tronco

- [ ] Investigar prevenção de penetração/soltura do machado no collider de árvore. Jogador relatou conseguir largar o machado dentro do tronco, mas a caixa de colisão interceptou a tentativa de recuperá-lo. Investigar o tratamento de colisões do objeto enquanto segurado, a rotina nativa de largar/soltar e a priorização do raycast de interação. Proposta inicial: testar a sobreposição do volume real do machado com colliders sólidos de árvores antes de permitir soltura; se houver sobreposição, manter na mão e explicar com mensagem contextual. Avaliar também limitar/recuar a posição do machado segurado diante do tronco, para atender ao pedido de não permitir que entre na árvore. Não alterar camadas de colisão globais nem adicionar colliders físicos a árvores decorativas; preservar animação, alcance e corte com/sem collider. Testar soltura junto ao tronco, soltura normal, recuperação, corte e FPS. Causa e solução ainda não verificadas; apresentar a proposta ao jogador antes de modificar código.

### Futuro

- [ ] Rendimento proporcional ao tamanho do tronco (coletar medidas nos logs).
- [x] Padrão fixo WoodPerTree = 20 lenhas aprovado; não alterar até disponibilizar rendimento proporcional.
- [ ] Definir configuração final de regeneração (168 horas de jogo sugeridas) e distância urbana após testes.

As seções abaixo mantêm o histórico técnico e das decisões; os itens deste resumo representam o estado atual.

## Novas solicitações — implementadas na 0.2.0, aguardando testes

- [x] **Indicação contextual de corte (aparecimento confirmado pelo jogador na 0.2.0).** Ao apontar para uma árvore elegível com o machado na mão, mostrar a indicação original de interação do Sailwind (figura do mouse com botão direito destacado e texto descritivo), semelhante à de uma caixa com a ação de abrir. Sugestão de texto: “Chop tree”. Na DLL fornecida, confirmou-se que `LookUI.ShowRicon()` usa o ícone nativo e `controlsText` é um TextMesh; o jogo já mostra “cut” para o machado. Proposta: integrar ao fim de `GoPointer.LateUpdate` e reutilizar esse sistema, respeitando as configurações de dicas do jogo e priorizando os alvos nativos. A indicação exigirá detecção contínua, mas não se deve executar a varredura global dos MeshCombiners a cada quadro; manter cache por cena, atualizar quando necessário e evitar logs por quadro. Ocultar a indicação quando não houver alvo válido ou o machado não estiver equipado.
- [ ] **Distância mínima de NPCs.** Acrescentar parâmetro configurável para impedir o corte de árvores perto de NPCs, reduzindo o corte no centro das cidades e aumentando o realismo. Nome sugerido: `MinNpcDistance`, em metros. **Valor padrão aprovado: `0` metros (restrição desativada por padrão).** O jogador poderá configurar uma distância positiva posteriormente. A DLL confirma classes de NPCs como `NPCAnimations`, `NPCPlayerCol`, `Shopkeeper` e `PortDude`. Proposta: registrar apenas NPCs ativos na cena, eliminar duplicatas e calcular distância horizontal do tronco ao NPC mais próximo, verificando ao iniciar e concluir o corte. Nenhuma busca de NPC quando o valor for zero; confirmar cobertura dos NPCs no jogo. Usar indicação contextual de bloqueio se a integração nativa permitir. A regra é por proximidade, não por limites administrativos da cidade.

## Balanceamento e transporte (decisões/pendências)

- [x] **Produção de lenha por árvore — 20 unidades confirmadas na 0.2.1.** Um barril cortado fornece seis unidades; a árvore deve fornecer quatro vezes essa quantidade, reduzindo a necessidade de derrubar árvores. Implementado na 0.2.0: `WoodPerTree = 24` como padrão, limite 48. Migração única do valor antigo de 5 para 24; outros valores personalizados são preservados. Aguardar teste no jogo. Aladin posteriormente decidiu reduzir para 20, alinhando o rendimento à capacidade da caixa de 20 espaços. Na versão existente, alterar WoodPerTree = 20 no cfg; na 0.2.1, implementado padrão 20 com migração única do padrão anterior (24 ou 5), preservando outros valores personalizados.
- [x] **Caixa vazia já existente — preenchimento automático confirmado pelo jogador na 0.2.0.** O jogador leva uma caixa vazia até a árvore. Se houver uma caixa elegível próxima, depositar a lenha nela automaticamente até sua capacidade; deixar o excedente no chão. Se não houver caixa, deixar toda a lenha no chão. Não gerar uma caixa nova do nada. Investigação da DLL: `CrateInventory.InsertItem(ShipItem)` registra o vínculo de salvamento com a caixa; a rotina nativa aguarda o fim do quadro antes da inserção. A interface usa capacidades de 8, 12, 20 ou 30 espaços, conforme o modelo. Implementado na 0.2.0: usar apenas a caixa vazia, aberta/deslacrada e pertencente ao jogador mais próxima do tronco, dentro de 2 m configuráveis; respeitar a capacidade real, deixar o excedente no chão e não inserir em caixas de modelo desconhecido. O jogador confirmou que uma caixa inteiramente vazia recebe a lenha; qualquer item na caixa impede o preenchimento, conforme a regra implementada. Confirmar a quantidade, o excedente e a persistência pelo teste de jogo. Decisão aprovada: opção 3, aceitar qualquer caixa parcialmente preenchida com espaço livre, mesmo com itens diferentes de lenha. Preservar os itens e preencher todas as caixas elegíveis dentro do raio configurável, por ordem crescente de distância ao tronco, respeitando a capacidade de cada uma e deixando somente o excedente final no chão. Implementado na 0.2.1 sob autorização expressa; teste de caixas parcialmente ocupadas e distribuição entre múltiplas caixas com excedente no chão confirmado pelo jogador.
- [ ] **Produção proporcional ao porte da árvore — ideia aprovada para estudo futuro.** A malha original do tronco está acessível mesmo nas árvores sem collider; é viável registrar altura, dimensões e escala para calibrar uma medida aproximada do porte. Manter 24 unidades fixas inicialmente e coletar medidas no log de cortes, sem ativar ainda o rendimento variável. Sugestões discutidas, não valores definitivos: pequena 12, média 24, grande 36, muito grande 48. Considerar impacto na quantidade de itens físicos, no transporte e na economia do jogo.

## Pendências técnicas anteriores

- [x] Identificar árvores que não possuem collider sólido: confirmado em 0.1.5 no `Player(5).log`, após correção manual do erro de compilação CS0136 (variável contact redeclarada). Três ciprestes sem collider foram detectados geometricamente, desapareceram e geraram cinco unidades de lenha cada. Na primeira varredura havia 17 candidatos sem collider; o log registrou 16 e 15 nas varreduras seguintes. A detecção não acrescenta collider físico. Outras ilhas e tipos ainda podem exigir testes. A correção manual foi incorporada ao código da 0.2.0.
- [ ] Persistência das árvores cortadas e sua regeneração entre sessões e recarregamentos de ilhas. A versão 0.1.5 era restrita à cena carregada; a 0.2.0 comprovou a persistência no carregamento do save (5 registros, 5 remoções reaplicadas). Ainda falta confirmar a regeneração e o retorno à ilha. A DLL confirma que `GameState.modData` é um Dictionary<string,string> serializado no próprio save por `SaveContainer.modData`; `SaveLoadManager.SaveModData` e `LoadModData` são pontos de integração. Proposta: armazenar apenas chave exclusiva do mod, identificar cada árvore pela ilha, hierarquia e coordenadas locais estáveis, guardar dia do corte e reaplicar a remoção ao carregar a ilha antes dos 7 dias. Reaplicar apenas remoção visual, sem gerar lenha novamente; ao retornar após o prazo, restaurar a árvore. Testar save/load, troca de slots e deslocamento entre ilhas em cópia de segurança.
- [ ] Verificar salvamento, recarregamento e uso da lenha produzida em fogões, caso ainda não tenham sido testados expressamente.

## Funcionalidades confirmadas

- [x] Corte de árvores com collider e geração de cinco unidades de lenha.
- [x] Reconhecimento dos tipos `tree_fat` e `tree_fat_002`, com wildcards configuráveis.
- [x] Remoção visual da árvore cortada, preservando as árvores vizinhas, com separação dos grupos de malhas do jogo.
- [x] Sem redução perceptível de FPS durante o teste relatado pelo usuário da versão 0.1.4.
- [x] As funcionalidades anteriores permaneceram inalteradas nos testes relatados.
- [x] Corte e remoção visual de três árvores sem collider, na versão 0.1.5 corrigida manualmente: 15 lenhas ao todo, conforme o log e o relato do jogador.

## Configuração da nova versão 0.2.0

```ini
ChopSeconds = 6.6
WoodPerTree = 24
RegrowDays = 7
TreeTypes = tree_*
EnableColliderlessTrees = true
ShowChopHint = true
MinNpcDistance = 0
CrateSearchRadius = 2
PersistentTrees = true
ConfigRevision = 2
```

## Testes pendentes da 0.2.0

- [x] Compilar no computador do jogador e confirmar versão 0.2.0 no log. Player(6).log e LogOutput(1).log confirmam inicialização com 24 lenhas, NPC=0, caixa=2 m, persistência e dica ativadas.
- [ ] Verificar 24 peças de lenha, corte de árvores com e sem collider, desaparecimento e vizinhas.
- [x] Verificar aparecimento do ícone nativo "Chop tree": confirmado pelo usuário.
- [ ] Confirmar desaparecimento da dica ao retirar a mira e interação com objetos normais.
- [x] Caixa vazia: preenchimento automático confirmado pelo usuário. Caixa com um item recebe zero lenhas, conforme implementação.
- [ ] Verificar capacidade, excedente no chão, retirada de lenha e uso no fogão.
- [x] Carregar o save e reaplicar remoção das árvores: os dois logs confirmam 5 registros carregados no slot 2 e 5 árvores removidas na ilha 15 (dia de corte 382), sem geração de lenha registrada na restauração.
- [ ] Confirmar preservação das lenhas nas caixas/chão, retorno à ilha e regeneração após sete dias de jogo. Testar em cópia de segurança.
- [ ] Testar distância de NPC com valor positivo; retornar a 0.
- [x] Observar FPS: jogador não percebeu redução na versão 0.2.0.
- [ ] Coletar diagnósticos do tamanho das árvores.

A 0.2.0 foi criada sob autorização expressa do Aladin. Revisão estática de sintaxe lexical, referências da DLL e integridade do ZIP realizada. O ambiente não dispõe do compilador C# nem das bibliotecas completas do jogo: não foi feita compilação real nem execução. O tamanho variável de produção fica em estudo; apenas a medição aproximada do tronco foi adicionada.

## Resultado dos testes de 30/12/2026

O jogador relatou que aparentemente tudo está certo. Player(6).log e LogOutput(1).log mostram a versão correta e nenhum erro atribuído diretamente ao Woodcutting. Confirmadas as cinco remoções reaplicadas: tree_fat_002, tree_fat (13), tree_cypress (2), tree_cypress (12) e tree_cypress (16). Os logs desta sessão não contêm novos eventos de corte ou inserção em caixas; falta confirmar esses resultados individualmente, a dica visual e o rendimento. Nenhuma nova versão do mod foi criada.

### Confirmação posterior do jogador

O ícone Chop tree apareceu; a caixa vazia recebeu a lenha, enquanto a caixa com qualquer item não recebeu nada e toda a lenha foi para o chão. Não percebeu redução de FPS. Manter a versão 0.2.0 enquanto discutimos a política de preenchimento de caixas parcialmente ocupadas.

## Decisões de balanceamento e configuração de teste (30/12/2026)

- [x] Preencher qualquer caixa com espaço disponível, independentemente do tipo de item que já contém (opção 3 aprovada). Ex.: caixa de 20 espaços com 3 itens recebe 17 lenhas; 3 produzidas ficam no chão. Não remover os itens originais. Aladin também aprovou preencher múltiplas caixas dentro de 2 m, da mais próxima à mais distante, até esgotar as 20 lenhas ou os espaços disponíveis. Ex.: se a primeira tiver 8 espaços livres e a segunda 10, distribuir 8 e 10 e deixar 2 no chão.
- [x] Rendimento fixo de 20 lenhas por árvore, novo padrão aprovado; a versão 0.2.0 permite mudar WoodPerTree de 24 para 20 diretamente no cfg.
- [ ] Teste de proximidade de NPCs com MinNpcDistance = 50 metros. Pode ser executado já na versão 0.2.0 pelo cfg. Distância definitiva fica a definir após teste; o padrão anteriormente aprovado era 0.
- [x] Regeneração após uma hora confirmada na 0.2.1. Investigação na DLL confirmou que Sun.sun.globalTime é um campo float público (relógio global do jogo em horas); Sun.Update subtrai 24 e incrementa GameState.day na mudança de dia. Proposta: guardar dia e hora, medir tempo decorrido do jogo como dia × 24 + hora, adicionar configuração em horas (1 para teste, 168 para 7 dias). Aladin confirmou uma hora **dentro do jogo**, não uma hora real. A configuração definitiva poderá ser 168 horas (sete dias de jogo); 1 hora será usada no teste. A versão 0.2.0 guarda apenas dia inteiro e RegrowDays tem mínimo efetivo de 1; não basta colocar fração no cfg. Considerar migração dos registros antigos que não possuem horário exato; testar em cópia do save.

Nenhuma alteração no código ou nova versão até autorização expressa.

## Versão 0.2.1 — implementada em 30/12/2026

Autorização expressa recebida. Código criado a partir do pacote 0.2.0 já testado. A 0.2.1 foi instalada e testada pelo jogador; resultados específicos registrados abaixo.

```ini
ChopSeconds = 6.6
WoodPerTree = 20
RegrowHours = 1
TreeTypes = tree_*
EnableColliderlessTrees = true
ShowChopHint = true
MinNpcDistance = 50
CrateSearchRadius = 2
PersistentTrees = true
ConfigRevision = 3
```

Implementado:
- Todas as caixas compradas e deslacradas, com espaços livres dentro do raio, recebem lenha por ordem de distância; conteúdo original preservado. Excedente no chão.
- Registro de hora global + dia do jogo; RegrowHours substitui RegrowDays. Intervalo de teste 1 hora de jogo; 168 para sete dias.
- A migração do formato de salvamento preserva o índice antigo com o dia e grava horário em chave exclusiva adicional. Para árvores antigas sem hora, utiliza o último horário plausível do dia de corte ou a hora atual se cortadas no mesmo dia. Registros antigos vencidos podem fazer árvores reaparecer sob o prazo de teste, sem produzir lenha.
- Migração única dos padrões prévios 24/5 para 20 e NPC 0 para 50, preservando outros valores.

Testes específicos ainda pendentes:
- [x] Jogador relatou funcionamento da 0.2.1 após instalação. Ainda não enviou o log desta versão.
- [x] Preenchimento de caixas parcialmente ocupadas e distribuição entre múltiplas caixas com excedente no chão confirmados pelo jogador (não foram fornecidas as contagens por caixa do teste).
- [x] Bloqueio de corte na cidade confirmado pelo jogador inclusive após anoitecer, quando os NPCs não estão visíveis. Corte fora da área urbana confirmado posteriormente pelo jogador; cobertura em diferentes ilhas pode ser verificada em testes complementares.
- [x] Regeneração após 1h de jogo confirmada.
- [ ] Confirmar caso específico de atravessar meia-noite.
- [x] Persistência das árvores cortadas após recarregar o save confirmada.
- [x] Persistência das lenhas nas caixas confirmada pelo jogador.
- [ ] Confirmar caso específico de retorno à ilha e ausência de duplicação.
- [x] Ausência de redução perceptível de FPS confirmada na 0.2.1.
- [ ] Verificar eventuais interações originais em testes complementares.

Revisão lexical/estrutural, verificação de Sun.sun.globalTime e da ordem dos hooks de save/load na DLL, e testes de modelo de distribuição e tempo concluídos. Não houve compilação C# real nem execução do jogo neste ambiente. Manter produção variável por porte para etapa futura.

## Ajuste de mensagem — solicitado após teste da 0.2.1 (implementado na 0.2.2)

- [x] Trocar a dica contextual de bloqueio de "Too close to NPC" por "No tree cutting in town" (ou texto semelhante aprovado). Trocar também notificações ao iniciar e concluir o corte por "Tree cutting is prohibited within town limits." Manter a mensagem técnica de distância somente no log. O jogador confirmou que a regra atual impediu o corte mesmo à noite, quando os NPCs haviam se retirado, comportamento desejado para proteção urbana. Não alterar o mecanismo MinNpcDistance nem presumir limites administrativos reais: trata-se de uma aproximação da área urbana por NPCs. Não criar nova versão sem autorização.

## Regeneração discreta — solicitada após 0.2.1 (implementada na 0.2.2)

- [x] Evitar reaparecimento das árvores diante do jogador. Regra aprovada para teste: o prazo RegrowHours torna a árvore elegível, mas a regeneração visual na cena carregada só ocorre quando (1) prazo cumprido, (2) distância mínima significativamente maior do jogador (o usuário rejeitou 30 m e sugeriu 200–500 m; 200 m aprovado para teste, ajustável posteriormente para 500 m ou outro valor; parâmetro RegrowMinPlayerDistance, em metros), (3) o volume aproximado da árvore está fora do campo de visão da câmera. Usar teste conservador do frustum com os limites originais da árvore, inclusive se o tronco/folhagem estiver parcialmente visível; não exigir raycast de oclusão para esta etapa. Na ausência de câmera/posição do jogador válida, aguardar. Manter o estado cortado e seu registro persistente enquanto o jogador estiver perto ou olhando, mesmo depois de vencido; nunca liberar novo corte antes da regeneração efetiva. Árvores cuja ilha esteja realmente descarregada podem reaparecer naturalmente ao retornar após o prazo; verificar diferenças entre descarregamento e ocultação pelo sistema de cenário. Considerar a interação com salvar/carregar: manter registros de regeneração adiada, sem produzir lenha ao restaurar o estado. Testar olhando para a árvore, olhando para o lado a curta distância, afastando-se sem olhar e ao voltar à ilha. Não criar nova versão até aprovação expressa.

## Checklist interativo — resultados enviados pelo jogador (0.2.1)

- [x] Produção de 20 lenhas por árvore
- [x] Preenchimento de caixas parcialmente ocupadas
- [x] Distribuição entre múltiplas caixas e excedente no chão
- [x] Regeneração após uma hora de jogo
- [x] Persistência das árvores cortadas após recarregar o save
- [x] Persistência da lenha dentro das caixas
- [x] Utilização da lenha nos fogões
- [x] Corte permitido fora da área urbana protegida
- [x] Ausência de redução perceptível de FPS na 0.2.1

Observações: nenhuma. Segunda submissão do checklist confirmou os quatro itens restantes; 9/9 concluídos, preservando as cinco confirmações anteriores. Nenhuma nova versão criada, conforme solicitação expressa.

## Conversão de itens em lenha a bordo — histórico da solicitação

- [ ] Suporte a lumber, logs e barril de sal vazio, inclusive dentro do barco; proposta a discutir antes de criar nova versão. A restrição de área urbana MinNpcDistance continua exclusiva do corte de árvores, não da madeira já comprada/propriedade do jogador.
- Investigação na Assembly-CSharp.dll fornecida: ShipItem.firewoodAmount é campo público inteiro, e ShipItemAxe.CanChop(ShipItem) exige item vendido (sold) e firewoodAmount positivo. A função nativa ChopItem usa firewoodAmount para instanciar lenha, registra-a no save e chama ShipItem.DestroyItem. Já checa ShipItemSalt.amount para bloquear barris de sal não vazios. Player(6).log identifica o barril de sal como prefab 385, salt barrel(Clone). Rendimento aprovado de 3 lenhas por barril de sal vazio, devido ao porte menor; o prefab deve ser validado também pelo tipo ShipItemSalt e pelo nome.
- Lumber e logs: nomes/índices exatos não encontrados nos logs fornecidos; chip log (92/93) é instrumento de navegação, não madeira. Obter lista de prefabs de madeira via PrefabsDirectory.directory em diagnóstico restrito (nomes, índices, ShipItem.name, firewoodAmount, massa, Good e componentes) ou solicitar Player.log gerado ao recarregar save com lumber e logs já comprados. Não habilitar corte de qualquer objeto contendo simplesmente a palavra log, nem de instrumentos, peças estruturais, carga de missão, itens não comprados ou recipientes cheios. Confirmar Good.GetMissionIndex < 0 para carga comercial sem missão caso haja componente Good; a DLL confirma que RegisterAsMissionless define -1.
- Preferência técnica: reutilizar o mecanismo nativo do machado habilitando apenas os prefabs/instâncias identificados para rendimento configurável; preservar as validações e as ações normais. A função original também verifica ItemRigidbody.GetBody().velocity com Vector3.zero; testar se corta dentro de barco em movimento. Caso a verificação impeça o uso a bordo, estudar velocidade relativa ao convés/estado de attachment apenas para os novos itens, sem desativar a proteção global. Garantir registro dos itens de lenha, posição segura dentro do barco e consumo único do objeto original, sem duplicação ao recarregar.
- Rendimento aprovado: barril de sal vazio = 3 lenhas (pequeno). Rendimento provisório para discussão, não aprovado: lumber 12, logs 20; ajustar após identificar tamanho dos itens. A possibilidade de usar caixas próximas para armazenar lenha dos novos itens pode ser discutida.

Nenhuma alteração no código nem nova versão nesta etapa; aguardar autorização expressa.


## Versão 0.2.2 — implementação autorizada (30/12/2026)

Autorização expressa: "Não tenho save com o item log. Esse Player.log tem lumber. Depois de ler o log, vamos implementar o que for possível".

- Player(7).log confirmou o prefab **217 (47) lumber(Clone)**, barril de sal 385 e instrumentos chip log M/E (92/93, excluídos). Configuração no log: WoodPerTree=20, MinNpcDistance=200, RegrowHours=1, CrateSearchRadius=2, persistência e dica ativadas. Preservar as preferências, sem nova migração.
- Nova mensagem e regeneração discreta implementadas: distância mínima configurável 200m, volume das malhas fora do frustum, relógio de jogo; registros pendentes preservados após prazo e ao salvar/recarregar. Ilhas ausentes: verificar distância de âncora e estado de carregamento antes de liberar registros vencidos. Ilhas apenas desativadas continuam registradas. Nenhuma lenha gerada na regeneração.
- Novas configurações: [CargoWoodcutting] WoodPerLumber=12 (provisório), WoodPerLogs=20 (provisório), WoodPerEmptySaltBarrel=3 (aprovado); zero desativa a extensão do item. [Woodcutting] RegrowMinPlayerDistance=200. MinNpcDistance permanece o configurado pelo jogador.
- Corte via CanChop/ChopItem nativos, mudança temporária de firewoodAmount somente durante ChopItem; sem alterar permanentemente prefabs. Venda/propriedade, fora de caixas, carga sem missão e barril vazio verificados. Validações de movimento nativas preservadas. Não é usado o mecanismo de caixas para os novos itens.
- Log de diagnóstico do catálogo registra nomes, índices, componentes e rendimento nativo. Habilita logs apenas se houver nome exato logs/wood logs e componentes verificados; nome singular log é apenas diagnóstico. Não se afirma que o prefab logs foi encontrado antes da execução.

### Checklist interativo — resultados enviados pelo jogador (0.2.2)

**9/15 confirmados (60%); 6/15 não confirmados.** Não confirmado significa pendência de confirmação, não necessariamente falha.

- [x] Compilação e inicialização sem erros
- [x] Lumber produz 12 lenhas
- [x] Barril de sal vazio produz 3 lenhas
- [x] Barril de sal cheio não pode ser cortado
- [x] Corte de madeira a bordo com barco parado
- [x] Corte de madeira a bordo durante a navegação
- [x] Lenha gerada a bordo permanece após recarregar o save
- [x] Nova mensagem de proteção urbana
- [ ] Árvore não regenera com jogador a menos de 200 m
- [ ] Árvore não regenera dentro do campo visual
- [ ] Regeneração fora do campo visual e após 200 m
- [ ] Persistência da regeneração adiada
- [ ] Regeneração ao retornar à ilha
- [ ] Corte de logs produz 20 lenhas
- [x] Ausência de redução perceptível de FPS

Observação do jogador: "A caixa de colisão de uma árvore não impediu que eu largasse o machado dentro do tronco da arvore, mas a caixa de colisão impediu que eu o recuperasse. Tem como não deixar o player entrar com o machado na árvore?".

Registrado como nova pendência técnica de colisão/soltura do machado, sem alteração de código. A solução preferencial é investigar o comportamento do machado segurado e uma validação de sobreposição antes da soltura, mantendo os controles originais. Avaliar prevenção de penetração do machado, se viável, sem interferir na animação do corte.

### Testes complementares da 0.2.2 (fora dos 15 do checklist)

- [ ] Confirmar funcionamento da mensagem urbana especificamente à noite, se necessário; o bloqueio noturno em si já foi confirmado na 0.2.1.
- [x] Diagnóstico de logs obtido no Player(8).log: prefab 205 reconhecido pela 0.2.2; corte efetivo permanece pendente.
- [x] Uso da lenha gerada a bordo: jogador confirmou consumo no fogão.
- [x] Consumo do lumber original: jogador confirmou que a carga desapareceu após o corte.
- [ ] Ausência de duplicação: jogador não confirmou; verificar a contagem de lenhas e que a carga não reaparece após salvar/recarregar.
- [ ] Confirmar prazo de 1h combinado com distância e visibilidade, inclusive atravessando a meia-noite.
- [ ] Regressão adicional: produção de 20, caixas, árvores com/sem collider e demais itens do corte nativo. FPS e compilação já confirmados na 0.2.2.
- [ ] Confirmar valores definitivos de lumber e logs e parâmetros urbanos/regeneração.

Os nove resultados confirmados da 0.2.1 permanecem válidos e preservados para aquela versão. A 0.2.2 foi compilada e testada pelo jogador, com nove confirmações até agora. A observação de colisão é nova; não converter nenhum dos seis itens não confirmados em falha. Nenhuma nova versão foi criada nem código modificado. Aguardar novos resultados, discussão de propostas e autorização expressa antes de criar outra versão.


### Ajuste de configuração pelo jogador (30/12/2026)

O jogador informou: "Eu alterei o .cfg para distancia minima dos npcs para 50m, maior que isso impediu de cortar as arvores". Registrar MinNpcDistance = 50 m como configuração de teste vigente, separadamente de RegrowMinPlayerDistance = 200 m. Nenhuma alteração no código, no pacote ou nos resultados confirmados; manter o checklist de 9/15 da 0.2.2 e 9/9 da 0.2.1.


### Player(8).log — diagnóstico e rendimento padrão (30/12/2026)

- Decisão expressa do jogador: WoodPerTree = 20 por padrão, até eventual implementação de rendimento variando com o tamanho da árvore. O código da 0.2.2 já usa 20 como padrão; nenhuma alteração necessária.
- Linha de inicialização confirma 0.2.2, WoodPerTree=20, NPC distance=50, regrow hours=1.00, crate radius=2, persistence=True, hint=True, regrow min player distance=200, off-screen required=True, cargo cutting=True, lumber=12, logs=20, empty salt barrel=3.
- Diagnóstico confirma prefab **205 (35) logs**, ShipItem=True, Good=True, SaveablePrefab=True, native wood=0, verified logs candidate=True. A extensão existente reconhece o prefab, sem necessidade de nova versão para habilitação. O teste de corte de logs (20 lenhas), a bordo/salvamento e o valor definitivo de rendimento ainda não foram confirmados para logs. Prefab 217 (47) lumber e 385 salt barrel confirmados novamente; chip log M/E 92/93 excluídos.
- O save carregado tinha 0 registros de árvores cortadas (slot 2, dia 382, hora 13.544), e não há registros de operações de corte/regeneração nesta sessão. Não há evidência para marcar os cinco testes de regeneração como confirmados.
- Foram encontradas NullReferenceException em rotinas do jogo (EconomyUI, CurrencyExchangeUI, GPButtonSteeringWheel e destruição de chip logs/varas), além de mensagem Fatal do ISA RainCollector. Não há evidência direta de que sejam causadas pelo Woodcutting; não afirmar ausência de erros gerais do jogo. Nenhum registro específico do machado preso no tronco localizado.
- Preservar 9/15 confirmações da 0.2.2 e 9/9 da 0.2.1. Pendência de colisão do machado permanece. Somente diagnóstico adicional e configuração aprovada registrados; sem alteração do código ou nova versão.


### Testes complementares de lenha a bordo — confirmação do jogador

- CONFIRMADO: a lenha gerada a bordo foi consumida no fogão.
- CONFIRMADO: a carga original lumber desapareceu após o corte.
- NÃO CONFIRMADO: ausência de duplicação. Não afirmar que a carga ou lenha jamais duplica ao recarregar até realizar o teste específico. A ausência de confirmação não é evidência de uma duplicação.
- Manter 9/15 confirmações no checklist principal da 0.2.2 e 9/9 da 0.2.1; estas são confirmações complementares. Nenhuma nova versão criada.
