# Build Report - Login Obrigatório na Abertura (Opção A, v18)

## Objetivo

Implementar a **Opção A** aprovada no discovery: o login passa a ser **obrigatório na abertura** (sem pular; fechar/cancelar a janela de login fecha o programa), o cadastro de novos clientes usa a **chave grátis embutida** (`FreeKey` — o cliente só digita e-mail e senha) e a distinção Free vs Premium passa a ser derivada do **nome da subscrição KeyAuth** (`FREE` → módulos Free; qualquer nome pago, ex. `MENSAL`/`PREMIUM` → `Premium`). A ativação por chave paga (v16) e o login/cadastro por e-mail/senha (v17) continuam funcionando sem regressão.

Correções aplicadas: **B1** (expiry aceito como string E número), **B2** (tier decidido pelo nome da subscrição, não por `level`) e **B3** (dois executáveis: produção sem bypass de login e sem honrar `--smoke-ui`; smoke com `/define:SMOKE` apenas para testes).

## Startup gate — login obrigatório (`src\MainForm.cs`)

- Novo campo `mandatoryLoginEnabled = true` (sempre ligado em produção).
- `RequireLoginIfNeeded()` é chamado de `OnShown`: avaliação **puramente local** (`licenseProvider.Gate.IsAuthenticated` lê o cache, sem rede). Com cache válido (já logado/ativado antes) o programa abre direto; sem cache válido, o `LoginForm` é aberto **modal**.
- Resultado `DialogResult.OK` → `ApplyAccountSuccessUi("Login obrigatório realizado. Bem-vindo.")` e o uso é liberado.
- **Fechar/cancelar a janela de login = fechar o programa**: `Application.Exit(); Close();` — não existe "Entrar depois", "pular login" nem uso Free anônimo na abertura.
- No-op seguro quando `mandatoryLoginEnabled == false`, `licenseProvider == null` (provider fake injetado pelos smokes) ou `finalDisposeStarted`.
- `LicenseGate.IsAuthenticated` distingue "logado/autenticado" de "Premium": conta `FREE` autenticada está logada porém na Edition Free.

## FreeKey embutida e cadastro simplificado

- `LicenseConfig.FreeKey` (classe partial): `build.ps1` gera `src\LicenseConfig.g.cs` a partir de `assets\keyauth.config.txt` (chave `FREEEKEY`/`FREEKEY`, uma por linha, junto de `ownerid`/`appname`/`appversion`). O arquivo é **ignorado pelo git**; a chave Free não fica hardcoded no assembly.
- `LoginForm` (`src\LoginForm.cs`): aba **Criar conta** pré-preenche o campo de chave com o `FreeKey` (`registerKeyBox.Text = LicenseConfig.FreeKey`) e o torna **somente leitura** (`ReadOnly = true`). O cliente digita **somente e-mail e senha**.
- `RegisterClick` valida os campos obrigatórios (e-mail/senha/chave) e dispara `RunAuth(true, ...)` em ThreadPool; o resultado volta à UI via `BeginInvoke` (`DialogResult.OK` em sucesso).
- Avisos determinísticos no LoginForm: sem `ownerid`/`appname` → "Ativação não configurada — entre em contato com o suporte"; com config mas sem `FreeKey` → "Chave gratuita não configurada — entre em contato com o suporte".

## FreeKey vazio = cadastro free bloqueado (fail-closed)

- `LicenseGate.AuthenticateAccount` (fluxo comum de register/login), ramo `isRegister`: se `LicenseConfig.FreeKey` estiver vazio → `NotActivated`, mensagem **"Chave gratuita não configurada"**, **sem chamar o servidor e sem salvar cache**. Determinístico, nunca abre caminho nem trava.
- O mesmo gate aparece na UI: `RegisterClick` com chave vazia exibe "Chave gratuita não configurada".
- `build.ps1` emite aviso no build quando `FreeKey` está vazio: *"Aviso: FreeKey (chave gratuita) não configurado em assets\keyauth.config.txt — o cadastro de conta gratuita ficará bloqueado."*
- Comportamento esperado de operação: o cadastro free só volta a funcionar quando o **dono criar uma chave `FREE` no painel KeyAuth** e preenchê-la em `assets\keyauth.config.txt` (o executável vendido não precisa ser recompilado? — como o valor é embutido no build, a correção exige regenerar o `.g.cs`; o gate nunca concede "atalho").

## Correção B1 — expiry string/número (`src\LicenseClient.cs`)

- `TryReadLong` aceita **tanto** valor numérico puro (`"expiry":1750000000`) **quanto** número entre aspas (`"expiry":"1750000000"`): tolera espaços após os dois-pontos, ignora a aspa de abertura e para no primeiro não-dígito. A API real do KeyAuth devolve o `expiry` como string.
- `FindExpiryUtc` prefere o `expiry` dentro de `info.subscriptions`; senão usa o primeiro `"expiry":` do corpo; converte unix seconds para `DateTime` UTC (soma manual sobre o epoch, pois `DateTimeOffset.FromUnixTimeSeconds` não existe no .NET 4). Antes do fix, a resposta real (string) produzia `ExpiryUtc = null` e o login/ativação eram recusados (fail-closed indevido).
- Caso 33 do `LicenseSmoke` prova que string e número geram a **mesma** data UTC.

## Correção B2 — tier pelo NOME da subscrição (`src\LicenseGate.cs`)

