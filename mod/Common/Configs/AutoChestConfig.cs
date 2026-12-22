using System.ComponentModel;
using AutoChestOrganizerMod.Common.Core;
using Terraria.ModLoader.Config;

namespace AutoChestOrganizerMod.Common.Configs;

public class AutoChestConfig : ModConfig
{
    public static AutoChestConfig Instance = null!;

    public override ConfigScope Mode => ConfigScope.ClientSide;

    [Header("Automation")]
    [DefaultValue(true)]
    public bool AutoSortOnOpen = true;

    [DefaultValue(true)]
    public bool AutoSortOnClose = true;

    [DefaultValue(false)]
    public bool AutoSortInventoryOnPickup;

    [DefaultValue(false)]
    public bool AutoDepositNearby;

    [Range(3, 30)]
    [Increment(1)]
    [DefaultValue(6)]
    public int AutoDepositIntervalSeconds = 6;

    [Header("AutoNaming")]
    [DefaultValue(true)]
    public bool AutoNameChests = true;

    [DefaultValue(true)]
    public bool UpdateAutoNamedChests = true;

    [Header("Sorting")]
    [DefaultValue(SortMode.Category)]
    public SortMode SortMode;

    [DefaultValue(false)]
    public bool SortDescending;

    [DefaultValue(true)]
    public bool MergeStacks = true;

    [DefaultValue(true)]
    public bool RespectFavorites = true;

    [DefaultValue(true)]
    public bool ConsolidateAcrossChests = true;

    [Header("SmartDeposit")]
    [DefaultValue(true)]
    public bool SmartDepositByChestName = true;

    [DefaultValue(true)]
    public bool SmartDepositByMatchingItem = true;

    [DefaultValue(true)]
    public bool SmartDepositByDominantCategory = true;

    [DefaultValue(true)]
    public bool SmartDepositFillEmptyChests = true;

    [DefaultValue(true)]
    public bool RoomActionDepositsBackpack = true;

    [Range(10, 80)]
    [Increment(5)]
    [DefaultValue(40)]
    public int NearbyChestRadius = 40;

    [Header("Interface")]
    [DefaultValue(true)]
    public bool ShowFloatingBar = true;

    [DefaultValue(true)]
    public bool PlaySounds = true;

    [DefaultValue(true)]
    public bool ShowChatFeedback = true;
}
