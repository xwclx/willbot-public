# Decision Gate - Ícones de Navegação Embutidos (v14)

## Decisão: SHIP

Os ícones de navegação embutidos (v14) estão aprovados para a versão v1.0 do Willbot, substituindo o desenho procedural como arte primária dos 7 botões de navegação.

## Criterios atendidos

- 7 PNGs enviados pelo usuário em `assets\newlogos\` (general, heal, auto fishing, trainer, tools, debug, hotkeys).
- Análise de formato: 5/7 com canal alpha; hotkeys/tools também tinham fundo branco opaco apesar do alpha; auto fishing/trainer idem (24bpp sem alpha e com fundo branco). 4 ícones passaram por matte.
- `assets\build-icons.ps1` com matte `alpha=255-max(RGB)`, grade 92x92, proporcional e centralizado; saída commitável em `assets\embedded\`.
- Embutidos no exe via `csc /resource:` como `Willbot.Icons.*` (build falha se o PNG de `assets\embedded` faltar).
- `NavIconCache` singleton carrega os bitmaps uma única vez e libera em `MainForm.Dispose`; fallback procedural `DrawGlyphV2` mantém a UI se um recurso faltar.
- `ClassicNavButton.ArtVersion=4` desenha o recurso proporcionalmente, sem distorção.
- 4 cadeados âmbar Premium mantidos (Heal, Auto Fishing, Trainer, Tools) e contorno verde Running/Armed preservado.
- `MainFormSecuritySmoke` verde: valida 7 recursos, 92x92, `Format32bppArgb` e transparência de borda.
- Screenshots e métricas de QA em `assets\qa-v14\`.
- Build oficial e suite completa de smokes verdes (18 smokes).

## Aprovação

**SHIP.** Não há bloqueadores abertos neste escopo. Observação visual humana em DPI físico de 125% e 150% permanece como pendência manual não bloqueante; teste integrado no cliente DeusOld real segue pendente.
