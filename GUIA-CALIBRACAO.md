# 🎮 Guia de Calibração — Willbot

> **Para novos clientes:** este guia mostra como configurar o Willbot no SEU
> computador em menos de 5 minutos. A calibração é feita **uma única vez** por
> máquina e fica salva no seu perfil.
>
> Toda seleção de ponto usa o cursor do mouse: **clique no lugar** e depois
> confirme. Para **cancelar** qualquer seleção: tecla **Esc** ou **F12**.

---

## Antes de começar

1. Abra o **DeusOld** (o jogo) **antes** de abrir o Willbot.
2. Abra o **Willbot** e faça login com sua key.
3. Deixe o jogo **em janela** (não em tela cheia) e **visível** (não minimizado).
4. O título da janela do jogo deve conter o nome do seu personagem,
   ex.: `DeusOLD - SeuNome`.

> 💡 Se a janela do jogo estiver minimizada ou oculta, o Willbot mostra
> "alvo inválido" nas seleções — é o comportamento de segurança correto.

---

## Passo 1 — Criar seu perfil

1. Na faixa superior do Willbot, selecione o **ComboBox de perfil**.
2. Digite um nome (ex.: `Meu Personagem`) e pressione **Enter**.
3. Quando o jogo estiver na frente e com seu personagem no título, o perfil
   **troca sozinho** conforme o personagem ativo.

> 📌 Cada perfil guarda os pontos calibrados **daquele personagem**. Se você
> joga com dois personagens, crie um perfil para cada.

---

## Passo 2 — Calibrar a barra de HP/MP (aba "Heal")

1. Vá na aba **Heal**.
2. Clique no jogo para deixá-lo em primeiro plano.
3. Clique em **"Detectar automaticamente"** (ou o botão equivalente de
   calibração).
   - O Willbot captura a tela e encontra as barras de vida/mana sozinho.
4. **Se a detecção automática falhar**, use o fallback manual:
   - Clique no botão de **calibração manual**.
   - **Arraste um retângulo** em volta da parte INTERNA da barra de HP (o
     preenchimento colorido, sem borda).
   - Repita para a barra de MP.
   - Clique em **"Salvar calibração"**.

> ⚠️ O retângulo deve ficar **dentro** da barra (só a faixa que muda de
> tamanho). Não incluir a borda preta.

---

## Passo 3 — Auto Fishing (aba "Auto Fishing")

Precisa de **2 pontos**:

1. **Selecionar ponto (Vara de pesca):**
   - Clique em **"Selecionar ponto"**.
   - Clique no jogo **em cima da vara de pesca**.
2. **Selecionar área (Água/Mar):**
   - Clique em **"Selecionar área"**.
   - **Arraste uma box** sobre a área de água/mar onde o peixe cai.
3. Ajuste (opcional):
   - **Atraso vara → água (ms):** quanto tempo a vara fica para "puxar".
   - **Intervalo entre ciclos (ms):** pausa entre tentativas.
   - **Pescar quantas vezes:** `0` = ilimitado.
4. Clique em **"Pescar"** para testar.

> 📌 Se aparecer *"aspect ratio do cliente difere da calibração"*, é porque a
> janela do jogo está numa proporção diferente da usada na calibração —
> simplesmente **selecione os pontos novamente** nesta janela atual.

---

## Passo 4 — Trainer (aba "Trainer")

O Trainer tem **3 modos** (abas internas): **Slime**, **Monk** e **Munição**.

### 4.1 Antes de tudo: a Battle List

- Clique em **"Selecionar Battle List"**.
- **Arraste uma box** em volta da região da Battle List (a lista de monstros
  no lado da tela).

### 4.2 Slime (clicar em mãe + ataque)

1. **"Selecionar mãe"** → clique no jogo na **Slime mãe**.
2. **"Selecionar ataque"** → clique no jogo no **ponto de ataque**.
3. **Botão:** escolha clique **esquerdo** ou **direito**.
4. Marque **"Ativar Slime"**.

### 4.3 Monk (puxar criatura pela Battle List)

1. Com a Battle List selecionada (passo 4.1):
   - Defina a **Linha** (ex.: `1` = primeira linha da Battle List).
   - Digite o **Alvo** (nome do monstro, ex.: `Dwarf`).
   - Clique em **"Capturar alvo"** e confirme.
2. Ajuste **Stop HP** (para de puxar quando o HP estiver abaixo) e
   **Resume HP** (retoma quando o HP subir).
3. Marque **"Ativar Monk"**.

### 4.4 Munição (arrastar munição do BP)

1. **"Selecionar origem"** → clique no jogo onde a munição está (BP).
2. **"Selecionar slot"** → clique no jogo no slot de destino.
3. Ajuste **Hold** (tempo de arrastar).
4. Use o botão de teste ou a hotkey para executar.

---

## Passo 5 — Push Loot (aba "Tools")

1. Marque **"Ativar Push Loot"**.
2. Clique em **"Selecionar destino"** → clique no jogo no local onde o loot
   deve ser empurrado.
3. Ajuste **Hold do mouse (ms)** se necessário.
4. Configure a **Hotkey**:
   - Clique no campo da hotkey.
   - Pressione a combinação desejada (ex.: `Ctrl + P`).
   - Esc cancela.

> 💡 O Push Loot usa a **posição atual do cursor** como origem: posicione o
> mouse em cima do item e acione a hotkey.

---

## Passo 6 — Hotkeys (aba "Hotkeys")

Ajuste os atalhos globais:

- **STOP ALL (padrão F12):** para TUDO imediatamente. **Não altere para
  algo que você possa esquecer** — é a sua trava de segurança.
- **Pause except heal:** pausa tudo, mas mantém o heal ativo.
- **Push Loot:** aciona o push loot.

---

## ❓ Problemas comuns e solução

| Problema | Causa provável | Solução |
|---|---|---|
| "Status: alvo inválido / zero input" | Jogo minimizado, fechado ou sem personagem no título | Deixe o jogo visível em janela; verifique o título `DeusOLD - Personagem` |
| "aspect ratio do cliente difere da calibração" | Janela do jogo mudou de proporção | Recalibre os pontos nesta janela atual |
| "selecione a Battle List antes de capturar" | Battle List não selecionada no Trainer | Faça o Passo 4.1 |
| "Detecção automática não aplicou alterações" | Tema/cor da barra incomum | Use a calibração manual (Passo 2) |
| Clicou no lugar errado no jogo | Perfil calibrado em outra janela | Recalibre no PC atual e confira a proporção da janela |
| Hotkey não responde | Hook global bloqueado (jogo em admin) | Rode o Willbot como Administrador |

---

## ✅ Checklist final

- [ ] Jogo aberto em janela, personagem no título
- [ ] Perfil criado e ativo
- [ ] Barra HP/MP calibrada (auto ou manual)
- [ ] Auto Fishing: vara + área selecionadas
- [ ] Trainer: Battle List + modo desejado calibrado
- [ ] Push Loot: destino + hotkey configurados
- [ ] STOP ALL (F12) funcionando

---

*Willbot — Precisa de ajuda? Chame o suporte com uma print da aba que está
apresentando o erro.*
