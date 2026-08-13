# Decision Gate - Login Obrigatório na Abertura (Opção A)

## Decisão: GO

**Confiança: Alta.** O usuário aprovou explicitamente a **Opção A**: login obrigatório na abertura (sem pular; fechar a janela de login fecha o programa), chave Free embutida (cliente só digita e-mail e senha no `Criar conta`), distinção Free vs Premium pelo nível da subscrição KeyAuth (`FREE` → General/Debug/Hotkeys/STOP ALL; `MENSAL` → Premium), manutenção do fluxo de ativação por chave paga, e contratação do plano Developer (10.000 usuários). Este gate aprova o escopo e os critérios; **nenhuma alteração de código é autorizada ou realizada nesta etapa documental**.

## Escopo aprovado

1. **Startup gate (login obrigatório):** na abertura, o `MainForm` bloqueia o uso até haver conta/sessão válida; não há como pular; fechar/cancelar a janela de login **fecha o programa**.
2. **Chave Free embutida (`FreeKey`):** cadastro em `Criar conta` com o campo de chave **pré-preenchido** pelo `FreeKey`; o cliente digita **somente e-mail e senha**.
3. **Distinção por nível de subscrição KeyAuth:** `FREE` → `General`, `Debug`, `Hotkeys`, `STOP ALL`; `MENSAL` → `Premium` (Heal, Auto Fishing, Trainer, Push Loot).
4. **Ativação por chave paga preservada:** o fluxo v16 continua ativando `Premium`; conta `FREE` que recebe subscrição `MENSAL` vira `Premium` na reavaliação.
5. **Plano Developer (10.000 usuários):** KeyAuth contratado no plano Developer para suportar a base de cadastros via `FreeKey`.

## Escopo técnico aprovado (referência)

- **LicenseGate / subscription level parsing:** parse do nível da subscrição (`FREE`/`MENSAL`) na resposta da API KeyAuth; nível efetivo derivado e persistido no cache; edição derivada do nível (fail-closed para `Free`).
- **LoginForm prefill:** aba `Criar conta` pré-preenche a chave com o `FreeKey` da configuração; cadastro com apenas e-mail e senha digitados.
- **MainForm startup gate:** bloqueio do uso até conta/sessão válida na abertura; fechar/cancelar o login fecha o programa.
- **config FreeKey:** `FreeKey` em configuração (`keyauth.config.txt` ou equivalente), fora do repositório/assembly, junto com `ownerid`/`appname`.

## Invariantes obrigatórios

- O login é obrigatório na abertura: sem conta válida não há uso do programa; fechar/cancelar o login fecha o programa.
- O cadastro de novo cliente funciona sem digitar chave: o `FreeKey` pré-preenche o campo de chave.
- A edição efetiva deriva **exclusivamente** do nível da subscrição KeyAuth: `FREE` → módulos Free; `MENSAL` → `Premium`.
- `General`, `Debug`, `Hotkeys` e `STOP ALL` permanecem 100% funcionais para contas/subscrições `FREE`.
- O fluxo de ativação por chave paga (v16) e o fluxo de conta (v17) continuam funcionando sem regressão.
- `FreeKey`, `ownerid` e `appname` não residem no código nem no repositório; o arquivo local está fora do versionamento.
- Nenhum log contém senha, chave de ativação, `FreeKey` ou HWID.
- Rede, serialização e IO nunca rodam na thread de UI; falha não congela a interface.

## Critérios de aceite

- Ao abrir sem conta/sessão válida, o programa exige login; fechar/cancelar a janela fecha o programa (sem caminho de "pular").
- `Criar conta` funciona digitando apenas e-mail e senha (chave pré-preenchida pelo `FreeKey`); cadastro bem-sucedido libera o uso.
- Conta `FREE` habilita somente `General`, `Debug`, `Hotkeys` e `STOP ALL`; módulos `Premium` bloqueados.
- Subscrição `MENSAL` habilita `Premium` (Heal, Auto Fishing, Trainer, Push Loot), por ativação de chave paga ou upgrade na conta.
- Ativação por chave paga (v16) continua funcionando e liberando `Premium`.
- Nível de subscrição parseado da resposta KeyAuth e persistido no cache; reavaliação deriva a edição dele (fail-closed para `Free` quando o nível não for identificado).
- `FreeKey` ausente/vazio na configuração produz mensagem clara e comportamento determinístico na abertura/cadastro.
- Nenhum log contém senha, chave de ativação, `FreeKey` ou HWID.

## Riscos aceitos com condição

- **Perda de acesso offline:** aceito como decisão de produto do usuário; acesso depende de rede/KeyAuth. Exige mensagem clara e tratamento determinístico de falha de rede na abertura.
- **KeyAuth fora do ar:** aceito com mensagens claras, retry com backoff e reutilização de sessão salva dentro de janela curta; indisponibilidade total impede abertura (impacto conhecido e aceito).
- **Redemoinho de conta sem chave:** mitigado pelo `FreeKey` embutido; aceito sob a condição de o `FreeKey` permanecer válido/exaurível conforme a capacidade do plano Developer (10.000 usuários). Caso o `FreeKey` falhe, o cadastro deve falhar com mensagem clara (nunca travar).
- **FreeKey único compartilhado:** aceito sob validação da semântica de vinculação do KeyAuth e da capacidade do plano Developer; gestão de licenças Free no painel é responsabilidade do vendedor.
- **Falsa dicotomia de nível:** aceito somente com parsing confiável e fallback fail-closed para `Free` quando o nível não for identificado.
- **Regressão no fluxo pago:** aceito somente com os fluxos v16 (chave) e v17 (conta) verificados por smokes após a implementação.

## Fora de escopo

- Manter "pular login" ou acesso Free anônimo na abertura.
- Obrigar o cliente a comprar/digitar chave no cadastro (o `FreeKey` é pré-preenchido).
- Hardcodar `FreeKey`, `ownerid` ou `appname` no assembly ou versionar o arquivo de credenciais.
- Dependências NuGet ou bibliotecas JSON externas no cliente C# 5/.NET 4.
- Qualquer alteração de código nesta etapa.

## Aprovação do gate

**GO aprovado pelo pedido explícito do usuário (Opção A).** Uma futura implementação está liberada estritamente dentro do escopo acima, com base em `diverge-report.md`. O atendimento às invariantes de login obrigatório, `FreeKey`, distinção por nível de subscrição, preservação do fluxo pago e ausência de regressão nos módulos `FREE` é obrigatório antes da conclusão.
