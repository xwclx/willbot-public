# Diverge Report - Integração KeyAuth (keyauth.cc)

## Objetivo

Consolidar a direção aprovada para integrar o KeyAuth (keyauth.cc) como sistema de chaves de assinatura mensal do Willbot. Este documento registra escopo, fluxo, alternativas, invariantes, estados, riscos e critérios; nenhuma alteração de código faz parte desta etapa.

Base de simulação: `simulacao-integracao.md` (documento existente da fase de simulação). Este diverge formaliza a direção aprovada a partir dela.

## Pedido explícito do usuário

O usuário aprovou diretamente os seguintes requisitos:

- Integrar KeyAuth (keyauth.cc) como sistema de chaves de assinatura mensal.
- O usuário pega uma chave e ativa sem bloqueio: a ativação nunca bloqueia o uso do executável.
- O plano default do executável continua `Free` para `General`, `Debug`, `Hotkeys` e `STOP ALL`.
- Uma chave válida desbloqueia o plano `Premium`, habilitando `Heal`, `Auto Fishing`, `Trainer` e `Push Loot`.

O pedido explícito constitui aprovação humana e fundamenta um gate `GO`.

## Direção da integração

### Modelo de planos e acesso

- O executável inicia sempre em `Free`: `General`, `Debug`, `Hotkeys` e `STOP ALL` funcionam sem nenhuma chave.
- Nenhum fluxo de licença bloqueia a inicialização ou o uso das funções `Free`.
- Com uma chave válida ativa, o plano efetivo é `Premium` e as funções `Heal`, `Auto Fishing`, `Trainer` e `Push Loot` ficam disponíveis.
- Sem chave ativa, as funções `Premium` não ficam disponíveis; a UI deve comunicar o estado de licença sem travar o programa.
- A disponibilidade de cada função é derivada exclusivamente do estado de licença efetivo; não existe outro canal de habilitação.

### Cliente KeyAuth (C# 5 / .NET 4, sem NuGet)

- O cliente será escrito em C# 5 e .NET Framework 4.x, sem dependências NuGet.
- Comunicação por `HttpWebRequest` com `ServicePointManager.SecurityProtocol` fixado via cast para `Tls12`, quando disponível na plataforma.
- Serialização JSON via `DataContractJsonSerializer` ou `JavaScriptSerializer` (ambos nativos do .NET 4), sem bibliotecas externas.
- Fluxo mínimo da API KeyAuth: `init` (sessão), `license` (ativação de chave) e `check` (verificação de licença).
- As chamadas de rede são feitas fora da thread de UI para não congelar a interface; o resultado retorna à UI para atualização de estado.

### HWID

- HWID = `SHA256` do `MachineGuid` (valor da chave de registro `HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography\MachineGuid`).
- O mesmo HWID é usado em `license` e `check`, de forma consistente entre ativação e verificação.
- Em caso de falha de leitura do `MachineGuid`, a ativação e a verificação falham de forma segura, sem tratar como licença válida.

### Cache local

- O resultado de licença é persistido em `runtime\license.json` junto ao executável.
- O cache guarda a chave ativada, o plano efetivo, o HWID que validou, a expiração da assinatura e o último horário de verificação online.
- O cache nunca é tratado como prova de validade sozinho; serve para inicialização imediata, comparação de expiração e modo offline.
- Gravação e leitura são protegidas contra corrupção parcial (escrita atômica/temporária + renomeação ou equivalente).

### Ativação

- A ativação ocorre por modal na interface, sem bloquear o uso do executável.
- O usuário informa a chave; o cliente chama `license` com a chave e o HWID.
- Chave válida e não vinculada: vincula ao HWID e libera `Premium` imediatamente.
- Chave inválida, expirada ou já vinculada a outro HWID: mensagem clara no modal, sem punir o uso `Free`.
- A ativação pode ser cancelada a qualquer momento; o cancelamento não altera o plano `Free`.

### Estados de licença

- `NotActivated`: sem chave ativa; plano `Free`.
- `Active`: chave válida com assinatura vigente; plano `Premium`.
- `OfflineGrace`: sem rede disponível, mas com cache válido e dentro da janela de tolerância; mantém `Premium` temporariamente.
- `Expired`: assinatura expirada (online ou por clock rollback detectado); retorna a `Free` e não permite uso `Premium` em cache.
- Transições são determinísticas: nenhum estado permite `Premium` sem chave válida, HWID compatível e assinatura vigente.
- A perda de validade nunca bloqueia `Free`; apenas revoga `Premium`.

### Anti-clock-rollback

- A expiração é computada contra o horário do servidor KeyAuth quando disponível.
- O cache local registra a data/hora do sistema observada nas verificações.
- Se o relógio local retroceder abaixo do último horário observado de forma incompatível com a expiração, o estado passa para `Expired` (sem tratar como `Premium`).
- O rollback detectado não destrói a licença no servidor; apenas impede validade local indevida e é reavaliado na próxima verificação online bem-sucedida.

### Fallback e offline

