# Organizador Automático de Baús (Auto Chest Organizer)

Mod inteligente de organização de baús, bancos pessoais, mochila, busca de itens e alcance de craft para **Terraria Mobile** usando **Bunny Loader** (formato **v3 / C# .NET 10**).

## Requisitos

- **Terraria Mobile** instalado (compatível com a versão suportada pelo Bunny Loader — `1.4.5.8.6`).
- **Bunny Loader 0.5.14+** (pacote Android `com.bunnyloader.potatolabs`, que executa mods em C# no formato `blVersion: 3`).
  - *Nota:* versões antigas do Bunny Loader (`<= 0.4.0`) usavam JavaScript (`blVersion: 2`) e não carregam mods atuais em C#.

## Como instalar no celular

1. Baixe o arquivo [`dist/AutoChestOrganizer-2.0.2.bl`](dist/AutoChestOrganizer-2.0.2.bl) para o seu celular Android.
2. Abra o **Bunny Loader**.
3. Vá até a aba **Pacotes (Packages)** → toque em **Importar pacote (Import package)**.
4. Selecione `AutoChestOrganizer-2.0.2.bl` e ative o mod.
5. Inicie o Terraria pelo Bunny Loader.
   - Na **primeira vez**, o Bunny Loader compilará os arquivos `.cs` diretamente no celular usando Roslyn (leva alguns segundos apenas uma vez; depois o `.dll` fica em cache).

## O que o mod faz (v2.0.0)

- **Reorganização global inteligente da sala (`Sala` / `/org`):** junta todos os itens soltos dos baús gerenciados e da mochila (slots 10–49), mescla pilhas compatíveis (respeitando prefixo e `short.MaxValue`), ordena os baús **fileira por fileira** (de cima para baixo, da esquerda para a direita) e se adapta automaticamente ao número de baús:
  - Com poucos baús (início do jogo), agrupa em famílias coerentes (`Combate`, `Consumíveis`, `Minérios/Materiais`, `Construção/Decoração`, `Diversos`).
  - Com baús suficientes, dedica **1 baú por categoria**, abrindo um 2º baú (`Blocos 2`, `Blocks 2`, ...) apenas quando o 1º lota (40/40) e mantendo os baús extras limpos e vazios.
  - Itens de baús sempre têm prioridade sobre a mochila: se faltar espaço, o excedente fica seguro na mochila com aviso no chat.
- **16 categorias refinadas (+ Moedas):** `Armas`, `Ferramentas`, `Armaduras`, `Acessórios`, `Vaidade e Tintas`, `Munição e Explosivos`, `Poções e Comida`, `Montarias e Pets`, `Pesca`, `Minérios e Barras (+ Gemas)`, `Ervas e Sementes`, `Blocos e Paredes`, `Móveis e Estações`, `Troféus e Banners`, `Materiais (+ invocações)`, `Diversos` e `Moedas`.
- **Rastreio salvo no mundo (sem poluir nomes):** o mod salva no arquivo do mundo (`SaveWorldData`/`LoadWorldData`) quais nomes foram gerados automaticamente.
  - Baús sem nome ou ainda com o último nome automático participam livremente da reorganização.
  - Nomes manuais **com tag** (ex.: `"Poções"`) viram destino fixo da categoria.
  - Nomes manuais **sem tag** (ex.: `"Meus Tesouros"`) ficam protegidos.
  - Baús com `#ignore`, `!trancar` ou `#fixo` são 100% ignorados.
- **Integração ao Quick Stack nativo:** o botão nativo de Quick Stack aos Baús Próximos executa a reorganização global inteligente da sala (configurável via `EnhanceNativeQuickStack` e seguro via reflexão em tempo de execução).
- **Busca de itens (`/org buscar <nome>`):** busca parcial sem acento nos baús próximos, lista quantidade, nome do baú e direção/distância no chat e destaca os baús no mapa por ~5 segundos com partículas e texto flutuante.
- **Alcance estendido de craft (configurável separadamente):**
  - **Baús → Craft:** padrão **`60` blocos** (ajustável `40–150`), expandindo o limite nativo de `37,5` blocos do Terraria 1.4.5 sem contagem duplicada e ignorando baús `#ignore`.
  - **Bancadas → Jogador:** padrão **`25` blocos** (ajustável `8–50`), expandindo o alcance de Fornalha, Bigorna, Mesa de Alquimia, líquidos (água/mel/lava) e estações de mods.
- **Proteção total dos seus itens:** hotbar (`0–9`), moedas (`50–53`), munição (`54–57`), itens favoritados na mochila **e dentro dos baús** ficam exatamente nos mesmos slots.
- **Interface compacta para celular:**
  - Extensão acoplada ao menu nativo **Ferramentas/Quick Stack** (`186 × 90 px`) com apenas 3 botões (**`Sala`**, **`Depositar`**, **`Organizar`**) + **`Ocultar`**.
  - 3 botões nativos nos **Controles Touch** (`Organizar Baús`, `Depósito Inteligente`, `Ordenar Mochila`).
  - Configuração completa em `ModConfig`.

## Comandos (`/org`)

| Comando | Ação |
| --- | --- |
| `/org` ou `/org sala` | Reorganiza toda a sala (16 categorias), guarda a mochila e nomeia baús |
| `/org buscar <item>` | Procura itens nos baús próximos e destaca no mapa por ~5s |
| `/org depositar` | Guarda itens da mochila nos baús próximos sem reorganizar os baús |
| `/org bau` | Organiza o baú ou banco aberto |
| `/org mochila` | Organiza a mochila (slots 10–49) |
| `/org consolidar` | Consolida pilhas divididas entre baús próximos e ordena tudo |
| `/org nomear [forcar]` | Nomeia baús próximos pelo conteúdo (`forcar` sobrescreve nomes manuais) |
| `/org menu [mostrar\|ocultar]` | Mostra ou oculta a extensão no menu Ferramentas/Quick Stack |
| `/org tags` | Mostra todas as tags de categoria aceitas no nome do baú |
| `/org ajuda` | Exibe a lista de comandos |

## Tags de nome de baú (exemplos)

- `Armas` / `Weapons` / `Espadas` / `Arcos`
- `Ferramentas` / `Tools` / `Picaretas`
- `Armaduras` / `Armor`
- `Acessórios` / `Accessories`
- `Vaidade` / `Tintas` / `Vanity` / `Dyes`
- `Munição` / `Explosivos` / `Bombas` / `Ammo`
- `Poções` / `Comida` / `Potions` / `Food`
- `Montarias` / `Pets` / `Ganchos` / `Minecart`
- `Pesca` / `Iscas` / `Peixes` / `Caixotes` / `Fishing` / `Bait`
- `Minérios` / `Barras` / `Gemas` / `Ores` / `Bars` / `Gems`
- `Ervas` / `Sementes` / `Plantas` / `Herbs` / `Seeds`
- `Blocos` / `Paredes` / `Blocks` / `Walls`
- `Móveis` / `Estações` / `Bancadas` / `Tochas` / `Furniture`
- `Troféus` / `Banners` / `Estátuas` / `Quadros` / `Relíquias` / `Trophies`
- `Materiais` / `Drops` / `Almas` / `Materials`
- `Moedas` / `Coins` / `Tesouro`
- `Diversos` / `Outros` / `Misc`
- `#ignore` / `!trancar` / `#fixo` (ignora o baú)

## Multiplayer

- **Singleplayer e Host:** todos os recursos funcionam em todos os baús próximos.
- **Cliente multiplayer:** o mod organiza com segurança o baú aberto, seus bancos pessoais e sua mochila, ignorando baús fechados do servidor (pois o cliente não possui o conteúdo deles).

## Estrutura do projeto

- `mod/` — código-fonte exato do pacote `.bl` (formato 3)
- `tools/generate_icon.py` — gerador do ícone pixel-art `128x128`
- `tools/pack.py` — validador e empacotador determinístico `.bl`
- `tests/AutoChestOrganizer.Tests/` — compilação de verificação (.NET 10 com warnings-as-errors) e testes unitários
- `dist/AutoChestOrganizer-2.0.2.bl` — pacote pronto para importar no Bunny Loader
