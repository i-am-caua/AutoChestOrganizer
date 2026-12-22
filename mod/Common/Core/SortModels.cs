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
    AmmoAndBait = 5,
    PotionsAndFood = 6,
    MountsAndPets = 7,
    OresAndBars = 8,
    BlocksAndWalls = 9,
    FurnitureAndDecor = 10,
    Materials = 11,
    Coins = 12,
    Misc = 13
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

public sealed class SortPlan<TItem>
{
    public PlannedSlot<TItem>[] Slots { get; }
    public List<TItem> AbsorbedItems { get; }
    public bool Changed { get; }
    public int MergedStacks { get; }

    public SortPlan(PlannedSlot<TItem>[] slots, List<TItem> absorbedItems, bool changed, int mergedStacks)
    {
        Slots = slots;
        AbsorbedItems = absorbedItems;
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

public static class ItemClassifier
{
    public static ItemCategory Classify(in ItemFacts f)
    {
        if (f.IsCoin)
            return ItemCategory.Coins;

        // Tools before weapons because pickaxes/axes/hammers also have damage > 0.
        if (f.Pick > 0 || f.Axe > 0 || f.Hammer > 0 || f.FishingPole > 0)
            return ItemCategory.Tools;

        // Ammo & Bait before generic weapons/consumables (arrows/bullets/darts have damage > 0).
        if ((f.Ammo > 0 && !f.NotAmmo) || f.Bait > 0)
            return ItemCategory.AmmoAndBait;

        // Mounts, hooks, pets and light pets.
        if (f.MountType > 0)
            return ItemCategory.MountsAndPets;

        // Vanity & Dyes before armor so social armor/dyes stay grouped cleanly.
        if (f.Dye > 0 || f.HairDye > 0 || f.Paint > 0)
            return ItemCategory.VanityAndDyes;

        if (f.Vanity)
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

        // Ores and Bars (vanilla + modded ores via TileID.Sets.Ore, bars via name/material+tile heuristic).
        if (f.TileIsOre || LooksLikeBarOrOre(in f))
            return ItemCategory.OresAndBars;

        // Furniture & decor (frame-important tiles, wiring/mechanisms).
        if (f.TileFrameImportant && f.CreateTile >= 0)
            return ItemCategory.FurnitureAndDecor;

        if (f.Mech)
            return ItemCategory.FurnitureAndDecor;

        // Solid/platform blocks & walls.
        if (f.CreateWall > 0 || (f.CreateTile >= 0 && (f.TileSolid || f.TileSolidTop)))
            return ItemCategory.BlocksAndWalls;

        // Remaining placeable non-solid non-frame-important tiles (ropes, torches, etc.).
        if (f.CreateTile >= 0)
            return ItemCategory.FurnitureAndDecor;

        // Crafting materials.
        if (f.Material)
            return ItemCategory.Materials;

        return ItemCategory.Misc;
    }

    static bool LooksLikeBarOrOre(in ItemFacts f)
    {
        if (string.IsNullOrWhiteSpace(f.Name))
            return false;

        string normalized = ChestNameParser.Normalize(f.Name);
        if (!f.Material && f.CreateTile < 0)
            return false;

        // Matches English ("Iron Bar", "Gold Ore") and Portuguese ("Barra de Ferro", "Minério de Ouro").
        if (normalized.EndsWith(" bar", StringComparison.Ordinal) ||
            normalized.EndsWith(" ingot", StringComparison.Ordinal) ||
            normalized.EndsWith(" ore", StringComparison.Ordinal) ||
            normalized.StartsWith("barra de ", StringComparison.Ordinal) ||
            normalized.StartsWith("lingote de ", StringComparison.Ordinal) ||
            normalized.StartsWith("minerio de ", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    public static StorageFamily GetStorageFamily(ItemCategory category) => category switch
    {
        ItemCategory.Weapons or
        ItemCategory.Tools or
        ItemCategory.Armor or
        ItemCategory.Accessories or
        ItemCategory.AmmoAndBait or
        ItemCategory.MountsAndPets or
        ItemCategory.VanityAndDyes => StorageFamily.CombatAndGear,
        ItemCategory.PotionsAndFood => StorageFamily.Consumables,
        ItemCategory.OresAndBars or
        ItemCategory.Materials => StorageFamily.MiningAndCrafting,
        ItemCategory.BlocksAndWalls or
        ItemCategory.FurnitureAndDecor => StorageFamily.BuildingAndDecor,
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

        // Deterministic tie-breakers so sorting is stable and idempotent.
        int tie = CompareTieBreakers(in a, in b);
        return tie;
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
        (ItemCategory.Tools, new[] { "tool", "tools", "ferramenta", "ferramentas", "pickaxe", "picareta", "picaretas", "axe", "machado", "hammer", "martelo", "fishing", "pesca" }),
        (ItemCategory.Armor, new[] { "armor", "armors", "armour", "armadura", "armaduras", "helmet", "capacete", "equipamento", "equip" }),
        (ItemCategory.Accessories, new[] { "accessory", "accessories", "acessorio", "acessorios", "trinket", "trinkets", "amuleto", "amuletos", "asas", "wings", "bots", "boots", "botas" }),
        (ItemCategory.VanityAndDyes, new[] { "vanity", "vaidade", "dye", "dyes", "tinta", "tintas", "tintura", "tinturas", "roupa", "roupas", "fashion", "moda", "paint", "paints" }),
        (ItemCategory.AmmoAndBait, new[] { "ammo", "ammunition", "municao", "municoes", "arrow", "arrows", "flecha", "flechas", "bullet", "bullets", "bala", "balas", "bait", "isca", "iscas" }),
        (ItemCategory.PotionsAndFood, new[] { "potion", "potions", "pocao", "pocoes", "food", "comida", "comidas", "consumable", "consumiveis", "consumivel", "buff", "buffs", "elixir", "alquimia", "alchemy", "cura", "heal" }),
        (ItemCategory.MountsAndPets, new[] { "mount", "mounts", "montaria", "montarias", "pet", "pets", "mascote", "mascotes", "hook", "hooks", "gancho", "ganchos" }),
        (ItemCategory.OresAndBars, new[] { "ore", "ores", "minerio", "minerios", "bar", "bars", "barra", "barras", "ingot", "ingots", "lingote", "lingotes", "metal", "metais", "minerals", "minerais" }),
        (ItemCategory.BlocksAndWalls, new[] { "block", "blocks", "bloco", "blocos", "wall", "walls", "parede", "paredes", "stone", "pedra", "wood", "madeira", "dirt", "terra", "build", "construcao", "building" }),
        (ItemCategory.FurnitureAndDecor, new[] { "furniture", "movel", "moveis", "decor", "decoration", "decoracao", "decoracoes", "statue", "estatua", "estatuas", "banner", "banners", "estandarte", "torch", "tocha", "tochas", "wire", "wiring", "fio", "fios", "lamp", "luz" }),
        (ItemCategory.Materials, new[] { "material", "materials", "materiais", "craft", "crafting", "drop", "drops", "loot", "soul", "souls", "alma", "almas", "gem", "gems", "gema", "gemas", "herb", "herbs", "erva", "ervas", "plant", "planta", "plantas", "seed", "seeds", "semente", "sementes" }),
        (ItemCategory.Coins, new[] { "coin", "coins", "moeda", "moedas", "gold", "money", "dinheiro", "tesouro", "treasure" }),
        (ItemCategory.Misc, new[] { "misc", "other", "outros", "variados", "diversos", "random", "lixo", "junk", "geral", "general" })
    };

    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        string decomposed = text.Trim().Normalize(NormalizationForm.FormD);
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
            return "Armas/Weapons, Ferramentas/Tools, Armadura/Armor, Acessorios/Accessories, Vaidade/Tintas/Vanity, " +
                   "Municao/Iscas/Ammo, Pocoes/Comida/Potions, Montarias/Pets, Minerios/Barras/Ores, " +
                   "Blocos/Paredes/Blocks, Moveis/Decoracao/Furniture, Materiais/Drops/Materials, Moedas/Coins, Outros/Misc";
        }

        return "Weapons/Armas, Tools/Ferramentas, Armor/Armadura, Accessories/Acessorios, Vanity/Dyes/Tintas, " +
               "Ammo/Bait/Municao, Potions/Food/Pocoes, Mounts/Pets, Ores/Bars/Minerios, " +
               "Blocks/Walls/Blocos, Furniture/Decor/Moveis, Materials/Materiais, Coins/Moedas, Misc/Outros";
    }
}

public static class SortEngine
{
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

        return new SortPlan<TItem>(planned, absorbed, changed, mergedStacks);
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

        // Require at least 60% dominance so mixed junk chests don't attract unrelated items.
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

        // Phase 1: Seed empty untagged chests cleanly by category or storage family.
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

            // If empty chests remain (fewer families than empty chests), split largest secondary categories.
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

        // Phase 2: Assign remaining unmatched categories to the best available eligible chest.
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
        string normalized = ChestNameParser.Normalize(name);
        return normalized is "misto" or "mixed";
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

            // Prefer name-matched chests first, then fuller stacks, then lower chest index/slot.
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
                    // Same-chest merging is handled by per-chest PlanSort.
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
        "Minérios",
        "Blocos",
        "Móveis",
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
        "Ores",
        "Blocks",
        "Furniture",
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
        return AutoNamesNormalized.Contains(normalized);
    }

    public static bool CanRenameChest(string? currentName, bool updateAutoNamed, bool force)
    {
        if (ChestNameParser.IsIgnored(currentName))
            return false;

        if (string.IsNullOrWhiteSpace(currentName))
            return true;

        if (force)
            return true;

        return updateAutoNamed && IsAutoGeneratedName(currentName);
    }
}

