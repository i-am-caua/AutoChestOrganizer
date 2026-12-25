using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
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
using Terraria.ModLoader.IO;
using Terraria.UI;

namespace AutoChestOrganizerMod.Common.Systems;

public class AutoChestSystem : ModSystem
{
    public static AutoChestSystem Instance = null!;

    public static ModTouchButton OrganizeButton = null!;
    public static ModTouchButton DepositButton = null!;
    public static ModTouchButton SortInventoryButton = null!;

    sealed class ChestHighlight
    {
        public int X;
        public int Y;
        public string Label = "";
        public uint ExpireTick;
        public bool RefreshShown;
    }

    public const long ActionCooldownMs = 160;
    public const long ToolsFreshWindowMs = 120;
    public const long TouchHoldDurationMs = 500;

    UserInterface? barUI;
    OrganizerBarState? barState;
    GameInterfaceLayer? barLayer;
    bool hasLastAction;
    long lastActionMs;
    bool toolsOpen;
    bool lastToolsRegionValid;
    Rectangle toolsRegion;
    bool hasToolsOpenMs;
    long lastToolsOpenMs;
    long touchHoldUntilMs;
    bool wasExtensionVisible;
    Func<bool>[] moddedBuilderToggleActiveChecks = Array.Empty<Func<bool>>();

    // Runtime-reflection Quick Stack hook (avoids compile-time dependency on device-only TerrariaHooks.dll).
    EventInfo? quickStackHookEvent;
    Delegate? quickStackHookDelegate;
    bool inQuickStackHook;

    // Extended crafting station reach cache.
    bool inAdjTilesHook;
    bool hadExtendedStationState;
    bool wasInventoryOpenForStations;
    bool pendingRecipeRefresh;
    int lastStationTileX = int.MinValue;
    int lastStationTileY = int.MinValue;
    int lastStationRadius = -1;
    bool hasStationScanMs;
    long lastStationScanMs;
    int lastStationSignature;
    bool[] seenStationTiles = new bool[1024];
    readonly List<int> cachedStationTiles = new();
    bool cachedWater;
    bool cachedHoney;
    bool cachedLava;
    bool cachedAlchemyTable;

    // Search highlights in world (~5 seconds).
    readonly List<ChestHighlight> activeHighlights = new();

    static AutoChestConfig Config => AutoChestConfig.Instance ?? new AutoChestConfig();

    internal UserInterface? BarUI => barUI;
    internal OrganizerBarState? BarState => barState;

    bool IsToolsFresh =>
        toolsOpen &&
        hasToolsOpenMs &&
        (Environment.TickCount64 - lastToolsOpenMs <= ToolsFreshWindowMs);

