// Faithful minimal compile-time stubs matching verified Bunny Loader (0.5.14+/blVersion 3)
// and Terraria Mobile 1.4.5.6 API signatures. Used strictly for build verification and unit tests.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace log4net
{
    public interface ILog
    {
        void Info(object message);
        void Warn(object message);
        void Error(object message);
    }
}

namespace BunnyLoader.Interop
{
    public readonly struct GameString
    {
        public readonly string? Value;
        public GameString(string? value) => Value = value;
        public static implicit operator string?(GameString s) => s.Value;
        public static implicit operator GameString(string? value) => new(value);
    }

    public readonly struct GameArray<T> : IEnumerable<T> where T : unmanaged
    {
        readonly T[]? data;
        public readonly IntPtr Pointer;
        public GameArray(T[]? data)
        {
            this.data = data;
            Pointer = data == null ? IntPtr.Zero : new IntPtr(1);
        }
        public bool IsNull => Pointer == IntPtr.Zero || data == null;
        public int Length => data?.Length ?? 0;
        public ref T this[int index] => ref data![index];
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)(data ?? Array.Empty<T>())).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public sealed class GameHandle : IDisposable
    {
        public GameHandle(IntPtr obj) { }
        public void Dispose() { }
    }
}

namespace Microsoft.Xna.Framework
{
    public struct Vector2
    {
        public float X;
        public float Y;
        public Vector2(float x, float y) { X = x; Y = y; }
    }

    public struct Rectangle
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int Right => X + Width;
        public int Bottom => Y + Height;
        public Rectangle(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    public struct GameTime { }
}

namespace Microsoft.Xna.Framework.Graphics
{
    // Verified: Color lives in Microsoft.Xna.Framework.Graphics in Bunny Loader (NOT Xna.Framework).
    public struct Color
    {
        public byte R;
        public byte G;
        public byte B;
        public byte A;

        public Color(int r, int g, int b) : this(r, g, b, 255) { }
        public Color(int r, int g, int b, int a)
        {
            R = (byte)Math.Clamp(r, 0, 255);
            G = (byte)Math.Clamp(g, 0, 255);
            B = (byte)Math.Clamp(b, 0, 255);
            A = (byte)Math.Clamp(a, 0, 255);
        }

        public static Color operator *(Color value, float scale) =>
            new((int)(value.R * scale), (int)(value.G * scale), (int)(value.B * scale), (int)(value.A * scale));
    }

    public struct SpriteBatch { }
}

namespace Terraria.Audio
{
    public readonly struct SoundStyle
    {
        public readonly int Type;
        public SoundStyle(int type) => Type = type;
        public static implicit operator SoundStyle(int type) => new(type);
    }

    public readonly struct SoundEffectInstance { }

    public static class SoundEngine
    {
        public static SoundEffectInstance PlaySound(int type, int x = -1, int y = -1, int Style = 1, float volumeScale = 1f, float pitchOffset = 0f) => default;
    }
}

namespace Terraria.Localization
{
    public readonly struct NetworkText
    {
        public static NetworkText FromLiteral(string text) => default;
    }

    public sealed class GameCulture
    {
        public string? Name { get; set; } = "pt-BR";
    }

    public static class Language
    {
        public static GameCulture ActiveCulture { get; } = new();
        public static string GetTextValue(string key) => key;
        public static string GetTextValue(string key, params object?[] args) => key;
    }
}

namespace Terraria.ID
{
    public static class NetmodeID
    {
        public const int SinglePlayer = 0;
        public const int MultiplayerClient = 1;
        public const int Server = 2;
    }

    public static class MessageID
    {
        public const byte SyncEquipment = 5;
        public const byte SyncChestItem = 32;
        public const byte SyncPlayerChest = 33;
        public const byte ChestName = 69;
    }

    public static class SoundID
    {
        public const int Grab = 7;
        public const int MenuTick = 12;
    }

    public static class DustID
    {
        public const short Enchanted_Gold = 57;
    }

    public static class TileID
    {
        public static class Sets
        {
            public static BunnyLoader.Interop.GameArray<bool> Ore { get; set; } = default;
            public static bool[] CountsAsHoneyForCrafting { get; set; } = Array.Empty<bool>();
            public static bool[] CountsAsLavaForCrafting { get; set; } = Array.Empty<bool>();
        }
    }

