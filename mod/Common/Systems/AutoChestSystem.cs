using System;
using System.Collections.Generic;
using AutoChestOrganizerMod.Common.Configs;
using AutoChestOrganizerMod.Common.Core;
using AutoChestOrganizerMod.Common.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace AutoChestOrganizerMod.Common.Systems;

public class AutoChestSystem : ModSystem
{
    public static AutoChestSystem Instance = null!;

    public static ModTouchButton OrganizeButton = null!;
    public static ModTouchButton DepositButton = null!;
    public static ModTouchButton SortInventoryButton = null!;

    UserInterface? barUI;
    OrganizerBarState? barState;
    GameInterfaceLayer? barLayer;
    uint lastActionTick;
    bool toolsOpen;
    bool lastToolsRegionValid;
    Rectangle toolsRegion;
    uint lastToolsOpenTick;
    uint touchHoldUntilTick;
    bool wasExtensionVisible;

    static AutoChestConfig Config => AutoChestConfig.Instance ?? new AutoChestConfig();

    bool IsToolsFresh => toolsOpen && (Main.GameUpdateCount - lastToolsOpenTick <= 6);

    bool IsHoldingTouch =>
        (barUI != null && barUI.MouseCaptured()) ||
        (touchHoldUntilTick != 0 && Main.GameUpdateCount <= touchHoldUntilTick);

    bool ShouldShowExtension =>
        barUI != null &&
        barState != null &&
        !Main.gameMenu &&
        Main.playerInventory &&
        Config.ShowFloatingBar &&
        lastToolsRegionValid &&
        (IsToolsFresh || IsHoldingTouch);

    public override void Load()
    {
        Instance = this;

        OrganizeButton = TouchButtonLoader.RegisterButton(Mod, "OrganizeNearby");
        OrganizeButton.OnPress = player => RunOrganizeOrRoomAction(player);

        DepositButton = TouchButtonLoader.RegisterButton(Mod, "SmartDeposit");
        DepositButton.OnPress = player => RunDepositAction(player, silent: false);

        SortInventoryButton = TouchButtonLoader.RegisterButton(Mod, "SortInventory");
        SortInventoryButton.OnPress = player => RunInventoryAction(player);

        On_GUIBuilderAccToggles.Draw += OnBuilderToolsDraw;
    }

    public override void PostSetupContent()
    {
        barUI = new UserInterface();
        barState = new OrganizerBarState();
        barState.Activate();
        barUI.SetState(barState);
    }

    public override void Unload()
    {
        On_GUIBuilderAccToggles.Draw -= OnBuilderToolsDraw;
        toolsOpen = false;
        lastToolsRegionValid = false;
        touchHoldUntilTick = 0;
        wasExtensionVisible = false;
        barUI?.SetState(null);
        barUI = null;
        barState = null;
        barLayer = null;
        OrganizeButton = null!;
        DepositButton = null!;
        SortInventoryButton = null!;
        Instance = null!;
    }

