# Decision Gate — Monk Trainer

## Decisão: GO

## Regras aprovadas

- Usuário seleciona a região da Battle List.
- O alvo esperado é `Training Dummy` e deve ser validado visualmente.
- Sempre operar sobre a primeira linha válida.
- Borda vermelha significa alvo atacado; borda branca de hover é ignorada.
- Ao atingir HP mínimo configurado, enviar Escape e aguardar recuperação.
- Ao alcançar HP de retomada, atacar novamente a primeira linha.
- Após desconexão/relog, aguardar a Battle List reaparecer e retomar automaticamente.
- Nunca atacar linha que não corresponda ao padrão Training Dummy.

## Segurança

- Enable runtime inicia desligado.
- F12 interrompe tudo.
- Mudança/ambiguidade da primeira linha bloqueia cliques.
- Trainer é exclusivo de Magias e Auto Fishing.
