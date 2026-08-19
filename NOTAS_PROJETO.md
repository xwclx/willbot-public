# WILLBOT - Notas de handoff

> Arquivo de continuidade: em uma nova conversa, leia este arquivo antes de alterar o projeto.
> Versao final atualizada em 2026-08-12.
> Estado atual: v18 (login obrigatorio na abertura - Opcao A) / app v1.0 com modelo comercial FREE/Premium; schema de configuracao permanece v12.
> **v1.1 (2026-08-17):** UI novas (botao "Detectar", BUY NOW azul + ATIVAR + expiry, logo clicavel willbot.shop, canal de mensagens via KeyAuth Global Variable). Veja a secao "UI v1.1 e canal de mensagens" abaixo.

## Projeto

Willbot e um bot WinForms para o cliente DeusOld, com leitura de Vida/Mana e automacoes de Heal, General, Auto Fishing, Trainer, Monk, Slime/Ammo e Push Loot.

- C# 5 e .NET Framework 4, compilados diretamente com `csc.exe`.
- Sem `.csproj`, NuGet, dependencias externas, LINQ ou async/await.
- Build por `build.ps1` e suite completa por `smoke.ps1`.
- Configuracao persistente corrente: **schema v12**.

## Comandos

- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File build.ps1` (producao: `build\Willbot.exe`)
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Smoke` ou `build-smoke.ps1` (testes: `build\Willbot.smoke.exe`)
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File smoke.ps1`

O aceite exige build sem warnings e todos os smokes verdes.

## Modelo comercial (v13 / v1.0)

- Produto: **Willbot**, versao **v1.7**, com modelo FREE/Premium aprovado.
- **KeyAuth DESATIVADO (2026-08-19)**: por decisao de nao vender por enquanto, `LicenseConfig.KeyAuthEnabled=false`. O MainForm nao cria `KeyAuthPlanProvider`: sem login obrigatorio na abertura, edicao fica **Premium** (tudo liberado: Heal, Auto Fishing, Tools/Push Loot/Eat Food/Alarme/Deslogar/Move), a faixa BUY NOW/ATIVAR/expiração fica oculta, e o app nao chama o KeyAuth em runtime. O codigo continua no projeto e os credenciais em `assets\keyauth.config.txt` valem; **reativar = trocar `KeyAuthEnabled` para true e rebuildar**.
- **FREE**: General, Debug, Hotkeys e F12/STOP ALL. Pause permanece na superficie FREE.
- **Premium** (assinatura mensal): Heal, Auto Fishing, Trainer (Slime/Monk/Municao) e Tools/Push Loot.
- **Trainer DESATIVADO para todos (v1.6)**: por decisao de negocio, `EditionGate.ModuleDisabled(Trainer)` faz `IsAllowed` retornar false mesmo para Premium. A aba continua visivel mas com aviso proprio "Treinador desativado nesta versao" e sem botao de conta (conta nao libera). Slime/Monk/Municao nunca iniciam. Para reativar, remover `Trainer` de `ModuleDisabled` em `src\PlanProvider.cs`.
- **Move (aba Tools, v1.7)**: vigia a regiao do battle (mesma logica do Alarme, via `AlarmController`) e, a cada mudanca significativa, envia DOIS macros de tecla unica em sequencia: tecla1 → intervalo1 → tecla2 → intervalo2 (decisoes do usuario 2026-08-18: re-dispara a cada mudanca respeitando cooldown, tecla unica como General). Implementado em `src\MoveController.cs` (observa sem lease, envia DOWN+UP via PostMessage ao HWND anexado; disparo durante sequencia em andamento e descartado). Config em `ToolsSettings.Move` (`MoveSettings` no `src\Model.cs`). Participa de STOP ALL, Pause exceto Heal, OnFormClosing e Dispose.
- Certificado digital adiado por custo; adicionar apos o primeiro cliente.
- Site: sim; plano salvo em `.maestro/2026-08-12-willbot-commercial/site-plan.md` (dominio, secoes, preco sugerido, opcoes tecnicas e textos PT-BR).

### Implementacao do PlanProvider

- `src/PlanProvider.cs`: `enum Edition { Free, Premium }`, `LicenseModule`, `IPlanProvider`, `FreePlanProvider`, `PremiumPlanProvider`, `FakePlanProvider` e `EditionGate`.
- Bloqueio na UI e no runtime: botoes `Blocked`, aviso de pagina, cadeado ambar e guards de inicio (Heal, Auto Fishing, Trainer, Push Loot).
- Sem flag de producao: o app resolve o plano via `IPlanProvider`; o default e Free. `FakePlanProvider` existe somente para testes.
- Provider real: `KeyAuthPlanProvider` (v16), ver seção `Integracao KeyAuth (v16)` abaixo.

### Setup git

- Git instalado via winget: `Git.Git 2.55.0.3`.
- Repositorio no GitHub (privado): **`https://github.com/xwclx/willbot`**, branch `main`, usuario `xwclx`.
- Credencial: **Git Credential Manager** (`git config --global credential.helper manager`) — a janela de login do GitHub abre sozinha na primeira operacao (usuario + senha, sem token manual).
- `.gitignore` cobre `build/`, `runtime/`, `assets/qa-*`, `assets/keyauth.config.txt`, `src/LicenseConfig.g.cs` e binarios `*.exe`/`*.dll`.

#### Sincronizacao dia a dia (script de duplo clique)

- **`sync.bat`** (rodar no PC principal apos cada mudanca): `git add -A` + commit com descricao curta + `git push origin main`.
- **`pull.bat`** (rodar no NOTEBOOK antes de trabalhar): `git pull origin main`.
- Alternativa manual: `git add -A; git commit -m "descricao"; git push` no PC e `git pull` no notebook.

