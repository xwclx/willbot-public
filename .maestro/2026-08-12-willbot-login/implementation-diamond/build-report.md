# Build Report - Conta Willbot (login por e-mail/senha, v17)

## Objetivo

Adicionar login e criação de conta por e-mail/senha ao Willbot, mantendo o modelo FREE/Premium e a ativação por chave da v16. O modo conta reutiliza o núcleo de licença KeyAuth: registro/cadastro exigem chave de assinatura, login libera Premium sem reiniciar e "Sair da conta" derruba Premium pelos módulos pagos. O executável nunca é bloqueado e `General`, `Debug`, `Hotkeys` e `STOP ALL` permanecem livres em qualquer estado.

## API KeyAuth — register/login/refresh (`src\LicenseClient.cs`)

- `ILicenseServer` ganha três métodos; `KeyAuthClient` os implementa no mesmo padrão da v16 (`HttpWebRequest`, TLS 1.2 condicional, `init` antes de cada chamada, sem NuGet):
  - `Register(email, password, licenseKey, hwid)` — `type=register` com `username` (e-mail), `pass`, `key` e `hwid`. O cadastro só avança com chave de licença válida.
  - `Login(email, password, hwid)` — `type=login` com `username` (e-mail), `pass` e `hwid`.
  - `RefreshSession(sessionId, hwid)` — `type=check` com `sessionid` e `hwid` para revalidar a sessão salva.
- `ParseAuthResponse` lê `sessionid` do corpo além de `success`/`message`/`expiry`; `LicencaResult` ganha `SessionId`.
- `TranslateAuthMessage` traduz as mensagens dos fluxos de conta para PT-BR sem ecoar e-mail nem senha: credenciais inválidas/conta inexistente viram **"E-mail ou senha incorretos"** (mensagem única, não revela qual campo), sessão inválida vira **"Sessão expirada — faça login novamente"**, e-mail já cadastrado, conta desativada e chave inválida também são traduzidos.

## LicenseCache — AuthMode/Email/SessionId retrocompatível (`src\LicenseCache.cs`)

- `LicenseCacheData` ganha três campos opcionais:
  - `AuthMode`: `"key"` ou `"account"`. Arquivos antigos sem o campo continuam válidos e são tratados como `"key"` (retrocompatível).
  - `Email`: somente exibição; não participa de nenhuma verificação de licença.
  - `SessionId`: sessão da conta para relogin silencioso.
- O modo conta não guarda chave de ativação (`Key=""`). A serialização sempre escreve os três campos; o parser trata a ausência deles como `AuthMode="key"`.
- Escrita atômica (`temp` + `File.Replace`) e leitura fail-closed preservadas (arquivo ausente/corrompido → `null`).

## LicenseGate — TryLogin/TryRegister/Logout/HasAccountSession (`src\LicenseGate.cs`)

- `TryLogin(email, password, out message)` e `TryRegister(email, password, licenseKey, out message)` delegam ao fluxo comum `AuthenticateAccount`, que mantém as garantias da ativação por chave:
  - Config presente (`OwnerId`/`AppName`) senão `NotConfigured`.
  - `success=true` **exige expiry** — sem expiry, fail-closed (sem cache, sem Premium, mensagem "Resposta inválida do servidor — tente novamente").
  - HWID da máquina atual usado em register/login; o cache é salvo com `AuthMode=account`, `Email` e `SessionId` (nunca a senha).
  - Sucesso → `Active`/Premium; falha → `NotActivated` (ou `NetworkFault`) com mensagem PT-BR e sem cache.
- `Logout()`: apaga o cache local (`ILicenseStore.Clear`, best-effort) e volta para `NotActivated`/Free, sem rede.
- `HasAccountSession` e `AccountEmail`: leitura local do cache (sem rede), somente para a UI identificar a conta logada; e-mail vazio quando não há sessão.
- `TryRefreshSession(out message)`: relogin silencioso pela `SessionId` salva (com rede, `type=check`). Sessão válida atualiza `lastContact`/`expiry`/`SessionId` e mantém Premium; sessão inválida/revogada apaga o cache e derruba para `NotActivated` ("faça login novamente"). **Pronto e testado, mas não ligado ao timer de reavaliação periódica nesta entrega** (pendência não-bloqueante).

## LoginForm — abas Entrar/Criar conta, senha mascarada (`src\LoginForm.cs`)

- Modal `Conta Willbot` (tema escuro do MainForm, `FixedDialog`, `ClientSize 440x372`, cancelável via `Cancelar`/`Esc`).
- `TabControl` com duas abas:
  - **Entrar**: campos `E-mail/usuário` e `Senha` (mascarada com `UseSystemPasswordChar = true`) + botão **Entrar**.
  - **Criar conta**: campos `E-mail/usuário`, `Senha` (mascarada) e `Chave de assinatura` + botão **Criar conta e ativar**.
