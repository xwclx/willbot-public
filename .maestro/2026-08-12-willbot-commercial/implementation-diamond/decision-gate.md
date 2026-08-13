# Decision Gate - Modelo FREE/Premium e Setup Git

## Decisao: SHIP

O modelo comercial FREE/Premium, a implementacao do PlanProvider e o setup git da entrega estao aprovados para a versao v1.0 do Willbot.

## Decisoes do usuario aprovadas

- Produto: **Willbot**, versao **v1.0**.
- **FREE**: General, Debug, Hotkeys e F12/STOP ALL.
- **Premium**: Heal, Auto Fishing, Trainer (Slime/Monk/Municao) e Tools/Push Loot.
- Certificado digital adiado (apos primeiro cliente).
- Site: sim; plano salvo em `site-plan.md`.

## Criterios atendidos

- `src/PlanProvider.cs` com `enum Edition`, `IPlanProvider`, `FreePlanProvider`, `PremiumPlanProvider`, `FakePlanProvider` e `EditionGate`.
- Bloqueio na UI e no runtime: botoes `Blocked`, aviso de pagina, cadeado ambar, guards de inicio e reconciliacao de Heal para Free.
- Sem flag de producao: o default e Free via `IPlanProvider`; fake existe somente para testes.
- Git `2.55.0.3` instalado via winget; repositorio em `main` com 3 commits.
- `.gitignore` cobrindo `build/`, `runtime/`, `assets/qa-*` e binarios.
- `Native.dll` orfao removido do versionamento.
- Build oficial e suite completa de smokes verdes.
- `git status` limpo.
- Plano do site salvo com dominio, secoes, preco sugerido, opcoes tecnicas e textos PT-BR.

## Aprovacao

**SHIP.** Nao ha bloqueadores abertos para este escopo. O proximo passo e a integracao de KeyAuth/assinatura como provider real de `IPlanProvider`.
