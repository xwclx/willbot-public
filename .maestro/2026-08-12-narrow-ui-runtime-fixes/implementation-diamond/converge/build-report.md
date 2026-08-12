# Build Report - Narrow UI e Runtime Fixes

## Entrega

- Persistencia atualizada para schema v11.
- `PushLootSettings.Enabled` e persistido e usa default seguro `false`.
- O master de Heal agora reconcilia o runtime e chama `Start` quando habilitado e ainda inativo.
- `GlobalHotkeyManager` usa um receiver com handle proprio, independente do handle do `Form` e recuperavel diante de falhas parciais.
- A captura usa hook no caminho principal e fallback local dos modifiers quando o hook nao esta disponivel.

## UI estreita

- Tamanho padrao: `330x720`.
- Tamanho minimo: `320x560`.
- Largura maxima: `330`.
- Um seletor substitui o rail e oferece acesso aos sete modulos.
- Os controles foram reorganizados em cards verticais.
- O conteudo usa scroll vertical e nao depende de scroll horizontal.

## Metricas

- `Content=304`.
- `Clipping=0`.
- `Overflow=7`.
- `EndReachable=7`.

## Resultado

- Build oficial concluido com sucesso.
- Suite completa de smokes concluida em verde.
- A implementacao convergiu para os criterios aprovados no discovery.
