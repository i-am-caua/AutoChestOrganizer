using System;
using System.Collections.Generic;
using BunnyLoader.Interop;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AutoChestOrganizerMod.Common.Configs;

namespace AutoChestOrganizerMod.Common.Core;

/// <summary>
/// Runtime bridge between pure sorting/rebalance/search/crafting logic and Terraria Mobile / Bunny Loader containers.
/// </summary>
public static class ChestOrganizerService
{
    public const int BackpackStart = 10;
    public const int BackpackEnd = 49; // Inclusive; never touches hotbar (0..9) or ammo (54..57).
    public const int CoinStart = 50;
    public const int CoinEnd = 53;     // Inclusive; dedicated coin slots (never touches ammo 54..57).

    // Verified Terraria 1.4.5 PlayerItemSlotID base offsets for NetMessage SyncEquipment (msgType 5).
    public const int NetSlotInventory0 = 0;
    public const int NetSlotBank1_0 = 99;  // Piggy Bank (player.chest == -2)
    public const int NetSlotBank2_0 = 139; // Safe (player.chest == -3)
    public const int NetSlotBank3_0 = 180; // Defender's Forge (player.chest == -4)
    public const int NetSlotBank4_0 = 220; // Void Vault (player.chest == -5)

    const int TileIdPiggyBank = 29;
    const int ProjIdFlyingPiggyBank = 525; // Money Trough
    const int ProjIdChesterPet = 960;      // Chester

    const int MaxExtendedCraftingChests = 150;
    const int MaxExtendedCraftingSlots = 4000;
    const int MaxVisualTransfersPerRoom = 12;
    const long ExtendedCraftChestCacheMs = 2000;

    public static readonly AutoChestRegistry Registry = new();
    static readonly Dictionary<int, string> creativeGroupCache = new();
    static readonly Dictionary<int, ItemFacts> sampleFactsCache = new();
    static readonly List<GameHandle> extendedCraftPins = new();
    static readonly List<int> cachedExtCraftChestIndices = new();
    static int cachedExtCraftTileX = int.MinValue;
    static int cachedExtCraftTileY = int.MinValue;
    static int cachedExtCraftRadius = -1;
    static int cachedExtCraftMutationGen = -1;
    static bool hasExtCraftChestCacheMs;
    static long lastExtCraftChestCacheMs;
    static string cachedSampleCulture = "";
    static int mutationGeneration;

    public static int MutationGeneration => mutationGeneration;
    internal static int ActiveExtendedCraftPinCount => extendedCraftPins.Count;

    public static void NotifyCraftingInventoryChanged()
    {
        unchecked
        {
            mutationGeneration++;
        }
    }

    static void ReleaseExtendedCraftPins()
    {
        for (int i = 0; i < extendedCraftPins.Count; i++)
            extendedCraftPins[i].Dispose();
        extendedCraftPins.Clear();
    }

    static void InvalidateExtendedCraftChestCache()
    {
        cachedExtCraftChestIndices.Clear();
        cachedExtCraftTileX = int.MinValue;
        cachedExtCraftTileY = int.MinValue;
        cachedExtCraftRadius = -1;
        cachedExtCraftMutationGen = -1;
        hasExtCraftChestCacheMs = false;
        lastExtCraftChestCacheMs = 0;
    }

    public static void ReleaseExtendedCraftResources()
    {
        ReleaseExtendedCraftPins();
        InvalidateExtendedCraftChestCache();
    }

    public static void ClearCaches()
    {
        creativeGroupCache.Clear();
        sampleFactsCache.Clear();
        cachedSampleCulture = "";
        ReleaseExtendedCraftResources();
    }

    public static bool IsMultiplayerClient => Main.netMode == NetmodeID.MultiplayerClient;

    public static bool IsMouseHoldingItem()
    {
        Item mouse = Main.mouseItem;
        return !mouse.IsNull && !mouse.IsAir;
    }

    static void ClearToAir(Item item)
    {
        if (item.IsNull)
            return;
        item.TurnToAir();
        item.favorited = false;
    }

    public static bool IsValidWorldChest(int chestIndex, Player player, bool allowIgnored = false)
    {
        if (player.IsNull)
            return false;

        GameArray<Chest> chests = Main.chest;
        if (chests.IsNull || chestIndex < 0 || chestIndex >= Main.maxChests || chestIndex >= chests.Length)
            return false;

        Chest chest = chests[chestIndex];
        if (chest.IsNull || chest.item.IsNull)
            return false;

        int cx = chest.x;
        int cy = chest.y;
        if (cx < 0 || cy < 0 || cx >= Main.maxTilesX || cy >= Main.maxTilesY)
            return false;

        if (Chest.IsLocked(cx, cy))
            return false;

        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            int usingPlayer = Chest.UsingChest(chestIndex);
            if (usingPlayer >= 0 && usingPlayer != player.whoAmI)
                return false;
        }

        if (!allowIgnored && ChestNameParser.IsIgnored(chest.name))
            return false;

