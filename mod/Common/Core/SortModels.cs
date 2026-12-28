using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AutoChestOrganizerMod.Common.Core;

public enum SortMode
{
    Category = 0,
    Rarity = 1,
    Value = 2,
    Name = 3,
    ItemID = 4
}

public static class ToolsDockLayout
{
    public const float Margin = 4f;
    public const float Gap = 6f;

    public static (float X, float Y) ComputeAnchor(
        int regionX,
        int regionY,
        int regionWidth,
        int regionHeight,
        float panelWidth,
        float panelHeight,
        float screenWidth,
        float screenHeight)
    {
        float sw = Math.Max(panelWidth + Margin * 2f, screenWidth);
        float sh = Math.Max(panelHeight + Margin * 2f, screenHeight);
        float maxX = Math.Max(Margin, sw - panelWidth - Margin);
        float maxY = Math.Max(Margin, sh - panelHeight - Margin);

        float belowY = regionY + regionHeight + Gap;
        if (belowY + panelHeight <= sh - Margin)
            return (Math.Clamp(regionX, Margin, maxX), Math.Clamp(belowY, Margin, maxY));

        float aboveY = regionY - panelHeight - Gap;
        if (aboveY >= Margin)
            return (Math.Clamp(regionX, Margin, maxX), Math.Clamp(aboveY, Margin, maxY));

        float rightX = regionX + regionWidth + Gap;
        if (rightX + panelWidth <= sw - Margin)
            return (Math.Clamp(rightX, Margin, maxX), Math.Clamp(regionY, Margin, maxY));

        return (Math.Clamp(regionX, Margin, maxX), Math.Clamp(belowY, Margin, maxY));
    }
}

public enum ItemCategory
{
    Weapons = 0,
    Tools = 1,
    Armor = 2,
    Accessories = 3,
    VanityAndDyes = 4,
    AmmoAndExplosives = 5,
    PotionsAndFood = 6,
    MountsAndPets = 7,
    Fishing = 8,
    OresAndBars = 9,
    HerbsAndSeeds = 10,
    BlocksAndWalls = 11,
    FurnitureAndStations = 12,
    TrophiesAndBanners = 13,
    Materials = 14,
    Coins = 15,
    Misc = 16
}

public enum ChestRole
{
    AutoManaged = 0,
    ManualTagged = 1,
    ManualProtected = 2,
    Ignored = 3
}

public readonly struct ItemFacts
{
    public int Type { get; init; }
    public int Stack { get; init; }
    public int MaxStack { get; init; }
    public int Prefix { get; init; }
    public bool Favorited { get; init; }
    public int Rarity { get; init; }
    public int Value { get; init; }
    public int Damage { get; init; }
    public int Defense { get; init; }
    public int Pick { get; init; }
    public int Axe { get; init; }
    public int Hammer { get; init; }
    public int FishingPole { get; init; }
    public int Bait { get; init; }
    public bool Accessory { get; init; }
    public bool Vanity { get; init; }
    public int HeadSlot { get; init; }
    public int BodySlot { get; init; }
    public int LegSlot { get; init; }
    public int Dye { get; init; }
    public int HairDye { get; init; }
    public int Paint { get; init; }
    public int Ammo { get; init; }
    public bool NotAmmo { get; init; }
    public bool Potion { get; init; }
    public int HealLife { get; init; }
    public int HealMana { get; init; }
    public bool Consumable { get; init; }
    public int BuffType { get; init; }
    public int MountType { get; init; }
    public int CreateTile { get; init; }
    public int CreateWall { get; init; }
    public bool TileSolid { get; init; }
    public bool TileSolidTop { get; init; }
    public bool TileFrameImportant { get; init; }
    public bool TileIsOre { get; init; }
    public bool Material { get; init; }
    public bool Mech { get; init; }
    public bool IsCoin { get; init; }
    public bool Melee { get; init; }
    public bool Ranged { get; init; }
    public bool Magic { get; init; }
    public bool Summon { get; init; }
    public string Name { get; init; }
    public string CreativeGroup { get; init; }

    public bool IsEmpty => Type <= 0 || Stack <= 0;
}

public readonly struct SortOptions
{
    public SortMode Mode { get; init; }
    public bool Descending { get; init; }
    public bool MergeStacks { get; init; }
    public bool RespectFavorites { get; init; }
    public int MaxStackCap { get; init; }

    public static SortOptions Default => new()
    {
        Mode = SortMode.Category,
        Descending = false,
        MergeStacks = true,
        RespectFavorites = true,
        MaxStackCap = int.MaxValue
    };
}

public sealed class SlotEntry<TItem>
{
    public int OriginalSlot { get; init; }
    public TItem Item { get; init; }
    public ItemFacts Facts { get; init; }
    public int Stack { get; set; }
    public bool IsEmpty { get; set; }
    public bool Locked { get; init; }

    public SlotEntry(int originalSlot, TItem item, ItemFacts facts, int stack, bool isEmpty, bool locked)
    {
        OriginalSlot = originalSlot;
        Item = item;
        Facts = facts;
        Stack = stack;
        IsEmpty = isEmpty;
        Locked = locked;
    }
}

public sealed class PlannedSlot<TItem>
{
    public int TargetSlot { get; init; }
    public int SourceSlot { get; init; }
    public TItem? Item { get; init; }
    public int Stack { get; init; }
    public bool IsEmpty { get; init; }
    public bool Locked { get; init; }
    public bool StackChanged { get; init; }

    public PlannedSlot(int targetSlot, int sourceSlot, TItem? item, int stack, bool isEmpty, bool locked, bool stackChanged)
    {
        TargetSlot = targetSlot;
        SourceSlot = sourceSlot;
        Item = item;
        Stack = stack;
        IsEmpty = isEmpty;
        Locked = locked;
        StackChanged = stackChanged;
    }
}

public readonly struct StackMergeOp<TItem>
{
    public TItem Destination { get; init; }
    public TItem Source { get; init; }
    public int Amount { get; init; }

    public StackMergeOp(TItem destination, TItem source, int amount)
    {
        Destination = destination;
        Source = source;
        Amount = amount;
    }
}

public readonly struct StackMergeSource<TItem>
{
    public TItem Source { get; init; }
    public int Amount { get; init; }

    public StackMergeSource(TItem source, int amount)
    {
        Source = source;
        Amount = amount;
    }
}

public sealed class SortPlan<TItem>
{
    public PlannedSlot<TItem>[] Slots { get; }
    public List<TItem> AbsorbedItems { get; }
    public List<StackMergeOp<TItem>> Merges { get; }
    public bool Changed { get; }
    public int MergedStacks { get; }

    public SortPlan(
        PlannedSlot<TItem>[] slots,
        List<TItem> absorbedItems,
        bool changed,
        int mergedStacks,
        List<StackMergeOp<TItem>>? merges = null)
    {
        Slots = slots;
        AbsorbedItems = absorbedItems;
        Merges = merges ?? new List<StackMergeOp<TItem>>();
        Changed = changed;
        MergedStacks = mergedStacks;
    }
}

public enum StorageFamily
{
    CombatAndGear = 0,
    Consumables = 1,
    MiningAndCrafting = 2,
    BuildingAndDecor = 3,
    Misc = 4
}

public sealed class DepositChestSnapshot
{
    public int ChestIndex { get; init; }
    public string Name { get; init; } = "";
    public bool IsIgnored { get; init; }
    public bool IsAutoOrUnnamed { get; init; } = true;
    public int OccupiedSlots { get; set; }
    public List<ItemCategory> NameCategories { get; init; } = new();
    public HashSet<int> ExistingTypes { get; init; } = new();
    public HashSet<(int Type, int Prefix)> ExistingTypePrefixes { get; init; } = new();
    public HashSet<ItemCategory> ExistingCategories { get; init; } = new();
    public ItemCategory? DominantCategory { get; init; }
    public int EmptySlots { get; set; }
    public Dictionary<(int Type, int Prefix), int> PartialFreeSpace { get; init; } = new();
}

public readonly struct DepositDecision
{
    public int ChestIndex { get; init; }
    public bool MatchedByName { get; init; }
    public bool MatchedByItem { get; init; }
    public bool MatchedByDominant { get; init; }

    public DepositDecision(int chestIndex, bool matchedByName, bool matchedByItem, bool matchedByDominant)
    {
        ChestIndex = chestIndex;
        MatchedByName = matchedByName;
        MatchedByItem = matchedByItem;
        MatchedByDominant = matchedByDominant;
    }
}

public readonly struct ConsolidationTransfer
{
    public int SourceChestIndex { get; init; }
    public int SourceSlot { get; init; }
    public int TargetChestIndex { get; init; }
    public int TargetSlot { get; init; }
    public int Type { get; init; }
    public int Prefix { get; init; }
    public int Amount { get; init; }

    public ConsolidationTransfer(int sourceChestIndex, int sourceSlot, int targetChestIndex, int targetSlot, int type, int prefix, int amount)
    {
        SourceChestIndex = sourceChestIndex;
        SourceSlot = sourceSlot;
        TargetChestIndex = targetChestIndex;
        TargetSlot = targetSlot;
        Type = type;
        Prefix = prefix;
        Amount = amount;
    }
}

public sealed class ChestStackSlot
{
    public int ChestIndex { get; init; }
    public int Slot { get; init; }
    public int Type { get; init; }
    public int Prefix { get; init; }
    public int Stack { get; set; }
    public int MaxStack { get; init; }
    public bool Favorited { get; init; }
    public bool NameMatchesCategory { get; init; }
}

public sealed class RoomChestInput<TItem>
{
    public int ChestIndex { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Capacity { get; init; }
    public ChestRole Role { get; init; }
    public string Name { get; init; } = "";
    public List<ItemCategory> NameCategories { get; init; } = new();
    public SlotEntry<TItem>[] Slots { get; init; } = Array.Empty<SlotEntry<TItem>>();
}

public sealed class BackpackItemInput<TItem>
{
    public int BackpackSlot { get; init; }
    public TItem Item { get; init; }
    public ItemFacts Facts { get; init; }
    public int Stack { get; init; }

    public BackpackItemInput(int backpackSlot, TItem item, ItemFacts facts, int stack)
    {
        BackpackSlot = backpackSlot;
        Item = item;
        Facts = facts;
        Stack = stack;
    }
}

public sealed class ChestRebalanceSlot<TItem>
{
    public int TargetSlot { get; init; }
    public TItem? Item { get; init; }
    public int Stack { get; init; }
    public bool IsEmpty { get; init; }
    public bool Locked { get; init; }
    public bool NeedsClone { get; init; }
    public bool FromBackpack { get; init; }
    public int SourceChestIndex { get; init; }
    public int SourceSlot { get; init; }
    public int Type { get; init; }
    public int Prefix { get; init; }
    public List<StackMergeSource<TItem>> MergeSources { get; init; } = new();
}

public sealed class ChestRebalancePlan<TItem>
{
    public int ChestIndex { get; init; }
    public ChestRole Role { get; init; }
    public ChestRebalanceSlot<TItem>[] Slots { get; init; } = Array.Empty<ChestRebalanceSlot<TItem>>();
    public bool Changed { get; init; }
    public int ItemsCount { get; init; }
    public string? SuggestedAutoName { get; init; }
}

public sealed class BackpackSlotOutcome
{
    public int BackpackSlot { get; init; }
    public int OriginalStack { get; init; }
    public int RemainingStack { get; set; }
    public int TargetChestIndex { get; set; } = -1;
}

public sealed class GlobalRoomRebalancePlan<TItem>
{
    public List<ChestRebalancePlan<TItem>> Chests { get; init; } = new();
    public List<BackpackSlotOutcome> BackpackOutcomes { get; init; } = new();
    public int ItemsDepositedFromBackpack { get; init; }
    public int StacksMerged { get; init; }
    public bool Changed { get; init; }
    public bool BlockedByFullChests { get; init; }
}

public sealed class ItemSearchChestInput
{
    public int ChestIndex { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public string Name { get; init; } = "";
    public List<(string ItemName, int Stack)> Items { get; init; } = new();
}

public sealed class ItemSearchMatch
{
    public int ChestIndex { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public string ChestName { get; init; } = "";
    public List<(string ItemName, int TotalStack)> MatchedItems { get; init; } = new();
    public int TotalQuantity { get; init; }
    public int DistanceTiles { get; init; }
    public string DirectionText { get; init; } = "";
}

public static class CraftingRangeHelper
{
    public const float VanillaNearbyChestCraftRadiusPx = 600f;

    public static bool IsInExtendedCraftingBand(
        float playerPosX,
        float playerPosY,
        float playerCenterX,
        float playerCenterY,
        int chestX,
        int chestY,
        int maxRadiusTiles)
    {
        if (maxRadiusTiles <= 37)
            return false;

        float chestCenterX = chestX * 16f + 16f;
        float chestCenterY = chestY * 16f + 16f;

        float vanillaSq = VanillaNearbyChestCraftRadiusPx * VanillaNearbyChestCraftRadiusPx;
        float dpX = chestCenterX - playerPosX;
        float dpY = chestCenterY - playerPosY;
        float dcX = chestCenterX - playerCenterX;
        float dcY = chestCenterY - playerCenterY;

        float distFromPosSq = dpX * dpX + dpY * dpY;
        float distFromCenterSq = dcX * dcX + dcY * dcY;

        // Exclude any chest inside Terraria 1.4.5's native nearby-chest radius to prevent double-counting.
        if (distFromPosSq <= vanillaSq || distFromCenterSq <= vanillaSq)
            return false;

        float maxPx = maxRadiusTiles * 16f;
        return distFromCenterSq <= maxPx * maxPx;
    }
}

public sealed class AutoChestRegistry
{
    readonly Dictionary<(int X, int Y), string> autoNames = new();

    public int Count => autoNames.Count;

    public void Clear() => autoNames.Clear();

    public void RecordAutoName(int x, int y, string? name)
    {
        var key = (x, y);
        if (string.IsNullOrWhiteSpace(name))
            autoNames.Remove(key);
        else
            autoNames[key] = name.Trim();
    }

    public void Remove(int x, int y) => autoNames.Remove((x, y));

    public bool IsTrackedAutoNamed(int x, int y, string? currentName)
    {
        if (!autoNames.TryGetValue((x, y), out string? saved))
            return false;

        string current = (currentName ?? "").Trim();
        return current.Length > 0 && string.Equals(current, saved, StringComparison.Ordinal);
    }

    public void ReconcileChestName(int x, int y, string? currentName)
    {
        var key = (x, y);
        if (!autoNames.TryGetValue(key, out string? saved))
            return;

        string current = (currentName ?? "").Trim();
        if (!string.Equals(current, saved, StringComparison.Ordinal))
            autoNames.Remove(key);
    }

    public void PruneMissing(HashSet<(int X, int Y)> existingCoords)
    {
        var stale = new List<(int X, int Y)>();
        foreach (var key in autoNames.Keys)
        {
            if (!existingCoords.Contains(key))
                stale.Add(key);
        }

        for (int i = 0; i < stale.Count; i++)
            autoNames.Remove(stale[i]);
    }

    public List<(int X, int Y, string Name)> ExportEntries()
    {
        var result = new List<(int X, int Y, string Name)>(autoNames.Count);
        foreach (var kv in autoNames)
            result.Add((kv.Key.X, kv.Key.Y, kv.Value));
        return result;
    }

