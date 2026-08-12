# Diverge Report - Tactile Controls e Runtime

## Objetivo

Consolidar a direção aprovada para controles táteis, simplificação da interface e ajustes de runtime e persistência. Este documento registra escopo, alternativas, invariantes, critérios e riscos; nenhuma alteração de código faz parte desta etapa.

## Pedido explícito do usuário

O usuário aprovou diretamente os seguintes requisitos:

- `General` terá quatro toggles independentes de `Start/Stop`, com aparência afundada quando ativos.
- `Heal` terá um master toggle com aparência afundada quando ativo, mantendo as regras editáveis quando estiver desligado.
- O intent de execução será preservado durante troca de target, mas `STOP ALL` sempre interromperá a execução.
- `Fishing` usará `CycleLimit = 0` como ilimitado e terá um único toggle `Pescar/Parar`; os comandos `Testar` e `Iniciar` serão removidos.
- `Push Loot` terá hold configurável entre `100` e `2000 ms` e retornará o cursor à origem com segurança somente após o `UP`.
- A captura de hotkeys começará ao clicar no campo, sem botões `Alterar` ou `Limpar`.
- `F12` sem modificadores será uma combinação permitida para `Stop All`.
- O footer e o status final serão removidos.
- Os sete ícones superiores serão restaurados com `40 px`, seleção neutra e atividade indicada em verde.
- A janela terá largura estreita por default, mas não terá largura máxima.
- `AlwaysOnTop` será configurável no menu e persistido.
- A persistência passará para o schema `v12`.

O pedido explícito constitui aprovação humana e fundamenta um gate `GO`.

## Direção de interação

### General

- As quatro instâncias terão controles independentes; iniciar ou parar uma não altera o intent das demais.
- Cada controle será um único toggle contextual, exibindo `Start` quando parado e `Stop` quando iniciado.
- O estado ativo terá aparência afundada, sem depender somente de cor para comunicar execução.
- Estado visual, intent configurado e estado real de runtime devem permanecer distinguíveis. Uma falha de início não pode deixar o toggle aparentando execução confirmada.

### Heal

- O master será um único toggle de liga/desliga e terá aparência afundada enquanto o runtime estiver ativo.
- Desligar o master impede disparos de Heal, mas não bloqueia nem apaga a edição das regras.
- A edição feita com Heal desligado deve ser validada e persistida normalmente, ficando pronta para o próximo início.
- Trocar target preserva o intent ativo para reconciliação no novo target; não representa um novo comando manual de start.
- `STOP ALL` prevalece sobre o intent preservado: interrompe Heal e impede reinício automático posterior causado pela troca ou reconciliação de target.

### Fishing

- `CycleLimit = 0` representa execução sem limite de ciclos; valores positivos representam limite finito.
- A ação operacional será um único toggle com labels contextuais `Pescar` e `Parar`.
- `Testar` e `Iniciar` deixam de existir como ações separadas.
- A aparência afundada comunica atividade confirmada, enquanto falha, parada ou conclusão por limite devem reconciliar o controle para o estado inativo.

### Push Loot

- O hold passa a ser configurável em milissegundos no intervalo inclusivo de `100` a `2000`.
- Valores carregados ou informados fora do intervalo devem ser rejeitados ou normalizados de forma determinística antes da execução e persistência.
- A posição física do cursor imediatamente antes do gesto será a origem de retorno.
- A sequência segura é `DOWN`, hold, movimento ao destino, `UP` confirmado e somente então tentativa de retorno à origem.
- O retorno não pode ocorrer antes do `UP`, nem ocultar uma liberação pendente. Se `UP` falhar, a prioridade é concluir ou repetir a liberação segura antes de movimentar o cursor.
- Cancelamento, `STOP ALL`, troca de target, perda de ownership ou erro durante o gesto devem convergir para `UP`; o retorno à origem ocorre somente após a liberação confirmada e quando ainda for seguro intervir no cursor.
- A aplicação deve evitar sobrescrever intervenção deliberada do usuário: mudança física de cursor, botão pressionado ou perda das guards invalida o retorno automático, sem invalidar a obrigação de `UP`.

### Hotkeys

