# Build Report - Heal, Hotkeys e Push Loot

## Entrega

- Persistencia atualizada para **schema v10**.
- `Magias` foi consolidada como **Heal**, com tres regras em prioridade estrita `1 -> 2 -> 3`.
- General foi simplificado para operar sempre por `PostMessage` no cliente anexado.
- `GlobalHotkeyManager` passou a controlar Stop All, Pause e Push Loot.
- `AutomationSupervisor` passou a coordenar `Pause All Except Heal`.
- `PushLootController` foi entregue em Tools com operacao one-shot e destino persistente.
- A UI final possui sete paginas e icon art v2.

## Schema v10 e migracao

- `Settings.Version=10` e o schema corrente.
- Configuracoes das versoes 2 a 9 sao migradas com backup `.legacy.bak`.
- A normalizacao e idempotente e salva novamente arquivos v10 que necessitem sanitizacao.
- Regras legadas sao convertidas para o modelo Heal quando o mapeamento e seguro.
- Regra MP antiga e desabilitada durante a migracao para impedir automacao incorreta.
- Limiares, mana mode, mana minima, cooldown, teclas, hotkeys, perfis e destino de Push Loot sao normalizados para faixas validas.
- Elementos legados removidos nao permanecem como estado conflitante no XML final.

## Heal

- Cada regra possui limiar `HP <= X`, cooldown, tecla e mana gate independente.
- Modos de mana: `None`, `Percent` e `Absolute`.
- O evaluator percorre as regras na ordem visual e executa somente a primeira elegivel por ciclo.
- Mana exatamente no limite e aceita; regra superior sem mana permite avaliar a proxima prioridade.
- O envio continua linearizado pelo `SpellInputController` e coordenado com o lifecycle global.

## General

- Todo envio usa `PostMessage` para o HWND anexado.
- Nao existe modo alternativo `Minimizada` nem estado de apresentacao `Ultimo envio`.
- Alvo, identidade e lifecycle sao revalidados para falhar sem envio quando o anexo nao e mais valido.

## HotkeyManager

- Acoes gerenciadas: `StopAll`, `PauseExceptHeal` e `PushLoot`.
- Default de Stop All: `Shift+F12`.
- Pause e Push Loot iniciam desabilitados, sem combinacao default.
- Duplicidade interna, conflito com Heal/General e recusa de `RegisterHotKey` impedem a aplicacao.
- Registro e persistencia sao transacionais: em falha, binding anterior e restaurado.
- Registros pendentes de cleanup permanecem rastreados ate liberacao confirmada.
- Criacao e destruicao do handle, startup e dispose revalidam o conjunto registrado.

## Supervisor Pause

- `Pause All Except Heal` e toggle de pausa e retomada.
- Heal permanece fora da pausa seletiva.
- Enables individuais nao sao alterados.
- Novos starts nao-Heal sao bloqueados durante pausa e transicao.
- O estado pausado so e publicado depois que os modulos afetados confirmam parada e cleanup.
- Stop All permanece uma operacao distinta e mais forte que Pause.

## PushLootController

- Push Loot reside em Tools e pode ser acionado pela UI ou hotkey configurada.
- Cada acionamento executa no maximo um drag.
- A origem e a posicao fisica do cursor, capturada antes de qualquer mudanca de foco, e deve estar dentro do cliente anexado.
- O destino e normalizado para a area cliente e persistido por perfil.
- O gesto usa botao esquerdo, hold de `250 ms`, movimento ate o destino e `UP`, sem `Enter`.
- HWND, PID, perfil, geracao, pausa, retangulo cliente, aspect ratio e estado fisico dos botoes sao validados antes e durante a operacao.
- Stop, Dispose, excecao e cancelamento garantem release; falha de `UP` preserva operation e ownership para retry.

## UI final

- Sete paginas na ordem `General`, `Heal`, `Auto Fishing`, `Trainer`, `Tools`, `Debug`, `Hotkeys`.
- Exatamente um painel de conteudo permanece visivel.
- Heal apresenta prioridade, limiar de HP e mana de forma direta.
- General remove controles de modo minimizado e ultimo envio.
- Auto Fishing e Trainer usam apresentacao simplificada e compacta.
- Tools contem Push Loot; Hotkeys concentra binding, enable e status de registro.
- Rodape mostra a combinacao efetiva de Stop All, inicialmente `Shift+F12`.

## Icon art v2

- Os sete icones usam pixel-art procedural autoral, sem assets proprietarios.
- A versao v2 refina silhueta, contraste, paleta, fundos individuais e leitura no rail de `46 px`.
- O gate semantico publica `NavArtVersion=2`.

## Resultado

- Build concluido sem warnings.
- Suite completa de smokes concluida em verde.
- Implementacao convergiu para os requisitos do decision gate de discovery.
