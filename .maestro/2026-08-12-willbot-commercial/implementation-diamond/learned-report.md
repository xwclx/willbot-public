# Learned Report - Modelo FREE/Premium e Setup Git

## Aprendizados

- Um gate de licenca nao deve ser um flag espalhado pelo codigo. Centralizar em `IPlanProvider` + `EditionGate` permitiu bloquear UI e runtime pelo mesmo ponto e manteve o default seguro em Free.
- O provider e uma interface (seam) deliberada: a integracao futura de KeyAuth muda somente o provider, nao os guards nem a UI.
- `FakePlanProvider` testavel nao e flag de producao. Documentar essa distincao evita que o fake seja usado como chave de ativacao real.
- Manter STOP ALL/F12 obrigatorio e FREE protege a seguranca (emergencia) mesmo quando todos os recursos premium estao bloqueados; o mesmo vale para Pause.
- O aviso visual (barra + cadeado ambar) precisa vir acompanhado de estado textual (`AccessibleName`/tooltip) e de bloqueio efetivo no runtime; so pintar o botao nao impede a acao.
- Adicionar um modulo novo ao build exige incluir o arquivo no `build.ps1`; `PlanProvider.cs` foi adicionado a lista de fontes e aos smokes correspondentes.
- Iniciar o versionamento no meio de um projeto maduro exige .gitignore imediato: `build/`, `runtime/`, `assets/qa-*` e binarios sao gerados e nao devem entrar no historico.
- Arquivos orfaos binarios (`Native.dll`) podem permanecer versionados sem referencia no codigo; revisar o conteudo do repo ao criar o git evita lastro morto.

## Fechamento

- Modelo FREE/Premium implementado e shipado na versao v1.0.
- Git `2.55.0.3` em `main` com 3 commits e `.gitignore` cobrindo artefatos gerados.
- Build oficial e 18 smokes verdes.
- Plano do site salvo em `site-plan.md`.
- Decisao final: **SHIP**. Proximo passo: KeyAuth + plano de assinatura.
