# Decision Gate - Conta Willbot (login por e-mail/senha)

## Decisão: GO

**Confiança: Alta.** O pedido explícito do usuário por login/cadastro por e-mail/senha constitui aprovação humana para prosseguir com a direção documentada em `diverge-report.md`. Este gate aprova o escopo e os critérios; nenhuma alteração de código é autorizada ou realizada nesta etapa documental.

## Escopo aprovado

1. **API KeyAuth (register/login/refresh):** `ILicenseServer` ganha `Register`, `Login` e `RefreshSession`; `type=register`, `type=login` e `type=check` com o mesmo HWID e `init` obrigatório, em C# 5/.NET 4 sem NuGet.
2. **LicenseCache retrocompatível:** novos campos opcionais `AuthMode` (`"key"`/`"account"`), `Email` (exibição) e `SessionId` (relogin); arquivos antigos sem os campos continuam válidos como `"key"`; modo conta não guarda chave de ativação.
3. **LicenseGate:** `TryLogin`, `TryRegister` (fluxo comum `AuthenticateAccount`), `Logout` (apaga cache, Free), `HasAccountSession`/`AccountEmail` (somente exibição, sem rede) e `TryRefreshSession` (relogin silencioso; pronto, não ligado ao timer).
4. **LoginForm:** modal `Conta Willbot` com abas **Entrar**/**Criar conta**, campos de senha **mascarados**, rede em ThreadPool + `BeginInvoke`, cancelável e sem bloqueio.
5. **MainForm:** item **"Sair da conta"** no menu `⋮` (habilitado apenas com sessão de conta) e botão **"Ativar chave"** com 3 opções — Entrar com e-mail e senha, Criar conta, Ativar com chave.
6. **Sem bloqueio:** login/cadastro e qualquer falha de conta nunca bloqueiam o executável nem `General`, `Debug`, `Hotkeys` e `STOP ALL`.

## Invariantes obrigatórios

- `Free` funciona sempre, em qualquer estado de conta e em qualquer falha (rede, sessão, cache).
- `Premium` só é concedido com conta válida (ou chave), HWID compatível e assinatura vigente; `success` sem expiry é fail-closed.
- A senha **nunca** é persistida, logada, ecoada em mensagens ou incluída em exceções; só entra no corpo urlencoded da requisição.
- O cache nunca vale sozinho como prova; `AuthMode`/`Email`/`SessionId` são retrocompatíveis e `Email` não participa de verificação.
- HWID é único e consistente (`SHA256(MachineGuid)`) entre register, login e refresh; mismatch resulta em `NotActivated`.
- `Logout` derruba Premium pelos módulos pagos (fluxo de STOP) e nunca afeta `General`.
- Rede, serialização e IO nunca rodam na thread de UI; falha não congela a interface.
- Nenhum log contém credenciais, senha, chave de ativação ou HWID.

## Critérios de aceite

- Login e cadastro por e-mail/senha funcionam e liberam Premium sem reiniciar, sem bloquear o app.
- Cadastro exige e-mail, senha e chave de assinatura válida; login exige e-mail e senha.
- Senha errada, chave inválida, conta desativada e sessão inválida produzem mensagem PT-BR, sem Premium e sem cache.
- Senha nunca aparece em nenhuma mensagem (verificado por caso de teste).
- `runtime\license.json` com `AuthMode=account` persiste Email/SessionId e não guarda chave; cache antigo sem os campos carrega como `"key"`.
- `Logout` apaga o cache, para os módulos Premium e mantém `General` livre; `Sair da conta` é no-op sem sessão.
- `TryRefreshSession`: sessão válida renova e mantém Premium; sessão inválida/revogada apaga o cache e derruba para `NotActivated`.
- Suite completa de smokes verde, incluindo `LicenseSmoke` com 28 casos e `MainFormSecuritySmoke` validando LoginForm, caminhos de conta e o menu.

## Riscos aceitos com condição

- **Revogação server-side durante a sessão:** aceito com `TryRefreshSession` pronto e testado, mas não ligado ao timer periódico — documentado como pendência não-bloqueante para uma evolução futura.
- **Vazamento de senha:** aceito somente com senha restrita ao corpo da requisição, máscara na UI e caso de teste anti-vazamento.
- **Sessão revogada/roubada:** aceito com validação de HWID no relogin e fail-closed para `NotActivated`.
- **Cadastro em outro HWID:** aceito com mensagem clara e procedimento externo (painel do vendedor), sem reativação automática.

## Fora de escopo

- Ligar `TryRefreshSession` ao timer de reavaliação periódica (revogação server-side automática durante a sessão).
- Persistir senha ou token de acesso no cache ou no disco.
- Bloquear o executável ou funções `Free` por ausência de login.
- Dependências NuGet ou bibliotecas JSON externas no cliente C# 5/.NET 4.
- Qualquer alteração de código nesta etapa.

## Aprovação do gate

**GO aprovado pelo pedido explícito do usuário.** Uma futura implementação está liberada estritamente dentro do escopo acima, com base em `diverge-report.md`. O atendimento às invariantes de segurança (senha nunca vaza, fail-closed, HWID, logout para módulos Premium) e aos critérios de conta, cache retrocompatível e sem-bloqueio é obrigatório antes da conclusão.
