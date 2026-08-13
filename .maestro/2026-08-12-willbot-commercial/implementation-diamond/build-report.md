# Build Report - Modelo FREE/Premium e Setup Git (Willbot v1.0)

## Decisoes do usuario (modelo comercial)

- Produto chamado **Willbot**, versao alvo **v1.0**.
- **FREE** (gratis) inclui: General, Debug, Hotkeys e F12/STOP ALL.
  - STOP ALL/F12 permanece obrigatorio e disponivel para todos (emergencia).
  - Pause tambem permanece na superficie FREE.
- **Premium** (assinatura mensal) libera: Heal, Auto Fishing, Trainer (Slime/Monk/Municao) e Tools/Push Loot.
- Certificado digital: **adiado** por custo; adicionar apos o primeiro cliente.
- Site: **sim**; plano salvo em `site-plan.md` no mesmo diretorio.

## Implementacao do PlanProvider

- Novo arquivo `src/PlanProvider.cs`, compilado pelo build oficial.
- `enum Edition { Free, Premium }` identifica a edicao.
- `enum LicenseModule` mapeia cada superficie do app a um modulo, incluindo `StopAll` e `Pause` como superficie FREE.
- `IPlanProvider` e a interface (seam) por onde um provider real de licenca (ex.: KeyAuth) sera plugado depois, sem redesenhar o app.
- Providers: `FreePlanProvider`, `PremiumPlanProvider` e `FakePlanProvider` (somente teste).
- `EditionGate` centraliza o bloqueio:
  - `ModuleRequiresPremium` lista Heal, AutoFishing, Trainer e Tools como Premium.
  - `IsAllowed`, `IsAllowed(out reason)` e `BlockReason` resolvem cada modulo.
  - Mensagem PT-BR: `EditionGate.BlockMessage = "Disponível na versão Premium"`.
  - Construtor default resolve para `FreePlanProvider` (default seguro Free).

## Bloqueio na UI e no runtime

- `MainForm` constroi `EditionGate` a partir de um `IPlanProvider` injetado; provider nulo vira Free.
- `ApplyEditionUi` marca `ClassicNavButton.Blocked` nos modulos Premium e adiciona aviso em pagina bloqueada.
- Aviso de pagina: barra ambar com texto "Bloqueado na versão gratuita — Disponivel na versao Premium".
- Cadeado ambar discreto no canto superior esquerdo do botao de navegacao (`DrawLock`, cores `224,168,57`/`255,221,105`); o estado tambem e exposto por `AccessibleName` e tooltip.
- `master` de Heal e `pushLootEnabled` ficam desabilitados para Free.
- Gate em runtime: `StartsAllowed`/`EditionBlocked` e guards em Heal, Auto Fishing, Trainer (Slime/Monk/Municao), Push Loot (hotkey e botao) impedem inicio; `ReconcileHealState` desativa Heal nao permitido.
- Sem flag de producao: o app sempre resolve o plano via `IPlanProvider`; o default e Free. `FakePlanProvider` existe so para testes/simulacao.

## Setup Git

- Git instalado via winget: `Git.Git 2.55.0.3` (binario em `C:\Program Files\Git\cmd\git.exe`).
- Repositorio iniciado na branch **`main`** com 3 commits:
  1. `8890abd` - Willbot v1.0 - base com modelo FREE/Premium, UI narrow v12, hotkeys por captura direta, Heal/Fishing/Trainer/PushLoot com contratos v12.
  2. `4583ac3` - Ajustar .gitignore: remover build, runtime e QA gerada do versionamento.
  3. `1860e97` - Remover Native.dll orfao nao referenciado.
- `.gitignore` criado cobrindo: `/build/`, `*.exe`, `*.dll`, `*.pdb`, `/runtime/`, `*.xml`, `assets/qa-*`, `Thumbs.db`, `Desktop.ini`, `*.log`, `*.tmp`.
- `Native.dll` orfao removido do versionamento (nao referenciado pelo codigo).
- `git status` limpo apos o build.

## Plano do site

- Salvo em `site-plan.md`: dominio `willbot.com.br`, pagina unica com hero, funcionamento, precos, instalacao, FAQ, suporte e rodape.
- Preco sugerido: FREE R$ 0; Premium mensal R$ 19,90–29,90; trimestral opcional R$ 49,90–69,90.
- Opcoes tecnicas avaliadas (WordPress, Carrd, estatico + Pix); recomendacao inicial Carrd/similar.
- Textos PT-BR de rascunho (hero, tabela, CTA e FAQ) incluidos no plano.

## Resultado

- Build oficial gerado com sucesso: `build\UOPilotNew.exe`.
- Suite completa de smokes concluida em verde.
- A implementacao convergiu para o decision gate do discovery.
- Proximo passo documentado: KeyAuth + plano de assinatura como seam real de `IPlanProvider`.
