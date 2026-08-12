# Decision Gate - Tibia Theme UI

## Decisao: SHIP

O redesenho esta aprovado para entrega. A revisao compacta final da Opcao B, barra de botoes com paineis, atingiu os criterios funcionais, visuais automatizaveis e de seguranca definidos no discovery e no implementation diamond.

## Criterios atendidos

- Build sem warnings e smoke 100% verde.
- Rail de `56 px` e seis botoes de `46 px` na ordem `General`, `Magias`, `Auto Fishing`, `Trainer`, `Tools`, `Debug`.
- Exatamente um painel de conteudo visivel por vez.
- Layout padrao `720x620`, minimo e validado em `680x620`, com `ContentWidth=608` e rodape F12 visivel.
- As seis paginas foram navegadas nos dois tamanhos sem clipping.
- `Tools` disponivel como placeholder navegavel.
- Tema pedra, madeira e dourado aplicado sem assets externos.
- Pixel-art procedural original para os seis icones: rosto amarelo, cruz vermelha, vara com anzol, espada com wand, canivete e bug vermelho.
- Manifest DPI-aware com nivel de execucao `asInvoker`, confirmado por `DpiAwareManifest=True`.
- Contraste e cores semanticas preservados.
- Automacoes existentes e coordenacao global de modos preservadas.
- F12 global validado para KEY/SYSKEY com latch, repeat ignorado e rearme no key-up.
- Attach bloqueia troca de alvo quando o cleanup nao e confirmado e preserva o estado anterior.
- Estado inicial seguro, com `TrainerRunning=False`.

## Pendencias nao bloqueantes

- Subabas de `Trainer` ainda usam o visual padrao do WinForms.
- Fazer revisao visual manual em DPI fisico de 125% e 150%.
- Validar `Monk` Stop/Retomar no sangue contra criatura e cliente reais.
- Implementar o conteudo funcional de `Tools`, que permanece placeholder.
