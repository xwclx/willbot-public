# Quality Gate Report - Heal, Hotkeys e Push Loot

## Veredito: SHIP

- Build concluido sem warnings.
- Suite completa de smokes concluida 100% verde.
- Nenhum blocker funcional, de seguranca ou lifecycle permaneceu aberto.

## Metricas finais

- `NavCount=7`.
- `NavigableDestinations=7`.
- `NavOrder=General,Heal,Auto Fishing,Trainer,Tools,Debug,Hotkeys`.
- `NavArtVersion=2`.
- `VisiblePanelCount=1`.
- `MinSize=680x620`.
- `ContentWidth=608` no tamanho padrao.
- `InteractiveClipped=0`.
- As sete paginas passaram pelo gate de navegacao sem clipping.
- `DpiAwareManifest=True` e nivel de execucao `asInvoker` preservados.

## Smokes verdes

- Persistencia e migracao v10, incluindo sanitizacao, backup legado e idempotencia.
- Heal evaluator, mana `None/Percent/Absolute`, limites e prioridade `1 -> 2 -> 3`.
- General sempre Post, sem caminho alternativo de envio.
- `GlobalHotkeyManager`: startup, registro, conflito, rollback, re-registro, handle lifecycle e dispose.
- Supervisor: Pause/Resume, Heal coexistente, enables preservados e bloqueio de starts.
- Push Loot: captura, origem/destino, drag one-shot, hold, Stop, Dispose, TOCTOU e release.
- UI e seguranca do `MainForm`, sete navegacoes, painel unico, rodape e ausencia de input direto.
- Regressao completa de barras, Fishing, Trainer, Monk, Slime, General e infraestrutura de input.

## Seguranca e lifecycle

- Hotkeys sao aplicadas como transacao; falha de registro ou persistencia nao perde a configuracao funcional anterior.
- Registros cuja liberacao falha ficam rastreados para retry, sem estado de sucesso falso.
- Pause so converge depois do cleanup dos modulos nao-Heal e nao altera seus enables.
- Stop All usa `Shift+F12` por default e continua independente do Pause opcional.
- Attach e operacoes revalidam identidade, geracao, perfil e geometria antes de entrada.
- Guards de TOCTOU impedem envio ou drag depois de troca de cliente, perfil, pausa ou bounds.
- Cleanup nao libera lease, operation ou ownership antes da liberacao real do recurso.
- Casos `StartThenThrow` foram cobertos para impedir publicacao prematura de parada e input tardio.

## Conflitos e pending UP

- Duplicidade entre hotkeys e conflitos com teclas de Heal ou General sao recusados antes de persistir.
- Conflito externo de `RegisterHotKey` e exibido como falha; nao ha fallback silencioso por hook.
- Push Loot bloqueia inicio com botao fisico pressionado e interrompe com release seguro se detectar conflito durante o gesto.
- Se o `UP` falhar, o controller mantem operation e ownership publicados; Stop/cleanup posterior repete a liberacao ate confirmar.
- Stop apos `UP` confirmado nao produz release duplicado.

## Push Loot

- Origem obrigatoriamente dentro do cliente anexado.
- Destino obrigatoriamente configurado, normalizado e compativel com a geometria atual.
- Exatamente um `LEFT DOWN` e um `LEFT UP` no fluxo de sucesso, com hold nominal de `250 ms` e sem `Enter`.
- Acionamentos invalidos falham com zero input sempre que o gesto ainda nao iniciou.
- Cancelamento, Stop, Dispose, perda de anexo, pausa e excecao convergem para release ou cleanup pendente observavel.

## Screenshots e evidencia visual

- Os screenshots de arte em `assets/Screenshot 2026-08-11 220100.png` a `assets/Screenshot 2026-08-11 220559.png` registram amostras dos icones refinados usados como referencia visual da icon art v2.
- O gate automatizado de UI complementa essas evidencias com `NavArtVersion=2`, sete paginas, `ContentWidth=608` e `InteractiveClipped=0`.
- Nao ha screenshot automatizado de tela completa versionado neste gate; a ausencia nao bloqueia as metricas estruturais e de clipping verdes.

## Validacoes manuais restantes

- Revisao visual em DPI fisico de 125% e 150%.
- Teste integrado no cliente DeusOld real.
- Teste do fluxo Monk contra criatura real.

Essas validacoes sao nao bloqueantes e nao alteram o resultado automatizado **SHIP**.
