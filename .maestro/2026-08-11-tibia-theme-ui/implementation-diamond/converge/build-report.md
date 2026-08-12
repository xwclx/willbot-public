# Build Report - Tibia Theme UI

## Entrega

- O shell principal deixou de usar o `TabControl` owner-draw e passou a usar uma barra vertical de botoes com paineis de conteudo sobrepostos.
- A navegacao final possui, nesta ordem: `General`, `Magias`, `Auto Fishing`, `Trainer`, `Tools` e `Debug`.
- Uma rotina central de selecao mantem exatamente um painel visivel e preserva `General` como destino inicial.
- `Tools` foi entregue como placeholder navegavel, sem ampliar o escopo funcional.
- O conteudo existente de automacoes, perfis, leitura de barras e debug foi preservado nos novos paineis.
- A revisao compacta final validou as seis paginas sem clipping no tamanho padrao de `720x620` e no minimo de `680x620`.

## Arquivos da implementacao

- `src/MainForm.cs`: shell, barra de navegacao, paineis, faixa operacional, rodape, tema e attach conservador.
- `src/Native.cs`: tratamento seguro de input e eventos de teclado usados pelo `F12` global.
- `src/AutoFishingController.cs`: lifecycle e cleanup do Auto Fishing preservando ownership em falhas.
- `src/Program.cs`: suporte ao smoke de UI, metricas e captura do formulario.
- `smoke.ps1`: gate atualizado das metricas semanticas da nova navegacao.
- `tests/F12HookSmoke.cs`: sequencias KEY/SYSKEY, latch, repeat e rearme.
- `tests/MainFormSecuritySmoke.cs`: seis navegacoes, painel unico, integracao do `F12` e invariantes de seguranca.
- `tests/ReviewBlockersSmoke.cs`, `tests/SecurityBlockersSmoke.cs` e `tests/PersistenceSmoke.cs`: cobertura de lifecycle, cleanup, ownership e regressao dos controllers.

## Arquitetura final

- Cabecalho compacto com a marca `Willbot` e `W` dourado em fonte serifada com fallback.
- Faixa operacional com porcentagens de Vida/Mana e seletor `Listar e anexar`.
- Workspace em duas colunas: rail lateral de `56 px`, seis botoes de `46 px` e host de conteudo com `ContentWidth=608` no tamanho padrao.
- Paineis independentes para os seis destinos, com somente o painel selecionado visivel.
- Rodape persistente `F12 = STOP ALL` em todos os destinos.
- Tamanho padrao de `720x620`; minimo e menor tamanho validado de `680x620`.
- Manifest embutido DPI-aware com nivel de execucao `asInvoker`; gate confirmou `DpiAwareManifest=True`.

## Tema

- Linguagem visual inspirada no Tibia classico sem copiar assets proprietarios.
- Estrutura em pedra escura, navegacao e molduras em madeira, marca e selecao em dourado e texto claro sobre fundos escuros.
- Estados normal, hover e selecionado possuem relevo e contraste, sem depender somente de cor.
- Cores semanticas foram preservadas: Vida/estado seguro em verde, Mana em azul e alertas/estados criticos em vermelho.
- Os seis icones sao pixel-art procedural original: rosto amarelo, cruz vermelha, vara com anzol, espada com wand, canivete e bug vermelho.
- Nenhum asset externo e carregado ou distribuido pela interface.

## Verificacao final

- Build verde.
- `smoke.ps1` 100% verde.
- Seis paginas navegadas no tamanho padrao e no minimo, sem clipping.
- Resultado da revisao compacta final: `SHIP`.

## Correcoes de seguranca

- O latch de `F12` dispara uma vez por pressionamento, ignora repeat e rearma somente no key-up, tanto para KEY quanto SYSKEY.
- O attach para um novo alvo primeiro solicita a parada de todos os modulos; se qualquer cleanup nao for confirmado, a troca e abortada e alvo/perfil anteriores sao preservados.
- Falhas de cleanup mantem operation, lease e ownership para nova tentativa, em vez de publicar uma parada falsa.
- O Auto Fishing preserva o estado de cleanup pendente e permite retry por Stop/F12.
- O `MainForm` continua sem caminho direto por `Native.SendInput`; os coordenadores e controllers permanecem responsaveis pelo input.

## Pendencias nao bloqueantes

- Subabas de `Trainer` ainda usam o visual padrao do WinForms.
- Revisao visual manual em DPI fisico de 125% e 150%.
- Validacao de `Monk` contra criatura e cliente reais.
- `Tools` permanece placeholder.
