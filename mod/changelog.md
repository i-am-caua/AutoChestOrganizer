# Changelog

## 2.0.2 — 2026-12-22

- **Correção de renomeação inesperada ao abrir baús:**
  - `TryAutoNameWorldChest` agora lê os itens reais via `chest.GetItem(s)` (mesma classificação usada na reorganização global da sala), eliminando divergências com `ContentSamples.ItemsByType`, e corrigido o fallback de `TryExtractSampleFacts` para inicializar `HeadSlot`/`BodySlot`/`LegSlot`/`CreateTile`/`CreateWall` com `-1` (evitando classificar itens desconhecidos como `Armaduras`).
  - Abrir um baú (`AutoSortOnOpen`) não altera mais nomes já definidos (apenas nomeia baús sem nome); ao fechar (`AutoSortOnClose`), nomes automáticos só são atualizados se o conteúdo realmente mudou enquanto o baú estava aberto.
  - Baús de overflow (`Blocos 2`, `Blocks 2`, etc.) preservam o sufixo numérico quando continuam na mesma categoria, e baús renomeados manualmente com tags (`ManualTagged`) não são sobrescritos nem convertidos em automáticos ao abrir/fechar.

## 2.0.1 — 2026-12-22

- **Correção de compilação:** `Player.adjWater` não existe no Terraria Mobile; trocado por `adjWaterSource`.

## 2.0.0 — 2026-12-22

- **Reorganização global inteligente da sala (`Sala` / `/org`):** redistribui itens de todos os baús gerenciados e da mochila (slots `10–49`), mescla pilhas compatíveis (respeitando prefixo e `short.MaxValue`), ordena baús fileira por fileira (de cima para baixo, da esquerda para a direita), agrupa por família com poucos baús, dedica **1 baú por categoria** quando há espaço suficiente e abre baú extra (`Blocos 2`, `Blocks 2`, ...) somente ao atingir 40/40 (mantendo baús sobressalentes limpos e vazios).
- **16 categorias refinadas (+ Moedas):** adicionadas `Pesca`, `Ervas e Sementes` e `Troféus e Banners`; `Munição e Explosivos` agora inclui bombas/dinamite/soluções; `Montarias e Pets` inclui carrinhos/ganchos/pets; `Minérios e Barras` inclui gemas; `Materiais` inclui invocações de chefes/eventos; precisão aprimorada via `ContentSamples.CreativeHelper.GetItemGroup`.
- **Rastreio salvo no mundo (`SaveWorldData`/`LoadWorldData`):** grava os nomes automáticos por coordenada `(x, y)` no arquivo do mundo sem poluir os nomes visíveis. Nomes manuais com tag viram destino fixo; nomes manuais livres ficam protegidos; `#ignore` / `!trancar` / `#fixo` continuam 100% ignorados.
- **Favoritos dentro dos baús:** itens favoritados dentro de baús permanecem exatamente no mesmo baú e slot durante a reorganização global. Itens de baús sempre têm prioridade sobre a mochila.
- **Integração com Quick Stack nativo:** hook opcional e seguro por reflexão (`EnhanceNativeQuickStack`) para o botão nativo de Quick Stack aos Baús Próximos executar a reorganização global inteligente da sala.
- **Busca de itens (`/org buscar <nome>` / `/org find`):** busca parcial sem acento nos baús próximos, exibe quantidade, baú e direção/distância no chat e destaca os baús encontrados no mapa por ~5 segundos com partículas e texto flutuante.
- **Alcance estendido de craft (`CraftingReach`):**
  - **Baús → Craft (`ExtendCraftingChestRange`, padrão `60` blocos, `40–150`):** puxa materiais de baús fechados além do raio nativo de `37,5` blocos do Terraria 1.4.5 via `AddMaterialsForCrafting`, sem contagem duplicada e ignorando `#ignore`.
  - **Bancadas → Jogador (`ExtendCraftingStationRange`, padrão `25` blocos, `8–50`):** estende o alcance de Fornalha, Bigorna, Mesa de Alquimia, líquidos (água/mel/lava) e estações de mods via `On_Player.AdjTiles` com cache leve para celular.
- **Extensão compacta com 3 botões (`186 × 90 px`):** removida a duplicidade do botão `Nomear` no painel (mantido em `/org nomear`); agora exibe `Sala` em largura total, `Depositar`, `Organizar` e `Ocultar`.

## 1.3.0 — 2026-12-22

