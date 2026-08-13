# Learned Report - Conta Willbot (login por e-mail/senha, v17)

## O que funcionou

- **Reuso do núcleo KeyAuth (v16)**: register/login/refresh reaproveitaram `HttpWebRequest`, `init`, HWID, parse JSON tolerante, cache atômico e a máquina de estados sem redesenhar nada. O fluxo de conta entrou como mais um caso do mesmo `LicenseGate`, não como um sistema paralelo.
- **Fluxo comum `AuthenticateAccount`**: `TryLogin` e `TryRegister` compartilham a mesma validação (config presente, fail-closed de expiry, HWID, UTC), evitando divergência entre os dois caminhos e garantindo as mesmas garantias da ativação por chave.
- **Cache retrocompatível por campos opcionais**: `AuthMode`/`Email`/`SessionId` são lidos com default no parser — arquivo antigo sem os campos continua válido como `"key"`. A migração aconteceu por default de parse, sem versão nova de schema nem `.legacy.bak`.
- **LoginForm em ThreadPool + `BeginInvoke`**: o mesmo padrão do `ActivationForm` manteve o modal responsivo; o `busy` desabilita os botões e o cancelamento nunca deixa estado intermediário.
- **"Sair da conta" como expiração**: `LogoutAccountFromUi` reaproveitou `StopPremiumModules` — derrubar a conta virou o mesmo fluxo de STOP da expiração, com `General` intacto e sem duplicar lógica de parada.

## O que custou mais (e por que existe agora)

- **Senha nunca vaza**: o ponto mais sensível do escopo. A senha foi restrita ao corpo urlencoded de `type=register`/`type=login` e a mensagem de credenciais inválidas é única ("E-mail ou senha incorretos") para não revelar qual campo está errado; o caso 28 do `LicenseSmoke` varre as mensagens de login/register procurando a senha digitada.
- **Parse de `sessionid`**: a resposta de register/login/check devolve o `SessionId` fora do campo `subscriptions`; `ParseAuthResponse` precisou ler esse campo novo além do `success`/`expiry` já conhecidos, com o mesmo parse tolerante (retorna `""` se ausente).
- **Mensagens de conta em PT-BR**: as falhas de register/login chegam com textos variados do KeyAuth; `TranslateAuthMessage` mapeia os padrões comuns (password/username/session/license/already registered/banned) sem ecoar o e-mail digitado.

## Lições e decisões registradas

- **`Email` no cache é somente exibição**: nunca participa de verificação; serve apenas para o tooltip do perfil e o log "Conta: <email>". Não é usado em nenhuma decisão de licença.
- **`SessionId` no cache é intencional**: habilita o relogin silencioso (`type=check`) sem pedir a senha de novo; a validação de HWID no relogin mitiga uso em outro PC. A senha nunca é persistida.
- **`TryRefreshSession` pronto mas desligado**: a revogação server-side durante a sessão ainda não é percebida automaticamente — a reavaliação periódica de 60s continua local sobre o cache. Ficou registrado como pendência não-bloqueante; ligar ao timer envolve uma chamada de rede periódica (decisão de abuso/custo, não de viabilidade).
- **Modo chave intacto**: a v16 segue como terceira opção do botão "Ativar chave"; nenhum fluxo de conta substitui ou depreca a ativação por chave.

## Próximos passos sugeridos (não bloqueantes)

- Conectar `TryRefreshSession` ao timer de reavaliação periódica (ou a um `check` periódico online) para perceber revogação/exclusão de conta no servidor durante a sessão.
- Definir o fluxo comercial de "esqueci a senha" e de troca de HWID para contas (o relogin hoje exige o mesmo computador; troca de máquina precisa de novo login).
- Avaliar o comportamento com rede lenta/offline para o login (hoje `NetworkFault` com mensagem clara e sem cache).
