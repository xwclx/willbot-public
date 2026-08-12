# Decision Gate - Heal, Hotkeys e Push Loot

## Decisão: GO

**Confiança: Alta.** As respostas humanas foram registradas e os comportamentos, defaults e limites necessários para o refinamento estão definidos. O avanço foi aprovado.

## Respostas humanas aprovadas

1. **Mana por regra:** cada regra de Heal terá um modo de mana independente: `None`, `Percent` ou `Absolute`. `None` desativa o mana gate daquela regra; `Percent` compara o percentual atual de mana; `Absolute` compara os pontos atuais de mana.
2. **Heal:** as regras usam o predicado `HP <= X` combinado com o mana gate configurado. A avaliação respeita estritamente a prioridade `1 -> 2 -> 3` e executa a primeira regra elegível.
3. **Pause:** funciona como toggle entre pause e resume. Pausa tudo, exceto Heal, sem alterar os enables dos módulos; ao retomar, os estados habilitados anteriormente permanecem preservados.
4. **Stop All:** a hotkey padrão é `Shift+F12`. Ela pode ser reconfigurada ou removida, sem tecla de emergência fixa adicional.
5. **Defaults de hotkeys:** Pause e Push Loot não possuem hotkey padrão. Iniciam desabilitados, com configuração zerada, e podem ser configurados na página `Hotkeys`.
6. **Conflitos de hotkey:** se `RegisterHotKey` recusar o registro, a nova configuração também é recusada e a hotkey anterior permanece ativa e persistida. Não haverá fallback por hook.
7. **Push Loot:** cada acionamento da hotkey executa uma única operação (one-shot). A origem é a posição atual do cursor e deve estar dentro da área cliente anexada; fora dela, a operação não inicia. O gesto usa o botão esquerdo, com hold fixo de `250 ms`, arrasta até o destino configurado e solta sem enviar `Enter`.
8. **General:** opera sempre com um cliente anexado e envia por `PostMessage`. Não haverá modo alternativo de envio.
9. **Ordem das páginas:** `General`, `Heal`, `Auto Fishing`, `Trainer`, `Tools`, `Debug`, `Hotkeys`.

## Direção consolidada

- Redesenhar os ícones rejeitados em pixel-art refinada `18-bit`, com fundos individuais, paleta mais rica e assets autorais.
- Remover `Minimizada` e `Último envio` da UI de General.
- Renomear `Magias` para `Heal` e aplicar configuração independente de mana às três regras.
- Compactar Auto Fishing e Trainer.
- Adicionar a 7ª página `Hotkeys` na ordem aprovada.
- Implementar Pause com estado global separado dos enables individuais e com Heal sempre isento da pausa.
- Renomear `Push Gold` para `Push Loot`, movê-lo para `Tools` e persistir seu destino.
- Serializar o gesto de Push Loot e garantir `mouse up` em cancelamentos ou erros.

## Success metrics

- 100% das três regras de Heal permitem selecionar e persistir `None`, `Percent` ou `Absolute` independentemente.
- Em testes de elegibilidade simultânea, Heal executa somente a primeira regra válida na ordem `1 -> 2 -> 3`.
- Pause/Resume preserva 100% dos enables e mantém Heal em execução durante a pausa.
- Na primeira execução, somente `Stop All` possui hotkey: `Shift+F12`; Pause e Push Loot estão desabilitados e sem combinação atribuída.
- A remoção ou reconfiguração de `Stop All` persiste e produz o mesmo estado após reiniciar a aplicação.
- Em 100% das falhas de `RegisterHotKey`, a nova combinação é recusada e a configuração anterior permanece inalterada e funcional.
- Cada acionamento válido de Push Loot produz exatamente um drag esquerdo, com hold de `250 ms`, sem `Enter`.
- Em 100% dos acionamentos com o cursor fora da área cliente anexada, Push Loot não executa entrada de mouse.
- 100% dos envios de General têm cliente anexado e usam `PostMessage`.
- As sete páginas aparecem exatamente nesta ordem: `General`, `Heal`, `Auto Fishing`, `Trainer`, `Tools`, `Debug`, `Hotkeys`.

## Aprovação do gate

**GO aprovado.** Os requisitos estão liberados para refinamento e implementação conforme as respostas humanas e métricas acima.