    public void ImportEntries(IEnumerable<(int X, int Y, string Name)> entries)
    {
        autoNames.Clear();
        foreach (var (x, y, name) in entries)
        {
            if (!string.IsNullOrWhiteSpace(name))
                autoNames[(x, y)] = name.Trim();
        }
    }

    public ChestRole ClassifyChestRole(int x, int y, string? currentName)
    {
        if (ChestNameParser.IsIgnored(currentName))
            return ChestRole.Ignored;

        ReconcileChestName(x, y, currentName);

        if (string.IsNullOrWhiteSpace(currentName))
            return ChestRole.AutoManaged;

        if (IsTrackedAutoNamed(x, y, currentName))
            return ChestRole.AutoManaged;

        if (ChestNamer.IsMixedLabel(currentName))
            return ChestRole.AutoManaged;

        if (ChestNameParser.ParseCategories(currentName).Count > 0)
            return ChestRole.ManualTagged;

        return ChestRole.ManualProtected;
    }
}

public static class ItemClassifier
{
    static readonly HashSet<int> TrophyAndBannerTiles = new()
    {
        91,  // Banners
        105, // Statues
        240, // Painting3X3 & Trophies
        241, // Painting4X3
        242, // Painting6X4
        245, // Painting2X3
        246, // Painting3X2
        337, // AlphabetStatues
        349, // MushroomStatue
        378, // BoulderStatue
        617  // MasterTrophyBase / Relics
    };

    static readonly HashSet<int> VanillaGemTypes = new()
    {
        177, 178, 179, 180, 181, 182, 999
    };

    public static ItemCategory Classify(in ItemFacts f)
    {
        if (f.IsCoin)
            return ItemCategory.Coins;

        if (!string.IsNullOrEmpty(f.CreativeGroup))
        {
            switch (f.CreativeGroup)
            {
                case "Coin":
                    return ItemCategory.Coins;
                case "FishingRods":
                case "FishingQuestFish":
                case "Fish":
                case "Crates":
                case "FishingBait":
                    return ItemCategory.Fishing;
                case "AlchemyPlants":
                case "AlchemySeeds":
                    return ItemCategory.HerbsAndSeeds;
                case "Mount":
                case "Minecart":
                case "Hook":
                case "VanityPet":
                case "LightPet":
                    return ItemCategory.MountsAndPets;
                case "Bombs":
                case "Ammo":
                case "Solutions":
                    return ItemCategory.AmmoAndExplosives;
                case "Dye":
                case "HairDye":
                case "Paint":
                case "DyeMaterial":
                    return ItemCategory.VanityAndDyes;
                case "LifePotions":
                case "ManaPotions":
                case "BuffPotion":
                case "Flask":
                case "Food":
                    return ItemCategory.PotionsAndFood;
                case "BossSpawners":
                case "BossItem":
                case "EventItem":
                    return ItemCategory.Materials;
                case "CraftingObjects":
                case "Torches":
                case "Glowsticks":
                case "Rope":
                case "Wiring":
                    return ItemCategory.FurnitureAndStations;
            }
        }

        // Fishing rods and bait before tools/weapons.
        if (f.FishingPole > 0 || f.Bait > 0)
            return ItemCategory.Fishing;

        // Tools before weapons because pickaxes/axes/hammers also have damage > 0.
        if (f.Pick > 0 || f.Axe > 0 || f.Hammer > 0)
            return ItemCategory.Tools;

        // Ammo & explosives before generic weapons/consumables.
        if (f.Ammo > 0 && !f.NotAmmo)
            return ItemCategory.AmmoAndExplosives;

        // Mounts, minecarts, hooks, pets and light pets.
        if (f.MountType > 0)
            return ItemCategory.MountsAndPets;

        // Vanity & Dyes before armor so social armor/dyes stay grouped cleanly.
        if (f.Dye > 0 || f.HairDye > 0 || f.Paint > 0 || f.Vanity)
            return ItemCategory.VanityAndDyes;

        // Armor slots (non-vanity, non-accessory).
        if ((f.HeadSlot >= 0 || f.BodySlot >= 0 || f.LegSlot >= 0) && !f.Accessory)
            return ItemCategory.Armor;

        if (f.Accessory)
            return ItemCategory.Accessories;

        // Weapons (excluding consumable throwing stacks if tagged strictly as potion/food).
        if (f.Damage > 0 && !f.Potion && f.HealLife <= 0 && f.HealMana <= 0)
            return ItemCategory.Weapons;

        // Potions, healing, mana, food & buff consumables.
        if (f.Potion || f.HealLife > 0 || f.HealMana > 0 || (f.Consumable && f.BuffType > 0 && f.CreateTile < 0 && f.CreateWall <= 0))
            return ItemCategory.PotionsAndFood;

        // Trophies, banners, statues, paintings and relics (before general furniture).
        if (f.CreateTile >= 0 && (TrophyAndBannerTiles.Contains(f.CreateTile) || (f.TileFrameImportant && LooksLikeTrophyOrBanner(in f))))
            return ItemCategory.TrophiesAndBanners;

        // Ores, bars and gems (before general furniture/blocks because bars have TileFrameImportant).
        if (f.TileIsOre || f.CreateTile == 239 || f.CreateTile == 178 || VanillaGemTypes.Contains(f.Type) || LooksLikeBarOrOreOrGem(in f))
            return ItemCategory.OresAndBars;

        // Herbs, seeds, acorns, gemcorns and saplings (before general tiles/blocks, without misclassifying Dirt Block on tile 2).
        if (f.CreateTile == 82 || f.CreateTile == 20 || f.CreateTile == 590 || (f.CreateTile >= 0 && LooksLikeSeedOrHerb(in f)))
            return ItemCategory.HerbsAndSeeds;

        // Furniture & crafting stations (frame-important tiles, wiring/mechanisms).
        if ((f.TileFrameImportant && f.CreateTile >= 0) || f.Mech)
            return ItemCategory.FurnitureAndStations;

        // Solid/platform blocks & walls.
        if (f.CreateWall > 0 || (f.CreateTile >= 0 && (f.TileSolid || f.TileSolidTop)))
            return ItemCategory.BlocksAndWalls;

        // Remaining placeable non-solid non-frame-important tiles (ropes, torches, etc.).
        if (f.CreateTile >= 0)
            return ItemCategory.FurnitureAndStations;

        // Crafting materials.
        if (f.Material)
            return ItemCategory.Materials;

        return ItemCategory.Misc;
    }

    static bool LooksLikeTrophyOrBanner(in ItemFacts f)
    {
        if (string.IsNullOrWhiteSpace(f.Name))
            return false;

        string normalized = ChestNameParser.Normalize(f.Name);
        return normalized.Contains("banner", StringComparison.Ordinal) ||
               normalized.Contains("estandarte", StringComparison.Ordinal) ||
               normalized.Contains("trophy", StringComparison.Ordinal) ||
               normalized.Contains("trofeu", StringComparison.Ordinal) ||
               normalized.Contains("relic", StringComparison.Ordinal) ||
               normalized.Contains("reliquia", StringComparison.Ordinal) ||
               normalized.Contains("statue", StringComparison.Ordinal) ||
               normalized.Contains("estatua", StringComparison.Ordinal) ||
               normalized.Contains("painting", StringComparison.Ordinal) ||
               normalized.Contains("quadro", StringComparison.Ordinal);
    }

    static bool LooksLikeBarOrOreOrGem(in ItemFacts f)
    {
        if (string.IsNullOrWhiteSpace(f.Name))
            return false;

        if (!f.Material && f.CreateTile < 0)
            return false;

        string normalized = ChestNameParser.Normalize(f.Name);
        return normalized.EndsWith(" bar", StringComparison.Ordinal) ||
               normalized.EndsWith(" ingot", StringComparison.Ordinal) ||
               normalized.EndsWith(" ore", StringComparison.Ordinal) ||
               normalized.StartsWith("barra de ", StringComparison.Ordinal) ||
               normalized.StartsWith("lingote de ", StringComparison.Ordinal) ||
               normalized.StartsWith("minerio de ", StringComparison.Ordinal) ||
               normalized.EndsWith(" gem", StringComparison.Ordinal) ||
               normalized.StartsWith("gema ", StringComparison.Ordinal);
    }

    static bool LooksLikeSeedOrHerb(in ItemFacts f)
    {
        if (string.IsNullOrWhiteSpace(f.Name))
            return false;

        string normalized = ChestNameParser.Normalize(f.Name);
        return normalized.Contains("seed", StringComparison.Ordinal) ||
               normalized.Contains("semente", StringComparison.Ordinal) ||
               normalized.Contains("acorn", StringComparison.Ordinal) ||
               normalized.Contains("gemcorn", StringComparison.Ordinal) ||
               normalized.Contains("bolota", StringComparison.Ordinal) ||
               normalized.Contains("sapling", StringComparison.Ordinal) ||
               normalized.Contains("muda", StringComparison.Ordinal) ||
               normalized.Contains("herb", StringComparison.Ordinal) ||
               normalized.Contains("erva", StringComparison.Ordinal);
    }

    public static StorageFamily GetStorageFamily(ItemCategory category) => category switch
    {
        ItemCategory.Weapons or
        ItemCategory.Tools or
        ItemCategory.Armor or
        ItemCategory.Accessories or
        ItemCategory.AmmoAndExplosives or
        ItemCategory.MountsAndPets or
        ItemCategory.VanityAndDyes => StorageFamily.CombatAndGear,
        ItemCategory.PotionsAndFood or
        ItemCategory.HerbsAndSeeds or
        ItemCategory.Fishing => StorageFamily.Consumables,
        ItemCategory.OresAndBars or
        ItemCategory.Materials => StorageFamily.MiningAndCrafting,
        ItemCategory.BlocksAndWalls or
        ItemCategory.FurnitureAndStations or
        ItemCategory.TrophiesAndBanners => StorageFamily.BuildingAndDecor,
        _ => StorageFamily.Misc
    };

    public static int WeaponSubRank(in ItemFacts f)
    {
        if (f.Melee) return 0;
        if (f.Ranged) return 1;
        if (f.Magic) return 2;
        if (f.Summon) return 3;
        return 4;
    }

    public static int Compare(in ItemFacts a, in ItemFacts b, SortMode mode, bool descending)
    {
        int primary = mode switch
        {
            SortMode.Category => CompareCategory(in a, in b),
            SortMode.Rarity => b.Rarity.CompareTo(a.Rarity),
            SortMode.Value => b.Value.CompareTo(a.Value),
            SortMode.Name => string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase),
            SortMode.ItemID => a.Type.CompareTo(b.Type),
            _ => CompareCategory(in a, in b)
        };

        if (primary != 0)
            return descending ? -primary : primary;

        return CompareTieBreakers(in a, in b);
    }

    static int CompareCategory(in ItemFacts a, in ItemFacts b)
    {
        ItemCategory ca = Classify(in a);
        ItemCategory cb = Classify(in b);
        int c = ((int)ca).CompareTo((int)cb);
        if (c != 0) return c;

        if (ca == ItemCategory.Weapons)
        {
            int w = WeaponSubRank(in a).CompareTo(WeaponSubRank(in b));
            if (w != 0) return w;
        }

        int r = b.Rarity.CompareTo(a.Rarity);
        if (r != 0) return r;

        return b.Value.CompareTo(a.Value);
    }

    static int CompareTieBreakers(in ItemFacts a, in ItemFacts b)
    {
        int c = ((int)Classify(in a)).CompareTo((int)Classify(in b));
        if (c != 0) return c;

        int r = b.Rarity.CompareTo(a.Rarity);
        if (r != 0) return r;

        int v = b.Value.CompareTo(a.Value);
        if (v != 0) return v;

        int n = string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase);
        if (n != 0) return n;

        int t = a.Type.CompareTo(b.Type);
        if (t != 0) return t;

        int p = a.Prefix.CompareTo(b.Prefix);
        if (p != 0) return p;

        return b.Stack.CompareTo(a.Stack);
    }
}

public static class ChestNameParser
{
    static readonly string[] IgnoreTokens =
    {
        "#ignore", "!ignore", "#ignorar", "!ignorar",
        "#lock", "!lock", "#trancar", "!trancar",
        "#fixo", "!fixo", "#keep", "!keep"
    };

    static readonly (ItemCategory Category, string[] Keywords)[] CategoryKeywords =
    {
        (ItemCategory.Weapons, new[] { "weapon", "weapons", "arma", "armas", "sword", "swords", "espada", "espadas", "bow", "bows", "arco", "arcos", "gun", "guns", "magia", "magic", "summon", "invocacao", "combate", "combat" }),
        (ItemCategory.Tools, new[] { "tool", "tools", "ferramenta", "ferramentas", "pickaxe", "picareta", "picaretas", "axe", "machado", "hammer", "martelo" }),
        (ItemCategory.Armor, new[] { "armor", "armors", "armour", "armadura", "armaduras", "helmet", "capacete", "equipamento", "equip" }),
        (ItemCategory.Accessories, new[] { "accessory", "accessories", "acessorio", "acessorios", "trinket", "trinkets", "amuleto", "amuletos", "asas", "wings", "bots", "boots", "botas" }),
        (ItemCategory.VanityAndDyes, new[] { "vanity", "vaidade", "dye", "dyes", "tinta", "tintas", "tintura", "tinturas", "roupa", "roupas", "fashion", "moda", "paint", "paints" }),
        (ItemCategory.AmmoAndExplosives, new[] { "ammo", "ammunition", "municao", "municoes", "arrow", "arrows", "flecha", "flechas", "bullet", "bullets", "bala", "balas", "bomb", "bombs", "bomba", "bombas", "explosive", "explosives", "explosivo", "explosivos", "dynamite", "dinamite" }),
        (ItemCategory.PotionsAndFood, new[] { "potion", "potions", "pocao", "pocoes", "food", "comida", "comidas", "consumable", "consumiveis", "consumivel", "buff", "buffs", "elixir", "alquimia", "alchemy", "cura", "heal" }),
        (ItemCategory.MountsAndPets, new[] { "mount", "mounts", "montaria", "montarias", "pet", "pets", "mascote", "mascotes", "hook", "hooks", "gancho", "ganchos", "minecart", "carrinho" }),
        (ItemCategory.Fishing, new[] { "fishing", "pesca", "pescaria", "fish", "peixe", "peixes", "bait", "isca", "iscas", "crate", "crates", "caixote", "caixotes" }),
        (ItemCategory.OresAndBars, new[] { "ore", "ores", "minerio", "minerios", "bar", "bars", "barra", "barras", "ingot", "ingots", "lingote", "lingotes", "metal", "metais", "minerals", "minerais", "gem", "gems", "gema", "gemas" }),
        (ItemCategory.HerbsAndSeeds, new[] { "herb", "herbs", "erva", "ervas", "plant", "plants", "planta", "plantas", "seed", "seeds", "semente", "sementes", "flora", "jardim", "garden" }),
        (ItemCategory.BlocksAndWalls, new[] { "block", "blocks", "bloco", "blocos", "wall", "walls", "parede", "paredes", "stone", "pedra", "wood", "madeira", "dirt", "terra", "build", "construcao", "building" }),
        (ItemCategory.FurnitureAndStations, new[] { "furniture", "movel", "moveis", "decor", "decoration", "decoracao", "decoracoes", "station", "stations", "estacao", "estacoes", "bancada", "bancadas", "torch", "tocha", "tochas", "wire", "wiring", "fio", "fios", "lamp", "luz" }),
        (ItemCategory.TrophiesAndBanners, new[] { "trophy", "trophies", "trofeu", "trofeus", "banner", "banners", "estandarte", "estandartes", "statue", "statues", "estatua", "estatuas", "painting", "paintings", "quadro", "quadros", "relic", "relics", "reliquia", "reliquias" }),
        (ItemCategory.Materials, new[] { "material", "materials", "materiais", "craft", "crafting", "drop", "drops", "loot", "soul", "souls", "alma", "almas" }),
        (ItemCategory.Coins, new[] { "coin", "coins", "moeda", "moedas", "gold", "money", "dinheiro", "tesouro", "treasure" }),
        (ItemCategory.Misc, new[] { "misc", "other", "outros", "variados", "diversos", "random", "lixo", "junk", "geral", "general" })
    };

    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        string trimmed = text.Trim();
        bool hasNonAscii = false;
        for (int i = 0; i < trimmed.Length; i++)
        {
            if (trimmed[i] >= 128)
            {
                hasNonAscii = true;
                break;
            }
        }