    public static class ContentSamples
    {
        public static readonly ItemSamples ItemsByType = new();
        public sealed class ItemSamples
        {
            public bool TryGetValue(int type, out Terraria.Item sample)
            {
                sample = default;
                return false;
            }
        }

        public static class CreativeHelper
        {
            public enum ItemGroup { EverythingElse = 11000 }
            public static ItemGroup GetItemGroup(Terraria.Item item, out int orderInGroup)
            {
                orderInGroup = 0;
                return ItemGroup.EverythingElse;
            }
        }
    }
}

namespace Terraria.UI
{
    public struct CalculatedStyle
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;
    }

    public struct StyleDimension
    {
        public float Pixels;
        public float Percent;
        public void Set(float pixels, float percent) { Pixels = pixels; Percent = percent; }
    }

    public enum InterfaceScaleType { Game, UI, None }

    public class GameInterfaceLayer
    {
        public string Name { get; }
        public GameInterfaceLayer(string name, InterfaceScaleType scaleType) => Name = name;
    }

    public class LegacyGameInterfaceLayer : GameInterfaceLayer
    {
        public LegacyGameInterfaceLayer(string name, Func<bool> drawMethod, InterfaceScaleType scaleType = InterfaceScaleType.Game)
            : base(name, scaleType) { }
    }

    public class UIMouseEvent
    {
        public UIElement? Target { get; }
        public Microsoft.Xna.Framework.Vector2 MousePosition { get; }
        public UIMouseEvent(UIElement? target, Microsoft.Xna.Framework.Vector2 pos) { Target = target; MousePosition = pos; }
    }

    public class UIElement
    {
        public delegate void MouseEvent(UIMouseEvent evt, UIElement listeningElement);
        public StyleDimension Left;
        public StyleDimension Top;
        public StyleDimension Width;
        public StyleDimension Height;
        public float HAlign;
        public float VAlign;
        public bool IgnoresMouseInteraction;
        public bool IsMouseHovering { get; protected set; }
        public event MouseEvent? OnLeftClick;
        public void SetPadding(float padding) { }
        public void Append(UIElement element) { }
        public void Recalculate() { }
        public CalculatedStyle GetDimensions() => default;
        public bool ContainsPoint(Microsoft.Xna.Framework.Vector2 point) => false;
        public virtual void OnInitialize() { }
        public void Activate() { }
        public virtual void Update(Microsoft.Xna.Framework.GameTime gameTime) { }
        public virtual void LeftMouseDown(UIMouseEvent evt) { }
        public virtual void LeftMouseUp(UIMouseEvent evt) => OnLeftClick?.Invoke(evt, this);
    }

    public class UIState : UIElement { }

    public class UserInterface
    {
        public UIState? CurrentState { get; private set; }
        public void SetState(UIState? state) => CurrentState = state;
        public bool MouseCaptured() => false;
        public void ResetLasts() { }
        public void Update(Microsoft.Xna.Framework.GameTime time) => CurrentState?.Update(time);
        public void Draw(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch, Microsoft.Xna.Framework.GameTime time) { }
    }
}

namespace Terraria.GameContent.UI.Elements
{
    public class UIPanel : Terraria.UI.UIElement
    {
        public Microsoft.Xna.Framework.Graphics.Color BackgroundColor;
        public Microsoft.Xna.Framework.Graphics.Color BorderColor;
    }

    public class UIText : Terraria.UI.UIElement
    {
        public UIText(string text, float textScale = 1f, bool large = false) { }
    }
}

namespace Terraria
{
    using BunnyLoader.Interop;
    using Microsoft.Xna.Framework;
    using Microsoft.Xna.Framework.Graphics;
    using Terraria.Localization;

    public readonly struct ItemVariant { }

    public struct ItemData
    {
        public int type, stack, maxStack, rare, value, damage, defense, pick, axe, hammer;
        public int fishingPole, bait, headSlot, bodySlot, legSlot, ammo, healLife, healMana;
        public int buffType, mountType, createTile, createWall;
        public byte prefix, dye, paint;
        public short hairDye;
        public bool favorited, accessory, vanity, notAmmo, potion, consumable, material, mech;
        public bool IsACoin, melee, ranged, magic, summon;
        public string Name;
    }