#### Configuracao inicial em outra maquina (notebook)

1. Instalar Git (`winget install Git.Git`) e o opencode.
2. `git clone https://github.com/xwclx/willbot.git` e `cd willbot`.
3. `powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1` para compilar.
4. Na primeira operacao git, a janela de login do GitHub pede usuario (`xwclx`) + senha.
5. **Licenca por maquina (HWID)**: no notebook, ativar Premium de novo com a chave KeyAuth/email; `runtime/` (ativacao local) nao vai pro GitHub.
6. Compilar o projeto com `build.ps1` e validar com `smoke.ps1`.

## Integracao KeyAuth (v16)

- KeyAuth (keyauth.cc) integrado como provider real de `IPlanProvider`; ativacao por chave sem bloqueio e modelo FREE/Premium.
- **Nucleo de licenca** em `src\`:
  - `LicenseConfig.cs`: `OwnerId`/`AppName`/`AppVersion` vazios por default; preenchidos a partir de `assets\keyauth.config.txt` (formato `chave=valor`: `ownerid`, `appname`, `appversion`), arquivo **ignorado pelo git** com `keyauth.config.txt.example` como modelo. Enquanto vazios, o cliente fica em `NotConfigured` e o executavel e 100% Free.
  - `LicenseHwid.cs`: HWID = `SHA256(MachineGuid)` (HKLM\SOFTWARE\Microsoft\Cryptography\MachineGuid), fallback determinístico por `Environment.MachineName`; mesmo valor em ativacao e verificacao.
  - `LicenseClient.cs`: cliente minimo da API `keyauth.win/api/1.3/` em C#5/.NET4 sem NuGet — `HttpWebRequest` + parse JSON manual, TLS 1.2 condicional, fluxo `init` + `license`, mensagens PT-BR.
  - `LicenseCache.cs`: `runtime\license.json` (key, hwid, expiryTicks, lastContactTicks) com escrita atomica (`temp` + `File.Replace`); arquivo ausente/corrompido retorna `null`, nunca licenca valida.
  - `LicenseGate.cs`: estados `NotConfigured/NotActivated/Active/OfflineGrace/Expired/NetworkFault`; `Premium` so com chave valida, HWID compativel e assinatura vigente; `GraceDays=3`.
- `KeyAuthPlanProvider.cs`: `IPlanProvider` real; `Edition` = Premium apenas em `Active`/`OfflineGrace`; `Refresh()` reavalia do cache (sem rede) e nunca bloqueia.
- `ActivationForm.cs`: modal de ativacao em ThreadPool + `BeginInvoke` (nao trava UI), cancelavel; rede fora da thread de UI.
- **UI**: botao `Ativar chave` + aviso "Bloqueado na versao gratuita" nas paginas Premium (Heal, Auto Fishing, Trainer, Tools); navegacao com cadeado ambar; some ao entrar em Premium sem reiniciar.
- **Renovacao/cache**: timer de reavaliacao periodica de **60s** (`LicenseReevaluationPeriodMs=60000`) rele o cache do disco e, na queda da Edition, `StopPremiumModules` para os workers Premium pelo fluxo de STOP; renovacao externa do cache devolve Premium no proximo Refresh.
- **Correcoes de seguranca**: UTC fail-closed (`NormalizeUtc` — comparacoes independentes de fuso), reavaliacao periodica 60s (expirar/revogar derruba Premium durante a sessao) e expiry-null fail-closed (success sem expiry nunca concede Premium nem salva cache; sem `AddYears(1)`).
- **Credenciais**: fora do codigo e do repo (`assets\keyauth.config.txt`, git-ignored, com `.example`); sem o arquivo o app fica `NotConfigured`/Free; nenhum log expoe credenciais, chave ou HWID.
- **App em Free sem config, Premium com chave**: validado de ponta a ponta; `General`, `Debug`, `Hotkeys` e `STOP ALL` funcionam em qualquer estado de licenca.
- Testes: `LicenseSmoke` com **14 casos** e `MainFormSecuritySmoke` validando o botao `Ativar chave` e o timer de reavaliacao.
- Fechamento documentado em `.maestro/2026-08-12-willbot-keyauth/implementation-diamond/` (SHIP).

## Conta Willbot — login por e-mail/senha (v17)

- Pedido do usuario: login por **e-mail/senha** como forma de ativar a assinatura e **criacao de conta** (e-mail, senha e chave de assinatura); sem bloqueio; "Sair da conta" pelo menu.
- **API KeyAuth** (`src\LicenseClient.cs`): `ILicenseServer`/`KeyAuthClient` ganham `Register` (`type=register`, `username`=e-mail, `pass`, `key`, `hwid`), `Login` (`type=login`, `username`, `pass`, `hwid`) e `RefreshSession` (`type=check`, `sessionid`, `hwid`); `ParseAuthResponse` le `sessionid` do corpo e `TranslateAuthMessage` traduz para PT-BR sem ecoar e-mail/senha.
- **LicenseCache retrocompativel** (`src\LicenseCache.cs`): novos campos opcionais `AuthMode` (`"key"`/`"account"`), `Email` (somente exibicao) e `SessionId` (relogin silencioso); arquivo antigo sem os campos carrega como `"key"` (default no parser); modo conta nao guarda chave de ativacao (`Key=""`).
- **LicenseGate** (`src\LicenseGate.cs`): `TryLogin`/`TryRegister` (fluxo comum `AuthenticateAccount`, com fail-closed de expiry, HWID e UTC), `Logout` (apaga cache, Free, sem rede), `HasAccountSession`/`AccountEmail` (leitura local, somente exibicao) e `TryRefreshSession` (relogin por sessao salva; sessao invalida/revogada apaga cache e derruba para `NotActivated`).
- **LoginForm** (`src\LoginForm.cs`): modal `Conta Willbot` com abas **Entrar**/**Criar conta**; campos de **senha mascarada** (`UseSystemPasswordChar = true`); rede em ThreadPool + `BeginInvoke` (nao trava UI); `EnsureConfigured` sem `OwnerId`/`AppName` exibe aviso e nao faz rede; `SelectTab(bool)` e construtores `( )`, `(LicenseGate)`, `(LicenseGate, bool)`.
- **MainForm** (`src\MainForm.cs`): menu `⋮` ganha **"Sair da conta"** (`LogoutAccountFromUi`), habilitado apenas com `HasAccountSession`; botao **"Ativar chave"** nas paginas Premium ganha menu com **3 opcoes** — Entrar com e-mail e senha (`OpenAccountLogin`), Criar conta (`OpenAccountRegister`) e Ativar com chave (`ActivateLicenseFromUi`, fluxo v16).
- **Seguranca**: senha nunca vaza (so no corpo urlencoded, mascarada na UI, sem log/excecoes); fail-closed em `success` sem expiry; UTC normalizado; HWID unico em register/login/refresh; logout derruba Premium pelos modulos pagos (`StopPremiumModules`) mantendo `General` livre; mensagem de credencial invalida e unica ("E-mail ou senha incorretos").
- Testes: `LicenseSmoke` com **28 casos** (15–28 cobrem conta: register/login, senha errada, chave invalida, cache account, retrocompatibilidade, relogin por sessao, traducao PT-BR e "senha nunca vaza") e `MainFormSecuritySmoke` validando LoginForm, caminhos de conta e o menu.
- **Pendencia nao-bloqueante**: `TryRefreshSession` esta pronto e testado, mas **nao esta ligado** ao timer de reavaliacao periodica (local sobre o cache) — revogacao/exclusao de conta no servidor durante a sessao so e percebida em novo login/refresh manual.
- Fechamento documentado em `.maestro/2026-08-12-willbot-login/implementation-diamond/` (SHIP).

## Login obrigatorio na abertura - Opcao A (v18)

- **Pedido do usuario**: login **obrigatorio** na abertura (nao ha como pular; fechar a janela de login **fecha o programa**), chave gratis **embutida** (`FreeKey` — o cliente so digita e-mail e senha no `Criar conta`), distincao Free vs Premium pelo **nivel/nome da subscricao KeyAuth** (`FREE` → General/Debug/Hotkeys/STOP ALL; paga → Premium), ativacao por chave paga preservada e plano KeyAuth **Developer (10.000 usuarios)**.
- **Startup gate** (`src\MainForm.cs`): campo `mandatoryLoginEnabled=true` (sempre ligado em producao) e `RequireLoginIfNeeded()` chamado de `OnShown` — avaliacao **local** (`licenseProvider.Gate.IsAuthenticated` le o cache, sem rede). Sem sessao/ativacao valida, abre `LoginForm` modal; `OK` libera o uso; fechar/cancelar (`Application.Exit` + `Close`) fecha o programa. No-op com provider fake (`licenseProvider==null`) e no bypass de smoke.
- **FreeKey embutida** (`src\LicenseConfig.cs` + `build.ps1`): `LicenseConfig.FreeKey` preenchida pela geracao de `src\LicenseConfig.g.cs` a partir de `assets\keyauth.config.txt` (chave `FREEEKEY`/`FREEKEY`, git-ignored, mesma regra de `ownerid`/`appname`). `LoginForm` (`Criar conta`) pre-preenche o campo de chave com o `FreeKey` e o deixa **`ReadOnly`** — o cliente digita somente e-mail e senha.
- **FreeKey vazio = cadastro free bloqueado**: `LicenseGate.AuthenticateAccount` (ramo register) com `FreeKey` vazio → `NotActivated`, mensagem **"Chave gratuita nao configurada"**, sem rede e sem cache; `LoginForm` e `build.ps1` exibem aviso claro. O cadastro free volta a funcionar quando o **dono criar a chave `FREE` no painel KeyAuth** e preencher a configuracao (e recompilar).
- **Distincao pelo NOME da subscricao (Blocker B2)** (`src\LicenseGate.cs`): `IsFreeTier` decide por `cache.SubscriptionName` — vazio/ausente → Free (fail-safe), contem "free" (ignorando caixa/trim) → Free, qualquer outro nome (`MENSAL`/`PREMIUM`/paga) → Premium. `SubscriptionLevel` e persistido por compatibilidade mas **nao participa** da decisao (a API nao devolve "level"). `KeyAuthPlanProvider.Refresh` concede Premium apenas com `IsAuthenticated && CurrentEdition==Premium`.
- **Expiry string/número (Blocker B1)** (`src\LicenseClient.cs`): `TryReadLong`/`FindExpiryUtc` aceitam `"expiry":"123"` e `expiry:123` com a mesma data UTC (a API real devolve string); preferem o expiry de `info.subscriptions`; conversao unix seconds → DateTime UTC manual (sem `FromUnixTimeSeconds` no .NET 4).
- **Dois executaveis (Blocker B3)** (`build.ps1`/`build-smoke.ps1`/`src\Program.cs`): producao (`build.ps1` sem `-Smoke`) gera `build\Willbot.exe` **sem** `/define:SMOKE` — sem construtor de bypass de login e `--smoke-ui` **fecha/ignora** (retorna sem abrir o app); smoke (`build.ps1 -Smoke` ou `build-smoke.ps1`) gera `build\Willbot.smoke.exe` com `/define:SMOKE` (bypass + `--smoke-ui` apenas para testes). `smoke.ps1` valida que producao nao honra `--smoke-ui` (exit 0 sem metricas/screenshots).
- Testes: `LicenseSmoke` com **35 casos** (26–35 novos: FREE/MENSAL por login e por chave, nome ausente → Free, conta FREE expirada, register sem `FreeKey` bloqueado, parse de subscriptions, B1 string/número, B2 por nome, resposta real do KeyAuth) e `MainFormSecuritySmoke` com o **bloco Opcao A/B3** (campo `mandatoryLoginEnabled`, `RequireLoginIfNeeded` presente, construtor de bypass **ausente** na producao, provider fake anula o login, `LicenseGate.IsAuthenticated/CurrentEdition/IsFreeTier`); suite completa 100% verde.
- Fechamento documentado em `.maestro/2026-08-12-willbot-mandatory-login/implementation-diamond/` (SHIP).

## Estado final entregue

### UI

- Sete modulos na ordem: `General`, `Heal`, `Auto Fishing`, `Trainer`, `Tools`, `Debug`, `Hotkeys`.
- Sete icones superiores de `40 px` substituem o rail lateral; exatamente um modulo permanece visivel.
- Selecao e neutra; verde e reservado a atividade real do modulo (`ClassicNavButton`, `ArtVersion=3`).
- Menu `...` no cabecalho com `Sempre no topo` (checkbox checked) e pin `TopMost` coerentes com o estado efetivo persistido.
- Tamanho padrao `330x720`, tamanho minimo `320x560` e resize livre (`MaxWidth=None`).
- Cards empilhados em fluxo vertical, com scroll vertical e sem scroll horizontal.
- Metricas finais: `ContentWidth=304`, `InteractiveClipped=0`, `PagesWithoutClipping=7`, `EndReachablePages=7`, `HorizontalScroll=False` e `Footer=False`.
- Rodape removido (`Footer=False`); feedback essencial permanece contextual, junto ao campo ou acao.
- Manifest DPI-aware com nivel `asInvoker`.

### Icones

- Icon art v2 em pixel-art procedural autoral, sem assets proprietarios ou dependencias externas.
- Silhuetas, contraste, paleta e fundos individuais foram refinados para leitura no seletor.
- Selecao neutra e atividade verde sao estados independentes e reconheciveis tambem sem depender so de cor.
- Gate semantico: `NavArtVersion=2`.

### Icones de navegacao (v14, embutidos)

- Sete PNGs novos em `assets\newlogos\` (general, heal, auto fishing, trainer, tools, debug, hotkeys) sao processados por `assets\build-icons.ps1` para `assets\embedded\*.png` (grade 92x92, fundo transparente, alta qualidade).
- Analise de formato: 5/7 com canal alpha; hotkeys/tools tambem tinham fundo branco opaco apesar do alpha; auto fishing/trainer idem (24bpp sem alpha e com fundo branco). O script aplica matte `alpha=255-max(RGB)` nos 4 opacos (auto fishing, hotkeys, tools, trainer) e preserva o alpha dos demais.
- `build.ps1` embute esses PNGs como recursos manifest (`/resource:`), nomes `Willbot.Icons.General|Heal|AutoFishing|Trainer|Tools|Debug|Hotkeys`, e falha o build se algum PNG de `assets\embedded` faltar.
- `ClassicNavButton` (`ArtVersion=4`) desenha o recurso embutido proporcionalmente no tamanho logico do botao, mantendo relevo, contorno verde Running/Armed e os 4 cadeados ambar Premium; fallback procedural se o recurso faltar.
- `NavIconCache` (singleton) carrega os bitmaps uma unica vez e libera em `MainForm.Dispose`.
- `MainFormSecuritySmoke` valida os 7 recursos presentes/decodificaveis, 92x92, `Format32bppArgb` e a transparencia de borda (AutoFishing/Trainer opacos ==0).
- Screenshots de QA v14 em `assets\qa-v14\` (330/320/600) com `metrics.txt`; observacao visual humana em DPI 125/150% pendente (nao bloqueante).
- Fechamento documentado em `.maestro\2026-08-12-willbot-icons\implementation-diamond\` (SHIP).

### Logo do header e icone do aplicativo (v15, embutidos)

- Usuario enviou `logo willbot.png` (**1536x1024**, fundo preto opaco, conteudo dourado) e `logo barra de ferramenta.png` (**1254x1254**, ja com alpha) em `assets\newlogos\`.
- `assets\build-appicon.ps1` gera a marca embutida:
  - `logo-willbot.png` (96x64, `Format32bppArgb`): **matte preto por brilho** (`alpha=max(RGB)`, `max<16 -> alpha=0`), crop do conteudo, escala proporcional em grade transparente 96x64; cantos/bordas sem fundo preto opaco.
  - `app.ico`: **multi-resolucao 16..256 (7 tamanhos)** em entradas PNG (256 como `WidthByte=0`), com validacao por `new Icon(path)`, `new Icon(stream)` e header ICO (`reserved==0`, `type==1`, `count`).
  - Idempotente; saida commitavel em `assets\embedded\`.
- `build.ps1` embute como `Willbot.Icons.Logo` e `Willbot.Icons.AppIcon` (**9 recursos `Willbot.Icons.*`** ao todo) e passa **`/win32icon:app.ico`** ao `csc` (icone do executavel).
- `LogoCache` (singleton) carrega a logo uma unica vez e libera em `MainForm.Dispose`.
- `HeaderLogoPanel` (novo, colunas 0+1 do headerGrid) desenha a logo **proporcionalmente** (escala `min`, `TargetHeight=34`, centralizado, sem distorcao; **51x34 em 320**) e mantem **fallback textual** (`"W"` + `"Willbot"`) se o recurso faltar; expoe `DrawnWidth`/`DrawnHeight`.
- `Form.Icon` via `new Icon(stream)` do recurso `Willbot.Icons.AppIcon`, guardado em campo `appIcon` com **dispose** em `MainForm.Dispose`.
- `MainFormSecuritySmoke` valida (v15): recursos Logo/AppIcon presentes; logo `Format32bppArgb` grade >=96x64 sem preto opaco nas bordas e com conteudo central; app.ico decodificavel como `Icon`, multi-resolucao (`count>=4`) e header ICO valido; `Form.Icon` carregado; header em 320 com `DrawnWidth>0` e `drawn<=Width` (nao estoura).
- Artefato pre-existente `DrawToBitmap` (helper `Capture` em `Program.cs`, usado nas screenshots da pagina Debug) **nao e regressao** desta entrega.
- Screenshots de QA v15 em `assets\qa-v15\` (330/320/600) com `metrics.txt`.
- Fechamento documentado em `.maestro\2026-08-12-willbot-logo-icon\implementation-diamond\` (SHIP).

### Heal

- Tres regras com prioridade estrita `1 -> 2 -> 3`.
- Predicado de vida `HP <= limite`.
- Mana gate independente por regra: `None`, `Percent` ou `Absolute`.
- Somente a primeira regra elegivel dispara em cada ciclo, respeitando cooldown.
- Heal permanece ativo durante `Pause All Except Heal`.
- O master reconcilia o estado real e chama `Start` quando Heal esta habilitado e ainda inativo.
- Master e um unico toggle `Start Heal`/`Stop Heal` com aparencia afundada enquanto o runtime esta ativo.
- Com o master off, as tres regras continuam editaveis, validadas e persistidas, sem executar disparos.
- Trocar target preserva o intent ativo para reconciliacao no novo perfil; nao representa novo comando manual de start.
- `STOP ALL` prevalece sobre o intent preservado: interrompe Heal e impede reinicio automatico posterior.

### General

- Quatro toggles independentes `Start`/`Stop`, cada um controlando apenas a propria instancia, sem interferencia cruzada.
- O worker re-snapshota tecla, intervalo e enable a cada iteracao, aplicando mudancas sem reiniciar o modulo.
- Sempre envia ao cliente anexado por `PostMessage`.
- Nao possui modo `Minimizada` nem campo `Ultimo envio`.
- O alvo e revalidado antes do envio.

### Hotkeys

- Hotkeys sao editaveis pelas paginas dedicadas, com configuracao, enable e status.
- Acoes: Stop All, Pause All Except Heal e Push Loot.
- Default de Stop All: **`F12` puro** (`VirtualKey=0x7B`, `Modifiers=None`).
- Pause e Push Loot sao opcionais e iniciam sem hotkey.
- Clicar no campo inicia a captura; nao existem botoes `Alterar` ou `Limpar`.
- `HotkeyCaptureCoordinator` usa hook para capturar combinacoes mesmo quando `RegisterHotKey` impede o `KeyDown` do editor.
- Quando o hook esta indisponivel, a captura usa fallback local dos modifiers enquanto o editor possui foco.
- `F12` puro segue as mesmas regras transacionais de validacao, registro e persistencia; conflito preserva o binding anterior.
- Stop All permanece como emergencia no `WndProc` durante a captura e encerra a edicao sem aplicar valor parcial.
- Desativar uma hotkey preserva o chord (`Enabled=false` mantem `VirtualKey`/`Modifiers`), permitindo reativacao sem recaptura.
- Conflitos internos, com Heal/General ou recusas de `RegisterHotKey` sao informados e nao substituem a configuracao anterior.
- Registro e persistencia usam rollback transacional; o fallback local de captura nao substitui silenciosamente a execucao global.
- `GlobalHotkeyManager` usa receiver com handle proprio, independente do handle do `Form`, e permanece recuperavel apos falhas parciais.

### Pause

- `Pause All Except Heal` e um toggle opcional de pausa e retomada.
- Preserva os enables configurados e mantem Heal em execucao.
- Bloqueia novos starts nao-Heal durante pausa ou transicao.
- So publica o estado pausado depois da convergencia de Stop/cleanup.
- Pause nao substitui Stop All.

### Attach two-phase

- Attach ocorre em duas fases: primeiramente convergencia de parada e cleanup do target anterior; depois validacao e publicacao do novo target antes de reconciliar o intent preservado.
- Mesmo HWND/PID e no-op confirmado, sem troca de estado.
- Falha no cleanup aborta com rollback de alvo, perfil, titulo/PID e intent de Heal; nenhum callback do target antigo produz efeito apos a troca.
- `STOP ALL` possui precedencia sobre attach, reconciliacao e intent preservado.

### STOP ALL

- `STOP ALL` (default `F12` puro) interrompe Heal e o `barRefreshTimer`, para Fishing, Slime, Monk, Trainer, General e Push Loot, fecha overlays e incrementa a geracao para invalidar callbacks.
- Limpa o plano de retomada do supervisor; nenhuma troca ou reconciliacao de target reinicia automaticamente um modulo parado pelo comando.
- Na faixa operacional o botao `STOP ALL` e um retangulo compacto na linha do HP (direita), em vez de uma coluna vertical ao lado da Vida/Mana.
- Para a hotkey `F12`, o hook observador tambem dispara `StopAll` mesmo quando o `RegisterHotKey` reporta `Conflict` — garantindo que a parada de emergencia continue funcionando quando outra aplicacao segura a mesma tecla.

### Push Loot

- Configuravel em Tools e executado exclusivamente pela hotkey configurada.
- `Enabled` e persistido no schema v12 e possui default seguro `false`.
- O checkbox apenas arma ou desarma Push Loot; a execucao ocorre somente pela hotkey e somente quando habilitado.
- Hold configuravel em `100..2000 ms` (default `250`), persistido por perfil e normalizado fora do intervalo antes da execucao.
- A hotkey de Push Loot e editavel em Tools (campo direto), usando o mesmo binding compartilhado e transacional do `GlobalHotkeyManager`.
- Nao existe botao `Executar Push Loot`: o disparo deve ser pela hotkey, pois o cursor precisa permanecer na origem (clicar no botao moveria o mouse para fora do cliente).
- Operacao one-shot: origem na posicao fisica atual do cursor, obrigatoriamente dentro do cliente anexado.
- Destino configurado, normalizado e persistido por perfil.
- Sequencia segura `DOWN -> hold -> movimento -> UP confirmado -> retorno a origem`; o cursor so retorna depois de `UP` confirmado.
- Guards de cursor e de botoes fisicos cancelam o retorno automatico diante de intervencao do usuario, sem abandonar a obrigacao de liberar o botao.
- Guards cobrem HWND, PID, perfil, geracao, pausa, geometria, aspect ratio e botoes fisicos.
- Stop, Dispose, cancelamento e falha garantem `UP`; se a liberacao falhar, operation e ownership permanecem pendentes para retry.

### Automacoes preservadas

- BarReader com normalizacao de resolucao, deteccao automatica e fallback geometrico.
- Auto Fishing com execucao e cancelamento seguros; `CycleLimit=0` executa ilimitado e limite positivo encerra exatamente no valor.
- Auto Fishing expoe somente o toggle `Pescar/Parar`; `Testar` e `Iniciar` nao existem como acoes.
- Trainer para municao/gold, selecao por overlays e Enter opcional conforme fluxo do Trainer.
- Monk com battle list, alvo `1 -> N`, leitura de borda e Stop/Retomar no sangue.
- Slime/Ammo com zona proibida, clicks, drag suave e cancelamento.

## Persistencia v12

- Migra configuracoes suportadas das versoes anteriores (v2..v11) e cria `.legacy.bak` quando aplicavel.
- Sanitiza configuracoes v12 quando necessario e salva o resultado normalizado.
- Regra MP legada e desabilitada por seguranca durante a migracao.
- `AlwaysOnTop` possui default seguro `false` quando ausente e e persistido; o valor exibido no menu, aplicado ao `TopMost` e salvo sao unicos e coerentes.
- `Fishing CycleLimit` persiste `0` com semantica explicita de ilimitado.
- `PushLootSettings.HoldMilliseconds` migra de `250` e normaliza no intervalo `100..2000`.
- Bindings existentes sao preservados; permitir `F12` puro nao altera automaticamente a hotkey ja configurada.
- Normaliza regras, mana, cooldown, teclas, hotkeys, perfis, destino e `Enabled` de Push Loot.
- Configuracao nova ou sem `PushLootSettings.Enabled` inicia com `false`.
- Estados transitorios de runtime, captura, botao afundado e retorno pendente do cursor nao sao intent persistivel.
- A migracao e idempotente e remove estado legado conflitante; carregar, sanitizar e salvar uma configuracao v12 nao altera seu significado.

## Seguranca e lifecycle

- `AutomationCoordinator` e `InputCoordinator` coordenam modos, lane de mouse, lease e ownership.
- `AutomationSupervisor` coordena Pause/Resume e convergencia dos modulos.
- `SpellInputController`, controllers especializados e guards de geracao impedem input direto pelo `MainForm`.
- Attach so troca alvo e perfil depois de cleanup confirmado; falha preserva o estado e o intent de Heal anteriores.
- `STOP ALL` tem precedencia sobre workers, attach, captura, intent preservado, retomada e reconciliacao; `barRefreshTimer` e encerrado junto ao Heal.
- TOCTOU e revalidado antes e durante efeitos sensiveis.
- Cleanup pendente nao publica parada falsa nem libera ownership prematuramente.
- Smokes cobrem falhas `StartThenThrow`, conflitos, pending `UP`, Stop, Dispose e retry.

## Quality gate final

- Decisao: **SHIP**.
- Build oficial gerado com sucesso.
- Suite completa de smokes 100% verde.
- Metricas: `DefaultSize=330x720`, `MinSize=320x560`, `MaxWidth=None`, `ContentWidth=304`, `InteractiveClipped=0`, `PagesWithoutClipping=7`, `EndReachablePages=7`, `HorizontalScroll=False` e `Footer=False`.
- Sete icones superiores de `40 px`, sete modulos, cards verticais, scroll vertical, ausencia de scroll horizontal e resize livre validados.
- Smokes completos de persistencia v12, runtime, hotkeys, attach two-phase, `STOP ALL`, Push Loot e UI concluidos em verde.
- Gate comercial FREE/Premium: `EditionGateSmoke` e `MainFormSecuritySmoke` (edicao FREE/Premium e bloqueio de starts) verdes; build e repositorio limpos.
- KeyAuth v16: `LicenseSmoke` com 14 casos verde e `MainFormSecuritySmoke` validando o botao `Ativar chave` nas paginas bloqueadas e o timer de reavaliacao de 60s; suite completa 100% verde.
- Conta Willbot v17: `LicenseSmoke` com **28 casos** verde (register/login, cache account, retrocompatibilidade, relogin por sessao, senha nunca vaza) e `MainFormSecuritySmoke` validando LoginForm (abas Entrar/Criar conta, senha mascarada), menu `Sair da conta` e o botao `Ativar chave` com 3 opcoes; suite completa 100% verde.
- Login obrigatorio v18 (Opcao A): `LicenseSmoke` com **35 casos** verde (FREE/MENSAL por nome da subscricao, B1 expiry string/número, B2 tier por nome, register sem `FreeKey` bloqueado, resposta real do KeyAuth) e `MainFormSecuritySmoke` validando o bloco Opcao A/B3 (startup gate, sem construtor de bypass na producao, `--smoke-ui` fechando em producao); builds de producao (`build\Willbot.exe`) e smoke (`build\Willbot.smoke.exe` via `build.ps1 -Smoke`/`build-smoke.ps1`) gerados e suite completa 100% verde.
- Marca v15: logo do header (`Willbot.Icons.Logo` via `HeaderLogoPanel`, 51x34 em 320, fallback textual) e icone da janela/taskbar/executavel (`Willbot.Icons.AppIcon` + `/win32icon:app.ico` via `Form.Icon` com dispose) validados no `MainFormSecuritySmoke`; smokes verdes e QA em `assets\qa-v15\`.
- Documentacao do fechamento: `.maestro/2026-08-12-tactile-controls-runtime/implementation-diamond/`, `.maestro/2026-08-12-willbot-commercial/implementation-diamond/`, `.maestro/2026-08-12-willbot-icons/implementation-diamond/` (v14 icones embutidos), `.maestro/2026-08-12-willbot-logo-icon/implementation-diamond/` (v15 logo + icone), `.maestro/2026-08-12-willbot-keyauth/implementation-diamond/` (v16 KeyAuth), `.maestro/2026-08-12-willbot-login/implementation-diamond/` (v17 conta por e-mail/senha) e `.maestro/2026-08-12-willbot-mandatory-login/implementation-diamond/` (v18 login obrigatorio - Opcao A).

## UI v1.1 e canal de mensagens (2026-08-17)

Quatro melhorias aprovadas e entregues (commit `4a87042`, branch `main`):

1. **Botao "Detectar"** ao lado da barra de Vida: dispara a deteccao automatica
   das barras HP/MP (`DetectBars()`). Resolve o "nao selecionado" com um clique.
2. **Area de licenca abaixo do STOP ALL** (coluna direita da faixa operacional):
   - Versao FREE: botao **BUY NOW** (retangulo azul `rgb(41,121,255)`, texto
     branco) que abre `https://www.willbot.shop` + botao **ATIVAR** que abre a
     `ActivationForm` para inserir a chave comprada.
   - Versao PREMIUM: mostra a **data de expiracao** da licenca (ou "Lifetime"
     para chaves vitalicias) via `gate.ExpiryUtc`.