- Validação local antes da rede (campos obrigatórios) e `EnsureConfigured` (sem `OwnerId`/`AppName`, aviso "Ativação não configurada" e nenhuma chamada).
- `RunAuth(isRegister, email, password, key, busyText)` roda em `ThreadPool`; o resultado volta à UI via `BeginInvoke` (`DialogResult.OK` em sucesso). `busy` desabilita os botões durante a chamada; cancelamento é sempre possível e não altera o plano.
- Construtores `( )`, `(LicenseGate)` e `(LicenseGate, bool registerTab)`; `SelectTab(bool register)` escolhe a aba (usado pelos caminhos do menu e testes).
- A senha digitada nunca é persistida, logada ou incluída em mensagens/exceções.

## MainForm — menu ⋮ "Sair da conta" e botão "Ativar chave" com 3 opções (`src\MainForm.cs`)

- Menu `⋮` do cabeçalho ganha **"Sair da conta"** (`accountMenuLogoutItem` → `LogoutAccountFromUi`). `UpdateAccountMenuState` o habilita apenas quando `HasAccountSession`; sem conta é no-op seguro.
- Botão **"Ativar chave"** nas páginas Premium bloqueadas (Heal, Auto Fishing, Trainer, Tools) passa a abrir um `ContextMenu` com **3 opções**:
  1. **Entrar com e-mail e senha** → `OpenAccountLogin()` (LoginForm na aba Entrar).
  2. **Criar conta** → `OpenAccountRegister()` (LoginForm na aba Criar conta).
  3. **Ativar com chave** → `ActivateLicenseFromUi()` (fluxo da v16, `ActivationForm`).
- Pós-sucesso de conta: `ApplyAccountSuccessUi` repete o padrão da ativação por chave — `licenseProvider.Refresh()`, `ApplyEditionUi()`, `RefreshAutomationStateUi()`, `RefreshUi()` e log — liberando Premium sem reiniciar.
- `LogoutAccountFromUi`: chama `StopPremiumModules("Sair da conta")` (para Heal/Fishing/Slime/Monk/Trainer/PushLoot pelo fluxo de STOP), depois `gate.Logout()`, `Refresh()`, `ApplyEditionUi()` e log. `General` permanece livre.
- Perfil/tooltip e log de licença passam a exibir `"Conta: <email>"` quando há sessão de conta.

## Segurança

- **Senha nunca vaza:** entra apenas no corpo urlencoded da requisição (`type=register`/`type=login`); não é persistida, logada, nem aparece em mensagens, resultados ou exceções; campos mascarados na UI; caso de teste varre as mensagens de login/register.
- **Fail-closed:** `success` sem expiry nunca concede Premium nem salva cache (register/login/refresh); UTC normalizado em toda comparação; mensagem de credenciais inválidas é única (não revela qual campo está errado).
- **HWID:** register/login/refresh usam o mesmo `SHA256(MachineGuid)`; cache com HWID diferente → `NotActivated`; sessão salva em outro computador → `NotActivated` + cache apagado.
- **Logout para módulos Premium:** "Sair da conta" derruba Premium pelos módulos pagos pelo fluxo de STOP, mantendo `General` livre; sem sessão de conta o item fica desabilitado e a ação é no-op.

## Validação

- `tests/LicenseSmoke.cs`: ampliado de 14 para **28 casos** — register/login com sucesso, senha errada, chave inválida no cadastro, cache account (HWID mismatch, expirado, logout), retrocompatibilidade do cache (`AuthMode=account` em disco), relogin por sessão (válida/inválida), tradução PT-BR e "senha nunca vaza em mensagens".
- `tests/MainFormSecuritySmoke.cs`: valida LoginForm (tipo presente, abas Entrar/Criar conta, campos mascarados via `UseSystemPasswordChar`, construtor `(LicenseGate)`), caminhos `OpenAccountLogin`/`OpenAccountRegister`/`LogoutAccountFromUi` (no-op com provider fake), menu `Sair da conta` e as 3 opções do botão `Ativar chave`.
- `build.ps1` compila `LoginForm.cs` no executável; `smoke.ps1` compila e executa o `LicenseSmoke` e o `MainFormSecuritySmoke` junto à suite completa.

## Resultado

- Build oficial gerado com sucesso: `build\UOPilotNew.exe`.
- Suite completa de smokes 100% verde (inclui os 28 casos de `LicenseSmoke` e o `MainFormSecuritySmoke`).
- Login/cadastro por e-mail/senha liberam Premium sem reiniciar; "Sair da conta" derruba Premium; modo chave da v16 permanece funcional como terceira opção.