    public readonly struct Item
    {
        public readonly IntPtr Pointer;
        static readonly Dictionary<IntPtr, ItemData> Store = new();
        static int nextPtr = 1;

        public Item(IntPtr pointer) => Pointer = pointer;
        public Item(int setDefaultsToType, int stack = 1, int prefix = 0)
        {
            Pointer = new IntPtr(nextPtr++);
            Store[Pointer] = new ItemData { type = setDefaultsToType, stack = stack, prefix = (byte)prefix, maxStack = 9999, createTile = -1, Name = "" };
        }

        public bool IsNull => Pointer == IntPtr.Zero;
        public bool IsAir => IsNull || type <= 0 || stack <= 0;

        ref ItemData Data => ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrNullRef(Store, Pointer);

        public int type { get => Data.type; set => Data.type = value; }
        public int stack { get => Data.stack; set => Data.stack = value; }
        public int maxStack { get => Data.maxStack; set => Data.maxStack = value; }
        public byte prefix { get => Data.prefix; set => Data.prefix = value; }
        public bool favorited { get => Data.favorited; set => Data.favorited = value; }
        public int rare => Data.rare;
        public int value => Data.value;
        public int damage => Data.damage;
        public int defense => Data.defense;
        public int pick => Data.pick;
        public int axe => Data.axe;
        public int hammer => Data.hammer;
        public int fishingPole => Data.fishingPole;
        public int bait => Data.bait;
        public bool accessory => Data.accessory;
        public bool vanity => Data.vanity;
        public int headSlot => Data.headSlot;
        public int bodySlot => Data.bodySlot;
        public int legSlot => Data.legSlot;
        public byte dye => Data.dye;
        public short hairDye => Data.hairDye;
        public byte paint => Data.paint;
        public int ammo => Data.ammo;
        public bool notAmmo => Data.notAmmo;
        public bool potion => Data.potion;
        public int healLife => Data.healLife;
        public int healMana => Data.healMana;
        public bool consumable => Data.consumable;
        public int buffType => Data.buffType;
        public int mountType => Data.mountType;
        public int createTile => Data.createTile;
        public int createWall => Data.createWall;
        public bool material => Data.material;
        public bool mech => Data.mech;
        public bool IsACoin => Data.IsACoin;
        public bool melee => Data.melee;
        public bool ranged => Data.ranged;
        public bool magic => Data.magic;
        public bool summon => Data.summon;
        public string Name => Data.Name;

        public void TurnToAir()
        {
            if (IsNull) return;
            Data.type = 0;
            Data.stack = 0;
            Data.prefix = 0;
            Data.favorited = false;
        }

        public Item Clone()
        {
            Item copy = new Item(type, stack, prefix);
            Store[copy.Pointer] = Store[Pointer];
            return copy;
        }
    }

    public struct ChestItem
    {
        public short type;
        public short stack;
        public byte prefix;
        public bool favorited;
        public short maxStack;
        public int rare;
        public bool IsACoin;
        public bool IsAir => type <= 0 || stack <= 0;
        public void TurnToAir() { type = 0; stack = 0; prefix = 0; favorited = false; }
        public void SetToItem(Item item)
        {
            type = (short)item.type;
            stack = (short)item.stack;
            prefix = item.prefix;
            favorited = item.favorited;
        }
    }

    public sealed class ChestStubData
    {
        public GameArray<ChestItem> Item;
        public int X;
        public int Y;
        public int Index;
        public int MaxItems = 40;
        public string Name = "";
        public Func<int, Item>? GetItemHandler;
    }

