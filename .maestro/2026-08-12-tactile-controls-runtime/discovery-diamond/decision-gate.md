# Decision Gate - Tactile Controls e Runtime

## Decisão: GO

**Confiança: Alta.** O pedido explícito do usuário constitui aprovação humana para prosseguir com a direção documentada. Este gate aprova o escopo e os critérios; nenhuma alteração de código é autorizada ou realizada nesta etapa documental.

## Escopo aprovado

1. **General:** quatro toggles `Start/Stop` independentes, com aparência afundada para atividade confirmada.
2. **Heal:** master toggle afundado quando ativo e regras permanentemente editáveis, inclusive com Heal off.
3. **Intent e target:** preservar intent durante troca de target mediante attach em duas fases; `STOP ALL` sempre prevalece, para tudo e impede retomada automática.
4. **Fishing:** `CycleLimit = 0` significa ilimitado; usar somente um toggle `Pescar/Parar` e remover `Testar` e `Iniciar`.
5. **Push Loot:** hold configurável no intervalo inclusivo `100..2000 ms` e retorno seguro do cursor à origem somente após `UP` confirmado.
6. **Hotkeys:** iniciar captura ao clicar no campo, remover `Alterar` e `Limpar` e permitir `F12` puro para `Stop All`.
7. **Feedback:** remover footer e bloco de status final, mantendo feedback essencial contextual.
8. **Navegação:** restaurar os sete ícones superiores com `40 px`, seleção neutra e atividade real em verde.
9. **Janela:** abrir estreita por default, sem largura máxima imposta.
10. **AlwaysOnTop:** disponibilizar no menu e persistir o estado confirmado.
11. **Persistência:** elevar o schema para `v12`, com migração idempotente e defaults seguros.

## Invariantes obrigatórios

- Cada toggle de General controla apenas sua própria instância.
- Aparência afundada e atividade verde representam runtime confirmado, não intent pendente nem sucesso presumido.
- Regras de Heal continuam editáveis e persistíveis enquanto o master está off.
- A troca de target não perde o intent, não envia input ao target anterior e não publica o novo target antes do cleanup requerido.
- `STOP ALL` possui precedência sobre workers, attach, captura, intent preservado, retomada e reconciliação.
- Após `STOP ALL`, nenhuma troca ou reconciliação de target pode reiniciar automaticamente um módulo parado pelo comando.
- Fishing interpreta somente `0` como ilimitado; limites positivos mantêm semântica finita.
- Não há caminhos alternativos `Testar` ou `Iniciar` para Fishing.
- Push Loot nunca move o cursor de retorno antes de `UP` confirmado.
- Falha ou cancelamento não libera ownership enquanto houver `UP` pendente; intervenção do usuário pode cancelar o retorno, mas não a obrigação de liberar o botão.
- Uma captura incompleta, inválida, conflitante ou cancelada não substitui o binding confirmado.
- Permitir `F12` puro não altera automaticamente bindings existentes nem ignora conflito de registro.
- A remoção do footer e do status final não remove feedback necessário de falha, captura ou estado.
- Verde é reservado à atividade; seleção, hover e foco possuem tratamento neutro distinguível.
- A ausência de largura máxima não remove o tamanho mínimo nem a obrigação de layout utilizável.
- O estado de `AlwaysOnTop` exibido no menu, aplicado à janela e persistido deve ser único e coerente.
- Schema `v12` não persiste estados transitórios de runtime, captura ou cleanup.

## Critérios de aceite

