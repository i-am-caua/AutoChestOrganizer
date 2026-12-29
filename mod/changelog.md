# Changelog

## 2.0.6 — 2026-12-29

- **Correção de compilação (`CS0246`):** substituído o tipo explícito `Tilemap` por `var` ao armazenar `Main.tile` em `AutoChestSystem.ScanNearbyStations` e `ChestOrganizerService.TryFindAccessiblePiggyBank`, mantendo a compatibilidade com o tipo real de `Main.tile` no Bunny Loader.

## 2.0.5 — 2026-12-28

- **Otimização massiva de FPS perto da base / sala de baús (Terraria Mobile / IL2CPP):**
  - **Eliminado loop de `Recipe.FindRecipes()` a 60 Hz em `OnPlayerAdjTiles`:** o mod agora reverte apenas as estações e líquidos injetados pela extensão antes de chamar `orig(player)` e os reaplica logo após, impedindo que o `Player.AdjTiles()` vanilla detecte diferença falsa em `oldAdjTile` em todo tick e dispare `Recipe.FindRecipes()` + `AddMaterialsForCrafting` 60 vezes por segundo.
  - **Varredura de bancadas filtrada e com cache gerenciado (`ScanNearbyStations`):** ignora blocos sólidos e itens comuns de base (baús, tochas, plataformas, portas, banners, quadros, placas, estátuas, manequins), reduz o ritmo de varredura (`250 ms` com deslocamento ≥ 2 blocos / `1500 ms` parado), pula leitura de líquidos em blocos sólidos ou após detectar água/mel/lava e calcula assinatura em memória gerenciada sem varrer todo o array `player.adjTile` a 60 Hz.
  - **Craft estendido leve e sem retenção de GCHandles:** `CollectExtendedCraftingMaterials` e `ComputeExtendedCraftingChestSignature` agora ignoram chamadas quando `!Main.playerInventory`, liberam todos os `GameHandle` (`extendedCraftPins`) imediatamente ao fechar o inventário, usam cache de baús candidatos próximos (`2 s`) com poll reduzido para `750 ms` e validam bounding-box de distância **antes** de `IsLocked`, `UsingChest` e leitura de `chest.name`.
  - **Filtragem por distância primeiro e atalhos zero-alocação:** `FindNearbyChests` e o cache de craft checam distância antes de `IsLocked`/`UsingChest`/`IsIgnored` (e pulam `Chest.UsingChest` no singleplayer); `ChestNameParser.IsIgnored` faz fast-path zero-alocação quando não há `#` nem `!`, e `ChestNameParser.Normalize` faz fast-path ASCII sem `FormD/FormC`.
  - **Short-circuit em depósitos automáticos e UI:** `DepositCoinsToPiggyBank` e `SmartDepositNearby` checam a mochila antes de varrer projéteis, tiles de Porquinho ou montar snapshots dos baús da sala; `AutoSortInventoryOnPickup` reduz polling de 60x/s para 6x/s e `CountActiveModdedBuilderToggles` armazena resultado em cache por `250 ms`.

## 2.0.4 — 2026-12-25

- **Envio automático de moedas para o Porquinho (`DepositCoinsToPiggyBank`, ativado por padrão):**
  - Durante a organização automática (`Sala` / `/org`, `Depositar` / `/org depositar`, `Depósito automático próximo` e Quick Stack nativo integrado), moedas não favoritadas dos slots de moedas (`50–53`) e da mochila (`10–49`) agora são enviadas automaticamente para o **Porquinho (`player.bank`)** sem nunca irem para baús comuns.
  - Detecta automaticamente qualquer Porquinho acessível: Porquinho colocado no raio de baús próximos (`TileID 29`), Porquinho aberto (`player.chest == -2`), **Cofre Voador** (`Money Trough`, `ProjectileID 525`) ou **Chester** (`ProjectileID 960`) do jogador, com animação visual de transferência e sincronização multiplayer (`SyncEquipment`).
  - Consolidação exata de moedas com conversão automática `100 → 1` (`100 Cobre → 1 Prata → 1 Ouro → 1 Platina`) e verificação matemática de conservação total em cobre: respeita moedas favoritadas (na mochila e no Porquinho), preserva munição (`54–57`, para a Arma de Moedas), prioriza moedas de maior valor quando o Porquinho está quase cheio e nunca perde moedas se o Porquinho lotar.
  - Moedas de mods (`IsACoin`) são empilhadas com segurança via `CanStack`/`OnStack` no Porquinho sem conversão indevida.

## 2.0.3 — 2026-12-23

- **Conservação garantida de 100% dos itens na reorganização global (`SortEngine.PlanGlobalRoomRebalance`):**
  - Corrigido cenário crítico em que baús `ManualTagged` puxavam itens uns dos outros com `AutoManaged` cheios ou ausentes (`0` baús automáticos), podendo descartar pilhas excedentes. Agora o planejador valida capacidade prévia, devolve excedentes ao baú de origem ou distribui em qualquer baú `ManualTagged` com espaço livre (`PickBestManualSpillTarget`, priorizando mesma categoria → mesma `StorageFamily` → mais slots livres) e executa uma verificação final de conservação com aborto seguro (`BuildNoOpRebalancePlan`) preservando todos os slots originais se qualquer invariante for violada.