    public readonly struct Chest
    {
        public const int MaxNameLength = 29;
        public readonly IntPtr Pointer;
        static readonly Dictionary<IntPtr, ChestStubData> Store = new();
        static int nextPtr = 1;

        public static int IsLockedCalls;
        public static int UsingChestCalls;

        public Chest(IntPtr pointer) => Pointer = pointer;
        public static Chest CreateStub(ChestStubData data)
        {
            var ptr = new IntPtr(nextPtr++);
            Store[ptr] = data;
            return new Chest(ptr);
        }

        public static void ResetStubs()
        {
            Store.Clear();
            IsLockedCalls = 0;
            UsingChestCalls = 0;
        }

        ChestStubData? Data => Store.TryGetValue(Pointer, out var d) ? d : null;
        public bool IsNull => Pointer == IntPtr.Zero;
        public GameArray<ChestItem> item => Data?.Item ?? default;
        public int x => Data?.X ?? 0;
        public int y => Data?.Y ?? 0;
        public int index => Data?.Index ?? 0;
        public int maxItems => Data?.MaxItems ?? 40;
        public string name
        {
            get => Data?.Name ?? "";
            set { if (Data != null) Data.Name = value; }
        }
        public Item GetItem(int slot) => Data?.GetItemHandler?.Invoke(slot) ?? default;
        public void SetItem(int slot, Item value) { }
        public static bool IsLocked(int x, int y)
        {
            IsLockedCalls++;
            return false;
        }
        public static int UsingChest(int i)
        {
            UsingChestCalls++;
            return -1;
        }
        public static void VisualizeChestTransfer(Vector2 position, Vector2 chestPosition, int itemType, ItemTransferVisualizationSettings settings) { }

        public struct ItemTransferVisualizationSettings
        {
            public static ItemTransferVisualizationSettings PlayerToChest;
        }
    }

    public sealed class InventoryStorageStubData
    {
        public GameArray<Item> Item;
        public int MaxItems = 40;
    }

    public readonly struct InventoryStorage
    {
        public readonly IntPtr Pointer;
        static readonly Dictionary<IntPtr, InventoryStorageStubData> Store = new();
        static int nextPtr = 1;

        public InventoryStorage(IntPtr pointer) => Pointer = pointer;
        public static InventoryStorage CreateStub(InventoryStorageStubData data)
        {
            var ptr = new IntPtr(nextPtr++);
            Store[ptr] = data;
            return new InventoryStorage(ptr);
        }

        InventoryStorageStubData? Data => Store.TryGetValue(Pointer, out var d) ? d : null;
        public bool IsNull => Pointer == IntPtr.Zero;
        public GameArray<Item> item => Data?.Item ?? default;
        public int maxItems => Data?.MaxItems ?? 40;
    }

    public sealed class PlayerStubData
    {
        public int WhoAmI;
        public bool Active = true;
        public bool Dead;
        public int Chest = -1;
        public bool MouseInterface;
        public Vector2 Position;
        public Vector2 Center;
        public GameArray<Item> Inventory;
        public InventoryStorage Bank;
        public InventoryStorage Bank2;
        public InventoryStorage Bank3;
        public InventoryStorage Bank4;
        public GameArray<bool> AdjTile;
        public bool AdjWaterSource;
        public bool AdjHoney;
        public bool AdjLava;
        public bool AlchemyTable;
    }

    public readonly struct Player
    {
        public readonly IntPtr Pointer;
        static readonly Dictionary<IntPtr, PlayerStubData> Store = new();
        static int nextPtr = 1;

        public Player(IntPtr pointer) => Pointer = pointer;
        public static Player CreateStub(PlayerStubData data)
        {
            var ptr = new IntPtr(nextPtr++);
            Store[ptr] = data;
            return new Player(ptr);
        }

        public static void ResetStubs() => Store.Clear();

        PlayerStubData? Data => Store.TryGetValue(Pointer, out var d) ? d : null;
        public bool IsNull => Pointer == IntPtr.Zero;
        public int whoAmI => Data?.WhoAmI ?? 0;
        public bool active => Data?.Active ?? true;
        public bool dead => Data?.Dead ?? false;
        public int chest => Data?.Chest ?? -1;
        public bool mouseInterface
        {
            get => Data?.MouseInterface ?? false;
            set { if (Data != null) Data.MouseInterface = value; }
        }
        public Vector2 position => Data?.Position ?? default;
        public Vector2 Center => Data?.Center ?? default;
        public GameArray<Item> inventory => Data?.Inventory ?? default;
        public InventoryStorage bank => Data?.Bank ?? default;
        public InventoryStorage bank2 => Data?.Bank2 ?? default;
        public InventoryStorage bank3 => Data?.Bank3 ?? default;
        public InventoryStorage bank4 => Data?.Bank4 ?? default;
        public GameArray<bool> adjTile => Data?.AdjTile ?? default;
        public bool adjWaterSource
        {
            get => Data?.AdjWaterSource ?? false;
            set { if (Data != null) Data.AdjWaterSource = value; }
        }
        public bool adjHoney
        {
            get => Data?.AdjHoney ?? false;
            set { if (Data != null) Data.AdjHoney = value; }
        }
        public bool adjLava
        {
            get => Data?.AdjLava ?? false;
            set { if (Data != null) Data.AdjLava = value; }
        }
        public bool alchemyTable
        {
            get => Data?.AlchemyTable ?? false;
            set { if (Data != null) Data.AlchemyTable = value; }
        }
    }