- As quatro instâncias de General podem formar qualquer combinação independente de started/stopped sem interferência cruzada.
- Os toggles reconciliam corretamente intent, início confirmado, falha, parada e conclusão, sem estado afundado fictício.
- Heal off aceita edição, validação e persistência de todas as regras sem executar disparos.
- Em troca de target, cleanup do anterior conclui antes da publicação e execução no novo; callbacks antigos são invalidados por geração.
- `STOP ALL` durante execução normal, attach ou Push Loot converge todos os módulos para parada e não permite retomada automática residual.
- Fishing com limite `0` continua além de qualquer contagem finita de teste; com limite positivo, encerra exatamente no valor configurado.
- A UI de Fishing contém um toggle `Pescar/Parar` e não contém `Testar` nem `Iniciar`.
- Push Loot aceita `100` e `2000 ms`, persiste o hold e trata valores fora do intervalo deterministicamente.
- O cursor retorna à origem após sucesso somente depois de `UP`; falha de liberação bloqueia o retorno e mantém retry seguro.
- Movimento deliberado ou botão físico do usuário impede retorno automático inseguro sem abandonar cleanup.
- Clicar no campo inicia captura; não existem botões `Alterar` ou `Limpar`.
- `F12` puro funciona como binding transacional de `Stop All` quando disponível; em conflito, o binding anterior permanece ativo e persistido.
- Captura, inclusive de `F12`, pode terminar, cancelar ou falhar sem deixar hook, modo de edição ou emergência em estado residual.
- Footer e status final foram removidos, com feedback contextual ainda acessível.
- Exatamente sete ícones superiores de `40 px` aparecem na ordem funcional, com seleção neutra e atividade verde independente da seleção.
- A janela abre estreita, respeita o mínimo e pode ser ampliada horizontalmente sem máximo da aplicação.
- O menu alterna `AlwaysOnTop`, reflete o estado efetivo e restaura o valor persistido após reinício.
- Migração de `v11` para `v12` preserva configurações válidas, mantém bindings existentes, define `Push Loot HoldMs = 250` quando ausente e `AlwaysOnTop = false` quando ausente.
- Carregar, sanitizar e salvar novamente uma configuração `v12` não altera seu significado nem habilita automação por efeito colateral.

## Riscos aceitos com condição

- **Intervenção no cursor:** aceita somente com captura da origem, `UP` confirmado antes do retorno e guards que cancelem o retorno quando houver intervenção física do usuário.
- **Attach em duas fases:** aceito somente com cleanup antes da publicação, guards de target/perfil/geração e precedência de `STOP ALL` sobre intent e reconciliação.
- **Conflito de F12:** aceito sob registro transacional, preservação do binding anterior e política de captura que não deixe a parada de emergência indisponível.
- **Semântica dos ícones:** aceita desde que seleção neutra, atividade verde, foco e hover sejam distinguíveis por mais de uma pista visual e por nomes acessíveis.
- **UIPI:** aceito como restrição da plataforma, desde que input bloqueado não seja reportado como atividade confirmada ou sucesso.
- **UP pendente:** aceito somente se cancelamento, erro, attach, `STOP ALL` e descarte preservarem ownership e retry até a liberação segura.
- **Schema v12:** aceito sob migração idempotente, defaults seguros e testes de round-trip de configurações antigas e atuais.

## Fora de escopo

- Manter botões separados de start e stop para General, Heal ou Fishing.
- Reintroduzir `Testar` ou `Iniciar` em Fishing por outro local da interface.
- Retornar o cursor antes da confirmação de `UP` ou disputar sua posição após intervenção deliberada do usuário.
- Usar botões `Alterar` ou `Limpar` para editar hotkeys.
- Forçar a migração de bindings existentes para `F12` puro.
- Usar verde como simples estado de seleção de página.
- Reintroduzir largura máxima da janela, footer persistente ou bloco de status final equivalente.
- Persistir estado transitório de execução como se fosse intent do usuário.
- Contornar UIPI ou proteções de integridade do Windows.
- Qualquer alteração de código nesta etapa.

## Aprovação do gate

**GO aprovado pelo pedido explícito do usuário.** Uma futura implementação está liberada estritamente dentro do escopo acima. O atendimento às invariantes e aos critérios de runtime, cursor, attach, hotkeys, UI, UIPI e schema `v12` é obrigatório antes da conclusão.