        if (!hasNonAscii)
            return trimmed.ToLowerInvariant();

        string decomposed = trimmed.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
        {
            UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(c);
            if (cat != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static bool IsIgnored(string? chestName)
    {
        if (string.IsNullOrEmpty(chestName) || (chestName.IndexOf('#') < 0 && chestName.IndexOf('!') < 0))
            return false;

        string normalized = Normalize(chestName);
        if (normalized.Length == 0)
            return false;

        foreach (string token in IgnoreTokens)
        {
            if (normalized.Contains(token, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    public static List<ItemCategory> ParseCategories(string? chestName)
    {
        var result = new List<ItemCategory>();
        string normalized = Normalize(chestName);
        if (normalized.Length == 0 || IsIgnored(normalized))
            return result;

        var tokens = Tokenize(normalized);
        if (tokens.Count == 0)
            return result;

        foreach (var entry in CategoryKeywords)
        {
            bool matched = false;
            foreach (string keyword in entry.Keywords)
            {
                if (tokens.Contains(keyword))
                {
                    matched = true;
                    break;
                }
            }

            if (matched && !result.Contains(entry.Category))
                result.Add(entry.Category);
        }

        return result;
    }

    static HashSet<string> Tokenize(string normalized)
    {
        var tokens = new HashSet<string>(StringComparer.Ordinal);
        var current = new StringBuilder();

        foreach (char c in normalized)
        {
            if (char.IsLetterOrDigit(c))
            {
                current.Append(c);
            }
            else if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
            tokens.Add(current.ToString());

        return tokens;
    }

    public static string SupportedTagsSummary(bool portuguese)
    {
        if (portuguese)
        {
            return "Armas/Weapons, Ferramentas/Tools, Armaduras/Armor, Acessorios/Accessories, Vaidade/Tintas/Vanity, " +
                   "Municao/Explosivos/Ammo, Pocoes/Comida/Potions, Montarias/Pets, Pesca/Iscas/Fishing, " +
                   "Minerios/Barras/Gemas/Ores, Ervas/Sementes/Herbs, Blocos/Paredes/Blocks, " +
                   "Moveis/Estacoes/Furniture, Trofeus/Banners/Trophies, Materiais/Drops/Materials, Moedas/Coins, Diversos/Misc";
        }

        return "Weapons/Armas, Tools/Ferramentas, Armor/Armaduras, Accessories/Acessorios, Vanity/Dyes/Tintas, " +
               "Ammo/Explosives/Municao, Potions/Food/Pocoes, Mounts/Pets, Fishing/Bait/Pesca, " +
               "Ores/Bars/Gems/Minerios, Herbs/Seeds/Ervas, Blocks/Walls/Blocos, " +
               "Furniture/Stations/Moveis, Trophies/Banners/Trofeus, Materials/Materiais, Coins/Moedas, Misc/Diversos";
    }
}

public static class SortEngine
{
    public static List<T> OrderChestsSpatially<T>(
        IReadOnlyList<T> chests,
        Func<T, int> getX,
        Func<T, int> getY,
        int rowToleranceTiles = 2)
    {
        if (chests.Count <= 1)
            return new List<T>(chests);

        int tol = Math.Max(0, rowToleranceTiles);
        var indexed = new List<(T Item, int X, int Y, int Orig)>(chests.Count);
        for (int i = 0; i < chests.Count; i++)
        {
            T item = chests[i];
            indexed.Add((item, getX(item), getY(item), i));
        }

        indexed.Sort((a, b) =>
        {
            int yc = a.Y.CompareTo(b.Y);
            if (yc != 0) return yc;
            int xc = a.X.CompareTo(b.X);
            if (xc != 0) return xc;
            return a.Orig.CompareTo(b.Orig);
        });

        var result = new List<T>(indexed.Count);
        int rowStart = 0;
        while (rowStart < indexed.Count)
        {
            int rowMinY = indexed[rowStart].Y;
            int rowEnd = rowStart + 1;
            while (rowEnd < indexed.Count && indexed[rowEnd].Y - rowMinY <= tol)
                rowEnd++;

            var row = indexed.GetRange(rowStart, rowEnd - rowStart);
            row.Sort((a, b) =>
            {
                int xc = a.X.CompareTo(b.X);
                if (xc != 0) return xc;
                int yc = a.Y.CompareTo(b.Y);
                if (yc != 0) return yc;
                return a.Orig.CompareTo(b.Orig);
            });

            for (int i = 0; i < row.Count; i++)
                result.Add(row[i].Item);

            rowStart = rowEnd;
        }

        return result;
    }

    public static SortPlan<TItem> PlanSort<TItem>(
        IReadOnlyList<SlotEntry<TItem>> slots,
        SortOptions options,
        Func<TItem, TItem, bool>? canStack = null)
    {
        int count = slots.Count;
        var origEmpty = new bool[count];
        var origStack = new int[count];
        var planned = new PlannedSlot<TItem>[count];
        var absorbed = new List<TItem>();
        var merges = new List<StackMergeOp<TItem>>();
        var lockedIndices = new HashSet<int>();
        var movable = new List<SlotEntry<TItem>>(count);
        var empties = new List<SlotEntry<TItem>>();

        for (int i = 0; i < count; i++)
        {
            SlotEntry<TItem> entry = slots[i];
            origEmpty[i] = entry.IsEmpty;
            origStack[i] = entry.Stack;
            if (entry.Locked && !entry.IsEmpty)
            {
                lockedIndices.Add(i);
                planned[i] = new PlannedSlot<TItem>(i, entry.OriginalSlot, entry.Item, entry.Stack, false, true, false);
            }
            else if (entry.IsEmpty)
            {
                empties.Add(entry);
            }
            else
            {
                movable.Add(entry);
            }
        }

        int mergedStacks = 0;
        var stackModified = new HashSet<int>();

        if (options.MergeStacks && movable.Count > 1)
        {
            int cap = options.MaxStackCap > 0 ? options.MaxStackCap : int.MaxValue;
            for (int i = 0; i < movable.Count; i++)
            {
                SlotEntry<TItem> dest = movable[i];
                if (dest.IsEmpty) continue;
                int limit = Math.Min(dest.Facts.MaxStack, cap);
                if (limit <= 1 || dest.Stack >= limit) continue;

                for (int j = i + 1; j < movable.Count; j++)
                {
                    if (dest.Stack >= limit) break;
                    SlotEntry<TItem> src = movable[j];
                    if (src.IsEmpty) continue;
                    if (src.Facts.Type != dest.Facts.Type || src.Facts.Prefix != dest.Facts.Prefix) continue;
                    if (canStack != null && !canStack(dest.Item, src.Item)) continue;

                    int transfer = Math.Min(limit - dest.Stack, src.Stack);
                    if (transfer <= 0) continue;

                    merges.Add(new StackMergeOp<TItem>(dest.Item, src.Item, transfer));
                    dest.Stack += transfer;
                    src.Stack -= transfer;
                    stackModified.Add(dest.OriginalSlot);
                    stackModified.Add(src.OriginalSlot);

                    if (src.Stack == 0)
                    {
                        src.IsEmpty = true;
                        absorbed.Add(src.Item);
                        empties.Add(src);
                        mergedStacks++;
                    }
                }
            }

            movable.RemoveAll(e => e.IsEmpty);
        }

        movable.Sort((a, b) =>
        {
            ItemFacts fa = a.Facts;
            ItemFacts fb = b.Facts;
            int cmp = ItemClassifier.Compare(in fa, in fb, options.Mode, options.Descending);
            if (cmp != 0) return cmp;
            return a.OriginalSlot.CompareTo(b.OriginalSlot);
        });

        int writeIndex = 0;
        for (int i = 0; i < count; i++)
        {
            if (lockedIndices.Contains(i))
                continue;

            if (writeIndex < movable.Count)
            {
                SlotEntry<TItem> e = movable[writeIndex++];
                planned[i] = new PlannedSlot<TItem>(
                    i, e.OriginalSlot, e.Item, e.Stack, false, false, stackModified.Contains(e.OriginalSlot));
            }
            else
            {
                int emptyIdx = writeIndex - movable.Count;
                writeIndex++;
                if (emptyIdx < empties.Count)
                {
                    SlotEntry<TItem> e = empties[emptyIdx];
                    planned[i] = new PlannedSlot<TItem>(i, e.OriginalSlot, e.Item, 0, true, false, stackModified.Contains(e.OriginalSlot));
                }
                else
                {
                    planned[i] = new PlannedSlot<TItem>(i, -1, default, 0, true, false, true);
                }
            }
        }

        bool changed = false;
        for (int i = 0; i < count; i++)
        {
            PlannedSlot<TItem> target = planned[i];

            if (origEmpty[i] != target.IsEmpty)
            {
                changed = true;
                break;
            }

            if (!origEmpty[i] && (slots[i].OriginalSlot != target.SourceSlot || origStack[i] != target.Stack))
            {
                changed = true;
                break;
            }
        }

        return new SortPlan<TItem>(planned, absorbed, changed, mergedStacks, merges);
    }

    public static ItemCategory? FindDominantCategory(IEnumerable<ItemFacts> items)
    {
        var counts = new Dictionary<ItemCategory, int>();
        int total = 0;

        foreach (ItemFacts f in items)
        {
            if (f.IsEmpty) continue;
            ItemCategory cat = ItemClassifier.Classify(in f);
            if (cat == ItemCategory.Coins) continue;
            counts.TryGetValue(cat, out int prev);
            counts[cat] = prev + 1;
            total++;
        }

        if (total < 2 || counts.Count == 0)
            return null;

        ItemCategory bestCat = ItemCategory.Misc;
        int bestCount = 0;
        foreach (var pair in counts)
        {
            if (pair.Value > bestCount)
            {
                bestCount = pair.Value;
                bestCat = pair.Key;
            }
        }

        if (bestCount * 100 >= total * 60)
            return bestCat;

        return null;
    }

    public static Dictionary<ItemCategory, int> PlanSmartCategorySeeds(
        IReadOnlyList<ItemFacts> backpackItems,
        IReadOnlyList<DepositChestSnapshot> chests,
        bool byChestName,
        bool byMatchingItem,
        bool byDominantCategory)
    {
        var seeds = new Dictionary<ItemCategory, int>();
        var demandByCat = new Dictionary<ItemCategory, int>();

        for (int i = 0; i < backpackItems.Count; i++)
        {
            ItemFacts facts = backpackItems[i];
            if (facts.IsEmpty || facts.IsCoin || facts.Favorited)
                continue;

            if (RankDepositTargets(in facts, chests, byChestName, byMatchingItem, byDominantCategory).Count > 0)
                continue;

            ItemCategory cat = ItemClassifier.Classify(in facts);
            demandByCat.TryGetValue(cat, out int prev);
            demandByCat[cat] = prev + 1;
        }

        if (demandByCat.Count == 0)
            return seeds;

        var emptyChests = new List<DepositChestSnapshot>();
        var eligibleChests = new List<DepositChestSnapshot>();
        var projectedFree = new Dictionary<int, int>(chests.Count);
        var assignedFamilies = new Dictionary<int, HashSet<StorageFamily>>(chests.Count);
        var seededEmptyChestIndices = new HashSet<int>();

        for (int i = 0; i < chests.Count; i++)
        {
            DepositChestSnapshot chest = chests[i];
            if (chest.IsIgnored)
                continue;

            projectedFree[chest.ChestIndex] = chest.EmptySlots;
            var families = new HashSet<StorageFamily>();
            foreach (ItemCategory cat in chest.ExistingCategories)
                families.Add(ItemClassifier.GetStorageFamily(cat));
            foreach (ItemCategory cat in chest.NameCategories)
                families.Add(ItemClassifier.GetStorageFamily(cat));
            assignedFamilies[chest.ChestIndex] = families;

            if (chest.EmptySlots > 0 && chest.IsAutoOrUnnamed)
            {
                eligibleChests.Add(chest);
                if (chest.OccupiedSlots == 0 && chest.NameCategories.Count == 0)
                    emptyChests.Add(chest);
            }
        }

        if (eligibleChests.Count == 0)
            return seeds;

        var unmatchedCats = demandByCat
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => (int)kv.Key)
            .ToList();

        if (emptyChests.Count >= unmatchedCats.Count)
        {
            for (int i = 0; i < unmatchedCats.Count; i++)
            {
                var (cat, demand) = unmatchedCats[i];
                DepositChestSnapshot target = emptyChests[i];
                seeds[cat] = target.ChestIndex;
                seededEmptyChestIndices.Add(target.ChestIndex);
                assignedFamilies[target.ChestIndex].Add(ItemClassifier.GetStorageFamily(cat));
                projectedFree[target.ChestIndex] = Math.Max(0, projectedFree[target.ChestIndex] - demand);
            }
        }
        else if (emptyChests.Count > 0)
        {
            var familiesOrdered = unmatchedCats
                .GroupBy(kv => ItemClassifier.GetStorageFamily(kv.Key))
                .Select(g => new
                {
                    Family = g.Key,
                    TotalDemand = g.Sum(x => x.Value),
                    Categories = g.ToList()
                })
                .OrderByDescending(g => g.TotalDemand)
                .ThenBy(g => (int)g.Family)
                .ToList();

            int seedCount = Math.Min(emptyChests.Count, familiesOrdered.Count);
            var primaryCatPerChest = new HashSet<ItemCategory>();

            for (int i = 0; i < seedCount; i++)
            {
                DepositChestSnapshot target = emptyChests[i];
                var famGroup = familiesOrdered[i];
                seededEmptyChestIndices.Add(target.ChestIndex);
                assignedFamilies[target.ChestIndex].Add(famGroup.Family);
                projectedFree[target.ChestIndex] = Math.Max(0, projectedFree[target.ChestIndex] - famGroup.TotalDemand);

                for (int c = 0; c < famGroup.Categories.Count; c++)
                {
                    ItemCategory cat = famGroup.Categories[c].Key;
                    seeds[cat] = target.ChestIndex;
                    if (c == 0)
                        primaryCatPerChest.Add(cat);
                }
            }

            int nextEmpty = seedCount;
            if (nextEmpty < emptyChests.Count)
            {
                for (int i = 0; i < unmatchedCats.Count && nextEmpty < emptyChests.Count; i++)
                {
                    var (cat, demand) = unmatchedCats[i];
                    if (primaryCatPerChest.Contains(cat))
                        continue;

                    if (seeds.TryGetValue(cat, out int oldChestIdx))
                        projectedFree[oldChestIdx] = Math.Min(short.MaxValue, projectedFree[oldChestIdx] + demand);

                    DepositChestSnapshot target = emptyChests[nextEmpty++];
                    seeds[cat] = target.ChestIndex;
                    seededEmptyChestIndices.Add(target.ChestIndex);
                    assignedFamilies[target.ChestIndex].Add(ItemClassifier.GetStorageFamily(cat));
                    projectedFree[target.ChestIndex] = Math.Max(0, projectedFree[target.ChestIndex] - demand);
                }
            }
        }

        for (int i = 0; i < unmatchedCats.Count; i++)
        {
            var (cat, demand) = unmatchedCats[i];
            if (seeds.ContainsKey(cat))
                continue;

            StorageFamily fam = ItemClassifier.GetStorageFamily(cat);
            DepositChestSnapshot? chosen = PickBestOverflowChest(eligibleChests, fam, demand, projectedFree, assignedFamilies, seededEmptyChestIndices);
            if (chosen == null)
                continue;

            seeds[cat] = chosen.ChestIndex;
            assignedFamilies[chosen.ChestIndex].Add(fam);
            projectedFree[chosen.ChestIndex] = Math.Max(0, projectedFree[chosen.ChestIndex] - demand);
        }

        return seeds;
    }

    static DepositChestSnapshot? PickBestOverflowChest(
        List<DepositChestSnapshot> eligibleChests,
        StorageFamily family,
        int demand,
        Dictionary<int, int> projectedFree,
        Dictionary<int, HashSet<StorageFamily>> assignedFamilies,
        HashSet<int> seededEmptyChestIndices)
    {
        DepositChestSnapshot? bestSameFamFits = null;
        int bestSameFamFitsFree = -1;

        DepositChestSnapshot? bestSameFamAny = null;
        int bestSameFamAnyFree = -1;

        DepositChestSnapshot? bestAnyFree = null;
        int bestAnyFreeScore = -1;
        bool bestAnyIsNeutral = false;

        DepositChestSnapshot? fallback = null;
        int fallbackFree = -1;

        for (int i = 0; i < eligibleChests.Count; i++)
        {
            DepositChestSnapshot c = eligibleChests[i];
            int free = projectedFree[c.ChestIndex];
            bool sameFam = assignedFamilies[c.ChestIndex].Contains(family);
            bool isNeutral = IsUnnamedOrMixed(c.Name);
            bool isOtherSeededEmpty = c.OccupiedSlots == 0 && c.NameCategories.Count == 0 && seededEmptyChestIndices.Contains(c.ChestIndex) && !sameFam;

            if (sameFam && free >= demand && free > bestSameFamFitsFree)
            {
                bestSameFamFits = c;
                bestSameFamFitsFree = free;
            }
            if (sameFam && free > 0 && free > bestSameFamAnyFree)
            {
                bestSameFamAny = c;
                bestSameFamAnyFree = free;
            }
            if (!isOtherSeededEmpty && free > 0)
            {
                if (free > bestAnyFreeScore || (free == bestAnyFreeScore && isNeutral && !bestAnyIsNeutral))
                {
                    bestAnyFree = c;
                    bestAnyFreeScore = free;
                    bestAnyIsNeutral = isNeutral;
                }
            }
            if (free > fallbackFree)
            {
                fallback = c;
                fallbackFree = free;
            }
        }

        return bestSameFamFits ?? bestSameFamAny ?? bestAnyFree ?? fallback;
    }

    static bool IsUnnamedOrMixed(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return true;
        return ChestNamer.IsMixedLabel(name);
    }

    static bool ChestMatchesStorageFamily(DepositChestSnapshot chest, StorageFamily family)
    {
        foreach (ItemCategory cat in chest.ExistingCategories)
        {
            if (ItemClassifier.GetStorageFamily(cat) == family)
                return true;
        }
        foreach (ItemCategory cat in chest.NameCategories)
        {
            if (ItemClassifier.GetStorageFamily(cat) == family)
                return true;
        }
        return false;
    }

    public static List<DepositDecision> RankDepositTargets(
        in ItemFacts item,
        IReadOnlyList<DepositChestSnapshot> chests,
        bool byChestName,
        bool byMatchingItem,
        bool byDominantCategory)
    {
        return RankDepositTargets(in item, chests, byChestName, byMatchingItem, byDominantCategory, fillEmptyChests: false, categorySeeds: null);
    }

    public static List<DepositDecision> RankDepositTargets(
        in ItemFacts item,
        IReadOnlyList<DepositChestSnapshot> chests,
        bool byChestName,
        bool byMatchingItem,
        bool byDominantCategory,
        bool fillEmptyChests,
        IReadOnlyDictionary<ItemCategory, int>? categorySeeds = null)
    {
        var results = new List<(DepositDecision Decision, int Priority, int EmptySlots, int OriginalOrder)>();
        ItemCategory category = ItemClassifier.Classify(in item);
        StorageFamily family = ItemClassifier.GetStorageFamily(category);

        for (int i = 0; i < chests.Count; i++)
        {
            DepositChestSnapshot chest = chests[i];
            if (chest.IsIgnored) continue;

            bool hasPartialSpace = chest.PartialFreeSpace.TryGetValue((item.Type, item.Prefix), out int free) && free > 0;
            if (!hasPartialSpace && chest.EmptySlots <= 0)
                continue;

            bool matchedName = byChestName && chest.NameCategories.Contains(category);
            bool matchedItem = byMatchingItem && (chest.ExistingTypePrefixes.Contains((item.Type, item.Prefix)) ||
                                                  (item.MaxStack > 1 && chest.ExistingTypes.Contains(item.Type)));
            bool matchedDom = byDominantCategory && chest.DominantCategory == category;

            int priority;
            if (matchedName)
            {
                priority = matchedItem ? 0 : 1;
            }
            else if (matchedItem)
            {
                priority = hasPartialSpace ? 2 : 3;
            }
            else if (matchedDom)
            {
                priority = hasPartialSpace ? 4 : 5;
            }
            else if (fillEmptyChests && chest.EmptySlots > 0 && chest.IsAutoOrUnnamed)
            {
                if (categorySeeds != null && categorySeeds.TryGetValue(category, out int seededChest) && chest.ChestIndex == seededChest)
                    priority = 6;
                else if (chest.OccupiedSlots == 0 && chest.NameCategories.Count == 0)
                    priority = 7;
                else if (ChestMatchesStorageFamily(chest, family))
                    priority = 8;
                else if (IsUnnamedOrMixed(chest.Name))
                    priority = 9;
                else
                    priority = 10;
            }
            else
            {
                continue;
            }

            results.Add((new DepositDecision(chest.ChestIndex, matchedName, matchedItem, matchedDom), priority, chest.EmptySlots, i));
        }

        results.Sort((a, b) =>
        {
            int p = a.Priority.CompareTo(b.Priority);
            if (p != 0) return p;
            if (a.Priority >= 9)
            {
                int e = b.EmptySlots.CompareTo(a.EmptySlots);
                if (e != 0) return e;
            }
            return a.OriginalOrder.CompareTo(b.OriginalOrder);
        });

        var ordered = new List<DepositDecision>(results.Count);
        foreach (var r in results)
            ordered.Add(r.Decision);
        return ordered;
    }

    public static List<ConsolidationTransfer> PlanCrossChestConsolidation(
        IReadOnlyList<ChestStackSlot> slots,
        int maxStackCap = short.MaxValue,
        Func<ChestStackSlot, ChestStackSlot, bool>? canStack = null)
    {
        var transfers = new List<ConsolidationTransfer>();
        var groups = slots
            .Where(s => !s.Favorited && s.Type > 0 && s.Stack > 0 && Math.Min(s.MaxStack, maxStackCap) > 1)
            .GroupBy(s => (s.Type, s.Prefix));

        foreach (var group in groups)
        {
            var members = group.ToList();
            if (members.Select(m => m.ChestIndex).Distinct().Count() < 2)
                continue;

            members.Sort((a, b) =>
            {
                int nm = (b.NameMatchesCategory ? 1 : 0).CompareTo(a.NameMatchesCategory ? 1 : 0);
                if (nm != 0) return nm;
                int st = b.Stack.CompareTo(a.Stack);
                if (st != 0) return st;
                int ch = a.ChestIndex.CompareTo(b.ChestIndex);
                if (ch != 0) return ch;
                return a.Slot.CompareTo(b.Slot);
            });

            int left = 0;
            int right = members.Count - 1;
            while (left < right)
            {
                ChestStackSlot target = members[left];
                ChestStackSlot source = members[right];
                int limit = Math.Min(target.MaxStack, maxStackCap);

                if (target.Stack >= limit)
                {
                    left++;
                    continue;
                }

                if (source.Stack <= 0)
                {
                    right--;
                    continue;
                }

                if (target.ChestIndex == source.ChestIndex)
                {
                    right--;
                    continue;
                }

                if (canStack != null && !canStack(target, source))
                {
                    right--;
                    continue;
                }

                int move = Math.Min(limit - target.Stack, source.Stack);
                if (move <= 0)
                {
                    left++;
                    continue;
                }

                target.Stack += move;
                source.Stack -= move;
                transfers.Add(new ConsolidationTransfer(
                    source.ChestIndex, source.Slot, target.ChestIndex, target.Slot,
                    target.Type, target.Prefix, move));

                if (source.Stack == 0) right--;
                if (target.Stack >= limit) left++;
            }
        }

        return transfers;
    }

    sealed class RebalancePoolStack<TItem>
    {
        public TItem Item { get; init; }
        public ItemFacts Facts { get; init; }
        public int Stack { get; set; }
        public bool FromChest { get; init; }
        public int OriginChestIndex { get; init; }
        public int OriginSlot { get; init; }
        public int FallbackOriginChest { get; init; }
        public bool NeedsClone { get; set; }
        public ItemCategory Category { get; init; }
        public int AssignedChestIndex { get; set; } = -1;
        public List<StackMergeSource<TItem>> MergeSources { get; } = new();

        public RebalancePoolStack(
            TItem item,
            ItemFacts facts,
            int stack,
            bool fromChest,
            int originChestIndex,
            int originSlot,
            int fallbackOriginChest,
            bool needsClone,
            ItemCategory category)
        {
            Item = item;
            Facts = facts;
            Stack = stack;
            FromChest = fromChest;
            OriginChestIndex = originChestIndex;
            OriginSlot = originSlot;
            FallbackOriginChest = fallbackOriginChest;
            NeedsClone = needsClone;
            Category = category;
        }
    }

    sealed class RebalanceBpEntry<TItem>
    {
        public int BackpackSlot { get; init; }
        public TItem Item { get; init; }
        public ItemFacts Facts { get; init; }
        public int RemainingStack { get; set; }
        public ItemCategory Category { get; init; }
        public BackpackSlotOutcome Outcome { get; init; }

        public RebalanceBpEntry(int backpackSlot, TItem item, ItemFacts facts, int stack, ItemCategory category, BackpackSlotOutcome outcome)
        {
            BackpackSlot = backpackSlot;
            Item = item;
            Facts = facts;
            RemainingStack = stack;
            Category = category;
            Outcome = outcome;
        }
    }

    sealed class RebalanceBpCandidate<TItem>
    {
        public TItem Item { get; init; }
        public ItemFacts Facts { get; init; }
        public int Stack { get; set; }
        public ItemCategory Category { get; init; }
        public bool NeedsClone { get; init; }
        public List<(RebalanceBpEntry<TItem> Entry, int Take)> Sources { get; } = new();

        public RebalanceBpCandidate(TItem item, ItemFacts facts, int stack, ItemCategory category, bool needsClone)
        {
            Item = item;
            Facts = facts;
            Stack = stack;
            Category = category;
            NeedsClone = needsClone;
        }
    }

    sealed class RebalanceChestState<TItem>
    {
        public RoomChestInput<TItem> Input { get; init; }
        public Dictionary<int, SlotEntry<TItem>> LockedSlots { get; } = new();
        public List<RebalancePoolStack<TItem>> Assigned { get; } = new();
        public int FreeCapacity => Math.Max(0, Input.Capacity - LockedSlots.Count);
        public int RemainingSlots => Math.Max(0, FreeCapacity - Assigned.Count);
        public bool IsSingleCategoryOverflow { get; set; }
        public ItemCategory OverflowCategory { get; set; }
        public int OverflowPartIndex { get; set; }

        public RebalanceChestState(RoomChestInput<TItem> input)
        {
            Input = input;
        }
    }

    sealed class CategoryGroup
    {
        public HashSet<ItemCategory> Categories { get; } = new();
        public int StackCount { get; set; }

        public StorageFamily PrimaryFamily =>
            Categories.Count > 0
                ? ItemClassifier.GetStorageFamily(Categories.OrderBy(c => (int)c).First())
                : StorageFamily.Misc;

        public int MinCategoryOrder =>
            Categories.Count > 0 ? Categories.Min(c => (int)c) : int.MaxValue;
    }

    public static GlobalRoomRebalancePlan<TItem> PlanGlobalRoomRebalance<TItem>(
        IReadOnlyList<RoomChestInput<TItem>> chests,
        IReadOnlyList<BackpackItemInput<TItem>> backpackItems,
        SortOptions options,
        bool portuguese,
        Func<TItem, TItem, bool>? canStack = null)
    {
        int cap = options.MaxStackCap > 0 ? options.MaxStackCap : short.MaxValue;
        var orderedInputs = OrderChestsSpatially(chests, c => c.X, c => c.Y, rowToleranceTiles: 2);

        var manualStates = new List<RebalanceChestState<TItem>>();
        var autoStates = new List<RebalanceChestState<TItem>>();
        var stateByChestIndex = new Dictionary<int, RebalanceChestState<TItem>>();
        var chestPool = new List<RebalancePoolStack<TItem>>();

        for (int i = 0; i < orderedInputs.Count; i++)
        {
            RoomChestInput<TItem> input = orderedInputs[i];
            if (input.Role is ChestRole.Ignored or ChestRole.ManualProtected)
                continue;

            var state = new RebalanceChestState<TItem>(input);
            stateByChestIndex[input.ChestIndex] = state;

            for (int s = 0; s < input.Slots.Length && s < input.Capacity; s++)
            {
                SlotEntry<TItem> slot = input.Slots[s];
                if (slot.IsEmpty)
                    continue;

                if (slot.Locked)
                {
                    state.LockedSlots[s] = slot;
                    continue;
                }

                ItemFacts facts = slot.Facts;
                ItemCategory cat = ItemClassifier.Classify(in facts);
                int fallback = input.Role == ChestRole.ManualTagged && !input.NameCategories.Contains(cat)
                    ? input.ChestIndex
                    : -1;

                chestPool.Add(new RebalancePoolStack<TItem>(
                    slot.Item, facts, slot.Stack,
                    fromChest: true,
                    originChestIndex: input.ChestIndex,
                    originSlot: s,
                    fallbackOriginChest: fallback,
                    needsClone: false,
                    category: cat));
            }

            if (input.Role == ChestRole.ManualTagged)
                manualStates.Add(state);
            else if (input.Role == ChestRole.AutoManaged)
                autoStates.Add(state);
        }

        int totalRoomFree = 0;
        for (int i = 0; i < manualStates.Count; i++)
            totalRoomFree += manualStates[i].FreeCapacity;
        for (int i = 0; i < autoStates.Count; i++)
            totalRoomFree += autoStates[i].FreeCapacity;

        // Split any oversized chest stack (> cap) into safe chunks before merging.
        chestPool = SplitOversizedChestStacks(chestPool, cap);

        // Prepare backpack entries (non-empty, non-coin, non-favorited).
        var bpEntries = new List<RebalanceBpEntry<TItem>>(backpackItems.Count);
        var bpOutcomes = new List<BackpackSlotOutcome>(backpackItems.Count);
        for (int i = 0; i < backpackItems.Count; i++)
        {
            BackpackItemInput<TItem> bp = backpackItems[i];
            ItemFacts facts = bp.Facts;
            if (facts.IsEmpty || facts.IsCoin || facts.Favorited || bp.Stack <= 0)
                continue;

            var outcome = new BackpackSlotOutcome
            {
                BackpackSlot = bp.BackpackSlot,
                OriginalStack = bp.Stack,
                RemainingStack = bp.Stack,
                TargetChestIndex = -1
            };
            bpOutcomes.Add(outcome);
            bpEntries.Add(new RebalanceBpEntry<TItem>(
                bp.BackpackSlot, bp.Item, facts, bp.Stack, ItemClassifier.Classify(in facts), outcome));
        }

        int stacksMerged = 0;
        int itemsDeposited = 0;
        bool blockedByFull = false;

        // Phase 3a: Merge all movable chest stacks among themselves.
        // Prefer stacks that are already in proper chests (FallbackOriginChest == -1) as merge targets.
        if (options.MergeStacks && chestPool.Count > 1)
        {
            chestPool.Sort((a, b) =>
            {
                int fb = (a.FallbackOriginChest >= 0 ? 1 : 0).CompareTo(b.FallbackOriginChest >= 0 ? 1 : 0);
                if (fb != 0) return fb;
                int st = b.Stack.CompareTo(a.Stack);
                if (st != 0) return st;
                int cIdx = a.OriginChestIndex.CompareTo(b.OriginChestIndex);
                if (cIdx != 0) return cIdx;
                return a.OriginSlot.CompareTo(b.OriginSlot);
            });

            for (int i = 0; i < chestPool.Count; i++)
            {
                RebalancePoolStack<TItem> dest = chestPool[i];
                if (dest.Stack <= 0) continue;
                int limit = Math.Min(dest.Facts.MaxStack, cap);
                if (limit <= 1 || dest.Stack >= limit) continue;

                for (int j = i + 1; j < chestPool.Count; j++)
                {
                    if (dest.Stack >= limit) break;
                    RebalancePoolStack<TItem> src = chestPool[j];
                    if (src.Stack <= 0) continue;
                    if (src.Facts.Type != dest.Facts.Type || src.Facts.Prefix != dest.Facts.Prefix) continue;
                    if (canStack != null && !canStack(dest.Item, src.Item)) continue;

                    int move = Math.Min(limit - dest.Stack, src.Stack);
                    if (move <= 0) continue;
                    dest.MergeSources.Add(new StackMergeSource<TItem>(src.Item, move));
                    dest.Stack += move;
                    src.Stack -= move;
                    if (src.Stack == 0)
                        stacksMerged++;
                }
            }

            chestPool.RemoveAll(s => s.Stack <= 0);
        }

        // Conservation pre-flight invariant: if oversized splits caused chest stacks to exceed total room capacity,
        // abort safely and preserve all original chest/backpack slots rather than deleting any item.
        if (chestPool.Count > totalRoomFree)
            return BuildNoOpRebalancePlan(orderedInputs, stateByChestIndex, bpOutcomes, blockedByFull: bpOutcomes.Count > 0);

        // Phase 3b: Top up partial chest stacks directly from compatible backpack items (uses 0 extra chest slots).
        // Because chestPool.Count <= totalRoomFree, every stack in chestPool is guaranteed a chest slot.
        var bpTopUpLinks = new List<(BackpackSlotOutcome Outcome, RebalancePoolStack<TItem> Target)>();
        if (options.MergeStacks && bpEntries.Count > 0 && chestPool.Count > 0)
        {
            for (int i = 0; i < chestPool.Count; i++)
            {
                RebalancePoolStack<TItem> dest = chestPool[i];
                int limit = Math.Min(dest.Facts.MaxStack, cap);
                if (limit <= 1 || dest.Stack >= limit) continue;

                for (int b = 0; b < bpEntries.Count && dest.Stack < limit; b++)
                {
                    RebalanceBpEntry<TItem> bp = bpEntries[b];
                    if (bp.RemainingStack <= 0) continue;
                    if (bp.Facts.Type != dest.Facts.Type || bp.Facts.Prefix != dest.Facts.Prefix) continue;
                    if (canStack != null && !canStack(dest.Item, bp.Item)) continue;

                    int move = Math.Min(limit - dest.Stack, bp.RemainingStack);
                    if (move <= 0) continue;

                    dest.MergeSources.Add(new StackMergeSource<TItem>(bp.Item, move));
                    dest.Stack += move;
                    bp.RemainingStack -= move;
                    bp.Outcome.RemainingStack = bp.RemainingStack;
                    itemsDeposited += move;
                    if (bp.RemainingStack == 0)
                        stacksMerged++;
                    bpTopUpLinks.Add((bp.Outcome, dest));
                }
            }
        }

        // Phase 4a: Reserve chest-origin items for ManualTagged chests matching their category.
        var remainingChestPool = new List<RebalancePoolStack<TItem>>(chestPool.Count);
        var chestPoolByCat = chestPool
            .GroupBy(s => s.Category)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x, Comparer<RebalancePoolStack<TItem>>.Create((a, b) =>
            {
                int pref = (a.FallbackOriginChest >= 0 ? 1 : 0).CompareTo(b.FallbackOriginChest >= 0 ? 1 : 0);
                if (pref != 0) return pref;
                ItemFacts fa = a.Facts;
                ItemFacts fb = b.Facts;
                int cmp = ItemClassifier.Compare(in fa, in fb, options.Mode, options.Descending);
                if (cmp != 0) return cmp;
                int cIdx = a.OriginChestIndex.CompareTo(b.OriginChestIndex);
                if (cIdx != 0) return cIdx;
                return a.OriginSlot.CompareTo(b.OriginSlot);
            })).ToList());

        var usedChestStacks = new HashSet<RebalancePoolStack<TItem>>();
        for (int m = 0; m < manualStates.Count; m++)
        {
            RebalanceChestState<TItem> mState = manualStates[m];
            foreach (ItemCategory cat in mState.Input.NameCategories)
            {
                if (!chestPoolByCat.TryGetValue(cat, out var catList))
                    continue;

                for (int i = 0; i < catList.Count && mState.RemainingSlots > 0; i++)
                {
                    RebalancePoolStack<TItem> stack = catList[i];
                    if (usedChestStacks.Contains(stack))
                        continue;

                    mState.Assigned.Add(stack);
                    stack.AssignedChestIndex = mState.Input.ChestIndex;
                    usedChestStacks.Add(stack);
                }
            }
        }

        for (int i = 0; i < chestPool.Count; i++)
        {
            if (!usedChestStacks.Contains(chestPool[i]))
                remainingChestPool.Add(chestPool[i]);
        }

        // Phase 4b: Guarantee 100% conservation of chest-origin stacks when remainingChestPool exceeds AutoManaged capacity
        // (including when autoStates.Count == 0 or ManualTagged chests filled another stack's FallbackOriginChest).
        int totalAutoFree = 0;
        for (int i = 0; i < autoStates.Count; i++)
            totalAutoFree += autoStates[i].RemainingSlots;

        if (remainingChestPool.Count > totalAutoFree)
        {
            // Pass 1: pull back misplaced stacks to their own FallbackOriginChest if it still has free space.
            for (int i = remainingChestPool.Count - 1; i >= 0 && remainingChestPool.Count > totalAutoFree; i--)
            {
                RebalancePoolStack<TItem> stack = remainingChestPool[i];
                if (stack.FallbackOriginChest >= 0 &&
                    stateByChestIndex.TryGetValue(stack.FallbackOriginChest, out var originState) &&
                    originState.RemainingSlots > 0)
                {
                    originState.Assigned.Add(stack);
                    stack.AssignedChestIndex = originState.Input.ChestIndex;
                    remainingChestPool.RemoveAt(i);
                }
            }

            // Pass 2: pull back any remaining excess stacks to their OriginChestIndex if it is a ManualTagged chest with space.
            for (int i = remainingChestPool.Count - 1; i >= 0 && remainingChestPool.Count > totalAutoFree; i--)
            {
                RebalancePoolStack<TItem> stack = remainingChestPool[i];
                if (stack.OriginChestIndex >= 0 &&
                    stateByChestIndex.TryGetValue(stack.OriginChestIndex, out var originState) &&
                    originState.Input.Role == ChestRole.ManualTagged &&
                    originState.RemainingSlots > 0)
                {
                    originState.Assigned.Add(stack);
                    stack.AssignedChestIndex = originState.Input.ChestIndex;
                    remainingChestPool.RemoveAt(i);
                }
            }

            // Pass 3: spill any remaining excess chest-origin stacks into ANY ManualTagged chest with RemainingSlots > 0
            // (preferring matching category, then matching StorageFamily, then most free slots).
            for (int i = remainingChestPool.Count - 1; i >= 0 && remainingChestPool.Count > totalAutoFree; i--)
            {
                RebalancePoolStack<TItem> stack = remainingChestPool[i];
                RebalanceChestState<TItem>? spillTarget = PickBestManualSpillTarget(manualStates, stack.Category);
                if (spillTarget == null)
                    break;

                spillTarget.Assigned.Add(stack);
                stack.AssignedChestIndex = spillTarget.Input.ChestIndex;
                remainingChestPool.RemoveAt(i);
            }
        }

        int autoFreeAfterChestItems = Math.Max(0, totalAutoFree - remainingChestPool.Count);

        // Phase 3c: Build candidate stacks from remaining backpack items, then accept only what truly fits.
        var existingChestCategories = new HashSet<ItemCategory>();
        for (int i = 0; i < chestPool.Count; i++)
            existingChestCategories.Add(chestPool[i].Category);

        var bpCandidates = BuildBackpackCandidates(bpEntries, options.MergeStacks, cap, canStack);
        var bpCatDemand = bpCandidates
            .GroupBy(c => c.Category)
            .ToDictionary(g => g.Key, g => g.Count());

        bpCandidates.Sort((a, b) =>
        {
            int hasExisting = (existingChestCategories.Contains(b.Category) ? 1 : 0).CompareTo(existingChestCategories.Contains(a.Category) ? 1 : 0);
            if (hasExisting != 0) return hasExisting;
            int demand = bpCatDemand[b.Category].CompareTo(bpCatDemand[a.Category]);
            if (demand != 0) return demand;
            ItemFacts fa = a.Facts;
            ItemFacts fb = b.Facts;
            return ItemClassifier.Compare(in fa, in fb, options.Mode, options.Descending);
        });

        var acceptedBpForAuto = new List<RebalancePoolStack<TItem>>();
        var acceptedBpLinks = new List<(BackpackSlotOutcome Outcome, RebalancePoolStack<TItem> Target)>();

        for (int i = 0; i < bpCandidates.Count; i++)
        {
            RebalanceBpCandidate<TItem> cand = bpCandidates[i];
            RebalanceChestState<TItem>? manualTarget = null;
            for (int m = 0; m < manualStates.Count; m++)
            {
                if (manualStates[m].Input.NameCategories.Contains(cand.Category) && manualStates[m].RemainingSlots > 0)
                {
                    manualTarget = manualStates[m];
                    break;
                }
            }

            if (manualTarget == null && autoFreeAfterChestItems <= 0)
            {
                blockedByFull = true;
                continue;
            }

            var poolStack = new RebalancePoolStack<TItem>(
                cand.Item, cand.Facts, cand.Stack,
                fromChest: false,
                originChestIndex: -1,
                originSlot: cand.Sources[0].Entry.BackpackSlot,
                fallbackOriginChest: -1,
                needsClone: cand.NeedsClone || cand.Sources.Count > 1,
                category: cand.Category);

            for (int s = 0; s < cand.Sources.Count; s++)
            {
                var (entry, take) = cand.Sources[s];
                if (s > 0)
                    poolStack.MergeSources.Add(new StackMergeSource<TItem>(entry.Item, take));
                entry.RemainingStack -= take;
                entry.Outcome.RemainingStack = entry.RemainingStack;
                itemsDeposited += take;
                acceptedBpLinks.Add((entry.Outcome, poolStack));
            }
            if (cand.Sources.Count > 1)
                stacksMerged += cand.Sources.Count - 1;

            if (manualTarget != null)
            {
                manualTarget.Assigned.Add(poolStack);
                poolStack.AssignedChestIndex = manualTarget.Input.ChestIndex;
            }
            else
            {
                autoFreeAfterChestItems--;
                acceptedBpForAuto.Add(poolStack);
            }
        }

        // Phase 5: Assign remaining chest-origin + accepted backpack items across AutoManaged chests.
        var autoPool = new List<RebalancePoolStack<TItem>>(remainingChestPool.Count + acceptedBpForAuto.Count);
        autoPool.AddRange(remainingChestPool);
        autoPool.AddRange(acceptedBpForAuto);

        if (autoStates.Count > 0 && autoPool.Count > 0)
        {
            AssignPoolToAutoChests(autoPool, autoStates, options);
        }

        // Guaranteed spill fallback for any stack still unassigned after Phase 5 (auto chests first, then manual chests).
        for (int i = 0; i < autoPool.Count; i++)
        {
            RebalancePoolStack<TItem> stack = autoPool[i];
            if (stack.AssignedChestIndex >= 0)
                continue;

            RebalanceChestState<TItem>? fallbackTarget = null;
            for (int c = 0; c < autoStates.Count; c++)
            {
                if (autoStates[c].RemainingSlots > 0)
                {
                    fallbackTarget = autoStates[c];
                    break;
                }
            }

            if (fallbackTarget == null && stack.FromChest)
                fallbackTarget = PickBestManualSpillTarget(manualStates, stack.Category);

            if (fallbackTarget != null)
            {
                fallbackTarget.Assigned.Add(stack);
                stack.AssignedChestIndex = fallbackTarget.Input.ChestIndex;
            }
        }

        // Defensive conservation invariant: verify EVERY chest-origin stack and EVERY accepted backpack stack was placed.
        // If anything could not be placed, abort and preserve original chest/backpack slots rather than deleting items.
        for (int i = 0; i < chestPool.Count; i++)
        {
            if (chestPool[i].AssignedChestIndex < 0)
                return BuildNoOpRebalancePlan(orderedInputs, stateByChestIndex, bpOutcomes, blockedByFull: true);
        }
        for (int i = 0; i < acceptedBpForAuto.Count; i++)
        {
            if (acceptedBpForAuto[i].AssignedChestIndex < 0)
                return BuildNoOpRebalancePlan(orderedInputs, stateByChestIndex, bpOutcomes, blockedByFull: true);
        }

        // Link backpack outcome TargetChestIndex for transfer visualization.
        for (int i = 0; i < bpTopUpLinks.Count; i++)
        {
            var (outcome, target) = bpTopUpLinks[i];
            if (outcome.TargetChestIndex < 0 && target.AssignedChestIndex >= 0)
                outcome.TargetChestIndex = target.AssignedChestIndex;
        }
        for (int i = 0; i < acceptedBpLinks.Count; i++)
        {
            var (outcome, target) = acceptedBpLinks[i];
            if (outcome.TargetChestIndex < 0 && target.AssignedChestIndex >= 0)
                outcome.TargetChestIndex = target.AssignedChestIndex;
        }

        // Phase 6 & 7: Build final per-chest plans, sort around locked favorites, suggest names, compute Changed.
        var chestPlans = new List<ChestRebalancePlan<TItem>>(manualStates.Count + autoStates.Count);
        bool anyChanged = itemsDeposited > 0;

        for (int i = 0; i < orderedInputs.Count; i++)
        {
            RoomChestInput<TItem> input = orderedInputs[i];
            if (!stateByChestIndex.TryGetValue(input.ChestIndex, out var state))
                continue;

            ChestRebalancePlan<TItem> plan = BuildChestRebalancePlan(state, options, portuguese);
            if (plan.Changed)
                anyChanged = true;
            chestPlans.Add(plan);
        }

        return new GlobalRoomRebalancePlan<TItem>
        {
            Chests = chestPlans,
            BackpackOutcomes = bpOutcomes,
            ItemsDepositedFromBackpack = itemsDeposited,
            StacksMerged = stacksMerged,
            Changed = anyChanged,
            BlockedByFullChests = blockedByFull
        };
    }

    static RebalanceChestState<TItem>? PickBestManualSpillTarget<TItem>(
        List<RebalanceChestState<TItem>> manualStates,
        ItemCategory category)
    {
        StorageFamily family = ItemClassifier.GetStorageFamily(category);
        RebalanceChestState<TItem>? best = null;
        int bestRank = int.MaxValue;
        int bestRemaining = -1;

        for (int m = 0; m < manualStates.Count; m++)
        {
            RebalanceChestState<TItem> candidate = manualStates[m];
            int remaining = candidate.RemainingSlots;
            if (remaining <= 0)
                continue;

            int rank = 2;
            if (candidate.Input.NameCategories.Contains(category))
            {
                rank = 0;
            }
            else
            {
                for (int c = 0; c < candidate.Input.NameCategories.Count; c++)
                {
                    if (ItemClassifier.GetStorageFamily(candidate.Input.NameCategories[c]) == family)
                    {
                        rank = 1;
                        break;
                    }
                }
            }

            if (rank < bestRank || (rank == bestRank && remaining > bestRemaining))
            {
                best = candidate;
                bestRank = rank;
                bestRemaining = remaining;
            }
        }

        return best;
    }

    static GlobalRoomRebalancePlan<TItem> BuildNoOpRebalancePlan<TItem>(
        List<RoomChestInput<TItem>> orderedInputs,
        Dictionary<int, RebalanceChestState<TItem>> stateByChestIndex,
        List<BackpackSlotOutcome> bpOutcomes,
        bool blockedByFull)
    {
        for (int i = 0; i < bpOutcomes.Count; i++)
        {
            bpOutcomes[i].RemainingStack = bpOutcomes[i].OriginalStack;
            bpOutcomes[i].TargetChestIndex = -1;
        }

        var chestPlans = new List<ChestRebalancePlan<TItem>>(stateByChestIndex.Count);
        for (int i = 0; i < orderedInputs.Count; i++)
        {
            RoomChestInput<TItem> input = orderedInputs[i];
            if (!stateByChestIndex.ContainsKey(input.ChestIndex))
                continue;

            int capacity = input.Capacity;
            var slots = new ChestRebalanceSlot<TItem>[capacity];
            int itemsCount = 0;

            for (int s = 0; s < capacity; s++)
            {
                if (s < input.Slots.Length && !input.Slots[s].IsEmpty)
                {
                    SlotEntry<TItem> orig = input.Slots[s];
                    slots[s] = new ChestRebalanceSlot<TItem>
                    {
                        TargetSlot = s,
                        Item = orig.Item,
                        Stack = orig.Stack,
                        IsEmpty = false,
                        Locked = orig.Locked,
                        NeedsClone = false,
                        FromBackpack = false,
                        SourceChestIndex = input.ChestIndex,
                        SourceSlot = orig.OriginalSlot,
                        Type = orig.Facts.Type,
                        Prefix = orig.Facts.Prefix
                    };
                    itemsCount++;
                }
                else
                {
                    slots[s] = new ChestRebalanceSlot<TItem>
                    {
                        TargetSlot = s,
                        Item = default,
                        Stack = 0,
                        IsEmpty = true,
                        Locked = false,
                        NeedsClone = false,
                        FromBackpack = false,
                        SourceChestIndex = -1,
                        SourceSlot = -1,
                        Type = 0,
                        Prefix = 0
                    };
                }
            }

            chestPlans.Add(new ChestRebalancePlan<TItem>
            {
                ChestIndex = input.ChestIndex,
                Role = input.Role,
                Slots = slots,
                Changed = false,
                ItemsCount = itemsCount,
                SuggestedAutoName = null
            });
        }

        return new GlobalRoomRebalancePlan<TItem>
        {
            Chests = chestPlans,
            BackpackOutcomes = bpOutcomes,
            ItemsDepositedFromBackpack = 0,
            StacksMerged = 0,
            Changed = false,
            BlockedByFullChests = blockedByFull
        };
    }

    static List<RebalancePoolStack<TItem>> SplitOversizedChestStacks<TItem>(List<RebalancePoolStack<TItem>> pool, int cap)
    {
        var result = new List<RebalancePoolStack<TItem>>(pool.Count);
        for (int i = 0; i < pool.Count; i++)
        {
            RebalancePoolStack<TItem> s = pool[i];
            if (s.Stack <= cap)
            {
                result.Add(s);
                continue;
            }

            int remaining = s.Stack;
            bool first = true;
            while (remaining > 0)
            {
                int take = Math.Min(cap, remaining);
                result.Add(new RebalancePoolStack<TItem>(
                    s.Item, s.Facts, take,
                    s.FromChest, s.OriginChestIndex, s.OriginSlot, s.FallbackOriginChest,
                    needsClone: !first,
                    category: s.Category));
                remaining -= take;
                first = false;
            }
        }
        return result;
    }

    static List<RebalanceBpCandidate<TItem>> BuildBackpackCandidates<TItem>(
        List<RebalanceBpEntry<TItem>> bpEntries,
        bool mergeStacks,
        int cap,
        Func<TItem, TItem, bool>? canStack)
    {
        var candidates = new List<RebalanceBpCandidate<TItem>>();
        for (int i = 0; i < bpEntries.Count; i++)
        {
            RebalanceBpEntry<TItem> entry = bpEntries[i];
            int remaining = entry.RemainingStack;
            if (remaining <= 0) continue;

            int limit = Math.Min(entry.Facts.MaxStack, cap);
            bool firstChunk = true;

            while (remaining > 0)
            {
                if (mergeStacks && limit > 1)
                {
                    bool mergedIntoExisting = false;
                    for (int c = 0; c < candidates.Count && remaining > 0; c++)
                    {
                        RebalanceBpCandidate<TItem> existing = candidates[c];
                        if (existing.Stack >= limit) continue;
                        if (existing.Facts.Type != entry.Facts.Type || existing.Facts.Prefix != entry.Facts.Prefix) continue;
                        if (canStack != null && !canStack(existing.Item, entry.Item)) continue;

                        int take = Math.Min(limit - existing.Stack, remaining);
                        if (take <= 0) continue;

                        existing.Stack += take;
                        existing.Sources.Add((entry, take));
                        remaining -= take;
                        mergedIntoExisting = true;
                    }
                    if (remaining <= 0 && mergedIntoExisting)
                        break;
                }

                int chunkSize = limit > 0 ? Math.Min(limit, remaining) : remaining;
                var cand = new RebalanceBpCandidate<TItem>(entry.Item, entry.Facts, chunkSize, entry.Category, needsClone: !firstChunk);
                cand.Sources.Add((entry, chunkSize));
                candidates.Add(cand);
                remaining -= chunkSize;
                firstChunk = false;
            }
        }
        return candidates;
    }

    static void AssignPoolToAutoChests<TItem>(
        List<RebalancePoolStack<TItem>> pool,
        List<RebalanceChestState<TItem>> autoStates,
        SortOptions options)
    {
        var stacksByCat = new Dictionary<ItemCategory, List<RebalancePoolStack<TItem>>>();
        for (int i = 0; i < pool.Count; i++)
        {
            RebalancePoolStack<TItem> s = pool[i];
            if (!stacksByCat.TryGetValue(s.Category, out var list))
            {
                list = new List<RebalancePoolStack<TItem>>();
                stacksByCat[s.Category] = list;
            }
            list.Add(s);
        }

        foreach (var kv in stacksByCat)
        {
            kv.Value.Sort((a, b) =>
            {
                ItemFacts fa = a.Facts;
                ItemFacts fb = b.Facts;
                int cmp = ItemClassifier.Compare(in fa, in fb, options.Mode, options.Descending);
                if (cmp != 0) return cmp;
                int cIdx = a.OriginChestIndex.CompareTo(b.OriginChestIndex);
                if (cIdx != 0) return cIdx;
                return a.OriginSlot.CompareTo(b.OriginSlot);
            });
        }

        int nChests = autoStates.Count;
        var activeCats = stacksByCat.Keys.OrderBy(c => (int)c).ToList();
        List<CategoryGroup> groups;

        if (nChests >= activeCats.Count)
        {
            // One chest per category, opening overflow chests only when the previous one hits capacity.
            groups = new List<CategoryGroup>(activeCats.Count);
            for (int i = 0; i < activeCats.Count; i++)
            {
                var g = new CategoryGroup();
                g.Categories.Add(activeCats[i]);
                g.StackCount = stacksByCat[activeCats[i]].Count;
                groups.Add(g);
            }
        }
        else
        {
            // Cluster into storage families when N < activeCategories.
            groups = activeCats
                .GroupBy(c => ItemClassifier.GetStorageFamily(c))
                .OrderBy(g => (int)g.Key)
                .Select(g =>
                {
                    var cg = new CategoryGroup();
                    foreach (ItemCategory cat in g)
                    {
                        cg.Categories.Add(cat);
                        cg.StackCount += stacksByCat[cat].Count;
                    }
                    return cg;
                })
                .ToList();

            while (groups.Count > nChests)
                MergeSmallestPair(groups);

            while (groups.Count < nChests)
            {
                if (!TrySplitLargestGroup(groups, stacksByCat))
                    break;
            }
        }

        groups.Sort((a, b) => a.MinCategoryOrder.CompareTo(b.MinCategoryOrder));

        // Attempt contiguous allocation; if capacity cannot fit cleanly, merge smallest compatible pair and retry.
        List<List<RebalanceChestState<TItem>>>? assignment = null;
        while (groups.Count >= 1)
        {
            assignment = TryAssignGroupsContiguously(groups, autoStates);
            if (assignment != null || groups.Count == 1)
                break;
            MergeSmallestPair(groups);
            groups.Sort((a, b) => a.MinCategoryOrder.CompareTo(b.MinCategoryOrder));
        }

        var unplaced = new List<RebalancePoolStack<TItem>>();

        for (int gIdx = 0; gIdx < groups.Count; gIdx++)
        {
            CategoryGroup group = groups[gIdx];
            var groupStacks = new List<RebalancePoolStack<TItem>>(group.StackCount);
            foreach (ItemCategory cat in group.Categories.OrderBy(c => (int)c))
                groupStacks.AddRange(stacksByCat[cat]);

            groupStacks.Sort((a, b) =>
            {
                ItemFacts fa = a.Facts;
                ItemFacts fb = b.Facts;
                int cmp = ItemClassifier.Compare(in fa, in fb, options.Mode, options.Descending);
                if (cmp != 0) return cmp;
                int cIdx = a.OriginChestIndex.CompareTo(b.OriginChestIndex);
                if (cIdx != 0) return cIdx;
                return a.OriginSlot.CompareTo(b.OriginSlot);
            });

            List<RebalanceChestState<TItem>> targetChests = assignment != null && gIdx < assignment.Count
                ? assignment[gIdx]
                : new List<RebalanceChestState<TItem>>();

            int curChestIdx = 0;
            var usedForGroup = new List<RebalanceChestState<TItem>>();

            for (int i = 0; i < groupStacks.Count; i++)
            {
                RebalancePoolStack<TItem> stack = groupStacks[i];
                while (curChestIdx < targetChests.Count && targetChests[curChestIdx].RemainingSlots <= 0)
                    curChestIdx++;

                if (curChestIdx < targetChests.Count)
                {
                    RebalanceChestState<TItem> target = targetChests[curChestIdx];
                    target.Assigned.Add(stack);
                    stack.AssignedChestIndex = target.Input.ChestIndex;
                    if (usedForGroup.Count == 0 || usedForGroup[^1] != target)
                        usedForGroup.Add(target);
                }
                else
                {
                    unplaced.Add(stack);
                }
            }

            if (group.Categories.Count == 1 && usedForGroup.Count >= 2)
            {
                ItemCategory onlyCat = group.Categories.First();
                for (int u = 0; u < usedForGroup.Count; u++)
                {
                    usedForGroup[u].IsSingleCategoryOverflow = true;
                    usedForGroup[u].OverflowCategory = onlyCat;
                    usedForGroup[u].OverflowPartIndex = u + 1;
                }
            }
        }

        // Capacity-safe spill for any remaining stacks (guaranteed to fit when sum(FreeCapacity) >= pool.Count).
        for (int i = 0; i < unplaced.Count; i++)
        {
            RebalancePoolStack<TItem> stack = unplaced[i];
            RebalanceChestState<TItem>? best = null;
            for (int c = 0; c < autoStates.Count; c++)
            {
                if (autoStates[c].RemainingSlots > 0)
                {
                    best = autoStates[c];
                    break;
                }
            }

            if (best != null)
            {
                best.Assigned.Add(stack);
                stack.AssignedChestIndex = best.Input.ChestIndex;
            }
        }
    }

    static List<List<RebalanceChestState<TItem>>>? TryAssignGroupsContiguously<TItem>(
        List<CategoryGroup> groups,
        List<RebalanceChestState<TItem>> autoStates)
    {
        var result = new List<List<RebalanceChestState<TItem>>>(groups.Count);
        int cursor = 0;

        for (int g = 0; g < groups.Count; g++)
        {
            int needed = groups[g].StackCount;
            if (needed <= 0)
            {
                result.Add(new List<RebalanceChestState<TItem>>());
                continue;
            }

            var slice = new List<RebalanceChestState<TItem>>();
            int provided = 0;

            while (cursor < autoStates.Count && provided < needed)
            {
                RebalanceChestState<TItem> chest = autoStates[cursor++];
                slice.Add(chest);
                provided += chest.RemainingSlots;
            }

            if (provided < needed)
                return null;

            result.Add(slice);
        }

        return result;
    }

    static void MergeSmallestPair(List<CategoryGroup> groups)
    {
        int bestA = 0;
        int bestB = 1;
        int bestScore = int.MaxValue;

        for (int i = 0; i < groups.Count; i++)
        {
            for (int j = i + 1; j < groups.Count; j++)
            {
                int combined = groups[i].StackCount + groups[j].StackCount;
                bool sameFamily = groups[i].PrimaryFamily == groups[j].PrimaryFamily;
                bool hasMisc = groups[i].PrimaryFamily == StorageFamily.Misc || groups[j].PrimaryFamily == StorageFamily.Misc;
                int penalty = sameFamily ? 0 : (hasMisc ? 1 : 3);
                int score = combined * 10 + penalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestA = i;
                    bestB = j;
                }
            }
        }

        foreach (ItemCategory cat in groups[bestB].Categories)
            groups[bestA].Categories.Add(cat);
        groups[bestA].StackCount += groups[bestB].StackCount;
        groups.RemoveAt(bestB);
    }

    static bool TrySplitLargestGroup<TItem>(
        List<CategoryGroup> groups,
        Dictionary<ItemCategory, List<RebalancePoolStack<TItem>>> stacksByCat)
    {
        CategoryGroup? candidate = null;
        for (int i = 0; i < groups.Count; i++)
        {
            CategoryGroup g = groups[i];
            if (g.Categories.Count < 2) continue;
            if (candidate == null ||
                g.StackCount > candidate.StackCount ||
                (g.StackCount == candidate.StackCount && g.Categories.Count > candidate.Categories.Count))
            {
                candidate = g;
            }
        }

        if (candidate == null)
            return false;

        ItemCategory largestCat = candidate.Categories
            .OrderByDescending(c => stacksByCat[c].Count)
            .ThenBy(c => (int)c)
            .First();

        int catCount = stacksByCat[largestCat].Count;
        candidate.Categories.Remove(largestCat);
        candidate.StackCount -= catCount;

        var split = new CategoryGroup();
        split.Categories.Add(largestCat);
        split.StackCount = catCount;
        groups.Add(split);
        return true;
    }

    static ChestRebalancePlan<TItem> BuildChestRebalancePlan<TItem>(
        RebalanceChestState<TItem> state,
        SortOptions options,
        bool portuguese)
    {
        RoomChestInput<TItem> input = state.Input;
        int capacity = input.Capacity;

        state.Assigned.Sort((a, b) =>
        {
            ItemFacts fa = a.Facts;
            ItemFacts fb = b.Facts;
            int cmp = ItemClassifier.Compare(in fa, in fb, options.Mode, options.Descending);
            if (cmp != 0) return cmp;
            int cIdx = a.OriginChestIndex.CompareTo(b.OriginChestIndex);
            if (cIdx != 0) return cIdx;
            return a.OriginSlot.CompareTo(b.OriginSlot);
        });

        var outSlots = new ChestRebalanceSlot<TItem>[capacity];
        int writeIdx = 0;
        int itemsCount = 0;
        var finalFacts = new List<ItemFacts>(capacity);

        for (int s = 0; s < capacity; s++)
        {
            if (state.LockedSlots.TryGetValue(s, out var locked))
            {
                outSlots[s] = new ChestRebalanceSlot<TItem>
                {
                    TargetSlot = s,
                    Item = locked.Item,
                    Stack = locked.Stack,
                    IsEmpty = false,
                    Locked = true,
                    NeedsClone = false,
                    FromBackpack = false,
                    SourceChestIndex = input.ChestIndex,
                    SourceSlot = locked.OriginalSlot,
                    Type = locked.Facts.Type,
                    Prefix = locked.Facts.Prefix
                };
                finalFacts.Add(locked.Facts);
                itemsCount++;
                continue;
            }

            if (writeIdx < state.Assigned.Count)
            {
                RebalancePoolStack<TItem> placed = state.Assigned[writeIdx++];
                outSlots[s] = new ChestRebalanceSlot<TItem>
                {
                    TargetSlot = s,
                    Item = placed.Item,
                    Stack = placed.Stack,
                    IsEmpty = false,
                    Locked = false,
                    NeedsClone = placed.NeedsClone,
                    FromBackpack = !placed.FromChest,
                    SourceChestIndex = placed.OriginChestIndex,
                    SourceSlot = placed.OriginSlot,
                    Type = placed.Facts.Type,
                    Prefix = placed.Facts.Prefix,
                    MergeSources = placed.MergeSources
                };
                finalFacts.Add(placed.Facts);
                itemsCount++;
            }
            else
            {
                outSlots[s] = new ChestRebalanceSlot<TItem>
                {
                    TargetSlot = s,
                    Item = default,
                    Stack = 0,
                    IsEmpty = true,
                    Locked = false,
                    NeedsClone = false,
                    FromBackpack = false,
                    SourceChestIndex = -1,
                    SourceSlot = -1,
                    Type = 0,
                    Prefix = 0
                };
            }
        }

        bool changed = false;
        for (int s = 0; s < capacity; s++)
        {
            bool origEmpty = s >= input.Slots.Length || input.Slots[s].IsEmpty;
            ChestRebalanceSlot<TItem> target = outSlots[s];
            if (origEmpty != target.IsEmpty)
            {
                changed = true;
                break;
            }

            if (!origEmpty)
            {
                SlotEntry<TItem> orig = input.Slots[s];
                if (target.FromBackpack ||
                    target.SourceChestIndex != input.ChestIndex ||
                    target.SourceSlot != orig.OriginalSlot ||
                    target.MergeSources.Count > 0 ||
                    orig.Facts.Type != target.Type ||
                    orig.Facts.Prefix != target.Prefix ||
                    orig.Stack != target.Stack ||
                    orig.Locked != target.Locked)
                {
                    changed = true;
                    break;
                }
            }
        }

        string? suggestedName = null;
        if (input.Role == ChestRole.AutoManaged)
        {
            if (itemsCount == 0)
            {
                suggestedName = "";
            }
            else if (state.IsSingleCategoryOverflow)
            {
                string baseName = ChestNamer.CategoryDisplayName(state.OverflowCategory, portuguese);
                suggestedName = ChestNamer.FormatOverflowName(baseName, state.OverflowPartIndex);
            }
            else
            {
                suggestedName = ChestNamer.SuggestName(finalFacts, portuguese);
            }
        }

        return new ChestRebalancePlan<TItem>
        {
            ChestIndex = input.ChestIndex,
            Role = input.Role,
            Slots = outSlots,
            Changed = changed,
            ItemsCount = itemsCount,
            SuggestedAutoName = suggestedName
        };
    }

    public static List<ItemSearchMatch> SearchChests(
        string? query,
        int playerTileX,
        int playerTileY,
        IReadOnlyList<ItemSearchChestInput> chests,
        bool portuguese)
    {
        var matches = new List<ItemSearchMatch>();
        string normQuery = ChestNameParser.Normalize(query);
        if (normQuery.Length == 0)
            return matches;

        for (int i = 0; i < chests.Count; i++)
        {
            ItemSearchChestInput chest = chests[i];
            var grouped = new Dictionary<string, (string DisplayName, int Total)>(StringComparer.Ordinal);
            int totalQty = 0;

            for (int j = 0; j < chest.Items.Count; j++)
            {
                var (itemName, stack) = chest.Items[j];
                if (stack <= 0 || string.IsNullOrWhiteSpace(itemName))
                    continue;

                string normName = ChestNameParser.Normalize(itemName);
                if (!normName.Contains(normQuery, StringComparison.Ordinal))
                    continue;

                if (grouped.TryGetValue(normName, out var prev))
                    grouped[normName] = (prev.DisplayName, prev.Total + stack);
                else
                    grouped[normName] = (itemName.Trim(), stack);

                totalQty += stack;
            }

            if (totalQty <= 0)
                continue;

            int dx = (chest.X + 1) - playerTileX;
            int dy = (chest.Y + 1) - playerTileY;
            int distanceTiles = (int)Math.Round(Math.Sqrt(dx * dx + dy * dy));

            var matchedItems = grouped.Values
                .OrderByDescending(v => v.Total)
                .ThenBy(v => v.DisplayName, StringComparer.OrdinalIgnoreCase)
                .Select(v => (v.DisplayName, v.Total))
                .ToList();

            matches.Add(new ItemSearchMatch
            {
                ChestIndex = chest.ChestIndex,
                X = chest.X,
                Y = chest.Y,
                ChestName = chest.Name,
                MatchedItems = matchedItems,
                TotalQuantity = totalQty,
                DistanceTiles = distanceTiles,
                DirectionText = FormatDirection(dx, dy, portuguese)
            });
        }

        matches.Sort((a, b) =>
        {
            int d = a.DistanceTiles.CompareTo(b.DistanceTiles);
            if (d != 0) return d;
            int q = b.TotalQuantity.CompareTo(a.TotalQuantity);
            if (q != 0) return q;
            return a.ChestIndex.CompareTo(b.ChestIndex);
        });

        return matches;
    }

    static string FormatDirection(int dx, int dy, bool portuguese)
    {
        if (Math.Abs(dx) <= 2 && Math.Abs(dy) <= 2)
            return portuguese ? "aqui perto" : "right here";

        var parts = new List<string>(2);
        if (Math.Abs(dy) > 2)
        {
            int distY = Math.Abs(dy);
            if (portuguese)
                parts.Add(dy < 0 ? $"{distY} blocos acima" : $"{distY} blocos abaixo");
            else
                parts.Add(dy < 0 ? $"{distY} tiles up" : $"{distY} tiles down");
        }

        if (Math.Abs(dx) > 2)
        {
            int distX = Math.Abs(dx);
            if (portuguese)
                parts.Add(dx < 0 ? $"{distX} blocos à esquerda" : $"{distX} blocos à direita");
            else
                parts.Add(dx < 0 ? $"{distX} tiles left" : $"{distX} tiles right");
        }

        return string.Join(", ", parts);
    }
}

public static class ChestNamer
{
    public const int MaxChestNameLength = 29;

    static readonly string[] PortugueseNames =
    {
        "Armas",
        "Ferramentas",
        "Armaduras",
        "Acessórios",
        "Vaidade",
        "Munição",
        "Poções",
        "Montarias",
        "Pesca",
        "Minérios",
        "Ervas",
        "Blocos",
        "Móveis",
        "Troféus",
        "Materiais",
        "Moedas",
        "Diversos"
    };

    static readonly string[] EnglishNames =
    {
        "Weapons",
        "Tools",
        "Armor",
        "Accessories",
        "Vanity",
        "Ammo",
        "Potions",
        "Mounts",
        "Fishing",
        "Ores",
        "Herbs",
        "Blocks",
        "Furniture",
        "Trophies",
        "Materials",
        "Coins",
        "Misc"
    };

    static readonly HashSet<string> AutoNamesNormalized = BuildAutoNameSet();

    static HashSet<string> BuildAutoNameSet()
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        set.Add(ChestNameParser.Normalize(MixedLabel(true)));
        set.Add(ChestNameParser.Normalize(MixedLabel(false)));

        foreach (string name in PortugueseNames)
            set.Add(ChestNameParser.Normalize(name));
        foreach (string name in EnglishNames)
            set.Add(ChestNameParser.Normalize(name));

        for (int i = 0; i < PortugueseNames.Length; i++)
        {
            for (int j = 0; j < PortugueseNames.Length; j++)
            {
                if (i == j) continue;
                string ptCombined = $"{PortugueseNames[i]} e {PortugueseNames[j]}";
                if (ptCombined.Length <= MaxChestNameLength)
                    set.Add(ChestNameParser.Normalize(ptCombined));

                string enCombined = $"{EnglishNames[i]} & {EnglishNames[j]}";
                if (enCombined.Length <= MaxChestNameLength)
                    set.Add(ChestNameParser.Normalize(enCombined));
            }
        }

        return set;
    }

    public static string CategoryDisplayName(ItemCategory category, bool portuguese)
    {
        int idx = (int)category;
        string[] table = portuguese ? PortugueseNames : EnglishNames;
        if (idx >= 0 && idx < table.Length)
            return table[idx];
        return portuguese ? "Diversos" : "Misc";
    }

    public static string MixedLabel(bool portuguese) => portuguese ? "Misto" : "Mixed";

    public static bool IsMixedLabel(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;
        string normalized = ChestNameParser.Normalize(name);
        return normalized is "misto" or "mixed";
    }

    public static string FormatOverflowName(string baseName, int partIndex)
    {
        if (partIndex <= 1)
            return baseName.Length <= MaxChestNameLength ? baseName : baseName.Substring(0, MaxChestNameLength);

        string suffix = $" {partIndex}";
        int maxBase = Math.Max(1, MaxChestNameLength - suffix.Length);
        string trimmed = baseName.Length > maxBase ? baseName.Substring(0, maxBase).TrimEnd() : baseName;
        return trimmed + suffix;
    }

    public static string? SuggestName(IEnumerable<ItemFacts> items, bool portuguese)
    {
        var counts = new Dictionary<ItemCategory, int>();
        int totalNonCoin = 0;
        int coinCount = 0;

        foreach (ItemFacts f in items)
        {
            if (f.IsEmpty) continue;
            ItemCategory cat = ItemClassifier.Classify(in f);
            if (cat == ItemCategory.Coins)
            {
                coinCount++;
                continue;
            }

            counts.TryGetValue(cat, out int prev);
            counts[cat] = prev + 1;
            totalNonCoin++;
        }

        if (totalNonCoin == 0)
        {
            return coinCount > 0 ? CategoryDisplayName(ItemCategory.Coins, portuguese) : null;
        }

        var ordered = counts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => (int)pair.Key)
            .ToList();

        var top = ordered[0];
        if (ordered.Count == 1 || top.Value * 100 >= totalNonCoin * 60)
            return CategoryDisplayName(top.Key, portuguese);

        var second = ordered[1];
        if ((top.Value + second.Value) * 100 >= totalNonCoin * 75 && second.Value * 100 >= totalNonCoin * 25)
        {
            string joiner = portuguese ? " e " : " & ";
            string combined = $"{CategoryDisplayName(top.Key, portuguese)}{joiner}{CategoryDisplayName(second.Key, portuguese)}";
            return combined.Length <= MaxChestNameLength
                ? combined
                : CategoryDisplayName(top.Key, portuguese);
        }

        return MixedLabel(portuguese);
    }

    public static bool IsAutoGeneratedName(string? chestName)
    {
        if (string.IsNullOrWhiteSpace(chestName))
            return false;

        string normalized = ChestNameParser.Normalize(chestName);
        if (AutoNamesNormalized.Contains(normalized))
            return true;

        int lastSpace = normalized.LastIndexOf(' ');
        if (lastSpace > 0 && lastSpace < normalized.Length - 1)
        {
            bool allDigits = true;
            for (int i = lastSpace + 1; i < normalized.Length; i++)
            {
                if (!char.IsDigit(normalized[i]))
                {
                    allDigits = false;
                    break;
                }
            }
            if (allDigits && AutoNamesNormalized.Contains(normalized.Substring(0, lastSpace)))
                return true;
        }

        return false;
    }

    public static string ResolveAutoName(string? currentName, string suggestedName)
    {
        if (string.IsNullOrWhiteSpace(currentName) || string.IsNullOrWhiteSpace(suggestedName))
            return suggestedName;

        string trimmedCurrent = currentName.Trim();
        string normCurrent = ChestNameParser.Normalize(trimmedCurrent);
        string normSuggested = ChestNameParser.Normalize(suggestedName);

        int lastSpace = normCurrent.LastIndexOf(' ');
        if (lastSpace > 0 && lastSpace < normCurrent.Length - 1)
        {
            bool allDigits = true;
            for (int i = lastSpace + 1; i < normCurrent.Length; i++)
            {
                if (!char.IsDigit(normCurrent[i]))
                {
                    allDigits = false;
                    break;
                }
            }

            if (allDigits && string.Equals(normCurrent.Substring(0, lastSpace), normSuggested, StringComparison.Ordinal))
                return trimmedCurrent;
        }

        return suggestedName;
    }

    public static bool CanAutoRenameRole(
        ChestRole role,
        string? currentName,
        bool updateAutoNamed,
        bool force,
        bool allowUpdateExisting = true)
    {
        if (role == ChestRole.Ignored || ChestNameParser.IsIgnored(currentName))
            return false;

        if (string.IsNullOrWhiteSpace(currentName))
            return true;

        if (force)
            return true;

        return allowUpdateExisting && updateAutoNamed && role == ChestRole.AutoManaged;
    }

    public static bool CanRenameChest(string? currentName, bool updateAutoNamed, bool force, bool isTrackedAutoNamed = false)
    {
        if (ChestNameParser.IsIgnored(currentName))
            return false;

        if (string.IsNullOrWhiteSpace(currentName))
            return true;

        if (force)
            return true;

        return updateAutoNamed && (isTrackedAutoNamed || IsMixedLabel(currentName) || IsAutoGeneratedName(currentName));
    }
}

public readonly struct PiggyBankSlotInput
{
    public int Slot { get; init; }
    public int Type { get; init; }
    public int Stack { get; init; }
    public int Prefix { get; init; }
    public bool IsEmpty { get; init; }
    public bool Favorited { get; init; }

    public PiggyBankSlotInput(int slot, int type, int stack, int prefix, bool isEmpty, bool favorited)
    {
        Slot = slot;
        Type = type;
        Stack = stack;
        Prefix = prefix;
        IsEmpty = isEmpty;
        Favorited = favorited;
    }
}

public readonly struct PlayerCoinSlotInput
{
    public int InventorySlot { get; init; }
    public int Type { get; init; }
    public int Stack { get; init; }
    public int Prefix { get; init; }
    public bool Favorited { get; init; }

    public PlayerCoinSlotInput(int inventorySlot, int type, int stack, int prefix, bool favorited)
    {
        InventorySlot = inventorySlot;
        Type = type;
        Stack = stack;
        Prefix = prefix;
        Favorited = favorited;
    }
}

public readonly struct PiggyBankSlotWrite
{
    public int Slot { get; init; }
    public int Type { get; init; }
    public int Stack { get; init; }
    public bool ClearToAir { get; init; }

    public PiggyBankSlotWrite(int slot, int type, int stack, bool clearToAir)
    {
        Slot = slot;
        Type = type;
        Stack = stack;
        ClearToAir = clearToAir;
    }
}

public readonly struct PlayerCoinSlotOutcome
{
    public int InventorySlot { get; init; }
    public int Type { get; init; }
    public int OriginalStack { get; init; }
    public int RemainingStack { get; init; }

    public int DepositedStack => OriginalStack - RemainingStack;

    public PlayerCoinSlotOutcome(int inventorySlot, int type, int originalStack, int remainingStack)
    {
        InventorySlot = inventorySlot;
        Type = type;
        OriginalStack = originalStack;
        RemainingStack = remainingStack;
    }
}

public sealed class PiggyBankCoinDepositPlan
{
    public bool Changed { get; init; }
    public int CoinsMoved { get; init; }
    public long CopperValueMoved { get; init; }
    public bool BlockedByFullPiggyBank { get; init; }
    public List<PiggyBankSlotWrite> BankWrites { get; init; } = new();
    public List<PlayerCoinSlotOutcome> PlayerOutcomes { get; init; } = new();

