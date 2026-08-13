# Build Report - Integração KeyAuth (v16)

## Objetivo

Integrar o KeyAuth (keyauth.cc) como provider real de `IPlanProvider`, com ativação por chave sem bloqueio e modelo FREE/Premium. O executável inicia sempre em `Free` (`General`, `Debug`, `Hotkeys`, `STOP ALL`); uma chave válida ativa desbloqueia `Premium` (`Heal`, `Auto Fishing`, `Trainer`, `Tools/Push Loot`).

## Núcleo de licença (novos arquivos em `src\`)

- `LicenseConfig.cs`: credenciais/parâmetros da integração (`OwnerId`, `AppName`, `AppVersion`), vazios por default. Em runtime devem ser preenchidos a partir de `assets\keyauth.config.txt` (formato `chave=valor`, uma por linha: `ownerid`, `appname`, `appversion`); o arquivo é ignorado pelo git e possui `keyauth.config.txt.example` como modelo. Enquanto vazios, o cliente fica em `NotConfigured` e o executável permanece 100% Free.
- `LicenseHwid.cs`: HWID = `SHA256(MachineGuid)` em hex lowercase, lido de `HKLM\SOFTWARE\Microsoft\Cryptography\MachineGuid` via `Registry`; falha de leitura cai para `Environment.MachineName` como fallback determinístico. Mesmo valor usado em ativação e verificação (consistência obrigatória). `IHwidProvider`/`DefaultHwidProvider` permitem injeção nos testes.
- `LicenseClient.cs`: cliente mínimo da API KeyAuth (`keyauth.win/api/1.3/`) em C# 5/.NET 4, sem dependências externas — `HttpWebRequest` + parse JSON manual e tolerante. Fluxo `init` (sessão) + `license` (ativação) no método `Activate(key, hwid)`; TLS 1.2 via cast condicional (`SecurityProtocolType)3072`). Mensagens comuns do KeyAuth traduzidas para PT-BR (chave inválida, expirada, vinculada a outro computador).
- `LicenseCache.cs`: persistência local em `runtime\license.json` (chave, hwid, `ExpiryTicks`, `LastContactTicks`) com escrita atômica (`temp` + `File.Replace`/`File.Move`). Arquivo ausente ou corrompido retorna `null` — nunca é tratado como licença válida. `ILicenseStore` permite injeção nos testes.
- `LicenseGate.cs`: máquina de estados da licença (`LicenseState { NotConfigured, NotActivated, Active, OfflineGrace, Expired, NetworkFault }`). `Premium` só é concedido com chave válida, HWID compatível e assinatura vigente (`Active` ou `OfflineGrace` dentro da janela). `GraceDays = 3`. `TryActivate` chama o servidor, persiste o cache e concede `Active`; `Evaluate`/`EnsureActive` reavaliam puramente do cache (sem rede), nunca bloqueando a UI.

## Provider e ativação

- `KeyAuthPlanProvider.cs`: `IPlanProvider` real que consulta o `LicenseGate`. `Edition` é `Premium` apenas em `LicenseState.Active`/`OfflineGrace`; qualquer outro estado resulta em `Free`. `Refresh()` reavalia via `gate.EnsureActive()` (local, sem rede) e é chamado no construtor, após ativação, pelo timer periódico e pela UI.
- `ActivationForm.cs`: janela modal de ativação (tema escuro do MainForm, `ClassicButton`). A ativação roda em `ThreadPool` e o resultado volta via `BeginInvoke` — nunca trava a UI. Cancelável a qualquer momento; cancelamento não altera o plano Free. Sem config, exibe "Ativação não configurada".

## Fluxo init/license

- `KeyAuthClient.Activate` monta `type=init&ver=&name=&ownerid=`, envia o POST de init para a sessão, depois `type=license&key=&hwid=&sessionid=&name=&ownerid=`. O `hwid` é o mesmo `SHA256(MachineGuid)` da ativação e da verificação. `success=true` exige `expiry` presente no corpo (lido de `subscriptions` ou do primeiro `expiry`), convertido de unix seconds para `DateTime UTC`.
- Sucesso: o gate salva o cache (`runtime\license.json`) com chave, hwid, expiry e `lastContact = now(UTC)`, marca `Active` e devolve `true` para a UI (que chama `licenseProvider.Refresh()` e libera os módulos sem reiniciar).
- Falha de rede: `NetworkFault`, mensagem clara, sem cache, sem Premium. Chave inválida/vinculada/expirada: mensagem traduzida no modal, uso Free intacto.

