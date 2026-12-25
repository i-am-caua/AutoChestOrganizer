# Organizador Automático de Baús (Auto Chest Organizer)

Cansado de arrumar baús na mão e andar de bancada em bancada no Terraria Mobile? O **Auto Chest Organizer v2.0.4** transforma a sua sala de baús em um sistema inteligente, seguro e adaptado automaticamente à quantidade de baús disponíveis — feito sob medida para **Bunny Loader (C# / blVersion 3)** no **Terraria Mobile 1.4.5**.

## Principais Recursos (v2.0.4)

- **Reorganização global inteligente da sala (`Sala` / `/org`):** junta todos os itens soltos dos baús gerenciados e da mochila (slots 10–49), mescla pilhas compatíveis (respeitando prefixo, `short.MaxValue` e hooks `CanStack`/`OnStack` de itens de mods), ordena os baús **fileira por fileira** (de cima para baixo, da esquerda para a direita) e se adapta automaticamente ao número de baús:
  - Com poucos baús (início do jogo), agrupa em famílias coerentes.
  - Com baús suficientes, dedica **1 baú por categoria**, abrindo um 2º baú (`Blocos 2`) apenas quando o 1º lota (40/40) e mantendo os baús extras limpos e vazios.
  - **Conservação garantida de 100% dos itens:** itens de baús sempre têm prioridade sobre a mochila e nunca são perdidos; se faltar espaço, o excedente fica seguro na mochila.
- **Moedas vão automaticamente para o Porquinho:** durante a organização automática (`Sala`, `Depositar`, depósito automático periódico e Quick Stack integrado), moedas não favoritadas da mochila (`10–49`) e dos slots de moedas (`50–53`) são enviadas automaticamente ao **Porquinho** próximo (ou Cofre Voador / Chester) com conversão `100 → 1` (Cobre → Prata → Ouro → Platina), sem nunca misturar moedas nos baús comuns e preservando os slots de munição (`54–57`).
- **16 categorias refinadas (+ Moedas):** `Armas`, `Ferramentas`, `Armaduras`, `Acessórios`, `Vaidade e Tintas`, `Munição e Explosivos`, `Poções e Comida`, `Montarias e Pets`, `Pesca`, `Minérios e Barras (+ Gemas)`, `Ervas e Sementes`, `Blocos e Paredes`, `Móveis e Estações`, `Troféus e Banners`, `Materiais (+ invocações)`, `Diversos` e `Moedas`.
- **Rastreio salvo no mundo (sem poluir nomes):** o mod salva no arquivo do mundo quais nomes foram gerados automaticamente. Se você renomear um baú manualmente (ex.: `"Meus Tesouros"`), ele fica protegido; se colocar uma tag (ex.: `"Poções"`), vira destino fixo da categoria. Baús automáticos esvaziados têm o nome limpo automaticamente, e baús com `#ignore` / `!trancar` / `#fixo` nunca são tocados.
- **Integração com o Quick Stack nativo:** o botão nativo de Quick Stack aos Baús Próximos pode executar a reorganização global inteligente (configurável em `ModConfig`, com fallback automático ao Quick Stack nativo quando apropriado).
- **Busca de itens (`/org buscar <nome>`):** busca parcial sem acento nos baús próximos, mostra quantidade, nome do baú e direção/distância no chat e destaca os baús encontrados no mapa por ~5 segundos.
- **Alcance estendido de craft:**
  - **Baús → Craft:** padrão `60` blocos (ajustável `40–150`), além dos `37,5` blocos nativos do Terraria 1.4.5, sem contagem duplicada, com atualização imediata de receitas e ignorando baús `#ignore`.
  - **Bancadas → Jogador:** padrão `25` blocos (ajustável `8–50`), reconhecendo Fornalha, Bigorna, Mesa de Alquimia, Caldeirão, Bancos/Tronos/Privadas, Cômodas/Mesa de Guerra, líquidos e estações de mods (inclusive equivalências transitivas).
- **Proteção total e suporte a Autopause:** hotbar (`0–9`), munição (`54–57`), itens favoritados (inclusive moedas favoritadas) na mochila **e dentro dos baús** ficam sempre nos mesmos slots; tudo funciona normalmente mesmo com Autopause ativado.
- **Extensão compacta no menu Ferramentas/Quick Stack:** apenas 3 botões (`Sala`, `Depositar`, `Organizar`) + `Ocultar`, oculta no inventário normal, livre de cliques fantasma, atualizada ao trocar o idioma do jogo e acompanhada de 3 botões nativos vinculáveis nos Controles Touch.

## Comandos (`/org`)

- `/org` ou `/org sala` — reorganiza toda a sala, guarda a mochila e nomeia baús
- `/org buscar <item>` — procura itens nos baús próximos e destaca no mapa por 5s
- `/org depositar` — guarda itens da mochila nos baús próximos sem reorganizar os baús
- `/org bau` — organiza o baú ou banco aberto
- `/org mochila` — organiza a mochila (slots 10–49)
- `/org consolidar` — junta pilhas divididas entre baús próximos e ordena tudo
- `/org nomear [forcar]` — nomeia baús próximos pelo conteúdo (`forcar` sobrescreve nomes manuais)
- `/org menu [mostrar|ocultar]` — mostra ou oculta a extensão no menu Ferramentas/Quick Stack
- `/org tags` — lista todas as tags de categoria aceitas no nome dos baús
- `/org ajuda` — mostra a lista de comandos

## Multiplayer

- No **singleplayer** e no **host**, todos os recursos funcionam em todos os baús próximos.
- Como **cliente multiplayer**, o mod organiza com segurança o baú aberto, seus bancos pessoais e sua mochila, ignorando baús fechados do servidor (incluindo no craft estendido e ao fechar baús).

---

## English Overview

Intelligent chest-room organizer for Terraria Mobile 1.4.5 via Bunny Loader (`blVersion: 3`): global cross-chest rebalancing across 16 refined categories (+ Coins) with strict 100% item conservation, world-saved auto-name tracking, spatial row-by-row layout, chest favorite pinning, full `ModItem` `CanStack`/`OnStack` compatibility, Autopause support, optional native Quick Stack integration, `/org find <item>` search with 5-second world highlights, safe extended crafting chest (`60` tiles default) and station (`25` tiles default) reach with zero double-counting, a ghost-click-free compact 3-button Tools/Quick Stack popup extension (`Room`, `Deposit`, `Sort` + `Hide`), native touch buttons, `ModConfig`, and `/org` commands.
