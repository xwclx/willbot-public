# Diverge Report - Heal, Hotkeys e Push Loot

## Objetivo

Consolidar a direção de refinamento da interface e das automações antes da implementação, cobrindo UX, arquitetura, segurança operacional, migração e QA. Este documento não autoriza alterações de código.

## Achados de UX

- Os ícones atuais foram rejeitados. A nova direção é pixel-art refinada, descrita como `18-bit`, com maior riqueza de paleta, leitura clara em tamanho reduzido e fundos individuais coerentes com cada função.
- Os novos ícones devem ser autorais e não podem copiar assets existentes ou proprietários.
- `General` deve representar somente o fluxo de envio ao cliente anexado. A UI não deve exibir os estados ou opções `Minimizada` e `Último envio`.
- `Magias` deve ser renomeada para `Heal` e comunicar visualmente a ordem de prioridade `1 -> 2 -> 3`.
- Cada regra de Heal precisa deixar claros o limiar de vida, o requisito de mana e sua prioridade.
- `Fishing` e `Trainer` devem ser compactados para reduzir espaço ocioso sem prejudicar legibilidade, estado de execução ou controles essenciais.
- A navegação passa a ter uma 7ª página, `Hotkeys`, mantendo apenas um painel de conteúdo visível por vez.
- As hotkeys devem ser configuráveis e apresentar tanto a tecla atribuída quanto conflitos ou falhas de registro.
- `Pause All Except Heal` precisa indicar inequivocamente se está pausado ou ativo e não pode sugerir que Heal será interrompido.
- `Push Gold` deve ser renomeado para `Push Loot` e ficar em `Tools`.
- `Push Loot` usa como origem a posição física atual do cursor e um destino configurado e persistido.

## Achados de arquitetura

### General e envio

- Todo envio de `General` deve usar `PostMessage` para o cliente anexado, sem ramificação baseada em janela minimizada ou registro de último envio na interface.
- O estado de anexo deve ser validado imediatamente antes do envio; handle ausente, inválido ou trocado deve produzir falha segura e observável.
- A remoção de `Minimizada` e `Último envio` é uma simplificação de apresentação e estado, não uma autorização para perder diagnóstico técnico em logs.

### Heal

- `Heal` deve modelar até três regras ordenadas, com prioridade estrita `1`, depois `2`, depois `3`.
- A execução de cada regra depende de um `mana gate`: a regra só é elegível quando a mana satisfaz o mínimo configurado.
- Em um mesmo ciclo, o supervisor deve avaliar as regras em ordem e executar a primeira regra elegível, evitando disparos duplicados ou inversão de prioridade.
- A unidade de mana e a forma exata das condições ainda são decisões bloqueantes.

### Supervisor e pausa

- `Pause All Except Heal` exige Heal coexistente com os demais módulos; exclusividade mútua entre Heal e outros módulos inviabilizaria o requisito.
- Um supervisor central deve controlar estados de execução, pausa e retomada, preservando os enables configurados e mantendo Heal fora da pausa global seletiva.
- O supervisor deve serializar ações que disputem o mesmo recurso de entrada para impedir interleaving inseguro entre Heal, Fishing, Trainer e Push Loot.
- Parada de emergência e pausa operacional precisam permanecer conceitos separados.

### Hotkeys

- A 7ª página deve centralizar atribuição, persistência, validação e feedback das hotkeys configuráveis.
- O registro deve detectar duplicidade interna e conflito externo antes de ativar uma atribuição.
- A estratégia para conflito com outra aplicação ainda precisa ser definida: recusa explícita ou fallback por hook.
- Defaults e migração devem ser determinísticos para não alterar silenciosamente comandos já conhecidos pelo usuário.

### Push Loot

- A função deve residir em `Tools` sob o nome `Push Loot`.
- A origem é dinâmica e corresponde ao ponto físico do cursor no instante do acionamento; não deve ser persistida como coordenada fixa.
- O destino deve ser configurável e persistido, com sistema de coordenadas e contexto de cliente definidos explicitamente.
- A sequência pretendida de gesto, limites da origem e defaults ainda dependem de confirmação humana.

## Riscos

