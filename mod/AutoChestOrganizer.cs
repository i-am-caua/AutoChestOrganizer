using AutoChestOrganizerMod.Common.Configs;
using Terraria.ModLoader;

namespace AutoChestOrganizerMod;

/// <summary>
/// Root mod class for Auto Chest Organizer (Bunny Loader Format 3 / C# .NET 10).
/// </summary>
public class AutoChestOrganizer : Mod
{
    public static AutoChestOrganizer Instance = null!;

    public override void Load()
    {
        Instance = this;
        Logger.Info("Auto Chest Organizer loaded.");
    }

    public override void Unload()
    {
        AutoChestConfig.Instance = null!;
        Instance = null!;
    }
}