- Falha de rede, timeout ou indisponibilidade do serviço KeyAuth não bloqueia o executável.
- Com cache válido e dentro da janela de tolerância configurada, o plano `Premium` permanece por `OfflineGrace`.
- Excedida a janela sem confirmação online, o estado migra para `Expired` e o plano cai para `Free`.
- A verificação online é repetida em intervalos controlados; quando o serviço volta, o estado é reconciliado com o servidor.

### Credenciais

- `ownerid` e `app name` (nome da aplicação no KeyAuth) NÃO ficam embutidos no código.
- Ficam em um arquivo local de configuração ignorado pelo `.gitignore` (ex.: `keyauth.credentials.json` ou similar), fora do repositório.
- Na ausência do arquivo, o cliente não pode ativar/verificar; o executável continua `Free` e a UI explica a pendência de configuração.
- Nenhuma credencial, chave ativada ou HWID é registrada em log; logs não expõem segredos.

## Alternativas consideradas

- **Sistema próprio de licença:** rejeitado; o usuário definiu KeyAuth como a plataforma.
- **Cliente via NuGet/Newtonsoft.Json:** rejeitado por dependência externa; usa-se somente `HttpWebRequest` + serializador nativo do .NET 4.
- **Bloquear o executável até ativação:** rejeitado; ativação sem bloqueio é requisito explícito.
- **HWID por `Environment.MachineName` ou volume serial:** rejeitado; `SHA256(MachineGuid)` foi definido como fonte.
- **Sem cache local:** rejeitado; o cache com `OfflineGrace` é necessário para tolerância a rede lenta/caída.
- **Credenciais no código/assembly:** rejeitado; ficam em arquivo local ignorado pelo git.
- **DataContractJsonSerializer vs JavaScriptSerializer:** ambos nativos são aceitos; a escolha final fica pela conveniência de parse com o schema de resposta do KeyAuth, sem dependência externa.

## Critérios de validação

- Executar sem chave mantém `Free` com `General`, `Debug`, `Hotkeys` e `STOP ALL` integralmente funcionais.
- As funções `Heal`, `Auto Fishing`, `Trainer` e `Push Loot` ficam disponíveis somente quando o estado efetivo é `Active` ou `OfflineGrace` dentro da janela.
- Ativar uma chave válida em modal libera `Premium` sem reiniciar e sem bloquear o executável.
- Chave inválida, expirada ou vinculada a outro HWID apresenta mensagem no modal e o uso `Free` permanece intacto.
- HWID gerado é `SHA256(MachineGuid)` e idêntico entre ativação e verificação.
- `runtime\license.json` persiste chave, plano, HWID, expiração e último horário de verificação; corrupção parcial não quebra a inicialização.
- Estado `OfflineGrace` mantém `Premium` dentro da janela configurada com o serviço indisponível.
- Expirada a janela ou vencida a assinatura, o estado vira `Expired` e o plano cai para `Free`, sem bloquear o executável.
- Clock rollback detectado resulta em `Expired` local; a próxima verificação online bem-sucedida reavalia sem destruir a licença no servidor.
- Rede lenta ou serviço caído não congela a UI e não bloqueia o uso `Free`.
- `ownerid`/`app name` estão fora do código e fora do repositório; sem o arquivo, o cliente fica em `NotActivated`/`Free` com mensagem clara.
- Nenhum log contém credenciais, chave de licença ou HWID.

## Riscos

- **Sem grace offline nativo:** KeyAuth não oferece graça offline nativa; a janela de `OfflineGrace` é nossa. Janela muito curta frustra usuários com rede instável; muito longa abre espaço para uso indevido pós-cancelamento.
- **Rede lenta:** timeout e latência altos podem parecer "travamento" se a verificação rodar em thread de UI; feedback de progresso e não-bloqueio são obrigatórios.
- **Chave já vinculada a outro HWID:** o KeyAuth rejeita a reativação em outro HWID; a mensagem deve ser clara e a troca de máquina precisa de procedimento externo (ex.: reset pelo painel do vendedor).
- **Serviço KeyAuth caiu:** indisponibilidade do serviço derruba ativação e verificação; sem cache, todos os usuários cairiam para `Free` ou teriam `Premium` negado; o fallback precisa coexistir com anti-abuso.
- **Clock rollback:** usuário pode recuar o relógio para "esticar" a assinatura; detecção depende de heurística baseada em horário observado e deve falhar de forma segura.
- **Corrupção do cache:** `license.json` truncado ou inválido não pode ser interpretado como licença válida nem travar a inicialização.
- **Credenciais vazadas:** embutir `ownerid`/`app name` no assembly facilita clonagem do cliente; o arquivo ignorado reduz, mas não elimina, extração em runtime.
- **TLS 1.2:** plataformas antigas podem não habilitar TLS 1.2 por default; o cast explícito precisa respeitar a capacidade da plataforma e falhar com mensagem clara.
- **Relação com funções `Free`:** nenhuma lógica de licença pode desabilitar `General`, `Debug`, `Hotkeys` ou `STOP ALL`, inclusive em estados de erro.

## Saída da divergência

A direção está definida e possui aprovação humana explícita. Os riscos de grace offline, rede, re-vinculação de HWID, indisponibilidade do serviço e clock rollback não bloqueiam o avanço, mas seu tratamento e os critérios acima são obrigatórios para considerar uma futura implementação concluída.