    public static PiggyBankCoinDepositPlan NoOp(bool blockedByFullPiggyBank = false) => new()
    {
        Changed = false,
        BlockedByFullPiggyBank = blockedByFullPiggyBank
    };
}

/// <summary>
/// Pure, exact copper-value-conserving planner for depositing player coins into the Piggy Bank
/// with Terraria's 100-to-1 coin denomination conversion (Copper -> Silver -> Gold -> Platinum).
/// </summary>
public static class PiggyBankCoinPlanner
{
    public const int CopperCoinType = 71;
    public const int SilverCoinType = 72;
    public const int GoldCoinType = 73;
    public const int PlatinumCoinType = 74;

    public const long CopperValue = 1L;
    public const long SilverValue = 100L;
    public const long GoldValue = 10_000L;
    public const long PlatinumValue = 1_000_000L;
    public const int DefaultPlatinumMaxStack = 9999;

    public static bool IsVanillaCoin(int itemType) =>
        itemType is CopperCoinType or SilverCoinType or GoldCoinType or PlatinumCoinType;

    public static long CoinUnitValue(int itemType) => itemType switch
    {
        CopperCoinType => CopperValue,
        SilverCoinType => SilverValue,
        GoldCoinType => GoldValue,
        PlatinumCoinType => PlatinumValue,
        _ => 0L
    };

