# Plano do Site — Willbot

> Data: 2026-08-12 · Objetivo: venda por assinatura mensal · Público: jogadores DeusOld (PT-BR)
> Decisões do usuário: modelo FREE (General+Debug+STOP ALL/Hotkeys) / Premium (Heal, Auto Fishing, Trainer, Push Loot); certificado digital adiado; site pode ter custos iniciais.

## 1. Nome e domínio

- Nome do produto: **Willbot**
- Domínio recomendado: `willbot.com.br` (~R$ 40/ano no RegistroBR). Alternativas: `willbot.app` (mais caro), `willbot.online`.
- E-mail profissional: `contato@willbot.com.br`.

## 2. Página única (landing) — seções

Recomendo começar com **um site de página única**, limpo e profissional. Seções na ordem:

1. **Topo (Hero)** — nome Willbot, slogan, e os 3 benefícios em destaque.
2. **O que é / Funciona com** — "Automação leve para DeusOld", requisitos (Windows, .NET).
3. **Preços** — tabela FREE vs Premium (mensal).
4. **Como instalar** — 3 passos simples (baixar, ativar, jogar).
5. **FAQ** — perguntas mais comuns (é seguro? bloqueia? como renova?).
6. **Suporte** — Discord/WhatsApp e botão "Comprar".
7. **Rodapé** — versão do app, direitos, contato.

## 3. Preço sugerido (para você calibrar)

| Plano | Conteúdo | Preço sugerido |
|---|---|---|
| FREE | General, Debug, F12/STOP ALL, Hotkeys | R$ 0 |
| Premium Mensal | Tudo: Heal, Auto Fishing, Trainer, Push Loot | R$ 19,90–29,90/mês |
| Premium Trimestral (opcional) | Mesmo do mensal | R$ 49,90–69,90 (2 meses de graça) |

> Comece pelo **mensal simples**. Trimestral/anual dá para adicionar depois no KeyAuth e no site.

## 4. Fluxo de compra (resumo para o site)

1. Cliente clica em **Comprar** → link Pix (Mercado Pago) ou botão da loja.
2. Pago → você gera chave de assinatura (KeyAuth, 30 dias) e envia (e-mail/Discord).
3. Cliente ativa no Willbot com a chave.
4. Renovação: link novo todo mês (manual no começo).

> Nada disso exige o site funcionando para o bot rodar — o site é a vitrine + ponto de pagamento.

## 5. Opções técnicas (para você escolher)

| Opção | Custo | Esforço | Quando usar |
|---|---|---|---|
| **A) WordPress + tema loja** | hospedagem ~R$ 15–30/mês | médio | Mais flexível, plugins de loja |
| **B) Carrd / plataforma simples** | ~R$ 20–50/mês | baixo | Mais rápido, bonito, fácil |
| **C) Site estático + link Pix** | domínio + hospedagem estática ~R$ 10/mês | médio | Mais barato, página única |

**Recomendação inicial:** **B (Carrd ou similar)** — rápido, bonito e com botão de compra/Pix. Migrar para WordPress depois se crescer.

## 6. Textos prontos (rascunho PT-BR)

**Hero:** "Willbot — automação leve e segura para DeusOld."
**Subtítulo:** "Pesque, treine, cure e organize seu loot com um clique. Grátis para começar."
**Destaques:** "Leve e discreto", "Fácil de configurar", "Suporte ativo".

**Tabela FREE vs Premium:**
- FREE: General (macros), Debug, Hotkeys, STOP ALL.
- Premium: + Heal automático, Auto Fishing por quantidade, Trainer (Slime/Monk/Munição), Push Loot.

**CTA:** "Baixar grátis" e "Assinar por R$ 29,90/mês".

**FAQ (rascunho):**
1. "O Willbot é banível?" → "Use com responsabilidade, de acordo com as regras do servidor."
2. "Funciona minimizado?" → "O General funciona com o jogo aberto ou minimizado."
3. "Como renova?" → "Enviaremos um novo link Pix; sua assinatura é estendida em 30 dias."
4. "Posso usar em outro PC?" → "A assinatura é vinculada a um computador; contate o suporte para transferir."

## 7. Critérios de qualidade do site

- Responsivo (celular + PC).
- Carregar em menos de 3s.
- Botão de compra visível em todas as páginas.
- Termos simples: "Uso responsável" + "Sem garantias de não-banimento" (honestidade protege o vendedor).
- Contato claro para suporte.

## 8. Fora do escopo agora

- Certificado digital (adiado por custo; adicionar após primeiro cliente).
- Loja com pagamento automático (depois, com Seller API KeyAuth + Mercado Pago).
- Painel do cliente (depois, com KeyAuth customer panel).
