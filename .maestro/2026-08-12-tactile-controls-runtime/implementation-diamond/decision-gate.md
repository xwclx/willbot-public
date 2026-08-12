# Decision Gate - Tactile Controls e Runtime

## Decisao: SHIP

A entrega esta aprovada. Os controles tacteis, o attach em duas fases, o `STOP ALL` com precedencia, o Push Loot com retorno seguro do cursor, as hotkeys com `F12` puro e a persistencia `v12` atingiram os criterios definidos no discovery.

## Criterios atendidos

- Build oficial e suite completa de smokes concluidos com sucesso.
- Schema `v12` com `AlwaysOnTop` persistido, `Fishing CycleLimit` (`0 = ilimitado`) e `Push Loot HoldMs` normalizado em `100..2000` (default `250`).
- Desativar hotkey preserva o chord; bindings existentes sao mantidos na migracao.
- Quatro toggles de General independentes com snapshot dinamico no worker.
- Master de Heal afundado quando ativo e regras editaveis, validadas e persistidas com Heal off.
- Attach em duas fases: no-op para mesmo HWND/PID, cleanup antes da publicacao e abort com rollback de alvo, perfil e intent de Heal.
- `STOP ALL` interrompe Heal e o `barRefreshTimer`, limpa o plano de retomada e impede reinicio automatico.
- Fishing com unico toggle `Pescar/Parar`, sem `Testar` ou `Iniciar`, e `0` como ilimitado.
- Push Loot com `UP` confirmado antes do retorno do cursor e guards de intervencao fisica.
- Hotkeys por clique no campo, sem `Alterar`/`Limpar`, com `F12` puro valido para `Stop All`.
- Sete icones superiores de `40 px` com selecao neutra e atividade verde.
- Menu `...` com `AlwaysOnTop` e pin `TopMost` coerentes com o estado efetivo.
- Footer removido; feedback essencial contextual.
- Janela default `330x720`, minimo `320x560` e resize livre (`MaxWidth=None`).
- Metricas `ContentWidth=304`, `InteractiveClipped=0`, `PagesWithoutClipping=7`, `EndReachablePages=7`, `HorizontalScroll=False` e `Footer=False`.

## Aprovacao

**SHIP.** Nao ha bloqueadores abertos para este escopo.
