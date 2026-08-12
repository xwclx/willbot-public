# Diverge Report - Compact UI e Hotkey Editor

## Objetivo

Consolidar a direção aprovada para compactação da interface e edição de hotkeys antes da implementação. Este documento registra requisitos e riscos; nenhuma alteração de código faz parte desta etapa.

## Pedido explícito do usuário

O usuário aprovou diretamente os seguintes requisitos:

- Janela com tamanho inicial de `640x620` e tamanho mínimo de `620x620`.
- Combo de anexo com largura fixa entre `220` e `250` pixels.
- Campo de tecla de `General` com largura de `120` pixels.
- Ações do header posicionadas imediatamente à direita de `Willbot`.
- Painéis `Auto Fishing` e `Hotkeys` compactos.
- Checkboxes das instâncias sem texto, usando o contexto adjacente para identificação.
- Captura robusta de combinações por hook.
- `Push Loot` editável tanto em `Tools` quanto em `Hotkeys`, com um único binding compartilhado e atualização transacional.

O pedido explícito constitui aprovação humana e fundamenta um gate `GO`.

## Direção de UX

- A redução para `640x620`, com mínimo `620x620`, deve preservar legibilidade, navegação e acesso a todos os controles.
- O combo de anexo deve permanecer estável entre `220` e `250` pixels, evitando que ocupe largura desnecessária no header.
- As ações do header devem formar um grupo contínuo logo após `Willbot`, sem espaçadores que as empurrem para a borda oposta.
- Em `General`, o editor da tecla deve usar largura de `120` pixels.
- `Auto Fishing` e `Hotkeys` devem reduzir espaços ociosos e altura de linhas sem remover estado, feedback ou ações necessárias.
- Checkboxes de instâncias não devem repetir texto; sua associação precisa continuar inequívoca por alinhamento, agrupamento, acessibilidade ou contexto adjacente.
- Os dois pontos de edição de `Push Loot` devem mostrar sempre o mesmo valor confirmado.

## Direção técnica

### Captura de hotkeys

- A captura deve usar hook para observar de forma robusta modificadores e tecla principal, inclusive combinações que controles de texto comuns não representam corretamente.
- O modo de captura deve ter ciclo de vida explícito: iniciar, confirmar, cancelar e encerrar, sempre liberando o hook.
- Eventos usados para capturar a combinação não devem acionar a própria ação global durante a edição.
- Combinações incompletas, reservadas ou inválidas devem produzir feedback e não substituir o binding vigente.

### Binding de Push Loot

- `Tools` e `Hotkeys` são duas superfícies de edição para uma única configuração canônica de `Push Loot`.
- A alteração deve ser transacional: validar e registrar a nova combinação antes de substituir o binding ativo e persistido.
- Se captura, validação, registro ou persistência falhar, o binding anterior deve continuar ativo e ambas as telas devem retornar ao mesmo valor confirmado.
- Não devem existir bindings independentes, gravações concorrentes ou estados intermediários divergentes entre as duas páginas.

## Confianças

- **Alta:** o tamanho inicial `640x620` e o mínimo `620x620` foram especificados explicitamente.
- **Alta:** as larguras do combo de anexo (`220-250`) e da tecla de `General` (`120`) foram definidas pelo usuário.
- **Alta:** a posição das ações do header e a compactação de `Auto Fishing` e `Hotkeys` são requisitos aprovados.
- **Alta:** checkboxes sem texto nas instâncias e captura por hook são decisões explícitas.
- **Alta:** `Push Loot` terá um único binding transacional, editável em `Tools` e `Hotkeys`.
- **Média:** a composição completa de `Heal` no novo tamanho depende de validação visual para excluir clipping.
- **Média:** comportamento em diferentes escalas de DPI depende de teste no ambiente gráfico real.
- **Média:** a interação de `StopAll` com um hook de captura exige uma política operacional testada para não eliminar a parada de emergência.

## Riscos

- **Heal clipping:** a largura e a altura mínimas podem cortar regras, labels ou editores de Heal. Compactação não pode tornar configuração ou prioridade inacessível.
- **DPI:** dimensões fixas podem escalar de forma desigual, causar clipping, sobreposição ou ultrapassar o mínimo efetivo em escalas diferentes de 100%.
- **StopAll durante captura:** suprimir todas as hotkeys enquanto o editor captura pode impedir uma parada necessária; permitir propagação irrestrita pode executar `StopAll` quando o usuário pretendia apenas atribuir a combinação.
- Um hook não liberado ao trocar de página, fechar a janela ou ocorrer erro pode manter captura global indevida.
- Checkboxes sem texto podem perder clareza ou nome acessível se dependerem apenas de posição visual.
- Duas superfícies de edição de `Push Loot` podem divergir se atualizarem estado local antes da confirmação transacional.
- Falha após registrar a nova hotkey, mas antes de persistir, pode deixar runtime e configuração em estados diferentes sem rollback.

## Estratégia de validação

- Verificar abertura em `640x620` e redimensionamento até `620x620`, sem clipping, sobreposição ou controles inacessíveis.
- Validar especificamente Heal no tamanho mínimo e nas escalas de DPI suportadas.
- Medir o combo de anexo entre `220` e `250` pixels e o campo de tecla de `General` com `120` pixels.
- Confirmar que as ações do header começam imediatamente à direita de `Willbot`.
- Validar densidade e acesso aos controles de `Auto Fishing` e `Hotkeys` no tamanho mínimo.
- Confirmar checkboxes sem texto visual, mas com associação inequívoca e nome acessível.
- Testar captura por hook com modificadores, cancelamento, troca de página, perda de foco, fechamento e erro.
- Testar `StopAll` antes, durante e depois da captura, confirmando a política de segurança definida no gate.
- Editar `Push Loot` alternadamente em `Tools` e `Hotkeys` e confirmar sincronização imediata após sucesso.
- Simular falhas de validação, registro e persistência para provar que o binding anterior permanece ativo, persistido e exibido nas duas páginas.

## Saída da divergência

A direção está suficientemente definida e possui aprovação humana explícita. Os riscos identificados não bloqueiam o avanço, mas devem ser tratados como critérios obrigatórios de implementação e validação.
