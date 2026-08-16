# Build Report — Capacity OCR Anchor

**Data:** 2026-08-14  
**Tentativa:** FIX 1  
**Resultado:** PASS

## Mudanças

- A detecção de bandas de Capacity agora considera qualquer linha com tinta, inclusive linhas de um pixel dos glifos estreitos `1` e `7`.
- O filtro de banda substancial foi separado da presença de tinta e aplicado somente à âncora superior. A banda numérica não exige largura mínima de 3 nem 10 pixels; a confiança permanece a cargo de `BarNumberReader.TryReadNumber`.
- O modo de duas linhas valida separação, compatibilidade de alturas, distância vertical e sobreposição horizontal, sem reconhecer literalmente `Cap:`.
- O fallback number-only e o retorno `int` foram preservados; não houve alteração nos leitores HP/MP nem no fail-open do Auto Fishing.
- O smoke dedicado cobre comprimentos de 1 a 7 dígitos, nos modos duas linhas e number-only, incluindo `0`, `1`, `6`, `7`, `8` e `9`.
- Foram adicionados negativos para banda superior arbitrária, desalinhamento, ruído pequeno formando banda extra, três bandas, glifos ruins, rótulo sem número e ROI vazia.
- Os testes usam apenas máscaras sintéticas já compatíveis com os templates legados; nenhuma fixture ou template real foi inventado.

## Resultados

| Verificação | Resultado |
|---|---|
| Smoke focal `CapacityNumberReaderSmoke` | PASS — `CAPACITY SMOKE OK: 1..7 dígitos em duas linhas e number-only (0,1,6,7,8,9); negativos estruturais rejeitados` |
| `BarReadingSmoke` | PASS — HP `127/295`, `295/295`; MP `30/200`, `140/200`; isolamento preservado |
| Build smoke (`build.ps1 -Smoke`) | PASS |
| Suíte completa (`smoke.ps1 -AppPath build\UOPilotNew.qa.exe`) | PASS, exit code 0 |
| `git diff --check` | PASS; somente avisos preexistentes de conversão LF/CRLF |

## Tentativas de execução

- A primeira chamada direta dos scripts foi bloqueada pela ExecutionPolicy local; repetida com `powershell.exe -ExecutionPolicy Bypass`.
- Uma execução da suíte com o executável SMOKE chegou corretamente ao teste de segurança e falhou porque esse teste exige um binário de produção.
- A recompilação do alvo oficial de produção não pôde sobrescrever `build\UOPilotNew.exe`, em uso por outro processo.
- A suíte completa final foi executada com o binário de produção QA existente (`build\UOPilotNew.qa.exe`); os harnesses, incluindo Capacity e barras, foram recompilados das fontes atuais e todos passaram.

## Observação de entrada

O arquivo solicitado `.maestro/2026-08-14-capacity-ocr-anchor/feedback-queue.md` não estava presente no checkout (a pasta continha apenas `implementation-diamond/`). O FIX 1 seguiu integralmente os itens de review fornecidos na solicitação.
