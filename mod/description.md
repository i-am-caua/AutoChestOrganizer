# Organizador Automático de Baús (Auto Chest Organizer)

Cansado de perder tempo arrumando baús no Terraria Mobile? Este mod organiza seus baús, bancos pessoais (Cofrinho, Cofre, Forja do Defensor e Cofre do Vazio) e sua mochila automaticamente — feito sob medida para **Bunny Loader (C# / blVersion 3)**.

## Principais Recursos

- **Auto-ordenação ao abrir e fechar:** abre um baú bagunçado e ele já aparece em ordem (e se reorganiza ao fechar).
- **Nomeação automática inteligente:** dá nome aos baús sem nome conforme o conteúdo (ex.: `Minérios`, `Poções`, `Minérios e Blocos`, `Misto`), no idioma do jogo (PT-BR/EN), com limite de 29 caracteres. Atualiza apenas nomes gerados pelo mod e protege nomes personalizados e baús com `#ignore`.
- **Depósito Inteligente (inclusive em baús vazios):** envia itens soltos da mochila (slots 10–49) para os baús próximos certos, seguindo esta prioridade:
  1. **Tag no nome do baú** (ex.: `Minérios`, `Poções`, `Armas`, `Blocos`, `Potions`, `Ores` — aceita com ou sem acento e múltiplas categorias no mesmo nome, como `Minérios e Barras`).
  2. **Baú que já contém o mesmo item** (empilha primeiro nos stacks parciais).
  3. **Categoria dominante** do baú.
  4. **Baús vazios ou da mesma família** — mesmo no início do jogo com baús vazios e sem nome, agrupa itens por família (`Combate`, `Consumíveis`, `Minérios/Materiais`, `Blocos/Móveis`) e nunca polui baús com nome personalizado ou `#ignore`.
- **Botão `Sala` completo:** com um único toque, guarda os itens soltos da mochila nos baús próximos, consolida pilhas espalhadas, ordena e nomeia todos os baús automaticamente.
- **Proteção total dos seus itens:**
  - Nunca mexe na **barra rápida (hotbar)**, **moedas** nem **munição** ao organizar ou depositar.
  - Respeita **itens favoritados** (ficam exatamente no mesmo slot).
  - Respeita **prefixos**, **ModItems** (`GetItem`/`SetItem` preservando dados salvos) e limite `short.MaxValue` dos baús do mundo.
  - Renomeie qualquer baú com `#ignore` ou `!trancar` para que o mod nunca mexa nele.
- **Feito para Mobile:** extensão compacta acoplada ao menu nativo de **Ferramentas/Quick Stack** do inventário (fica 100% oculta até você abrir esse menu), com `Organizar`, `Depositar`, `Sala`, `Nomear` e botão `Ocultar`, além de 3 botões nativos vinculáveis nos Controles Touch.
- **Configuração completa (`ModConfig`):** altere modo de ordenação (`Categoria`, `Raridade`, `Valor`, `Nome`, `ID`), direção, auto-nomeação, auto-depósito periódico, raio, visibilidade da extensão e sons.

## Comandos (`/org`)

- `/org` ou `/org sala` — guarda a mochila nos baús próximos, consolida, ordena e nomeia tudo
- `/org bau` — organiza o baú ou banco aberto
- `/org mochila` — organiza a mochila (slots 10–49)
- `/org depositar` — depósito inteligente da mochila para os baús próximos (inclusive vazios)
- `/org consolidar` — junta pilhas divididas entre baús próximos e ordena tudo
- `/org nomear [forcar]` — nomeia baús próximos pelo conteúdo (`forcar` sobrescreve nomes manuais)
- `/org menu [mostrar|ocultar]` — mostra ou oculta a extensão no menu Ferramentas/Quick Stack
- `/org tags` — lista as tags de categoria aceitas no nome dos baús
- `/org ajuda` — mostra a lista de comandos

## Multiplayer

- No **singleplayer** e no **host**, todos os recursos funcionam em todos os baús próximos.
- Como **cliente multiplayer**, o mod organiza com segurança o baú aberto, seus bancos pessoais e sua mochila, ignorando baús fechados do servidor (pois o cliente não possui o conteúdo deles).

---

## English Overview

Automatically sorts, names, and organizes chests, personal banks (Piggy Bank, Safe, Defender's Forge, Void Vault), and player backpack slots (10–49) in Terraria Mobile via Bunny Loader (`blVersion: 3`). Includes auto-sort on open/close, automatic chest naming, smart deposit by chest name tags (EN & PT-BR), matching items, or dominant category, cross-chest stack consolidation, `#ignore` protection, favorite preservation, a compact extension docked to the native Tools/Quick Stack popup (with 1-tap Hide), native touch buttons, `ModConfig` settings, and `/org` chat commands.