## UI — botão "Ativar chave"

- `MainForm.AddEditionNotice` adiciona, em cada página Premium (Heal=1, Auto Fishing=2, Trainer=3, Tools=4), um aviso "Bloqueado na versão gratuita — Disponível na versão Premium" e o botão `Ativar chave` (barra de topo da página bloqueada).
- `MainForm.ApplyEditionUi` marca os ícones de navegação Premium como `Blocked` (cadeado âmbar) quando a Edition é Free; `activateButtons[i]` e `editionNotices[i]` ficam `Visible` somente nas páginas bloqueadas e somem em Premium.
- `MainForm.ActivateLicenseFromUi` abre o `ActivationForm`; em `DialogResult.OK` chama `licenseProvider.Refresh()`, `ApplyEditionUi()`, `RefreshAutomationStateUi()` e loga o novo status — Premium libera imediatamente, sem reiniciar o executável.
- Com provider fake injetado nos testes (`licenseProvider == null`), o botão aparece mas a ação é no-op e não pode travar.

## Renovação / cache / reavaliação periódica

- Timer leve de reavaliação (`LicenseReevaluationPeriodMs = 60000`): a cada 1 min lê `runtime\license.json` do disco (sem rede) via `LicenseReevaluationTick` → `ReevaluateLicense`. Se a Edition caiu, `StopPremiumModules` para Heal/Fishing/Slime/Monk/Trainer/PushLoot pelo fluxo de STOP; se subiu, reaplica a Edition e libera.
- Renovação: o cache registra `lastContact` (UTC) a cada verificação/ativação; expiração/renovação externa do cache é refletida no próximo `Refresh` (a renovação do período da assinatura devolve `Premium`). A chave fica persistida no cache por decisão de gate de revisão (futura verificação pode relê-la); o fluxo atual não a relê em runtime.
- `LicenseGate.Evaluate`: `lastContact > now + 1h` (relógio recuado) → `Expired` fail-closed; `expiry > now` → `Active`; `now - lastContact <= 3 dias` → `OfflineGrace` (Premium mantido); senão `Expired`.

## Correções de segurança aplicadas

- **UTC fail-closed**: `LicenseGate.NormalizeUtc` converte `DateTime.Now` (Kind.Local) para UTC antes de toda comparação de expiração/lastContact. Sem essa normalização, um gate que compara Ticks brutos atrasaria/adiantaria a expiração conforme o fuso (fail-open de ~3h em UTC-3). Blocker 1.
- **Reavaliação periódica 60s**: expirar/revogar a assinatura durante a sessão derruba o Premium imediatamente (workers parados pelo fluxo de STOP), mesmo com o app aberto. Blocker 2.
- **Expiry-null fail-closed**: `success=true` sem `ExpiryUtc` nunca concede Premium nem salva cache — mensagem "Resposta inválida do servidor"; removido o antigo `AddYears(1)` (fail-open). Blocker 3.
- HWID mismatch → `NotActivated` (chave usada em outro PC), nunca Premium.

## Suíte de validação

- `tests/LicenseSmoke.cs` com **14 casos** (detalhados no quality gate) — núcleo, fuso UTC, reavaliação periódica e expiry-null.
- `tests/MainFormSecuritySmoke.cs` ampliado: botão `Ativar chave` nas páginas bloqueadas, sumindo em Premium; `licenseTimer`/`ReevaluateLicense` presentes e no-op com provider fake; Edition FREE/Premium e bloqueio de starts validados.
- `smoke.ps1` compila e executa o `LicenseSmoke` junto aos demais; `build.ps1` compila todos os novos arquivos de licença no executável.

## Resultado

- Build oficial gerado com sucesso: `build\UOPilotNew.exe`.
- Suite completa de smokes 100% verde (inclui os 14 casos de `LicenseSmoke` e o `MainFormSecuritySmoke`).
- App em Free sem config (`NotConfigured`), Premium com chave válida ativa.