- A expressão visual `18-bit` é ambígua como especificação técnica; sem referências aprovadas, pode haver retrabalho apesar da direção estética estar clara.
- Fundos individuais muito detalhados podem reduzir contraste e reconhecimento dos ícones em escala pequena.
- `PostMessage` pode ter semântica diferente de entrada física conforme cliente, foco, versão ou mecanismo de captura.
- Handle reciclado ou cliente reanexado pode direcionar mensagens ao destino errado se a identidade da janela não for revalidada.
- Regras de Heal com limiares sobrepostos podem produzir starvation das prioridades inferiores ou spam da prioridade superior.
- Unidade de mana ambígua pode causar bloqueio indevido ou consumo inseguro de recursos.
- Pausa e retomada sem uma máquina de estados central podem reativar módulos que estavam desabilitados antes da pausa.
- Concorrência entre Heal e módulos que simulam entrada pode corromper sequências de teclado ou mouse.
- Hotkeys globais podem falhar por conflito externo, privilégios, layout de teclado ou teclas reservadas.
- Substituir `F12` sem uma rota fixa de emergência pode remover o mecanismo de interrupção conhecido.
- Capturar a origem física do cursor fora do cliente pode arrastar conteúdo de outra aplicação.
- Coordenadas persistidas podem ficar inválidas após mover ou redimensionar o cliente, alterar DPI, monitor ou escala.
- Um drag incompleto pode deixar o botão esquerdo pressionado; cancelamento e falha devem sempre garantir `mouse up`.
- Renomear páginas e configurações sem migração pode perder preferências existentes ou criar chaves duplicadas.

## Migrações

- Migrar o rótulo e a identidade de `Magias` para `Heal`, preservando configurações compatíveis somente quando o mapeamento for inequívoco.
- Migrar `Push Gold` para `Push Loot` em `Tools`, incluindo configuração de destino persistido; não migrar uma origem fixa antiga para a nova origem dinâmica.
- Remover da UI e do estado apresentacional de `General` as opções `Minimizada` e `Último envio`, mantendo logs técnicos necessários à investigação.
- Adicionar a página `Hotkeys` e versionar o esquema de configuração para comportar ações, teclas, defaults e futuras alterações.
- Definir migração explícita de `F12` antes de alterar seu papel; na ausência de decisão humana, preservar comportamento atual.
- Inicializar novas configurações de Pause e Push Loot apenas após aprovação dos defaults, evitando automação ativa por surpresa.
- Validar e normalizar o destino persistido de Push Loot ao carregar; valores incompatíveis com DPI, monitor ou cliente devem ser rejeitados com orientação para recaptura.

## Estratégia de testes

### UX

- Verificar os sete destinos de navegação e garantir exatamente um painel visível por vez.
- Validar ícones em escala real, estados normal/hover/selecionado/desabilitado e contraste dos fundos individuais.
- Confirmar ausência de `Minimizada` e `Último envio` em `General`.
- Confirmar os rótulos `Heal`, `Hotkeys` e `Push Loot`, além da compactação de Fishing e Trainer sem clipping no tamanho mínimo e em DPI suportado.

### Arquitetura e comportamento

- Espionar o canal de mensagens para provar que `General` sempre usa `PostMessage` e sempre aponta para o cliente anexado válido.
- Testar cliente sem anexo, handle inválido, fechamento, reabertura e troca de cliente entre validação e envio.
- Cobrir Heal com cada regra isolada, regras sobrepostas, nenhuma regra elegível, mana exatamente no limite e prioridade superior bloqueada por mana.
- Provar que somente a primeira regra elegível dispara por ciclo e que debounce/cooldown impede repetição indevida.
- Exercitar Pause, Resume, Stop e falhas durante ações; verificar preservação de enables e continuidade exclusiva de Heal durante a pausa seletiva.
- Executar Heal simultaneamente com cada módulo e verificar a arbitragem do supervisor sobre entradas concorrentes.
- Testar atribuição, alteração, remoção, persistência, duplicidade interna, conflito externo e reinício para todas as hotkeys.
- Testar Push Loot com origem dentro, na borda e fora do cliente; destino válido e inválido; DPI e monitores distintos; movimento e redimensionamento da janela.
- Instrumentar a sequência completa do drag e garantir liberação do botão esquerdo em sucesso, timeout, cancelamento, perda de anexo e exceção.

### Migração e regressão

- Carregar configurações da versão anterior e confirmar migração idempotente de nomes e valores compatíveis.
- Confirmar que configurações desconhecidas ou inválidas falham de modo seguro, sem habilitar módulos automaticamente.
- Preservar e executar os smokes existentes de anexo, General, Fishing, Trainer, Tools e parada global.
- Adicionar testes de persistência para destino de Push Loot e mapa de hotkeys, incluindo arquivos ausentes, parciais e corrompidos.

## Saída da divergência

A direção é viável, mas não está pronta para implementação. As ambiguidades funcionais listadas no `decision-gate.md` precisam de respostas humanas antes do GO.