        return true;
    }

    static int EffectiveChestSize(Chest chest)
    {
        if (chest.IsNull || chest.item.IsNull)
            return 0;

        int len = chest.item.Length;
        return chest.maxItems > 0 && chest.maxItems <= len ? chest.maxItems : len;
    }

    static int EffectiveStorageSize(InventoryStorage storage)
    {
        if (storage.IsNull || storage.item.IsNull)
            return 0;

        int len = storage.item.Length;
        return storage.maxItems > 0 && storage.maxItems <= len ? storage.maxItems : len;
    }

    static bool ReadTileFlag(GameArray<bool> table, int tileType)
    {
        return !table.IsNull && tileType >= 0 && tileType < table.Length && table[tileType];
    }

    static bool ReadOreFlag(int tileType)
    {
        return ReadTileFlag(TileID.Sets.Ore, tileType);
    }

    static string GetActiveCultureName()
    {
        try
        {
            return Language.ActiveCulture.Name ?? "";
        }
        catch
        {
            return "";
        }
    }

    static void EnsureSampleCacheCulture()
    {
        string currentCulture = GetActiveCultureName();
        if (!string.Equals(cachedSampleCulture, currentCulture, StringComparison.Ordinal))
        {
            sampleFactsCache.Clear();
            cachedSampleCulture = currentCulture;
        }
    }

    static string GetCreativeGroupName(Item template, int type)
    {
        if (type <= 0)
            return "";

        if (creativeGroupCache.TryGetValue(type, out string? cached))
            return cached;

        try
        {
            string name = ContentSamples.CreativeHelper.GetItemGroup(template, out _).ToString();
            creativeGroupCache[type] = name;
            return name;
        }
        catch
        {
            return "";
        }
    }

    public static ItemFacts ExtractFacts(Item item)
    {
        if (item.IsNull || item.IsAir)
            return default;

        return ExtractFactsCore(item, item.type, item.stack, item.prefix, item.favorited);
    }

    static ItemFacts ExtractFactsCore(Item template, int type, int stack, int prefix, bool favorited)
    {
        int createTile = template.createTile;
        bool solid = createTile >= 0 && ReadTileFlag(Main.tileSolid, createTile);
        bool solidTop = createTile >= 0 && ReadTileFlag(Main.tileSolidTop, createTile);
        bool frameImp = createTile >= 0 && ReadTileFlag(Main.tileFrameImportant, createTile);
        bool isOre = createTile >= 0 && ReadOreFlag(createTile);

        return new ItemFacts
        {
            Type = type,
            Stack = stack,
            MaxStack = Math.Max(1, template.maxStack),
            Prefix = prefix,
            Favorited = favorited,
            Rarity = template.rare,
            Value = template.value,
            Damage = template.damage,
            Defense = template.defense,
            Pick = template.pick,
            Axe = template.axe,
            Hammer = template.hammer,
            FishingPole = template.fishingPole,
            Bait = template.bait,
            Accessory = template.accessory,
            Vanity = template.vanity,
            HeadSlot = template.headSlot,
            BodySlot = template.bodySlot,
            LegSlot = template.legSlot,
            Dye = template.dye,
            HairDye = template.hairDye,
            Paint = template.paint,
            Ammo = template.ammo,
            NotAmmo = template.notAmmo,
            Potion = template.potion,
            HealLife = template.healLife,
            HealMana = template.healMana,
            Consumable = template.consumable,
            BuffType = template.buffType,
            MountType = template.mountType,
            CreateTile = createTile,
            CreateWall = template.createWall,
            TileSolid = solid,
            TileSolidTop = solidTop,
            TileFrameImportant = frameImp,
            TileIsOre = isOre,
            Material = template.material,
            Mech = template.mech,
            IsCoin = template.IsACoin,
            Melee = template.melee,
            Ranged = template.ranged,
            Magic = template.magic,
            Summon = template.summon,
            Name = template.Name ?? "",
            CreativeGroup = GetCreativeGroupName(template, type)
        };
    }

    static bool TryExtractSampleFacts(Chest chest, int slot, ChestItem raw, out ItemFacts facts)
    {
        facts = default;
        if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
            return false;

        EnsureSampleCacheCulture();

        // Cache immutable managed ItemFacts templates by type instead of relying on ContentSamples.ItemsByType,
        // whose Bunny Loader ItemLoader.KeepAlive pins expire after 10 seconds (IL2CPP GC UAF hazard).
        if (sampleFactsCache.TryGetValue(raw.type, out ItemFacts cachedTemplate))
        {
            facts = cachedTemplate with
            {
                Stack = raw.stack,
                Prefix = raw.prefix,
                Favorited = raw.favorited
            };
            return true;
        }

        if (!chest.IsNull && !chest.item.IsNull && slot >= 0 && slot < EffectiveChestSize(chest))
        {
            Item expanded = chest.GetItem(slot);
            if (!expanded.IsNull && !expanded.IsAir && expanded.type == raw.type)
            {
                using var pin = new GameHandle(expanded.Pointer);
                ItemFacts extracted = ExtractFactsCore(expanded, raw.type, raw.stack, raw.prefix, raw.favorited);
                if (!extracted.IsEmpty)
                {
                    sampleFactsCache[raw.type] = extracted with { Stack = 1, Prefix = 0, Favorited = false };
                    facts = extracted;
                    return true;
                }
            }
        }

        try
        {
            Item sample = new Item(raw.type);
            if (!sample.IsNull && sample.type == raw.type)
            {
                using var pin = new GameHandle(sample.Pointer);
                ItemFacts extracted = ExtractFactsCore(sample, raw.type, raw.stack, raw.prefix, raw.favorited);
                if (!extracted.IsEmpty)
                {
                    sampleFactsCache[raw.type] = extracted with { Stack = 1, Prefix = 0, Favorited = false };
                    facts = extracted;
                    return true;
                }
            }
        }
        catch
        {
            // Fall through to raw ChestItem fallback if Item creation fails.
        }

        facts = new ItemFacts
        {
            Type = raw.type,
            Stack = raw.stack,
            MaxStack = Math.Max(1, (int)raw.maxStack),
            Prefix = raw.prefix,
            Favorited = raw.favorited,
            Rarity = raw.rare,
            HeadSlot = -1,
            BodySlot = -1,
            LegSlot = -1,
            CreateTile = -1,
            CreateWall = -1,
            IsCoin = raw.IsACoin,
            Name = "",
            CreativeGroup = ""
        };
        return true;
    }

    static SortOptions BuildOptions(AutoChestConfig config, int maxStackCap)
    {
        return new SortOptions
        {
            Mode = config.SortMode,
            Descending = config.SortDescending,
            MergeStacks = config.MergeStacks,
            RespectFavorites = config.RespectFavorites,
            MaxStackCap = maxStackCap
        };
    }

    static void SetChestName(Chest chest, Player player, string newName)
    {
        string trimmed = newName ?? "";
        if (trimmed.Length > Chest.MaxNameLength)
            trimmed = trimmed.Substring(0, Chest.MaxNameLength);

        chest.name = trimmed;

        if ((Main.netMode & NetmodeID.Server) != 0)
        {
            NetMessage.SendData(
                MessageID.ChestName,
                -1,
                -1,
                NetworkText.FromLiteral(trimmed),
                chest.index,
                chest.x,
                chest.y,
                0f,
                0,
                0,
                0);
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient && player.chest == chest.index)
        {
            NetMessage.SendData(
                MessageID.SyncPlayerChest,
                -1,
                -1,
                NetworkText.FromLiteral(trimmed),
                chest.index,
                1f,
                0f,
                0f,
                0,
                0,
                0);
        }
    }

    public static bool SortOpenContainer(Player player, AutoChestConfig config)
    {
        if (player.IsNull)
            return false;

        int chestId = player.chest;
        if (chestId >= 0)
            return SortWorldChest(chestId, player, config);

        return chestId switch
        {
            -2 => SortStorage(player.bank, NetSlotBank1_0, player, config),
            -3 => SortStorage(player.bank2, NetSlotBank2_0, player, config),
            -4 => SortStorage(player.bank3, NetSlotBank3_0, player, config),
            -5 => SortStorage(player.bank4, NetSlotBank4_0, player, config),
            _ => false
        };
    }

    public static bool SortWorldChest(int chestIndex, Player player, AutoChestConfig config)
    {
        if (!IsValidWorldChest(chestIndex, player))
            return false;

        Chest chest = Main.chest[chestIndex];
        int count = EffectiveChestSize(chest);
        if (count <= 0)
            return false;

        var handles = new List<GameHandle>(count + 1);

        try
        {
            var entries = new List<SlotEntry<Item>>(count);
            for (int i = 0; i < count; i++)
            {
                ChestItem raw = chest.item[i];
                if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                {
                    entries.Add(new SlotEntry<Item>(i, default, default, 0, true, false));
                    continue;
                }

                Item expanded = chest.GetItem(i);
                if (expanded.IsNull || expanded.IsAir)
                {
                    entries.Add(new SlotEntry<Item>(i, default, default, 0, true, false));
                    continue;
                }

                handles.Add(new GameHandle(expanded.Pointer));
                bool fav = expanded.favorited || raw.favorited;
                expanded.favorited = fav;
                ItemFacts facts = ExtractFacts(expanded);
                entries.Add(new SlotEntry<Item>(i, expanded, facts, expanded.stack, false, config.RespectFavorites && fav));
            }

            SortOptions options = BuildOptions(config, short.MaxValue);
            SortPlan<Item> plan = SortEngine.PlanSort(entries, options, CanStackSafe);
            if (!plan.Changed)
                return false;

            if (chest.IsNull || chest.item.IsNull)
                return false;

            for (int i = 0; i < plan.Merges.Count; i++)
            {
                StackMergeOp<Item> merge = plan.Merges[i];
                Item dst = merge.Destination;
                Item src = merge.Source;
                OnStackSafe(dst, src, merge.Amount);
                if (!dst.IsNull)
                    dst.stack = Math.Clamp(dst.stack + merge.Amount, 1, short.MaxValue);
                if (!src.IsNull)
                    src.stack = Math.Max(0, src.stack - merge.Amount);
            }

            Item? airItem = null;
            bool syncNet = Main.netMode != NetmodeID.SinglePlayer;

            for (int i = 0; i < count; i++)
            {
                PlannedSlot<Item> target = plan.Slots[i];
                if (target.Locked)
                    continue;

                if (target.IsEmpty || target.Item.IsNull)
                {
                    if (airItem == null)
                    {
                        Item created = new Item(0);
                        ClearToAir(created);
                        handles.Add(new GameHandle(created.Pointer));
                        airItem = created;
                    }

                    chest.SetItem(i, airItem.Value);
                }
                else
                {
                    Item item = target.Item;
                    if (target.StackChanged)
                        item.stack = Math.Clamp(target.Stack, 1, short.MaxValue);
                    chest.SetItem(i, item);
                }

                if (syncNet)
                    NetMessage.SendData(MessageID.SyncChestItem, -1, -1, default(NetworkText), chest.index, i, 0f, 0f, 0, 0, 0);
            }

            NotifyCraftingInventoryChanged();
            return true;
        }
        finally
        {
            for (int i = 0; i < handles.Count; i++)
                handles[i].Dispose();
        }
    }

    public static bool SortStorage(InventoryStorage storage, int netSlotOffset, Player player, AutoChestConfig config)
    {
        if (storage.IsNull || storage.item.IsNull)
            return false;

        GameArray<Item> items = storage.item;
        int count = EffectiveStorageSize(storage);
        return SortItemArraySlice(items, 0, count, netSlotOffset, player, config);
    }

    public static bool SortPlayerInventory(Player player, AutoChestConfig config)
    {
        if (player.IsNull || player.inventory.IsNull || IsMouseHoldingItem())
            return false;

        GameArray<Item> inv = player.inventory;
        int end = Math.Min(BackpackEnd + 1, inv.Length);
        int count = end - BackpackStart;
        if (count <= 0)
            return false;

        return SortItemArraySlice(inv, BackpackStart, count, NetSlotInventory0 + BackpackStart, player, config);
    }

    static bool SortItemArraySlice(
        GameArray<Item> items,
        int startIndex,
        int count,
        int netSlotOffset,
        Player player,
        AutoChestConfig config)
    {
        if (items.IsNull || count <= 0 || startIndex < 0 || startIndex + count > items.Length)
            return false;

        var handles = new List<GameHandle>(count);
        try
        {
            var entries = new List<SlotEntry<Item>>(count);
            for (int i = 0; i < count; i++)
            {
                Item item = items[startIndex + i];
                if (item.IsNull)
                {
                    entries.Add(new SlotEntry<Item>(i, default, default, 0, true, false));
                    continue;
                }

                handles.Add(new GameHandle(item.Pointer));
                if (item.IsAir)
                {
                    entries.Add(new SlotEntry<Item>(i, item, default, 0, true, false));
                }
                else
                {
                    ItemFacts facts = ExtractFacts(item);
                    entries.Add(new SlotEntry<Item>(i, item, facts, item.stack, false, config.RespectFavorites && item.favorited));
                }
            }

            SortOptions options = BuildOptions(config, int.MaxValue);
            SortPlan<Item> plan = SortEngine.PlanSort(entries, options, CanStackSafe);
            if (!plan.Changed)
                return false;

            for (int i = 0; i < plan.Merges.Count; i++)
            {
                StackMergeOp<Item> merge = plan.Merges[i];
                Item dst = merge.Destination;
                Item src = merge.Source;
                OnStackSafe(dst, src, merge.Amount);
                if (!dst.IsNull)
                    dst.stack = (int)Math.Clamp((long)dst.stack + merge.Amount, 1L, int.MaxValue);
                if (!src.IsNull)
                    src.stack = Math.Max(0, src.stack - merge.Amount);
            }

            for (int i = 0; i < plan.AbsorbedItems.Count; i++)
            {
                Item absorbed = plan.AbsorbedItems[i];
                if (!absorbed.IsNull)
                    ClearToAir(absorbed);
            }

            bool syncNet = Main.netMode != NetmodeID.SinglePlayer;
            for (int i = 0; i < count; i++)
            {
                PlannedSlot<Item> target = plan.Slots[i];
                if (target.Locked)
                    continue;

                int slotIdx = startIndex + i;
                Item itemToPlace = target.Item;
                if (itemToPlace.IsNull)
                {
                    Item created = new Item(0);
                    ClearToAir(created);
                    handles.Add(new GameHandle(created.Pointer));
                    itemToPlace = created;
                }
                else if (target.IsEmpty)
                {
                    if (!itemToPlace.IsAir || itemToPlace.favorited)
                        ClearToAir(itemToPlace);
                }
                else if (target.StackChanged)
                {
                    itemToPlace.stack = target.Stack;
                }

                items[slotIdx] = itemToPlace;

                if (syncNet)
                {
                    NetMessage.SendData(
                        MessageID.SyncEquipment,
                        -1,
                        -1,
                        default(NetworkText),
                        player.whoAmI,
                        netSlotOffset + i,
                        itemToPlace.prefix,
                        0f,
                        0,
                        0,
                        0);
                }
            }

            NotifyCraftingInventoryChanged();
            return true;
        }
        finally
        {
            for (int i = 0; i < handles.Count; i++)
                handles[i].Dispose();
        }
    }

    public static List<int> FindNearbyChests(Player player, int radiusTiles, bool allowIgnored = false)
    {
        if (player.IsNull)
            return new List<int>();

        GameArray<Chest> chests = Main.chest;
        if (chests.IsNull)
            return new List<int>();

        var found = new List<(int Index, float DistSq)>();
        int clampedRadius = Math.Max(4, radiusTiles);
        float maxDist = clampedRadius * 16f;
        float maxDistSq = maxDist * maxDist;
        Vector2 playerCenter = player.Center;
        int playerTileX = (int)(playerCenter.X / 16f);
        int playerTileY = (int)(playerCenter.Y / 16f);
        int box = clampedRadius + 2;
        int limit = Math.Min(Main.maxChests, chests.Length);
        int maxTilesX = Main.maxTilesX;
        int maxTilesY = Main.maxTilesY;
        bool isSinglePlayer = Main.netMode == NetmodeID.SinglePlayer;
        int playerWhoAmI = player.whoAmI;

        for (int i = 0; i < limit; i++)
        {
            Chest chest = chests[i];
            if (chest.IsNull)
                continue;

            int cx = chest.x;
            int cy = chest.y;
            if (cx < 0 || cy < 0 || cx >= maxTilesX || cy >= maxTilesY)
                continue;

            if (Math.Abs(cx - playerTileX) > box || Math.Abs(cy - playerTileY) > box)
                continue;

            float dx = (cx * 16f + 16f) - playerCenter.X;
            float dy = (cy * 16f + 16f) - playerCenter.Y;
            float distSq = dx * dx + dy * dy;
            if (distSq > maxDistSq)
                continue;

            if (chest.item.IsNull)
                continue;

            if (Chest.IsLocked(cx, cy))
                continue;

            if (!isSinglePlayer)
            {
                int usingPlayer = Chest.UsingChest(i);
                if (usingPlayer >= 0 && usingPlayer != playerWhoAmI)
                    continue;
            }

            if (!allowIgnored && ChestNameParser.IsIgnored(chest.name))
                continue;

            found.Add((i, distSq));
        }

        found.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
        var indices = new List<int>(found.Count);
        for (int i = 0; i < found.Count; i++)
            indices.Add(found[i].Index);
        return indices;
    }

    public static bool HasManageableNearbyChest(Player player, int radiusTiles)
    {
        if (player.IsNull || Main.chest.IsNull)
            return false;

        List<int> nearby = FindNearbyChests(player, radiusTiles, allowIgnored: false);
        for (int i = 0; i < nearby.Count; i++)
        {
            int chestIdx = nearby[i];
            if (chestIdx < 0 || chestIdx >= Main.chest.Length)
                continue;

            Chest chest = Main.chest[chestIdx];
            if (chest.IsNull || chest.item.IsNull)
                continue;

            ChestRole role = Registry.ClassifyChestRole(chest.x, chest.y, chest.name ?? "");
            if (role is ChestRole.AutoManaged or ChestRole.ManualTagged)
                return true;
        }

        return false;
    }

    static DepositChestSnapshot BuildChestSnapshot(int chestIndex)
    {
        if (Main.chest.IsNull || chestIndex < 0 || chestIndex >= Main.chest.Length)
            return new DepositChestSnapshot { ChestIndex = chestIndex, IsIgnored = true, IsAutoOrUnnamed = false };

        Chest chest = Main.chest[chestIndex];
        if (chest.IsNull || chest.item.IsNull)
            return new DepositChestSnapshot { ChestIndex = chestIndex, IsIgnored = true, IsAutoOrUnnamed = false };

        int count = EffectiveChestSize(chest);
        var types = new HashSet<int>();
        var typePrefixes = new HashSet<(int, int)>();
        var existingCategories = new HashSet<ItemCategory>();
        var freeSpace = new Dictionary<(int, int), int>();
        var sampleFacts = new List<ItemFacts>(count);
        int empty = 0;
        int occupied = 0;

        for (int s = 0; s < count; s++)
        {
            ChestItem raw = chest.item[s];
            if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
            {
                empty++;
                continue;
            }

            occupied++;
            types.Add(raw.type);
            var key = (raw.type, (int)raw.prefix);
            typePrefixes.Add(key);

            if (TryExtractSampleFacts(chest, s, raw, out ItemFacts facts))
            {
                sampleFacts.Add(facts);
                existingCategories.Add(ItemClassifier.Classify(in facts));
                int limit = Math.Min(facts.MaxStack, short.MaxValue);
                if (limit > 1 && raw.stack < limit)
                {
                    freeSpace.TryGetValue(key, out int prev);
                    freeSpace[key] = prev + (limit - raw.stack);
                }
            }
        }

        string chestName = chest.name ?? "";
        ChestRole role = Registry.ClassifyChestRole(chest.x, chest.y, chestName);
        return new DepositChestSnapshot
        {
            ChestIndex = chestIndex,
            Name = chestName,
            IsIgnored = role == ChestRole.Ignored,
            IsAutoOrUnnamed = role == ChestRole.AutoManaged,
            OccupiedSlots = occupied,
            NameCategories = ChestNameParser.ParseCategories(chestName),
            ExistingTypes = types,
            ExistingTypePrefixes = typePrefixes,
            ExistingCategories = existingCategories,
            DominantCategory = SortEngine.FindDominantCategory(sampleFacts),
            EmptySlots = empty,
            PartialFreeSpace = freeSpace
        };
    }

    public static bool HasAccessiblePiggyBank(Player player, int radiusTiles) =>
        TryFindAccessiblePiggyBank(player, radiusTiles, out _);

    public static bool TryFindAccessiblePiggyBank(Player player, int radiusTiles, out Vector2 visualTarget)
    {
        visualTarget = default;
        if (player.IsNull)
            return false;

        Vector2 playerCenter = player.Center;

        // 1. Piggy Bank currently open (player.chest == -2) is always accessible without scanning tiles/projectiles.
        if (player.chest == -2)
        {
            visualTarget = playerCenter;
            return true;
        }

        int clampedRadius = Math.Max(4, radiusTiles);
        float maxDist = clampedRadius * 16f;
        float maxDistSq = maxDist * maxDist;
        float bestDistSq = float.MaxValue;
        bool found = false;

        // 2. Check active portable Piggy Bank projectiles owned by this player (Money Trough / Chester).
        GameArray<Projectile> projs = Main.projectile;
        if (!projs.IsNull)
        {
            int limit = Math.Min(Main.maxProjectiles, projs.Length);
            int playerWhoAmI = player.whoAmI;
            for (int i = 0; i < limit; i++)
            {
                Projectile p = projs[i];
                if (p.IsNull || !p.active || p.owner != playerWhoAmI)
                    continue;
                int pType = p.type;
                if (pType != ProjIdFlyingPiggyBank && pType != ProjIdChesterPet)
                    continue;

                Vector2 pCenter = p.Center;
                float dx = pCenter.X - playerCenter.X;
                float dy = pCenter.Y - playerCenter.Y;
                float distSq = dx * dx + dy * dy;
                if (distSq <= maxDistSq && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    visualTarget = pCenter;
                    found = true;
                }
            }
        }

        // 3. Check placed Piggy Bank tiles (TileID.PiggyBank = 29) within radiusTiles.
        int maxTilesX = Main.maxTilesX;
        int maxTilesY = Main.maxTilesY;
        if (maxTilesX > 2 && maxTilesY > 2)
        {
            int px = Math.Clamp((int)(playerCenter.X / 16f), 1, maxTilesX - 2);
            int py = Math.Clamp((int)(playerCenter.Y / 16f), 1, maxTilesY - 2);
            int minX = Math.Max(1, px - clampedRadius);
            int maxX = Math.Min(maxTilesX - 2, px + clampedRadius);
            int minY = Math.Max(1, py - clampedRadius);
            int maxY = Math.Min(maxTilesY - 2, py + clampedRadius);
            Tilemap tiles = Main.tile;

            for (int x = minX; x <= maxX; x++)
            {
                float cx = x * 16f + 8f;
                float dx = cx - playerCenter.X;
                float dxSq = dx * dx;
                if (dxSq > maxDistSq || dxSq >= bestDistSq)
                    continue;

                for (int y = minY; y <= maxY; y++)
                {
                    float cy = y * 16f + 8f;
                    float dy = cy - playerCenter.Y;
                    float distSq = dxSq + dy * dy;
                    if (distSq > maxDistSq || distSq >= bestDistSq)
                        continue;

                    Tile tile = tiles[x, y];
                    if (tile.HasTile && tile.TileType == TileIdPiggyBank)
                    {
                        bestDistSq = distSq;
                        visualTarget = new Vector2(cx, cy);
                        found = true;
                    }
                }
            }
        }

        return found;
    }

    public static bool DepositCoinsToPiggyBank(
        Player player,
        AutoChestConfig config,
        out int coinsMoved,
        out bool blockedByFullPiggyBank)
    {
        coinsMoved = 0;
        blockedByFullPiggyBank = false;

        if (!config.DepositCoinsToPiggyBank ||
            player.IsNull ||
            player.inventory.IsNull ||
            player.bank.IsNull ||
            player.bank.item.IsNull ||
            IsMouseHoldingItem())
        {
            return false;
        }

        GameArray<Item> inv = player.inventory;
        GameArray<Item> bankItems = player.bank.item;
        int bankSize = EffectiveStorageSize(player.bank);
        if (bankSize <= 0)
            return false;

        var handles = new List<GameHandle>(bankSize + 16);
        try
        {
            var vanillaPlayerCoins = new List<PlayerCoinSlotInput>();
            var moddedCoinSlots = new List<int>();
            int platinumMaxStack = PiggyBankCoinPlanner.DefaultPlatinumMaxStack;

            void ScanPlayerRange(int startSlot, int endInclusive)
            {
                int limit = Math.Min(endInclusive + 1, inv.Length);
                for (int slot = startSlot; slot < limit; slot++)
                {
                    Item item = inv[slot];
                    if (item.IsNull || item.IsAir || item.favorited)
                        continue;

                    if (PiggyBankCoinPlanner.IsVanillaCoin(item.type) && item.prefix == 0)
                    {
                        handles.Add(new GameHandle(item.Pointer));
                        if (item.type == PiggyBankCoinPlanner.PlatinumCoinType && item.maxStack > 0)
                            platinumMaxStack = item.maxStack;
                        vanillaPlayerCoins.Add(new PlayerCoinSlotInput(slot, item.type, item.stack, item.prefix, item.favorited));
                    }
                    else if (item.IsACoin)
                    {
                        handles.Add(new GameHandle(item.Pointer));
                        moddedCoinSlots.Add(slot);
                    }
                }
            }

            // Collect non-favorited coins FIRST before scanning projectiles/tiles for a Piggy Bank.
            // Never touches hotbar (0..9) or ammo slots (54..57, preserving Coin Gun ammo).
            ScanPlayerRange(BackpackStart, BackpackEnd);
            ScanPlayerRange(CoinStart, CoinEnd);

            if (vanillaPlayerCoins.Count == 0 && moddedCoinSlots.Count == 0)
                return false;

            if (!TryFindAccessiblePiggyBank(player, config.NearbyChestRadius, out Vector2 visualTarget))
                return false;

            bool syncNet = Main.netMode != NetmodeID.SinglePlayer;

            // Phase 1: Vanilla coins (Copper/Silver/Gold/Platinum) with exact 100-to-1 consolidation.
            if (vanillaPlayerCoins.Count > 0)
            {
                var bankInputs = new List<PiggyBankSlotInput>(bankSize);
                for (int s = 0; s < bankSize; s++)
                {
                    Item bItem = bankItems[s];
                    if (bItem.IsNull || bItem.IsAir)
                    {
                        bankInputs.Add(new PiggyBankSlotInput(s, 0, 0, 0, isEmpty: true, favorited: false));
                        continue;
                    }

                    handles.Add(new GameHandle(bItem.Pointer));
                    if (bItem.type == PiggyBankCoinPlanner.PlatinumCoinType && bItem.maxStack > 0)
                        platinumMaxStack = bItem.maxStack;
                    bankInputs.Add(new PiggyBankSlotInput(s, bItem.type, bItem.stack, bItem.prefix, isEmpty: false, favorited: bItem.favorited));
                }

                PiggyBankCoinDepositPlan plan = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(
                    bankInputs,
                    vanillaPlayerCoins,
                    platinumMaxStack);

                if (plan.BlockedByFullPiggyBank)
                    blockedByFullPiggyBank = true;

                if (plan.Changed)
                {
                    // Step 1: Write Piggy Bank slots first before clearing player coin slots.
                    for (int i = 0; i < plan.BankWrites.Count; i++)
                    {
                        PiggyBankSlotWrite w = plan.BankWrites[i];
                        if (w.ClearToAir)
                        {
                            Item existing = bankItems[w.Slot];
                            if (!existing.IsNull)
                            {
                                ClearToAir(existing);
                            }
                            else
                            {
                                Item empty = new Item(0);
                                ClearToAir(empty);
                                handles.Add(new GameHandle(empty.Pointer));
                                bankItems[w.Slot] = empty;
                            }
                        }
                        else
                        {
                            Item existing = bankItems[w.Slot];
                            if (!existing.IsNull && !existing.IsAir && existing.type == w.Type && existing.prefix == 0)
                            {
                                existing.stack = w.Stack;
                                existing.favorited = false;
                            }
                            else
                            {
                                Item created = new Item(w.Type, w.Stack);
                                handles.Add(new GameHandle(created.Pointer));
                                created.stack = w.Stack;
                                created.favorited = false;
                                bankItems[w.Slot] = created;
                            }
                        }

                        if (syncNet)
                        {
                            NetMessage.SendData(
                                MessageID.SyncEquipment,
                                -1,
                                -1,
                                default(NetworkText),
                                player.whoAmI,
                                NetSlotBank1_0 + w.Slot,
                                0f,
                                0f,
                                0,
                                0,
                                0);
                        }
                    }

                    // Step 2: Update player coin slots and emit transfer visuals.
                    for (int i = 0; i < plan.PlayerOutcomes.Count; i++)
                    {
                        PlayerCoinSlotOutcome o = plan.PlayerOutcomes[i];
                        if (o.DepositedStack <= 0)
                            continue;

                        Item playerItem = inv[o.InventorySlot];
                        if (playerItem.IsNull)
                            continue;

                        if (o.RemainingStack <= 0)
                            ClearToAir(playerItem);
                        else
                            playerItem.stack = o.RemainingStack;

                        if (syncNet)
                        {
                            NetMessage.SendData(
                                MessageID.SyncEquipment,
                                -1,
                                -1,
                                default(NetworkText),
                                player.whoAmI,
                                NetSlotInventory0 + o.InventorySlot,
                                0f,
                                0f,
                                0,
                                0,
                                0);
                        }

                        TryVisualizeTransferToPoint(player, visualTarget, o.Type);
                    }

                    coinsMoved += plan.CoinsMoved;
                }
            }

            // Phase 2: Modded coins (or prefixed coins) stacked normally into Piggy Bank.
            for (int m = 0; m < moddedCoinSlots.Count; m++)
            {
                int slot = moddedCoinSlots[m];
                Item playerItem = inv[slot];
                if (playerItem.IsNull || playerItem.IsAir || playerItem.favorited)
                    continue;

                int itemType = playerItem.type;
                int lastPrefix = playerItem.prefix;
                int limit = Math.Max(1, playerItem.maxStack);
                int movedForSlot = 0;

                // Pass 1: stack onto existing matching non-favorited stacks in Piggy Bank.
                if (limit > 1)
                {
                    for (int s = 0; s < bankSize && !playerItem.IsAir && playerItem.stack > 0; s++)
                    {
                        Item existing = bankItems[s];
                        if (existing.IsNull || existing.IsAir || existing.favorited)
                            continue;
                        if (existing.type != playerItem.type || existing.prefix != playerItem.prefix || existing.stack >= limit)
                            continue;

                        handles.Add(new GameHandle(existing.Pointer));
                        if (!CanStackSafe(existing, playerItem))
                            continue;

                        int transfer = Math.Min(limit - existing.stack, playerItem.stack);
                        if (transfer <= 0)
                            continue;

                        OnStackSafe(existing, playerItem, transfer);
                        existing.stack += transfer;
                        playerItem.stack -= transfer;
                        movedForSlot += transfer;
                        coinsMoved += transfer;

                        if (syncNet)
                            NetMessage.SendData(MessageID.SyncEquipment, -1, -1, default(NetworkText), player.whoAmI, NetSlotBank1_0 + s, existing.prefix, 0f, 0, 0, 0);

                        if (playerItem.stack <= 0)
                        {
                            ClearToAir(playerItem);
                            break;
                        }
                    }
                }

                // Pass 2: place remainder into empty Piggy Bank slots.
                if (!playerItem.IsAir && playerItem.stack > 0)
                {
                    for (int s = 0; s < bankSize && !playerItem.IsAir && playerItem.stack > 0; s++)
                    {
                        Item existing = bankItems[s];
                        if (!existing.IsNull && !existing.IsAir)
                            continue;

                        int transfer = Math.Min(limit, playerItem.stack);
                        if (transfer <= 0)
                            break;

                        Item copy = playerItem.Clone();
                        handles.Add(new GameHandle(copy.Pointer));
                        copy.stack = transfer;
                        copy.favorited = false;
                        bankItems[s] = copy;

                        playerItem.stack -= transfer;
                        if (playerItem.stack <= 0)
                            ClearToAir(playerItem);

                        movedForSlot += transfer;
                        coinsMoved += transfer;

                        if (syncNet)
                            NetMessage.SendData(MessageID.SyncEquipment, -1, -1, default(NetworkText), player.whoAmI, NetSlotBank1_0 + s, copy.prefix, 0f, 0, 0, 0);
                    }
                }

                if (movedForSlot > 0)
                {
                    if (syncNet)
                    {
                        NetMessage.SendData(
                            MessageID.SyncEquipment,
                            -1,
                            -1,
                            default(NetworkText),
                            player.whoAmI,
                            NetSlotInventory0 + slot,
                            playerItem.IsAir ? 0 : lastPrefix,
                            0f,
                            0,
                            0,
                            0);
                    }

                    TryVisualizeTransferToPoint(player, visualTarget, itemType);
                }

                if (!playerItem.IsAir && playerItem.stack > 0)
                    blockedByFullPiggyBank = true;
            }

            if (coinsMoved > 0)
                NotifyCraftingInventoryChanged();

            return coinsMoved > 0;
        }
        finally
        {
            for (int i = 0; i < handles.Count; i++)
                handles[i].Dispose();
        }
    }

    public static bool SmartDepositNearby(
        Player player,
        AutoChestConfig config,
        out int itemsMoved,
        out int chestsTouched,
        out bool blockedByFullChests,
        out int coinsMovedToPiggyBank,
        out bool blockedByFullPiggyBank,
        bool sortAndNameTouched = true,
        bool includeCoinsToPiggyBank = true)
    {
        itemsMoved = 0;
        chestsTouched = 0;
        blockedByFullChests = false;
        coinsMovedToPiggyBank = 0;
        blockedByFullPiggyBank = false;

        if (player.IsNull || player.inventory.IsNull || IsMouseHoldingItem())
            return false;

        if (includeCoinsToPiggyBank && config.DepositCoinsToPiggyBank)
            DepositCoinsToPiggyBank(player, config, out coinsMovedToPiggyBank, out blockedByFullPiggyBank);

        if (Main.chest.IsNull)
            return coinsMovedToPiggyBank > 0;

        // Scan backpack FIRST so AutoDepositNearby/Depositar with an empty or all-favorited backpack
        // skips scanning all nearby chests and building snapshots entirely.
        GameArray<Item> inv = player.inventory;
        int end = Math.Min(BackpackEnd + 1, inv.Length);
        var depositableSlots = new List<(int Slot, ItemFacts Facts)>();
        var backpackFacts = new List<ItemFacts>();

        for (int slot = BackpackStart; slot < end; slot++)
        {
            Item playerItem = inv[slot];
            if (playerItem.IsNull || playerItem.IsAir || playerItem.favorited)
                continue;

            ItemFacts facts = ExtractFacts(playerItem);
            if (facts.IsEmpty || facts.IsCoin)
                continue;

            depositableSlots.Add((slot, facts));
            backpackFacts.Add(facts);
        }

        if (depositableSlots.Count == 0)
            return coinsMovedToPiggyBank > 0;

        List<int> candidateChests;
        if (IsMultiplayerClient)
        {
            if (player.chest < 0 || !IsValidWorldChest(player.chest, player))
                return coinsMovedToPiggyBank > 0;
            candidateChests = new List<int> { player.chest };
        }
        else
        {
            candidateChests = FindNearbyChests(player, config.NearbyChestRadius);
            if (candidateChests.Count == 0)
                return coinsMovedToPiggyBank > 0;
        }

        var snapshots = new List<DepositChestSnapshot>(candidateChests.Count);
        var snapshotMap = new Dictionary<int, DepositChestSnapshot>(candidateChests.Count);
        for (int i = 0; i < candidateChests.Count; i++)
        {
            DepositChestSnapshot snap = BuildChestSnapshot(candidateChests[i]);
            snapshots.Add(snap);
            snapshotMap[snap.ChestIndex] = snap;
        }

        Dictionary<ItemCategory, int>? categorySeeds = config.SmartDepositFillEmptyChests
            ? SortEngine.PlanSmartCategorySeeds(
                backpackFacts,
                snapshots,
                config.SmartDepositByChestName,
                config.SmartDepositByMatchingItem,
                config.SmartDepositByDominantCategory)
            : null;

        var touchedChests = new HashSet<int>();
        bool syncNet = Main.netMode != NetmodeID.SinglePlayer;

        for (int d = 0; d < depositableSlots.Count; d++)
        {
            int slot = depositableSlots[d].Slot;
            Item playerItem = inv[slot];
            if (playerItem.IsNull || playerItem.IsAir || playerItem.favorited)
                continue;

            ItemFacts facts = depositableSlots[d].Facts;
            ItemCategory itemCategory = ItemClassifier.Classify(in facts);

            List<DepositDecision> targets = SortEngine.RankDepositTargets(
                in facts,
                snapshots,
                config.SmartDepositByChestName,
                config.SmartDepositByMatchingItem,
                config.SmartDepositByDominantCategory,
                config.SmartDepositFillEmptyChests,
                categorySeeds);

            if (targets.Count == 0)
                continue;

            bool invSlotChanged = false;
            int lastPrefix = playerItem.prefix;

            for (int t = 0; t < targets.Count && !playerItem.IsAir && playerItem.stack > 0; t++)
            {
                int chestIdx = targets[t].ChestIndex;
                if (Main.chest.IsNull || chestIdx < 0 || chestIdx >= Main.chest.Length)
                    continue;

                Chest chest = Main.chest[chestIdx];
                if (chest.IsNull || chest.item.IsNull)
                    continue;

                int chestSize = EffectiveChestSize(chest);
                if (chestSize <= 0)
                    continue;

                DepositChestSnapshot snap = snapshotMap[chestIdx];
                int movedIntoThisChest = 0;

                // Pass 1: top up matching partial stacks (preserving raw.favorited).
                int limit = Math.Min(facts.MaxStack, short.MaxValue);
                if (limit > 1)
                {
                    for (int s = 0; s < chestSize && playerItem.stack > 0; s++)
                    {
                        ChestItem raw = chest.item[s];
                        if (raw.IsAir || raw.type != playerItem.type || raw.prefix != playerItem.prefix)
                            continue;
                        if (raw.stack >= limit)
                            continue;

                        Item existing = chest.GetItem(s);
                        if (existing.IsNull || existing.IsAir)
                            continue;

                        using var pin = new GameHandle(existing.Pointer);
                        existing.favorited = existing.favorited || raw.favorited;
                        if (!CanStackSafe(existing, playerItem))
                            continue;

                        int space = limit - existing.stack;
                        int transfer = Math.Min(space, playerItem.stack);
                        if (transfer <= 0) continue;

                        OnStackSafe(existing, playerItem, transfer);
                        existing.stack += transfer;
                        playerItem.stack -= transfer;
                        chest.SetItem(s, existing);
                        if (syncNet)
                            NetMessage.SendData(MessageID.SyncChestItem, -1, -1, default(NetworkText), chest.index, s, 0f, 0f, 0, 0, 0);

                        var key = (facts.Type, facts.Prefix);
                        if (snap.PartialFreeSpace.TryGetValue(key, out int prevFree))
                            snap.PartialFreeSpace[key] = Math.Max(0, prevFree - transfer);

                        movedIntoThisChest += transfer;
                        itemsMoved += transfer;
                        invSlotChanged = true;
                        touchedChests.Add(chestIdx);

                        if (playerItem.stack <= 0)
                        {
                            ClearToAir(playerItem);
                            break;
                        }
                    }
                }

                // Pass 2: place remainder into empty slots.
                if (!playerItem.IsAir && playerItem.stack > 0 && snap.EmptySlots > 0)
                {
                    for (int s = 0; s < chestSize && !playerItem.IsAir && playerItem.stack > 0; s++)
                    {
                        ChestItem raw = chest.item[s];
                        if (!raw.IsAir) continue;

                        int transfer = Math.Min(limit, playerItem.stack);
                        if (transfer <= 0) break;

                        if (transfer == playerItem.stack)
                        {
                            chest.SetItem(s, playerItem);
                            ClearToAir(playerItem);
                        }
                        else
                        {
                            Item copy = playerItem.Clone();
                            using var pin = new GameHandle(copy.Pointer);
                            copy.stack = transfer;
                            copy.favorited = false;
                            chest.SetItem(s, copy);
                            playerItem.stack -= transfer;
                        }

                        if (syncNet)
                            NetMessage.SendData(MessageID.SyncChestItem, -1, -1, default(NetworkText), chest.index, s, 0f, 0f, 0, 0, 0);

                        snap.EmptySlots = Math.Max(0, snap.EmptySlots - 1);
                        snap.OccupiedSlots++;
                        snap.ExistingTypes.Add(facts.Type);
                        snap.ExistingCategories.Add(itemCategory);
                        var key = (facts.Type, facts.Prefix);
                        snap.ExistingTypePrefixes.Add(key);
                        if (limit > 1 && transfer < limit)
                        {
                            snap.PartialFreeSpace.TryGetValue(key, out int prevFree);
                            snap.PartialFreeSpace[key] = prevFree + (limit - transfer);
                        }

                        movedIntoThisChest += transfer;
                        itemsMoved += transfer;
                        invSlotChanged = true;
                        touchedChests.Add(chestIdx);
                    }
                }

                if (movedIntoThisChest > 0)
                    TryVisualizeTransfer(player, chest, facts.Type);
            }

            if (invSlotChanged && syncNet)
            {
                NetMessage.SendData(
                    MessageID.SyncEquipment,
                    -1,
                    -1,
                    default(NetworkText),
                    player.whoAmI,
                    NetSlotInventory0 + slot,
                    playerItem.IsAir ? 0 : lastPrefix,
                    0f,
                    0,
                    0,
                    0);
            }
        }

        if (itemsMoved > 0)
            NotifyCraftingInventoryChanged();

        if (itemsMoved == 0 && depositableSlots.Count > 0)
        {
            bool sawNonIgnored = false;
            bool anySpaceForAnyItem = false;
            for (int i = 0; i < snapshots.Count && !anySpaceForAnyItem; i++)
            {
                DepositChestSnapshot snap = snapshots[i];
                if (snap.IsIgnored)
                    continue;
                sawNonIgnored = true;
                if (snap.EmptySlots > 0)
                {
                    anySpaceForAnyItem = true;
                    break;
                }
                for (int d = 0; d < depositableSlots.Count; d++)
                {
                    ItemFacts facts = depositableSlots[d].Facts;
                    if (snap.PartialFreeSpace.TryGetValue((facts.Type, facts.Prefix), out int free) && free > 0)
                    {
                        anySpaceForAnyItem = true;
                        break;
                    }
                }
            }
            blockedByFullChests = sawNonIgnored && !anySpaceForAnyItem;
        }

        if (sortAndNameTouched)
        {
            foreach (int chestIdx in touchedChests)
            {
                SortWorldChest(chestIdx, player, config);
                if (config.AutoNameChests)
                    TryAutoNameWorldChest(chestIdx, player, config, force: false);
            }
        }

        chestsTouched = touchedChests.Count;
        return itemsMoved > 0 || coinsMovedToPiggyBank > 0;
    }

    public static bool ConsolidateNearbyChests(Player player, AutoChestConfig config, out int stacksMerged, out int chestsTouched)
    {
        stacksMerged = 0;
        chestsTouched = 0;

        if (IsMultiplayerClient || player.IsNull || Main.chest.IsNull)
            return false;

        List<int> chestIndices = FindNearbyChests(player, config.NearbyChestRadius);
        if (chestIndices.Count < 2)
            return false;

        var candidates = new List<ChestStackSlot>();
        for (int i = 0; i < chestIndices.Count; i++)
        {
            int chestIdx = chestIndices[i];
            if (chestIdx < 0 || chestIdx >= Main.chest.Length)
                continue;

            Chest chest = Main.chest[chestIdx];
            if (chest.IsNull || chest.item.IsNull)
                continue;

            if (Registry.ClassifyChestRole(chest.x, chest.y, chest.name) is ChestRole.Ignored or ChestRole.ManualProtected)
                continue;

            int size = EffectiveChestSize(chest);
            List<ItemCategory> nameCats = ChestNameParser.ParseCategories(chest.name);

            for (int s = 0; s < size; s++)
            {
                ChestItem raw = chest.item[s];
                if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                    continue;
                if (config.RespectFavorites && raw.favorited)
                    continue;

                if (!TryExtractSampleFacts(chest, s, raw, out ItemFacts facts))
                    continue;

                int limit = Math.Min(facts.MaxStack, short.MaxValue);
                if (limit <= 1)
                    continue;

                ItemCategory cat = ItemClassifier.Classify(in facts);
                candidates.Add(new ChestStackSlot
                {
                    ChestIndex = chestIdx,
                    Slot = s,
                    Type = raw.type,
                    Prefix = raw.prefix,
                    Stack = raw.stack,
                    MaxStack = limit,
                    Favorited = config.RespectFavorites && raw.favorited,
                    NameMatchesCategory = nameCats.Contains(cat)
                });
            }
        }

        List<ConsolidationTransfer> transfers = SortEngine.PlanCrossChestConsolidation(candidates, short.MaxValue);
        if (transfers.Count == 0)
            return false;

        var touched = new HashSet<int>();
        bool syncNet = Main.netMode != NetmodeID.SinglePlayer;

        for (int i = 0; i < transfers.Count; i++)
        {
            ConsolidationTransfer tr = transfers[i];
            if (Main.chest.IsNull ||
                tr.SourceChestIndex < 0 || tr.SourceChestIndex >= Main.chest.Length ||
                tr.TargetChestIndex < 0 || tr.TargetChestIndex >= Main.chest.Length)
                continue;

            Chest srcChest = Main.chest[tr.SourceChestIndex];
            Chest dstChest = Main.chest[tr.TargetChestIndex];
            if (srcChest.IsNull || srcChest.item.IsNull || dstChest.IsNull || dstChest.item.IsNull)
                continue;

            if (tr.SourceSlot < 0 || tr.SourceSlot >= EffectiveChestSize(srcChest) ||
                tr.TargetSlot < 0 || tr.TargetSlot >= EffectiveChestSize(dstChest))
                continue;

            ChestItem srcRaw = srcChest.item[tr.SourceSlot];
            ChestItem dstRaw = dstChest.item[tr.TargetSlot];
            if (srcRaw.IsAir || dstRaw.IsAir)
                continue;
            if (config.RespectFavorites && (srcRaw.favorited || dstRaw.favorited))
                continue;

            Item srcItem = srcChest.GetItem(tr.SourceSlot);
            Item dstItem = dstChest.GetItem(tr.TargetSlot);
            if (srcItem.IsNull || srcItem.IsAir || dstItem.IsNull || dstItem.IsAir)
                continue;

            using var pinSrc = new GameHandle(srcItem.Pointer);
            using var pinDst = new GameHandle(dstItem.Pointer);

            srcItem.favorited = srcItem.favorited || srcRaw.favorited;
            dstItem.favorited = dstItem.favorited || dstRaw.favorited;
            if (config.RespectFavorites && (srcItem.favorited || dstItem.favorited))
                continue;

            if (srcItem.type != dstItem.type || srcItem.prefix != dstItem.prefix)
                continue;
            if (!CanStackSafe(dstItem, srcItem))
                continue;

            int limit = Math.Min(dstItem.maxStack, short.MaxValue);
            int actualMove = Math.Min(Math.Min(tr.Amount, limit - dstItem.stack), srcItem.stack);
            if (actualMove <= 0)
                continue;

            OnStackSafe(dstItem, srcItem, actualMove);
            dstItem.stack += actualMove;
            srcItem.stack -= actualMove;
            dstChest.SetItem(tr.TargetSlot, dstItem);

            if (srcItem.stack <= 0)
            {
                ClearToAir(srcItem);
                stacksMerged++;
            }
            srcChest.SetItem(tr.SourceSlot, srcItem);

            if (syncNet)
            {
                NetMessage.SendData(MessageID.SyncChestItem, -1, -1, default(NetworkText), dstChest.index, tr.TargetSlot, 0f, 0f, 0, 0, 0);
                NetMessage.SendData(MessageID.SyncChestItem, -1, -1, default(NetworkText), srcChest.index, tr.SourceSlot, 0f, 0f, 0, 0, 0);
            }

            touched.Add(tr.SourceChestIndex);
            touched.Add(tr.TargetChestIndex);
        }

        if (touched.Count > 0)
            NotifyCraftingInventoryChanged();

        chestsTouched = touched.Count;
        return touched.Count > 0;
    }

    public static bool TryAutoNameWorldChest(
        int chestIndex,
        Player player,
        AutoChestConfig config,
        bool force = false,
        bool allowUpdateExisting = true)
    {
        if (!IsValidWorldChest(chestIndex, player))
            return false;

        Chest chest = Main.chest[chestIndex];
        if (chest.IsNull || chest.item.IsNull)
            return false;

        string currentName = chest.name ?? "";
        ChestRole role = Registry.ClassifyChestRole(chest.x, chest.y, currentName);
        if (!ChestNamer.CanAutoRenameRole(role, currentName, config.UpdateAutoNamedChests, force, allowUpdateExisting))
            return false;

        int size = EffectiveChestSize(chest);
        var factsList = new List<ItemFacts>(size);
        for (int s = 0; s < size; s++)
        {
            ChestItem raw = chest.item[s];
            if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                continue;

            Item expanded = chest.GetItem(s);
            if (!expanded.IsNull && !expanded.IsAir)
            {
                using var pin = new GameHandle(expanded.Pointer);
                ItemFacts expandedFacts = ExtractFacts(expanded);
                if (!expandedFacts.IsEmpty)
                {
                    factsList.Add(expandedFacts);
                    continue;
                }
            }

            if (TryExtractSampleFacts(chest, s, raw, out ItemFacts facts))
                factsList.Add(facts);
        }

        string? suggested = ChestNamer.SuggestName(factsList, IsPortugueseCulture());
        if (string.IsNullOrEmpty(suggested))
        {
            if (currentName.Length > 0 &&
                (force || (role == ChestRole.AutoManaged && config.UpdateAutoNamedChests && allowUpdateExisting)))
            {
                SetChestName(chest, player, "");
                Registry.Remove(chest.x, chest.y);
                return true;
            }
            return false;
        }

        suggested = ChestNamer.ResolveAutoName(currentName, suggested);

        if (suggested.Length > Chest.MaxNameLength)
            suggested = suggested.Substring(0, Chest.MaxNameLength);

        if (string.Equals(currentName, suggested, StringComparison.Ordinal))
        {
            if (role == ChestRole.AutoManaged || force || string.IsNullOrWhiteSpace(currentName))
                Registry.RecordAutoName(chest.x, chest.y, suggested);
            return false;
        }

        SetChestName(chest, player, suggested);
        Registry.RecordAutoName(chest.x, chest.y, chest.name);
        return true;
    }

    public static bool AutoNameNearbyChests(Player player, AutoChestConfig config, bool force, out int chestsNamed, out int nearbyCount)
    {
        chestsNamed = 0;
        nearbyCount = 0;

        if (IsMultiplayerClient)
        {
            if (player.chest >= 0)
            {
                nearbyCount = 1;
                if (TryAutoNameWorldChest(player.chest, player, config, force))
                {
                    chestsNamed = 1;
                    return true;
                }
            }
            return false;
        }

        List<int> nearby = FindNearbyChests(player, config.NearbyChestRadius);
        nearbyCount = nearby.Count;
        for (int i = 0; i < nearby.Count; i++)
        {
            if (TryAutoNameWorldChest(nearby[i], player, config, force))
                chestsNamed++;
        }

        return chestsNamed > 0;
    }

    static bool RebalanceRoom(
        Player player,
        AutoChestConfig config,
        List<int> nearby,
        out int itemsDeposited,
        out int chestsSorted,
        out int stacksConsolidated,
        out int chestsNamed,
        out bool blockedByFullChests)
    {
        itemsDeposited = 0;
        chestsSorted = 0;
        stacksConsolidated = 0;
        chestsNamed = 0;
        blockedByFullChests = false;

        if (player.IsNull || Main.chest.IsNull)
            return false;

        var handles = new List<GameHandle>(nearby.Count * 16);
        try
        {
            var chestInputs = new List<RoomChestInput<Item>>(nearby.Count);
            for (int i = 0; i < nearby.Count; i++)
            {
                int chestIdx = nearby[i];
                if (chestIdx < 0 || chestIdx >= Main.chest.Length)
                    continue;

                Chest chest = Main.chest[chestIdx];
                if (chest.IsNull || chest.item.IsNull)
                    continue;

                string chestName = chest.name ?? "";
                ChestRole role = Registry.ClassifyChestRole(chest.x, chest.y, chestName);
                if (role is ChestRole.Ignored or ChestRole.ManualProtected)
                    continue;

                int size = EffectiveChestSize(chest);
                if (size <= 0)
                    continue;

                var slots = new SlotEntry<Item>[size];

                for (int s = 0; s < size; s++)
                {
                    ChestItem raw = chest.item[s];
                    if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                    {
                        slots[s] = new SlotEntry<Item>(s, default, default, 0, true, false);
                        continue;
                    }

                    Item expanded = chest.GetItem(s);
                    if (expanded.IsNull || expanded.IsAir)
                    {
                        slots[s] = new SlotEntry<Item>(s, default, default, 0, true, false);
                        continue;
                    }

                    handles.Add(new GameHandle(expanded.Pointer));
                    bool fav = expanded.favorited || raw.favorited;
                    expanded.favorited = fav;
                    ItemFacts facts = ExtractFacts(expanded);
                    slots[s] = new SlotEntry<Item>(s, expanded, facts, expanded.stack, false, config.RespectFavorites && fav);
                }

                chestInputs.Add(new RoomChestInput<Item>
                {
                    ChestIndex = chestIdx,
                    X = chest.x,
                    Y = chest.y,
                    Capacity = size,
                    Role = role,
                    Name = chestName,
                    NameCategories = role == ChestRole.ManualTagged
                        ? ChestNameParser.ParseCategories(chestName)
                        : new List<ItemCategory>(),
                    Slots = slots
                });
            }

            if (chestInputs.Count == 0)
                return false;

            var backpackInputs = new List<BackpackItemInput<Item>>();
            GameArray<Item> inv = player.inventory;
            if (config.RoomActionDepositsBackpack && !IsMouseHoldingItem() && !inv.IsNull)
            {
                int end = Math.Min(BackpackEnd + 1, inv.Length);
                for (int slot = BackpackStart; slot < end; slot++)
                {
                    Item item = inv[slot];
                    if (item.IsNull || item.IsAir || item.favorited)
                        continue;

                    handles.Add(new GameHandle(item.Pointer));
                    ItemFacts facts = ExtractFacts(item);
                    if (facts.IsEmpty || facts.IsCoin)
                        continue;

                    backpackInputs.Add(new BackpackItemInput<Item>(slot, item, facts, item.stack));
                }
            }

            SortOptions options = BuildOptions(config, short.MaxValue);
            GlobalRoomRebalancePlan<Item> plan = SortEngine.PlanGlobalRoomRebalance(
                chestInputs,
                backpackInputs,
                options,
                IsPortugueseCulture(),
                CanStackSafe);

            Item? airItem = null;
            bool syncNet = Main.netMode != NetmodeID.SinglePlayer;

            // Step 1a: Clone backpack/split items and invoke ItemLoader.OnStack before mutating any item stacks.
            var preparedClones = new Dictionary<(int ChestIdx, int Slot), Item>();
            for (int c = 0; c < plan.Chests.Count; c++)
            {
                ChestRebalancePlan<Item> chestPlan = plan.Chests[c];
                if (!chestPlan.Changed)
                    continue;

                int size = chestPlan.Slots.Length;
                for (int s = 0; s < size; s++)
                {
                    ChestRebalanceSlot<Item> target = chestPlan.Slots[s];
                    if (target.Locked || target.IsEmpty || target.Item.IsNull)
                        continue;

                    Item destItem = target.Item;
                    if (target.FromBackpack || target.NeedsClone)
                    {
                        destItem = target.Item.Clone();
                        handles.Add(new GameHandle(destItem.Pointer));
                        destItem.favorited = false;
                        preparedClones[(chestPlan.ChestIndex, s)] = destItem;
                    }

                    for (int m = 0; m < target.MergeSources.Count; m++)
                    {
                        StackMergeSource<Item> src = target.MergeSources[m];
                        OnStackSafe(destItem, src.Source, src.Amount);
                    }
                }
            }

            // Step 1b: Write all chest changes before modifying backpack slots (prevents any pointer aliasing).
            for (int c = 0; c < plan.Chests.Count; c++)
            {
                ChestRebalancePlan<Item> chestPlan = plan.Chests[c];
                if (!chestPlan.Changed)
                    continue;

                if (Main.chest.IsNull || chestPlan.ChestIndex < 0 || chestPlan.ChestIndex >= Main.chest.Length)
                    continue;

                Chest chest = Main.chest[chestPlan.ChestIndex];
                if (chest.IsNull || chest.item.IsNull)
                    continue;

                int effectiveSize = EffectiveChestSize(chest);
                int size = Math.Min(chestPlan.Slots.Length, effectiveSize);
                for (int s = 0; s < size; s++)
                {
                    ChestRebalanceSlot<Item> target = chestPlan.Slots[s];
                    if (target.Locked)
                        continue;

                    if (target.IsEmpty || target.Item.IsNull)
                    {
                        if (airItem == null)
                        {
                            Item created = new Item(0);
                            ClearToAir(created);
                            handles.Add(new GameHandle(created.Pointer));
                            airItem = created;
                        }

                        chest.SetItem(s, airItem.Value);
                    }
                    else
                    {
                        int clampedStack = Math.Clamp(target.Stack, 1, short.MaxValue);
                        if (preparedClones.TryGetValue((chestPlan.ChestIndex, s), out Item copy))
                        {
                            copy.stack = clampedStack;
                            copy.favorited = false;
                            chest.SetItem(s, copy);
                        }
                        else
                        {
                            Item item = target.Item;
                            if (item.stack != clampedStack)
                                item.stack = clampedStack;
                            chest.SetItem(s, item);
                        }
                    }

                    if (syncNet)
                        NetMessage.SendData(MessageID.SyncChestItem, -1, -1, default(NetworkText), chest.index, s, 0f, 0f, 0, 0, 0);
                }

                chestsSorted++;
            }

            // Step 2: Update backpack slots & emit transfer visuals (capped for performance).
            int visualCount = 0;
            if (!inv.IsNull)
            {
                for (int b = 0; b < plan.BackpackOutcomes.Count; b++)
                {
                    BackpackSlotOutcome outcome = plan.BackpackOutcomes[b];
                    if (outcome.RemainingStack == outcome.OriginalStack)
                        continue;

                    Item playerItem = inv[outcome.BackpackSlot];
                    if (playerItem.IsNull)
                        continue;

                    int itemType = playerItem.type;
                    int lastPrefix = playerItem.prefix;

                    if (outcome.RemainingStack <= 0)
                        ClearToAir(playerItem);
                    else
                        playerItem.stack = outcome.RemainingStack;

                    if (syncNet)
                    {
                        NetMessage.SendData(
                            MessageID.SyncEquipment,
                            -1,
                            -1,
                            default(NetworkText),
                            player.whoAmI,
                            NetSlotInventory0 + outcome.BackpackSlot,
                            playerItem.IsAir ? 0 : lastPrefix,
                            0f,
                            0,
                            0,
                            0);
                    }

                    if (visualCount < MaxVisualTransfersPerRoom &&
                        !Main.chest.IsNull &&
                        outcome.TargetChestIndex >= 0 &&
                        outcome.TargetChestIndex < Main.chest.Length)
                    {
                        Chest targetChest = Main.chest[outcome.TargetChestIndex];
                        if (!targetChest.IsNull)
                        {
                            TryVisualizeTransfer(player, targetChest, itemType);
                            visualCount++;
                        }
                    }
                }
            }

            // Step 3: Update names on AutoManaged chests only.
            if (config.AutoNameChests && !Main.chest.IsNull)
            {
                for (int c = 0; c < plan.Chests.Count; c++)
                {
                    ChestRebalancePlan<Item> chestPlan = plan.Chests[c];
                    if (chestPlan.Role != ChestRole.AutoManaged || chestPlan.SuggestedAutoName == null)
                        continue;

                    if (chestPlan.ChestIndex < 0 || chestPlan.ChestIndex >= Main.chest.Length)
                        continue;

                    Chest chest = Main.chest[chestPlan.ChestIndex];
                    if (chest.IsNull)
                        continue;

                    string currentName = chest.name ?? "";
                    string suggested = chestPlan.SuggestedAutoName;
                    if (suggested.Length > Chest.MaxNameLength)
                        suggested = suggested.Substring(0, Chest.MaxNameLength);

                    if (suggested.Length == 0)
                    {
                        if (currentName.Length > 0 && config.UpdateAutoNamedChests)
                        {
                            SetChestName(chest, player, "");
                            Registry.Remove(chest.x, chest.y);
                            chestsNamed++;
                        }
                        continue;
                    }

                    if (currentName.Length > 0 && !config.UpdateAutoNamedChests)
                        continue;

                    if (!string.Equals(currentName, suggested, StringComparison.Ordinal))
                    {
                        SetChestName(chest, player, suggested);
                        Registry.RecordAutoName(chest.x, chest.y, chest.name);
                        chestsNamed++;
                    }
                    else
                    {
                        Registry.RecordAutoName(chest.x, chest.y, currentName);
                    }
                }
            }

            itemsDeposited = plan.ItemsDepositedFromBackpack;
            stacksConsolidated = plan.StacksMerged;
            blockedByFullChests = plan.BlockedByFullChests;

            if (itemsDeposited > 0 || chestsSorted > 0 || stacksConsolidated > 0)
                NotifyCraftingInventoryChanged();

            return itemsDeposited > 0 || chestsSorted > 0 || stacksConsolidated > 0 || chestsNamed > 0;
        }
        finally
        {
            for (int i = 0; i < handles.Count; i++)
                handles[i].Dispose();
        }
    }

    public static bool OrganizeNearbyChests(
        Player player,
        AutoChestConfig config,
        bool forceConsolidate,
        out int itemsDeposited,
        out int chestsSorted,
        out int stacksConsolidated,
        out int chestsNamed,
        out int nearbyCount,
        out bool blockedByFullChests,
        out int coinsMovedToPiggyBank,
        out bool blockedByFullPiggyBank)
    {
        itemsDeposited = 0;
        chestsSorted = 0;
        stacksConsolidated = 0;
        chestsNamed = 0;
        nearbyCount = 0;
        blockedByFullChests = false;
        coinsMovedToPiggyBank = 0;
        blockedByFullPiggyBank = false;

        if (config.RoomActionDepositsBackpack && config.DepositCoinsToPiggyBank && !IsMouseHoldingItem())
            DepositCoinsToPiggyBank(player, config, out coinsMovedToPiggyBank, out blockedByFullPiggyBank);

        if (IsMultiplayerClient)
        {
            if (player.chest != -1)
            {
                nearbyCount = 1;
                if (player.chest >= 0 && config.RoomActionDepositsBackpack && !IsMouseHoldingItem())
                {
                    SmartDepositNearby(
                        player,
                        config,
                        out itemsDeposited,
                        out _,
                        out blockedByFullChests,
                        out _,
                        out _,
                        sortAndNameTouched: false,
                        includeCoinsToPiggyBank: false);
                }
                if (SortOpenContainer(player, config))
                    chestsSorted = 1;
                if (player.chest >= 0 && config.AutoNameChests && TryAutoNameWorldChest(player.chest, player, config, force: false))
                    chestsNamed = 1;
                return itemsDeposited > 0 || chestsSorted > 0 || chestsNamed > 0 || coinsMovedToPiggyBank > 0;
            }
            return coinsMovedToPiggyBank > 0;
        }

        List<int> nearby = FindNearbyChests(player, config.NearbyChestRadius);
        nearbyCount = nearby.Count;
        if (nearby.Count == 0)
            return coinsMovedToPiggyBank > 0;

        if (config.GlobalRoomRebalance)
        {
            bool rebalanced = RebalanceRoom(
                player,
                config,
                nearby,
                out itemsDeposited,
                out chestsSorted,
                out stacksConsolidated,
                out chestsNamed,
                out blockedByFullChests);
            return rebalanced || coinsMovedToPiggyBank > 0;
        }

        if (config.RoomActionDepositsBackpack && !IsMouseHoldingItem())
        {
            SmartDepositNearby(
                player,
                config,
                out itemsDeposited,
                out _,
                out blockedByFullChests,
                out _,
                out _,
                sortAndNameTouched: false,
                includeCoinsToPiggyBank: false);
        }

        if (forceConsolidate || config.ConsolidateAcrossChests)
            ConsolidateNearbyChests(player, config, out stacksConsolidated, out _);

        for (int i = 0; i < nearby.Count; i++)
        {
            int chestIdx = nearby[i];
            if (SortWorldChest(chestIdx, player, config))
                chestsSorted++;
            if (config.AutoNameChests && TryAutoNameWorldChest(chestIdx, player, config, force: false))
                chestsNamed++;
        }

        return itemsDeposited > 0 || chestsSorted > 0 || stacksConsolidated > 0 || chestsNamed > 0 || coinsMovedToPiggyBank > 0;
    }

    public static List<ItemSearchMatch> SearchNearbyChests(Player player, AutoChestConfig config, string query)
    {
        if (player.IsNull || Main.chest.IsNull || string.IsNullOrWhiteSpace(query))
            return new List<ItemSearchMatch>();

        List<int> candidates;
        if (IsMultiplayerClient)
        {
            if (player.chest < 0 || !IsValidWorldChest(player.chest, player, allowIgnored: true))
                return new List<ItemSearchMatch>();
            candidates = new List<int> { player.chest };
        }
        else
        {
            int radius = Math.Max(config.NearbyChestRadius, config.CraftingChestRadius);
            candidates = FindNearbyChests(player, radius, allowIgnored: true);
        }

        var inputs = new List<ItemSearchChestInput>(candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            int chestIdx = candidates[i];
            if (chestIdx < 0 || chestIdx >= Main.chest.Length)
                continue;

            Chest chest = Main.chest[chestIdx];
            if (chest.IsNull || chest.item.IsNull)
                continue;

            int size = EffectiveChestSize(chest);
            var items = new List<(string ItemName, int Stack)>();
            for (int s = 0; s < size; s++)
            {
                ChestItem raw = chest.item[s];
                if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                    continue;

                if (TryExtractSampleFacts(chest, s, raw, out ItemFacts facts) && !string.IsNullOrWhiteSpace(facts.Name))
                    items.Add((facts.Name, raw.stack));
            }

            if (items.Count > 0)
            {
                inputs.Add(new ItemSearchChestInput
                {
                    ChestIndex = chestIdx,
                    X = chest.x,
                    Y = chest.y,
                    Name = chest.name ?? "",
                    Items = items
                });
            }
        }

        int playerTileX = (int)(player.Center.X / 16f);
        int playerTileY = (int)(player.Center.Y / 16f);
        return SortEngine.SearchChests(query, playerTileX, playerTileY, inputs, IsPortugueseCulture());
    }

    static List<int> GetExtendedCraftingCandidateChests(
        GameArray<Chest> chests,
        Player player,
        float centerX,
        float centerY,
        int radius)
    {
        int px = (int)(centerX / 16f);
        int py = (int)(centerY / 16f);
        long nowMs = Environment.TickCount64;

        if (hasExtCraftChestCacheMs &&
            cachedExtCraftRadius == radius &&
            cachedExtCraftMutationGen == mutationGeneration &&
            Math.Abs(px - cachedExtCraftTileX) <= 2 &&
            Math.Abs(py - cachedExtCraftTileY) <= 2 &&
            unchecked(nowMs - lastExtCraftChestCacheMs) < ExtendedCraftChestCacheMs)
        {
            return cachedExtCraftChestIndices;
        }

        cachedExtCraftChestIndices.Clear();
        int limit = Math.Min(Main.maxChests, chests.Length);
        int maxTilesX = Main.maxTilesX;
        int maxTilesY = Main.maxTilesY;
        bool isSinglePlayer = Main.netMode == NetmodeID.SinglePlayer;
        int playerWhoAmI = player.whoAmI;
        // Include a 6-tile margin so ±2 tile movement before cache expiry never misses a chest entering radius.
        int box = radius + 6;

        for (int i = 0; i < limit; i++)
        {
            Chest chest = chests[i];
            if (chest.IsNull)
                continue;

            int cx = chest.x;
            int cy = chest.y;
            if (cx < 0 || cy < 0 || cx >= maxTilesX || cy >= maxTilesY)
                continue;

            // Cheap integer bounding-box check FIRST before expensive IsLocked / UsingChest / GameString calls.
            if (Math.Abs(cx - px) > box || Math.Abs(cy - py) > box)
                continue;

            if (chest.item.IsNull)
                continue;

            if (Chest.IsLocked(cx, cy))
                continue;

            if (!isSinglePlayer)
            {
                int usingPlayer = Chest.UsingChest(i);
                if (usingPlayer >= 0 && usingPlayer != playerWhoAmI)
                    continue;
            }

            if (ChestNameParser.IsIgnored(chest.name))
                continue;

            cachedExtCraftChestIndices.Add(i);
        }

        cachedExtCraftTileX = px;
        cachedExtCraftTileY = py;
        cachedExtCraftRadius = radius;
        cachedExtCraftMutationGen = mutationGeneration;
        hasExtCraftChestCacheMs = true;
        lastExtCraftChestCacheMs = nowMs;
        return cachedExtCraftChestIndices;
    }

    public static IEnumerable<Item> CollectExtendedCraftingMaterials(
        Player player,
        AutoChestConfig config,
        out ModPlayer.ItemConsumedCallback? itemConsumedCallback)
    {
        itemConsumedCallback = null;
        ReleaseExtendedCraftPins();

        if (!Main.playerInventory || IsMultiplayerClient || Main.gameMenu || Main.dedServ || player.IsNull || player.dead || !player.active)
            return Array.Empty<Item>();

        GameArray<Chest> chests = Main.chest;
        if (chests.IsNull)
            return Array.Empty<Item>();

        if (!config.ExtendCraftingChestRange || config.CraftingChestRadius <= 37)
            return Array.Empty<Item>();

        float posX = player.position.X;
        float posY = player.position.Y;
        float centerX = player.Center.X;
        float centerY = player.Center.Y;
        int radius = Math.Clamp(config.CraftingChestRadius, 40, 150);
        int openChest = player.chest;
        int limit = Math.Min(Main.maxChests, chests.Length);
        List<int> candidates = GetExtendedCraftingCandidateChests(chests, player, centerX, centerY, radius);

        if (candidates.Count == 0)
            return Array.Empty<Item>();

        var materials = new List<Item>();
        var slotMap = new List<(int ChestIndex, int Slot, int ExpectedType, int ExpectedPrefix, int ExpectedStack)>();
        int chestsAdded = 0;

        for (int c = 0; c < candidates.Count && chestsAdded < MaxExtendedCraftingChests && materials.Count < MaxExtendedCraftingSlots; c++)
        {
            int i = candidates[c];
            if (i == openChest || i < 0 || i >= limit)
                continue;

            Chest chest = chests[i];
            if (chest.IsNull)
                continue;

            if (!CraftingRangeHelper.IsInExtendedCraftingBand(posX, posY, centerX, centerY, chest.x, chest.y, radius))
                continue;

            GameArray<ChestItem> chestItems = chest.item;
            if (chestItems.IsNull)
                continue;

            int size = EffectiveChestSize(chest);
            bool anyFromChest = false;
            for (int s = 0; s < size && materials.Count < MaxExtendedCraftingSlots; s++)
            {
                ChestItem raw = chestItems[s];
                if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                    continue;

                Item expanded = chest.GetItem(s);
                if (expanded.IsNull || expanded.IsAir)
                    continue;

                extendedCraftPins.Add(new GameHandle(expanded.Pointer));
                expanded.favorited = expanded.favorited || raw.favorited;
                materials.Add(expanded);
                slotMap.Add((i, s, raw.type, raw.prefix, raw.stack));
                anyFromChest = true;
            }

            if (anyFromChest)
                chestsAdded++;
        }

        if (materials.Count == 0)
        {
            ReleaseExtendedCraftPins();
            return Array.Empty<Item>();
        }

        int capturedGeneration = mutationGeneration;

        itemConsumedCallback = (item, index) =>
        {
            if (IsMultiplayerClient || mutationGeneration != capturedGeneration || item.IsNull || Main.chest.IsNull)
                return;

            if ((uint)index >= (uint)slotMap.Count)
                return;

            var (chestIdx, slot, expectedType, expectedPrefix, expectedStack) = slotMap[index];
            if (chestIdx < 0 || chestIdx >= Main.maxChests || chestIdx >= Main.chest.Length)
                return;

            Chest targetChest = Main.chest[chestIdx];
            if (targetChest.IsNull || targetChest.item.IsNull)
                return;

            if (slot < 0 || slot >= EffectiveChestSize(targetChest))
                return;

            ChestItem currentRaw = targetChest.item[slot];
            if (currentRaw.IsAir ||
                currentRaw.type != expectedType ||
                currentRaw.prefix != expectedPrefix ||
                currentRaw.stack != expectedStack)
            {
                return;
            }

            if (item.IsAir)
                item.favorited = false;
            else
                item.favorited = item.favorited || currentRaw.favorited;

            targetChest.SetItem(slot, item);
            int newStack = item.IsAir ? 0 : item.stack;
            slotMap[index] = (chestIdx, slot, expectedType, expectedPrefix, newStack);

            if ((Main.netMode & NetmodeID.Server) != 0)
                NetMessage.SendData(MessageID.SyncChestItem, -1, -1, default(NetworkText), chestIdx, slot, 0f, 0f, 0, 0, 0);
        };

        return materials;
    }

    public static int ComputeExtendedCraftingChestSignature(Player player, AutoChestConfig config)
    {
        if (!Main.playerInventory || IsMultiplayerClient || Main.gameMenu || Main.dedServ || player.IsNull || player.dead || !player.active)
            return 0;

        GameArray<Chest> chests = Main.chest;
        if (chests.IsNull)
            return 0;

        if (!config.ExtendCraftingChestRange || config.CraftingChestRadius <= 37)
            return 0;

        float posX = player.position.X;
        float posY = player.position.Y;
        float centerX = player.Center.X;
        float centerY = player.Center.Y;
        int radius = Math.Clamp(config.CraftingChestRadius, 40, 150);
        int openChest = player.chest;
        int limit = Math.Min(Main.maxChests, chests.Length);
        List<int> candidates = GetExtendedCraftingCandidateChests(chests, player, centerX, centerY, radius);

        unchecked
        {
            int hash = 17;
            hash = hash * 31 + mutationGeneration;
            int chestsSeen = 0;
            int slotsSeen = 0;

            for (int c = 0; c < candidates.Count && chestsSeen < MaxExtendedCraftingChests && slotsSeen < MaxExtendedCraftingSlots; c++)
            {
                int i = candidates[c];
                if (i == openChest || i < 0 || i >= limit)
                    continue;

                Chest chest = chests[i];
                if (chest.IsNull)
                    continue;

                int cx = chest.x;
                int cy = chest.y;
                if (!CraftingRangeHelper.IsInExtendedCraftingBand(posX, posY, centerX, centerY, cx, cy, radius))
                    continue;

                GameArray<ChestItem> chestItems = chest.item;
                if (chestItems.IsNull)
                    continue;

                int size = EffectiveChestSize(chest);
                bool anyInChest = false;
                hash = hash * 31 + i;
                hash = hash * 31 + cx;
                hash = hash * 31 + cy;

                for (int s = 0; s < size && slotsSeen < MaxExtendedCraftingSlots; s++)
                {
                    ChestItem raw = chestItems[s];
                    if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                        continue;

                    anyInChest = true;
                    slotsSeen++;
                    hash = hash * 31 + s;
                    hash = hash * 31 + raw.type;
                    hash = hash * 31 + raw.stack;
                    hash = hash * 31 + raw.prefix;
                }

                if (anyInChest)
                    chestsSeen++;
            }
            return hash;
        }
    }

    public static int ComputeBackpackSignature(Player player)
    {
        if (player.IsNull || player.inventory.IsNull)
            return 0;

        GameArray<Item> inv = player.inventory;
        int end = Math.Min(BackpackEnd + 1, inv.Length);
        unchecked
        {
            int hash = 17;
            for (int i = BackpackStart; i < end; i++)
            {
                Item item = inv[i];
                if (item.IsNull || item.IsAir)
                {
                    hash = hash * 31;
                }
                else
                {
                    hash = hash * 31 + item.type;
                    hash = hash * 31 + item.stack;
                    hash = hash * 31 + item.prefix;
                }
            }
            return hash;
        }
    }

    public static int ComputeWorldChestSignature(int chestIndex)
    {
        if (chestIndex < 0 || chestIndex >= Main.maxChests || Main.chest.IsNull || chestIndex >= Main.chest.Length)
            return 0;

        Chest chest = Main.chest[chestIndex];
        if (chest.IsNull || chest.item.IsNull)
            return 0;

        int size = EffectiveChestSize(chest);
        unchecked
        {
            int hash = 17;
            for (int s = 0; s < size; s++)
            {
                ChestItem raw = chest.item[s];
                if (raw.IsAir || raw.type <= 0 || raw.stack <= 0)
                {
                    hash = hash * 31;
                }
                else
                {
                    hash = hash * 31 + raw.type;
                    hash = hash * 31 + raw.stack;
                    hash = hash * 31 + raw.prefix;
                    hash = hash * 31 + (raw.favorited ? 1 : 0);
                }
            }
            return hash;
        }
    }

    static bool CanStackSafe(Item destination, Item source)
    {
        try
        {
            return ItemLoader.CanStack(destination, source);
        }
        catch
        {
            return true;
        }
    }

    public static void OnStackSafe(Item destination, Item source, int amount)
    {
        if (destination.IsNull || source.IsNull || amount <= 0)
            return;

        try
        {
            ItemLoader.OnStack(destination, source, amount);
        }
        catch
        {
            // Never abort container operations if a third-party ModItem/GlobalItem.OnStack throws.
        }
    }

    static void TryVisualizeTransfer(Player player, Chest chest, int itemType)
    {
        TryVisualizeTransferToPoint(player, new Vector2(chest.x * 16f + 16f, chest.y * 16f + 16f), itemType);
    }

    static void TryVisualizeTransferToPoint(Player player, Vector2 targetWorldPos, int itemType)
    {
        try
        {
            Chest.VisualizeChestTransfer(player.Center, targetWorldPos, itemType, Chest.ItemTransferVisualizationSettings.PlayerToChest);
        }
        catch
        {
            // Purely cosmetic visual feedback; never break deposits if unavailable.
        }
    }

    public static bool IsPortugueseCulture()
    {
        try
        {
            string culture = Language.ActiveCulture.Name ?? "";
            return culture.StartsWith("pt", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return true;
        }
    }
}
