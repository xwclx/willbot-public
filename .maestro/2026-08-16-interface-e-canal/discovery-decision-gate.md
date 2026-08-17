# Decision Gate — Discovery Diamond

**Data:** 2026-08-16
**Título:** Melhorias de interface e canal de comunicação Willbot
**Status:** AGUARDANDO APROVAÇÃO DO USUÁRIO

## Features solicitadas

1. **Botão "Detectar"** pequeno ao lado da barra de Vida → chama `DetectBars()` (detecção automática das barras HP/MP). O método já existe no código; falta expor o botão na interface.

2. **Área de licença abaixo do STOP ALL** (faixa operacional, coluna direita):
   - **Versão FREE:** botão **BUY NOW** em retângulo azul (fonte branca) que abre `https://www.willbot.shop` + botão **ATIVAR** abaixo que abre o fluxo de ativação de chave (janela `ActivationForm` existente).
   - **Versão PREMIUM:** exibir a **data de expiração** da licença (campo `gate.ExpiryUtc` já disponível).

3. **Logo Willbot clicável** → abre `https://www.willbot.shop` (mesmo link do BUY NOW). O `HeaderLogoPanel` é um Panel; adiciono handler de clique + cursor de mão + tooltip.

4. **Mensagens do desenvolvedor** (menu de 3 pontos → item "Mensagens" já existe, hoje é placeholder "em projeto"):
   - **Solução confirmada com a API do KeyAuth:** o endpoint **Global Variable** (`type=var`) permite ao desenvolvedor criar uma variável global no painel KeyAuth e o app lê o valor em runtime. Ou seja: o dev edita a mensagem no painel e ela aparece no programa, sem recompilar. Isso é exatamente "um canal para falar com o cliente".
   - Alternativa rejeitada: chatroom (`type=chatget`) exige criar canal + sessão; mais complexo e desnecessário para aviso unidirecional.

## Arquitetura da implementação

```
MainForm.cs (UI)
├── Botão "Detectar" ao lado de HP (col 0, linha 0 da faixa operacional)
├── BUY NOW + ATIVAR OU expiry (col 1, linhas 1-3, abaixo do STOP ALL)
├── Logo clicável (HeaderLogoPanel.Click)
└── Item "Mensagens" do menu 3 pontos → abre janela com mensagem

LicenseClient.cs
└── FetchGlobalVariable(varId) → GET type=var (KeyAuth) → retorna texto

LicenseConfig.cs / build.ps1
└── Novo campo MessageVarId (lido de assets\keyauth.config.txt)

assets\keyauth.config.txt
└── Linha nova: MESSAGEVARID=<id da variável global no KeyAuth>
```

## Decisão pendente do usuário (2 pontos)

1. **COR do BUY NOW:** o pedido foi "azul da mesma cor de fundo da imagem de debug", mas o `debug.png` embutido é um ícone laranja/vermelho com fundo transparente — não há azul nele. **Qual azul usar?** Sugestões: azul da marca MP (143,184,255), azul call-to-action padrão (ex. 41,121,255 / rgb(41,121,255)), ou outro tom específico.
2. **COMPORTAMENTO das mensagens:** ao entrar no programa, a mensagem deve (a) abrir automaticamente uma janelinha, ou (b) apenas ficar disponível no menu de 3 pontos com indicador "nova mensagem"?

## Riscos

- Baixo: mudanças de UI em MainForm.cs (arquivo único grande) — cuidado com encoding (nunca editar via PowerShell).
- Médio: `MESSAGEVARID` exige que o dev crie a variável global no painel KeyAuth (senão o item "Mensagens" mostra "sem mensagem"). Documentarei o passo a passo.
- Blocker B3: novo exe não pode conter `--smoke-ui`.
