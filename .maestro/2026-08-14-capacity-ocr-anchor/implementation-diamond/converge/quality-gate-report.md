# Quality Gate — Capacity OCR Anchor

**Data:** 2026-08-14  
**Escopo:** alterações de Capacity, regressão de OCR HP/MP, persistência da seleção e política fail-open  
**Score:** **100/100**  
**Recomendação:** **SHIP**

## 1. Build Status

✅ **PASS**

- Build de produção compilado com `csc.exe` para o alvo temporário `build\UOPilotNew.qa.exe`, sem tocar em `build\UOPilotNew.exe`, que poderia estar bloqueado.
- Resultado: `QA_BUILD_EXIT=0`, executável criado, sem warnings de compilação.
- Build smoke executado por `build.ps1 -Smoke`.
- Resultado: `SMOKE_BUILD_EXIT=0`; `build\UOPilotNew.smoke.exe` gerado.
- O build temporário preservou manifest, ícone, recursos embarcados, referências e a mesma lista de fontes do build oficial.

## 2. Test Results

✅ **PASS — suíte completa e testes focais verdes**

### Testes focais

| Verificação | Resultado | Evidência |
|---|---:|---|
| `Cap:` + `86` sintético retorna `int 86` | PASS | `CAPACITY SMOKE OK: fixtures sintéticas Cap:/86 ... retornaram int 86` |
| ROI number-only `86` funciona | PASS | Mesmo smoke dedicado; `COMPILE_EXIT=0 RUN_EXIT=0` |
| Casos negativos falham | PASS | Cap sem número, três bandas, glifos de baixa qualidade e ROI vazia foram rejeitados |
| OCR HP/MP não regrediu | PASS | `BAR SMOKE OK`: HP `127/295`, `295/295`; MP `30/200`, `140/200`; crops e overload de ROI preservados |
| Persistência/limite de Capacity | PASS | `PersistenceSmoke`: round-trip por perfil, callback de limite e fluxo com cap aberta; `COMPILE_EXIT=0 RUN_EXIT=0` |

Comandos focais compilaram os harnesses em `%TEMP%` e todos retornaram exit code `0`.

### Suíte completa

- Comando: `smoke.ps1 -AppPath build\UOPilotNew.qa.exe`.
- Resultado final: `FULL_SMOKE_EXIT=0`.
- Passaram os smokes de hotkeys, licença, supervisor, Heal, barras, Capacity, persistência/Auto Fishing, Trainer, Push Loot, Monk, Slime/Ammo, segurança, MainForm e UI.
- UI smoke: 7 páginas, `InteractiveClipped=0`, `PagesWithoutClipping=7`, `EndReachablePages=7`, `HorizontalScroll=False`.

### Critérios comportamentais inspecionados

- **Validação antes de persistir:** PASS. Em `src/MainForm.cs:1094`, `SelectFishingCap` cria `candidate`, chama `ReadCapValue(candidate, ...)` e somente após sucesso atribui `currentProfile.Fishing.CapRegion` e chama `Save()`. Em falha de OCR, alvo ou geometria, retorna preservando o valor anterior; em falha de save, restaura `previous`.
- **Fail-open preservado:** PASS. Em `src/MainForm.cs:1103`, falha de `ReadCapValue` registra erro e retorna `false` ao predicado de limite, permitindo que o Auto Fishing continue. Apenas leitura válida com `cap < CapThreshold` retorna `true` e encerra antes do próximo clique. `tests/PersistenceSmoke.cs:49-50` também confirma limite fechado sem input e operação normal quando o predicado está aberto.
- **Separação do rótulo:** PASS. `src/CapacityNumberReader.cs:38-49` entrega somente a banda inferior ao OCR quando encontra duas bandas; a compatibilidade number-only permanece disponível quando há uma banda.

## 3. Static Analysis

✅ **PASS**

- `git diff --check`: nenhuma ocorrência de whitespace error.
- Revisão estática dos fluxos de bounds, `LockBits`/`UnlockBits`, descarte de `Bitmap`/`Graphics`, validação de ROI e rollback de persistência: sem achados.
- Não há linter ou analisador C# adicional configurado no projeto; a compilação integral sem warnings foi usada como análise estática disponível.
- A suíte de licença permaneceu verde, incluindo os casos explicitamente fail-closed existentes; nenhuma regressão colateral observada.

## 4. Issues Found

**Nenhum blocker, erro funcional ou regressão encontrado.**

Risco residual não bloqueante: os testes de Capacity usam fixtures sintéticas; a leitura em um cliente DeusOld real continua sendo recomendável como validação operacional pós-merge, mas não há evidência de falha na implementação avaliada.

## 5. Verdict

## ✅ PASS — SHIP

Todos os critérios solicitados foram atendidos, o build temporário e o build smoke passaram, e a suíte completa terminou com exit code `0`. Não há correção a encaminhar para agente de build ou implementação.
