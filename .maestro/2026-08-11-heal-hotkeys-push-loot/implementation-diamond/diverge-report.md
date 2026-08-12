# Diverge Report - Heal, Hotkeys e Push Loot

## Resultado

- Gate de origem: `discovery-diamond/decision-gate.md`, com decisao **GO**.
- Escopo implementado: schema v10, Heal com mana gate, General somente por `PostMessage`, hotkeys globais configuraveis, Pause seletivo, Push Loot, setima pagina e arte de icones v2.
- Restricoes preservadas: C# 5, .NET Framework 4, WinForms, sem dependencias externas e com coordenacao central de input.

## Opcoes avaliadas

### Heal

- Reaproveitar as regras antigas apenas com troca de rotulo foi descartado porque nao modelaria mana por regra nem prioridade estrita.
- Foi escolhida a evolucao do modelo para tres regras ordenadas, cada uma com `HP <= limite` e mana independente em `None`, `Percent` ou `Absolute`.
- O evaluator executa somente a primeira regra elegivel na ordem `1 -> 2 -> 3`, mantendo cooldown e evitando disparos duplicados no mesmo ciclo.

### General

- Manter dois caminhos de envio, conforme estado minimizado, foi descartado por ampliar estados e divergencias de comportamento.
- General foi simplificado para sempre enviar ao cliente anexado por `PostMessage`, com revalidacao do alvo antes do envio.
- Os estados de UI `Minimizada` e `Ultimo envio` foram removidos; diagnostico tecnico permanece separado da interface operacional.

### Hotkeys

- Um fallback automatico por hook em conflito externo foi descartado por esconder falhas de registro e produzir comportamento diferente do configurado.
- `GlobalHotkeyManager` centraliza bindings, registro, status, conflito, rollback e cleanup.
- `Stop All` inicia em `Shift+F12`; Pause e Push Loot iniciam sem hotkey. Toda alteracao e transacional: falha de registro ou persistencia preserva o binding anterior.
- O hook permanece somente para observacao fisica e seguranca; nao simula uma hotkey recusada pelo Windows.

### Pause

- Parar e reiniciar modulos foi descartado porque perderia enables, estado e ownership.
- `AutomationSupervisor` implementa `Pause All Except Heal` como estado operacional separado de Stop All.
- A pausa bloqueia novos starts nao-Heal, solicita parada segura dos ativos e so publica o estado pausado depois da convergencia. Resume preserva os enables existentes.

### Push Loot

- Origem fixa persistida foi descartada; a origem e capturada da posicao fisica atual do cursor a cada acionamento.
- `PushLootController` executa uma operacao one-shot: valida origem dentro do cliente, alvo, perfil, geracao, pausa, geometria e destino normalizado; faz drag esquerdo com hold de `250 ms` e nao envia `Enter`.
- O destino e persistido por perfil. O controller compartilha a lane de mouse e garante `UP` ou ownership de cleanup pendente antes de encerrar.

### UI e arte

- A navegacao anterior de seis paginas foi expandida para sete na ordem `General`, `Heal`, `Auto Fishing`, `Trainer`, `Tools`, `Debug`, `Hotkeys`.
- Fishing e Trainer foram simplificados e compactados. Heal explicita prioridade e mana; Tools passou a conter Push Loot; Hotkeys concentra configuracao e status.
- A icon art v2 manteve geracao autoral sem assets proprietarios, com silhuetas, paleta, fundos e leitura em escala pequena refinados.

### Persistencia

- Foi escolhido um schema unico v10, com migracao explicita das versoes 2 a 9, backup legado e normalizacao idempotente.
- Dados antigos incompatíveis nao sao ativados por inferencia: regra MP legada e desabilitada por seguranca, campos removidos sao eliminados e limites, enums, teclas, hotkeys e destinos sao sanitizados.

## Arquitetura implementada

- `Settings` v10 e a fronteira persistente normalizada.
- O Heal evaluator decide elegibilidade; `SpellInputController` continua responsavel pelo envio linearizado.
- `GeneralController` usa exclusivamente o canal Post para o cliente anexado.
- `GlobalHotkeyManager` controla `StopAll`, `PauseExceptHeal` e `PushLoot`.
- `AutomationSupervisor` coordena pausa, retomada, starts e convergencia de cleanup.
- `PushLootController` encapsula captura, validacoes TOCTOU, gesto, cancelamento e release.
- `AutomationCoordinator` e `InputCoordinator` preservam exclusao, ownership e serializacao dos recursos de entrada.
- `MainForm` apresenta sete paineis com um unico painel visivel e sem caminho direto de input nativo.

## Riscos tratados

- Troca de alvo entre validacao e uso: revalidacao de HWND, PID, perfil, geracao e geometria.
- Conflito interno ou externo de hotkey: recusa observavel e rollback do binding anterior.
- Falha entre registro e persistencia: transacao compensatoria e cleanup rastreado.
- Pause durante operacao: convergencia antes de publicar pausa e bloqueio de novos starts nao-Heal.
- Mouse pressionado em cancelamento ou excecao: release obrigatorio; falha mantem operation/ownership para retry.
- `Thread.Start` que inicia e depois lanca excecao: worker e controller convergem sem liberar prematuramente lease ou operation.
- Configuracao antiga ou corrompida: migracao, sanitizacao e defaults inativos seguros.

## Conclusao

A arquitetura final escolhe caminhos unicos e observaveis para envio, hotkeys, pausa e Push Loot. As alternativas com estado implicito, fallback silencioso ou cleanup otimista foram descartadas em favor de transacoes, revalidacao e lifecycle explicito.
