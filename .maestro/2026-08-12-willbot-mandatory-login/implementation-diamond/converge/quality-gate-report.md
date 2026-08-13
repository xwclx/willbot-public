# Quality Gate Report - Login Obrigatório na Abertura (Opção A, v18)

## Veredito: SHIP

- Build oficial (`build\UOPilotNew.exe`, produção sem SMOKE) e build smoke (`build\UOPilotNew.smoke.exe`) gerados com sucesso.
- Suite completa de smokes 100% verde, incluindo `LicenseSmoke` com **35 casos** e o bloco Opção A/B3 do `MainFormSecuritySmoke`.
- Nenhum bloqueador permaneceu aberto no escopo aprovado no discovery.

## Opção A validada

- **Login obrigatório na abertura**: `RequireLoginIfNeeded` (chamado de `OnShown`) abre o `LoginForm` modal quando não há sessão/ativação válida; fechar/cancelar a janela de login **fecha o programa** (`Application.Exit` + `Close`). Não existe "pular login", "modo visita" nem uso Free anônimo na abertura.
- **Chave grátis embutida (`FreeKey`)**: aba `Criar conta` do LoginForm pré-preenche a chave com `LicenseConfig.FreeKey` e a deixa `ReadOnly`; o cliente digita **somente e-mail e senha**. `FreeKey` vem de `assets\keyauth.config.txt` (git-ignored, gerado por `build.ps1` em `src\LicenseConfig.g.cs`), nunca hardcoded no assembly.
- **Distinção por nome da subscrição**: `FREE` → `General`, `Debug`, `Hotkeys`, `STOP ALL`; qualquer nome pago (`MENSAL`/`PREMIUM`) → `Premium` (Heal, Auto Fishing, Trainer, Push Loot). Decisão pelo **nome** em `info.subscriptions`, com fail-safe para `Free` quando ausente.
- **Ativação por chave paga preservada**: fluxo v16 (`ActivationForm`) continua como caminho válido para `Premium`; conta `FREE` que recebe subscrição paga vira Premium na reavaliação.

## Blocker B1 — expiry string/número (verde)

- `TryReadLong` aceita `"expiry":"123"` (string) e `expiry:123` (número) com a mesma data UTC; `FindExpiryUtc` prefere o expiry de `info.subscriptions`. Caso 33 do `LicenseSmoke` prova string == número; caso 35 prova o fluxo completo com a resposta real do KeyAuth.

## Blocker B2 — tier por nome, não level (verde)

- `LicenseGate.IsFreeTier` decide por `SubscriptionName`: vazio → Free; contém "free" (caixa/trim ignorados) → Free; demais nomes → Premium. `SubscriptionLevel` é persistido mas **não participa da decisão** (a API não devolve "level"). Caso 34 cobre `MENSAL`/`PREMIUM`/`FREE`/nome vazio e o caso 26/27/28/29 a decisão de edição.

## Blocker B3 — dois executáveis, sem bypass em produção (verde)

- **Produção** (`build.ps1` sem `-Smoke`): `build\UOPilotNew.exe` sem `/define:SMOKE`; não contém o construtor de bypass de login e **não honra `--smoke-ui`** — `Program.Main` retorna imediatamente.
- **Smoke** (`build.ps1 -Smoke` / `build-smoke.ps1`): `build\UOPilotNew.smoke.exe` com `/define:SMOKE`, contém bypass + `--smoke-ui` apenas para testes.
- `MainFormSecuritySmoke` (contra o exe de produção) valida: campo `mandatoryLoginEnabled` e método `RequireLoginIfNeeded` presentes; construtor `(IGlobalHotkeyPlatform, bool)` **ausente**; provider fake (`licenseProvider == null`) anula o login; `RequireLoginIfNeeded` no-op sem modal.
- `smoke.ps1` executa `UOPilotNew.exe --smoke-ui` e exige exit 0 sem métricas/screenshots (produção não pode pular login nem gerar artefatos de smoke).

## FreeKey vazio — cadastro free bloqueado (verde)

- `LicenseGate.AuthenticateAccount` (register) com `FreeKey` vazio → `NotActivated`, mensagem **"Chave gratuita não configurada"**, sem chamada de rede e sem cache. `LoginForm` exibe aviso claro; `build.ps1` avisa no build. Caso 31 cobre o bloqueio; o cadastro free volta a funcionar quando o **dono criar a chave `FREE` no painel KeyAuth** e configurá-la.

## Os 35 casos do LicenseSmoke

Núcleo/fuso/reavaliação/expiry-null (1–14, herdados v16), conta e sessão (15–25, herdados v17) e os novos do escopo Opção A (26–35):

- 26) Subscrição `FREE` por login → autenticado, Edition Free, sem premium.
- 27) Subscrição `MENSAL` por login → autenticado e Premium.
- 28) Chave `FREE` por ativação → autenticado, Edition Free.
- 29) Nome/subscrição ausente → Free (fail-safe, nunca Premium).
- 30) Conta FREE expirada → sem acesso (fail-closed).
- 31) Register sem `FreeKey` configurada → bloqueado com mensagem clara, sem servidor e sem cache.
- 32) Parse real do `KeyAuthClient`: subscriptions (nome/nível), múltiplas → primeira, ausente → vazio/nível 0.
- 33) **B1**: expiry string e número → mesma data UTC.
- 34) **B2**: tier por nome — `FREE` → Free, `MENSAL`/`PREMIUM` → Premium, vazio → Free (mesmo com level alto).
- 35) Resposta real do KeyAuth (expiry string + subscription `MENSAL`) → `Active` + `Premium`.

## Suite completa (verde)

- `LicenseSmoke` (35 casos) — compilado por `smoke.ps1` com `PlanProvider`, `LicenseConfig`, `LicenseHwid`, `LicenseClient`, `LicenseCache`, `LicenseGate`, `KeyAuthPlanProvider`.
- `MainFormSecuritySmoke` (contra o exe de produção) — LoginForm (abas, campos, senha mascarada, `FreeKey` pré-preenchido/read-only), caminhos de conta, menu `Sair da conta`, botão `Ativar chave` com 3 opções, **bloco Opção A/B3** (gate obrigatório, ausência do bypass, no-op com provider fake) e o contrato de licença (`IsAuthenticated`/`CurrentEdition`/`IsFreeTier`).
- UI smoke (`UOPilotNew.smoke.exe --smoke-ui`) com métricas e screenshots das 7 páginas (330/320/600); B3: produção fecha/ignora `--smoke-ui` sem artefatos.
- Todos os smokes regressivos (EditionGate, supervisor, hotkeys, persistência, barras, Trainer, Push Loot, Monk, Slime/Ammo, General, F12 hook, security blockers, fallback local de hotkeys) permanecem verdes.

## Plano Developer (10.000 usuários)

- KeyAuth no plano **Developer (até 10.000 usuários)** para a base de cadastros via `FreeKey`. Gestão da chave `FREE` (criação/renovação) no painel é responsabilidade do vendedor; escala acima do plano e `FreeKey` inválido/exaurido são riscos operacionais registrados, tratados com fail-closed (mensagem clara, nunca trava).

## Conclusão

O login obrigatório (Opção A), o cadastro free via `FreeKey` embutida, a distinção por nome de subscrição (B2), o parse de expiry string/número (B1), os dois executáveis com produção sem bypass (B3), o bloqueio determinístico do cadastro com `FreeKey` vazio, os 35 casos de `LicenseSmoke` e a suite completa verde sustentam a decisão **SHIP**.
