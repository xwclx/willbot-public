# Decision Gate - Heal, Hotkeys e Push Loot

## Decisao: SHIP

A entrega final esta aprovada. O escopo implementado atingiu os criterios funcionais, de persistencia, UI, seguranca e lifecycle definidos no discovery e refinados durante os reviews iterativos.

## Criterios atendidos

- Build sem warnings e suite completa de smokes 100% verde.
- Schema v10 com migracao das versoes suportadas, backup legado, sanitizacao e normalizacao idempotente.
- Heal com tres prioridades, `HP <= X`, mana `None/Percent/Absolute` e somente a primeira regra elegivel por ciclo.
- General sempre envia por `PostMessage` ao cliente anexado e nao expoe `Minimizada` ou `Ultimo envio`.
- Hotkeys configuraveis e transacionais, com deteccao de conflitos e preservacao do binding anterior em falha.
- Stop All configurado por default como `Shift+F12`; Pause e Push Loot opcionais e sem hotkey default.
- Supervisor Pause preserva enables, mantem Heal ativo e converge cleanup antes de publicar pausa.
- Push Loot one-shot valida origem fisica, destino, cliente, perfil, geracao e pausa; executa drag esquerdo com hold de `250 ms`, sem `Enter`.
- Cleanup, pending `UP`, ownership, TOCTOU e `StartThenThrow` cobertos pelos gates.
- Sete paginas na ordem aprovada, um painel visivel, icon art v2 e Fishing/Trainer simplificados.
- Metricas aprovadas: `7 pages`, minimo `680x620`, `ContentWidth=608` e `InteractiveClipped=0`.
- Manifest DPI-aware e `asInvoker` preservados.

## Pendencias manuais nao bloqueantes

- Validar visualmente a aplicacao em DPI fisico de 125% e 150%.
- Executar teste integrado no cliente DeusOld real.
- Executar teste do Monk contra criatura real, incluindo Stop/Retomar no sangue e selecao do alvo.

## Aprovacao

**SHIP.** As pendencias restantes dependem de ambiente fisico ou cliente real e nao invalidam os gates automatizados completos e verdes.
