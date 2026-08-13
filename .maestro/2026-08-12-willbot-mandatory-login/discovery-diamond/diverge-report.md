# Diverge Report - Login Obrigatório na Abertura (Opção A)

## Objetivo

Consolidar a direção aprovada para tornar o login obrigatório na abertura do Willbot: sem opção de pular, fechar a janela de login fecha o programa. A assinatura grátis passa a ser entregue por uma **chave Free embutida no programa** (o cliente apenas digita e-mail e senha no cadastro), e a distinção Free vs Premium passa a ser derivada do **nível da subscrição KeyAuth** (`FREE` vs `MENSAL`). Este documento registra o pedido do usuário, a direção aprovada, o escopo técnico, as alternativas, os critérios e os riscos; **nenhuma alteração de código faz parte desta etapa**.

Base: estados v16 (KeyAuth) e v17 (Conta Willbot por e-mail/senha). Este diverge formaliza a **Opção A**, aprovada pelo usuário, que **inverte** a filosofia de "login sem bloqueio" vigente: o acesso ao programa passa a ser condicionado a uma conta válida.

## Pedido explícito do usuário

O usuário aprovou diretamente a **Opção A** com os seguintes requisitos:

- **Login obrigatório na abertura**: ao abrir o programa, o login é obrigatório; **não há como pular**; fechar a janela de login **fecha o programa**.
- **Chave grátis embutida no programa**: o cliente **só digita e-mail e senha** no cadastro (`Criar conta`); a chave de assinatura Free vem embutida/pré-preenchida pelo programa, sem exigir que o usuário compre ou digite uma chave.
- **Distinção Free vs Premium pelo nível da subscrição KeyAuth**:
  - `FREE` → `General`, `Debug`, `Hotkeys` e `STOP ALL`.
  - `MENSAL` → `Premium` (Heal, Auto Fishing, Trainer e Push Loot).
- **Chave paga por ativação continua funcionando**: o fluxo de ativação por chave paga existente (v16) permanece como caminho válido para `Premium`.
- **Plano Developer (10.000 usuários)**: o usuário pagará o plano Developer do KeyAuth (até 10.000 usuários) para suportar a base de clientes.

O pedido explícito constitui aprovação humana e fundamenta um gate `GO`.

## Direção aprovada

### Fluxo de abertura (startup gate)

- Ao abrir, o `MainForm` **não libera o uso** até que uma conta válida esteja presente.
- O fluxo é: abrir → janela de login/conta → login bem-sucedido (ou conta já salva com sessão válida) → programa liberado.
- **Fechar** a janela de login, **cancelar** ou falhar sem alternativa **fecha o programa** (não existe "Entrar depois" nem acesso Free anônimo na abertura).
- Não há botão de pular, não há "modo visita" e não há uso sem conta.

### Chave Free embutida (FreeKey) e cadastro simplificado

- O programa embute uma **chave Free** (`FreeKey`) para o cadastro de novos clientes.
- No `LoginForm`, aba `Criar conta`, o campo de chave é **pré-preenchido automaticamente** com o `FreeKey`; o cliente **só digita e-mail e senha** e clica em criar.
- O cadastro com o `FreeKey` cria uma conta cuja subscrição no KeyAuth é de nível `FREE`, habilitando apenas `General`, `Debug`, `Hotkeys` e `STOP ALL`.
- O `FreeKey` fica em **configuração** (`keyauth.config.txt` ou equivalente), **não hardcoded** no assembly — mesmo padrão de `ownerid`/`appname`.

### Distinção Free vs Premium por nível de subscrição

- A edição efetiva passa a ser decidida pelo **nível da subscrição** retornado pelo KeyAuth:
  - Subscrição `FREE` → `Edition.Free` (`General`, `Debug`, `Hotkeys`, `STOP ALL`).
  - Subscrição `MENSAL` → `Edition.Premium` (Heal, Auto Fishing, Trainer, Push Loot).
- O nível de subscrição deve ser **lido/parseado** da resposta da API KeyAuth e persistido no cache local junto com chave/expiry/hwid.
- Contas criadas com o `FreeKey` permanecem `FREE` até que o cliente **ative uma chave paga** (`MENSAL`) ou assine o plano mensal.

### Chave paga por ativação (fluxo preservado)

- A ativação por chave paga da v16 **continua funcionando**: usuário com chave `MENSAL` ativa e recebe `Premium`.
- O fluxo de conta (`login/register`) da v17 continua existindo; o login por e-mail/senha é o caminho principal da abertura.
- Uma conta `FREE` que recebe uma chave `MENSAL` (por troca/upgrade no KeyAuth) deve passar a ser `Premium` na próxima reavaliação.

