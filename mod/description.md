# Organizador Automático de Baús (Auto Chest Organizer)

Cansado de arrumar baús na mão e andar de bancada em bancada no Terraria Mobile? O **Auto Chest Organizer v2.0.0** transforma a sua sala de baús em um sistema inteligente, adaptado automaticamente à quantidade de baús disponíveis — feito sob medida para **Bunny Loader (C# / blVersion 3)** no **Terraria Mobile 1.4.5**.

## Principais Recursos (v2.0.0)

- **Reorganização global inteligente da sala (`Sala` / `/org`):** junta todos os itens soltos dos baús gerenciados e da mochila (slots 10–49), mescla pilhas compatíveis (respeitando prefixo e `short.MaxValue`), ordena os baús **fileira por fileira** (de cima para baixo, da esquerda para a direita) e se adapta automaticamente ao número de baús:
  - Com poucos baús (início do jogo), agrupa em famílias coerentes.
  - Com baús suficientes, dedica **1 baú por categoria**, abrindo um 2º baú (`Blocos 2`) apenas quando o 1º lota (40/40) e mantendo os baús extras limpos e vazios.
  - Itens de baús sempre têm prioridade sobre a mochila: se faltar espaço, o excedente fica seguro na mochila.
- **16 categorias refinadas (+ Moedas):** `Armas`, `Ferramentas`, `Armaduras`, `Acessórios`, `Vaidade e Tintas`, `Munição e Explosivos`, `Poções e Comida`, `Montarias e Pets`, `Pesca`, `Minérios e Barras (+ Gemas)`, `Ervas e Sementes`, `Blocos e Paredes`, `Móveis e Estações`, `Troféus e Banners`, `Materiais (+ invocações)`, `Diversos` e `Moedas`.
- **Rastreio salvo no mundo (sem poluir nomes):** o mod salva no arquivo do mundo quais nomes foram gerados automaticamente. Se você renomear um baú manualmente (ex.: `"Meus Tesouros"`), ele fica protegido; se colocar uma tag (ex.: `"Poções"`), vira destino fixo da categoria. Baús com `#ignore` / `!trancar` / `#fixo` nunca são tocados.
- **Integração com o Quick Stack nativo:** o botão nativo de Quick Stack aos Baús Próximos pode executar a reorganização global inteligente (configurável em `ModConfig`).
- **Busca de itens (`/org buscar <nome>`):** busca parcial sem acento nos baús próximos, mostra quantidade, nome do baú e direção/distância no chat, e destaca os baús encontrados no mapa por ~5 segundos.
- **Alcance estendido de craft:**
  - **Baús → Craft:** padrão `60` blocos (ajustável `40–150`), além dos `37,5` blocos nativos do Terraria 1.4.5, sem contagem duplicada e ignorando baús `#ignore`.
  - **Bancadas → Jogador:** padrão `25` blocos (ajustável `8–50`), reconhecendo Fornalha, Bigorna, Mesa de Alquimia, líquidos e estações de mods.
- **Proteção total:** hotbar (`0–9`), moedas (`50–53`), munição (`54–57`), itens favoritados na mochila **e dentro dos baús** ficam sempre nos mesmos slots.
- **Extensão compacta no menu Ferramentas/Quick Stack:** apenas 3 botões (`Sala`, `Depositar`, `Organizar`) + `Ocultar`, oculta no inventário normal e acompanhada de 3 botões nativos vinculáveis nos Controles Touch.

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
- Como **cliente multiplayer**, o mod organiza com segurança o baú aberto, seus bancos pessoais e sua mochila, ignorando baús fechados do servidor.

---

## English Overview

Intelligent chest-room organizer for Terraria Mobile 1.4.5 via Bunny Loader (`blVersion: 3`): global cross-chest rebalancing across 16 refined categories (+ Coins), world-saved auto-name tracking, spatial row-by-row ordering, chest favorite pinning, optional native Quick Stack integration, `/org find <item>` search with 5-second world highlights, extended crafting chest (`60` tiles default) and station (`25` tiles default) reach with zero double-counting, a compact 3-button Tools/Quick Stack popup extension (`Room`, `Deposit`, `Sort` + `Hide`), native touch buttons, `ModConfig`, and `/org` commands.
