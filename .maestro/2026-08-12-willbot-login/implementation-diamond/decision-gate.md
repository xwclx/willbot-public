# Decision Gate - Conta Willbot (login por e-mail/senha, v17)

## Decisão: SHIP

A entrega está aprovada. O login e a criação de conta por e-mail/senha foram adicionados sobre o núcleo KeyAuth, com cache retrocompatível, logout para os módulos Premium, segurança fail-closed e senha nunca exposta, atingindo todos os critérios definidos no discovery.

## Critérios atendidos

- **API KeyAuth (register/login/refresh):** `ILicenseServer`/`KeyAuthClient` ganham `Register` (`type=register`, com chave), `Login` (`type=login`) e `RefreshSession` (`type=check`), C# 5/.NET 4 sem NuGet, mesmo HWID e `init` obrigatório.
- **LicenseCache retrocompatível:** novos campos `AuthMode` (`"key"`/`"account"`), `Email` (exibição) e `SessionId` (relogin); arquivos antigos sem os campos continuam válidos como `"key"`; modo conta não guarda chave de ativação.
- **LicenseGate:** `TryLogin`/`TryRegister` (fluxo comum `AuthenticateAccount`), `Logout` (apaga cache, Free), `HasAccountSession`/`AccountEmail` (somente exibição, sem rede) e `TryRefreshSession` (relogin silencioso, pronto e testado).
- **LoginForm:** modal `Conta Willbot` com abas **Entrar**/**Criar conta**, senha mascarada (`UseSystemPasswordChar`), rede em ThreadPool + `BeginInvoke`, cancelável e sem bloquear a UI.
- **MainForm:** item **"Sair da conta"** no menu `⋮` (habilitado apenas com sessão de conta) e botão **"Ativar chave"** com 3 opções — Entrar com e-mail e senha, Criar conta, Ativar com chave (fluxo da v16 preservado).
- **Segurança:** senha nunca vaza (corpo urlencoded + máscara + teste anti-vazamento); fail-closed em `success` sem expiry; UTC normalizado; HWID único em register/login/refresh; logout derruba Premium pelos módulos pagos mantendo `General` livre.
- **Sem bloqueio:** login/cadastro e qualquer falha nunca bloqueiam `General`, `Debug`, `Hotkeys` nem `STOP ALL`.
- **Suite verde:** build oficial concluído, `LicenseSmoke` com **28 casos** verdes, `MainFormSecuritySmoke` validando LoginForm, caminhos de conta e o menu, e a suite completa de smokes 100% verde.

## Pendência não-bloqueante (registrada)

- **Revogação server-side durante a sessão:** `TryRefreshSession` está pronto e testado, mas não ligado ao timer de reavaliação periódica (local sobre o cache). Revogação no servidor só é percebida em novo login/refresh manual. Não bloqueia o SHIP; evolução futura conecta `TryRefreshSession` ao ciclo de reavaliação/`check` periódico.

## Aprovação

**SHIP.** Não há bloqueadores abertos para este escopo.
