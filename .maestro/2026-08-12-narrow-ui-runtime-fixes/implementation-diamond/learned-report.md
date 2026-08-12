# Learned Report - Narrow UI e Runtime Fixes

## Aprendizados

- O handle usado pelo receiver era o handle do `Form`, e nao um handle proprio do target. Separar o receiver evita que falhas parciais ou recriacoes do formulario deixem o manager sem recurso valido.
- O master de Heal atualizava estado, mas nao iniciava o runtime. A convergencia precisa reconciliar explicitamente o estado desejado com `Start` e parada reais.
- `RegisterHotKey` pode impedir que `KeyDown` chegue ao editor. O hook cobre o caminho global e o fallback local precisa obter os modifiers enquanto houver foco.
- A revisao encontrou lacunas nos modifiers da captura local e no comportamento de scroll. Esses pontos exigem verificacao explicita, alem da simples criacao dos controles.
- Em uma UI estreita, clipping zero nao basta: cada modulo com overflow precisa permitir que o usuario alcance o final do conteudo.

## Fechamento

- Persistencia final: schema v11, com Push Loot desabilitado por default.
- UI final: default `330x720`, minimo `320x560`, maximo `330` de largura e sete modulos em fluxo vertical.
- Metricas finais: `Content=304`, `Clipping=0`, `Overflow=7` e `EndReachable=7`.
- Smokes completos verdes.
- Decisao final: **SHIP**.
