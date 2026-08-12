# Diverge Report - Compact UI e Hotkey Editor

## Resultado

- Gate de origem: `discovery-diamond/decision-gate.md`, com decisao **GO**.
- Escopo concluido: compactacao da janela, captura robusta de hotkeys e editor compartilhado de Push Loot.
- Restricoes preservadas: WinForms, C# 5, .NET Framework 4, sete paginas e nenhuma dependencia externa.

## Opcoes avaliadas

### Layout

- Manter `720x620` com espacos ociosos foi descartado porque nao atendia a densidade solicitada.
- Reduzir somente a janela, sem recompor os controles, foi descartado pelo risco de clipping e sobreposicao.
- Foi escolhida a recomposicao compacta para `640x620`, com minimo `620x620`, rail preservado e `ContentWidth=548`.
- Attach, header, General, Auto Fishing e Hotkeys foram compactados como um conjunto, preservando leitura e acesso.
- Nas instancias, repetir o texto `Ativar` em cada checkbox foi descartado; a identificacao passa a vir do contexto da propria linha.

### Captura de hotkeys

- Depender apenas de `KeyDown` do controle foi descartado: uma combinacao ja registrada por `RegisterHotKey` pode ser interceptada pelo Windows e nao chegar ao editor.
- Desregistrar todas as hotkeys durante a edicao foi descartado porque enfraqueceria a parada de emergencia.
- Foi escolhido um `HotkeyCaptureCoordinator` com hook de captura e ciclo de vida explicito.
- A parada de emergencia permanece no `WndProc`, com precedencia sobre a captura e encerramento seguro do editor.

### Push Loot

- Manter Push Loot editavel apenas em Hotkeys foi descartado por afastar a configuracao do seu contexto operacional em Tools.
- Criar bindings independentes em Tools e Hotkeys foi descartado porque permitiria divergencia de runtime, tela e persistencia.
- Foi escolhido um unico binding compartilhado, editavel pelas duas superficies e atualizado pela mesma operacao transacional.

## Escolha final

A implementacao combina layout compacto real, captura por hook coordenada com a emergencia no `WndProc` e um editor compartilhado para Push Loot. Essa opcao atende o gate sem introduzir configuracoes duplicadas nem sacrificar Stop All durante a edicao.