3. **Logo Willbot clicavel** (header): cursor de mao + tooltip, abre
   `https://www.willbot.shop` (mesmo link do BUY NOW).
4. **Canal de mensagens do desenvolvedor**: o app le uma **Global Variable** do
   KeyAuth (`type=var`) e exibe como "Mensagens" (menu de 3 pontos) e abre
   automaticamente ao entrar quando ha mensagem nova.

### Codigo da v1.1

- `src/MainForm.cs`: `detectBarsButton`, `buyNowButton`, `activateStripButton`,
  `licenseExpiryLabel`, `OpenWillbotShop()`, `UpdateLicenseAreaUi()`,
  `OpenAnnouncementFromMenu()`, `FetchAnnouncementText()`, `ShowAnnouncement()`,
  e o auto-show no construtor (dentro de `#if !SMOKE` para nao disparar no
  build de teste).
- `src/LicenseClient.cs`: `FetchGlobalVariable(varId)` na interface
  `ILicenseServer` + implementacao em `KeyAuthClient` (type=var) + parser.
- `src/LicenseConfig.cs`: campo `MessageVarId`.
- `src/LicenseGate.cs`: `FetchAnnouncement()` (le a variavel; nunca lanca).
- `build.ps1`: le `MESSAGEVARID=` do `assets\keyauth.config.txt` e gera no
  `LicenseConfig.g.cs`.
