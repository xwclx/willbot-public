# Build Report - Tactile Controls e Runtime

## Entrega

- Persistencia atualizada para schema `v12`.
- `AlwaysOnTop` e persistido, aplicado ao `TopMost` efetivo e refletido no menu e no pin do cabecalho.
- `Fishing CycleLimit` persiste `0` com semantica explicita de ilimitado; limites positivos permanecem finitos.
- `PushLootSettings.HoldMilliseconds` e configuravel e normalizado no intervalo inclusivo `100..2000 ms` (default `250`).
- Desativar uma hotkey preserva o chord (`Enabled=false` mantem `VirtualKey`/`Modifiers`).
- Migracao `v11 -> v12` e idempotente, preserva bindings e settings validos e cria `.legacy.bak` quando aplicavel.

## General

- Quatro toggles independentes `Start`/`Stop`, cada um controlando somente a propria instancia.
- O worker re-snapshota tecla, intervalo e enable a cada iteracao, aplicando mudancas sem reiniciar o modulo.
- Envio ao cliente anexado por `PostMessage` (DOWN+UP), mesmo minimizado, com validacao de alvo/PID antes do envio.

## Heal e Attach

- Master `Start Heal`/`Stop Heal` com aparência afundada enquanto o runtime esta ativo.
- Com o master off, as tres regras continuam editaveis, validadas e persistidas, sem disparos.
- Attach em duas fases: mesmo HWND/PID e no-op confirmado; troca real converge parada e cleanup do target anterior antes de publicar o novo.
- Falha no cleanup aborta com rollback de alvo, perfil, titulo/PID e intent de Heal.
- `STOP ALL` interrompe Heal e o `barRefreshTimer` e limpa o plano de retomada do supervisor.

## Fishing

- Campo `Pescar quantas vezes (0 = ilimitado)`.
- Unico toggle `Pescar`/`Parar`; `Testar` e `Iniciar` nao existem como acoes.
- `CycleLimit=0` executa sem limite; limite positivo encerra exatamente no valor.

## Push Loot

- Hold configuravel em ms (`100..2000`), persistido por perfil e aplicado no drag.
- Sequencia segura `DOWN -> hold -> movimento -> UP confirmado -> retorno a origem`.
- Guards de cursor e de botoes fisicos cancelam o retorno automatico sem abandonar a obrigacao de liberar o botao.
- Falha de `UP` mantem ownership e retry; `STOP ALL` e cancelamento preservam cleanup pendente.

## Hotkeys

- Clicar no campo inicia a captura; botoes `Alterar`/`Limpar` removidos.
- `F12` puro e a combinacao default de `Stop All`, registrada transacionalmente.
- Captura por hook com fallback local dos modifiers; `F12` durante captura continua sendo a emergencia e encerra a edicao sem aplicar valor parcial.

## UI, icones e janela

- Sete icones superiores de `40 px`, selecao neutra e atividade verde por modulo.
- Menu `...` com `Sempre no topo` (checked) e pin `TopMost`.
- Footer removido; feedback essencial contextual.
- Tamanho padrao `330x720`, minimo `320x560` e resize livre (`MaxWidth=None`).

## Metricas

- `ContentWidth=304`.
- `InteractiveClipped=0`.
- `PagesWithoutClipping=7`.
- `EndReachablePages=7`.
- `HorizontalScroll=False`.
- `Footer=False`.

## Resultado

- Build oficial concluido com sucesso.
- Suite completa de smokes concluida em verde.
- A implementacao convergiu para os criterios aprovados no discovery.
