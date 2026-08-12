# Diverge Report - Implementacao Tactile Controls e Runtime

## Resultado

- Gate de origem: `discovery-diamond/decision-gate.md`, com decisao **GO**.
- Escopo concluido: controles tacteis de General, Heal e Fishing, attach em duas fases, `STOP ALL` com precedencia, Push Loot com hold configuravel e retorno seguro do cursor, hotkeys por clique direto com `F12` puro, sete icones superiores, menu com `AlwaysOnTop`, remocao do footer, resize livre e schema `v12`.
- Restricoes preservadas: WinForms, C# 5, .NET Framework 4, sete modulos e nenhuma dependencia externa.

## Opcoes avaliadas

### General

- Botoes separados de iniciar/parar foram descartados por duplicar acoes mutuamente exclusivas.
- Foi escolhido um unico toggle contextual por instancia: quatro toggles independentes com labels `Start`/`Stop`, cada um controlando apenas o proprio macro.
- O worker de General re-snapshota os macros a cada iteracao do loop, aplicando dinamicamente enable, tecla e intervalo sem reiniciar o modulo.

### Heal

- Bloquear a edicao das regras com o master off foi descartado; configuracao e execucao sao responsabilidades separadas.
- O master e um toggle afundado (`Start Heal`/`Stop Heal`) e os campos de regra permanecem editaveis, validados e persistidos com Heal desligado.
- Trocar target preserva o intent de Heal para reconciliacao no novo perfil; `STOP ALL` prevalece sobre esse intent e impede retomada automatica.

### Attach em duas fases

- Publicar o novo target antes do cleanup foi descartado: poderia enviar input ao HWND anterior ou executar em cliente nao limpo.
- Foi escolhido um attach em duas fases: convergencia de parada e cleanup do target anterior primeiro; somente depois validacao e publicacao do novo target, seguida da reconciliacao do intent preservado.
- Mesmo HWND/PID e no-op confirmado. Falha no cleanup aborta e restaura alvo, perfil e intent de Heal anteriores (rollback).

### Fishing

- Valor especial negativo para ilimitado foi descartado; `0` foi definido explicitamente como ilimitado.
- `Testar` e `Iniciar` foram removidos da interface; a acao e um unico toggle `Pescar`/`Parar`.
- O limite positivo encerra exatamente no valor configurado; `CycleLimit=0` executa sem limite de ciclos.

### Push Loot

- Retornar o cursor antes do `UP` foi descartado: poderia continuar o drag com botao pressionado.
- O hold passou a ser configuravel no intervalo inclusivo `100..2000 ms`, persistido em `PushLootSettings.HoldMilliseconds` com default `250`.
- Foi escolhido `DragFixedHoldRestore`: `DOWN`, hold, movimento ao destino, `UP` confirmado e somente entao retorno a origem, com guards de cursor e de botoes fisicos cancelando o retorno automatico sem abandonar o cleanup.

### Hotkeys

- Botoes auxiliares `Alterar`/`Limpar` foram removidos; clicar no campo inicia a captura.
- `F12` puro tornou-se combinacao valida para `Stop All` (default `VirtualKey=0x7B`, `Modifiers=None`), sob as mesmas regras transacionais de validacao, registro e persistencia.
- Desativar uma hotkey preserva o chord configurado (`Enabled=false` mantem `VirtualKey`/`Modifiers`), permitindo reativacao sem recaptura.

### UI, icones e janela

- Selecao em verde foi descartada por conflitar com a semantica de atividade; selecionado e neutro (bevel invertido + stripe) e atividade real e verde.
- Foram restaurados os sete icones superiores de `40 px` com `ClassicNavButton` (`ArtVersion=3`), atividade por modulo via `RefreshNavigationActivity`.
- Foi adicionado menu `...` no cabecalho com opcao `Sempre no topo`, pin `TopMost` e persistencia transacional de `AlwaysOnTop`.
- O footer persistente e o bloco de status final foram removidos; o feedback essencial permanece contextual.
- A largura maxima fixa foi descartada; a janela abre em default estreito, mantem minimo e permite resize livre.

### Schema v12

- O schema corrente foi elevado para `v12` com migracao idempotente a partir de `v2..v11`, backup `.legacy.bak` e defaults seguros.
- `AlwaysOnTop` e persistido; `Push Loot HoldMs` normaliza para `100..2000`; `Fishing CycleLimit` persiste `0` como ilimitado; bindings existentes sao preservados.
- Estados transitorios de runtime, captura, botao afundado e retorno pendente do cursor nao sao persistidos.

## Escolha final

A implementacao combina toggles independentes com snapshot dinamico, attach em duas fases com rollback, `STOP ALL` com precedencia sobre intent e reconciliacao, retorno seguro do cursor somente apos `UP` confirmado, captura de hotkeys pelo proprio campo com `F12` puro, icones com selecao neutra versus atividade verde, menu com `AlwaysOnTop`, footer removido, resize livre e persistencia `v12`. As metricas e os smokes completos confirmam acesso aos sete modulos sem clipping ou rolagem horizontal.
