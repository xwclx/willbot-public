# Build Report - Ícones de Navegação Embutidos (v14)

## Origem dos assets

- Usuário enviou 7 PNGs novos em `assets\newlogos\`:
  `general.png`, `heal.png`, `auto fishing.png`, `trainer.png`, `tools.png`, `debug.png`, `hotkeys.png`.
- `logo barra de ferramenta.png` e `logo willbot.png` (marcas) também estão em `newlogos`, mas não fazem parte dos 7 ícones de navegação.

## Análise de formato

- **5 de 7** já possuem canal alpha (`Format32bppArgb`): general, heal, debug, hotkeys e tools.
- Mesmo com alpha, **hotkeys e tools também tinham fundo branco opaco** (cantos com `A=255` e RGB ≈ 255).
- **auto fishing e trainer** são `Format24bppRgb` (sem canal alpha) com fundo branco opaco — **idem**, também precisaram de matte.
- Resultado: 4 PNGs passaram por remoção de fundo (**auto fishing, hotkeys, tools, trainer**); 3 preservaram o alpha original (**general, heal, debug**).

## Pipeline `assets\build-icons.ps1`

- `Test-OpaqueWhiteBackground`: amostra 8 pontos (4 cantos + pontos médios das bordas); se ≥50% são opacos e quase brancos (`A=255` e `RGB≥245`), o ícone é classificado como fundo branco opaco.
- `Remove-WhiteMatte`: **matte `alpha = 255 - max(R,G,B)`** para pixels claros/neutros (`max≥200` e `delta≤40`), preservando cores saturadas do ícone e sem halo; normaliza para 32bpp ARGB.
- `Fit-IntoGrid`: grade **92x92** transparente, escala proporcional (`min scale`), **centralizado**, com `InterpolationMode.HighQualityBicubic`, `SmoothingMode.HighQuality`, `CompositingQuality.HighQuality` e `PixelOffsetMode.HighQuality`.
- Idempotente; saída commitável em `assets\embedded\*.png` (todos 92x92, `Format32bppArgb`, fundo transparente).

## Embedding no exe

- `build.ps1` falha o build se algum PNG de `assets\embedded` estiver ausente e embute via `csc /resource:<arquivo>,<nome>`.
- Nomes de recurso manifest: `Willbot.Icons.General`, `Willbot.Icons.Heal`, `Willbot.Icons.AutoFishing`, `Willbot.Icons.Trainer`, `Willbot.Icons.Tools`, `Willbot.Icons.Debug`, `Willbot.Icons.Hotkeys`.

## Runtime

- `NavIconCache` (singleton estático em `MainForm.cs`): carrega os 7 bitmaps uma única vez via `GetManifestResourceStream`; `DisposeAll` libera em `MainForm.Dispose`.
- `ClassicNavButton.ArtVersion=4`: `DrawGlyphOrIcon` desenha o PNG embutido **proporcionalmente** no tamanho lógico atual do botão (padding 3, centralizado, sem distorção); se o recurso faltar ou não decodificar, mantém o desenho procedural `DrawGlyphV2` para não quebrar a UI.
- Relevo, seleção, faixa selecionada, contorno verde de atividade e cadeado âmbar continuam desenhados sobre o ícone.
- **4 cadeados âmbar Premium mantidos** (Heal, Auto Fishing, Trainer, Tools) via `DrawLock`; contorno **green Running/Armed preservado** (`Running=83,191,91`, `Armed=116,157,91`).

## QA

- `MainFormSecuritySmoke` valida: 7 recursos presentes no manifest, decodificáveis, `92x92`, `Format32bppArgb`, transparência de borda (`borderOpaque<=1`; auto fishing/trainer exigem `==0`) e conteúdo central presente (`centerOpaque>32`).
- Screenshots e métricas de QA em `assets\qa-v14\` (330/320/600) com `metrics.txt`.

## Resultado

- Build oficial gerado com os 7 ícones embutidos: `build\UOPilotNew.exe`.
- Suite completa de smokes concluída em verde (18 smokes).
- Observação visual humana em DPI físico de 125% e 150% permanece pendente (não bloqueante).
