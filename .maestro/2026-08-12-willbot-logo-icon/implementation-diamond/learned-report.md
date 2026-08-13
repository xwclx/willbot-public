# Learned Report - Logo do Header e Ícone da Janela/Executável (v15)

## Aprendizados

- Fundo **preto opaco** em PNG (`Format32bppArgb`) não é semântico: `logo willbot.png` (1536x1024) tinha alpha de 255 em todo o quadrado, então a transparência precisa ser derivada do conteúdo. O matte **por brilho** `alpha = max(R,G,B)` é ideal para conteúdo claro/dourado sobre preto: pixels escuros viram transparentes, o dourado claro mantém alpha alto e o anti-alias não gera halo.
- A amostra de conteúdo por pixels (`alpha > 24`) antes do crop dá o retângulo exato do desenho; combinar matte + crop + `Fit-ToCanvas` (escala `min`, centralizado, grade 96x64) produz um asset com altura lógica ~34 px e proporção 3:2 estável para o header.
- Para o ícone do executável, `new Icon(path)` e `new Icon(stream)` são os validadores confiáveis de um `.ico`; além deles, a leitura binária do header (`reserved==0`, `type==1`, `count`) prova a estrutura multi-resolução. Gravar entradas **PNG** (incluindo 256 como `WidthByte=0`) é o formato moderno que `csc /win32icon:` aceita bem.
- Embutir o `.ico` também como recurso manifest (`Willbot.Icons.AppIcon`) permite reutilizar a **mesma arte** para o ícone da janela (`Form.Icon = new Icon(stream)`) sem duplicar arquivos; guardar o `Icon` em campo e fazer `Dispose` no `Dispose` do form evita handle vazado.
- A logo do header precisa ser desenhada **proporcionalmente** com escala `min` e centralização, nunca esticada; `HeaderLogoPanel` expõe `DrawnWidth` para o smoke provar que em 320 a logo (51x34) cabe na área útil sem estourar.
- O fallback textual (`"W"` + `"Willbot"`) e o padrão `LogoCache` (carregar uma vez, liberar no Dispose) seguem o mesmo contrato de resiliência dos ícones de navegação v14: a UI nunca quebra se o recurso faltar.
- A captura de QA por `DrawToBitmap` (helper em `Program.cs`, usada nas screenshots da página Debug) é um **artefato pré-existente** e não faz parte desta entrega; foi registrado apenas para não ser confundido com regressão.

## Fechamento

- `assets\build-appicon.ps1` processou `logo willbot.png` (matte preto por brilho + crop + grade 96x64) e `logo barra de ferramenta.png` (app.ico 16..256 multi-resolução em PNG), validando path, stream e header ICO.
- Embutidos como `Willbot.Icons.Logo` e `Willbot.Icons.AppIcon` (**9 recursos `Willbot.Icons.*`**) + `/win32icon:app.ico`; `HeaderLogoPanel` desenha a logo proporcional (51x34 em 320, fallback textual) e `Form.Icon` via `new Icon(stream)` com dispose.
- `MainFormSecuritySmoke` verde validando logo sem preto, ico multi-resolução e header em 320; suite completa verde.
- Screenshots de QA v15 em `assets\qa-v15\`.
- Decisão final: **SHIP**. Pendências não bloqueantes: revisão visual em DPI 125/150% e teste integrado no cliente DeusOld real.