    bool IsHoldingTouch =>
        (barUI != null && barUI.MouseCaptured()) ||
        (touchHoldUntilMs != 0 && Environment.TickCount64 <= touchHoldUntilMs);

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
        On_Player.AdjTiles += OnPlayerAdjTiles;
        InstallNativeQuickStackHook();
    }

    public override void PostSetupContent()
    {
        barUI = new UserInterface();
        barState = new OrganizerBarState();
        // Leave CurrentState == null until ShouldShowExtension becomes true so UpdateUI keeps
        // UIInput.Sequence fresh while hidden and SetState(barState) activates cleanly on first open.
        moddedBuilderToggleActiveChecks = DiscoverModdedBuilderToggles();
    }

    public override void OnLocalizationsLoaded()
    {
        ChestOrganizerService.ClearCaches();
        if (barUI == null)
            return;

        bool wasAttached = barUI.CurrentState != null;
        if (wasAttached)
            barUI.SetState(null);

        barState = new OrganizerBarState();
        if (wasAttached && ShouldShowExtension)
        {
            barUI.SetState(barState);
            barState.SyncAnchor(toolsRegion);
        }
    }

    public override void Unload()
    {
        On_GUIBuilderAccToggles.Draw -= OnBuilderToolsDraw;
        On_Player.AdjTiles -= OnPlayerAdjTiles;
        UninstallNativeQuickStackHook();
        ChestOrganizerService.Registry.Clear();
        ChestOrganizerService.ClearCaches();
        AutoChestPlayer.ClearLocalInstance();
        activeHighlights.Clear();
        ResetStationCache();
        hasLastAction = false;
        lastActionMs = 0;
        toolsOpen = false;
        lastToolsRegionValid = false;
        hasToolsOpenMs = false;
        lastToolsOpenMs = 0;
        touchHoldUntilMs = 0;
        wasExtensionVisible = false;
        moddedBuilderToggleActiveChecks = Array.Empty<Func<bool>>();
        barUI?.SetState(null);
        barUI = null;
        barState = null;
        barLayer = null;
        OrganizeButton = null!;
        DepositButton = null!;
        SortInventoryButton = null!;
        Instance = null!;
    }

    public override void ClearWorld()
    {
        ChestOrganizerService.Registry.Clear();
        AutoChestPlayer.ClearLocalInstance();
        activeHighlights.Clear();
        ResetStationCache();
    }

    public override void SaveWorldData(TagCompound tag)
    {
        try
        {
            if (!Main.chest.IsNull)
            {
                var existingCoords = new HashSet<(int X, int Y)>();
                int limit = Math.Min(Main.maxChests, Main.chest.Length);
                for (int i = 0; i < limit; i++)
                {
                    Chest c = Main.chest[i];
                    if (!c.IsNull)
                        existingCoords.Add((c.x, c.y));
                }
                ChestOrganizerService.Registry.PruneMissing(existingCoords);
            }

            var entries = ChestOrganizerService.Registry.ExportEntries();
            if (entries.Count == 0)
                return;

            var list = new List<TagCompound>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                var (x, y, name) = entries[i];
                list.Add(new TagCompound
                {
                    ["x"] = x,
                    ["y"] = y,
                    ["name"] = name
                });
            }
            tag["autoChests"] = list;
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"SaveWorldData failed: {ex}");
        }
    }

    public override void LoadWorldData(TagCompound tag)
    {
        try
        {
            if (!tag.ContainsKey("autoChests"))
            {
                ChestOrganizerService.Registry.Clear();
                return;
            }

            var entries = new List<(int X, int Y, string Name)>();
            foreach (TagCompound entry in tag.GetList<TagCompound>("autoChests"))
            {
                string name = entry.GetString("name");
                if (!string.IsNullOrWhiteSpace(name))
                    entries.Add((entry.GetInt("x"), entry.GetInt("y"), name));
            }
            ChestOrganizerService.Registry.ImportEntries(entries);
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"LoadWorldData failed: {ex}");
            ChestOrganizerService.Registry.Clear();
        }
    }

    void InstallNativeQuickStackHook()
    {
        try
        {
            string[] candidateTypes = { "Terraria.On_Player", "Terraria.GameContent.On_QuickStacking" };
            string[] candidateEvents = { "QuickStackAllChests", "QuickStackToNearbyChests", "QuickStack" };

            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (string typeName in candidateTypes)
                {
                    Type? hookType = asm.GetType(typeName, throwOnError: false);
                    if (hookType == null)
                        continue;

                    foreach (string eventName in candidateEvents)
                    {
                        EventInfo? evt = hookType.GetEvent(eventName, BindingFlags.Public | BindingFlags.Static);
                        if (evt == null || evt.EventHandlerType == null)
                            continue;

                        Delegate? handler = BuildQuickStackInterceptDelegate(evt.EventHandlerType);
                        if (handler == null)
                            continue;

                        evt.AddEventHandler(null, handler);
                        quickStackHookEvent = evt;
                        quickStackHookDelegate = handler;
                        Mod.Logger.Info($"Hooked native Quick Stack via {typeName}.{eventName}");
                        return;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Warn($"Native Quick Stack hook unavailable: {ex.Message}");
        }
    }

    internal Delegate? BuildQuickStackInterceptDelegate(Type handlerType)
    {
        MethodInfo? invoke = handlerType.GetMethod("Invoke");
        if (invoke == null || invoke.ReturnType != typeof(void))
            return null;

        ParameterInfo[] parms = invoke.GetParameters();
        if (parms.Length < 1 || !typeof(Delegate).IsAssignableFrom(parms[0].ParameterType))
            return null;

        bool hasPlayerParam = parms.Length >= 2 && parms[1].ParameterType == typeof(Player);
        MethodInfo? interceptMethod = hasPlayerParam
            ? typeof(AutoChestSystem).GetMethod(
                nameof(TryInterceptNativeQuickStackForPlayer),
                BindingFlags.Instance | BindingFlags.NonPublic,
                binder: null,
                types: new[] { typeof(Player) },
                modifiers: null)
            : typeof(AutoChestSystem).GetMethod(
                nameof(TryInterceptNativeQuickStack),
                BindingFlags.Instance | BindingFlags.NonPublic,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
        if (interceptMethod == null)
            return null;

        try
        {
            var paramExprs = new ParameterExpression[parms.Length];
            for (int i = 0; i < parms.Length; i++)
                paramExprs[i] = Expression.Parameter(parms[i].ParameterType, parms[i].Name ?? $"p{i}");

            var origArgs = new Expression[parms.Length - 1];
            for (int i = 1; i < parms.Length; i++)
                origArgs[i - 1] = paramExprs[i];

            Expression callIntercept = hasPlayerParam
                ? Expression.Call(Expression.Constant(this), interceptMethod, paramExprs[1])
                : Expression.Call(Expression.Constant(this), interceptMethod);
            Expression callOrig = Expression.Invoke(paramExprs[0], origArgs);
            Expression body = Expression.IfThen(Expression.Not(callIntercept), callOrig);

            return Expression.Lambda(handlerType, body, paramExprs).Compile(preferInterpretation: true);
        }
        catch
        {
            return null;
        }
    }

    void UninstallNativeQuickStackHook()
    {
        try
        {
            if (quickStackHookEvent != null && quickStackHookDelegate != null)
                quickStackHookEvent.RemoveEventHandler(null, quickStackHookDelegate);
        }
        catch
        {
            // Ignore unload detach failures cleanly.
        }
        finally
        {
            quickStackHookEvent = null;
            quickStackHookDelegate = null;
            inQuickStackHook = false;
        }
    }

    internal bool TryInterceptNativeQuickStackForPlayer(Player targetPlayer)
    {
        if (targetPlayer.IsNull || targetPlayer.whoAmI != Main.myPlayer)
            return false;
        return TryInterceptNativeQuickStackCore(targetPlayer);
    }

    internal bool TryInterceptNativeQuickStack()
    {
        return TryInterceptNativeQuickStackCore(Main.LocalPlayer);
    }

    internal bool TryInterceptNativeQuickStackCore(Player player)
    {
        AutoChestConfig cfg = Config;
        if (Main.gameMenu ||
            !cfg.EnhanceNativeQuickStack ||
            !cfg.RoomActionDepositsBackpack ||
            ChestOrganizerService.IsMultiplayerClient ||
            ChestOrganizerService.IsMouseHoldingItem() ||
            inQuickStackHook)
        {
            return false;
        }

        if (!IsValidActivePlayer(player) || player.whoAmI != Main.myPlayer)
            return false;

        if (!HasManageableNearbyChest(player, cfg.NearbyChestRadius))
            return false;

        inQuickStackHook = true;
        try
        {
            RunRoomAction(player, forceConsolidate: false, bypassCooldown: true);
            return true;
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"Native Quick Stack intercept failed: {ex}");
            return false;
        }
        finally
        {
            inQuickStackHook = false;
        }
    }

    internal static bool HasManageableNearbyChest(Player player, int radiusTiles) =>
        ChestOrganizerService.HasManageableNearbyChest(player, radiusTiles);

    void ResetStationCache()
    {
        inAdjTilesHook = false;
        hadExtendedStationState = false;
        wasInventoryOpenForStations = false;
        pendingRecipeRefresh = false;
        lastStationTileX = int.MinValue;
        lastStationTileY = int.MinValue;
        lastStationRadius = -1;
        hasStationScanMs = false;
        lastStationScanMs = 0;
        lastStationSignature = 0;
        cachedStationTiles.Clear();
        cachedWater = false;
        cachedHoney = false;
        cachedLava = false;
        cachedAlchemyTable = false;
    }

    public bool ConsumePendingRecipeRefresh()
    {
        if (!pendingRecipeRefresh)
            return false;
        pendingRecipeRefresh = false;
        return true;
    }

    internal void InvokeOnPlayerAdjTiles(On_Player.orig_AdjTiles orig, Player player) =>
        OnPlayerAdjTiles(orig, player);

    void OnPlayerAdjTiles(On_Player.orig_AdjTiles orig, Player player)
    {
        orig(player);

        if (inAdjTilesHook || Main.gameMenu || Main.dedServ || player.IsNull || player.whoAmI != Main.myPlayer)
            return;

        AutoChestConfig cfg = Config;
        if (!cfg.ExtendCraftingStationRange)
        {
            if (hadExtendedStationState)
            {
                ResetStationCache();
                pendingRecipeRefresh = true;
            }
            return;
        }

        // Skip expensive tile scanning during combat/exploration when the crafting menu is closed.
        if (!Main.playerInventory)
        {
            wasInventoryOpenForStations = false;
            return;
        }

        var adj = player.adjTile;
        if (adj.IsNull)
            return;

        inAdjTilesHook = true;
        try
        {
            bool inventoryJustOpened = !wasInventoryOpenForStations;
            wasInventoryOpenForStations = true;

            int px = Math.Clamp((int)(player.Center.X / 16f), 1, Math.Max(1, Main.maxTilesX - 2));
            int py = Math.Clamp((int)(player.Center.Y / 16f), 1, Math.Max(1, Main.maxTilesY - 2));
            int radius = Math.Clamp(cfg.CraftingStationRadius, 8, 50);
            long nowMs = Environment.TickCount64;

            bool moved = px != lastStationTileX || py != lastStationTileY;
            bool needScan = inventoryJustOpened ||
                            !hasStationScanMs ||
                            radius != lastStationRadius ||
                            lastStationTileX == int.MinValue ||
                            (moved && nowMs - lastStationScanMs >= 65) ||
                            (nowMs - lastStationScanMs >= 330);

            if (needScan)
            {
                ScanNearbyStations(px, py, radius, adj.Length);
                lastStationTileX = px;
                lastStationTileY = py;
                lastStationRadius = radius;
                hasStationScanMs = true;
                lastStationScanMs = nowMs;
            }

            hadExtendedStationState = true;
            for (int i = 0; i < cachedStationTiles.Count; i++)
            {
                int t = cachedStationTiles[i];
                if ((uint)t < (uint)adj.Length)
                    adj[t] = true;
            }

            player.adjWaterSource |= cachedWater;
            player.adjHoney |= cachedHoney;
            player.adjLava |= cachedLava;
            player.alchemyTable |= cachedAlchemyTable;

            int sig = ComputeStationSignature(player);
            if (sig != lastStationSignature)
            {
                lastStationSignature = sig;
                pendingRecipeRefresh = true;
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"Extended crafting station scan failed: {ex}");
        }
        finally
        {
            inAdjTilesHook = false;
        }
    }

    void ScanNearbyStations(int px, int py, int radius, int adjLength)
    {
        int tableSize = Math.Max(adjLength, 1024);
        if (seenStationTiles.Length < tableSize)
            seenStationTiles = new bool[tableSize];
        else
            Array.Clear(seenStationTiles, 0, seenStationTiles.Length);

        cachedStationTiles.Clear();
        cachedWater = false;
        cachedHoney = false;
        cachedLava = false;
        cachedAlchemyTable = false;

        int minX = Math.Max(1, px - radius);
        int maxX = Math.Min(Main.maxTilesX - 2, px + radius);
        int minY = Math.Max(1, py - radius);
        int maxY = Math.Min(Main.maxTilesY - 2, py + radius);

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                Tile tile = Main.tile[x, y];
                if (tile.HasTile)
                {
                    int t = tile.TileType;
                    if ((uint)t < (uint)seenStationTiles.Length && !seenStationTiles[t])
                    {
                        seenStationTiles[t] = true;
                        cachedStationTiles.Add(t);
                    }
                }

                if (tile.LiquidAmount > 200)
                {
                    if (tile.lava())
                        cachedLava = true;
                    else if (tile.honey())
                        cachedHoney = true;
                    else if (!tile.shimmer())
                        cachedWater = true;
                }
            }
        }

        ExpandStationEquivalences(
            cachedStationTiles,
            seenStationTiles,
            ref cachedWater,
            ref cachedHoney,
            ref cachedLava,
            ref cachedAlchemyTable);
    }

    internal static void ExpandStationEquivalences(
        List<int> stations,
        bool[] seen,
        ref bool water,
        ref bool honey,
        ref bool lava,
        ref bool alchemyTable)
    {
        bool[] honeySet = TileID.Sets.CountsAsHoneyForCrafting;
        bool[] lavaSet = TileID.Sets.CountsAsLavaForCrafting;

        // BFS queue over stations.Count so transitive vanilla and ModTile.AdjTiles equivalences all propagate.
        // Note: GlobalTile.AdjTiles is internal in Bunny Loader and runs in TileHooks.Adj after our hook returns.
        for (int i = 0; i < stations.Count; i++)
        {
            int t = stations[i];
            switch (t)
            {
                case 77: // Hellforge -> Furnace
                    AddStation(stations, seen, 17);
                    break;
                case 133: // AdamantiteForge -> Hellforge & Furnace
                    AddStation(stations, seen, 77);
                    AddStation(stations, seen, 17);
                    break;
                case 134: // MythrilAnvil -> Anvil
                    AddStation(stations, seen, 16);
                    break;
                case 301: // Cauldron -> CookingPots
                    AddStation(stations, seen, 96);
                    break;
                case 302: // GlassKiln -> Furnace
                    AddStation(stations, seen, 17);
                    break;
                case 355: // AlchemyTable -> Bottles, Tables & alchemy bonus
                    AddStation(stations, seen, 13);
                    AddStation(stations, seen, 14);
                    alchemyTable = true;
                    break;
                case 88:  // Dressers -> Tables
                case 464: // WarTable -> Tables
                case 469: // Tables2 -> Tables
                case 487: // PicnicTable -> Tables
                    AddStation(stations, seen, 14);
                    break;
                case 89:  // Benches -> Chairs
                case 102: // Thrones -> Chairs
                case 497: // Toilets -> Chairs
                    AddStation(stations, seen, 15);
                    break;
                case 172: // Sinks -> Water
                    water = true;
                    break;
            }

            if ((uint)t < (uint)honeySet.Length && honeySet[t])
                honey = true;
            if ((uint)t < (uint)lavaSet.Length && lavaSet[t])
                lava = true;

            try
            {
                ModTile? modTile = TileLoader.GetTile(t);
                if (modTile != null)
                {
                    int[] extras = modTile.AdjTiles;
                    if (extras != null)
                    {
                        for (int e = 0; e < extras.Length; e++)
                            AddStation(stations, seen, extras[e]);
                    }
                }
            }
            catch
            {
                // Ignore modded tile adjacency lookup failures cleanly.
            }
        }
    }

    static void AddStation(List<int> stations, bool[] seen, int tileType)
    {
        if ((uint)tileType >= (uint)seen.Length || seen[tileType])
            return;
        seen[tileType] = true;
        stations.Add(tileType);
    }

    internal static int ComputeStationSignature(Player player)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + (player.adjWaterSource ? 1 : 0);
            hash = hash * 31 + (player.adjHoney ? 1 : 0);
            hash = hash * 31 + (player.adjLava ? 1 : 0);
            hash = hash * 31 + (player.alchemyTable ? 1 : 0);

            var adj = player.adjTile;
            if (!adj.IsNull)
            {
                for (int i = 0; i < adj.Length; i++)
                {
                    if (adj[i])
                        hash = hash * 31 + i;
                }
            }
            return hash;
        }
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu || activeHighlights.Count == 0)
            return;

        uint now = Main.GameUpdateCount;
        bool emitDust = now % 4 == 0;

        for (int i = activeHighlights.Count - 1; i >= 0; i--)
        {
            ChestHighlight h = activeHighlights[i];
            if (now >= h.ExpireTick)
            {
                activeHighlights.RemoveAt(i);
                continue;
            }

            if (emitDust)
            {
                try
                {
                    Vector2 pos = new Vector2(h.X * 16f, h.Y * 16f);
                    Dust.NewDust(pos, 32, 32, DustID.Enchanted_Gold, 0f, -1.2f, 0, default, 1.25f);
                    Dust.NewDust(pos, 32, 32, DustID.Enchanted_Gold, 0f, -0.8f, 0, default, 1.0f);
                }
                catch
                {
                    // Ignore cosmetic dust errors cleanly.
                }
            }

            if (!h.RefreshShown && h.ExpireTick - now <= 150)
            {
                h.RefreshShown = true;
                EmitHighlightText(h.X, h.Y, h.Label);
            }
        }
    }

    static void EmitHighlightText(int tileX, int tileY, string label)
    {
        try
        {
            CombatText.NewText(
                new Rectangle(tileX * 16, tileY * 16 - 12, 32, 16),
                new Color(255, 235, 90),
                label,
                true,
                false);
        }
        catch
        {
            // Ignore cosmetic CombatText errors cleanly.
        }
    }

    static Func<bool>[] DiscoverModdedBuilderToggles()
    {
        try
        {
            Assembly blAsm = typeof(ModSystem).Assembly;
            Type? builderToggleType = blAsm.GetType("Terraria.ModLoader.BuilderToggle", throwOnError: false);
            Type? modLoaderType = blAsm.GetType("Terraria.ModLoader.ModLoader", throwOnError: false);
            if (builderToggleType == null || modLoaderType == null)
                return Array.Empty<Func<bool>>();

            PropertyInfo? modsProp = modLoaderType.GetProperty("Mods", BindingFlags.Public | BindingFlags.Static);
            if (modsProp?.GetValue(null) is not System.Collections.IEnumerable mods)
                return Array.Empty<Func<bool>>();

            MethodInfo? getContentGeneric = typeof(Mod).GetMethod(
                "GetContent",
                BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
            MethodInfo? activeMethod = builderToggleType.GetMethod(
                "Active",
                BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
            if (getContentGeneric == null || !getContentGeneric.IsGenericMethodDefinition || activeMethod == null)
                return Array.Empty<Func<bool>>();

            MethodInfo getBuilderToggles = getContentGeneric.MakeGenericMethod(builderToggleType);
            var checks = new List<Func<bool>>();
            foreach (object? mod in mods)
            {
                if (mod == null)
                    continue;
                if (getBuilderToggles.Invoke(mod, null) is not System.Collections.IEnumerable toggles)
                    continue;
                foreach (object? toggle in toggles)
                {
                    if (toggle == null)
                        continue;
                    object captured = toggle;
                    checks.Add(() =>
                    {
                        try { return activeMethod.Invoke(captured, null) is bool active && active; }
                        catch { return false; }
                    });
                }
            }
            return checks.Count > 0 ? checks.ToArray() : Array.Empty<Func<bool>>();
        }
        catch
        {
            return Array.Empty<Func<bool>>();
        }
    }

    int CountActiveModdedBuilderToggles()
    {
        int count = 0;
        for (int i = 0; i < moddedBuilderToggleActiveChecks.Length; i++)
        {
            if (moddedBuilderToggleActiveChecks[i]())
                count++;
        }
        return count;
    }

    internal static Rectangle ExpandToolsRegionForModdedToggles(
        Rectangle region,
        float toggleSizeX,
        int activeModdedToggles,
        int screenWidth,
        int screenHeight)
    {
        if (activeModdedToggles <= 0 || region.Width <= 0 || region.Height <= 0)
            return region;

        float cell = toggleSizeX > 0f ? toggleSizeX : 44f;
        float x = Math.Clamp(region.X, 0f, Math.Max(0f, screenWidth - cell));
        float y = Math.Clamp(region.Y + region.Height + 4f, 0f, Math.Max(0f, screenHeight - cell));
        float maxBottom = y + cell;
        for (int i = 0; i < activeModdedToggles; i++)
        {
            if (x + cell > screenWidth)
            {
                x = region.X;
                y += cell;
            }
            maxBottom = Math.Max(maxBottom, y + cell);
            x += cell;
        }

        int expandedHeight = Math.Max(region.Height, (int)Math.Ceiling(maxBottom - region.Y));
        return new Rectangle(region.X, region.Y, region.Width, expandedHeight);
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
                hasToolsOpenMs = false;
                touchHoldUntilMs = 0;
                return;
            }

            if (self.Enabled)
            {
                Rectangle region = self.GetRegion();
                if (region.Width > 0 && region.Height > 0)
                {
                    int activeModdedToggles = CountActiveModdedBuilderToggles();
                    if (activeModdedToggles > 0)
                    {
                        region = ExpandToolsRegionForModdedToggles(
                            region,
                            self.toggleSize.X,
                            activeModdedToggles,
                            Main.screenWidth,
                            Main.screenHeight);
                    }

                    toolsRegion = region;
                    lastToolsRegionValid = true;
                    lastToolsOpenMs = Environment.TickCount64;
                    hasToolsOpenMs = true;
                    toolsOpen = true;
                }
                return;
            }

            if (wasOpen && barState != null && barState.ContainsScreenPoint(Main.mouseX, Main.mouseY))
            {
                if (preRegion.Width > 0 && preRegion.Height > 0)
                {
                    int activeModdedToggles = CountActiveModdedBuilderToggles();
                    if (activeModdedToggles > 0)
                    {
                        preRegion = ExpandToolsRegionForModdedToggles(
                            preRegion,
                            self.toggleSize.X,
                            activeModdedToggles,
                            Main.screenWidth,
                            Main.screenHeight);
                    }

                    toolsRegion = preRegion;
                    lastToolsRegionValid = true;
                }
                touchHoldUntilMs = Environment.TickCount64 + TouchHoldDurationMs;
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
        touchHoldUntilMs = 0;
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
            hasToolsOpenMs = false;
            touchHoldUntilMs = 0;
            if (barUI != null)
            {
                if (barUI.CurrentState != null)
                    barUI.SetState(null);
                else
                    barUI.ResetLasts();
            }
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
            if (barUI != null)
            {
                if (barUI.CurrentState != null)
                    barUI.SetState(null);
                else if (wasExtensionVisible)
                    barUI.ResetLasts();

                // Advance UserInterface.seenInput = UIInput.Sequence while CurrentState == null (zero UI work)
                // so buffered touch events are never replayed as ghost clicks when Tools opens later.
                barUI.Update(gameTime);
            }

            wasExtensionVisible = false;
            if (Main.gameMenu || !Main.playerInventory)
            {
                toolsOpen = false;
                hasToolsOpenMs = false;
                touchHoldUntilMs = 0;
            }
            return;
        }

        wasExtensionVisible = true;
        if (barUI!.CurrentState != barState)
        {
            // Drain any remaining queued touch events before attaching barState.
            barUI.Update(gameTime);
            barUI.SetState(barState);
        }

        barState!.SyncAnchor(toolsRegion);
        barUI.Update(gameTime);

        if (!IsToolsFresh && !barUI.MouseCaptured() && !Main.mouseLeft)
            touchHoldUntilMs = 0;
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

    internal static bool TryConsumeCooldown(
        ref bool hasLast,
        ref long lastMs,
        long nowMs,
        long cooldownMs = ActionCooldownMs)
    {
        if (hasLast && unchecked(nowMs - lastMs) < cooldownMs)
            return false;
        hasLast = true;
        lastMs = nowMs;
        return true;
    }

    bool CheckCooldown()
    {
        return TryConsumeCooldown(ref hasLastAction, ref lastActionMs, Environment.TickCount64, ActionCooldownMs);
    }

    static bool IsValidActivePlayer(Player player) => !player.IsNull && player.active && !player.dead;

    static string SafeChestName(int chestIndex)
    {
        if (chestIndex < 0 || Main.chest.IsNull || chestIndex >= Main.chest.Length)
            return "";
        Chest c = Main.chest[chestIndex];
        return c.IsNull ? "" : (c.name ?? "");
    }

    public static void TryRefreshRecipes()
    {
        if (!Main.playerInventory || Main.gameMenu || Main.dedServ)
            return;
        try
        {
            Recipe.FindRecipes(false);
        }
        catch
        {
            // Ignore recipe refresh failures cleanly.
        }
    }

    static void NotifyInventoryOrChestMutated(Player player, AutoChestConfig cfg)
    {
        if (!Main.playerInventory || Main.gameMenu || Main.dedServ)
            return;
        TryRefreshRecipes();
        AutoChestPlayer.SyncLocalExtendedCraftSignature(player, cfg);
    }

    public void RunOrganizeOrRoomAction(Player player)
    {
        if (!IsValidActivePlayer(player)) return;
        if (player.chest != -1)
            RunOpenContainerAction(player);
        else
            RunRoomAction(player, forceConsolidate: false);
    }

    public void RunOpenContainerAction(Player player)
    {
        if (!IsValidActivePlayer(player)) return;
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

            if (sorted)
                NotifyInventoryOrChestMutated(player, cfg);

            if (sorted || named)
            {
                PlayCue(cfg, SoundID.Grab);
                if (sorted && named)
                    Notify(cfg, Text("ContainerSortedNamed", SafeChestName(player.chest)), new Color(130, 240, 170));
                else if (named)
                    Notify(cfg, Text("ContainerNamed", SafeChestName(player.chest)), new Color(130, 240, 170));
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
        if (!IsValidActivePlayer(player)) return;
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
                NotifyInventoryOrChestMutated(player, cfg);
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
        if (!IsValidActivePlayer(player)) return;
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

            bool isMpWithoutChest = ChestOrganizerService.IsMultiplayerClient && player.chest < 0;
            if (isMpWithoutChest && !cfg.DepositCoinsToPiggyBank)
            {
                if (!silent)
                    Notify(cfg, Text("MultiplayerDepositNotice"), new Color(255, 210, 120));
                return;
            }

            if (ChestOrganizerService.SmartDepositNearby(
                player,
                cfg,
                out int moved,
                out int chests,
                out bool blockedByFullChests,
                out int coinsToPiggy,
                out bool blockedByFullPiggyBank))
            {
                NotifyInventoryOrChestMutated(player, cfg);
                PlayCue(cfg, SoundID.Grab);
                if (moved > 0 && coinsToPiggy > 0)
                    Notify(cfg, Text("DepositDoneWithCoins", moved, chests, coinsToPiggy), new Color(110, 235, 255));
                else if (coinsToPiggy > 0)
                    Notify(cfg, Text("PiggyBankDepositDone", coinsToPiggy), new Color(255, 232, 120));
                else
                    Notify(cfg, Text("DepositDone", moved, chests), new Color(110, 235, 255));

                if (!silent && blockedByFullChests)
                    Notify(cfg, Text("ChestsFull"), new Color(255, 210, 120));
                if (!silent && blockedByFullPiggyBank)
                    Notify(cfg, Text("PiggyBankFull"), new Color(255, 210, 120));
            }
            else if (!silent)
            {
                PlayCue(cfg, SoundID.MenuTick);
                if (blockedByFullPiggyBank)
                    Notify(cfg, Text("PiggyBankFull"), new Color(255, 210, 120));
                else if (isMpWithoutChest)
                    Notify(cfg, Text("MultiplayerDepositNotice"), new Color(255, 210, 120));
                else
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

    public void RunRoomAction(Player player, bool forceConsolidate, bool bypassCooldown = false)
    {
        if (!IsValidActivePlayer(player)) return;
        if (!bypassCooldown && !CheckCooldown()) return;
        AutoChestConfig cfg = Config;
        try
        {
            if (ChestOrganizerService.IsMultiplayerClient)
            {
                if (player.chest != -1 || (cfg.RoomActionDepositsBackpack && cfg.DepositCoinsToPiggyBank))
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
                        out bool mpFull,
                        out int mpCoinsToPiggy,
                        out bool mpPiggyFull);

                    if (mpDeposited > 0 || mpSorted > 0 || mpCoinsToPiggy > 0)
                        NotifyInventoryOrChestMutated(player, cfg);

                    bool mpChanged = mpDeposited > 0 || mpSorted > 0 || mpNamed > 0 || mpCoinsToPiggy > 0;
                    PlayCue(cfg, mpChanged ? SoundID.Grab : SoundID.MenuTick);
                    if (mpChanged)
                    {
                        var mpParts = new List<string>(4);
                        if (mpDeposited > 0) mpParts.Add(Text("PartDeposited", mpDeposited));
                        if (mpCoinsToPiggy > 0) mpParts.Add(Text("PartCoinsPiggyBank", mpCoinsToPiggy));
                        if (mpSorted > 0) mpParts.Add(Text("PartSorted", mpSorted));
                        if (mpNamed > 0) mpParts.Add(Text("PartNamed", mpNamed));
                        Notify(cfg, Text("RoomSummary", string.Join(", ", mpParts)), new Color(130, 240, 170));
                        if (mpFull)
                            Notify(cfg, Text("ChestsFull"), new Color(255, 210, 120));
                        if (mpPiggyFull)
                            Notify(cfg, Text("PiggyBankFull"), new Color(255, 210, 120));
                    }
                    else if (player.chest != -1 || mpPiggyFull)
                    {
                        string msg = mpPiggyFull ? Text("PiggyBankFull") : (mpFull ? Text("ChestsFull") : Text("NothingToChange"));
                        Color col = (mpPiggyFull || mpFull) ? new Color(255, 210, 120) : new Color(200, 220, 255);
                        Notify(cfg, msg, col);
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
                out bool blockedByFullChests,
                out int coinsToPiggy,
                out bool blockedByFullPiggyBank);

            if (nearbyCount == 0 && coinsToPiggy == 0 && !blockedByFullPiggyBank)
            {
                PlayCue(cfg, SoundID.MenuTick);
                Notify(cfg, Text("NoNearbyChests", cfg.NearbyChestRadius), new Color(255, 210, 120));
                return;
            }

            if (itemsDeposited > 0 || chestsSorted > 0 || stacksConsolidated > 0 || coinsToPiggy > 0)
                NotifyInventoryOrChestMutated(player, cfg);

            if (changed)
            {
                PlayCue(cfg, SoundID.Grab);
                var parts = new List<string>(5);
                if (itemsDeposited > 0) parts.Add(Text("PartDeposited", itemsDeposited));
                if (coinsToPiggy > 0) parts.Add(Text("PartCoinsPiggyBank", coinsToPiggy));
                if (chestsSorted > 0) parts.Add(Text("PartSorted", chestsSorted));
                if (stacksConsolidated > 0) parts.Add(Text("PartConsolidated", stacksConsolidated));
                if (chestsNamed > 0) parts.Add(Text("PartNamed", chestsNamed));
                Notify(cfg, Text("RoomSummary", string.Join(", ", parts)), new Color(130, 240, 170));
                if (blockedByFullChests)
                    Notify(cfg, Text("ChestsFull"), new Color(255, 210, 120));
                if (blockedByFullPiggyBank)
                    Notify(cfg, Text("PiggyBankFull"), new Color(255, 210, 120));
            }
            else
            {
                PlayCue(cfg, SoundID.MenuTick);
                if (blockedByFullPiggyBank)
                    Notify(cfg, Text("PiggyBankFull"), new Color(255, 210, 120));
                else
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
        if (!IsValidActivePlayer(player)) return;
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
                    Notify(cfg, named ? Text("ContainerNamed", SafeChestName(player.chest)) : Text("ChestsNamedNone"), new Color(130, 240, 170));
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

    public void RunSearchAction(Player player, string query)
    {
        if (!IsValidActivePlayer(player)) return;
        AutoChestConfig cfg = Config;
        try
        {
            List<ItemSearchMatch> matches = ChestOrganizerService.SearchNearbyChests(player, cfg, query);
            if (matches.Count == 0)
            {
                PlayCue(cfg, SoundID.MenuTick);
                // Explicit /org buscar query always outputs its response in chat even when ShowChatFeedback is off.
                SendChat(Text("SearchNone", query), new Color(255, 210, 120));
                return;
            }

            PlayCue(cfg, SoundID.Grab);
            SendChat(Text("SearchFoundHeader", matches.Count, query), new Color(255, 232, 120));

            int chatLimit = Math.Min(matches.Count, 8);
            for (int i = 0; i < chatLimit; i++)
            {
                ItemSearchMatch m = matches[i];
                string chestLabel = string.IsNullOrWhiteSpace(m.ChestName) ? Text("SearchUnnamedChest") : m.ChestName;
                string itemsStr = string.Join(", ", m.MatchedItems.Take(3).Select(x => $"{x.ItemName} x{x.TotalStack}"));
                Main.NewText($" - {chestLabel} ({m.DirectionText}): {itemsStr}", 220, 240, 255);
            }

            if (matches.Count > chatLimit)
                SendChat(Text("SearchMore", matches.Count - chatLimit), new Color(180, 205, 235));

            activeHighlights.Clear();
            uint expireTick = Main.GameUpdateCount + 300;
            int highlightLimit = Math.Min(matches.Count, 12);
            for (int i = 0; i < highlightLimit; i++)
            {
                ItemSearchMatch m = matches[i];
                string label = $"x{m.TotalQuantity}";
                activeHighlights.Add(new ChestHighlight
                {
                    X = m.X,
                    Y = m.Y,
                    Label = label,
                    ExpireTick = expireTick,
                    RefreshShown = false
                });
                EmitHighlightText(m.X, m.Y, label);
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Error($"SearchNearbyChests failed: {ex}");
            SendChat(Text("ActionError", ex.Message), new Color(255, 110, 110));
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

    public static void SendChat(string text, Color color)
    {
        if (string.IsNullOrEmpty(text))
            return;
        Main.NewText(text, color.R, color.G, color.B);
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
    const long ExtendedCraftPollMs = 250;

    static AutoChestPlayer? localInstance;

    int lastChest = -1;
    int openedChestSignature;
    bool openedChestSignatureValid;
    uint lastAutoDepositTick;
    uint pendingPickupSortTick;
    int lastBackpackSignature;
    bool signatureInitialized;
    int lastExtendedCraftSignature;
    bool hasExtendedCraftCheckMs;
    long lastExtendedCraftCheckMs;

    internal static void ClearLocalInstance() => localInstance = null;

    internal static void SyncLocalExtendedCraftSignature(Player player, AutoChestConfig cfg)
    {
        AutoChestPlayer? inst = localInstance;
        if (inst == null || !cfg.ExtendCraftingChestRange)
            return;
        try
        {
            inst.lastExtendedCraftSignature = ChestOrganizerService.ComputeExtendedCraftingChestSignature(player, cfg);
            inst.hasExtendedCraftCheckMs = true;
            inst.lastExtendedCraftCheckMs = Environment.TickCount64;
        }
        catch
        {
            // Ignore signature sync errors cleanly.
        }
    }

    public override void OnEnterWorld()
    {
        if (!Player.IsNull && Player.whoAmI == Main.myPlayer)
            localInstance = this;

        lastChest = Player.chest;
        openedChestSignature = lastChest >= 0 ? ChestOrganizerService.ComputeWorldChestSignature(lastChest) : 0;
        openedChestSignatureValid = lastChest >= 0;
        lastAutoDepositTick = Main.GameUpdateCount;
        pendingPickupSortTick = 0;
        lastBackpackSignature = ChestOrganizerService.ComputeBackpackSignature(Player);
        signatureInitialized = true;
        lastExtendedCraftSignature = 0;
        hasExtendedCraftCheckMs = false;
        lastExtendedCraftCheckMs = 0;
    }

    public override IEnumerable<Item> AddMaterialsForCrafting(out ItemConsumedCallback itemConsumedCallback)
    {
        AutoChestConfig? cfg = AutoChestConfig.Instance;
        if (cfg == null)
        {
            itemConsumedCallback = null!;
            return Array.Empty<Item>();
        }

        IEnumerable<Item> items = ChestOrganizerService.CollectExtendedCraftingMaterials(Player, cfg, out ItemConsumedCallback? callback);
        itemConsumedCallback = callback!;
        return items;
    }

    public override void UpdateAutopause()
    {
        UpdateChestToggleAndRecipes();
    }

    public override void PostUpdate()
    {
        if (!UpdateChestToggleAndRecipes())
            return;

        AutoChestConfig? cfg = AutoChestConfig.Instance;
        if (cfg == null)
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

    bool UpdateChestToggleAndRecipes()
    {
        if (Main.gameMenu || Player.IsNull || Player.whoAmI != Main.myPlayer || !Player.active)
            return false;

        localInstance = this;

        AutoChestConfig? cfg = AutoChestConfig.Instance;
        if (cfg == null)
            return false;

        int currentChest = Player.chest;
        if (Player.dead)
        {
            // Player death force-closes any open chest; update tracking without sorting or syncing.
            lastChest = currentChest;
            openedChestSignatureValid = false;
            return false;
        }

        bool containerItemsMutated = false;
        if (currentChest != lastChest)
        {
            int previousChest = lastChest;
            lastChest = currentChest;

            try
            {
                if (previousChest != -1)
                {
                    bool contentsChanged = previousChest < 0 ||
                                           !openedChestSignatureValid ||
                                           ChestOrganizerService.ComputeWorldChestSignature(previousChest) != openedChestSignature;
                    openedChestSignatureValid = false;

                    // On a multiplayer client, the server has already closed the world chest once Player.chest
                    // leaves previousChest; sending SyncChestItem or writing a local-only SetChestName would desync.
                    // Personal banks (-2..-5) remain local-owned and can still be sorted safely on close.
                    bool skipMpClosedWorldChest = previousChest >= 0 && ChestOrganizerService.IsMultiplayerClient;
                    if (cfg.AutoSortOnClose && !skipMpClosedWorldChest)
                    {
                        SortContainerById(previousChest, cfg, allowUpdateExistingAutoName: contentsChanged, out bool closedSorted);
                        containerItemsMutated |= closedSorted;
                    }
                }

                if (currentChest != -1)
                {
                    if (cfg.AutoSortOnOpen)
                    {
                        if (SortContainerById(currentChest, cfg, allowUpdateExistingAutoName: false, out bool openedSorted))
                            AutoChestSystem.PlayCue(cfg, SoundID.MenuTick);
                        containerItemsMutated |= openedSorted;
                    }

                    if (currentChest >= 0)
                    {
                        openedChestSignature = ChestOrganizerService.ComputeWorldChestSignature(currentChest);
                        openedChestSignatureValid = true;
                    }
                    else
                    {
                        openedChestSignatureValid = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error($"Auto-sort on chest toggle failed: {ex}");
            }
        }

        if (Main.playerInventory)
        {
            long nowMs = Environment.TickCount64;
            bool refresh = containerItemsMutated || AutoChestSystem.Instance?.ConsumePendingRecipeRefresh() == true;

            if (cfg.ExtendCraftingChestRange &&
                (containerItemsMutated || !hasExtendedCraftCheckMs || unchecked(nowMs - lastExtendedCraftCheckMs) >= ExtendedCraftPollMs))
            {
                hasExtendedCraftCheckMs = true;
                lastExtendedCraftCheckMs = nowMs;
                int sig = ChestOrganizerService.ComputeExtendedCraftingChestSignature(Player, cfg);
                if (sig != lastExtendedCraftSignature)
                {
                    lastExtendedCraftSignature = sig;
                    refresh = true;
                }
            }

            if (refresh)
                AutoChestSystem.TryRefreshRecipes();
        }

        return true;
    }

    bool SortContainerById(int chestId, AutoChestConfig cfg, bool allowUpdateExistingAutoName, out bool itemsMutated)
    {
        if (chestId >= 0)
        {
            bool sorted = ChestOrganizerService.SortWorldChest(chestId, Player, cfg);
            bool named = cfg.AutoNameChests &&
                         ChestOrganizerService.TryAutoNameWorldChest(
                             chestId,
                             Player,
                             cfg,
                             force: false,
                             allowUpdateExisting: allowUpdateExistingAutoName);
            itemsMutated = sorted;
            return sorted || named;
        }

        bool bankSorted = chestId switch
        {
            -2 => ChestOrganizerService.SortStorage(Player.bank, ChestOrganizerService.NetSlotBank1_0, Player, cfg),
            -3 => ChestOrganizerService.SortStorage(Player.bank2, ChestOrganizerService.NetSlotBank2_0, Player, cfg),
            -4 => ChestOrganizerService.SortStorage(Player.bank3, ChestOrganizerService.NetSlotBank3_0, Player, cfg),
            -5 => ChestOrganizerService.SortStorage(Player.bank4, ChestOrganizerService.NetSlotBank4_0, Player, cfg),
            _ => false
        };
        itemsMutated = bankSorted;
        return bankSorted;
    }
}
