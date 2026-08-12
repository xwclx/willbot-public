# Decision Gate - Compact UI e Hotkey Editor

## Decisão: GO

**Confiança: Alta.** O pedido explícito do usuário constitui aprovação humana para prosseguir com a direção documentada. Este gate aprova os requisitos; não registra nem executa alteração de código nesta etapa.

## Requisitos aprovados

1. **Janela:** tamanho inicial de `640x620` e tamanho mínimo de `620x620`.
2. **Anexo:** combo com largura fixa entre `220` e `250` pixels.
3. **General:** campo de tecla com largura de `120` pixels.
4. **Header:** ações posicionadas imediatamente à direita de `Willbot`.
5. **Compactação:** `Auto Fishing` e `Hotkeys` devem usar composição compacta, preservando legibilidade e acesso aos controles.
6. **Instâncias:** checkboxes sem texto visível, mantendo associação contextual e acessibilidade inequívocas.
7. **Captura:** combinações devem ser capturadas de forma robusta por hook, com encerramento seguro em confirmação, cancelamento, navegação, fechamento ou erro.
8. **Push Loot:** o binding pode ser editado em `Tools` e `Hotkeys`, mas existe como uma única configuração canônica.
9. **Transação:** uma alteração de `Push Loot` somente substitui o binding vigente após validação, registro e persistência bem-sucedidos; em qualquer falha, o valor anterior permanece íntegro e sincronizado nas duas telas.

## Política de segurança aprovada

- `StopAll` deve continuar operacional durante a captura, sem ser confundido com uma atribuição comum.
- Se a combinação atualmente ativa de `StopAll` for pressionada durante a captura, a parada tem precedência sobre o editor e o modo de captura deve encerrar com segurança sem gravar alteração parcial.
- O hook deve ser sempre liberado ao concluir ou abandonar a captura.
- Nenhuma hotkey capturada pode ser executada acidentalmente como efeito da própria edição.

## Confianças e riscos aceitos

- **Alta confiança:** dimensões, posicionamento do header, compactação, checkboxes, mecanismo de captura e modelo único de `Push Loot` derivam de pedido explícito.
- **Risco de Heal clipping:** aceito sob condição de validação no tamanho mínimo; qualquer clipping bloqueia a conclusão da implementação.
- **Risco de DPI:** aceito sob condição de testes nas escalas suportadas; sobreposição ou perda de acesso exige correção antes da entrega.
- **Risco de StopAll durante captura:** mitigado pela precedência de segurança definida acima e por testes dedicados.

## Success metrics

- A aplicação abre em `640x620` e permanece utilizável em `620x620`.
- Heal, `Auto Fishing` e `Hotkeys` não apresentam clipping no tamanho mínimo nem nas escalas de DPI suportadas.
- O combo de anexo permanece entre `220` e `250` pixels e o campo de tecla de `General` mede `120` pixels.
- As ações do header aparecem imediatamente após `Willbot`.
- Os checkboxes das instâncias não exibem texto e continuam identificáveis visualmente e por acessibilidade.
- A captura reconhece corretamente combinações válidas e sempre libera o hook em sucesso, cancelamento ou falha.
- `StopAll` interrompe a execução durante captura, encerra o editor com segurança e não altera o binding em edição.
- `Tools` e `Hotkeys` exibem o mesmo binding confirmado de `Push Loot` após edição ou reinício.
- Em 100% das falhas de validação, registro ou persistência, o binding anterior de `Push Loot` permanece ativo, persistido e igual nas duas telas.

## Aprovação do gate

**GO aprovado pelo pedido explícito do usuário.** A futura implementação deve seguir integralmente os requisitos, a política de segurança e os critérios mensuráveis deste gate.
