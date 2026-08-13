# Quality Gate Report - Logo do Header e Ícone da Janela/Executável (v15)

## Veredito: SHIP

- Build oficial gerado com a marca embutida: logo do header (`Willbot.Icons.Logo`) e ícone da janela/taskbar/executável (`Willbot.Icons.AppIcon` + `/win32icon:app.ico`).
- Suite completa de smokes verde, incluindo `MainFormSecuritySmoke` com o bloco v15 de validação da marca.
- Nenhum bloqueador de recurso, decodificação, layout ou ícone permaneceu aberto.

## Validação da marca embutida

- **9/9 recursos** `Willbot.Icons.*` presentes no manifest (7 navegação + Logo + AppIcon).
- **Logo**: `assets\embedded\logo-willbot.png` é `96x64`, `Format32bppArgb`, sem fundo preto opaco nas bordas/cantos (`borderOpaque==0`) e com conteúdo dourado central (critério `logoContent>32`).
- **app.ico**: decodifica via `new Icon(stream)` com `Width/Height > 0`; header ICO válido (`reserved==0`, `type==1`); **multi-resolução** com 7 tamanhos (16..256), todas as entradas em PNG.
- **Form.Icon**: carregado do recurso embutido via `new Icon(stream)` com dispose em `MainForm.Dispose`; janela/taskbar exibem o ícone.
- **HeaderLogoPanel**: desenha a logo proporcionalmente, sem distorção; em **320** desenha **51x34** e `DrawnWidth<=Width` do painel (não estoura); fallback textual preserva a UI se o recurso faltar.

## Métricas finais (UI v15)

- `DefaultSize=330x720`, `MinSize=320x560`, `MaxWidth=None`.
- `ContentWidth=304`.
- `InteractiveClipped=0`.
- `PagesWithoutClipping=7`, `EndReachablePages=7`.
- `HorizontalScroll=False`, `Footer=False`.
- `NavCount=7` e ordem `General,Heal,Auto Fishing,Trainer,Tools,Debug,Hotkeys`.
- `DpiAwareManifest=True`.

## Smokes verdes

- MainFormSecuritySmoke: v15 valida logo (sem preto opaco, conteúdo central, grade 96x64), app.ico (Icon decodificável + multi-resolução + header ICO), `Form.Icon` e área do header em 320; além do contrato UI v12, edição FREE/Premium, bloqueio de starts e STOP ALL.
- Demais smokes da suite (persistência v12, hotkeys, attach two-phase, Push Loot, Heal, Fishing, Trainer, Monk, Slime/Munição, edition gate, blockers de segurança/review, F12 hook, fallback local e captura de UI).

## Pendências não bloqueantes

- Observação visual humana em DPI físico de 125% e 150% pendente.
- Teste integrado no cliente DeusOld real pendente.

## Conclusão

O build oficial com a marca embutida (logo no header + ícone da janela/taskbar/executável), a validação automatizada no `MainFormSecuritySmoke`, os smokes verdes e as métricas de UI sustentam a decisão **SHIP** do estado v15 de logo e ícone.
