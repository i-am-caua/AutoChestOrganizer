using System;
using System.Collections.Generic;
using System.Linq;
using AutoChestOrganizerMod.Common.Configs;
using AutoChestOrganizerMod.Common.Core;
using AutoChestOrganizerMod.Common.Systems;
using BunnyLoader.Interop;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace AutoChestOrganizer.Tests;

internal static class Program
{
    static int passed;
    static int failed;

    static int Main()
    {
        Test("Classify all 17 ItemCategory values including CreativeGroup & tile heuristics", TestClassification);
        Test("Weapon sub-ranks order Melee < Ranged < Magic < Summon", TestWeaponSubRank);
        Test("ChestNameParser Portuguese & English tags + accents + ignore", TestChestNameParser);
        Test("SortEngine merges compatible stacks and respects prefix/maxStack/short.MaxValue/canStack", TestStackMerging);
        Test("SortEngine conserves exact item counts across all SortModes x asc/desc", TestConservationInvariant);
        Test("SortEngine keeps favorited items pinned in original slots", TestFavoritesPreserved);
        Test("SortEngine reports Changed=false when already sorted", TestNoOpDetection);
        Test("SortEngine.FindDominantCategory requires clear majority", TestDominantCategory);
        Test("SortEngine.RankDepositTargets prioritizes Name > Item > Dominant and skips ignored/full", TestSmartDepositPriority);
        Test("SortEngine.PlanCrossChestConsolidation merges across chests and conserves total", TestCrossChestConsolidation);
        Test("SortEngine.PlanCrossChestConsolidation respects favorites and short.MaxValue", TestConsolidationSafety);
        Test("ChestNamer single-category PT-BR/EN-US names round-trip with ChestNameParser", TestChestNamerSingleCategory);
        Test("ChestNamer two-category names fit MaxChestNameLength and round-trip both tags", TestChestNamerTwoCategories);
        Test("ChestNamer handles mixed, empty, coins-only, and overflow names", TestChestNamerMixedAndEdgeCases);
        Test("ChestNamer.CanRenameChest protects custom and ignored names and respects tracked flag", TestChestNamerProtection);
        Test("ToolsDockLayout anchors below, flips above/right, and clamps to screen", TestToolsDockLayout);
        Test("PlanSmartCategorySeeds clusters items into 2 empty chests by family", TestSmartSeedTwoEmptyChests);
        Test("PlanSmartCategorySeeds assigns 1 empty chest per category when enough exist", TestSmartSeedManyEmptyChests);
        Test("RankDepositTargets protects custom names and #ignore during empty/overflow fill", TestSmartDepositProtectsCustomAndIgnoredChests);
        Test("AutoChestRegistry tracks auto names, detects manual edits, and round-trips", TestAutoChestRegistryLifecycle);
        Test("SortEngine.OrderChestsSpatially sorts top-to-bottom (±2 tiles), left-to-right", TestSpatialChestOrdering);
        Test("PlanGlobalRoomRebalance early game: 2 empty chests + messy backpack", TestGlobalRebalanceTwoChestsEarlyGame);
        Test("PlanGlobalRoomRebalance expansion & overflow: 16 chests, 40/40 overflow, idempotence", TestGlobalRebalanceExpansionAndOverflow);
        Test("PlanGlobalRoomRebalance respects manual tagged, protected, #ignore, chest favorites & full chests", TestGlobalRebalanceRespectsManualProtectedTaggedIgnoredAndFavorites);
        Test("SortEngine.SearchChests finds partial accent-insensitive items with cardinal directions", TestItemSearchAndDirection);
        Test("CraftingRangeHelper.IsInExtendedCraftingBand excludes vanilla 600px circle to prevent double-counting", TestCraftingExtendedBandDedup);
        Test("ChestNamer preserves overflow names, respects ManualTagged role, and blocks open-time renames", TestAutoNameStabilityAndProtection);
        Test("PiggyBankCoinPlanner converts 100->1 denominations and conserves exact copper value", TestPiggyBankCoinDepositAndConversion);
        Test("PiggyBankCoinPlanner respects favorited coins, existing positions, and clears merged slots", TestPiggyBankCoinFavoritesAndSlotReuse);
        Test("PiggyBankCoinPlanner handles full/nearly-full Piggy Bank with exact partial fit & carry-up", TestPiggyBankCoinFullAndPartialFit);
        Test("PiggyBankCoinPlanner handles Platinum overflow stacks and no-op idempotence", TestPiggyBankCoinPlatinumOverflowAndNoOp);
        Test("OnPlayerAdjTiles avoids 60Hz vanilla FindRecipes loop and filters base clutter tiles", TestAdjTilesNoVanilla60HzFindRecipesLoopAndClutterFilter);
        Test("Extended crafting skips closed inventory, filters distant chests first, and releases pins", TestExtendedCraftingSkipsClosedInventoryAndDistantChests);
        Test("DepositCoinsToPiggyBank and SmartDepositNearby short-circuit empty backpacks with zero world scans", TestDepositShortCircuitsEmptyBackpackWithoutScanning);
        Test("FindNearbyChests filters distance before IsLocked/UsingChest and IsIgnored fast-path matches accents", TestFindNearbyChestsDistanceFirstAndIsIgnoredFastPath);

        Console.WriteLine($"Tests completed: {passed} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    static void Test(string name, Action body)
    {
        try
        {
            body();
            passed++;
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine($"[FAIL] {name}: {ex.Message}");
        }
    }

    static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    static void AssertEqual<T>(T expected, T actual, string label)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{label}: expected {expected}, got {actual}");
    }

    static ItemFacts Make(
        int type,
        int stack = 1,
        int maxStack = 9999,
        int prefix = 0,
        bool favorited = false,
        int rare = 0,
        int value = 0,
        int damage = 0,
        int pick = 0,
        int axe = 0,
        int hammer = 0,
        int fishingPole = 0,
        int bait = 0,
        bool accessory = false,
        bool vanity = false,
        int headSlot = -1,
        int bodySlot = -1,
        int legSlot = -1,
        int dye = 0,
        int hairDye = 0,
        int paint = 0,
        int ammo = 0,
        bool notAmmo = false,
        bool potion = false,
        int healLife = 0,
        int healMana = 0,
        bool consumable = false,
        int buffType = 0,
        int mountType = 0,
        int createTile = -1,
        int createWall = -1,
        bool tileSolid = false,
        bool tileSolidTop = false,
        bool tileFrameImportant = false,
        bool tileIsOre = false,
        bool material = false,
        bool mech = false,
        bool isCoin = false,
        bool melee = false,
        bool ranged = false,
        bool magic = false,
        bool summon = false,
        string name = "",
        string creativeGroup = "") => new()
    {
        Type = type,
        Stack = stack,
        MaxStack = maxStack,
        Prefix = prefix,
        Favorited = favorited,
        Rarity = rare,
        Value = value,
        Damage = damage,
        Pick = pick,
        Axe = axe,
        Hammer = hammer,
        FishingPole = fishingPole,
        Bait = bait,
        Accessory = accessory,
        Vanity = vanity,
        HeadSlot = headSlot,
        BodySlot = bodySlot,
        LegSlot = legSlot,
        Dye = dye,
        HairDye = hairDye,
        Paint = paint,
        Ammo = ammo,
        NotAmmo = notAmmo,
        Potion = potion,
        HealLife = healLife,
        HealMana = healMana,
        Consumable = consumable,
        BuffType = buffType,
        MountType = mountType,
        CreateTile = createTile,
        CreateWall = createWall,
        TileSolid = tileSolid,
        TileSolidTop = tileSolidTop,
        TileFrameImportant = tileFrameImportant,
        TileIsOre = tileIsOre,
        Material = material,
        Mech = mech,
        IsCoin = isCoin,
        Melee = melee,
        Ranged = ranged,
        Magic = magic,
        Summon = summon,
        Name = name,
        CreativeGroup = creativeGroup
    };

    static void TestClassification()
    {
        AssertEqual(ItemCategory.Coins, ItemClassifier.Classify(Make(73, isCoin: true, name: "Gold Coin")), "Coin");
        AssertEqual(ItemCategory.Tools, ItemClassifier.Classify(Make(1, pick: 35, damage: 5, name: "Iron Pickaxe")), "Pickaxe");
        AssertEqual(ItemCategory.Tools, ItemClassifier.Classify(Make(2, axe: 10, damage: 6, name: "Iron Axe")), "Axe");
        AssertEqual(ItemCategory.Fishing, ItemClassifier.Classify(Make(3, fishingPole: 20, name: "Fisher of Souls")), "FishingPole");
        AssertEqual(ItemCategory.Fishing, ItemClassifier.Classify(Make(11, bait: 25, name: "Worm")), "Bait");
        AssertEqual(ItemCategory.Fishing, ItemClassifier.Classify(Make(501, name: "Bass", creativeGroup: "Fish")), "Fish");
        AssertEqual(ItemCategory.Fishing, ItemClassifier.Classify(Make(502, name: "Wooden Crate", creativeGroup: "Crates")), "Crate");
        AssertEqual(ItemCategory.Weapons, ItemClassifier.Classify(Make(4, damage: 50, melee: true, name: "Terra Blade")), "Sword");
        AssertEqual(ItemCategory.Armor, ItemClassifier.Classify(Make(5, headSlot: 1, name: "Gold Helmet")), "Armor");
        AssertEqual(ItemCategory.Accessories, ItemClassifier.Classify(Make(6, accessory: true, name: "Hermes Boots")), "Accessory");
        AssertEqual(ItemCategory.VanityAndDyes, ItemClassifier.Classify(Make(7, vanity: true, headSlot: 2, name: "Top Hat")), "Vanity");
        AssertEqual(ItemCategory.VanityAndDyes, ItemClassifier.Classify(Make(8, dye: 1, name: "Red Dye")), "Dye");
        AssertEqual(ItemCategory.VanityAndDyes, ItemClassifier.Classify(Make(9, paint: 1, name: "Red Paint")), "Paint");
        AssertEqual(ItemCategory.AmmoAndExplosives, ItemClassifier.Classify(Make(10, ammo: 40, damage: 5, name: "Wooden Arrow")), "Arrow");
        AssertEqual(ItemCategory.AmmoAndExplosives, ItemClassifier.Classify(Make(166, damage: 100, consumable: true, name: "Bomb", creativeGroup: "Bombs")), "Bomb");
        AssertEqual(ItemCategory.PotionsAndFood, ItemClassifier.Classify(Make(12, potion: true, healLife: 100, consumable: true, name: "Healing Potion")), "HealingPotion");
        AssertEqual(ItemCategory.PotionsAndFood, ItemClassifier.Classify(Make(13, consumable: true, buffType: 26, name: "Cooked Fish")), "Food");
        AssertEqual(ItemCategory.MountsAndPets, ItemClassifier.Classify(Make(14, mountType: 1, name: "Slimy Saddle")), "Mount");
        AssertEqual(ItemCategory.MountsAndPets, ItemClassifier.Classify(Make(503, name: "Amethyst Hook", creativeGroup: "Hook")), "Hook");
        AssertEqual(ItemCategory.MountsAndPets, ItemClassifier.Classify(Make(504, name: "Minecart", creativeGroup: "Minecart")), "Minecart");
        AssertEqual(ItemCategory.MountsAndPets, ItemClassifier.Classify(Make(505, name: "Shadow Orb", creativeGroup: "LightPet")), "LightPet");
        AssertEqual(ItemCategory.OresAndBars, ItemClassifier.Classify(Make(15, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Copper Ore")), "Ore");
        AssertEqual(ItemCategory.OresAndBars, ItemClassifier.Classify(Make(16, createTile: 239, tileFrameImportant: true, material: true, name: "Gold Bar")), "GoldBarEN");
        AssertEqual(ItemCategory.OresAndBars, ItemClassifier.Classify(Make(17, material: true, name: "Barra de Ferro")), "GoldBarPT");
        AssertEqual(ItemCategory.OresAndBars, ItemClassifier.Classify(Make(182, material: true, name: "Diamond")), "DiamondGem");
        AssertEqual(ItemCategory.HerbsAndSeeds, ItemClassifier.Classify(Make(313, createTile: 82, material: true, name: "Daybloom")), "HerbTile82");
        AssertEqual(ItemCategory.HerbsAndSeeds, ItemClassifier.Classify(Make(307, name: "Daybloom Seeds", creativeGroup: "AlchemySeeds")), "HerbSeedGroup");
        AssertEqual(ItemCategory.HerbsAndSeeds, ItemClassifier.Classify(Make(27, createTile: 20, name: "Acorn")), "Acorn");
        AssertEqual(ItemCategory.HerbsAndSeeds, ItemClassifier.Classify(Make(62, createTile: 2, tileSolid: true, name: "Grass Seeds")), "GrassSeeds");
        AssertEqual(ItemCategory.BlocksAndWalls, ItemClassifier.Classify(Make(18, createTile: 2, tileSolid: true, name: "Dirt Block")), "Block");
        AssertEqual(ItemCategory.BlocksAndWalls, ItemClassifier.Classify(Make(19, createWall: 2, name: "Stone Wall")), "Wall");
        AssertEqual(ItemCategory.FurnitureAndStations, ItemClassifier.Classify(Make(20, createTile: 14, tileFrameImportant: true, name: "Wooden Table")), "Furniture");
        AssertEqual(ItemCategory.FurnitureAndStations, ItemClassifier.Classify(Make(33, createTile: 17, tileFrameImportant: true, name: "Furnace", creativeGroup: "CraftingObjects")), "Furnace");
        AssertEqual(ItemCategory.FurnitureAndStations, ItemClassifier.Classify(Make(21, mech: true, name: "Wire")), "Wiring");
        AssertEqual(ItemCategory.TrophiesAndBanners, ItemClassifier.Classify(Make(1682, createTile: 91, tileFrameImportant: true, name: "Slime Banner")), "Banner");
        AssertEqual(ItemCategory.TrophiesAndBanners, ItemClassifier.Classify(Make(1360, createTile: 240, tileFrameImportant: true, name: "Eye of Cthulhu Trophy")), "Trophy");
        AssertEqual(ItemCategory.TrophiesAndBanners, ItemClassifier.Classify(Make(4924, createTile: 617, tileFrameImportant: true, name: "Eye of Cthulhu Relic")), "Relic");
        AssertEqual(ItemCategory.TrophiesAndBanners, ItemClassifier.Classify(Make(506, createTile: 105, tileFrameImportant: true, name: "Heart Statue")), "Statue");
        AssertEqual(ItemCategory.Materials, ItemClassifier.Classify(Make(22, material: true, name: "Gel")), "Material");
        AssertEqual(ItemCategory.Materials, ItemClassifier.Classify(Make(43, consumable: true, name: "Suspicious Looking Eye", creativeGroup: "BossSpawners")), "BossSummon");
        AssertEqual(ItemCategory.Misc, ItemClassifier.Classify(Make(23, name: "Old Shoe")), "Misc");
    }

    static void TestWeaponSubRank()
    {
        Assert(ItemClassifier.WeaponSubRank(Make(1, melee: true)) < ItemClassifier.WeaponSubRank(Make(2, ranged: true)), "Melee < Ranged");
        Assert(ItemClassifier.WeaponSubRank(Make(2, ranged: true)) < ItemClassifier.WeaponSubRank(Make(3, magic: true)), "Ranged < Magic");
        Assert(ItemClassifier.WeaponSubRank(Make(3, magic: true)) < ItemClassifier.WeaponSubRank(Make(4, summon: true)), "Magic < Summon");
    }

    static void TestChestNameParser()
    {
        var minerios = ChestNameParser.ParseCategories("Minérios e Blocos");
        Assert(minerios.Contains(ItemCategory.OresAndBars), "Minérios -> OresAndBars");
        Assert(minerios.Contains(ItemCategory.BlocksAndWalls), "Blocos -> BlocksAndWalls");

        Assert(ChestNameParser.ParseCategories("pocoes").Contains(ItemCategory.PotionsAndFood), "pocoes without accent");
        Assert(ChestNameParser.ParseCategories("Munição & Bombas").Contains(ItemCategory.AmmoAndExplosives), "Munição & Bombas");
        Assert(ChestNameParser.ParseCategories("Pesca e Iscas").Contains(ItemCategory.Fishing), "Pesca e Iscas");
        Assert(ChestNameParser.ParseCategories("Ervas e Sementes").Contains(ItemCategory.HerbsAndSeeds), "Ervas e Sementes");
        Assert(ChestNameParser.ParseCategories("Troféus e Banners").Contains(ItemCategory.TrophiesAndBanners), "Troféus e Banners");
        Assert(ChestNameParser.ParseCategories("Ores / Bars / Gems").Contains(ItemCategory.OresAndBars), "Ores / Bars / Gems EN");
        Assert(ChestNameParser.ParseCategories("Armas").Contains(ItemCategory.Weapons), "Armas PT");
        Assert(ChestNameParser.ParseCategories("Acessórios").Contains(ItemCategory.Accessories), "Acessórios PT");

        Assert(ChestNameParser.IsIgnored("Tesouro #ignore"), "#ignore detected");
        Assert(ChestNameParser.IsIgnored("!trancar"), "!trancar detected");
        Assert(ChestNameParser.IsIgnored("Baú #FIXO"), "#FIXO case-insensitive");
        AssertEqual(0, ChestNameParser.ParseCategories("Minérios #ignore").Count, "ignored chest yields no categories");
    }

    sealed class MockItem
    {
        public int Type;
        public int Prefix;
        public bool StackableFlag = true;
    }

    static void TestStackMerging()
    {
        var slots = new List<SlotEntry<MockItem>>
        {
            new(0, new MockItem { Type = 10, Prefix = 0 }, Make(10, stack: 60, maxStack: 99), 60, false, false),
            new(1, new MockItem { Type = 10, Prefix = 0 }, Make(10, stack: 60, maxStack: 99), 60, false, false),
            new(2, new MockItem { Type = 10, Prefix = 5 }, Make(10, stack: 10, maxStack: 99, prefix: 5), 10, false, false),
            new(3, new MockItem { Type = 20, StackableFlag = true }, Make(20, stack: 5, maxStack: 99), 5, false, false),
            new(4, new MockItem { Type = 20, StackableFlag = false }, Make(20, stack: 5, maxStack: 99), 5, false, false),
            new(5, new MockItem { Type = 30 }, Make(30, stack: 30000, maxStack: 99999), 30000, false, false),
            new(6, new MockItem { Type = 30 }, Make(30, stack: 10000, maxStack: 99999), 10000, false, false),
        };

        var opts = new SortOptions
        {
            Mode = SortMode.ItemID,
            MergeStacks = true,
            RespectFavorites = true,
            MaxStackCap = short.MaxValue
        };

        var plan = SortEngine.PlanSort(slots, opts, (a, b) => a.StackableFlag && b.StackableFlag);
        Assert(plan.Changed, "Plan must report changed");

        var byTypePrefix = plan.Slots
            .Where(s => !s.IsEmpty)
            .GroupBy(s => (s.Item!.Type, s.Item.Prefix))
            .ToDictionary(g => g.Key, g => g.Select(x => x.Stack).OrderByDescending(x => x).ToList());

        AssertEqual(99, byTypePrefix[(10, 0)][0], "Type 10 first merged stack");
        AssertEqual(21, byTypePrefix[(10, 0)][1], "Type 10 remainder stack");
        AssertEqual(10, byTypePrefix[(10, 5)][0], "Type 10 prefix 5 stays separate");
        AssertEqual(2, byTypePrefix[(20, 0)].Count, "Type 20 canStack=false did not merge");
        AssertEqual(short.MaxValue, byTypePrefix[(30, 0)][0], "Type 30 capped at short.MaxValue");
        AssertEqual(40000 - short.MaxValue, byTypePrefix[(30, 0)][1], "Type 30 remainder preserved");
    }

    static void TestConservationInvariant()
    {
        foreach (SortMode mode in Enum.GetValues<SortMode>())
        {
            foreach (bool desc in new[] { false, true })
            {
                var originals = new List<(int Type, int Prefix, int Stack, ItemFacts Facts)>
                {
                    (100, 0, 50, Make(100, stack: 50, maxStack: 999, createTile: 2, tileSolid: true, rare: 0, value: 10, name: "Dirt")),
                    (200, 81, 1, Make(200, stack: 1, maxStack: 1, prefix: 81, damage: 45, melee: true, rare: 4, value: 50000, name: "Legendary Sword")),
                    (100, 0, 30, Make(100, stack: 30, maxStack: 999, createTile: 2, tileSolid: true, rare: 0, value: 10, name: "Dirt")),
                    (300, 0, 12, Make(300, stack: 12, maxStack: 99, potion: true, healLife: 100, rare: 1, value: 200, name: "Healing Potion")),
                    (400, 0, 1, Make(400, stack: 1, maxStack: 1, accessory: true, rare: 3, value: 10000, name: "Boots")),
                    (500, 0, 100, Make(500, stack: 100, maxStack: 999, isCoin: true, rare: 0, value: 1, name: "Copper Coin")),
                    (600, 0, 40, Make(600, stack: 40, maxStack: 999, material: true, rare: 2, value: 500, name: "Bone")),
                };

                var slots = new List<SlotEntry<MockItem>>();
                for (int i = 0; i < originals.Count; i++)
                {
                    var o = originals[i];
                    slots.Add(new SlotEntry<MockItem>(i, new MockItem { Type = o.Type, Prefix = o.Prefix }, o.Facts, o.Stack, false, false));
                }
                slots.Add(new SlotEntry<MockItem>(7, new MockItem(), default, 0, true, false));
                slots.Add(new SlotEntry<MockItem>(8, new MockItem(), default, 0, true, false));

                var beforeTotals = originals
                    .GroupBy(x => (x.Type, x.Prefix))
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Stack));

                var opts = new SortOptions
                {
                    Mode = mode,
                    Descending = desc,
                    MergeStacks = true,
                    RespectFavorites = true,
                    MaxStackCap = short.MaxValue
                };

                var plan = SortEngine.PlanSort(slots, opts);
                var afterTotals = plan.Slots
                    .Where(s => !s.IsEmpty)
                    .GroupBy(s => (s.Item!.Type, s.Item.Prefix))
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Stack));

                AssertEqual(beforeTotals.Count, afterTotals.Count, $"Key count ({mode}/{desc})");
                foreach (var kv in beforeTotals)
                {
                    Assert(afterTotals.TryGetValue(kv.Key, out int got) && got == kv.Value,
                        $"Conservation failed for ({kv.Key.Type},{kv.Key.Prefix}) in {mode}/{desc}");
                }
            }
        }
    }

