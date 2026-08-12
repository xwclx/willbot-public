# Learned Report - Tibia Theme UI

## Aprendizados

- O `TabControl` owner-draw reduzia o custo de mudanca, mas nao atingia a geometria nem a composicao do mockup. Tambem tornava menos diretos os testes sobre tamanho, ordem e estado da navegacao.
- A barra de botoes com paineis trouxe controle explicito da geometria e tornou estaveis as verificacoes de seis botoes quadrados, ordem, painel selecionado e exatamente um painel visivel.
- Metricas semanticas de layout sao mais robustas que testes acoplados ao tipo do controle. `NavCount`, `NavOrder`, `NavSquare`, `VisiblePanelCount`, dimensoes e estado inicial substituem `TabCount` e `ItemSize`.
- Um tema visual nao deve sobrescrever significado funcional. Vida, Mana, sucesso e alerta precisam manter cores semanticas mesmo quando pedra, madeira e dourado definem a identidade do shell.
- O review encontrou um latch incompleto de F12: KEY/SYSKEY, repeat e key-up precisam fazer parte do mesmo lifecycle para impedir disparos repetidos e permitir o proximo pressionamento.
- O review tambem confirmou que cleanup e parte do lifecycle, nao uma etapa opcional. Attach, Stop, Dispose e F12 nao podem liberar operation/lease ou trocar alvo enquanto a liberacao de input nao estiver confirmada.
- Quando o cleanup falha, preservar ownership e publicar estado critico e mais seguro que assumir sucesso; uma nova tentativa pode entao concluir a liberacao.
- A compactacao final mostrou que o shell permanece utilizavel com tamanho padrao de `720x620` e minimo de `680x620` quando a geometria e explicita: rail `56`, botoes `46` e `ContentWidth=608`.
- Navegar pelas seis paginas nos dois tamanhos e um gate direto para detectar clipping que metricas isoladas nao revelam.
- Pixel-art procedural original oferece identidade visual sem depender de assets externos: rosto amarelo, cruz vermelha, vara com anzol, espada com wand, canivete e bug vermelho.
- DPI-aware e nivel `asInvoker` devem ser propriedades verificaveis do artefato; o gate `DpiAwareManifest=True` evita depender apenas de configuracao presumida.

## Proximos itens

- Refinar as subabas de `Trainer`, que ainda usam o visual padrao do WinForms.
- Validar o layout manualmente em DPI fisico de 125% e 150%.
- Validar `Monk`, incluindo Stop/Retomar no sangue, contra o cliente e uma criatura reais.
- Definir e implementar as funcoes da area `Tools`, hoje placeholder.

## Fechamento

- Build e smoke verdes.
- Seis paginas sem clipping no padrao `720x620` e no minimo `680x620`.
- Revisao compacta final aprovada: `SHIP`.