- `tests/LicenseSmoke.cs`: `FakeServer.FetchGlobalVariable` + caso 55
  `FetchAnnouncement`.
- `tests/MainFormSecuritySmoke.cs`: verificacoes dos novos botoes e do
  alinhamento HP/MP com o painel aninhado.

### PASSOS PARA ATIVAR O CANAL DE MENSAGENS (acoes do dono, uma unica vez)

O canal so funciona apos criar a variavel no painel KeyAuth:

1. Entrar no **KeyAuth** (keyauth.cc) -> app **Willbot** -> **Global Variables**.
2. Clicar em criar variavel e preencher os DOIS campos (confirmado na doc oficial):
   - **Variable Name** = nome interno que so voce usa para identificar
     (ex.: `anuncio`).
   - **Variable Data** = **o TEXTO da mensagem** que aparece dentro do app
     (ex.: `Bem-vindo ao Willbot! Aproveite a promocao no site.`).
     Esse campo e o conteudo exibido na janela "Mensagem da Willbot".
3. Descobrir o **ID** da variavel para o `MESSAGEVARID`:
   - Se a tabela de Global Variables mostrar uma coluna de **ID** separada,
     usar esse ID.
   - Se so houver o **nome**, o `MESSAGEVARID` e o proprio **Variable Name**
     que voce digitou (ex.: `anuncio`).
   - (PENDENTE: confirmar com o usuario qual das duas opcoes o painel mostra.)
