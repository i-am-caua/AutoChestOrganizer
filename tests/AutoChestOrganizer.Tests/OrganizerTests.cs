using System;
using System.Collections.Generic;
using System.Linq;
using AutoChestOrganizerMod.Common.Core;

namespace AutoChestOrganizer.Tests;

internal static class Program
{
    static int passed;
    static int failed;

    static int Main()
    {
        Test("Classify all 14 ItemCategory values", TestClassification);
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
        Test("ChestNamer handles mixed, empty, and coins-only chests", TestChestNamerMixedAndEdgeCases);
        Test("ChestNamer.CanRenameChest protects custom and ignored names", TestChestNamerProtection);
        Test("ToolsDockLayout anchors below, flips above/right, and clamps to screen", TestToolsDockLayout);
        Test("PlanSmartCategorySeeds clusters items into 2 empty chests by family", TestSmartSeedTwoEmptyChests);
        Test("PlanSmartCategorySeeds assigns 1 empty chest per category when enough exist", TestSmartSeedManyEmptyChests);
        Test("RankDepositTargets protects custom names and #ignore during empty/overflow fill", TestSmartDepositProtectsCustomAndIgnoredChests);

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
        string name = "") => new()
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
        Name = name
    };

    static void TestClassification()
    {
        AssertEqual(ItemCategory.Coins, ItemClassifier.Classify(Make(73, isCoin: true, name: "Gold Coin")), "Coin");
        AssertEqual(ItemCategory.Tools, ItemClassifier.Classify(Make(1, pick: 35, damage: 5, name: "Iron Pickaxe")), "Pickaxe");
        AssertEqual(ItemCategory.Tools, ItemClassifier.Classify(Make(2, axe: 10, damage: 6, name: "Iron Axe")), "Axe");
        AssertEqual(ItemCategory.Tools, ItemClassifier.Classify(Make(3, fishingPole: 20, name: "Fisher of Souls")), "FishingPole");
        AssertEqual(ItemCategory.Weapons, ItemClassifier.Classify(Make(4, damage: 50, melee: true, name: "Terra Blade")), "Sword");
        AssertEqual(ItemCategory.Armor, ItemClassifier.Classify(Make(5, headSlot: 1, name: "Gold Helmet")), "Armor");
        AssertEqual(ItemCategory.Accessories, ItemClassifier.Classify(Make(6, accessory: true, name: "Hermes Boots")), "Accessory");
        AssertEqual(ItemCategory.VanityAndDyes, ItemClassifier.Classify(Make(7, vanity: true, headSlot: 2, name: "Top Hat")), "Vanity");
        AssertEqual(ItemCategory.VanityAndDyes, ItemClassifier.Classify(Make(8, dye: 1, name: "Red Dye")), "Dye");
        AssertEqual(ItemCategory.VanityAndDyes, ItemClassifier.Classify(Make(9, paint: 1, name: "Red Paint")), "Paint");
        AssertEqual(ItemCategory.AmmoAndBait, ItemClassifier.Classify(Make(10, ammo: 40, damage: 5, name: "Wooden Arrow")), "Arrow");
        AssertEqual(ItemCategory.AmmoAndBait, ItemClassifier.Classify(Make(11, bait: 25, name: "Worm")), "Bait");
        AssertEqual(ItemCategory.PotionsAndFood, ItemClassifier.Classify(Make(12, potion: true, healLife: 100, consumable: true, name: "Healing Potion")), "HealingPotion");
        AssertEqual(ItemCategory.PotionsAndFood, ItemClassifier.Classify(Make(13, consumable: true, buffType: 26, name: "Cooked Fish")), "Food");
        AssertEqual(ItemCategory.MountsAndPets, ItemClassifier.Classify(Make(14, mountType: 1, name: "Slimy Saddle")), "Mount");
        AssertEqual(ItemCategory.OresAndBars, ItemClassifier.Classify(Make(15, createTile: 7, tileSolid: true, tileIsOre: true, material: true, name: "Copper Ore")), "Ore");
        AssertEqual(ItemCategory.OresAndBars, ItemClassifier.Classify(Make(16, createTile: 239, tileFrameImportant: true, material: true, name: "Gold Bar")), "GoldBarEN");
        AssertEqual(ItemCategory.OresAndBars, ItemClassifier.Classify(Make(17, material: true, name: "Barra de Ferro")), "GoldBarPT");
        AssertEqual(ItemCategory.BlocksAndWalls, ItemClassifier.Classify(Make(18, createTile: 2, tileSolid: true, name: "Dirt Block")), "Block");
        AssertEqual(ItemCategory.BlocksAndWalls, ItemClassifier.Classify(Make(19, createWall: 2, name: "Stone Wall")), "Wall");
        AssertEqual(ItemCategory.FurnitureAndDecor, ItemClassifier.Classify(Make(20, createTile: 14, tileFrameImportant: true, name: "Wooden Table")), "Furniture");
        AssertEqual(ItemCategory.FurnitureAndDecor, ItemClassifier.Classify(Make(21, mech: true, name: "Wire")), "Wiring");
        AssertEqual(ItemCategory.Materials, ItemClassifier.Classify(Make(22, material: true, name: "Gel")), "Material");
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
        Assert(ChestNameParser.ParseCategories("Munição & Iscas").Contains(ItemCategory.AmmoAndBait), "Munição & Iscas");
        Assert(ChestNameParser.ParseCategories("Ores / Bars").Contains(ItemCategory.OresAndBars), "Ores / Bars EN");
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
            // Different StackableFlag should not merge when canStack rejects it.
            new(3, new MockItem { Type = 20, StackableFlag = true }, Make(20, stack: 5, maxStack: 99), 5, false, false),
            new(4, new MockItem { Type = 20, StackableFlag = false }, Make(20, stack: 5, maxStack: 99), 5, false, false),
            // World chest short.MaxValue cap check.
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
            new()
            {
                ChestIndex = 1,
                Name = "Misc",
                DominantCategory = ItemCategory.OresAndBars,
                EmptySlots = 5
            },
            new()
            {
                ChestIndex = 2,
                Name = "Random",
                ExistingTypes = new HashSet<int> { 100 },
                ExistingTypePrefixes = new HashSet<(int, int)> { (100, 0) },
                EmptySlots = 5
            },
            new()
            {
                ChestIndex = 3,
                Name = "Minérios",
                NameCategories = new List<ItemCategory> { ItemCategory.OresAndBars },
                EmptySlots = 5
            },
            new()
            {
                ChestIndex = 4,
                Name = "Minérios #ignore",
                IsIgnored = true,
                NameCategories = new List<ItemCategory> { ItemCategory.OresAndBars },
                EmptySlots = 10
            },
            new()
            {
                ChestIndex = 5,
                Name = "Minérios Full",
                NameCategories = new List<ItemCategory> { ItemCategory.OresAndBars },
                EmptySlots = 0
            },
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
        AssertEqual(0, ChestNameParser.ParseCategories(ptMixed).Count, "Misto must not trigger Misc tag");
        AssertEqual(0, ChestNameParser.ParseCategories(enMixed).Count, "Mixed must not trigger Misc tag");
    }

    static void TestChestNamerProtection()
    {
        Assert(ChestNamer.CanRenameChest("", updateAutoNamed: false, force: false), "Unnamed always allowed");
        Assert(ChestNamer.CanRenameChest("   ", updateAutoNamed: false, force: false), "Whitespace always allowed");
        Assert(ChestNamer.CanRenameChest("Minérios", updateAutoNamed: true, force: false), "Auto-named allowed when update enabled");
        Assert(!ChestNamer.CanRenameChest("Minérios", updateAutoNamed: false, force: false), "Auto-named protected when update disabled");
        Assert(!ChestNamer.CanRenameChest("Meus Tesouros", updateAutoNamed: true, force: false), "Custom name protected without force");
        Assert(ChestNamer.CanRenameChest("Meus Tesouros", updateAutoNamed: false, force: true), "Custom name allowed with force");
        Assert(!ChestNamer.CanRenameChest("Baú #ignore", updateAutoNamed: true, force: true), "#ignore ALWAYS protected");
        Assert(!ChestNamer.CanRenameChest("!trancar", updateAutoNamed: true, force: true), "!trancar ALWAYS protected");
        Assert(!ChestNamer.CanRenameChest("Minérios e Blocos #fixo", updateAutoNamed: true, force: true), "#fixo ALWAYS protected");
    }

    static void TestToolsDockLayout()
    {
        // Standard below placement.
        var (x1, y1) = ToolsDockLayout.ComputeAnchor(100, 120, 160, 44, 186f, 92f, 1280f, 720f);
        AssertEqual(100f, x1, "Below X aligns to region X");
        AssertEqual(170f, y1, "Below Y = regionBottom + gap");

        // Near bottom edge: flips above.
        var (x2, y2) = ToolsDockLayout.ComputeAnchor(100, 620, 160, 44, 186f, 92f, 1280f, 720f);
        AssertEqual(100f, x2, "Above X aligns to region X");
        AssertEqual(522f, y2, "Above Y = regionY - panelHeight - gap");

        // Tall region spanning vertically so neither below nor above fits: falls back to right.
        var (x3, y3) = ToolsDockLayout.ComputeAnchor(100, 50, 160, 220, 186f, 92f, 800f, 300f);
        AssertEqual(266f, x3, "Right fallback X = regionRight + gap");
        AssertEqual(50f, y3, "Right fallback Y aligns to region Y");

        // Near right edge and narrow/short screen: clamps inside screen margins.
        var (x4, y4) = ToolsDockLayout.ComputeAnchor(750, 40, 120, 40, 186f, 92f, 800f, 300f);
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
        AssertEqual(seeds[ItemCategory.BlocksAndWalls], seeds[ItemCategory.FurnitureAndDecor], "BuildingAndDecor shares Chest 0");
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
}