    static void TestFavoritesPreserved()
    {
        var slots = new List<SlotEntry<MockItem>>
        {
            new(0, new MockItem { Type = 999 }, Make(999, stack: 10, maxStack: 99, createTile: 2, tileSolid: true, name: "Stone"), 10, false, false),
            new(1, new MockItem { Type = 777 }, Make(777, stack: 1, maxStack: 1, favorited: true, material: true, name: "Fav Mat"), 1, false, true),
            new(2, new MockItem { Type = 111 }, Make(111, stack: 1, maxStack: 1, damage: 20, melee: true, name: "Sword"), 1, false, false),
            new(3, new MockItem { Type = 888 }, Make(888, stack: 1, maxStack: 1, favorited: true, isCoin: true, name: "Fav Coin"), 1, false, true),
        };

        var plan = SortEngine.PlanSort(slots, SortOptions.Default);
        AssertEqual(777, plan.Slots[1].Item!.Type, "Slot 1 favorite stayed pinned");
        AssertEqual(888, plan.Slots[3].Item!.Type, "Slot 3 favorite stayed pinned");
        AssertEqual(111, plan.Slots[0].Item!.Type, "Weapon moved to slot 0");
        AssertEqual(999, plan.Slots[2].Item!.Type, "Block sorted around favorite to slot 2");
    }

