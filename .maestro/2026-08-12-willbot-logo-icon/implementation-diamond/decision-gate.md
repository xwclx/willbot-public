# Decision Gate - Logo do Header e Ícone da Janela/Executável (v15)

## Decisão: SHIP

A marca do Willbot (logo dourado no header + ícone de janela/taskbar/executável) está aprovada para a versão v1.0, sobre o estado v14 de ícones de navegação embutidos.

## Criterios atendidos

- Usuário enviou `logo willbot.png` (**1536x1024**, fundo preto opaco, conteúdo dourado) e `logo barra de ferramenta.png` (**1254x1254**, já com alpha).
- `assets\build-appicon.ps1`: matte preto por brilho (`alpha=max(R,G,B)`, `max<16 → alpha=0`), crop do conteúdo, grade 96x64 `logo-willbot.png` (Format32bppArgb, cantos/bordas transparentes); gera `app.ico` multi-resolução **16..256 (7 tamanhos)**, todas as entradas em PNG, com validação por path, stream e header ICO.
- Embutidos no exe via `csc /resource:` como `Willbot.Icons.Logo` e `Willbot.Icons.AppIcon` (**9 recursos `Willbot.Icons.*`**); `app.ico` também via `/win32icon:app.ico` no `csc`. Build falha se o asset de `assets\embedded` faltar.
- `LogoCache` singleton carrega a logo uma única vez e libera em `MainForm.Dispose`; fallback textual preserva a UI.
- `HeaderLogoPanel` desenha a logo proporcionalmente, sem distorção (51x34 em 320, `TargetHeight=34`), sem estourar a área útil do header.
- `Form.Icon` via `new Icon(stream)` com dispose em `MainForm.Dispose`.
- `MainFormSecuritySmoke` verde: valida logo sem preto opaco nas bordas, conteúdo central, app.ico decodificável/multi-resolução/header ICO, `Form.Icon` e header em 320.
- Screenshots e métricas de QA em `assets\qa-v15\`.
- Artefato pré-existente `DrawToBitmap` (captura de QA na página Debug) não é regressão.
- Build oficial e suite completa de smokes verdes.

## Aprovação

**SHIP.** Não há bloqueadores abertos neste escopo. Observação visual humana em DPI físico de 125% e 150% permanece como pendência manual não bloqueante; teste integrado no cliente DeusOld real segue pendente.
