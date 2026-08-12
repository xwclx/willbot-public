# Diverge Report - Tibia Theme UI

## Resultado da divergencia

- Decision gate de origem: `discovery-diamond/decision-gate.md`.
- Decisao anterior: GO condicionado a aprovacao humana da Opcao B.
- Aprovacao registrada: **Opcao B - barra de botoes + paineis**.
- Estado resultante: **GO efetivo para a implementacao da Opcao B**. **[Confidence: High]**
- Escopo: alterar somente o shell e a navegacao principal; preservar automacoes, coordenadores, persistencia, selecao de alvo, leitura de barras e STOP ALL por `F12`. **[Confidence: High]**

## Opcoes avaliadas

### Opcao A - `TabControl` owner-draw

- Reaproveita diretamente o controle e a estrutura atuais.
- Tem menor custo imediato e risco de implementacao baixo.
- Mantem limitacoes de desenho, foco, hit testing e semantica das abas laterais.
- Entrega fidelidade apenas media ao mockup e torna menos direta a verificacao de seis botoes quadrados e do painel ativo.
- **Nao aprovada. [Confidence: High]**

### Opcao B - barra de botoes + paineis

- Substitui somente o `TabControl` principal por seis botoes de navegacao e um host de paineis.
- Oferece controle explicito de tamanho, relevo, estado selecionado, foco e ordem visual.
- Permite testar semanticamente a quantidade de botoes e a invariavel de um unico painel visivel.
- Entrega fidelidade alta ao mockup, com custo de migracao controlado porque o conteudo funcional existente pode ser hospedado nos novos paineis.
- **Escolha aprovada. [Confidence: High]**

## Arquitetura do shell

- Formulario raiz compacto, dimensionavel e funcional em `800x620` ou acima.
- Cabecalho: marca `Willbot`, com `W` dourado em fonte serifada disponivel e fallback seguro.
- Faixa operacional: leitura compacta `Vida <n>% | Mana <n>%` e seletor de anexo; anexar inicia deteccao e atualizacao das barras sem botoes redundantes.
- Corpo: duas colunas, com barra vertical fixa a esquerda e host de conteudo dimensionavel a direita.
- Barra lateral: exatamente seis botoes quadrados, com estado normal, hover, foco e selecionado distinguiveis sem depender apenas de cor.
- Host de conteudo: seis paineis sobrepostos na mesma area; uma unica rotina de selecao oculta todos e exibe somente o destino solicitado.
- Rodape persistente: indicacao `F12 = STOP ALL`, visivel independentemente do painel ativo.
- O `TabControl` interno do Trainer pode permanecer, pois nao faz parte da navegacao principal; isso reduz o alcance e o risco da mudanca.
- `Tools` sera um painel placeholder navegavel, sem funcionalidade nova nesta etapa. **[Confidence: High]**

## Ordem de navegacao

Ordem visual, logica e de foco, de cima para baixo:

1. `General`
2. `Magias`
3. `Auto Fishing`
4. `Trainer`
5. `Tools`
6. `Debug`

- `General` e o destino inicial.
- Clique, teclado e foco devem convergir para a mesma selecao.
- Depois da barra, a ordem de tabulacao segue para o conteudo do painel ativo e para os controles persistentes do shell.
- Paineis ocultos nao devem participar da tabulacao. **[Confidence: High]**

## Paleta e linguagem visual

- Pedra escura, fundo estrutural: `#302F2B`.
- Pedra media, superficies e paineis: `#4A4841`.
- Madeira escura, navegacao e molduras: `#513522`.
- Madeira clara, hover e realces: `#765036`.
- Dourado principal, marca e selecao: `#D4AF37`.
- Dourado sombreado, bordas em relevo: `#8F6B22`.
- Pergaminho claro, texto principal em superficies escuras: `#E6D7B5`.
- Vermelho de alerta: `#A43A32`; azul de Mana: `#356FA3`; verde de Vida/estado seguro: `#4F8A45`.
- Relevo obtido por bordas claras e escuras e cores solidas, sem copiar texturas, fontes, icones ou assets proprietarios. **[Confidence: Medium]**