    void OnBuilderToolsDraw(On_GUIBuilderAccToggles.orig_Draw orig, GUIBuilderAccToggles self)
    {
        bool wasOpen = !self.IsNull && self.Enabled;
        Rectangle preRegion = wasOpen ? self.GetRegion() : default;

        orig(self);

        try
        {
            if (Main.gameMenu || !Main.playerInventory || self.IsNull)
            {
                toolsOpen = false;
                touchHoldUntilTick = 0;
                return;
            }

            if (self.Enabled)
            {
                Rectangle region = self.GetRegion();
                if (region.Width > 0 && region.Height > 0)
                {
                    toolsRegion = region;
                    lastToolsRegionValid = true;
                    lastToolsOpenTick = Main.GameUpdateCount;
                    toolsOpen = true;
                }
                return;
            }

            if (wasOpen && barState != null && barState.ContainsScreenPoint(Main.mouseX, Main.mouseY))
            {
                if (preRegion.Width > 0 && preRegion.Height > 0)
                {
                    toolsRegion = preRegion;
                    lastToolsRegionValid = true;
                }
                touchHoldUntilTick = Main.GameUpdateCount + 30;
            }

            toolsOpen = false;
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"Tools dock hook failed: {ex}");
        }
    }

    public void ClearTouchHold()
    {
        touchHoldUntilTick = 0;
    }

    public void SetExtensionVisible(bool visible, bool notify)
    {
        AutoChestConfig? cfg = AutoChestConfig.Instance;
        if (cfg != null)
        {
            cfg.ShowFloatingBar = visible;
            try
            {
                cfg.SaveChanges(silent: true);
            }
            catch
            {
                // Ignore persistence errors so toggling still applies immediately in session.
            }
        }

        if (!visible)
        {
            toolsOpen = false;
            touchHoldUntilTick = 0;
            barUI?.ResetLasts();
            wasExtensionVisible = false;
        }

        if (notify)
        {
            PlayCue(Config, SoundID.MenuTick);
            Color color = visible ? new Color(130, 240, 170) : new Color(255, 210, 120);
            string msg = visible ? Text("MenuShown") : Text("MenuHidden");
            Main.NewText(msg, color.R, color.G, color.B);
        }
    }

    public void ToggleExtensionVisible(bool? explicitState = null)
    {
        bool target = explicitState ?? !Config.ShowFloatingBar;
        SetExtensionVisible(target, notify: true);
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (!ShouldShowExtension)
        {
            if (wasExtensionVisible)
            {
                barUI?.ResetLasts();
                wasExtensionVisible = false;
            }
            if (Main.gameMenu || !Main.playerInventory)
            {
                toolsOpen = false;
                touchHoldUntilTick = 0;
            }
            return;
        }

        wasExtensionVisible = true;
        if (barUI!.CurrentState == null)
            barUI.SetState(barState);

        barState!.SyncAnchor(toolsRegion);
        barUI.Update(gameTime);

        if (!IsToolsFresh && !barUI.MouseCaptured() && !Main.mouseLeft)
            touchHoldUntilTick = 0;
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (!ShouldShowExtension)
            return;

        barLayer ??= new LegacyGameInterfaceLayer(
            "AutoChestOrganizer: Bar",
            delegate
            {
                if (ShouldShowExtension && barUI?.CurrentState != null)
                {
                    barState?.SyncAnchor(toolsRegion);
                    barUI.Draw(Main.spriteBatch, default);
                }
                return true;
            },
            InterfaceScaleType.UI);

        int index = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text", StringComparison.Ordinal));
        if (index != -1)
            layers.Insert(index, barLayer);
        else
            layers.Add(barLayer);
    }

    bool CheckCooldown()
    {
        uint now = Main.GameUpdateCount;
        if (now - lastActionTick < 10)
            return false;
        lastActionTick = now;
        return true;
    }

    public void RunOrganizeOrRoomAction(Player player)
    {
        if (player.chest != -1)
            RunOpenContainerAction(player);
        else
            RunRoomAction(player, forceConsolidate: false);
    }

    public void RunOpenContainerAction(Player player)
    {
        if (!CheckCooldown()) return;
        AutoChestConfig cfg = Config;
        try
        {
            if (player.chest == -1)
            {
                Notify(cfg, Text("NoOpenContainer"), new Color(255, 210, 120));
                return;
            }

            bool sorted = ChestOrganizerService.SortOpenContainer(player, cfg);
            bool named = player.chest >= 0 && cfg.AutoNameChests &&
                         ChestOrganizerService.TryAutoNameWorldChest(player.chest, player, cfg, force: false);

            if (sorted || named)
            {
                PlayCue(cfg, SoundID.Grab);
                if (sorted && named)
                    Notify(cfg, Text("ContainerSortedNamed", Main.chest[player.chest].name ?? ""), new Color(130, 240, 170));
                else if (named)
                    Notify(cfg, Text("ContainerNamed", Main.chest[player.chest].name ?? ""), new Color(130, 240, 170));
                else
                    Notify(cfg, Text("ContainerSorted"), new Color(130, 240, 170));
            }
            else
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, Text("NothingToChange"), new Color(200, 220, 255));
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"SortOpenContainer failed: {ex}");
            Notify(cfg, Text("ActionError", ex.Message), new Color(255, 110, 110));
        }
    }

    public void RunInventoryAction(Player player)
    {
        if (!CheckCooldown()) return;
        AutoChestConfig cfg = Config;
        try
        {
            if (ChestOrganizerService.IsMouseHoldingItem())
            {
                Notify(cfg, Text("MouseBusy"), new Color(255, 210, 120));
                return;
            }

            if (ChestOrganizerService.SortPlayerInventory(player, cfg))
            {
                PlayCue(cfg, SoundID.Grab);
                Notify(cfg, Text("InventorySorted"), new Color(130, 240, 170));
            }
            else
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, Text("NothingToChange"), new Color(200, 220, 255));
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"SortPlayerInventory failed: {ex}");
            Notify(cfg, Text("ActionError", ex.Message), new Color(255, 110, 110));
        }
    }

    public void RunDepositAction(Player player, bool silent)
    {
        if (!silent && !CheckCooldown()) return;
        AutoChestConfig cfg = Config;
        try
        {
            if (ChestOrganizerService.IsMouseHoldingItem())
            {
                if (!silent)
                    Notify(cfg, Text("MouseBusy"), new Color(255, 210, 120));
                return;
            }

            if (ChestOrganizerService.IsMultiplayerClient && player.chest < 0)
            {
                if (!silent)
                    Notify(cfg, Text("MultiplayerDepositNotice"), new Color(255, 210, 120));
                return;
            }

            if (ChestOrganizerService.SmartDepositNearby(player, cfg, out int moved, out int chests, out bool blockedByFullChests))
            {
                PlayCue(cfg, SoundID.Grab);
                Notify(cfg, Text("DepositDone", moved, chests), new Color(110, 235, 255));
            }
            else if (!silent)
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, blockedByFullChests ? Text("ChestsFull") : Text("DepositNone"), blockedByFullChests ? new Color(255, 210, 120) : new Color(200, 220, 255));
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"SmartDeposit failed: {ex}");
            if (!silent)
                Notify(cfg, Text("ActionError", ex.Message), new Color(255, 110, 110));
        }
    }

    public void RunRoomAction(Player player, bool forceConsolidate)
    {
        if (!CheckCooldown()) return;
        AutoChestConfig cfg = Config;
        try
        {
            if (ChestOrganizerService.IsMultiplayerClient)
            {
                if (player.chest != -1)
                {
                    ChestOrganizerService.OrganizeNearbyChests(
                        player,
                        cfg,
                        forceConsolidate,
                        out int mpDeposited,
                        out int mpSorted,
                        out _,
                        out int mpNamed,
                        out _,
                        out bool mpFull);

                    bool mpChanged = mpDeposited > 0 || mpSorted > 0 || mpNamed > 0;
                    PlayCue(cfg, mpChanged ? SoundID.Grab : SoundID.MenuTick);
                    if (mpChanged)
                    {
                        var mpParts = new List<string>(3);
                        if (mpDeposited > 0) mpParts.Add(Text("PartDeposited", mpDeposited));
                        if (mpSorted > 0) mpParts.Add(Text("PartSorted", mpSorted));
                        if (mpNamed > 0) mpParts.Add(Text("PartNamed", mpNamed));
                        Notify(cfg, Text("RoomSummary", string.Join(", ", mpParts)), new Color(130, 240, 170));
                    }
                    else
                    {
                        Notify(cfg, mpFull ? Text("ChestsFull") : Text("NothingToChange"), mpFull ? new Color(255, 210, 120) : new Color(200, 220, 255));
                    }
                }
                Notify(cfg, Text("MultiplayerClientNotice"), new Color(255, 210, 120));
                return;
            }

            bool changed = ChestOrganizerService.OrganizeNearbyChests(
                player,
                cfg,
                forceConsolidate,
                out int itemsDeposited,
                out int chestsSorted,
                out int stacksConsolidated,
                out int chestsNamed,
                out int nearbyCount,
                out bool blockedByFullChests);

            if (nearbyCount == 0)
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, Text("NoNearbyChests", cfg.NearbyChestRadius), new Color(255, 210, 120));
                return;
            }

            if (changed)
            {
                PlayCue(cfg, SoundID.Grab);
                var parts = new List<string>(4);
                if (itemsDeposited > 0) parts.Add(Text("PartDeposited", itemsDeposited));
                if (chestsSorted > 0) parts.Add(Text("PartSorted", chestsSorted));
                if (stacksConsolidated > 0) parts.Add(Text("PartConsolidated", stacksConsolidated));
                if (chestsNamed > 0) parts.Add(Text("PartNamed", chestsNamed));
                Notify(cfg, Text("RoomSummary", string.Join(", ", parts)), new Color(130, 240, 170));
            }
            else
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, blockedByFullChests ? Text("ChestsFull") : Text("RoomNone"), blockedByFullChests ? new Color(255, 210, 120) : new Color(200, 220, 255));
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"OrganizeNearbyChests failed: {ex}");
            Notify(cfg, Text("ActionError", ex.Message), new Color(255, 110, 110));
        }
    }

    public void RunNameNearbyAction(Player player, bool force)
    {
        if (!CheckCooldown()) return;
        AutoChestConfig cfg = Config;
        try
        {
            if (ChestOrganizerService.IsMultiplayerClient)
            {
                if (player.chest >= 0)
                {
                    bool named = ChestOrganizerService.TryAutoNameWorldChest(player.chest, player, cfg, force);
                    PlayCue(cfg, named ? SoundID.Grab : SoundID.MenuTick);
                    Notify(cfg, named ? Text("ContainerNamed", Main.chest[player.chest].name ?? "") : Text("ChestsNamedNone"), new Color(130, 240, 170));
                }
                Notify(cfg, Text("MultiplayerRenameNotice"), new Color(255, 210, 120));
                return;
            }

            bool any = ChestOrganizerService.AutoNameNearbyChests(player, cfg, force, out int chestsNamed, out int nearbyCount);
            if (nearbyCount == 0)
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, Text("NoNearbyChests", cfg.NearbyChestRadius), new Color(255, 210, 120));
                return;
            }

            if (any)
            {
                PlayCue(cfg, SoundID.Grab);
                Notify(cfg, Text("ChestsNamed", chestsNamed), new Color(130, 240, 170));
            }
            else
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, Text("ChestsNamedNone"), new Color(200, 220, 255));
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"AutoNameNearbyChests failed: {ex}");
            Notify(cfg, Text("ActionError", ex.Message), new Color(255, 110, 110));
        }
    }

    public static void PlayCue(AutoChestConfig cfg, int soundId)
    {
        if (!cfg.PlaySounds) return;
        try
        {
            SoundEngine.PlaySound(soundId, -1, -1, 1, 0.85f, 0f);
        }
        catch
        {
            // Ignore audio failures cleanly.
        }
    }

    public static void Notify(AutoChestConfig cfg, string text, Color color)
    {
        if (!cfg.ShowChatFeedback || string.IsNullOrEmpty(text))
            return;
        Main.NewText(text, color.R, color.G, color.B);
    }

    public static string Text(string key, params object?[] args)
    {
        string fullKey = $"Mods.AutoChestOrganizer.Messages.{key}";
        return args.Length == 0 ? Language.GetTextValue(fullKey) : Language.GetTextValue(fullKey, args);
    }

    public static string UIText(string key)
    {
        return Language.GetTextValue($"Mods.AutoChestOrganizer.UI.{key}");
    }
}

