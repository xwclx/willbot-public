# Quality Gate Report - Tactile Controls e Runtime

## Veredito: SHIP

- Build oficial concluido com sucesso.
- Suite completa de smokes concluida em verde.
- Nenhum bloqueador permaneceu aberto no escopo aprovado.

## Metricas finais

- `DefaultSize=330x720`.
- `MinSize=320x560`.
- `MaxWidth=None`.
- `NavCount=7`.
- `Pages=7`.
- `ContentWidth=304`.
- `InteractiveClipped=0`.
- `PagesWithoutClipping=7`.
- `EndReachablePages=7`.
- `HorizontalScroll=False`.
- `Footer=False`.
- Sete modulos acessiveis pelos icones superiores; scroll vertical presente onde necessario e nenhum scroll horizontal.

## Smokes completos

- Schema `v12` com migracao idempotente, `AlwaysOnTop` persistido e `PushLootSettings.HoldMilliseconds` normalizado em `100..2000`.
- Default de `Stop All` como `F12` puro e desativacao preservando o chord.
- Quatro toggles de General independentes com snapshot dinamico e reconciliacao por operacao.
- Master de Heal afundado quando ativo e regras editaveis com Heal desligado.
- Attach two-phase: no-op para mesmo HWND/PID, publicacao somente apos cleanup e abort com rollback de alvo/perfil/intent.
- `STOP ALL` com precedencia sobre intent, attach, reconciliacao e `barRefreshTimer`, sem retomada automatica residual.
- Fishing com `CycleLimit=0` ilimitado, limite positivo finito e ausencia de `Testar`/`Iniciar`.
- Push Loot com hold `100`/`2000` persistido, `UP` confirmado antes do retorno do cursor e guards de intervencao fisica.
- Captura de hotkeys por clique no campo, `F12` puro transacional e fallback local dos modifiers.
- Sete icones `40 px` com selecao neutra versus atividade verde.
- Layout default e minimo, resize livre, footer removido e ausencia de scroll horizontal.
- Regressao completa das automacoes e da infraestrutura existente.

## Conclusao

As metricas de largura, clipping, alcance, scroll e footer, somadas aos smokes completos de runtime, hotkeys e persistencia, sustentam a decisao **SHIP**.
