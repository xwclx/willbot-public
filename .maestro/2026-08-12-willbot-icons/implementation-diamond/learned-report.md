# Learned Report - Ícones de Navegação Embutidos (v14)

## Aprendizados

- Ter canal alpha no formato do PNG (5/7 em `Format32bppArgb`) não significa que o fundo é transparente: hotkeys e tools tinham alpha mas cantos opacos brancos; auto fishing e trainer nem sequer tinham canal alpha (`Format24bppRgb`). A decisão de aplicar matte deve ser feita por amostragem de pixels (cantos/bordas), não pelo `PixelFormat`.
- O matte `alpha = 255 - max(R,G,B)` funciona bem para fundo branco/neutro com anti-aliasing: preserva cores saturadas do ícone e produz bordas translúcidas sem halo. Restringir a pixels claros e quase neutros (`max≥200`, `delta≤40`) evita esvaziar o próprio desenho.
- Centralizar o pipeline em um script (`assets\build-icons.ps1`) idempotente e commitável (`assets\embedded`) dá origem única aos recursos; o `build.ps1` falha cedo se o asset estiver ausente, em vez de embutir ícone quebrado.
- Embutir com `csc /resource:` (sem `.csproj`/`.resx`) é simples e suficiente: `GetManifestResourceStream` + `new Bitmap(stream)` carrega cada PNG; o `NavIconCache` evita recarregar 7 bitmaps a cada `Paint`.
- Manter o fallback procedural (`DrawGlyphV2`) e o `ArtVersion` explícito garante que a UI nunca quebre se um recurso faltar ou não decodificar — o gate automático também ganha um contrato estável (validação de 7 recursos, 92x92 e transparência de borda no `MainFormSecuritySmoke`).
- Desenhar o PNG proporcionalmente (escala `min` + centralização) preserva a arte sem distorção em qualquer tamanho de botão; estados de UI (relevo, seleção, contorno verde Running/Armed e 4 cadeados âmbar Premium) continuam sendo pintados por cima, mantendo o contrato visual das versões anteriores.
- Captura automatizada de QA em vários tamanhos (330/320/600) + métricas de layout continua sendo a forma confiável de detectar clipping/overflow antes da inspeção visual humana (que permanece pendente em DPI 125/150%).

## Fechamento

- 7 PNGs processados por `assets\build-icons.ps1`, embutidos como `Willbot.Icons.*` e consumidos por `ClassicNavButton` (`ArtVersion=4`) via `NavIconCache`.
- `MainFormSecuritySmoke` verde validando recursos, 92x92 e transparência de borda; 18 smokes verdes.
- Screenshots de QA v14 em `assets\qa-v14\`.
- Decisão final: **SHIP**. Pendências não bloqueantes: revisão visual em DPI 125/150% e teste integrado no cliente DeusOld real.