    static void TestNoOpDetection()
    {
        var slots = new List<SlotEntry<MockItem>>
        {
            new(0, new MockItem { Type = 1 }, Make(1, stack: 1, maxStack: 1, damage: 20, melee: true, rare: 2, value: 100, name: "A Sword"), 1, false, false),
            new(1, new MockItem { Type = 2 }, Make(2, stack: 10, maxStack: 99, createTile: 2, tileSolid: true, rare: 0, value: 10, name: "Dirt"), 10, false, false),
            new(2, new MockItem(), default, 0, true, false),
        };

        var plan = SortEngine.PlanSort(slots, SortOptions.Default);
        Assert(!plan.Changed, "Already-sorted chest must report Changed=false");
    }

    static void TestDominantCategory()
    {
        var clear = new[]
        {
            Make(1, createTile: 2, tileSolid: true, name: "Dirt"),
            Make(2, createTile: 1, tileSolid: true, name: "Stone"),
            Make(3, createTile: 3, tileSolid: true, name: "Wood"),
            Make(4, material: true, name: "Gel"),
        };
        AssertEqual<ItemCategory?>(ItemCategory.BlocksAndWalls, SortEngine.FindDominantCategory(clear), "3/4 blocks = dominant");

        var mixed = new[]
        {
            Make(1, createTile: 2, tileSolid: true, name: "Dirt"),
            Make(2, material: true, name: "Gel"),
            Make(3, damage: 10, melee: true, name: "Sword"),
        };
        AssertEqual<ItemCategory?>(null, SortEngine.FindDominantCategory(mixed), "mixed chest has no dominant category");

        var single = new[] { Make(1, createTile: 2, tileSolid: true, name: "Dirt") };
        AssertEqual<ItemCategory?>(null, SortEngine.FindDominantCategory(single), "single item is not dominant");
    }