## Riscos e mitigacoes

- **DPI:** medidas fixas podem cortar botoes, textos e rodape em escalas acima de 100%. Mitigar com `AutoScaleMode`, layouts dimensionaveis, margens consistentes e verificacao em 100%, 125% e 150%.
- **Fontes:** `Old English Text MT` ou outra fonte decorativa pode nao existir. Usar uma cadeia de fallback serifada e medir o titulo no tamanho minimo; uma fonte propria so entra depois, se licenciada e fornecida.
- **Emoji/icones:** glifos podem faltar, variar de estilo ou ser coloridos de forma inconsistente no .NET Framework/Windows. Manter rotulo textual sempre visivel e prever simbolo simples ou desenho proprio como fallback, sem assets proprietarios.
- **Um painel visivel:** eventos, estado inicial ou inclusao futura podem deixar zero ou varios paineis ativos. Centralizar a selecao e validar apos cada troca que exatamente um painel esta `Visible`.
- **Foco e acessibilidade:** paineis apenas ocultos visualmente podem reter foco. Ajustar foco ao botao selecionado ou ao primeiro controle valido do painel e excluir paineis ocultos da navegacao.
- **Regressao funcional:** mover controles pode desconectar handlers ou alterar campos inspecionados pelos smokes. Reutilizar os controles e builders existentes, sem reimplementar controllers ou caminhos de input.
- **Tamanho minimo:** o formulario atual e maior que o alvo do gate. Validar explicitamente `800x620` para evitar clipping, sobreposicao e perda do rodape. **[Confidence: High]**

## Estrategia de testes

- Atualizar o smoke de UI para abandonar metricas de `TabControl` principal e verificar exatamente seis botoes na ordem aprovada.
- Expor uma metrica semantica do shell com destino selecionado, ordem, quantidade de botoes, quantidade de paineis visiveis, bounds do conteudo e estado do Trainer.
- Testar o estado inicial: `General` selecionado, um painel visivel e automacoes desligadas.
- Acionar cada botao e verificar: destino correto, exatamente um painel visivel, estado selecionado unico e conteudo ocupando o host.
- Percorrer a navegacao por teclado e verificar ordem de foco, ativacao e ausencia de foco em paineis ocultos.
- Executar smoke visual com captura em `800x620` e nas escalas de DPI 100%, 125% e 150%; revisar clipping, fontes, emojis, contraste e rodape.
- Confirmar `Tools` como placeholder navegavel.
- Preservar e executar todos os smokes de seguranca e comportamento, em especial `MainFormSecuritySmoke`, `F12HookSmoke`, General, Fishing e Trainer.
- Executar `build.ps1` e depois `smoke.ps1`; aceite somente com build concluido e suite 100% verde.
- Fazer verificacao manual final de anexo automatico, atualizacao compacta de Vida/Mana e `F12` em todos os seis destinos. **[Confidence: High]**

## Dependencias e restricoes

- C# 5 e .NET Framework 4, compilados diretamente por `csc.exe`, sem `.csproj`.
- WinForms e `System.Drawing`; referencias existentes a `System.Windows.Forms.dll`, `System.Drawing.dll`, `System.Xml.dll` e `System.Core.dll`.
- Sem NuGet e sem novas dependencias externas para o shell.
- Fontes e glifos do Windows sao dependencias ambientais, portanto exigem fallback.
- Nenhum asset proprietario do Tibia sera copiado; eventual fonte ou icone futuro precisa de origem e licenca confirmadas.
- A implementacao depende da preservacao dos contratos atuais de `MainForm`, `AutomationCoordinator`, `SpellInputController`, controllers de General/Fishing/Trainer e infraestrutura global de `F12`.
- Os smokes existentes sao dependencias de aceite; as assercoes antigas sobre o `TabControl` principal devem ser substituidas, nao simplesmente removidas. **[Confidence: High]**

## Confianca

- **Confianca geral: High.** A escolha foi explicitamente aprovada, corresponde a recomendacao do decision gate e possui criterios mensuraveis. A principal incerteza restante e visual, concentrada em disponibilidade de fontes, renderizacao de emojis e comportamento em DPI elevado.