4. Editar `assets\keyauth.config.txt` e preencher a linha:
   `MESSAGEVARID=<ID ou nome da variavel>`
   (esse arquivo NAO vai pro git — manual por pendrive/WhatsApp, como as chaves).
5. Recompilar e re-empacotar:
   `powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1`
   `powershell -NoProfile -ExecutionPolicy Bypass -File empacotar.ps1`
6. Para atualizar o aviso depois: basta editar o **Variable Data** da Global
   Variable no painel KeyAuth e recompilar/redistribuir o exe. (Nota: a mudanca
   do valor so chega aos clientes numa nova versao do exe — o valor e lido em
   runtime, mas o cliente precisa do exe que contenha o `MESSAGEVARID`.)

Enquanto `MESSAGEVARID` estiver vazio, o item "Mensagens" mostra "Sem mensagens
no momento" — as outras 3 melhorias ja funcionam normalmente.

### Empacotamento

- `empacotar.ps1` gera o ZIP do cliente em `dist\Willbot-<versao>-<stamp>.zip`.
  Ex.: `dist\Willbot-1.1-20260817-084013.zip` (513 KB).
- `/dist/` foi adicionado ao `.gitignore` (nao commitar o ZIP — contem o exe
  com as chaves embutidas).
- Lembretes de distribuicao: entregar so o ZIP; o cliente NAO precisa de
  arquivo de licenca extra (chaves FREE embutidas); o runtime e criado
  automaticamente uma pasta acima do exe.