### Plano KeyAuth Developer (10.000 usuários)

- A conta KeyAuth será contratada no plano **Developer (até 10.000 usuários)** para acomodar a base de clientes que cadastrará contas via `FreeKey`.
- A capacidade do plano é pressuposto para a escala; a gestão de licenças Free (criação/renovação no painel) fica no KeyAuth.

## Escopo técnico (referência de implementação futura)

- **LicenseGate / subscription level parsing**: o `LicenseGate` (e o cliente KeyAuth) passa a parsear o **nível da subscrição** (`FREE`/`MENSAL`) da resposta da API, expor o nível efetivo e derivar a edição (`Free`/`Premium`) a partir dele.
- **LoginForm prefill**: a aba `Criar conta` **pré-preenche** o campo de chave com o `FreeKey` da configuração; o cadastro funciona com apenas e-mail e senha digitados.
- **MainForm startup gate**: na abertura, `MainForm` bloqueia o uso até haver conta/sessão válida; fechar/cancelar a janela de login **fecha o programa**.
- **config FreeKey**: `FreeKey` lido de configuração (`keyauth.config.txt` ou similar), fora do repositório/assembly, junto com `ownerid`/`appname`.

## Alternativas consideradas

- **Opção B (login opcional, manter Free anônimo):** rejeitada; o usuário aprovou a Opção A com login obrigatório.
- **Obrigar compra de chave para cadastro:** rejeitada; o usuário definiu que a chave Free vem embutida, e o cliente só digita e-mail e senha.
- **FreeKey hardcoded no assembly:** rejeitada; fica em configuração fora do repositório, mesmo padrão das demais credenciais.
- **Distinguir Free/Premium por flag local ou por "tem chave ativa":** rejeitada; a distinção passa a ser por nível de subscrição do KeyAuth.
- **Manter "pular login" na abertura:** rejeitada; é o ponto central da Opção A.

## Critérios de validação

- Abrir o programa com o login obrigatório: sem conta válida, não há uso; fechar/cancelar a janela de login fecha o programa.
- O cadastro `Criar conta` funciona com o cliente digitando **somente e-mail e senha** (chave pré-preenchida pelo `FreeKey`).
- Conta criada com o `FreeKey` resulta em `FREE`: `General`, `Debug`, `Hotkeys` e `STOP ALL` funcionais; módulos `Premium` bloqueados.
- Conta/ativo com subscrição `MENSAL` resulta em `Premium`: Heal, Auto Fishing, Trainer e Push Loot liberados.
- A ativação por chave paga (v16) continua ativando `Premium` sem regressão.
- O nível de subscrição é parseado da resposta KeyAuth e persistido no cache local; reavaliação deriva a edição dele.
- `FreeKey` ausente/vazio na configuração produz mensagem clara e não quebra a abertura (o gate deve tratar de forma determinística).

## Riscos

- **Perda de acesso offline:** com login obrigatório, o acesso passa a depender de rede/KeyAuth; usuário sem internet não abre o programa (diferente do modelo anterior, que tolerava offline). Decisão de produto do usuário; mitigação depende de grace/mensagem clara.
- **KeyAuth fora do ar:** se o serviço KeyAuth cair, o cadastro/login na abertura falha e **o programa não abre** — impacto total na base. Mitigar com mensagens claras, retry com backoff e janela curta de reutilização de sessão salva.
- **Redemoinho de conta sem chave:** cliente sem chave não consegue criar conta → não consegue logar → **não abre o programa** (loop). O `FreeKey` embutido resolve o cadastro, mas o risco persiste se o `FreeKey` estiver inválido, exaurido ou bloqueado no painel, ou se a escala exceder o plano contratado.
- **FreeKey único compartilhado:** um `FreeKey` embutido é o mesmo para todos os clientes; a semântica de vinculação do KeyAuth (HWID) e a capacidade do plano Developer (10.000) precisam comportar cadastros em massa — tratar na implementação e validar no painel.
- **Falsa dicotomia de nível:** se a resposta KeyAuth não expuser o nível (`FREE`/`MENSAL`) de forma confiável, a distinção pode ficar incorreta; o parsing precisa de fallback fail-closed para `Free`.
- **Regressão no fluxo pago:** qualquer mudança no gate não pode quebrar a ativação por chave paga nem o relogin de sessão da v17.

## Saída da divergência

A direção está definida e possui aprovação humana explícita (**Opção A**). Os riscos de acesso offline, indisponibilidade do KeyAuth e redemoinho de conta sem chave não bloqueiam o avanço, mas seu tratamento e os critérios acima são obrigatórios para considerar uma futura implementação concluída.
