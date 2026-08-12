# Diverge Report - Narrow UI e Runtime Fixes

## Objetivo

Consolidar a direção aprovada para estreitamento da interface e correções de runtime em Heal, hotkeys e Push Loot. Este documento registra escopo, alternativas, critérios e riscos; nenhuma alteração de código faz parte desta etapa.

## Pedido explícito do usuário

O usuário aprovou diretamente os seguintes requisitos:

- O `Form` deve ter largura lógica máxima de `330` em escala de `100%` de DPI.
- A interface deve usar layout vertical, cards e rolagem para manter todos os controles acessíveis.
- A interface estreita não deve usar rail lateral.
- Heal deve ser corrigido porque atualmente não chama `Start` nem reconcilia o estado de execução.
- `GlobalHotkeyManager` deve ser corrigido para não permanecer com handle zero após falha parcial ou recriação.
- A captura deve possuir fallback local quando o hook estiver indisponível.
- `PushLootSettings.Enabled` deve ser persistido e iniciar com default `false`.
- O checkbox de Push Loot somente arma ou desarma a função e nunca a executa.
- Push Loot somente pode executar pela hotkey e apenas quando estiver marcado como habilitado.
- `Tools` e `Hotkeys` devem editar e exibir o mesmo binding de Push Loot.

O pedido explícito constitui aprovação humana e fundamenta um gate `GO`.

## Direção de UI

- A largura máxima de `330` é uma dimensão lógica avaliada no DPI de referência de `100%`, e não uma garantia de `330` pixels físicos em outras escalas.
- O conteúdo deve ser reorganizado em fluxo vertical, com cards empilhados e rolagem vertical quando a altura disponível não comportar todos os controles.
- Não deve existir rail lateral de navegação, ações ou status. A remoção do rail não autoriza remover destinos, comandos ou feedback necessários.
- Cards não podem depender de largura horizontal excedente, rolagem horizontal ou clipping para expor campos e ações.
- Ordem visual, foco por teclado, labels e estados devem continuar inequívocos na composição estreita.

## Direção de runtime

### Heal

- Habilitar Heal deve alcançar o runtime por uma chamada efetiva de `Start` ou por uma reconciliação equivalente que assegure o estado iniciado.
- A reconciliação deve comparar configuração e estado real, iniciando Heal quando habilitado e ainda não iniciado e interrompendo-o quando desabilitado e ainda ativo.
- A operação deve ser idempotente: reconciliações repetidas não podem criar loops, workers ou subscriptions duplicados.
- Inicialização, carregamento de configuração, alteração do checkbox e recriação dos componentes relevantes devem convergir para o mesmo estado.
- Falhas de início ou parada não podem ser mascaradas por um estado visual incorreto.

### GlobalHotkeyManager

- O manager deve possuir um handle válido antes de registrar ou reconciliar hotkeys.
- Falha parcial de criação ou registro não pode deixar o manager permanentemente associado a handle zero.
- Após descarte ou recriação do recurso nativo, o handle e os registros devem ser restabelecidos ou a falha deve ser reportada de modo seguro e recuperável.
- O estado interno somente pode declarar uma hotkey ativa quando o recurso nativo correspondente estiver válido e registrado.
- Repetir a reconciliação após falha parcial deve permitir recuperação sem registros duplicados ou perda silenciosa do binding anterior.

### Captura de binding

- O hook continua sendo o mecanismo preferencial de captura.
- Quando o hook estiver indisponível, o editor deve oferecer captura local enquanto a aplicação ou o controle apropriado possuir foco.
- O fallback local é somente de captura para edição; ele não substitui o registro nem a execução global da hotkey.
- A UI deve informar a limitação de escopo do fallback e não pode apresentar uma captura local como prova de registro global bem-sucedido.
- Confirmação, cancelamento, perda de foco, navegação, fechamento e erro devem encerrar o modo de captura sem deixar estado residual.

### Push Loot

- `PushLootSettings.Enabled` é a fonte persistida do estado armado e possui default seguro `false` para configuração nova, ausente ou sem essa propriedade.
- Marcar o checkbox somente persiste e reconcilia `Enabled = true`; desmarcar somente persiste e reconcilia `Enabled = false`.
- Alterar o checkbox nunca executa Push Loot, nem direta nem indiretamente como efeito da reconciliação.
- A única origem de execução é o acionamento da hotkey de Push Loot.
- Mesmo com hotkey registrada, a ação deve ser ignorada quando `Enabled` for `false`.
- `Tools` e `Hotkeys` são duas superfícies para um único binding canônico. Alterar uma deve atualizar a outra e o registro efetivo sem criar cópias divergentes.

