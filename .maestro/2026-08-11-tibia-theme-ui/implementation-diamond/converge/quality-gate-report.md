# Quality Gate Report - Tibia Theme UI

## Veredito: SHIP

- Build concluido sem warnings.
- `smoke.ps1` concluido 100% verde.
- Nenhum blocker funcional ou de seguranca permaneceu aberto.

## Metricas finais da UI

- `NavCount=6`.
- `NavOrder=General,Magias,Auto Fishing,Trainer,Tools,Debug`.
- `NavSquare=True`.
- `VisiblePanelCount=1`.
- `RailWidth=56`.
- `NavButtonSize=46`.
- `ContentWidth=608`.
- `MinSize=680x620`.
- `ActualSize=720x620`.
- `FooterF12=True`.
- `TrainerRunning=False`.
- `DpiAwareManifest=True`.
- As seis paginas foram validadas sem clipping no tamanho padrao e no minimo.

## Seguranca e lifecycle

- `F12` KEY validado na sequencia down, repeat, up e novo down: um disparo por pressionamento e rearme no up.
- `F12` SYSKEY, incluindo Alt+F12, validado na mesma sequencia down, repeat, up e novo down.
- Parser legado, install/uninstall do hook e fallback foram preservados.
- O attach executa cleanup conservador: somente troca alvo e perfil depois de todos os modulos confirmarem parada e liberacao.
- Em falha de cleanup, operation, lease e ownership permanecem publicados para retry; o sistema nao declara parada indevidamente.
- Auto Fishing, Trainer, Monk, Slime, General e Magias permanecem cobertos pelos gates de lifecycle e seguranca.

## Contraste e tema

- Texto claro sobre pedra/madeira escura permaneceu legivel na captura do smoke.
- Selecao dourada, hover e relevo diferenciam os estados de navegacao sem depender apenas de cor.
- Vida, Mana, sucesso e alerta mantiveram suas cores semanticas.
- O rodape de emergencia permaneceu visivel no tamanho minimo.
- A navegacao usa pixel-art procedural original: rosto amarelo, cruz vermelha, vara com anzol, espada com wand, canivete e bug vermelho.
- Nenhum asset externo e utilizado.

## Manifest

- Manifest embutido com nivel de execucao `asInvoker`.
- Aplicacao declarada DPI-aware; verificacao automatizada `DpiAwareManifest=True`.

## Riscos e validacoes manuais

- **Trainer:** as subabas ainda preservam o visual padrao do WinForms.
- **DPI fisico:** validar visualmente em Windows a 125% e 150%.
- **Monk real:** validar Stop/Retomar no sangue e selecao do alvo contra o cliente DeusOld real.
- **Tools:** permanece placeholder.
- Esses itens sao nao bloqueantes; build, smokes, manifest e metricas automatizadas estao verdes.
