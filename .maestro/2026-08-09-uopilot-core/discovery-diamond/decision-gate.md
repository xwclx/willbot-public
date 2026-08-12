# Decision Gate — Spell Healer MVP

## Decisão: GO

O usuário aprovou iniciar somente com leitura de HP/MP e três regras de hotkey.

## Escopo

- Janela-alvo DeusOld selecionada explicitamente.
- Leitura visual das barras superior verde (HP) e azul (MP), exibida como percentual.
- Aba Spell Healer com exatamente três linhas configuráveis.
- Cada linha: ativar, hotkey, recurso (HP/MP), limiar percentual e atraso mínimo.
- Debug mostra leituras e disparos.

## Fora do escopo

- OCR de valores absolutos; o MVP usa percentuais de preenchimento das barras.
- Marcas, navegação, pesca, alarmes e scripting genérico.
- Execução em janela minimizada.

## Métrica de sucesso

Com o DeusOld visível e selecionado, o GUI exibe percentuais compatíveis com as barras e dispara a hotkey configurada quando uma das três condições é satisfeita.