- Clicar diretamente no campo inicia a captura; não haverá botões `Alterar` e `Limpar`.
- O campo deve comunicar de forma inequívoca quando está capturando, qual combinação está confirmada e quando uma tentativa falhou.
- A remoção dos botões não autoriza substituir o binding confirmado por entrada parcial, inválida ou conflitante.
- `F12` puro, sem `Shift`, `Ctrl` ou `Alt`, é uma combinação válida para `Stop All` e deve seguir as mesmas regras transacionais de validação, registro e persistência.
- A captura não pode consumir ou desarmar silenciosamente uma parada de emergência já ativa. A política para `F12` durante captura deve diferenciar edição de acionamento sem deixar `Stop All` indisponível por estado residual.
- O footer persistente e o bloco de status final serão removidos. Feedback necessário deve ficar junto ao campo ou à ação correspondente, sem recriar um rodapé equivalente.

### Navegação, ícones e janela

- Os sete destinos superiores retornam como ícones de `40 px`, mantendo a ordem funcional existente.
- Seleção usa tratamento neutro; verde fica reservado para indicar atividade real do módulo, não a página selecionada.
- Seleção e atividade são estados independentes e devem ser reconhecíveis também sem depender exclusivamente da cor.
- A janela abre estreita por default, preservando o caráter compacto, mas pode ser ampliada horizontalmente pelo usuário sem limite máximo imposto pela aplicação.
- O tamanho mínimo continua protegendo a usabilidade; remover o máximo não autoriza clipping, sobreposição ou expansão descontrolada dos controles.
- `AlwaysOnTop` será uma opção de menu, refletirá o estado efetivo da janela e persistirá entre reinícios.

## Direção de runtime

### Intent e attach em duas fases

- O intent representa o estado desejado pelo usuário e não deve ser confundido com a confirmação de que um worker está ativo.
- Durante troca de target, o intent dos módulos ativos é preservado enquanto a execução ligada ao target anterior é interrompida e limpa.
- O attach deve ocorrer em duas fases: primeiro convergir parada e cleanup do target anterior; depois validar e publicar o novo target antes de reconciliar o intent preservado.
- Falha na primeira fase não pode publicar o novo target. Falha na segunda fase não pode produzir execução parcial, input no target errado ou estado visual ativo fictício.
- Guards de HWND, PID, perfil e geração devem impedir que callbacks do target anterior produzam efeitos após a troca.
- `STOP ALL` possui precedência sobre attach, reconciliação e intent preservado. Ao ser acionado, deve limpar ou invalidar o intent de retomada aplicável e convergir todos os módulos para parada, inclusive em transição.

### Persistência v12

- O schema corrente passa de `v11` para `v12`.
- A migração deve preservar configurações válidas existentes e adicionar defaults seguros para os novos campos.
- `Push Loot HoldMs` deve migrar do comportamento anterior de `250 ms` e sempre terminar normalizado no intervalo `100..2000`.
- `Fishing CycleLimit` deve persistir `0` com semântica explícita de ilimitado.
- `AlwaysOnTop` deve possuir default seguro e determinístico para configurações antigas; na ausência de valor, inicia desligado.
- Bindings existentes permanecem preservados, incluindo `Shift+F12`; permitir `F12` puro não altera automaticamente a hotkey já configurada.
- Estados transitórios de runtime, captura, botão afundado e retorno pendente do cursor não são intent persistível.
- Migração e sanitização devem ser idempotentes e não podem habilitar módulos ou `AlwaysOnTop` acidentalmente.

## Alternativas consideradas

### Controles operacionais

- **Botões separados de iniciar e parar:** rejeitado para General, Heal e Fishing por duplicar ações mutuamente exclusivas e contrariar o pedido de toggles.
- **Toggle contextual com relevo afundado:** aprovado por concentrar comando e estado, desde que o visual represente runtime confirmado e não apenas intent.
- **Bloquear regras de Heal desligado:** rejeitado porque configuração e execução são responsabilidades separadas.

### Fishing

- **Valor especial negativo para ilimitado:** rejeitado; `0` foi definido explicitamente.
- **Manter `Testar`, `Iniciar` e `Parar`:** rejeitado por criar caminhos operacionais concorrentes.
- **Um toggle `Pescar/Parar`:** aprovado.

### Retorno do cursor

- **Retornar durante o drag:** rejeitado porque pode mover o cursor com botão ainda pressionado e produzir input indevido.
- **Retornar imediatamente após solicitar `UP`:** rejeitado porque solicitação não equivale a liberação confirmada.
- **Retornar após `UP` confirmado e guards de intervenção:** aprovado como caminho seguro.

### Hotkeys e navegação

- **Manter botões auxiliares de edição:** rejeitado; a captura começa pelo próprio campo.
- **Proibir teclas de função sem modificadores:** rejeitado para `Stop All`; `F12` puro é permitido.
- **Usar verde para seleção:** rejeitado porque conflita com a semântica de atividade.
- **Seleção neutra e atividade verde:** aprovado.