- **Segurança de memória IL2CPP (`GameHandle`) e prevenção de crashes (`GameArray.IsNull`):**
  - Pinagem explícita via `GameHandle` (`extendedCraftPins`) de todos os `Item` expandidos em `CollectExtendedCraftingMaterials`, evitando coleta prematura (use-after-free) pelo GC do IL2CPP durante o menu de craft, liberada na coleta seguinte e em `ClearCaches()`.
  - Removida dependência de ponteiros não pinados de `ContentSamples.ItemsByType` (cujo `ItemLoader.KeepAlive` expira após 10s): `TryExtractSampleFacts` agora mantém cache gerenciado imutável (`sampleFactsCache`) invalidado automaticamente ao trocar o idioma.
  - Adicionadas guardas `!IsNull` antes de `.Length` e indexação em todos os acessos a `GameArray<T>` (`Main.chest`, `chest.item`, `storage.item`, `player.adjTile`), eliminando risco de `SIGSEGV` nativo no Android.
  - Eliminada cópia desnecessária de array gerenciado em `ReadOreFlag` (agora usa `ReadTileFlag(TileID.Sets.Ore, tileType)` diretamente em `GameArray<bool>`).
- **Craft estendido seguro e estações aprimoradas:**
  - `CollectExtendedCraftingMaterials` e `ComputeExtendedCraftingChestSignature` agora bloqueiam clientes multiplayer (`IsMultiplayerClient`) e validam `MutationGeneration`, limites e correspondência exata de `type`/`prefix`/`stack` no callback de consumo (`itemConsumedCallback`) antes de gravar de volta no baú, preservando `favorited` e atualizando o slot em receitas com múltiplos ingredientes.
  - Adicionada chamada segura a `Recipe.FindRecipes(false)` (`NotifyInventoryOrChestMutated` / `TryRefreshRecipes`) após mutações de baú ou inventário com o inventário aberto, além de hash completo de `MutationGeneration`, `slot`, `type`, `stack` e `prefix` em `ComputeExtendedCraftingChestSignature`.
  - `On_Player.AdjTiles` agora ignora varredura de bancadas quando `!Main.playerInventory` (custo zero em combate/exploração), adiciona equivalências vanilla faltantes (`Cauldron → CookingPots`, `Benches/Thrones/Toilets → Chairs`, `Dressers/AlchemyTable/WarTable → Tables`) e expande equivalências transitivas de `ModTile.AdjTiles` em busca em largura (`ExpandStationEquivalences`).
- **Suporte completo a Autopause e correção de cliques fantasma na UI:**
  - Cooldown de ações (`160 ms`), janela `IsToolsFresh` (`120 ms`), `touchHoldUntilMs` (`500 ms`), varredura de bancadas e checagem de craft estendido agora usam `Environment.TickCount64` (relógio real), evitando travamento quando `Main.GameUpdateCount` congela no Autopause.
  - `AutoChestPlayer` agora sobrescreve `UpdateAutopause()` compartilhando `UpdateChestToggleAndRecipes()` com `PostUpdate()`, fazendo `AutoSortOnOpen`, `AutoSortOnClose` e atualização de receitas funcionarem normalmente com o jogo pausado.
  - Corrigidos cliques fantasma causados pelo replay de `UIInput.Events`: `UpdateUI` desanexa o estado (`SetState(null)`) enquanto oculto e continua chamando `barUI.Update(gameTime)` para manter `seenInput` sincronizado, drenando eventos pendentes antes de reexibir o painel.
  - Removido som duplicado não protegido em `BarActionButton`, adicionado `OnLocalizationsLoaded()` para atualizar textos da UI ao trocar de idioma em tempo real e expansão de âncora (`ExpandToolsRegionForModdedToggles`) para evitar sobreposição com toggles de outros mods.
- **Compatibilidade com `ModItem`/`GlobalItem`, favoritos, multiplayer e qualidade de vida:**
  - `ItemLoader.OnStack` (`OnStackSafe`) agora é invocado junto com `ItemLoader.CanStack` em todas as mesclagens de pilha, e `BuildChestRebalancePlan` compara origem `(FromBackpack, SourceChestIndex, SourceSlot, MergeSources)` para nunca confundir itens de mods com NBT diferente.
  - Preservado `raw.favorited` em `SmartDepositNearby` e `ConsolidateNearbyChests`; baús `AutoManaged` esvaziados agora têm o nome limpo também via `TryAutoNameWorldChest`.
  - Proteções `player.IsNull || !player.active || player.dead` em todas as ações, botões da UI e troca de baús; clientes multiplayer agora pulam `AutoSortOnClose` em baús fechados do mundo (mantendo bancos pessoais `-2..-5` funcionando).
  - Hook do Quick Stack nativo compilado com `preferInterpretation: true` para segurança em Android, valida `whoAmI == Main.myPlayer` e faz fallback ao Quick Stack nativo quando `!RoomActionDepositsBackpack` ou não há baús gerenciáveis próximos.
  - Corrigida classificação de Gemcorns (`TileID 590` / `gemcorn`/`sapling`/`muda`) como `HerbsAndSeeds` em PT-BR e EN-US; `/org buscar` agora sempre exibe os resultados no chat mesmo com `ShowChatFeedback` desativado; adicionadas traduções `Configs.SortMode.*.Label` e removidas chaves mortas dos arquivos `.hjson`.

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