public class AutoChestPlayer : ModPlayer
{
    int lastChest = -1;
    uint lastAutoDepositTick;
    uint pendingPickupSortTick;
    int lastBackpackSignature;
    bool signatureInitialized;

    public override void OnEnterWorld()
    {
        lastChest = Player.chest;
        lastAutoDepositTick = Main.GameUpdateCount;
        pendingPickupSortTick = 0;
        lastBackpackSignature = ChestOrganizerService.ComputeBackpackSignature(Player);
        signatureInitialized = true;
    }

    public override void PostUpdate()
    {
        if (Main.gameMenu || Player.whoAmI != Main.myPlayer || !Player.active)
            return;

        AutoChestConfig? cfg = AutoChestConfig.Instance;
        if (cfg == null)
            return;

        int currentChest = Player.chest;
        if (currentChest != lastChest)
        {
            int previousChest = lastChest;
            lastChest = currentChest;

            try
            {
                if (previousChest != -1 && cfg.AutoSortOnClose)
                    SortContainerById(previousChest, cfg);

                if (currentChest != -1 && cfg.AutoSortOnOpen)
                {
                    if (SortContainerById(currentChest, cfg))
                        AutoChestSystem.PlayCue(cfg, SoundID.MenuTick);
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error($"Auto-sort on chest toggle failed: {ex}");
            }
        }

        if (Player.dead)
            return;

        uint now = Main.GameUpdateCount;

        // Debounced auto-sort backpack after picking up items (only while inventory is closed).
        if (cfg.AutoSortInventoryOnPickup && !Main.playerInventory && !ChestOrganizerService.IsMouseHoldingItem())
        {
            int sig = ChestOrganizerService.ComputeBackpackSignature(Player);
            if (!signatureInitialized)
            {
                lastBackpackSignature = sig;
                signatureInitialized = true;
            }
            else if (sig != lastBackpackSignature)
            {
                lastBackpackSignature = sig;
                pendingPickupSortTick = now + 30;
            }
            else if (pendingPickupSortTick != 0 && now >= pendingPickupSortTick)
            {
                pendingPickupSortTick = 0;
                try
                {
                    if (ChestOrganizerService.SortPlayerInventory(Player, cfg))
                        lastBackpackSignature = ChestOrganizerService.ComputeBackpackSignature(Player);
                }
                catch (Exception ex)
                {
                    Mod.Logger.Error($"Auto-sort inventory failed: {ex}");
                }
            }
        }
        else
        {
            pendingPickupSortTick = 0;
            signatureInitialized = false;
        }

        // Periodic smart deposit into nearby chests (singleplayer / host only).
        if (cfg.AutoDepositNearby &&
            !Main.playerInventory &&
            !ChestOrganizerService.IsMultiplayerClient &&
            !ChestOrganizerService.IsMouseHoldingItem())
        {
            uint intervalTicks = (uint)(Math.Clamp(cfg.AutoDepositIntervalSeconds, 3, 30) * 60);
            if (now - lastAutoDepositTick >= intervalTicks)
            {
                lastAutoDepositTick = now;
                AutoChestSystem.Instance?.RunDepositAction(Player, silent: true);
            }
        }
        else
        {
            lastAutoDepositTick = now;
        }
    }

    bool SortContainerById(int chestId, AutoChestConfig cfg)
    {
        if (chestId >= 0)
        {
            bool sorted = ChestOrganizerService.SortWorldChest(chestId, Player, cfg);
            bool named = cfg.AutoNameChests && ChestOrganizerService.TryAutoNameWorldChest(chestId, Player, cfg, force: false);
            return sorted || named;
        }

        return chestId switch
        {
            -2 => ChestOrganizerService.SortStorage(Player.bank, ChestOrganizerService.NetSlotBank1_0, Player, cfg),
            -3 => ChestOrganizerService.SortStorage(Player.bank2, ChestOrganizerService.NetSlotBank2_0, Player, cfg),
            -4 => ChestOrganizerService.SortStorage(Player.bank3, ChestOrganizerService.NetSlotBank3_0, Player, cfg),
            -5 => ChestOrganizerService.SortStorage(Player.bank4, ChestOrganizerService.NetSlotBank4_0, Player, cfg),
            _ => false
        };
    }
}
