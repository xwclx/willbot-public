# Diverge Report - Narrow UI e Runtime Fixes

## Resultado

- Gate de origem: `discovery-diamond/decision-gate.md`, com decisao **GO**.
- Escopo concluido: UI estreita, reconciliacao de Heal, recuperacao do receiver de hotkeys, fallback local de captura e persistencia segura de Push Loot.
- Restricoes preservadas: WinForms, C# 5, .NET Framework 4, sete modulos e nenhuma dependencia externa.

## Opcoes avaliadas

### UI estreita

- Manter o rail lateral foi descartado porque consumia a largura util disponivel.
- Reduzir apenas a janela foi descartado porque produziria clipping e controles inacessiveis.
- Foi escolhido um seletor para os sete modulos, com cards empilhados, fluxo vertical e scroll vertical, sem scroll horizontal.
- A janela converge para default `330x720`, minimo `320x560` e largura maxima `330`.

### Runtime

- Refletir apenas o checkbox de Heal foi descartado porque o master nao iniciava o runtime.
- Foi escolhida uma reconciliacao de inicio e parada, incluindo `Start` quando Heal esta habilitado e ainda nao foi iniciado.
- Vincular o receiver de hotkeys ao handle do `Form` foi descartado porque falhas parciais e recriacoes podiam invalidar o registro.
- Foi escolhido um receiver com handle proprio, independente do `Form`, capaz de permanecer recuperavel apos falhas parciais.

### Captura e Push Loot

- Captura somente por `KeyDown` foi descartada porque `RegisterHotKey` pode impedir que o evento chegue ao editor.
- O hook permanece como caminho principal e a captura local oferece fallback dos modifiers quando o hook nao esta disponivel.
- Push Loot foi consolidado no schema v11 com `Enabled` persistido e default seguro `false`.

## Escolha final

A implementacao combina uma composicao vertical realmente estreita com reconciliacao explicita de runtime e isolamento do receiver nativo. As metricas e os smokes completos confirmam acesso aos sete modulos sem clipping ou rolagem horizontal.
