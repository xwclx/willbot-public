# Decision Gate - Narrow UI e Runtime Fixes

## Decisao: SHIP

A entrega esta aprovada. A UI estreita, as correcoes de runtime e a persistencia v11 atingiram os criterios definidos no discovery.

## Criterios atendidos

- Build oficial e suite completa de smokes concluidos com sucesso.
- Schema v11 com `PushLootSettings.Enabled` persistido e default `false`.
- Heal reconciliado com inicio efetivo por `Start`.
- `GlobalHotkeyManager` com receiver e handle independentes das falhas parciais do `Form`.
- Captura por hook com fallback local dos modifiers.
- Janela default `330x720`, minimo `320x560` e largura maxima `330`.
- Seletor dos sete modulos, cards verticais e scroll somente vertical.
- Metricas `Content=304`, `Clipping=0`, `Overflow=7` e `EndReachable=7`.

## Aprovacao

**SHIP.** Nao ha bloqueadores abertos para este escopo.