- **Botão `Sala` guarda a mochila automaticamente:** ao tocar em `Sala` (`/org` ou `/org sala`), o mod agora também guarda todos os itens soltos da mochila (slots `10–49`) nos baús próximos antes de consolidar, ordenar e nomear tudo (configurável em `RoomActionDepositsBackpack`).
- **Distribuição inteligente em baús vazios:** `Depositar` e `Sala` agora agrupam itens sem baú compatível por família de armazenamento (`Combate/Equipamentos`, `Consumíveis`, `Mineração/Materiais`, `Construção/Decoração`, `Diversos`) e distribuem automaticamente entre baús vazios e sem nome (ou auto-nomeados), funcionando perfeitamente mesmo no início do jogo com apenas 2 baús vazios.
- **Proteção mantida:** hotbar (`0–9`), moedas (`50–53`), munição (`54–57`), itens favoritados, baús com `#ignore` e nomes manuais personalizados nunca são alterados.
- **Novos padrões mais inteligentes:** `ConsolidateAcrossChests`, `SmartDepositByDominantCategory`, `SmartDepositFillEmptyChests` e `RoomActionDepositsBackpack` agora vêm ativados por padrão.
- Resumo de sala mais claro no chat (`guardados`, `ordenados`, `pilhas consolidadas`, `nomeados`) e aviso específico quando todos os baús próximos estiverem cheios.

## 1.2.0 — 2026-12-22

- **Extensão compacta no menu nativo Ferramentas/Quick Stack:** a barra flutuante fixa foi substituída por um painel compacto (`186 × 92 px`) que fica **100% oculto** no inventário normal e aparece apenas quando você abre o menu nativo de Ferramentas/Quick Stack (`GUIBuilderAccToggles`).
- **Ações rápidas + botão `Ocultar`:** grade 2×2 com `Organizar`, `Depositar`, `Sala` e `Nomear`, além do botão `Ocultar` no cabeçalho (salva a preferência automaticamente no `ModConfig`).
- **Novo comando `/org menu [mostrar|ocultar]`** (também aceita `/org ocultar` e `/org mostrar`) para ocultar ou reexibir a extensão rapidamente pelo chat.
- Removida a opção obsoleta `FloatingBarPosition`; posicionamento automático com inversão/limite para não sair da tela.

## 1.1.1 — 2026-12-22

- **Correção de compilação (`CS1501`):** substituídas todas as 7 chamadas `Item.TurnToAir(true)` (assinatura do tModLoader de PC) por `Item.TurnToAir()` sem argumentos (compatível com Terraria Mobile / Bunny Loader), limpando `favorited = false` via helper `ClearToAir`.
- Atualizados stubs de teste, validação no empacotador (`tools/pack.py`), valores iniciais em `AutoChestConfig` e limpeza de botões estáticos em `AutoChestSystem.Unload()`.

## 1.1.0 — 2026-12-22

- **Nomeação automática de baús:** nomeia baús sem nome conforme o conteúdo (ex.: `Minérios`, `Poções`, `Minérios e Blocos`, `Misto`), no idioma do jogo (PT-BR ou EN), respeitando o limite de 29 caracteres.
- Atualiza automaticamente apenas nomes gerados pelo próprio mod (configurável em `UpdateAutoNamedChests`); nomes personalizados do jogador ficam protegidos, e baús com `#ignore` / `!trancar` nunca são renomeados.
- Novo comando `/org nomear` (e `/org nomear forcar` para renomear também baús com nome manual).
- Sincronização de nomes em multiplayer usando `MessageID.ChestName` (host/servidor) e `MessageID.SyncPlayerChest` (cliente no baú aberto).

## 1.0.0 — 2026-12-22

- Lançamento inicial para **Bunny Loader (formato 3 / C# .NET 10)**.
- Auto-ordenação ao abrir e/ou fechar baús, cofrinho, cofre, forja do defensor e cofre do vazio.
- Depósito inteligente da mochila (slots 10–49) para baús próximos por **nome do baú** (PT-BR e EN), **item correspondente** ou **categoria dominante**.
- Organização da sala inteira de baús com consolidação opcional de pilhas parciais.
- Respeito a itens favoritados, barra rápida (hotbar), moedas e munição.
- Suporte à tag `#ignore` / `!trancar` no nome do baú para protegê-lo da organização e do depósito.
- Barra flutuante arrastável para mobile, 3 botões nativos nos Controles Touch, configurações via `ModConfig` e comandos `/org`.
- Compatível com singleplayer e seguro em multiplayer (clientes ordenam o baú aberto, bancos e mochila sem tocar baús fechados do servidor).