- A API do KeyAuth não devolve "level"; a distinção é pelo **nome** em `info.subscriptions[].subscription`.
- `LicenseGate.IsFreeTier`: lê `cache.SubscriptionName`; nome vazio/ausente (cache legado) → `Free` (fail-safe, nunca Premium); nome contendo "free" (ignorando caixa/trim) → `Free`; **qualquer outro nome** (`MENSAL`, `PREMIUM`, paga) → `Premium`.
- `SubscriptionLevel` continua sendo persistido por compatibilidade, mas **não participa da decisão**.
- `CurrentEdition` deriva de `IsFreeTier`; `IsPremium` exige autenticado E edição paga; `KeyAuthPlanProvider.Refresh()` concede `Edition.Premium` apenas quando `gate.IsAuthenticated && gate.CurrentEdition == Premium`, caso contrário `Free`.
- `LicenseClient.FindSubscriptionInfo` lê a primeira assinatura (`"subscription":` ou `"name":`) e o `level` (que fica apenas como campo informativo); múltiplas assinaturas → primeira; ausente → nome vazio/nível 0 (fail-safe Free).
- `TryRefreshSession` também atualiza `SubscriptionName` na revalidação, permitindo que uma conta promovida a paga (ou rebaixada para FREE) mude de edição na próxima revalidação.

## Correção B3 — dois executáveis (`build.ps1` / `build-smoke.ps1` / `src\Program.cs`)

- **Produção** (`build.ps1` sem `-Smoke`): gera `build\UOPilotNew.exe` **sem** `/define:SMOKE`. Não contém o construtor de bypass de login (`MainForm(IGlobalHotkeyPlatform, bool)` é `#if SMOKE`) e **não honra `--smoke-ui`**: `Program.Main` retorna imediatamente quando o argumento é recebido (o app fecha/ignora sem abrir a janela principal).
- **Smoke** (`build.ps1 -Smoke` ou `build-smoke.ps1`): compila o **mesmo código** com `/define:SMOKE` e gera `build\UOPilotNew.smoke.exe`. Contém `SmokeHotkeyPlatform`, `Capture`, o construtor de bypass e o caminho `--smoke-ui` (abre a UI sem login para captura de páginas). Apenas para testes/UI smoke, nunca vendido.
- `build.ps1` lê `assets\keyauth.config.txt`, gera/remover `src\LicenseConfig.g.cs` conforme configurado, e falha o build se um PNG/ícone embutido faltar (contrato v14/v15 preservado).
- `smoke.ps1` (Blocker B3): valida que `UOPilotNew.exe --smoke-ui` **em produção** fecha com exit 0, sem gerar métricas/screenshots; a UI smoke usa o `UOPilotNew.smoke.exe`; `MainFormSecuritySmoke` roda contra o executável de **produção** e confirma que o construtor de bypass **não existe**; o fallback local de hotkeys usa o executável smoke (que possui o bypass).

## Plano KeyAuth Developer (10.000 usuários)

- Conta KeyAuth contratada no plano **Developer (até 10.000 usuários)** para acomodar a base de cadastros via `FreeKey`.
- A capacidade do plano é pressuposto para a escala; a gestão de licenças Free (criação/renovação da chave `FREE` no painel) é responsabilidade do vendedor. Se o `FreeKey` falhar/exaurir, o cadastro falha com mensagem clara — nunca trava (fail-closed).

## Validação

- `tests/LicenseSmoke.cs`: ampliado de 28 para **35 casos**. Novos (26–35):
  - 26) Subscrição `FREE` por login → autenticado, Edition Free, sem premium.
  - 27) Subscrição `MENSAL` por login → autenticado e Premium.
  - 28) Chave `FREE` por ativação → autenticado, Edition Free.
  - 29) Nome/subscrição ausente → Free (fail-safe, nunca Premium).
  - 30) Conta FREE expirada → sem acesso (fail-closed).
  - 31) Register sem `FreeKey` configurada → bloqueado com "Chave gratuita não configurada", sem servidor e sem cache.
  - 32) Parse real do `KeyAuthClient`: subscriptions (nome/nível), múltiplas → primeira, ausente → vazio/nível 0.
  - 33) **B1**: expiry como string e como número → mesma data UTC.
  - 34) **B2**: tier por nome — `FREE` → Free, `MENSAL`/`PREMIUM` → Premium, vazio → Free (mesmo com level alto).
  - 35) Resposta real do KeyAuth (expiry string + subscription `MENSAL`) → `Active` + `Premium`.
- `tests/MainFormSecuritySmoke.cs` (roda contra o exe de produção): bloco Opção A/B3 — campo `mandatoryLoginEnabled` e método `RequireLoginIfNeeded` presentes; construtor de bypass `(IGlobalHotkeyPlatform, bool)` **ausente** no exe vendido; `licenseProvider == null` com provider fake anula o login obrigatório; `RequireLoginIfNeeded` é no-op com provider fake; `LicenseGate` expõe `IsAuthenticated`/`CurrentEdition`/`IsFreeTier`; sem config → não autentica, Edition Free e LoginForm exibe "não configurada". Também valida o LoginForm com `FreeKey` pré-preenchido/read-only.
- `smoke.ps1` compila/executa o `LicenseSmoke` (35 casos), o `MainFormSecuritySmoke` e a suite completa; executa a UI smoke com `UOPilotNew.smoke.exe` e o teste B3 de `--smoke-ui` em produção.

## Resultado

- Build oficial gerado com sucesso: `build\UOPilotNew.exe` (produção, sem SMOKE).
- Build de smoke gerado com sucesso: `build\UOPilotNew.smoke.exe` (`build.ps1 -Smoke` / `build-smoke.ps1`).
- Suite completa de smokes **100% verde**, incluindo os **35 casos** de `LicenseSmoke` e o bloco Opção A/B3 do `MainFormSecuritySmoke`.
- Login obrigatório na abertura, cadastro free via `FreeKey` (somente e-mail+senha), tier por nome da subscrição, `FreeKey` vazio bloqueando cadastro free com mensagem clara, e ativação por chave paga (v16) e conta (v17) preservadas.
