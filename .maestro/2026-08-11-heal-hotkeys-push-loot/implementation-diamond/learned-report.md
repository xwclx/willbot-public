# Learned Report - Heal, Hotkeys e Push Loot

## Aprendizados dos reviews

- Alteracoes de hotkey e persistencia formam uma transacao. Registrar primeiro e salvar depois exige rollback compensatorio; falhas de unregister tambem precisam permanecer rastreadas, nao escondidas.
- Heal coexistente com outros modulos muda a arquitetura: exclusividade global simples nao atende `Pause All Except Heal`. O supervisor precisa separar enables, execucao, pausa e parada de emergencia.
- Validar somente no inicio nao e suficiente. Attach, hotkeys e Push Loot exigem guards de TOCTOU imediatamente antes do efeito e durante sequencias de input.
- Cleanup e parte do estado funcional. Operation, lease, registro e ownership nao podem ser liberados enquanto tecla ou mouse ainda podem estar pressionados.
- O caso `StartThenThrow`, no qual o starter inicia a thread e depois lanca excecao, mostrou que retorno de falha nao prova que nenhum worker existe. Controller e worker devem convergir por identificador de operacao e cleanup idempotente.
- A UI de Pause precisa representar transicao, pausado e retomado sem sugerir que Heal foi interrompido. Publicar pausa antes da convergencia cria uma promessa falsa ao usuario.
- Conflitos internos e externos de hotkey precisam de feedback explicito. Um fallback silencioso por hook mascara que a configuracao pedida nao foi registrada pelo sistema.
- Em Push Loot, `UP` e o criterio real de conclusao do gesto. Se falhar, manter ownership pendente e permitir retry e mais seguro que declarar a operacao encerrada.
- Migracao nao termina ao desserializar. Sanitizacao de enums, limites, teclas, regras legadas e destinos evita que dados antigos ativem comportamento inesperado.

## Importancia do gate iterativo

- Cada review adicionou casos que uma validacao apenas final dificilmente encontraria: transacao de hotkey, coexistencia do Heal, TOCTOU, cleanup pendente, `StartThenThrow` e semantica visual do Pause.
- O ciclo implementar, revisar, adicionar smoke e executar a suite completa transformou achados em invariantes permanentes.
- Gates iterativos reduziram regressao cruzada: correcoes em supervisor, hotkeys e Push Loot foram verificadas junto com Fishing, Trainer, Monk, General e UI.
- Metricas semanticas como sete paginas, `680x620`, `ContentWidth=608`, `NavArtVersion=2` e clipping zero tornaram o aceite visual repetivel sem substituir os testes manuais de DPI.

## Fechamento

- Build sem warnings e smokes completos verdes.
- Schema v10, sete paginas e automacoes finais documentadas.
- Decisao final: **SHIP**, com testes fisicos e em cliente real mantidos como pendencias nao bloqueantes.
