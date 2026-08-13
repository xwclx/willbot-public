# Learned Report - Login Obrigatório na Abertura (Opção A, v18)

## O que funcionou

- **Login obrigatório sem novo sistema**: `RequireLoginIfNeeded` reaproveitou o `LoginGate` existente — avaliação local (`IsAuthenticated` lê o cache), modal com `LoginForm` e `Application.Exit` no cancelamento. Virou um gate de startup, não uma reescrita da máquina de licença.
- **`IsAuthenticated` vs `IsPremium`**: separar "logado/autenticado" de "Premium" resolveu a conta FREE logada — autenticada porém na Edition Free. O `KeyAuthPlanProvider.Refresh` precisou de `IsAuthenticated && CurrentEdition == Premium` para conceder Premium, e o gate de abertura só exigiu `IsAuthenticated`.
- **`FreeKey` como prefill read-only**: pré-preencher o campo de chave no `Criar conta` e torná-lo `ReadOnly` eliminou o cadastro com chave digitada pelo cliente; o `LicenseGate` mantém o fail-closed (sem `FreeKey` configurada → "Chave gratuita não configurada", sem rede, sem cache) como segunda linha de defesa além da UI.
- **Tier por nome (B2)**: como a API do KeyAuth não devolve "level", a decisão por `SubscriptionName` (contém "free" → Free; senão paga → Premium; vazio → Free) se mostrou simples e fail-safe. `SubscriptionLevel` ficou persistido apenas por compatibilidade, sem peso na decisão.
- **Dois executáveis (B3)**: compilar o mesmo código com e sem `/define:SMOKE` isolou o bypass de login e o `--smoke-ui` no exe de teste; o exe vendido literalmente não contém o construtor de bypass, e o `MainFormSecuritySmoke` valida isso por reflexão contra a produção.

## O que custou mais (e por que existe agora)

- **B1 — expiry string/número**: a resposta real do KeyAuth traz `"expiry":"1750000000"` entre aspas; o parse antigo só aceitava número e produzia `ExpiryUtc = null` — login/ativação recusados indevidamente. `TryReadLong` passou a ignorar a aspa de abertura e parar no primeiro não-dígito, cobrindo string e número com a mesma data UTC (casos 33 e 35).
- **B3 — separar produção de teste**: sem a separação, `--smoke-ui` permitiria pular o login no exe vendido (backdoor). O `Program.Main` em produção retorna imediatamente ao receber `--smoke-ui`, e o smoke de B3 exige exit 0 **sem** métricas/screenshots; a UI smoke só funciona no `UOPilotNew.smoke.exe`.
- **FreeKey vazio vs "não configurada"**: distinguir "sem ownerid/appname" (ativação não configurada) de "sem FreeKey" (chave gratuita não configurada) deu mensagens determinísticas ao cliente e deixou claro ao vendedor que o cadastro free **só** volta a funcionar criando a chave `FREE` no painel KeyAuth.

## Lições e decisões registradas

- **`FreeKey` embutida no build, não hardcoded**: a chave Free entra via `assets\keyauth.config.txt` (git-ignored) gerando `src\LicenseConfig.g.cs` — sem segredo no assembly nem no repo. Trocar a chave exige reconfigurar e recompilar, o que é intencional para o dono controlar a chave `FREE`.
- **Fail-closed sempre presente**: sem `FreeKey`, sem expiry, sem nome de subscrição, HWID incompatível — em todos os casos o gate nega com mensagem clara; nenhuma condição desconhecida concede acesso.
- **Avaliação local no startup**: o gate de abertura não faz rede; decide pelo cache (`IsAuthenticated`), mantendo a abertura rápida e o comportamento determinístico com falha de rede.
- **Fluxos v16/v17 preservados**: chave paga e conta por e-mail/senha seguem como caminhos válidos; o login obrigatório é o portão de entrada, não uma substituição dos modos.

## Próximos passos sugeridos (não bloqueantes)

- Criar a chave `FREE` no painel KeyAuth e preencher `assets\keyauth.config.txt` antes de distribuir a primeira build (hoje o cadastro free fica bloqueado com aviso).
- Ligar `TryRefreshSession` (relogin por sessão, v17) ao timer de reavaliação periódica e/ou a um `check` online para perceber revogação/exclusão de conta durante a sessão.
- Revisar visualmente em DPI físico de 125% e 150% e executar teste integrado no cliente DeusOld real.
- Definir o fluxo de renovação da chave paga (30 dias) e de troca de HWID para contas; calibrar a janela de `OfflineGrace` (hoje `GraceDays=3`).