    public static int RequiredSlots(long totalCopper, int platinumMaxStack = DefaultPlatinumMaxStack)
    {
        if (totalCopper <= 0)
            return 0;

        int pCap = Math.Max(1, platinumMaxStack);
        long copper = totalCopper % 100L;
        long rem = totalCopper / 100L;
        long silver = rem % 100L;
        rem /= 100L;
        long gold = rem % 100L;
        long platinum = rem / 100L;

        long platSlots = platinum == 0 ? 0 : (platinum + pCap - 1L) / pCap;
        long total = platSlots + (gold > 0 ? 1 : 0) + (silver > 0 ? 1 : 0) + (copper > 0 ? 1 : 0);
        return total > int.MaxValue ? int.MaxValue : (int)total;
    }

    public static List<(int Type, int Stack)> DecomposeCoins(long totalCopper, int platinumMaxStack = DefaultPlatinumMaxStack)
    {
        var result = new List<(int Type, int Stack)>(4);
        if (totalCopper <= 0)
            return result;

        int pCap = Math.Max(1, platinumMaxStack);
        long copper = totalCopper % 100L;
        long rem = totalCopper / 100L;
        long silver = rem % 100L;
        rem /= 100L;
        long gold = rem % 100L;
        long platinum = rem / 100L;

        while (platinum > 0)
        {
            int chunk = (int)Math.Min(platinum, pCap);
            result.Add((PlatinumCoinType, chunk));
            platinum -= chunk;
        }

        if (gold > 0)
            result.Add((GoldCoinType, (int)gold));
        if (silver > 0)
            result.Add((SilverCoinType, (int)silver));
        if (copper > 0)
            result.Add((CopperCoinType, (int)copper));

        return result;
    }