## Alternativas consideradas

### Navegação estreita

- **Rail lateral comprimido:** rejeitado porque consome largura útil e contraria o requisito explícito de não usar rail.
- **Layout horizontal com controles menores:** rejeitado por elevar risco de clipping, baixa legibilidade e alvos de interação inadequados.
- **Fluxo vertical com cards e scroll:** aprovado por preservar acesso em largura lógica máxima de `330`.

### Captura sem hook

- **Bloquear toda edição:** rejeitado porque uma indisponibilidade do hook impediria a configuração.
- **Tratar captura local como hotkey global:** rejeitado porque cria uma promessa operacional falsa.
- **Fallback local focado, com limitação explícita:** aprovado como degradação segura apenas para captura.

### Habilitação de Push Loot

- **Executar ao marcar:** rejeitado por misturar configuração com ação e possibilitar entrada inesperada.
- **Executar por botão e hotkey:** fora do escopo aprovado; a única origem de execução é a hotkey.
- **Checkbox arma; hotkey executa se armado:** aprovado.

## Critérios de validação

- Em `100%` de DPI, a largura lógica externa do `Form` não excede `330` durante abertura e uso normal.
- Todos os destinos, cards, campos, ações, estados e mensagens permanecem acessíveis sem rail e sem rolagem horizontal.
- A rolagem vertical alcança o primeiro e o último controle por mouse, teclado e mecanismos usuais de acessibilidade.
- Em escalas de DPI suportadas, não há clipping, sobreposição, texto truncado de forma impeditiva ou controles inacessíveis; a medida deve respeitar unidades lógicas e físicas documentadas pela plataforma.
- Habilitar Heal inicia o runtime; desabilitar interrompe; carregar configuração e recriar a superfície reconciliam corretamente; repetições não duplicam execução.
- Uma falha parcial do `GlobalHotkeyManager` seguida de nova tentativa ou recriação não mantém handle zero e não produz registros duplicados ou estado ativo fictício.
- Com hook disponível, a captura normal permanece funcional; sem hook, a captura local funciona sob foco e informa sua limitação.
- `PushLootSettings.Enabled` persiste após reinício, com default `false` quando ausente.
- Marcar ou desmarcar Push Loot gera zero execuções da ação.
- Pressionar a hotkey gera zero execuções quando desmarcado e uma execução quando marcado e quando os demais pré-requisitos operacionais forem válidos.
- Editar o binding em `Tools` ou `Hotkeys` resulta no mesmo valor exibido, persistido e registrado nas duas superfícies, inclusive após reinício.
- Falhas de registro, persistência ou recriação preservam um estado coerente e observável, sem indicar sucesso inexistente.

## Riscos

- **DPI:** misturar pixels físicos, unidades lógicas e autoscaling pode fazer o `Form` ultrapassar a largura pretendida, cortar cards ou introduzir scroll horizontal. Mudança de DPI entre monitores também pode disparar relayout e recriação de handle.
- **Recriação de handle:** alterações de DPI, ciclo de vida do `Form` ou propriedades nativas podem invalidar o handle usado por hotkeys; registros antigos precisam ser liberados e reconciliados com o novo handle.
- **UIPI:** um processo de menor integridade pode não conseguir enviar ou injetar entrada em um cliente de maior integridade. Captura ou registro local bem-sucedido não prova que a ação chegará ao cliente.
- **Cliente elevado:** quando o cliente alvo estiver elevado e a aplicação não, Push Loot ou outras entradas podem ser bloqueadas. A falha deve ser segura, visível e não pode ser reportada como execução concluída.
- **Hook indisponível:** políticas de segurança, conflito, privilégio ou falha nativa podem impedir o hook. O fallback local depende de foco e pode não observar combinações reservadas pelo sistema.
- **Falha parcial:** criar recurso nativo e falhar durante registros pode deixar estado misto se o rollback e a reconciliação não forem completos.
- **Persistência:** arquivos ausentes, antigos, parciais ou corrompidos não podem habilitar Push Loot por acidente; o default seguro é `false`.
- **Bindings divergentes:** estado local independente em `Tools` e `Hotkeys` pode registrar uma combinação e exibir outra.
- **Execução acidental:** handlers compartilhados entre checkbox e comando podem executar Push Loot durante alteração ou carregamento da configuração.

## Saída da divergência

A direção está definida e possui aprovação humana explícita. Os riscos de DPI, UIPI e cliente elevado não bloqueiam o início, mas seu tratamento e os critérios acima são obrigatórios para considerar a futura implementação concluída.