### Dimensionamento

- **Manter largura máxima fixa:** rejeitado porque impede expansão solicitada pelo usuário.
- **Default estreito sem máximo:** aprovado, mantendo mínimo e layout responsivo.

## Critérios de validação

- As quatro instâncias de General iniciam e param independentemente; cada toggle afunda somente após atividade confirmada e retorna ao estado correto em parada ou falha.
- O master de Heal liga e desliga a execução sem bloquear a edição das três regras quando off.
- Uma troca válida de target interrompe o runtime antigo, publica o novo target somente após cleanup e reconcilia o intent preservado sem input no HWND antigo.
- `STOP ALL`, inclusive durante attach, limpa o intent de retomada e impede reinício automático posterior.
- Fishing com `CycleLimit = 0` não para por contagem; com valor positivo, para exatamente ao atingir o limite.
- Fishing expõe somente o toggle `Pescar/Parar`; não existem ações `Testar` ou `Iniciar` remanescentes.
- O hold de Push Loot aceita e persiste os limites `100` e `2000`, rejeitando ou normalizando qualquer valor externo ao intervalo.
- Em sucesso, o cursor retorna à origem somente depois de `UP` confirmado. Em falha de `UP`, não retorna antes da liberação e mantém a recuperação pendente.
- Intervenção deliberada do usuário durante Push Loot cancela o retorno automático sem abandonar a garantia de liberação do botão.
- Clicar em cada campo de hotkey inicia captura e os botões `Alterar` e `Limpar` não existem.
- `F12` puro pode ser validado, registrado, persistido e executado como `Stop All`; conflitos externos ou internos preservam o binding anterior.
- Iniciar, cancelar, falhar ou concluir captura nunca deixa `Stop All` indisponível nem executa combinação parcial.
- Não existe footer persistente nem bloco de status final; erros e confirmações essenciais continuam observáveis no contexto da ação.
- Os sete ícones superiores medem `40 px`; seleção é neutra e atividade real é verde, inclusive quando o módulo ativo não está selecionado.
- A janela abre no default estreito, pode ser ampliada horizontalmente e não possui largura máxima imposta.
- Alterar `AlwaysOnTop` pelo menu atualiza imediatamente o estado efetivo e o mesmo valor é restaurado após reinício.
- Uma configuração `v11` migra uma única vez para `v12`, preserva bindings e settings válidos, adota `HoldMs = 250`, normaliza novos campos e mantém `AlwaysOnTop = false` quando ausente.

## Riscos

- **Intervenção no cursor:** devolver o cursor sem detectar movimento físico do usuário pode disputar controle, causar click em local inesperado ou mascarar a posição escolhida durante o drag.
- **UP pendente:** mover para a origem antes de confirmar a liberação pode transformar o retorno em continuação do drag. Retry, ownership e cleanup devem sobreviver a cancelamento e `STOP ALL`.
- **Attach em duas fases:** preservar intent enquanto target, perfil e geração mudam pode reativar cedo demais, enviar ao HWND antigo ou publicar um target sem cleanup concluído.
- **Conflito de F12:** outra aplicação pode reservar `F12`; a própria captura pode confundir atribuição e execução de `Stop All`. Falha de registro deve manter o binding anterior e continuar observável.
- **Semântica dos ícones:** seleção neutra e atividade verde podem ficar ambíguas se relevo, borda, contraste e nome acessível não diferenciarem foco, seleção, hover e runtime.
- **UIPI:** atividade verde ou toggle afundado não provam que input alcançou um cliente com maior integridade. Bloqueio por privilégio deve falhar com segurança, sem estado ativo fictício.
- **Controles afundados:** usar apenas relevo ou cor reduz acessibilidade e pode divergir do runtime durante falhas assíncronas.
- **Janela sem máximo:** layouts ancorados incorretamente podem criar espaços vazios excessivos, esticar campos inadequados ou deslocar ações para fora do fluxo esperado.
- **Migração v12:** interpretar estado transitório como configuração, alterar bindings existentes ou aplicar defaults habilitados pode provocar automação inesperada após reinício.
- **AlwaysOnTop:** persistência inconsistente entre menu, propriedade efetiva e arquivo pode fazer a janela iniciar acima das demais contra a intenção do usuário.

## Saída da divergência

A direção está definida e possui aprovação humana explícita. Os riscos de intervenção no cursor, attach em duas fases, conflito de `F12`, semântica dos ícones e UIPI não bloqueiam o avanço, mas seu tratamento e os critérios acima são obrigatórios para considerar uma futura implementação concluída.