    public readonly struct Tile
    {
        public readonly bool HasTileValue;
        public readonly ushort TileTypeValue;
        public readonly byte LiquidAmountValue;
        public readonly byte LiquidTypeValue;

        public Tile(bool hasTile, ushort tileType, byte liquidAmount = 0, byte liquidType = 0)
        {
            HasTileValue = hasTile;
            TileTypeValue = tileType;
            LiquidAmountValue = liquidAmount;
            LiquidTypeValue = liquidType;
        }

        public bool HasTile => HasTileValue;
        public ushort TileType => TileTypeValue;
        public byte LiquidAmount => LiquidAmountValue;
        public bool lava() => LiquidTypeValue == 1;
        public bool honey() => LiquidTypeValue == 2;
        public bool shimmer() => LiquidTypeValue == 3;
    }

    public readonly struct Tilemap
    {
        public static Dictionary<(int X, int Y), Tile>? Backing;
        public static int ReadCount;

        public Tile this[int x, int y]
        {
            get
            {
                ReadCount++;
                return Backing != null && Backing.TryGetValue((x, y), out Tile t) ? t : default;
            }
        }
    }

    public static class Dust
    {
        public static int NewDust(Vector2 Position, int Width, int Height, int Type, float SpeedX = 0f, float SpeedY = 0f, int Alpha = 0, Color newColor = default, float Scale = 1f) => 0;
    }

    public static class CombatText
    {
        public static int NewText(Rectangle location, Color color, string text, bool dramatic = false, bool dot = false) => 0;
    }

    public readonly struct Recipe
    {
        public static void FindRecipes(bool canDelayCheck = false) { }
    }

    public static class On_Player
    {
        public delegate void orig_AdjTiles(Player self);
        public delegate void hook_AdjTiles(orig_AdjTiles orig, Player self);
#pragma warning disable CS0067
        public static event hook_AdjTiles? AdjTiles;
#pragma warning restore CS0067
    }

    public readonly struct Projectile
    {
        public readonly IntPtr Pointer;
        public bool IsNull => Pointer == IntPtr.Zero;
        public bool active => false;
        public int type => 0;
        public int owner => -1;
        public Vector2 Center => default;
    }

    public static class Main
    {
        public const int maxChests = 8000;
        public const int maxProjectiles = 1000;
        public static int maxTilesX = 4200;
        public static int maxTilesY = 1200;
        public static int myPlayer = 0;
        public static int netMode = 0;
        public static bool dedServ = false;
        public static bool gameMenu = false;
        public static bool playerInventory = false;
        public static int screenWidth = 1280;
        public static int screenHeight = 720;
        public static int mouseX = 0;
        public static int mouseY = 0;
        public static bool mouseLeft = false;
        public static Vector2 MouseScreen = default;
        public static uint GameUpdateCount = 0;
        public static Item mouseItem = default;
        public static SpriteBatch spriteBatch = default;
        public static Tilemap tile => default;
        public static Player LocalPlayer { get; set; }
        public static GameArray<Chest> chest { get; set; }
        public static GameArray<Projectile> projectile { get; set; }
        public static GameArray<bool> tileSolid { get; set; }
        public static GameArray<bool> tileSolidTop { get; set; }
        public static GameArray<bool> tileFrameImportant { get; set; }
        public static void NewText(string newText, byte R = 255, byte G = 255, byte B = 255) { }
    }

    public static class NetMessage
    {
        public static void SendData(int msgType, int remoteClient = -1, int ignoreClient = -1, NetworkText text = default, int number = 0, float number2 = 0f, float number3 = 0f, float number4 = 0f, int number5 = 0, int number6 = 0, int number7 = 0) { }
    }
}

