# WILLBOT (UOPilotNew) - Notas de handoff

> Arquivo de continuidade: em uma nova conversa, leia este arquivo antes de alterar o projeto.
> Versao final atualizada em 2026-08-12.

## Projeto

Willbot e um bot WinForms para o cliente DeusOld, com leitura de Vida/Mana e automacoes de Heal, General, Auto Fishing, Trainer, Monk, Slime/Ammo e Push Loot.

- C# 5 e .NET Framework 4, compilados diretamente com `csc.exe`.
- Sem `.csproj`, NuGet, dependencias externas, LINQ ou async/await.
- Build por `build.ps1` e suite completa por `smoke.ps1`.
- Configuracao persistente corrente: **schema v12**.

## Comandos

- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File build.ps1`
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File smoke.ps1`

O aceite exige build sem warnings e todos os smokes verdes.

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

### Push Loot

- Configuravel em Tools e executado exclusivamente pela hotkey configurada.
- `Enabled` e persistido no schema v12 e possui default seguro `false`.
- O checkbox apenas arma ou desarma Push Loot; a execucao ocorre somente pela hotkey e somente quando habilitado.
- Hold configuravel em `100..2000 ms` (default `250`), persistido por perfil e normalizado fora do intervalo antes da execucao.
- A hotkey de Push Loot e editavel em Tools e Hotkeys; as duas superficies usam o mesmo binding compartilhado e transacional.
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
- Documentacao do fechamento: `.maestro/2026-08-12-tactile-controls-runtime/implementation-diamond/`.

## Pendencias manuais nao bloqueantes

- Revisar visualmente em DPI fisico de 125% e 150%.
- Executar teste integrado no cliente DeusOld real.
- Executar teste do Monk contra criatura real, incluindo Stop/Retomar no sangue.

## Preferencias de trabalho

- Comunicacao em portugues, curta e objetiva.
- Alteracoes pequenas e sequenciais.
- Sempre executar build e suite completa de smokes antes de entregar mudancas de codigo.
