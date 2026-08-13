# Decision Gate - Integração KeyAuth (keyauth.cc)

## Decisão: GO

**Confiança: Alta.** O pedido explícito do usuário constitui aprovação humana para prosseguir com a direção documentada em `diverge-report.md` e baseada em `simulacao-integracao.md`. Este gate aprova o escopo e os critérios; nenhuma alteração de código é autorizada ou realizada nesta etapa documental.

## Escopo aprovado

1. **Modelo de planos:** default `Free` para `General`, `Debug`, `Hotkeys` e `STOP ALL`; chave válida desbloqueia `Premium` para `Heal`, `Auto Fishing`, `Trainer` e `Push Loot`.
2. **Sem bloqueio:** ativação e qualquer falha de licença nunca bloqueiam o uso do executável nem das funções `Free`.
3. **Cliente C# 5 / .NET 4 sem NuGet:** `HttpWebRequest` + `DataContractJsonSerializer`/`JavaScriptSerializer`, TLS 1.2 via cast condicional, chamadas de rede fora da thread de UI.
4. **API KeyAuth:** fluxo mínimo `init`, `license` (ativação) e `check` (verificação).
5. **HWID:** `SHA256(MachineGuid)`; idêntico entre ativação e verificação; falha de leitura falha de forma segura.
6. **Cache local:** `runtime\license.json` com chave, plano, HWID, expiração e último horário de verificação; escrita protegida contra corrupção parcial.
7. **Ativação modal:** sem bloqueio, cancelável, com mensagens claras para chave inválida/expirada/vinculada a outro HWID.
8. **Estados:** `NotActivated`, `Active`, `OfflineGrace`, `Expired`, com transições determinísticas.
9. **Anti-clock-rollback:** expiração contra horário do servidor; rollback local leva a `Expired` sem destruir a licença no servidor.
10. **Fallback/offline:** indisponibilidade do serviço não trava o programa; `OfflineGrace` mantém `Premium` dentro da janela; fora dela cai para `Free`.
11. **Credenciais:** `ownerid`/`app name` fora do código, em arquivo local ignorado pelo git; ausência do arquivo resulta em `NotActivated`/`Free` com mensagem clara; nenhum log expõe credenciais, chave ou HWID.

## Invariantes obrigatórios

- `Free` funciona sempre, em qualquer estado de licença e em qualquer falha (rede, serviço, cache, credenciais, rollback).
- `Premium` só é concedido com chave válida, HWID compatível e assinatura vigente (online ou em `OfflineGrace` dentro da janela).
- A ativação nunca bloqueia a inicialização nem o uso do executável; o modal é cancelável e independente do plano `Free`.
- A disponibilidade de cada função deriva exclusivamente do estado de licença efetivo.
- HWID é único e consistente: `SHA256(MachineGuid)`, usado igualmente em `license` e `check`.
- Cache nunca vale sozinho como prova de validade; somente viabiliza `OfflineGrace` dentro da janela.
- Rollback de relógio detectado resulta em `Expired`, nunca em validade estendida.
- Credenciais não residem no código nem no repositório; o arquivo local está fora do versionamento.
- Rede, serialização e IO nunca rodam na thread de UI; falha não congela a interface.
- Nenhum log contém credenciais, chave ativada ou HWID.

## Critérios de aceite

- Executar sem chave mantém `General`, `Debug`, `Hotkeys` e `STOP ALL` 100% funcionais, em qualquer estado de licença.
- Com chave válida ativa, `Heal`, `Auto Fishing`, `Trainer` e `Push Loot` ficam disponíveis; sem ela, permanecem indisponíveis.
- Ativação de chave válida via modal libera `Premium` sem reiniciar o executável e sem bloquear nenhuma função `Free`.
- Chave inválida, expirada ou vinculada a outro HWID produz mensagem clara no modal e o uso `Free` permanece intacto.
- O HWID gerado é `SHA256(MachineGuid)` e idêntico entre ativação e verificação.
- `runtime\license.json` persiste chave, plano, HWID, expiração e último horário de verificação; arquivo truncado/inválido não quebra a inicialização nem é tratado como licença válida.
- Com o serviço KeyAuth indisponível e cache válido, `Premium` permanece por `OfflineGrace` dentro da janela configurada.
- Fora da janela de `OfflineGrace` ou com assinatura vencida, o estado vira `Expired` e o plano cai para `Free`, sem travar o programa.
- Clock rollback detectado resulta em `Expired` local; verificação online posterior reavalia sem destruir a licença no servidor.
- Rede lenta ou serviço caído não congela a UI; há feedback de progresso/não-bloqueio.
- `ownerid` e `app name` não existem no código nem no repositório; sem o arquivo local, o cliente fica em `NotActivated`/`Free` com mensagem clara.
- Nenhum log contém credenciais, chave de licença ou HWID.

## Riscos aceitos com condição

- **Sem grace offline nativo:** aceito com janela de `OfflineGrace` própria, calibrada entre tolerância à rede e risco de abuso.
- **Rede lenta:** aceito com chamadas fora da thread de UI, timeouts controlados e feedback de progresso.
- **Chave vinculada a outro HWID:** aceito com mensagem clara e procedimento externo de reset pelo painel do vendedor; não há reativação automática em outro HWID.
- **Serviço KeyAuth caiu:** aceito com fallback por cache em `OfflineGrace` e reconciliação automática quando o serviço voltar.
- **Clock rollback:** aceito somente com detecção baseada em horário observado do servidor e falha segura para `Expired`.
- **Credenciais vazadas:** aceito como risco residual mitigado por arquivo ignorado pelo git; nunca embutidas no assembly.
- **TLS 1.2:** aceito sob cast condicional que respeita a capacidade da plataforma e falha com mensagem clara.
- **Corrupção do cache:** aceita com escrita atômica e tratamento determinístico de leitura inválida (reinicia como `NotActivated`, nunca como `Active`).

## Fora de escopo

- Bloquear o executável ou qualquer função `Free` por ausência de licença.
- Criar sistema próprio de licenciamento no lugar do KeyAuth.
- Dependências NuGet ou bibliotecas JSON externas no cliente C# 5/.NET 4.
- Embutir `ownerid`/`app name` (ou credenciais equivalentes) no código ou versionar o arquivo de credenciais.
- Implementar reativação automática em outro HWID ou bypass de vinculação de chave.
- Considerar cache como prova isolada de validade sem janela de `OfflineGrace`.
- Estender validade por manipulação do relógio local.
- Qualquer alteração de código nesta etapa.

## Aprovação do gate

**GO aprovado pelo pedido explícito do usuário.** Uma futura implementação está liberada estritamente dentro do escopo acima, com base em `simulacao-integracao.md` e `diverge-report.md`. O atendimento às invariantes e aos critérios de planos, sem-bloqueio, cliente, HWID, cache, estados, anti-clock-rollback, fallback e credenciais é obrigatório antes da conclusão.
