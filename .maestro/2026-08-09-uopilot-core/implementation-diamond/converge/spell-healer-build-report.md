# Build Report — Spell Healer MVP

## Entrega

- Aplicação independente WinForms em `uopilotnew`.
- Seleção explícita de DeusOld pela lista.
- Calibração manual de barras HP e MP por screenshot da área cliente.
- Leitura visual percentual com mediana de sete linhas.
- Exatamente três regras de Spell Healer: ativa, hotkey, HP/MP, limiar e cooldown.
- Monitoramento manual, Debug e persistência local.

## Segurança

- Sem monitoramento automático ao abrir.
- Sem leitura/envio para janela minimizada, inválida ou redimensionada.
- Hotkey só é enviada após confirmar foreground da janela-alvo.
- Uma regra por ciclo, em ordem de cima para baixo.
