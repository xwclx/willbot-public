# Quality Gate Report - Conta Willbot (login por e-mail/senha, v17)

## Veredito: SHIP

- Build oficial concluído com sucesso (`build\UOPilotNew.exe`).
- Suite completa de smokes 100% verde.
- Nenhum bloqueador permaneceu aberto no escopo aprovado no discovery; a única pendência é não-bloqueante e registrada.

## Segurança validada

- **Senha nunca vaza**: a senha entra apenas no corpo urlencoded de `type=register`/`type=login`; campos mascarados no LoginForm (`UseSystemPasswordChar = true`); caso de teste verifica que a senha não aparece em nenhuma mensagem de login/register.
- **Fail-closed**: `success` sem expiry não concede Premium nem salva cache em register/login/refresh; UTC normalizado em todas as comparações; mensagem de credenciais inválidas é única ("E-mail ou senha incorretos"), sem revelar qual campo está errado.
- **HWID**: register/login/refresh usam o mesmo `SHA256(MachineGuid)`; cache ou sessão com HWID diferente → `NotActivated` (sessão em outro PC também apaga o cache).
- **Logout para módulos Premium**: "Sair da conta" chama `StopPremiumModules` (Heal, Auto Fishing, Trainer, Push Loot pelo fluxo de STOP), apaga o cache e mantém `General` livre; sem sessão de conta o item fica desabilitado e a ação é no-op.

## Os 28 casos do LicenseSmoke

Núcleo e fuso (herdados da v16, 1–14):

1. Config vazio → `NotConfigured`, sem premium; `TryActivate` não ativa.
2. Chave válida → `Active`/premium, cache salvo com hwid, servidor recebe key/hwid.
3. Chave inválida → `NotActivated`, sem premium, sem cache.
4. Expiry futuro → `Active`.
5. Expiry vencido além do grace → `Expired`.
6. Expiry vencido dentro do grace → `OfflineGrace` (premium mantido).
7. HWID mismatch → `NotActivated`.
8. Falha de rede → `NetworkFault`, sem cache, sem premium.
9. Clock rollback (`lastContact` no futuro além de 1h) → `Expired` (fail-closed).
10. Cache em disco real: roundtrip `Save`/`Load` + arquivo corrompido carrega `null`.
11. `KeyAuthPlanProvider`: NotActivated → Free, Active → Premium, default sem config → Free.
12. Fuso: clock local vs UTC com a mesma true-time não muda o estado (Active e Expired).
13. Reavaliação periódica: relógio avança → `Expired`/Free; cache renovado → `Active`/Premium.
14. Expiry-null fail-closed: `success` sem expiry → sem cache, sem Premium, mensagem de resposta inválida.

Conta Willbot (novos, 15–28):

15. Register com sucesso → `Active`/premium, cache salvo com `AuthMode=account`, `SessionId`, `Email` (exibição) e sem chave (`Key=""`); servidor recebe e-mail/chave.
16. Login com sucesso → `Active`/premium, cache com `AuthMode=account` e `SessionId`; servidor recebe e-mail.
17. `HasAccountSession`/`AccountEmail` → expõem a sessão de conta logada para a UI.
18. Login com senha errada → mensagem "E-mail ou senha incorretos", sem premium, sem cache.
19. Register com chave inválida → mensagem "Chave inválida", sem premium, sem cache.
20. Cache account com HWID mismatch → `NotActivated`.
21. Cache account expirado sem grace → `Expired`.
22. Logout → cache removido, `NotActivated`/Free, indicador de sessão limpo.
23. Retrocompatibilidade: cache antigo (sem `authMode`) carrega como `"key"` e avalia como premium.
24. Retrocompatibilidade: roundtrip de cache account em disco preserva `AuthMode`/`Email`/`SessionId`.
25. Relogin por sessão válida → renova `lastContact`/`expiry`/`SessionId` e mantém Premium.
26. Relogin por sessão inválida/revogada → apaga o cache e derruba para `NotActivated`.
27. Tradução PT-BR do `KeyAuthClient` (`TranslateAuthMessage`): senha incorreta, usuário inexistente, chave inválida, sessão expirada e vazia.
28. Senha nunca vaza: nenhuma mensagem de login/register contém a senha digitada.

## Suite completa (verde)

- `LicenseSmoke` (28 casos) — compilado por `smoke.ps1` com `PlanProvider`, `LicenseConfig`, `LicenseHwid`, `LicenseClient`, `LicenseCache`, `LicenseGate`, `KeyAuthPlanProvider`.
- `MainFormSecuritySmoke` — LoginForm alcançável (tipo, abas Entrar/Criar conta, campos `loginEmailBox`/`loginPasswordBox`/`registerKeyBox`, senha mascarada, construtor `(LicenseGate)`), caminhos `OpenAccountLogin`/`OpenAccountRegister`/`LogoutAccountFromUi` (no-op com provider fake), menu `Sair da conta` e botão `Ativar chave` com as 3 opções; validados também o bloqueio de starts em Free, a reabilitação em Premium e o STOP ALL livre.
- Todos os smokes regressivos (EditionGate, supervisor, hotkeys, persistência, barras, Trainer, Push Loot, Monk, Slime/Ammo, General, F12 hook, security blockers, UI metrics) permanecem verdes.

## Modelo comercial validado

- **Free sem conta/chave**: `General`, `Debug`, `Hotkeys` e `STOP ALL` 100% funcionais em qualquer estado de licença.
- **Premium com conta**: login/cadastro válidos liberam Premium sem reiniciar; "Sair da conta" derruba Premium pelos módulos pagos.
- **Ativação por chave preservada**: terceira opção do menu "Ativar chave" (`ActivationForm`), fluxo da v16 intacto.
- Nenhum log expõe credenciais, senha, chave ativada ou HWID.

## Pendência não-bloqueante (registrada)

- **Revogação server-side durante a sessão**: `TryRefreshSession` está pronto e testado (casos 25–26), mas não está ligado ao timer de reavaliação periódica (hoje a reavaliação é local sobre o cache). Revogar/excluir a conta no servidor só é percebido em um novo login/refresh manual. Evolução futura: conectar `TryRefreshSession` ao ciclo de reavaliação e/ou a um `check` periódico online.

## Conclusão

As garantias de segurança (senha nunca vaza, fail-closed, HWID, logout para módulos Premium), os 28 casos de `LicenseSmoke`, a cobertura de UI (`LoginForm`, menu `Sair da conta`, botão com 3 opções) e a suite completa verde sustentam a decisão **SHIP**.
