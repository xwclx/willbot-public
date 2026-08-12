# Decision Gate - Narrow UI e Runtime Fixes

## Decisão: GO

**Confiança: Alta.** O pedido explícito do usuário constitui aprovação humana para prosseguir com a direção documentada. Este gate aprova o escopo e os critérios; nenhuma alteração de código é autorizada ou realizada nesta etapa documental.

## Escopo aprovado

1. **Form estreito:** largura lógica máxima de `330` no DPI de referência de `100%`.
2. **Composição:** layout vertical, cards empilhados e rolagem vertical, sem rail lateral e sem dependência de rolagem horizontal.
3. **Heal:** corrigir o fluxo que não chama `Start` nem reconcilia o estado real; habilitação, desabilitação, carga e recriação devem convergir de modo idempotente.
4. **GlobalHotkeyManager:** impedir handle zero persistente após falha parcial ou recriação e reconciliar corretamente recurso nativo e registros.
5. **Captura:** manter hook como caminho preferencial e usar captura local focada quando o hook estiver indisponível, sem confundir esse fallback com execução global.
6. **Push Loot Enabled:** persistir `PushLootSettings.Enabled` com default seguro `false`.
7. **Checkbox de Push Loot:** somente armar ou desarmar; nunca executar a ação.
8. **Execução de Push Loot:** somente pela hotkey e somente quando `Enabled` estiver marcado, além dos demais pré-requisitos operacionais.
9. **Binding único:** `Tools` e `Hotkeys` devem compartilhar o mesmo binding canônico, persistido, exibido e registrado.

## Invariantes obrigatórios

- A ausência do rail não remove destinos, controles, estado ou feedback necessários.
- Nenhum controle essencial fica inacessível por clipping ou rolagem exclusivamente horizontal.
- Reconciliações repetidas de Heal não criam execução duplicada.
- O estado visual de Heal não pode indicar execução quando o runtime falhou ao iniciar.
- O manager não pode declarar registro ativo com handle zero, inválido ou já destruído.
- A recriação do handle deve resultar em registros válidos no novo recurso ou em falha explícita e recuperável.
- O fallback local somente captura combinações enquanto há foco apropriado e nunca é apresentado como substituto do registro global.
- Configuração ausente ou incompleta nunca habilita Push Loot implicitamente.
- Mudança do checkbox produz zero operações de Push Loot.
- Evento de hotkey com `Enabled = false` produz zero operações de Push Loot.
- `Tools` e `Hotkeys` não mantêm bindings independentes.

## Critérios de aceite

- Em `100%` de DPI, o `Form` permanece em largura lógica máxima de `330` durante abertura, navegação e atualização de conteúdo.
- A interface inteira é utilizável sem rail, com cards em fluxo vertical e acesso ao conteúdo por scroll vertical.
- Não há clipping impeditivo, sobreposição ou controles inacessíveis em `100%` e nas demais escalas de DPI declaradas como suportadas.
- Troca de monitor ou DPI não deixa layout corrompido nem hotkeys associadas a handle inválido.
- Heal inicia ao ser habilitado, para ao ser desabilitado e recupera o estado correto após carga e recriação, sem workers ou subscriptions duplicados.
- Testes de falha parcial e recriação comprovam que `GlobalHotkeyManager` recupera um handle válido ou informa falha, sem estado ativo fictício.
- A captura por hook funciona no caminho normal; com hook indisponível, a captura local funciona com foco, encerra com segurança e comunica a limitação.
- `PushLootSettings.Enabled` inicia em `false` quando ausente e mantém o valor confirmado após reinício.
- Marcar ou desmarcar o checkbox nunca dispara Push Loot.
- A hotkey dispara Push Loot exatamente uma vez quando habilitado e zero vezes quando desabilitado, desde que os demais requisitos da ação sejam satisfeitos.
- Alterações do binding em `Tools` aparecem em `Hotkeys`, e vice-versa, com o mesmo valor após persistência, reconciliação e reinício.

## Riscos aceitos com condição

- **DPI:** aceito somente com validação de unidades lógicas em `100%`, escalas suportadas e transição entre monitores. Clipping, scroll horizontal obrigatório ou largura lógica acima de `330` em `100%` bloqueiam a entrega.
- **UIPI:** aceito como restrição da plataforma, desde que bloqueios por nível de integridade sejam detectados ou diagnosticáveis e nunca reportados como sucesso.
- **Cliente elevado:** aceito sob condição de teste explícito com aplicação e cliente em níveis de elevação iguais e diferentes. Entrada bloqueada deve falhar com segurança e feedback observável.
- **Recriação de handle:** aceita sob condição de reconciliar registros no novo handle e impedir handle zero persistente, vazamentos e registros duplicados.
- **Fallback local:** aceito como degradação de captura sob foco, não como garantia de hotkey global nem como contorno de UIPI.

## Fora de escopo

- Adicionar rail alternativo ou manter rail comprimido.
- Usar captura local para executar hotkeys globalmente.
- Contornar proteções de UIPI ou diferenças de integridade do Windows.
- Executar Push Loot por checkbox, botão adicional ou carregamento da configuração.
- Criar bindings independentes de Push Loot para `Tools` e `Hotkeys`.
- Qualquer alteração de código nesta etapa.

## Aprovação do gate

**GO aprovado pelo pedido explícito do usuário.** A futura implementação está liberada dentro do escopo acima. O atendimento aos critérios de UI, runtime, DPI, UIPI e cliente elevado é obrigatório antes da conclusão.
