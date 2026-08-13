# Diverge Report - Conta Willbot (login por e-mail/senha)

## Objetivo

Consolidar a direção aprovada para adicionar login por conta (e-mail/senha) ao Willbot, sobre o KeyAuth já integrado na v16. Este documento registra o pedido do usuário, o fluxo aprovado, as alternativas, os invariantes de segurança, os riscos e os critérios de validação; nenhuma alteração de código faz parte desta etapa.

## Pedido explícito do usuário

O usuário solicitou login por e-mail/senha como forma de ativar a assinatura:

- Login por **e-mail/senha** (modo conta) como alternativa à ativação por chave.
- **Criação de conta** informando e-mail, senha e chave de assinatura (o cadastro exige chave válida).
- **Sem bloqueio**: login e cadastro nunca bloqueiam o uso do executável nem as funções `Free`.
- **Sair da conta** a partir do menu do aplicativo, derrubando o Premium.

O pedido explícito constitui aprovação humana e fundamenta um gate `GO`.

## Direção aprovada

### API KeyAuth (register/login/refresh)

- O cliente KeyAuth (C# 5 / .NET 4, sem NuGet) estende `ILicenseServer` com:
  - `Register(email, password, licenseKey, hwid)` — `type=register`, `username` (e-mail), `pass`, `key`, `hwid`.
  - `Login(email, password, hwid)` — `type=login`, `username` (e-mail), `pass`, `hwid`.
  - `RefreshSession(sessionId, hwid)` — `type=check`, `sessionid`, `hwid` (relogin silencioso da sessão salva).
- Todas as chamadas passam pelo `init` obrigatório e usam o mesmo HWID de ativação/verificação.
- A **senha nunca é logada nem ecoada**: entra apenas no corpo urlencoded da requisição e não aparece em mensagens, resultados, exceções ou logs.
- As chamadas de rede rodam fora da thread de UI (ThreadPool + `BeginInvoke`), mantendo o modal responsivo.

### LicenseCache — AuthMode/Email/SessionId retrocompatível

- O cache local (`runtime\license.json`) ganha três campos opcionais:
  - `AuthMode`: `"key"` ou `"account"`. Arquivos antigos sem o campo continuam válidos e são tratados como `"key"` (retrocompatível).
  - `Email`: somente exibição (quem está logado); não participa de nenhuma verificação.
  - `SessionId`: sessão da conta para relogin silencioso.
- O modo conta **não guarda chave de ativação** (`Key=""`).
- Escrita atômica (`temp` + `File.Replace`) preservada; arquivo ausente/corrompido retorna `null`.

### LicenseGate — TryLogin/TryRegister/Logout/HasAccountSession

- `TryLogin(email, password, out message)` e `TryRegister(email, password, licenseKey, out message)` compartilham o fluxo comum `AuthenticateAccount`: config presente, fail-closed em resposta sem expiry, HWID da máquina atual, UTC, e salvam o cache com `AuthMode=account` em caso de sucesso.
- `Logout()`: apaga o cache local e volta a `NotActivated`/Free, sem rede.
- `HasAccountSession` / `AccountEmail`: leitura local do cache (sem rede) para a UI exibir a sessão de conta.
- `TryRefreshSession(out message)`: relogin silencioso pela sessão salva (opcional, com rede). Se a sessão foi revogada/expirada no servidor, o cache é apagado e o estado cai para `NotActivated`. Fica **pronto, mas não ligado** ao timer de reavaliação periódica nesta entrega (pendência não-bloqueante).

### LoginForm — abas Entrar/Criar conta, senha mascarada

- Modal `Conta Willbot` (tema escuro consistente com o MainForm, `FixedDialog`, cancelável).
- `TabControl` com duas abas: **Entrar** (e-mail/usuário + senha) e **Criar conta** (e-mail/usuário + senha + chave de assinatura).
- Campos de senha **mascarados** (`UseSystemPasswordChar = true`).
- Login/cadastro em `ThreadPool`; resultado volta à UI via `BeginInvoke`; botões desabilitados durante a chamada (`busy`).
- `EnsureConfigured` valida `OwnerId`/`AppName` antes de qualquer chamada; sem config exibe aviso e não faz rede.
- `SelectTab(bool register)` permite abrir direto na aba desejada.

### MainForm — menu ⋮ "Sair da conta" e botão "Ativar chave" com 3 opções

- Menu `⋮` do cabeçalho ganha **"Sair da conta"**, habilitado somente quando existe sessão de conta (`HasAccountSession`).
- Botão **"Ativar chave"** nas páginas Premium bloqueadas ganha um menu com **3 opções**:
  1. **Entrar com e-mail e senha** → abre `LoginForm` na aba Entrar.
  2. **Criar conta** → abre `LoginForm` na aba Criar conta.
  3. **Ativar com chave** → mantém o fluxo de chave da v16 (`ActivationForm`).
- Pós-sucesso de conta: mesmo padrão da ativação por chave (`Refresh` + `ApplyEditionUi` + reabilitação sem reiniciar).
- `Sair da conta` derruba Premium como na expiração: `StopPremiumModules` (Heal, Auto Fishing, Trainer, Push Loot pelo fluxo de STOP), `Logout` e reaplicação da Edition. `General` permanece livre.

## Alternativas consideradas

- **Somente ativação por chave (v16 atual):** mantida como terceira opção do menu; não substitui o pedido de login por conta.
- **Login sem cadastro:** rejeitado; o cadastro por e-mail/senha + chave é parte do pedido (o e-mail vira username na KeyAuth).
- **Persistir senha ou token no cache:** rejeitado; o cache guarda apenas e-mail (exibição) e `SessionId` (relogin), nunca a senha.
- **Relogin automático incondicional:** rejeitado; `TryRefreshSession` existe e é testado, mas não é ligado ao timer nesta entrega (avaliação periódica continua local sobre o cache).
- **Campo de senha sem máscara:** rejeitado; `UseSystemPasswordChar = true` nos dois campos de senha.

## Critérios de validação

- Login e cadastro por e-mail/senha funcionam sem bloquear o executável nem as funções `Free`.
- Login/cadastro válidos salvam cache com `AuthMode=account`, `Email` (exibição) e `SessionId`; Premium liberado sem reiniciar.
- Senha errada, chave inválida no cadastro, conta desativada e sessão inválida produzem mensagem PT-BR clara, sem Premium e sem cache.
- A senha nunca aparece em mensagens, resultados, logs ou exceções (coberto por caso de teste).
- `LicenseCache` retrocompatível: arquivo antigo sem `authMode` continua válido como `"key"`.
- `Logout` apaga o cache, derruba Premium pelos módulos pagos e mantém `General` livre.
- `Sair da conta` habilitado apenas com sessão de conta; sem conta é no-op seguro.
- `TryRefreshSession` pronto e testado (sessão válida renova; inválida/revogada derruba para `NotActivated`), com a pendência explícita de não estar ligado ao timer periódico.

## Riscos

- **Revogação server-side durante a sessão:** o timer de reavaliação é local sobre o cache; `TryRefreshSession` (que consulta o servidor) não está ligado a ele nesta entrega — revogação no servidor só é percebida em um novo login/refresh manual. Não bloqueante; próxima evolução conecta `TryRefreshSession` ao ciclo de reavaliação.
- **Vazamento de senha:** mitigado por senha somente no corpo urlencoded, nunca logada, e por caso de teste que varre mensagens.
- **Cadastro com chave vinculada a outro HWID:** o KeyAuth rejeita; mensagem traduzida e uso `Free` intacto.
- **Sessão roubada/vazada no cache:** `SessionId` habilitaria relogin; o `hwid` do cache ainda é validado e mismatch derruba para `NotActivated`.
- **Cache corrompido:** continua `null` → `NotActivated`, nunca licença válida.

## Saída da divergência

A direção está definida e possui aprovação humana explícita. Os riscos de revogação server-side, vazamento de senha, HWID e corrupção de cache não bloqueiam o avanço, mas as invariantes de segurança e os critérios acima são obrigatórios para considerar a implementação concluída.
