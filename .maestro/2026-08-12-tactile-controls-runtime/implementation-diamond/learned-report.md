# Learned Report - Tactile Controls e Runtime

## Aprendizados

- **Intent difere de runtime confirmado.** Um toggle afundado ou um icone verde precisa representar execucao confirmada, nao intent pendente nem sucesso presumido. Falha de inicio deve reconciliar o controle para o estado inativo.
- **Snapshot dinamico.** Em General, re-snapshota os macros a cada iteracao permite alterar tecla, intervalo e enable sem reiniciar o worker nem exigir um comando manual de start.
- **UP antes do retorno.** Devolver o cursor com botao ainda pressionado transforma o retorno em continuacao do drag. Somente `UP` confirmado autoriza a movimentacao de volta, e a intervencao fisica do usuario cancela o retorno sem abandonar a liberacao.
- **Attach em duas fases.** Publicar o novo target antes do cleanup pode reativar no HWND antigo ou executar em cliente nao limpo. A primeira fase so aborta com rollback; a segunda so publica e reconcilia apos cleanup confirmado.
- **`STOP ALL` prevalece sobre reconciliacao.** Reconciliar intent preservado apos uma troca de target pode ressuscitar um modulo que o usuario acabou de parar. O comando limpa o plano de retomada e incrementa a geracao para invalidar callbacks.
- **`F12` puro e transacional.** Permitir a tecla sem modificadores nao altera bindings existentes nem ignora conflitos; falha de registro preserva o binding anterior e a emergencia permanece disponivel durante a captura.
- **Desativar preserva o chord.** Manter `VirtualKey`/`Modifiers` ao desligar uma hotkey permite reativar sem recaptura e evita que `Disable` destrua a configuracao.
- **Semantica dos icones.** Verde reservado a atividade; selecao, hover e foco precisam de tratamento neutro distinguivel por mais de uma pista visual e por nomes acessiveis.
- **Resize livre exige layout responsivo.** Remover o maximo nao autoriza clipping; o minimo continua protegendo a usabilidade e as metricas verificam acesso real ao fim de cada conteudo.

## Fechamento

- Persistencia final: schema `v12`, com `AlwaysOnTop`, `CycleLimit` de Fishing e `HoldMs` de Push Loot normalizados e defaults seguros.
- UI final: sete icones `40 px`, menu `...` com `AlwaysOnTop`, footer removido e resize livre (`MaxWidth=None`).
- Metricas finais: `ContentWidth=304`, `InteractiveClipped=0`, `PagesWithoutClipping=7`, `EndReachablePages=7`, `HorizontalScroll=False` e `Footer=False`.
- Smokes completos verdes.
- Decisao final: **SHIP**.
