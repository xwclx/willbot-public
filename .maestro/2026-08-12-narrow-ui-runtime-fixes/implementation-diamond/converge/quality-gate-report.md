# Quality Gate Report - Narrow UI e Runtime Fixes

## Veredito: SHIP

- Build oficial concluido com sucesso.
- Suite completa de smokes concluida em verde.
- Nenhum bloqueador permaneceu aberto no escopo aprovado.

## Metricas finais

- `DefaultSize=330x720`.
- `MinSize=320x560`.
- `MaxWidth=330`.
- `Content=304`.
- `Clipping=0`.
- `Overflow=7`.
- `EndReachable=7`.
- Sete modulos acessiveis pelo seletor.
- Scroll vertical presente onde necessario e nenhum scroll horizontal.

## Smokes completos

- Schema v11 e default `PushLootSettings.Enabled=false`.
- Checkbox de Push Loot apenas arma ou desarma; a hotkey respeita o estado habilitado.
- Reconciliacao de Heal com inicio efetivo do runtime.
- Receiver independente e recuperacao do `GlobalHotkeyManager` apos falhas parciais.
- Captura normal por hook e fallback local dos modifiers.
- Layout default e minimo, seletor dos sete modulos, cards verticais e alcance do fim de cada conteudo com overflow.
- Regressao completa das automacoes e da infraestrutura existente.

## Conclusao

As metricas de largura, clipping, overflow e alcance, somadas aos smokes completos de runtime e persistencia, sustentam a decisao **SHIP**.
