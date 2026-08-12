# Decision Gate - Tibia Theme UI

## Decisao recomendada: GO condicionado

Prosseguir somente apos aprovacao humana explicita da **Opcao B: barra de botoes + paineis**. **[Confidence: High]**

## Problema e necessidade

- A GUI atual ainda parece um WinForms generico e nao reproduz o mockup. **[Confidence: High]**
- A interface precisa de um tema classico inspirado no Tibia, com composicao compacta, sem copiar assets proprietarios. **[Confidence: High]**

## Escopo aprovado para decisao

- Cabecalho `Willbot`.
- Faixa de `Vida`/`Mana` com anexo.
- Navegacao lateral com seis botoes quadrados: `General`, `Magias`, `Auto Fishing`, `Trainer`, `Tools` e `Debug`.
- Conteudo exibido a direita da navegacao.
- Rodape com indicacao de `F12`.
- Relevo e paleta inspirados em pedra, madeira e dourado.
- `Tools` presente como placeholder.
- Nenhum asset proprietario sera copiado. **[Confidence: High]**

## Opcoes avaliadas

### Opcao A - Refinar `TabControl` owner-draw

- Risco de implementacao baixo.
- Fidelidade visual media ao mockup.
- Preserva mais diretamente a estrutura atual, mas limita o controle semantico e visual da navegacao. **[Confidence: Medium]**

### Opcao B - Barra de botoes + paineis

- **Recomendada.**
- Fidelidade visual alta ao mockup.
- Permite navegacao quadrada explicita e testes semanticos sobre botoes e visibilidade dos paineis.
- Exige aprovacao humana antes da implementacao. **[Confidence: High]**

## Sucesso mensuravel

- Build e smokes permanecem verdes.
- Existem exatamente 6 botoes quadrados de navegacao.
- Exatamente 1 painel de conteudo fica visivel por vez.
- `F12` e as automacoes existentes permanecem intactos.
- O layout funciona no tamanho minimo de `800x620`, sem clipping.
- `Tools` aparece como placeholder navegavel. **[Confidence: High]**

## Perguntas resolvidas pelo usuario

- Direcao visual: tema classico inspirado no Tibia, compacto.
- Estrutura: cabecalho, faixa Vida/Mana com anexo, navegacao lateral, conteudo a direita e rodape F12.
- Destinos de navegacao: `General`, `Magias`, `Auto Fishing`, `Trainer`, `Tools` e `Debug`.
- Linguagem visual: relevo e paleta pedra-madeira-dourado.
- Restricao de propriedade intelectual: nao copiar assets proprietarios.
- Prioridade funcional: preservar `F12` e as automacoes. **[Confidence: High]**

## Pendencias

- Aprovacao humana explicita da Opcao B para converter a recomendacao em GO efetivo.
- Fonte propria e icones proprios podem ser definidos e adicionados posteriormente, sem bloquear esta decisao. **[Confidence: High]**
