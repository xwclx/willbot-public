# Decision Gate — Trainer fase 1

## Decisão: GO

O usuário aprovou a primeira fase do Trainer.

## Escopo

- Manter a seleção de alvo apenas pelo fluxo explícito e remover a aba Teste de Pixel.
- Criar aba Trainer com Slime, Monk, Munição e Push Gold.
- Detectar cores/linhas da Battle List apenas para diagnóstico, sem ataque automático.
- Permitir selecionar origem e destino da munição e testar um único drag.
- Preparar seleções do Push Gold sem ativar procura/drag automático.
- F12 continua STOP ALL e deve liberar qualquer botão do mouse mantido durante drag.

## Fora desta fase

- Ataque automático de Slime/Monk.
- Parada do Monk por HP amarelo.
- Detecção e movimentação automática de gold.

## Critério de sucesso

GUI, persistência e diagnóstico funcionam; drag unitário é cancelável e nunca deixa o mouse pressionado.
