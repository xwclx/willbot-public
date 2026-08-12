# Learned Report - Compact UI e Hotkey Editor

## Aprendizados

- `RegisterHotKey` pode consumir uma combinacao antes que o controle receba `KeyDown`. Um editor baseado somente nos eventos do campo nao consegue recapturar de forma confiavel uma hotkey global ja registrada.
- O hook resolve a observacao, mas precisa de coordenacao central e cleanup explicito. `HotkeyCaptureCoordinator` evita hooks soltos e estados de captura concorrentes.
- A parada de emergencia nao deve depender do mesmo fluxo do editor. Preservar Stop All no `WndProc` manteve a precedencia de seguranca durante a captura.
- Duas telas nao justificam dois modelos. Tools e Hotkeys precisam compartilhar o mesmo editor e o mesmo binding de Push Loot para que validacao, rollback, persistencia e exibicao permaneçam atomicos.
- Metricas de layout nao substituem inspecao visual. A revisao por screenshots de Fishing, incluindo o estado `STOP`, encontrou detalhes de apresentacao que um gate apenas estrutural nao demonstraria.
- Um executavel aberto por outro processo pode bloquear a sobrescrita do build oficial. Encerrar o processo que mantem o `.exe` aberto e repetir o build e mais confiavel do que tratar o artefato antigo como resultado valido.

## Fechamento

- Layout final: default `640x620`, minimo/real `620x620`, `ContentWidth=548` e clipping zero.
- Build oficial gerado e smokes finais verdes.
- Decisao final: **SHIP**.