## Acesso somente por login (v1.2, 2026-08-17)

Decisao do dono: o programa e acessado **somente por login** (conta por
e-mail/senha), independente de Free ou Premium. **Nao existe mais ativacao por
chave sem login** (evita problemas futuros de revogacao/controle).

### Fluxo

1. Abrir o app -> **login obrigatorio** (`RequireLoginIfNeeded`, ja ativo):
   - Criar conta: o app usa o PACOTE de chaves FREE embutidas automaticamente
     (cliente so digita e-mail+senha) -> conta Free logada.
   - Entrar: e-mail + senha -> conta logada (Free ou Premium, conforme o
     servidor).
2. **ATIVAR** (faixa operacional) -> abre `UpgradeForm` (cola a chave Premium)
   -> o app faz o **upgrade da conta** via endpoint `type=upgrade` -> a conta
   vira Premium e ganha os dias. Nunca ativa por chave sem login.

### Codigo (v1.2)

- `src/LicenseClient.cs`: `ILicenseServer.UpgradeAccount(sessionId, username,
  key, hwid)` + `KeyAuthClient.UpgradeAccount` (type=upgrade) +
  `BuildUpgradeBody`.
- `src/LicenseGate.cs`: `TryUpgradeAccount(key, out message)` — **exige conta
  logada** (`AuthMode=account`); atualiza subscricao/expiry no cache PRESERVANDO
  a sessao de conta. `TryActivate` (chave solta) permanece no backend (usado
  por testes/legado) mas NAO e exposto na UI.
