# Decision Gate - Integração KeyAuth (v16)

## Decisao: SHIP

A entrega esta aprovada. O KeyAuth foi integrado como provider real de `IPlanProvider` com ativacao por chave sem bloqueio, modelo FREE/Premium, cache local com `OfflineGrace`, reavaliacao periodica e correcoes de seguranca obrigatorias do discovery, atingindo todos os criterios definidos.

## Criterios atendidos

- **Sem bloqueio:** o executavel inicia sempre em `Free`; ativacao e qualquer falha de licenca nunca bloqueiam `General`, `Debug`, `Hotkeys` nem `STOP ALL`.
- **Modelo de planos:** chave valida ativa desbloqueia `Premium` (`Heal`, `Auto Fishing`, `Trainer`, `Tools/Push Loot`); sem chave, permanecem indisponiveis.
- **Nucleo de licenca:** `LicenseConfig`, `LicenseHwid` (`SHA256(MachineGuid)`), `LicenseClient` (`init` + `license` via `HttpWebRequest`, TLS 1.2 condicional, sem NuGet), `LicenseCache` (`runtime\license.json` com escrita atomica) e `LicenseGate` (maquina de estados `NotConfigured/NotActivated/Active/OfflineGrace/Expired/NetworkFault`).
- **Provider e ativacao:** `KeyAuthPlanProvider` como `IPlanProvider` real e `ActivationForm` modal em ThreadPool (cancelavel, sem travar a UI, rede fora da thread de UI).
- **UI:** botao `Ativar chave` nas paginas bloqueadas (Heal, Auto Fishing, Trainer, Tools), aviso de bloqueio e navegacao com cadeado; some ao entrar em Premium sem reiniciar o app.
- **Renovacao/cache:** cache persiste chave, plano, HWID, expiracao e ultimo contato (UTC); reavaliacao periodica de 60s reflete expiracao/renovacao durante a sessao e para workers Premium pelo fluxo de STOP.
- **Correcoes de seguranca:** UTC fail-closed (independente de fuso), reavaliacao periodica 60s (Blocker 2) e expiry-null fail-closed sem `AddYears(1)` (Blocker 3).
- **Credenciais:** `ownerid`/`appname` fora do codigo, em `assets\keyauth.config.txt` ignorado pelo git com `keyauth.config.txt.example`; sem o arquivo o app fica `NotConfigured`/Free com mensagem clara.
- **Suite verde:** build oficial concluido, `LicenseSmoke` com 14 casos verdes, `MainFormSecuritySmoke` validando a UI de ativacao e a suite completa de smokes 100% verde.
- **App em Free sem config, Premium com chave:** comportamento efetivo validado de ponta a ponta.

## Aprovacao

**SHIP.** Nao ha bloqueadores abertos para este escopo.