namespace Terraria.ModLoader.Config
{
    public enum ConfigScope { ClientSide, ServerSide }
    public enum ConfigSaveResult { Success, NeedsReload, Rejected, Unchanged, Failed }
    public abstract class ModConfig
    {
        public abstract ConfigScope Mode { get; }
        public ConfigSaveResult SaveChanges(ModConfig? pendingConfig = null, Action<string, Microsoft.Xna.Framework.Graphics.Color>? status = null, bool silent = true, bool broadcast = true) => ConfigSaveResult.Success;
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class HeaderAttribute : Attribute { public HeaderAttribute(string identifierOrKey) { } }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class RangeAttribute : Attribute
    {
        public RangeAttribute(int min, int max) { }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class IncrementAttribute : Attribute
    {
        public IncrementAttribute(int increment) { }
    }
}

namespace Terraria.ModLoader.IO
{
    public class TagCompound
    {
        readonly Dictionary<string, object> values = new(StringComparer.Ordinal);
        public object this[string key] { get => values[key]; set => values[key] = value; }
        public bool ContainsKey(string key) => values.ContainsKey(key);
        public int GetInt(string key) => (int)values[key];
        public string GetString(string key) => values[key] as string ?? "";
        public IList<T> GetList<T>(string key) => (List<T>)values[key];
    }
}

namespace Terraria.ModLoader
{
    using log4net;
    using Microsoft.Xna.Framework;
    using Microsoft.Xna.Framework.Graphics;
    using Terraria;
    using Terraria.ModLoader.IO;
    using Terraria.UI;

    public abstract class Mod
    {
        public ILog Logger { get; internal set; } = null!;
        public virtual void Load() { }
        public virtual void Unload() { }
    }

    public abstract class ModSystem
    {
        public Mod Mod { get; internal set; } = null!;
        public virtual void Load() { }
        public virtual void PostSetupContent() { }
        public virtual void OnLocalizationsLoaded() { }
        public virtual void Unload() { }
        public virtual void ClearWorld() { }
        public virtual void SaveWorldData(TagCompound tag) { }
        public virtual void LoadWorldData(TagCompound tag) { }
        public virtual void PostUpdateEverything() { }
        public virtual void UpdateUI(GameTime gameTime) { }
        public virtual void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) { }
    }

    public abstract class ModPlayer
    {
        public delegate void ItemConsumedCallback(Item item, int index);
        public Mod Mod { get; internal set; } = null!;
        public Player Player { get; internal set; } = default;
        public virtual void OnEnterWorld() { }
        public virtual void UpdateAutopause() { }
        public virtual void PostUpdate() { }
        public virtual IEnumerable<Item> AddMaterialsForCrafting(out ItemConsumedCallback itemConsumedCallback)
        {
            itemConsumedCallback = null!;
            return Array.Empty<Item>();
        }
    }

    public abstract class ModTile
    {
        public int[] AdjTiles { get; set; } = Array.Empty<int>();
    }

    public static class TileLoader
    {
        public static ModTile? GetTile(int type) => null;
    }

    [Flags]
    public enum CommandType { Chat = 1, Server = 2, Console = 4, World = 8 }

    public interface CommandCaller
    {
        Player Player { get; }
        void Reply(string text, Color color = default);
    }

    public abstract class ModCommand
    {
        public abstract string Command { get; }
        public abstract CommandType Type { get; }
        public virtual string Usage => "/" + Command;
        public virtual string Description => "";
        public abstract void Action(CommandCaller caller, string input, string[] args);
    }

    public class ModTouchButton
    {
        public Action<Player>? OnPress { get; set; }
    }

    public static class TouchButtonLoader
    {
        public static ModTouchButton RegisterButton(Mod mod, string name) => new();
    }

    public static class ItemLoader
    {
        public static bool CanStack(Item destination, Item source) => true;
        public static void OnStack(Item destination, Item source, int numToTransfer) { }
    }
}

public readonly struct GUIBuilderAccToggles
{
    public readonly IntPtr Pointer;
    public bool IsNull => Pointer == IntPtr.Zero;
    public bool Enabled => false;
    public Microsoft.Xna.Framework.Vector2 toggleSize => default;
    public Microsoft.Xna.Framework.Rectangle GetRegion() => default;
}

public static class On_GUIBuilderAccToggles
{
    public delegate void orig_Draw(GUIBuilderAccToggles self);
    public delegate void hook_Draw(orig_Draw orig, GUIBuilderAccToggles self);
#pragma warning disable CS0067
    public static event hook_Draw? Draw;
#pragma warning restore CS0067
}