- `src/UpgradeForm.cs` (novo): janela de upgrade do Premium na conta.
- `src/MainForm.cs`: botao **ATIVAR** -> `UpgradeLicenseFromUi()`; botao das
  paginas bloqueadas vira **"Entrar / Criar conta"** (removeu "Ativar com
  chave"); `UpdateLicenseAreaUi` mantem ATIVAR sempre visivel (BUY NOW so sem
  Premium).
- `build.ps1`: adiciona `UpgradeForm.cs` a compilacao.
- `tests/LicenseSmoke.cs`: `FakeServer.UpgradeAccount` + caso 56
  (`TryUpgradeAccount` recusa sem conta; upgrade com conta vira Premium).
- `tests/MainFormSecuritySmoke.cs`: valida botao "Entrar / Criar conta" +
  `UpgradeForm`.

### Pendencias do modelo "so login"

- Criar a subscricao **PREMIUM** no painel KeyAuth (e gerar chaves premium para
  vender). O upgrade (`type=upgrade`) precisa que a chave pertenca a uma
  subscricao configurada.
- Revisar a mensagem do botao ATIVAR quando nao ha conta logada (ja avisa para
  entrar/criar conta primeiro).

## Pendencias manuais nao bloqueantes

- Revisar visualmente em DPI fisico de 125% e 150%.
- Executar teste integrado no cliente DeusOld real.
- Executar teste do Monk contra criatura real, incluindo Stop/Retomar no sangue.
- KeyAuth v16: integrar a leitura de `assets\keyauth.config.txt` no build (ou runtime) a partir do template `keyauth.config.txt.example`; calibrar a janela de `OfflineGrace` (hoje `GraceDays=3`); definir o fluxo de renovacao de chave (30 dias) e vincular ao plano do site; avaliar `check` online periodico (hoje a reavaliacao e local sobre o cache).
- Conta Willbot v17: ligar `TryRefreshSession` ao timer de reavaliacao periodica (ou a um `check` periodico online) para perceber revogacao/exclusao de conta no servidor durante a sessao — hoje `TryRefreshSession` esta pronto e testado, mas nao ligado; definir o fluxo comercial de "esqueci a senha" e de troca de HWID para contas.
- Login obrigatorio v18: criar a chave **`FREE` no painel KeyAuth** e preencher `assets\keyauth.config.txt` (`FREEEKEY=...`) antes de distribuir — com `FreeKey` vazio o cadastro free fica bloqueado; validar no painel a semantica do `FreeKey` unico compartilhado (HWID/capacidade do plano Developer de 10.000 usuarios) e renovar/exaurir conforme a base; o `--smoke-ui` so existe no `Willbot.smoke.exe` (nunca distribuir o smoke como producao).
- UI v1.1: preencher `MESSAGEVARID=` no `assets\keyauth.config.txt` (criar a Global Variable no painel KeyAuth) para ativar o canal de mensagens; revisar visualmente o novo layout da faixa operacional (BUY NOW/ATIVAR/expiry + botao Detectar) em DPI 100%/125%/150% e com a janela minima de 320px.
- Criar o site (recomendacao: Carrd/similar) usando `site-plan.md`; certificado digital apos o primeiro cliente.

## Preferencias de trabalho

- Comunicacao em portugues, curta e objetiva.
- Alteracoes pequenas e sequenciais.
- Sempre executar build e suite completa de smokes antes de entregar mudancas de codigo.
