# Build Report - Logo do Header e Ícone da Janela/Executável (v15)

## Origem dos assets

- Usuário enviou **`logo willbot.png`** em `assets\newlogos\`: **1536x1024**, `Format32bppArgb`, com **fundo preto opaco** e **conteúdo dourado** (sem canal alpha semântico — o fundo é preto sólido).
- Usuário enviou **`logo barra de ferramenta.png`** em `assets\newlogos\`: **1254x1254**, `Format32bppArgb`, já com **canal alpha** real (fundo transparente), usada como ícone do aplicativo.

## Pipeline `assets\build-appicon.ps1`

- **1) Logo do header** (`logo willbot.png` → `assets\embedded\logo-willbot.png`):
  - `Remove-BlackMatte`: **matte preto por brilho** com `alpha = max(R,G,B)` — pixels quase pretos (`max < 16`) viram totalmente transparentes, garantindo cantos/bordas sem fundo opaco; o dourado claro mantém alpha alto e o anti-alias não gera halo.
  - `Crop-ToContent`: recorta o retângulo de conteúdo detectado (pixels com `alpha > 24`).
  - `Fit-ToCanvas`: escala proporcional (`min scale`) em grade transparente **96x64** com área útil `88x58`, centralizado, `HighQualityBicubic` + `SmoothingMode/CompositingQuality/PixelOffsetMode` de alta qualidade.
  - Saída: `assets\embedded\logo-willbot.png` **96x64**, `Format32bppArgb`, cantos/bordas transparentes.
- **2) Ícone do aplicativo** (`logo barra de ferramenta.png` → `assets\embedded\app.ico`):
  - Escala proporcional (`max scale` + centralização) para **7 resoluções: 16, 24, 32, 48, 64, 128 e 256 px**, todas **32bpp ARGB** com **entradas em PNG** (256 codificada como `WidthByte=0` no header ICO).
  - Escreve header ICO válido (`reserved=0`, `type=1`, `count=7`) + diretório de entradas + blobs PNG.
  - Valida com `new Icon(path)`, `new Icon(stream)` e leitura binária do header (7 resoluções).
- Idempotente: reexecutar regrava os mesmos arquivos; saída commitável em `assets\embedded\`.

## Embedding no exe

- `build.ps1` falha o build se qualquer arquivo de `assets\embedded` faltar e embute via `csc /resource:<arquivo>,<nome>`:
  - **9 recursos** `Willbot.Icons.*`: 7 ícones de navegação (General, Heal, AutoFishing, Trainer, Tools, Debug, Hotkeys) + **`Willbot.Icons.Logo`** (logo do header) + **`Willbot.Icons.AppIcon`** (app.ico).
- `app.ico` também é passado ao `csc` como **`/win32icon:app.ico`** → vira o ícone do executável (`build\UOPilotNew.exe`).

## Runtime

- `LogoCache` (singleton estático em `MainForm.cs`): carrega `Willbot.Icons.Logo` uma única vez via `GetManifestResourceStream`; `DisposeAll` libera em `MainForm.Dispose`.
- `HeaderLogoPanel` (novo, colunas 0+1 do `headerGrid`): desenha a logo **proporcionalmente** (`scale = min(availW/96, availH/64)`, `TargetHeight=34`, padding 3, centralizado, sem distorção). Em largura **320** desenha **51x34** dentro da área útil; se o recurso faltar ou não decodificar, mantém o **fallback textual** (`"W"` + `"Willbot"`). Expõe `DrawnWidth`/`DrawnHeight` para validação.
- `ApplyAppIcon` (chamado após `Build`): carrega `Willbot.Icons.AppIcon` como `new Icon(stream)`, guarda em campo `appIcon` para manter o handle vivo e aplica em `Form.Icon` (janela/taskbar); o `Icon` é **disposed** em `MainForm.Dispose` (`if(appIcon!=null){appIcon.Dispose();}`). Falha mantém o default sem quebrar a UI.
- **Artefato pré-existente `DrawToBitmap`**: a página Debug/`Program.cs` usa `DrawToBitmap` para captura de screenshots de QA (helper `Capture`) — **não é regressão** desta entrega.

## QA

- `MainFormSecuritySmoke` valida (bloco v15): recursos `Willbot.Icons.Logo` e `Willbot.Icons.AppIcon` presentes no manifest; logo `Format32bppArgb`, grade `>= 96x64`, **bordas/cantos sem preto opaco** (`borderOpaque==0`) e conteúdo central presente; app.ico decodificável como `Icon`, header ICO válido (`reserved==0`, `type==1`) e **multi-resolução (`count>=4`)**; `Form.Icon` carregado; `HeaderLogoPanel` com `DrawnWidth>0` e `drawn<=headerLogo.Width` em 320 (não estoura).
- Screenshots e métricas de QA em `assets\qa-v15\` (330/320/600) com `metrics.txt`.

## Resultado

- Build oficial gerado com marca embutida: `build\UOPilotNew.exe`.
- Suite completa de smokes concluída em verde.
- Observação visual humana em DPI físico de 125% e 150% permanece pendente (não bloqueante).