    public static PiggyBankCoinDepositPlan PlanVanillaCoinDeposit(
        IReadOnlyList<PiggyBankSlotInput> bankSlots,
        IReadOnlyList<PlayerCoinSlotInput> playerCoins,
        int platinumMaxStack = DefaultPlatinumMaxStack)
    {
        int pCap = Math.Max(1, platinumMaxStack);

        var eligiblePlayer = new List<PlayerCoinSlotInput>(playerCoins.Count);
        for (int i = 0; i < playerCoins.Count; i++)
        {
            PlayerCoinSlotInput pc = playerCoins[i];
            if (pc.Favorited || pc.Stack <= 0 || pc.Prefix != 0 || !IsVanillaCoin(pc.Type))
                continue;
            eligiblePlayer.Add(pc);
        }

        if (eligiblePlayer.Count == 0)
            return PiggyBankCoinDepositPlan.NoOp(blockedByFullPiggyBank: false);

        var existingCoinSlots = new List<PiggyBankSlotInput>();
        var emptySlotIndices = new List<int>();
        long existingBankValue = 0;

        for (int i = 0; i < bankSlots.Count; i++)
        {
            PiggyBankSlotInput bs = bankSlots[i];
            if (bs.IsEmpty)
            {
                emptySlotIndices.Add(bs.Slot);
                continue;
            }

            if (bs.Favorited || bs.Prefix != 0 || bs.Stack <= 0 || !IsVanillaCoin(bs.Type))
                continue;

            long unitVal = CoinUnitValue(bs.Type);
            if (bs.Stack > (long.MaxValue - existingBankValue) / unitVal)
                return PiggyBankCoinDepositPlan.NoOp(blockedByFullPiggyBank: true);

            existingBankValue += (long)bs.Stack * unitVal;
            existingCoinSlots.Add(bs);
        }

        var targetSlots = new List<int>(existingCoinSlots.Count + emptySlotIndices.Count);
        var originalBankBySlot = new Dictionary<int, (int Type, int Stack)>(existingCoinSlots.Count);
        for (int i = 0; i < existingCoinSlots.Count; i++)
        {
            targetSlots.Add(existingCoinSlots[i].Slot);
            originalBankBySlot[existingCoinSlots[i].Slot] = (existingCoinSlots[i].Type, existingCoinSlots[i].Stack);
        }
        for (int i = 0; i < emptySlotIndices.Count; i++)
            targetSlots.Add(emptySlotIndices[i]);

        int capacitySlots = targetSlots.Count;
        if (capacitySlots == 0 || RequiredSlots(existingBankValue, pCap) > capacitySlots)
            return PiggyBankCoinDepositPlan.NoOp(blockedByFullPiggyBank: true);

        // Prioritize highest-value denominations first (Platinum -> Gold -> Silver -> Copper),
        // and prefer freeing backpack slots (< 50) before dedicated coin slots (>= 50).
        eligiblePlayer.Sort((a, b) =>
        {
            int t = b.Type.CompareTo(a.Type);
            if (t != 0) return t;
            bool aBackpack = a.InventorySlot < 50;
            bool bBackpack = b.InventorySlot < 50;
            if (aBackpack != bBackpack) return aBackpack ? -1 : 1;
            return a.InventorySlot.CompareTo(b.InventorySlot);
        });

        long currentBankValue = existingBankValue;
        int totalCoinsMoved = 0;
        bool anyRemaining = false;
        var outcomes = new List<PlayerCoinSlotOutcome>(eligiblePlayer.Count);

        for (int i = 0; i < eligiblePlayer.Count; i++)
        {
            PlayerCoinSlotInput pc = eligiblePlayer[i];
            long unitVal = CoinUnitValue(pc.Type);
            long maxSafeAdd = (long.MaxValue - currentBankValue) / unitVal;
            int maxConsider = (int)Math.Min(pc.Stack, maxSafeAdd);
            int take = 0;

            if (maxConsider > 0)
            {
                if (RequiredSlots(currentBankValue + (long)maxConsider * unitVal, pCap) <= capacitySlots)
                {
                    take = maxConsider;
                }
                else if (pc.Type == PlatinumCoinType)
                {
                    long subPlat = currentBankValue % PlatinumValue;
                    int nonPlatSlots =
                        (subPlat % 100L > 0 ? 1 : 0) +
                        ((subPlat / 100L) % 100L > 0 ? 1 : 0) +
                        ((subPlat / 10_000L) % 100L > 0 ? 1 : 0);
                    long availPlatSlots = Math.Max(0, capacitySlots - nonPlatSlots);
                    long currentPlat = currentBankValue / PlatinumValue;
                    long maxTotalPlat = availPlatSlots > long.MaxValue / pCap ? long.MaxValue : availPlatSlots * pCap;
                    take = (int)Math.Clamp(maxTotalPlat - currentPlat, 0, maxConsider);
                }
                else
                {
                    // Find exact largest k <= maxConsider that fits (handles carry-up boundaries like 80G + 20G = 1P).
                    for (int k = maxConsider - 1; k >= 1; k--)
                    {
                        if (RequiredSlots(currentBankValue + (long)k * unitVal, pCap) <= capacitySlots)
                        {
                            take = k;
                            break;
                        }
                    }
                }
            }

            if (take > 0)
            {
                currentBankValue += (long)take * unitVal;
                totalCoinsMoved += take;
            }

            if (take < pc.Stack)
                anyRemaining = true;

            outcomes.Add(new PlayerCoinSlotOutcome(pc.InventorySlot, pc.Type, pc.Stack, pc.Stack - take));
        }

        if (totalCoinsMoved == 0)
            return PiggyBankCoinDepositPlan.NoOp(blockedByFullPiggyBank: anyRemaining);

        List<(int Type, int Stack)> finalStacks = DecomposeCoins(currentBankValue, pCap);
        if (finalStacks.Count > capacitySlots)
            return PiggyBankCoinDepositPlan.NoOp(blockedByFullPiggyBank: true);

        // Final value conservation verification before committing the plan.
        long finalBankCopper = 0;
        for (int i = 0; i < finalStacks.Count; i++)
            finalBankCopper += (long)finalStacks[i].Stack * CoinUnitValue(finalStacks[i].Type);

        long playerBeforeCopper = 0;
        long playerAfterCopper = 0;
        for (int i = 0; i < outcomes.Count; i++)
        {
            long u = CoinUnitValue(outcomes[i].Type);
            playerBeforeCopper += (long)outcomes[i].OriginalStack * u;
            playerAfterCopper += (long)outcomes[i].RemainingStack * u;
        }

        if (existingBankValue + playerBeforeCopper != finalBankCopper + playerAfterCopper)
            return PiggyBankCoinDepositPlan.NoOp(blockedByFullPiggyBank: anyRemaining);

        var writes = new List<PiggyBankSlotWrite>(Math.Max(finalStacks.Count, existingCoinSlots.Count));
        for (int i = 0; i < finalStacks.Count; i++)
        {
            int slot = targetSlots[i];
            var (type, stack) = finalStacks[i];
            if (originalBankBySlot.TryGetValue(slot, out var prev) && prev.Type == type && prev.Stack == stack)
                continue;
            writes.Add(new PiggyBankSlotWrite(slot, type, stack, clearToAir: false));
        }

        for (int i = finalStacks.Count; i < existingCoinSlots.Count; i++)
        {
            writes.Add(new PiggyBankSlotWrite(existingCoinSlots[i].Slot, 0, 0, clearToAir: true));
        }

        return new PiggyBankCoinDepositPlan
        {
            Changed = true,
            CoinsMoved = totalCoinsMoved,
            CopperValueMoved = playerBeforeCopper - playerAfterCopper,
            BlockedByFullPiggyBank = anyRemaining,
            BankWrites = writes,
            PlayerOutcomes = outcomes
        };
    }
}