    static void TestSmartDepositPriority()
    {
        var ore = Make(100, stack: 20, maxStack: 999, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Iron Ore");

        var chests = new List<DepositChestSnapshot>
        {
            new() { ChestIndex = 1, Name = "Misc", DominantCategory = ItemCategory.OresAndBars, EmptySlots = 5 },
            new() { ChestIndex = 2, Name = "Random", ExistingTypes = new HashSet<int> { 100 }, ExistingTypePrefixes = new HashSet<(int, int)> { (100, 0) }, EmptySlots = 5 },
            new() { ChestIndex = 3, Name = "Minérios", NameCategories = new List<ItemCategory> { ItemCategory.OresAndBars }, EmptySlots = 5 },
            new() { ChestIndex = 4, Name = "Minérios #ignore", IsIgnored = true, NameCategories = new List<ItemCategory> { ItemCategory.OresAndBars }, EmptySlots = 10 },
            new() { ChestIndex = 5, Name = "Minérios Full", NameCategories = new List<ItemCategory> { ItemCategory.OresAndBars }, EmptySlots = 0 },
        };

        var ranked = SortEngine.RankDepositTargets(in ore, chests, true, true, true);
        AssertEqual(3, ranked.Count, "Only eligible chests returned");
        AssertEqual(3, ranked[0].ChestIndex, "Name tag wins first");
        AssertEqual(2, ranked[1].ChestIndex, "Matching item comes second");
        AssertEqual(1, ranked[2].ChestIndex, "Dominant category comes third");
    }

    static void TestCrossChestConsolidation()
    {
        var slots = new List<ChestStackSlot>
        {
            new() { ChestIndex = 0, Slot = 0, Type = 50, Prefix = 0, Stack = 30, MaxStack = 99 },
            new() { ChestIndex = 1, Slot = 0, Type = 50, Prefix = 0, Stack = 60, MaxStack = 99, NameMatchesCategory = true },
            new() { ChestIndex = 2, Slot = 0, Type = 50, Prefix = 0, Stack = 25, MaxStack = 99 },
        };

        int before = slots.Sum(s => s.Stack);
        var transfers = SortEngine.PlanCrossChestConsolidation(slots, short.MaxValue);
        int after = slots.Sum(s => s.Stack);

        AssertEqual(before, after, "Total items conserved");
        Assert(transfers.Count >= 1, "At least one transfer occurred");
        AssertEqual(99, slots[1].Stack, "Name-matched chest filled to 99");
    }

    static void TestConsolidationSafety()
    {
        var slots = new List<ChestStackSlot>
        {
            new() { ChestIndex = 0, Slot = 0, Type = 70, Prefix = 0, Stack = 30000, MaxStack = 99999 },
            new() { ChestIndex = 1, Slot = 0, Type = 70, Prefix = 0, Stack = 10000, MaxStack = 99999 },
            new() { ChestIndex = 2, Slot = 0, Type = 70, Prefix = 0, Stack = 500, MaxStack = 99999, Favorited = true },
        };

        int before = slots.Sum(s => s.Stack);
        SortEngine.PlanCrossChestConsolidation(slots, short.MaxValue);
        int after = slots.Sum(s => s.Stack);

        AssertEqual(before, after, "Total items conserved");
        AssertEqual(short.MaxValue, slots[0].Stack, "Target capped at short.MaxValue");
        AssertEqual(500, slots[2].Stack, "Favorited slot untouched");
    }

    static void TestChestNamerSingleCategory()
    {
        foreach (ItemCategory cat in Enum.GetValues<ItemCategory>())
        {
            string pt = ChestNamer.CategoryDisplayName(cat, portuguese: true);
            string en = ChestNamer.CategoryDisplayName(cat, portuguese: false);

            Assert(pt.Length > 0 && pt.Length <= ChestNamer.MaxChestNameLength, $"PT name length valid for {cat}: {pt}");
            Assert(en.Length > 0 && en.Length <= ChestNamer.MaxChestNameLength, $"EN name length valid for {cat}: {en}");

            var ptParsed = ChestNameParser.ParseCategories(pt);
            var enParsed = ChestNameParser.ParseCategories(en);
            Assert(ptParsed.Contains(cat), $"PT name '{pt}' did not round-trip to {cat}");
            Assert(enParsed.Contains(cat), $"EN name '{en}' did not round-trip to {cat}");
            Assert(ChestNamer.IsAutoGeneratedName(pt), $"PT name '{pt}' should be detected as auto-generated");
            Assert(ChestNamer.IsAutoGeneratedName(en), $"EN name '{en}' should be detected as auto-generated");
        }
    }

    static void TestChestNamerTwoCategories()
    {
        var items = new[]
        {
            Make(1, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Copper Ore"),
            Make(2, createTile: 8, tileSolid: true, tileIsOre: true, material: true, name: "Iron Ore"),
            Make(3, createTile: 2, tileSolid: true, name: "Dirt Block"),
            Make(4, createTile: 1, tileSolid: true, name: "Stone Block"),
        };

        string? pt = ChestNamer.SuggestName(items, portuguese: true);
        string? en = ChestNamer.SuggestName(items, portuguese: false);

        AssertEqual("Minérios e Blocos", pt, "PT two-category name");
        AssertEqual("Ores & Blocks", en, "EN two-category name");
        Assert(pt!.Length <= ChestNamer.MaxChestNameLength, "PT combined fits limit");
        Assert(en!.Length <= ChestNamer.MaxChestNameLength, "EN combined fits limit");

        var ptCats = ChestNameParser.ParseCategories(pt);
        Assert(ptCats.Contains(ItemCategory.OresAndBars) && ptCats.Contains(ItemCategory.BlocksAndWalls),
            "PT combined round-trips both categories");

        var enCats = ChestNameParser.ParseCategories(en);
        Assert(enCats.Contains(ItemCategory.OresAndBars) && enCats.Contains(ItemCategory.BlocksAndWalls),
            "EN combined round-trips both categories");

        Assert(ChestNamer.IsAutoGeneratedName(pt), "PT combined recognized as auto-generated");
        Assert(ChestNamer.IsAutoGeneratedName(en), "EN combined recognized as auto-generated");
    }

    static void TestChestNamerMixedAndEdgeCases()
    {
        AssertEqual<string?>(null, ChestNamer.SuggestName(Array.Empty<ItemFacts>(), portuguese: true), "Empty chest returns null");

        var coinsOnly = new[] { Make(73, isCoin: true, name: "Gold Coin") };
        AssertEqual("Moedas", ChestNamer.SuggestName(coinsOnly, portuguese: true), "Coins-only PT");
        AssertEqual("Coins", ChestNamer.SuggestName(coinsOnly, portuguese: false), "Coins-only EN");

        var coinsPlusOres = new[]
        {
            Make(73, isCoin: true, name: "Gold Coin"),
            Make(74, isCoin: true, name: "Platinum Coin"),
            Make(15, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Iron Ore"),
        };
        AssertEqual("Minérios", ChestNamer.SuggestName(coinsPlusOres, portuguese: true), "Coins ignored when non-coin items exist");

        var mixed = new[]
        {
            Make(1, damage: 20, melee: true, name: "Sword"),
            Make(2, potion: true, healLife: 100, name: "Potion"),
            Make(3, createTile: 2, tileSolid: true, name: "Dirt"),
            Make(4, material: true, name: "Gel"),
        };
        string? ptMixed = ChestNamer.SuggestName(mixed, portuguese: true);
        string? enMixed = ChestNamer.SuggestName(mixed, portuguese: false);
        AssertEqual("Misto", ptMixed, "Mixed PT");
        AssertEqual("Mixed", enMixed, "Mixed EN");
        Assert(ChestNamer.IsMixedLabel(ptMixed) && ChestNamer.IsMixedLabel(enMixed), "IsMixedLabel works");
        AssertEqual(0, ChestNameParser.ParseCategories(ptMixed).Count, "Misto must not trigger Misc tag");
        AssertEqual(0, ChestNameParser.ParseCategories(enMixed).Count, "Mixed must not trigger Misc tag");

        AssertEqual("Blocos 2", ChestNamer.FormatOverflowName("Blocos", 2), "Overflow name PT");
        AssertEqual("Blocks 3", ChestNamer.FormatOverflowName("Blocks", 3), "Overflow name EN");
        Assert(ChestNamer.IsAutoGeneratedName("Blocos 2"), "Overflow PT recognized as auto-generated");
        Assert(ChestNamer.IsAutoGeneratedName("Blocks 3"), "Overflow EN recognized as auto-generated");
    }

    static void TestChestNamerProtection()
    {
        Assert(ChestNamer.CanRenameChest("", updateAutoNamed: false, force: false), "Unnamed always allowed");
        Assert(ChestNamer.CanRenameChest("   ", updateAutoNamed: false, force: false), "Whitespace always allowed");
        Assert(ChestNamer.CanRenameChest("Minérios", updateAutoNamed: true, force: false), "Auto-named allowed when update enabled");
        Assert(!ChestNamer.CanRenameChest("Minérios", updateAutoNamed: false, force: false), "Auto-named protected when update disabled");
        Assert(!ChestNamer.CanRenameChest("Meus Tesouros", updateAutoNamed: true, force: false), "Custom name protected without force");
        Assert(ChestNamer.CanRenameChest("CustomTracked", updateAutoNamed: true, force: false, isTrackedAutoNamed: true), "Tracked auto-named allowed");
        Assert(ChestNamer.CanRenameChest("Meus Tesouros", updateAutoNamed: false, force: true), "Custom name allowed with force");
        Assert(!ChestNamer.CanRenameChest("Baú #ignore", updateAutoNamed: true, force: true), "#ignore ALWAYS protected");
        Assert(!ChestNamer.CanRenameChest("!trancar", updateAutoNamed: true, force: true), "!trancar ALWAYS protected");
        Assert(!ChestNamer.CanRenameChest("Minérios e Blocos #fixo", updateAutoNamed: true, force: true), "#fixo ALWAYS protected");
    }

    static void TestToolsDockLayout()
    {
        var (x1, y1) = ToolsDockLayout.ComputeAnchor(100, 120, 160, 44, 186f, 90f, 1280f, 720f);
        AssertEqual(100f, x1, "Below X aligns to region X");
        AssertEqual(170f, y1, "Below Y = regionBottom + gap");

        var (x2, y2) = ToolsDockLayout.ComputeAnchor(100, 620, 160, 44, 186f, 90f, 1280f, 720f);
        AssertEqual(100f, x2, "Above X aligns to region X");
        AssertEqual(524f, y2, "Above Y = regionY - panelHeight - gap");

        var (x3, y3) = ToolsDockLayout.ComputeAnchor(100, 50, 160, 220, 186f, 90f, 800f, 300f);
        AssertEqual(266f, x3, "Right fallback X = regionRight + gap");
        AssertEqual(50f, y3, "Right fallback Y aligns to region Y");

        var (x4, y4) = ToolsDockLayout.ComputeAnchor(750, 40, 120, 40, 186f, 90f, 800f, 300f);
        AssertEqual(800f - 186f - ToolsDockLayout.Margin, x4, "Right-edge X clamped inside screen");
        AssertEqual(86f, y4, "Clamped Y sits below region");
    }

    static void TestSmartSeedTwoEmptyChests()
    {
        var chests = new List<DepositChestSnapshot>
        {
            new() { ChestIndex = 0, Name = "", IsAutoOrUnnamed = true, OccupiedSlots = 0, EmptySlots = 40 },
            new() { ChestIndex = 1, Name = "", IsAutoOrUnnamed = true, OccupiedSlots = 0, EmptySlots = 40 },
        };

        var backpack = new List<ItemFacts>
        {
            Make(1, createTile: 2, tileSolid: true, name: "Dirt Block"),
            Make(2, createTile: 1, tileSolid: true, name: "Stone Block"),
            Make(3, createTile: 14, tileFrameImportant: true, name: "Wooden Table"),
            Make(4, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Copper Ore"),
            Make(5, material: true, name: "Gel"),
            Make(6, material: true, name: "Lens"),
            Make(7, damage: 20, melee: true, name: "Sword"),
            Make(8, potion: true, healLife: 50, name: "Potion"),
        };

        var seeds = SortEngine.PlanSmartCategorySeeds(backpack, chests, true, true, true);
        AssertEqual(seeds[ItemCategory.BlocksAndWalls], seeds[ItemCategory.FurnitureAndStations], "BuildingAndDecor shares Chest 0");
        AssertEqual(seeds[ItemCategory.OresAndBars], seeds[ItemCategory.Materials], "MiningAndCrafting shares Chest 1");
        Assert(seeds[ItemCategory.BlocksAndWalls] != seeds[ItemCategory.OresAndBars], "BuildingAndDecor and MiningAndCrafting split across the 2 empty chests");

        foreach (ItemFacts item in backpack)
        {
            var targets = SortEngine.RankDepositTargets(in item, chests, true, true, true, fillEmptyChests: true, categorySeeds: seeds);
            Assert(targets.Count > 0, $"Item '{item.Name}' must receive at least one target chest");
            AssertEqual(seeds[ItemClassifier.Classify(in item)], targets[0].ChestIndex, $"Item '{item.Name}' goes to seeded chest first");
        }
    }

    static void TestSmartSeedManyEmptyChests()
    {
        var chests = new List<DepositChestSnapshot>
        {
            new() { ChestIndex = 10, Name = "", IsAutoOrUnnamed = true, OccupiedSlots = 0, EmptySlots = 40 },
            new() { ChestIndex = 11, Name = "", IsAutoOrUnnamed = true, OccupiedSlots = 0, EmptySlots = 40 },
            new() { ChestIndex = 12, Name = "", IsAutoOrUnnamed = true, OccupiedSlots = 0, EmptySlots = 40 },
            new() { ChestIndex = 13, Name = "", IsAutoOrUnnamed = true, OccupiedSlots = 0, EmptySlots = 40 },
        };

        var backpack = new List<ItemFacts>
        {
            Make(1, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Iron Ore"),
            Make(2, createTile: 2, tileSolid: true, name: "Dirt Block"),
            Make(3, potion: true, healLife: 100, name: "Healing Potion"),
        };

        var seeds = SortEngine.PlanSmartCategorySeeds(backpack, chests, true, true, true);
        AssertEqual(3, seeds.Values.Distinct().Count(), "Each of the 3 categories gets its own empty chest");
    }

    static void TestSmartDepositProtectsCustomAndIgnoredChests()
    {
        var chests = new List<DepositChestSnapshot>
        {
            new() { ChestIndex = 0, Name = "Meus Tesouros", IsAutoOrUnnamed = false, OccupiedSlots = 5, EmptySlots = 35 },
            new() { ChestIndex = 1, Name = "Extra #ignore", IsIgnored = true, IsAutoOrUnnamed = true, OccupiedSlots = 0, EmptySlots = 40 },
            new() { ChestIndex = 2, Name = "Minérios", IsAutoOrUnnamed = true, OccupiedSlots = 10, EmptySlots = 30, NameCategories = new List<ItemCategory> { ItemCategory.OresAndBars }, ExistingCategories = new HashSet<ItemCategory> { ItemCategory.OresAndBars } },
            new() { ChestIndex = 3, Name = "Misto", IsAutoOrUnnamed = true, OccupiedSlots = 10, EmptySlots = 25 },
        };

        var weapon = Make(10, damage: 25, melee: true, name: "Iron Broadsword");
        var targets = SortEngine.RankDepositTargets(in weapon, chests, true, true, true, fillEmptyChests: true, categorySeeds: null);
        Assert(!targets.Any(t => t.ChestIndex == 0), "Custom manually-named chest must never receive unrelated overflow");
        Assert(!targets.Any(t => t.ChestIndex == 1), "#ignore chest must never receive overflow");
        AssertEqual(3, targets[0].ChestIndex, "Misto/unnamed auto chest preferred over category-specific Minérios");
        Assert(targets.Any(t => t.ChestIndex == 2), "Auto-named Minérios available only as last-resort overflow");
    }

    static void TestAutoChestRegistryLifecycle()
    {
        var reg = new AutoChestRegistry();
        AssertEqual(ChestRole.AutoManaged, reg.ClassifyChestRole(10, 20, ""), "Unnamed is AutoManaged");
        AssertEqual(ChestRole.AutoManaged, reg.ClassifyChestRole(10, 20, "Misto"), "Misto is AutoManaged");

        reg.RecordAutoName(10, 20, "Minérios");
        Assert(reg.IsTrackedAutoNamed(10, 20, "Minérios"), "Tracked name matches");
        AssertEqual(ChestRole.AutoManaged, reg.ClassifyChestRole(10, 20, "Minérios"), "Tracked auto-name stays AutoManaged");

        // Manual edit to tagged name removes tracking and converts to ManualTagged.
        AssertEqual(ChestRole.ManualTagged, reg.ClassifyChestRole(10, 20, "Poções"), "Edited to Poções -> ManualTagged");
        Assert(!reg.IsTrackedAutoNamed(10, 20, "Minérios"), "Old tracking cleared on mismatch");

        // Manual edit to freeform name converts to ManualProtected.
        reg.RecordAutoName(15, 20, "Blocos");
        AssertEqual(ChestRole.ManualProtected, reg.ClassifyChestRole(15, 20, "Meus Tesouros"), "Edited to custom -> ManualProtected");
        AssertEqual(ChestRole.Ignored, reg.ClassifyChestRole(15, 20, "Meus #ignore"), "#ignore is Ignored");

        // Export/Import round-trip + prune.
        reg.RecordAutoName(100, 200, "Armas");
        reg.RecordAutoName(300, 400, "Blocos 2");
        var saved = reg.ExportEntries();
        var loaded = new AutoChestRegistry();
        loaded.ImportEntries(saved);
        AssertEqual(2, loaded.Count, "Round-trip count preserved");
        loaded.PruneMissing(new HashSet<(int X, int Y)> { (100, 200) });
        AssertEqual(1, loaded.Count, "Missing coord pruned");
        Assert(loaded.IsTrackedAutoNamed(100, 200, "Armas"), "Existing coord retained");
    }

    static void TestSpatialChestOrdering()
    {
        var chests = new[]
        {
            (Id: "R2-R", X: 30, Y: 20),
            (Id: "R1-R", X: 25, Y: 10),
            (Id: "R2-L", X: 10, Y: 21), // within ±2 tiles of Y=20
            (Id: "R1-L", X: 12, Y: 11), // within ±2 tiles of Y=10
            (Id: "R1-M", X: 18, Y: 12), // within ±2 tiles of Y=10
        };

        var ordered = SortEngine.OrderChestsSpatially(chests, c => c.X, c => c.Y, rowToleranceTiles: 2);
        var ids = ordered.Select(c => c.Id).ToArray();
        AssertEqual("R1-L", ids[0], "Row 1 left");
        AssertEqual("R1-M", ids[1], "Row 1 middle");
        AssertEqual("R1-R", ids[2], "Row 1 right");
        AssertEqual("R2-L", ids[3], "Row 2 left");
        AssertEqual("R2-R", ids[4], "Row 2 right");
    }

    static SlotEntry<MockItem>[] EmptySlots(int capacity)
    {
        var arr = new SlotEntry<MockItem>[capacity];
        for (int i = 0; i < capacity; i++)
            arr[i] = new SlotEntry<MockItem>(i, new MockItem(), default, 0, true, false);
        return arr;
    }

    static RoomChestInput<MockItem> MakeRoomChest(int index, int x, int y, ChestRole role, string name = "", int capacity = 40) => new()
    {
        ChestIndex = index,
        X = x,
        Y = y,
        Capacity = capacity,
        Role = role,
        Name = name,
        NameCategories = role == ChestRole.ManualTagged ? ChestNameParser.ParseCategories(name) : new List<ItemCategory>(),
        Slots = EmptySlots(capacity)
    };

    static void PutChestItem(RoomChestInput<MockItem> chest, int slot, ItemFacts facts, bool locked = false)
    {
        chest.Slots[slot] = new SlotEntry<MockItem>(slot, new MockItem { Type = facts.Type, Prefix = facts.Prefix }, facts, facts.Stack, false, locked);
    }

    static Dictionary<(int Type, int Prefix), int> SumTotals(GlobalRoomRebalancePlan<MockItem> plan, IEnumerable<BackpackItemInput<MockItem>> backpack)
    {
        var totals = new Dictionary<(int, int), int>();
        foreach (var c in plan.Chests)
        {
            foreach (var s in c.Slots)
            {
                if (s.IsEmpty) continue;
                var key = (s.Type, s.Prefix);
                totals.TryGetValue(key, out int prev);
                totals[key] = prev + s.Stack;
            }
        }
        var bpMap = backpack.ToDictionary(b => b.BackpackSlot);
        foreach (var outcome in plan.BackpackOutcomes)
        {
            if (outcome.RemainingStack <= 0) continue;
            var f = bpMap[outcome.BackpackSlot].Facts;
            var key = (f.Type, f.Prefix);
            totals.TryGetValue(key, out int prev);
            totals[key] = prev + outcome.RemainingStack;
        }
        return totals;
    }

    static void TestGlobalRebalanceTwoChestsEarlyGame()
    {
        var c0 = MakeRoomChest(0, 10, 10, ChestRole.AutoManaged);
        var c1 = MakeRoomChest(1, 14, 10, ChestRole.AutoManaged);

        var backpack = new List<BackpackItemInput<MockItem>>
        {
            new(10, new MockItem { Type = 1 }, Make(1, stack: 50, maxStack: 999, createTile: 2, tileSolid: true, name: "Dirt"), 50),
            new(11, new MockItem { Type = 1 }, Make(1, stack: 30, maxStack: 999, createTile: 2, tileSolid: true, name: "Dirt"), 30),
            new(12, new MockItem { Type = 2 }, Make(2, stack: 10, maxStack: 999, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Copper Ore"), 10),
            new(13, new MockItem { Type = 3 }, Make(3, stack: 5, maxStack: 99, potion: true, healLife: 50, name: "Potion"), 5),
            new(14, new MockItem { Type = 4 }, Make(4, stack: 1, maxStack: 1, damage: 20, melee: true, name: "Sword"), 1),
        };

        var before = backpack.GroupBy(b => (b.Facts.Type, b.Facts.Prefix)).ToDictionary(g => g.Key, g => g.Sum(x => x.Stack));
        var plan = SortEngine.PlanGlobalRoomRebalance(new[] { c0, c1 }, backpack, SortOptions.Default, portuguese: true);
        var after = SumTotals(plan, backpack);

        Assert(plan.Changed, "Plan must change");
        Assert(!plan.BlockedByFullChests, "Plenty of space");
        AssertEqual(96, plan.ItemsDepositedFromBackpack, "All 96 items deposited");
        Assert(plan.BackpackOutcomes.All(o => o.RemainingStack == 0), "Backpack fully emptied");
        Assert(plan.Chests.All(c => c.ItemsCount > 0 && !string.IsNullOrEmpty(c.SuggestedAutoName)), "Both chests populated and named");
        foreach (var kv in before)
            AssertEqual(kv.Value, after[kv.Key], $"Conservation for type {kv.Key.Type}");
    }

    static void TestGlobalRebalanceExpansionAndOverflow()
    {
        var chests = new List<RoomChestInput<MockItem>>();
        for (int i = 0; i < 16; i++)
            chests.Add(MakeRoomChest(i, 10 + (i % 8) * 3, 10 + (i / 8) * 4, ChestRole.AutoManaged));

        // Put 45 unique non-stackable Blocks (overflows 40/40 chest!), 2 Weapons, 2 Potions into chest 0 and 1.
        for (int i = 0; i < 40; i++)
            PutChestItem(chests[0], i, Make(1000 + i, stack: 1, maxStack: 1, createTile: 2, tileSolid: true, name: $"Block {i}"));
        for (int i = 0; i < 5; i++)
            PutChestItem(chests[1], i, Make(1040 + i, stack: 1, maxStack: 1, createTile: 2, tileSolid: true, name: $"Block {40 + i}"));
        PutChestItem(chests[1], 5, Make(2000, stack: 1, maxStack: 1, damage: 25, melee: true, name: "Sword"));
        PutChestItem(chests[1], 6, Make(2001, stack: 1, maxStack: 1, damage: 30, ranged: true, name: "Bow"));
        PutChestItem(chests[1], 7, Make(3000, stack: 5, maxStack: 99, potion: true, healLife: 100, name: "Healing Potion"));
        PutChestItem(chests[1], 8, Make(3001, stack: 3, maxStack: 99, potion: true, healMana: 100, name: "Mana Potion"));

        var plan = SortEngine.PlanGlobalRoomRebalance(chests, Array.Empty<BackpackItemInput<MockItem>>(), SortOptions.Default, portuguese: true);
        AssertEqual(16, plan.Chests.Count, "All 16 chests accounted for");

        // Canonical spatial order: Weapons (0), Potions (1), Blocks (2: 40/40), Blocks 2 (3: 5/40), rest empty (4..15).
        AssertEqual("Armas", plan.Chests[0].SuggestedAutoName, "Chest 0 Weapons");
        AssertEqual(2, plan.Chests[0].ItemsCount, "Chest 0 has 2 weapons");
        AssertEqual("Poções", plan.Chests[1].SuggestedAutoName, "Chest 1 Potions");
        AssertEqual(2, plan.Chests[1].ItemsCount, "Chest 1 has 2 potions");
        AssertEqual("Blocos", plan.Chests[2].SuggestedAutoName, "Chest 2 Blocks primary");
        AssertEqual(40, plan.Chests[2].ItemsCount, "Chest 2 full 40/40");
        AssertEqual("Blocos 2", plan.Chests[3].SuggestedAutoName, "Chest 3 Blocks overflow");
        AssertEqual(5, plan.Chests[3].ItemsCount, "Chest 3 has 5 overflow blocks");
        for (int i = 4; i < 16; i++)
        {
            AssertEqual(0, plan.Chests[i].ItemsCount, $"Spare chest {i} empty");
            AssertEqual("", plan.Chests[i].SuggestedAutoName, $"Spare chest {i} unnamed");
        }

        // Verify idempotence: feed plan output back into PlanGlobalRoomRebalance.
        var secondInputs = new List<RoomChestInput<MockItem>>();
        for (int i = 0; i < plan.Chests.Count; i++)
        {
            var src = chests.First(c => c.ChestIndex == plan.Chests[i].ChestIndex);
            var next = MakeRoomChest(src.ChestIndex, src.X, src.Y, ChestRole.AutoManaged, plan.Chests[i].SuggestedAutoName ?? "");
            for (int s = 0; s < 40; s++)
            {
                var slot = plan.Chests[i].Slots[s];
                if (!slot.IsEmpty)
                {
                    var origFacts = chests.SelectMany(c => c.Slots).First(x => !x.IsEmpty && x.Facts.Type == slot.Type).Facts;
                    PutChestItem(next, s, origFacts);
                }
            }
            secondInputs.Add(next);
        }

        var secondPlan = SortEngine.PlanGlobalRoomRebalance(secondInputs, Array.Empty<BackpackItemInput<MockItem>>(), SortOptions.Default, portuguese: true);
        Assert(!secondPlan.Changed, "Second rebalance pass must be idempotent (Changed=false)");
    }

    static void TestGlobalRebalanceRespectsManualProtectedTaggedIgnoredAndFavorites()
    {
        var ignored = MakeRoomChest(0, 10, 10, ChestRole.Ignored, "Segredo #ignore");
        PutChestItem(ignored, 0, Make(99, stack: 1, maxStack: 1, createTile: 2, tileSolid: true, name: "Dirt"));

        var protectedChest = MakeRoomChest(1, 13, 10, ChestRole.ManualProtected, "Meus Tesouros");
        PutChestItem(protectedChest, 0, Make(98, stack: 1, maxStack: 1, createTile: 2, tileSolid: true, name: "Stone"));

        var tagged = MakeRoomChest(2, 16, 10, ChestRole.ManualTagged, "Poções", capacity: 2);
        PutChestItem(tagged, 0, Make(10, stack: 1, maxStack: 1, createTile: 2, tileSolid: true, name: "Misplaced Block"));

        var auto = MakeRoomChest(3, 19, 10, ChestRole.AutoManaged, "", capacity: 2);
        // Pin a favorite item in slot 1 inside the auto chest.
        PutChestItem(auto, 1, Make(555, stack: 1, maxStack: 1, favorited: true, material: true, name: "Pinned Gel"), locked: true);

        // Backpack has 1 potion (fits in tagged) + 2 swords (only 1 auto slot left -> 1 stays in backpack!).
        var backpack = new List<BackpackItemInput<MockItem>>
        {
            new(10, new MockItem { Type = 20 }, Make(20, stack: 4, maxStack: 99, potion: true, healLife: 50, name: "Healing Potion"), 4),
            new(11, new MockItem { Type = 30 }, Make(30, stack: 1, maxStack: 1, damage: 20, melee: true, name: "Sword A"), 1),
            new(12, new MockItem { Type = 31 }, Make(31, stack: 1, maxStack: 1, damage: 15, melee: true, name: "Sword B"), 1),
        };

        // Case A: Auto chest has 1 free slot (slot 0) and 1 pinned favorite (slot 1).
        // Misplaced block from ManualTagged "Poções" is cleaned out into auto[0] (priority over backpack),
        // Potion goes into "Poções"[0], favorite stays pinned in auto[1], and BOTH swords stay safely in backpack!
        var plan = SortEngine.PlanGlobalRoomRebalance(new[] { ignored, protectedChest, tagged, auto }, backpack, SortOptions.Default, portuguese: true);
        Assert(!plan.Chests.Any(c => c.ChestIndex == 0 || c.ChestIndex == 1), "Ignored and ManualProtected chests skipped completely");

        var taggedPlan = plan.Chests.First(c => c.ChestIndex == 2);
        AssertEqual(20, taggedPlan.Slots[0].Type, "Potion moved into ManualTagged Poções chest");
        Assert(taggedPlan.Slots[1].IsEmpty, "Misplaced block cleaned out of Poções into available auto chest");
        AssertEqual<string?>(null, taggedPlan.SuggestedAutoName, "ManualTagged chest never auto-renamed");

        var autoPlan = plan.Chests.First(c => c.ChestIndex == 3);
        AssertEqual(10, autoPlan.Slots[0].Type, "Misplaced chest block took priority over backpack items in auto[0]");
        AssertEqual(555, autoPlan.Slots[1].Type, "Favorited item pinned in exact chest and slot 1");
        Assert(autoPlan.Slots[1].Locked, "Favorited slot marked Locked");
        Assert(plan.BlockedByFullChests, "Full room warns BlockedByFullChests");
        AssertEqual(2, plan.BackpackOutcomes.Count(o => o.RemainingStack > 0), "Overflow backpack swords stayed protected in backpack");

        // Case B: Auto chest has 0 free slots (capacity 1, completely occupied by favorite).
        // Misplaced block must safely return to its origin ManualTagged chest instead of bouncing to backpack.
        var taggedB = MakeRoomChest(2, 16, 10, ChestRole.ManualTagged, "Poções", capacity: 2);
        PutChestItem(taggedB, 0, Make(10, stack: 1, maxStack: 1, createTile: 2, tileSolid: true, name: "Misplaced Block"));
        var fullAutoB = MakeRoomChest(3, 19, 10, ChestRole.AutoManaged, "", capacity: 1);
        PutChestItem(fullAutoB, 0, Make(555, stack: 1, maxStack: 1, favorited: true, material: true, name: "Pinned Gel"), locked: true);

        var planB = SortEngine.PlanGlobalRoomRebalance(new[] { taggedB, fullAutoB }, backpack, SortOptions.Default, portuguese: true);
        var taggedPlanB = planB.Chests.First(c => c.ChestIndex == 2);
        AssertEqual(20, taggedPlanB.Slots[0].Type, "Case B: Potion enters Poções[0]");
        AssertEqual(10, taggedPlanB.Slots[1].Type, "Case B: Misplaced block safely returned to origin chest instead of backpack");
        Assert(planB.BlockedByFullChests, "Case B: Full room warns BlockedByFullChests");
        AssertEqual(2, planB.BackpackOutcomes.Count(o => o.RemainingStack > 0), "Case B: Overflow backpack swords stayed in backpack");
    }

    static void TestItemSearchAndDirection()
    {
        var chests = new List<ItemSearchChestInput>
        {
            new()
            {
                ChestIndex = 0,
                X = 30,
                Y = 20,
                Name = "Minérios",
                Items = new List<(string, int)> { ("Minério de Ferro", 20), ("Minério de Ferro", 15), ("Barra de Ouro", 5) }
            },
            new()
            {
                ChestIndex = 1,
                X = 12,
                Y = 14,
                Name = "Armas",
                Items = new List<(string, int)> { ("Espada de Ferro", 1) }
            },
            new()
            {
                ChestIndex = 2,
                X = 100,
                Y = 100,
                Name = "Longe",
                Items = new List<(string, int)> { ("Minério de Cobre", 10) }
            }
        };

        var matches = SortEngine.SearchChests("ferro", playerTileX: 10, playerTileY: 20, chests, portuguese: true);
        AssertEqual(2, matches.Count, "Two chests match 'ferro'");
        AssertEqual(1, matches[0].ChestIndex, "Closer chest sorted first");
        AssertEqual(1, matches[0].TotalQuantity, "Sword quantity 1");
        AssertEqual(35, matches[1].TotalQuantity, "Iron ore stacks summed (20+15)");
        Assert(!matches[0].DirectionText.Contains('↗') && !matches[1].DirectionText.Contains('→'), "No Unicode arrows in direction text");
        Assert(matches[0].DirectionText.Contains("acima", StringComparison.Ordinal), "Cardinal PT-BR direction 'acima'");
        Assert(matches[1].DirectionText.Contains("direita", StringComparison.Ordinal), "Cardinal PT-BR direction 'direita'");

        // Accent-insensitive search.
        var accentMatches = SortEngine.SearchChests("minerio", playerTileX: 10, playerTileY: 20, chests, portuguese: true);
        AssertEqual(2, accentMatches.Count, "Accent-insensitive match for 'minerio'");
    }

    static void TestCraftingExtendedBandDedup()
    {
        float pPosX = 1600f, pPosY = 1600f;
        float pCtrX = 1610f, pCtrY = 1621f;

        // Chest at 10 tiles away (160px) -> inside vanilla 600px circle -> MUST be excluded!
        Assert(!CraftingRangeHelper.IsInExtendedCraftingBand(pPosX, pPosY, pCtrX, pCtrY, 110, 100, 60),
            "Chest at 10 tiles must be excluded (vanilla handles it)");

        // Chest at exactly 37 tiles away (592px) -> inside vanilla 600px circle -> MUST be excluded!
        Assert(!CraftingRangeHelper.IsInExtendedCraftingBand(pPosX, pPosY, pCtrX, pCtrY, 136, 100, 60),
            "Chest at 37 tiles must be excluded (zero double-count)");

        // Chest at 45 tiles away (720px) -> inside (600px .. 960px] -> MUST be included!
        Assert(CraftingRangeHelper.IsInExtendedCraftingBand(pPosX, pPosY, pCtrX, pCtrY, 145, 100, 60),
            "Chest at 45 tiles must be included in extended band (radius 60)");

        // Chest at 70 tiles away (1120px) -> outside radius 60 (960px) -> MUST be excluded!
        Assert(!CraftingRangeHelper.IsInExtendedCraftingBand(pPosX, pPosY, pCtrX, pCtrY, 170, 100, 60),
            "Chest at 70 tiles must be excluded when radius is 60");

        // Radius 37 or lower -> disabled!
        Assert(!CraftingRangeHelper.IsInExtendedCraftingBand(pPosX, pPosY, pCtrX, pCtrY, 145, 100, 37),
            "Extended band inactive when maxRadiusTiles <= 37");
    }

    static void TestAutoNameStabilityAndProtection()
    {
        // Overflow suffix preserved when category still matches, updated when category changes.
        AssertEqual("Blocos 2", ChestNamer.ResolveAutoName("Blocos 2", "Blocos"), "PT overflow suffix preserved");
        AssertEqual("Blocks 3", ChestNamer.ResolveAutoName("Blocks 3", "Blocks"), "EN overflow suffix preserved");
        AssertEqual("Poções", ChestNamer.ResolveAutoName("Blocos 2", "Poções"), "Overflow suffix replaced when category changes");
        AssertEqual("Armas", ChestNamer.ResolveAutoName("", "Armas"), "Unnamed chest receives suggested name");

        // Role-aware auto-rename protection & open-time (allowUpdateExisting=false) stability.
        Assert(ChestNamer.CanAutoRenameRole(ChestRole.AutoManaged, "", updateAutoNamed: false, force: false, allowUpdateExisting: false),
            "Unnamed chest allowed on open");
        Assert(!ChestNamer.CanAutoRenameRole(ChestRole.AutoManaged, "Blocos", updateAutoNamed: true, force: false, allowUpdateExisting: false),
            "Already-named auto chest must NOT be renamed on open");
        Assert(ChestNamer.CanAutoRenameRole(ChestRole.AutoManaged, "Blocos", updateAutoNamed: true, force: false, allowUpdateExisting: true),
            "Tracked auto chest can update when contents changed");
        Assert(!ChestNamer.CanAutoRenameRole(ChestRole.AutoManaged, "Blocos", updateAutoNamed: false, force: false, allowUpdateExisting: true),
            "Auto chest protected when UpdateAutoNamedChests is false");
        Assert(!ChestNamer.CanAutoRenameRole(ChestRole.ManualTagged, "Armas", updateAutoNamed: true, force: false, allowUpdateExisting: true),
            "ManualTagged chest matching category name must NOT be overwritten");
        Assert(ChestNamer.CanAutoRenameRole(ChestRole.ManualTagged, "Armas", updateAutoNamed: false, force: true, allowUpdateExisting: false),
            "ManualTagged chest allowed only with force");
        Assert(!ChestNamer.CanAutoRenameRole(ChestRole.ManualProtected, "Meus Tesouros", updateAutoNamed: true, force: false, allowUpdateExisting: true),
            "ManualProtected chest protected without force");
        Assert(!ChestNamer.CanAutoRenameRole(ChestRole.Ignored, "Blocos #ignore", updateAutoNamed: true, force: true, allowUpdateExisting: true),
            "Ignored chest ALWAYS protected");

        // Fallback ItemFacts with -1 sentinels must classify as Misc (never Armor).
        var unknownFallback = new ItemFacts
        {
            Type = 99999,
            Stack = 1,
            MaxStack = 999,
            HeadSlot = -1,
            BodySlot = -1,
            LegSlot = -1,
            CreateTile = -1,
            CreateWall = -1,
            Name = "",
            CreativeGroup = ""
        };
        AssertEqual(ItemCategory.Misc, ItemClassifier.Classify(in unknownFallback), "Fallback unknown item classifies as Misc, not Armor");
    }

    static List<PiggyBankSlotInput> MakeEmptyBank(int size = 40)
    {
        var bank = new List<PiggyBankSlotInput>(size);
        for (int i = 0; i < size; i++)
            bank.Add(new PiggyBankSlotInput(i, 0, 0, 0, isEmpty: true, favorited: false));
        return bank;
    }

    static List<PiggyBankSlotInput> ApplyBankWrites(List<PiggyBankSlotInput> bank, List<PiggyBankSlotWrite> writes)
    {
        var next = new List<PiggyBankSlotInput>(bank);
        foreach (var w in writes)
        {
            Assert(!next[w.Slot].Favorited, $"Must never write to favorited bank slot {w.Slot}");
            next[w.Slot] = w.ClearToAir
                ? new PiggyBankSlotInput(w.Slot, 0, 0, 0, isEmpty: true, favorited: false)
                : new PiggyBankSlotInput(w.Slot, w.Type, w.Stack, 0, isEmpty: false, favorited: false);
        }
        return next;
    }

    static long SumBankCopper(List<PiggyBankSlotInput> bank)
    {
        long total = 0;
        foreach (var s in bank)
        {
            if (!s.IsEmpty && PiggyBankCoinPlanner.IsVanillaCoin(s.Type))
                total += (long)s.Stack * PiggyBankCoinPlanner.CoinUnitValue(s.Type);
        }
        return total;
    }

    static void TestPiggyBankCoinDepositAndConversion()
    {
        var bank = MakeEmptyBank(40);
        // Existing coins in bank: 80 Copper, 95 Silver, 99 Gold
        bank[36] = new PiggyBankSlotInput(36, 71, 80, 0, false, false);
        bank[37] = new PiggyBankSlotInput(37, 72, 95, 0, false, false);
        bank[38] = new PiggyBankSlotInput(38, 73, 99, 0, false, false);

        // Player coins in both coin slots (50..53) and backpack (10..49)
        var playerCoins = new List<PlayerCoinSlotInput>
        {
            new(50, 71, 30, 0, false), // 30 Copper
            new(51, 72, 10, 0, false), // 10 Silver
            new(52, 73, 2, 0, false),  // 2 Gold
            new(15, 71, 5, 0, false)   // 5 Copper in backpack
        };

        long beforeCopper = SumBankCopper(bank) + 30L * 1 + 10L * 100 + 2L * 10_000 + 5L * 1;
        PiggyBankCoinDepositPlan plan = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(bank, playerCoins);

        Assert(plan.Changed, "Plan should change bank and player inventory");
        Assert(!plan.BlockedByFullPiggyBank, "Bank has plenty of room");
        AssertEqual(47, plan.CoinsMoved, "Total coin count moved (30+10+2+5)");

        var afterBank = ApplyBankWrites(bank, plan.BankWrites);
        long remainingPlayerCopper = plan.PlayerOutcomes.Sum(o => (long)o.RemainingStack * PiggyBankCoinPlanner.CoinUnitValue(o.Type));
        AssertEqual(0L, remainingPlayerCopper, "All player coins deposited");
        AssertEqual(beforeCopper, SumBankCopper(afterBank) + remainingPlayerCopper, "Exact copper value conserved");

        // Expected canonical total: 80+35=115C -> 15C + 1S; 95+10+1=106S -> 6S + 1G; 99+2+1=102G -> 2G + 1P.
        AssertEqual(74, afterBank[36].Type, "Reuses slot 36 for Platinum");
        AssertEqual(1, afterBank[36].Stack, "1 Platinum");
        AssertEqual(73, afterBank[37].Type, "Reuses slot 37 for Gold");
        AssertEqual(2, afterBank[37].Stack, "2 Gold");
        AssertEqual(72, afterBank[38].Type, "Reuses slot 38 for Silver");
        AssertEqual(6, afterBank[38].Stack, "6 Silver");
        AssertEqual(71, afterBank[0].Type, "Places 4th denomination in first empty slot 0");
        AssertEqual(15, afterBank[0].Stack, "15 Copper");
    }

    static void TestPiggyBankCoinFavoritesAndSlotReuse()
    {
        var bank = MakeEmptyBank(40);
        // Non-coin item in slot 0, favorited Gold in slot 1, non-favorited coins in slots 10, 11, 12.
        bank[0] = new PiggyBankSlotInput(0, 999, 5, 0, false, false);
        bank[1] = new PiggyBankSlotInput(1, 73, 50, 0, false, favorited: true);
        bank[10] = new PiggyBankSlotInput(10, 71, 50, 0, false, false);
        bank[11] = new PiggyBankSlotInput(11, 72, 99, 0, false, false);
        bank[12] = new PiggyBankSlotInput(12, 73, 99, 0, false, false);

        var playerCoins = new List<PlayerCoinSlotInput>
        {
            new(50, 71, 50, 0, false),           // 50 Copper -> merges bank to exact 1 Platinum!
            new(52, 73, 25, 0, favorited: true)  // Favorited Gold -> MUST stay untouched!
        };

        long bankBefore = SumBankCopper(bank);
        PiggyBankCoinDepositPlan plan = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(bank, playerCoins);
        Assert(plan.Changed, "Should deposit non-favorited copper");
        AssertEqual(50, plan.CoinsMoved, "Only 50 copper moved (favorited gold skipped)");
        AssertEqual(1, plan.PlayerOutcomes.Count, "Favorited player coin not included in outcomes");

        var afterBank = ApplyBankWrites(bank, plan.BankWrites);
        AssertEqual(999, afterBank[0].Type, "Non-coin item in slot 0 untouched");
        AssertEqual(73, afterBank[1].Type, "Favorited coin in bank slot 1 untouched");
        AssertEqual(50, afterBank[1].Stack, "Favorited coin stack in bank slot 1 untouched");
        AssertEqual(74, afterBank[10].Type, "Merged into 1 Platinum in slot 10");
        AssertEqual(1, afterBank[10].Stack, "1 Platinum stack");
        Assert(afterBank[11].IsEmpty, "Old coin slot 11 cleared to air after merge");
        Assert(afterBank[12].IsEmpty, "Old coin slot 12 cleared to air after merge");
        AssertEqual(bankBefore + 50L, SumBankCopper(afterBank), "Exact copper value conserved");
    }

    static void TestPiggyBankCoinFullAndPartialFit()
    {
        // Case 1: Completely full bank with 40 non-coin items -> blocked, 0 moved.
        var fullBank = new List<PiggyBankSlotInput>(40);
        for (int i = 0; i < 40; i++)
            fullBank.Add(new PiggyBankSlotInput(i, 500 + i, 1, 0, false, false));

        var pCoins = new List<PlayerCoinSlotInput> { new(52, 73, 50, 0, false) };
        PiggyBankCoinDepositPlan fullPlan = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(fullBank, pCoins);
        Assert(!fullPlan.Changed, "Full bank with no coin slots cannot accept coins");
        Assert(fullPlan.BlockedByFullPiggyBank, "Must report BlockedByFullPiggyBank=true");

        // Case 2: 39 non-coin items + 80 Gold in slot 39 (0 empty slots). Player has 50 Gold.
        // Depositing 20 Gold converts 80G + 20G = 100G = 1 Platinum in 1 slot, leaving 30 Gold safely in player!
        fullBank[39] = new PiggyBankSlotInput(39, 73, 80, 0, false, false);
        long before = SumBankCopper(fullBank) + 50L * 10_000;
        PiggyBankCoinDepositPlan carryPlan = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(fullBank, pCoins);
        Assert(carryPlan.Changed, "Carry-up boundary should fit 20 Gold -> 1 Platinum");
        Assert(carryPlan.BlockedByFullPiggyBank, "Remaining 30 Gold couldn't fit -> BlockedByFullPiggyBank=true");
        AssertEqual(20, carryPlan.CoinsMoved, "Exactly 20 Gold moved");
        AssertEqual(30, carryPlan.PlayerOutcomes[0].RemainingStack, "Exactly 30 Gold remains in player");
        var afterCarryBank = ApplyBankWrites(fullBank, carryPlan.BankWrites);
        AssertEqual(74, afterCarryBank[39].Type, "Slot 39 upgraded to Platinum");
        AssertEqual(1, afterCarryBank[39].Stack, "1 Platinum in slot 39");
        AssertEqual(before, SumBankCopper(afterCarryBank) + 30L * 10_000, "Exact copper value conserved");

        // Case 3: 1 empty slot + Gold & Silver in player -> prioritizes Gold (higher value) over Silver.
        fullBank[39] = new PiggyBankSlotInput(39, 0, 0, 0, isEmpty: true, favorited: false);
        var multiCoins = new List<PlayerCoinSlotInput>
        {
            new(51, 72, 40, 0, false), // 40 Silver
            new(52, 73, 15, 0, false)  // 15 Gold
        };
        PiggyBankCoinDepositPlan prioPlan = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(fullBank, multiCoins);
        Assert(prioPlan.Changed, "Gold should fit in the 1 empty slot");
        Assert(prioPlan.BlockedByFullPiggyBank, "Silver did not fit");
        AssertEqual(15, prioPlan.CoinsMoved, "Only 15 Gold moved");
        var afterPrioBank = ApplyBankWrites(fullBank, prioPlan.BankWrites);
        AssertEqual(73, afterPrioBank[39].Type, "Gold placed in slot 39");
        AssertEqual(15, afterPrioBank[39].Stack, "15 Gold in slot 39");
        var silverOutcome = prioPlan.PlayerOutcomes.First(o => o.Type == 72);
        AssertEqual(40, silverOutcome.RemainingStack, "All 40 Silver remained safely in player");
    }

    static void TestPiggyBankCoinPlatinumOverflowAndNoOp()
    {
        // Only 2 free slots available in bank, platinumMaxStack = 9999.
        var bank = new List<PiggyBankSlotInput>(40);
        for (int i = 0; i < 38; i++)
            bank.Add(new PiggyBankSlotInput(i, 500 + i, 1, 0, false, false));
        bank.Add(new PiggyBankSlotInput(38, 74, 9990, 0, false, false));
        bank.Add(new PiggyBankSlotInput(39, 0, 0, 0, isEmpty: true, favorited: false));

        // Player has 20000 Platinum across two slots -> only 9 + 9999 = 10008 Platinum can fit!
        var playerCoins = new List<PlayerCoinSlotInput>
        {
            new(12, 74, 9999, 0, false),
            new(53, 74, 9999, 0, false)
        };

        long totalBefore = SumBankCopper(bank) + (9999L + 9999L) * 1_000_000L;
        PiggyBankCoinDepositPlan plan = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(bank, playerCoins, platinumMaxStack: 9999);
        Assert(plan.Changed, "Should deposit partial Platinum up to 2 full stacks");
        Assert(plan.BlockedByFullPiggyBank, "Excess Platinum remained in player");
        AssertEqual(10008, plan.CoinsMoved, "9 + 9999 = 10008 Platinum moved");
        var afterBank = ApplyBankWrites(bank, plan.BankWrites);
        AssertEqual(9999, afterBank[38].Stack, "Slot 38 topped up to 9999 Platinum");
        AssertEqual(9999, afterBank[39].Stack, "Slot 39 filled to 9999 Platinum");
        long remCopper = plan.PlayerOutcomes.Sum(o => (long)o.RemainingStack * 1_000_000L);
        AssertEqual(totalBefore, SumBankCopper(afterBank) + remCopper, "Exact Platinum copper conservation");

        // No-op when player has only favorited coins or no coins.
        var favOnly = new List<PlayerCoinSlotInput> { new(52, 73, 10, 0, favorited: true) };
        PiggyBankCoinDepositPlan noOp = PiggyBankCoinPlanner.PlanVanillaCoinDeposit(MakeEmptyBank(40), favOnly);
        Assert(!noOp.Changed, "Favorited coins only -> Changed=false");
        Assert(!noOp.BlockedByFullPiggyBank, "Not blocked when no eligible coins exist");
    }

    static void ResetRuntimeTestState()
    {
        Chest.ResetStubs();
        Player.ResetStubs();
        Tilemap.Backing = null;
        Tilemap.ReadCount = 0;
        Terraria.Main.gameMenu = false;
        Terraria.Main.dedServ = false;
        Terraria.Main.netMode = NetmodeID.SinglePlayer;
        Terraria.Main.myPlayer = 0;
        Terraria.Main.playerInventory = false;
        Terraria.Main.maxTilesX = 4200;
        Terraria.Main.maxTilesY = 1200;
        Terraria.Main.mouseItem = default;
        Terraria.Main.chest = default;
        Terraria.Main.projectile = default;
        Terraria.Main.tileSolid = default;
        Terraria.Main.tileFrameImportant = default;
        AutoChestConfig.Instance = new AutoChestConfig();
        ChestOrganizerService.ClearCaches();
    }

    static void TestAdjTilesNoVanilla60HzFindRecipesLoopAndClutterFilter()
    {
        ResetRuntimeTestState();
        try
        {
            var frameImp = new bool[700];
            frameImp[4] = true;   // Torch (clutter)
            frameImp[17] = true;  // Furnace (station)
            frameImp[18] = true;  // WorkBench (station)
            frameImp[19] = true;  // Platform (clutter)
            frameImp[21] = true;  // Chest (clutter)
            frameImp[77] = true;  // Hellforge (station -> also implies Furnace 17)
            Terraria.Main.tileFrameImportant = new GameArray<bool>(frameImp);

            var solid = new bool[700];
            solid[0] = true; // Dirt block
            Terraria.Main.tileSolid = new GameArray<bool>(solid);

            Tilemap.Backing = new Dictionary<(int X, int Y), Tile>
            {
                [(100, 100)] = new Tile(true, 18),  // Vanilla WorkBench within 4 tiles
                [(110, 100)] = new Tile(true, 17),  // Extended Furnace 10 tiles away
                [(111, 100)] = new Tile(true, 21),  // Chest clutter 11 tiles away
                [(112, 100)] = new Tile(true, 4),   // Torch clutter 12 tiles away
                [(113, 100)] = new Tile(true, 19),  // Platform clutter 13 tiles away
                [(109, 100)] = new Tile(true, 0),   // Dirt solid block 9 tiles away
            };

            var adjBacking = new bool[700];
            var oldAdjBacking = new bool[700];
            var playerData = new PlayerStubData
            {
                WhoAmI = 0,
                Active = true,
                Center = new Vector2(100 * 16f + 8f, 100 * 16f + 8f),
                Position = new Vector2(100 * 16f, 100 * 16f),
                AdjTile = new GameArray<bool>(adjBacking)
            };
            Player player = Player.CreateStub(playerData);

            int vanillaFindRecipesCalls = 0;
            void VanillaAdjTiles(Player p)
            {
                // Faithful simulation of Terraria's Player.AdjTiles():
                for (int i = 0; i < adjBacking.Length; i++)
                {
                    oldAdjBacking[i] = adjBacking[i];
                    adjBacking[i] = false;
                }
                // Only vanilla WorkBench (18) is within 4 tiles:
                adjBacking[18] = true;

                bool changed = false;
                for (int i = 0; i < adjBacking.Length; i++)
                {
                    if (oldAdjBacking[i] != adjBacking[i])
                    {
                        changed = true;
                        break;
                    }
                }
                if (changed)
                    vanillaFindRecipesCalls++;
            }

            var system = new AutoChestSystem();
            AutoChestConfig.Instance.ExtendCraftingStationRange = true;
            AutoChestConfig.Instance.CraftingStationRadius = 20;
            Terraria.Main.playerInventory = true;

            // Tick 1: inventory opens -> vanilla sees WorkBench appear (1 call), mod adds Furnace (17) and sets pending refresh.
            system.InvokeOnPlayerAdjTiles(VanillaAdjTiles, player);
            AssertEqual(1, vanillaFindRecipesCalls, "Vanilla FindRecipes fires once on initial WorkBench detection");
            Assert(adjBacking[18], "Vanilla WorkBench must stay active");
            Assert(adjBacking[17], "Extended Furnace must be active");
            Assert(!adjBacking[21], "Chest tile must be filtered out as clutter");
            Assert(!adjBacking[4], "Torch tile must be filtered out as clutter");
            Assert(!adjBacking[19], "Platform tile must be filtered out as clutter");
            Assert(!adjBacking[0], "Solid dirt block must be filtered out");
            Assert(system.ConsumePendingRecipeRefresh(), "First tick should request one recipe refresh");

            int readsAfterFirstScan = Tilemap.ReadCount;
            Assert(readsAfterFirstScan > 0, "Initial station scan should read tiles");

            // Ticks 2..10 standing still: MUST trigger ZERO vanilla FindRecipes, ZERO mod refreshes, ZERO tile scans!
            for (int tick = 2; tick <= 10; tick++)
            {
                system.InvokeOnPlayerAdjTiles(VanillaAdjTiles, player);
                Assert(adjBacking[17], $"Extended Furnace must remain active on tick {tick}");
                Assert(adjBacking[18], $"Vanilla WorkBench must remain active on tick {tick}");
                Assert(!system.ConsumePendingRecipeRefresh(), $"No redundant mod recipe refresh on idle tick {tick}");
            }

            AssertEqual(1, vanillaFindRecipesCalls, "Vanilla FindRecipes MUST NOT fire on ticks 2..10 (60Hz loop fixed)");
            AssertEqual(readsAfterFirstScan, Tilemap.ReadCount, "Tile scan MUST stay throttled on idle ticks 2..10");

            // Closing inventory must revert extended Furnace cleanly without triggering vanilla oldAdjTile mismatch!
            Terraria.Main.playerInventory = false;
            system.InvokeOnPlayerAdjTiles(VanillaAdjTiles, player);
            Assert(!adjBacking[17], "Extended Furnace must be reverted when inventory closes");
            Assert(adjBacking[18], "Vanilla WorkBench remains set by vanilla");
            AssertEqual(1, vanillaFindRecipesCalls, "Closing inventory must not trigger phantom vanilla FindRecipes");
        }
        finally
        {
            ResetRuntimeTestState();
        }
    }

    static void TestExtendedCraftingSkipsClosedInventoryAndDistantChests()
    {
        ResetRuntimeTestState();
        try
        {
            var chests = new Chest[600];
            // 500 distant world chests (far outside CraftingChestRadius = 60).
            for (int i = 0; i < 500; i++)
            {
                var distantItems = new ChestItem[40];
                distantItems[0] = new ChestItem { type = 9, stack = 50, maxStack = 9999 };
                chests[i] = Chest.CreateStub(new ChestStubData
                {
                    Index = i,
                    X = 2000 + i * 2,
                    Y = 800,
                    Name = "Distant",
                    Item = new GameArray<ChestItem>(distantItems)
                });
            }

            // 1 chest in the extended band: 45 tiles away (720px > 600px vanilla, <= 960px extended radius 60).
            var bandItems = new ChestItem[40];
            bandItems[0] = new ChestItem { type = 9, stack = 25, maxStack = 9999 };
            chests[500] = Chest.CreateStub(new ChestStubData
            {
                Index = 500,
                X = 145,
                Y = 100,
                Name = "Madeira",
                Item = new GameArray<ChestItem>(bandItems),
                GetItemHandler = slot => slot == 0 ? new Item(9, 25) : default
            });

            Terraria.Main.chest = new GameArray<Chest>(chests);

            Player player = Player.CreateStub(new PlayerStubData
            {
                WhoAmI = 0,
                Active = true,
                Position = new Vector2(100 * 16f, 100 * 16f),
                Center = new Vector2(100 * 16f + 8f, 100 * 16f + 8f)
            });

            var cfg = AutoChestConfig.Instance;
            cfg.ExtendCraftingChestRange = true;
            cfg.CraftingChestRadius = 60;

            // 1. Inventory CLOSED: must return empty with ZERO chest checks and ZERO pins!
            Terraria.Main.playerInventory = false;
            var closedMaterials = ChestOrganizerService.CollectExtendedCraftingMaterials(player, cfg, out _).ToList();
            AssertEqual(0, closedMaterials.Count, "Closed inventory must collect 0 extended materials");
            AssertEqual(0, ChestOrganizerService.ActiveExtendedCraftPinCount, "Closed inventory must hold 0 pins");
            AssertEqual(0, Chest.IsLockedCalls, "Closed inventory must call IsLocked 0 times");
            AssertEqual(0, Chest.UsingChestCalls, "Closed inventory must call UsingChest 0 times");

            // 2. Inventory OPEN: must skip all 500 distant chests before calling IsLocked, and skip UsingChest in singleplayer!
            Terraria.Main.playerInventory = true;
            var openMaterials = ChestOrganizerService.CollectExtendedCraftingMaterials(player, cfg, out _).ToList();
            AssertEqual(1, openMaterials.Count, "Should collect 1 item from extended-band chest");
            AssertEqual(1, ChestOrganizerService.ActiveExtendedCraftPinCount, "Should pin collected item");
            AssertEqual(1, Chest.IsLockedCalls, "Only the 1 nearby chest should reach IsLocked (500 distant skipped)");
            AssertEqual(0, Chest.UsingChestCalls, "Singleplayer must skip UsingChest native loop");

            // 3. Subsequent signature poll reuses cached candidate chest list (0 additional IsLocked scans).
            int sig = ChestOrganizerService.ComputeExtendedCraftingChestSignature(player, cfg);
            Assert(sig != 0, "Signature should be non-zero with extended-band item");
            AssertEqual(1, Chest.IsLockedCalls, "Signature poll must reuse cached extended chest candidates");

            // 4. Releasing resources frees all pins immediately.
            ChestOrganizerService.ReleaseExtendedCraftResources();
            AssertEqual(0, ChestOrganizerService.ActiveExtendedCraftPinCount, "ReleaseExtendedCraftResources must free all pins");
        }
        finally
        {
            ResetRuntimeTestState();
        }
    }

    static void TestDepositShortCircuitsEmptyBackpackWithoutScanning()
    {
        ResetRuntimeTestState();
        try
        {
            // Place a Piggy Bank tile nearby and 200 nearby chests.
            Tilemap.Backing = new Dictionary<(int X, int Y), Tile>
            {
                [(102, 100)] = new Tile(true, 29)
            };

            var chests = new Chest[200];
            for (int i = 0; i < 200; i++)
            {
                chests[i] = Chest.CreateStub(new ChestStubData
                {
                    Index = i,
                    X = 100 + (i % 20),
                    Y = 100 + (i / 20),
                    Name = "Blocos",
                    Item = new GameArray<ChestItem>(new ChestItem[40])
                });
            }
            Terraria.Main.chest = new GameArray<Chest>(chests);

            // Empty backpack (slots 10..49) + favorited-only coin slot (50).
            var invItems = new Item[58];
            Item favCoin = new Item(73, 50);
            favCoin.favorited = true;
            invItems[50] = favCoin;

            var bankItems = new Item[40];
            var bank = InventoryStorage.CreateStub(new InventoryStorageStubData { Item = new GameArray<Item>(bankItems), MaxItems = 40 });
            Player player = Player.CreateStub(new PlayerStubData
            {
                WhoAmI = 0,
                Active = true,
                Position = new Vector2(100 * 16f, 100 * 16f),
                Center = new Vector2(100 * 16f + 8f, 100 * 16f + 8f),
                Inventory = new GameArray<Item>(invItems),
                Bank = bank
            });

            var cfg = AutoChestConfig.Instance;
            cfg.DepositCoinsToPiggyBank = true;
            cfg.NearbyChestRadius = 40;

            bool coinMoved = ChestOrganizerService.DepositCoinsToPiggyBank(player, cfg, out int coins, out _);
            Assert(!coinMoved && coins == 0, "Favorited-only coins should not deposit");
            AssertEqual(0, Tilemap.ReadCount, "DepositCoinsToPiggyBank must not scan tiles when no eligible coins exist");

            bool deposited = ChestOrganizerService.SmartDepositNearby(player, cfg, out int moved, out _, out _, out _, out _);
            Assert(!deposited && moved == 0, "Empty backpack should deposit nothing");
            AssertEqual(0, Tilemap.ReadCount, "SmartDepositNearby must not scan Piggy Bank tiles when no coins exist");
            AssertEqual(0, Chest.IsLockedCalls, "SmartDepositNearby must not scan chests when backpack has 0 depositable items");
        }
        finally
        {
            ResetRuntimeTestState();
        }
    }

    static void TestFindNearbyChestsDistanceFirstAndIsIgnoredFastPath()
    {
        ResetRuntimeTestState();
        try
        {
            var chests = new Chest[505];
            for (int i = 0; i < 500; i++)
            {
                chests[i] = Chest.CreateStub(new ChestStubData
                {
                    Index = i,
                    X = 2500 + i,
                    Y = 900,
                    Name = "FarAway",
                    Item = new GameArray<ChestItem>(new ChestItem[40])
                });
            }

            chests[500] = Chest.CreateStub(new ChestStubData
            {
                Index = 500,
                X = 105,
                Y = 100,
                Name = "Poções",
                Item = new GameArray<ChestItem>(new ChestItem[40])
            });
            chests[501] = Chest.CreateStub(new ChestStubData
            {
                Index = 501,
                X = 106,
                Y = 100,
                Name = "Minérios #ignorar",
                Item = new GameArray<ChestItem>(new ChestItem[40])
            });

            Terraria.Main.chest = new GameArray<Chest>(chests);

            Player player = Player.CreateStub(new PlayerStubData
            {
                WhoAmI = 0,
                Active = true,
                Position = new Vector2(100 * 16f, 100 * 16f),
                Center = new Vector2(100 * 16f + 8f, 100 * 16f + 8f)
            });

            List<int> nearby = ChestOrganizerService.FindNearbyChests(player, radiusTiles: 40);
            AssertEqual(1, nearby.Count, "Should find 1 nearby non-ignored chest");
            AssertEqual(500, nearby[0], "Found chest should be index 500");
            AssertEqual(2, Chest.IsLockedCalls, "Only the 2 nearby chests should reach IsLocked (500 distant skipped)");
            AssertEqual(0, Chest.UsingChestCalls, "Singleplayer FindNearbyChests must skip UsingChest");

            // Verify IsIgnored & Normalize fast-paths preserve exact behavior.
            Assert(!ChestNameParser.IsIgnored(""), "Empty not ignored");
            Assert(!ChestNameParser.IsIgnored("Poções"), "Accented normal name not ignored");
            Assert(ChestNameParser.IsIgnored("Minérios #ignorar"), "#ignorar detected");
            Assert(ChestNameParser.IsIgnored("Armas !TRANCAR"), "!TRANCAR detected");
            AssertEqual("weapons", ChestNameParser.Normalize("  Weapons  "), "ASCII Normalize fast-path");
            AssertEqual("pocoes", ChestNameParser.Normalize("  Poções  "), "Non-ASCII Normalize strips accents");
        }
        finally
        {
            ResetRuntimeTestState();
        }
    }
}


