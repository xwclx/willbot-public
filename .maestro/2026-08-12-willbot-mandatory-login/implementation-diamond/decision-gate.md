# Decision Gate - Login Obrigatório na Abertura (Opção A, v18)

## Decisão: SHIP

A entrega está aprovada. A **Opção A** foi implementada por completo: login obrigatório na abertura (fechar a janela de login fecha o programa), chave grátis embutida (`FreeKey` pré-preenchida no cadastro), distinção Free vs Premium pelo **nome da subscrição KeyAuth**, com as correções B1 (expiry string/número), B2 (tier por nome, não `level`) e B3 (dois executáveis; produção sem bypass e sem honrar `--smoke-ui`). A ativação por chave paga (v16) e a conta por e-mail/senha (v17) permanecem sem regressão.

## Critérios atendidos

- **Login obrigatório na abertura:** `RequireLoginIfNeeded` (chamado de `OnShown`) abre o `LoginForm` modal sem sessão válida; fechar/cancelar **fecha o programa** (`Application.Exit` + `Close`); sem "pular login", "modo visita" ou uso Free anônimo. `IsAuthenticated` distingue logado de Premium (conta FREE autenticada permanece Free).
- **Chave grátis embutida (`FreeKey`):** campo de chave no `Criar conta` pré-preenchido com `LicenseConfig.FreeKey` e somente leitura — o cliente digita **somente e-mail e senha**; `FreeKey` vem de `assets\keyauth.config.txt` (git-ignored, gerado por `build.ps1` em `src\LicenseConfig.g.cs`), fora do assembly e do repositório.
- **Distinção por nome da subscrição:** `FREE` → `General`, `Debug`, `Hotkeys`, `STOP ALL`; `MENSAL`/`PREMIUM`/qualquer nome pago → `Premium` (Heal, Auto Fishing, Trainer, Push Loot). Decisão em `LicenseGate.IsFreeTier` pelo `SubscriptionName`, fail-safe para `Free` quando ausente; `level` persistido por compatibilidade, mas **não participa** da decisão.
- **B1 — expiry string/número:** `TryReadLong`/`FindExpiryUtc` aceitam `"expiry":"123"` e `expiry:123` com a mesma data UTC (caso 33 e 35).
- **B2 — tier por nome:** casos 26–29 e 34 do `LicenseSmoke` cobrem `FREE`/`MENSAL`/`PREMIUM`/nome vazio e a edição resultante.
- **B3 — dois executáveis:** `build.ps1` (produção, `build\UOPilotNew.exe`, sem `/define:SMOKE`, sem bypass, `--smoke-ui` fecha/ignora) vs `build.ps1 -Smoke`/`build-smoke.ps1` (`build\UOPilotNew.smoke.exe`, `/define:SMOKE`, bypass + `--smoke-ui` só para testes). `MainFormSecuritySmoke` contra o exe de produção valida a ausência do construtor de bypass.
- **`FreeKey` vazio = cadastro free bloqueado:** `AuthenticateAccount` (register) com `FreeKey` vazio → `NotActivated` com **"Chave gratuita não configurada"**, sem rede e sem cache; avisos claros no LoginForm e no `build.ps1`; o cadastro free volta a funcionar quando o dono criar a chave `FREE` no KeyAuth e configurá-la (caso 31).
- **Plano Developer (10.000 usuários):** KeyAuth contratado no plano Developer para suportar a base de cadastros via `FreeKey`; gestão da chave `FREE` no painel é responsabilidade do vendedor.
- **Fluxos preservados:** ativação por chave paga (v16) e login/cadastro por e-mail/senha (v17) sem regressão; `General`, `Debug`, `Hotkeys` e `STOP ALL` livres para contas `FREE`.
- **Suite verde:** build oficial + build smoke gerados; `LicenseSmoke` com **35 casos** verdes; `MainFormSecuritySmoke` (bloco Opção A/B3 + LoginForm + caminhos de conta + menu) verde; UI smoke via `--smoke-ui` do exe smoke; produção ignora `--smoke-ui`; suite completa de smokes 100% verde.

## Riscos registrados (não bloqueiam o SHIP)

- Acesso offline depende de rede/KeyAuth (decisão de produto do usuário).
- KeyAuth fora do ar impede a abertura; mitigado com mensagens claras e fail-closed (sem travar).
- `FreeKey` único compartilhado: validado contra a capacidade do plano Developer; `FreeKey` inválido/exaurido faz o cadastro falhar com mensagem clara.

## Aprovação

**SHIP.** Não há bloqueadores abertos para este escopo.
