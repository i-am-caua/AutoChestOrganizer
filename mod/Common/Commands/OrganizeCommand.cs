using System;
using AutoChestOrganizerMod.Common.Core;
using AutoChestOrganizerMod.Common.Systems;
using Microsoft.Xna.Framework.Graphics;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AutoChestOrganizerMod.Common.Commands;

public class OrganizeCommand : ModCommand
{
    public override string Command => "org";

    public override CommandType Type => CommandType.Chat;

    public override string Usage => Language.GetTextValue("Mods.AutoChestOrganizer.Commands.OrganizeCommand.Usage");

    public override string Description => Language.GetTextValue("Mods.AutoChestOrganizer.Commands.OrganizeCommand.Description");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        AutoChestSystem? system = AutoChestSystem.Instance;
        if (system == null)
            return;

        string[] safeArgs = args ?? Array.Empty<string>();
        string sub = safeArgs.Length > 0 ? ChestNameParser.Normalize(safeArgs[0]) : "sala";
        switch (sub)
        {
            case "sala":
            case "room":
            case "all":
            case "todos":
                system.RunRoomAction(caller.Player, forceConsolidate: false);
                break;

            case "bau":
            case "chest":
            case "open":
            case "aberto":
                system.RunOpenContainerAction(caller.Player);
                break;

            case "mochila":
            case "inv":
            case "inventory":
            case "inventario":
                system.RunInventoryAction(caller.Player);
                break;

            case "depositar":
            case "deposit":
            case "dep":
            case "smart":
                system.RunDepositAction(caller.Player, silent: false);
                break;

            case "consolidar":
            case "consolidate":
            case "merge":
            case "juntar":
                system.RunRoomAction(caller.Player, forceConsolidate: true);
                break;

            case "nomear":
            case "name":
            case "rename":
            case "renomear":
                string flag = safeArgs.Length > 1 ? ChestNameParser.Normalize(safeArgs[1]) : "";
                bool forceRename = flag is "forcar" or "force" or "all" or "todos";
                system.RunNameNearbyAction(caller.Player, forceRename);
                break;

            case "menu":
            case "barra":
            case "ui":
            case "painel":
            case "panel":
            case "extensao":
                string modeArg = safeArgs.Length > 1 ? ChestNameParser.Normalize(safeArgs[1]) : "";
                bool? explicitState = modeArg switch
                {
                    "mostrar" or "show" or "on" or "ativar" => true,
                    "ocultar" or "hide" or "off" or "desativar" => false,
                    _ => null
                };
                system.ToggleExtensionVisible(explicitState);
                break;

            case "ocultar":
            case "hide":
                system.SetExtensionVisible(false, notify: true);
                break;

            case "mostrar":
            case "show":
                system.SetExtensionVisible(true, notify: true);
                break;

            case "buscar":
            case "find":
            case "search":
            case "procurar":
            case "achar":
            case "onde":
                string query = safeArgs.Length > 1 ? string.Join(" ", safeArgs, 1, safeArgs.Length - 1).Trim() : "";
                if (query.Length == 0)
                    caller.Reply(AutoChestSystem.Text("SearchUsage"), new Color(255, 210, 120));
                else
                    system.RunSearchAction(caller.Player, query);
                break;

            case "tags":
            case "tag":
            case "nomes":
                bool pt = ChestOrganizerService.IsPortugueseCulture();
                caller.Reply(AutoChestSystem.Text("TagsHeader"), new Color(255, 226, 128));
                caller.Reply(ChestNameParser.SupportedTagsSummary(pt), new Color(210, 232, 255));
                caller.Reply(AutoChestSystem.Text("TagsIgnore"), new Color(180, 225, 180));
                break;

            case "ajuda":
            case "help":
            default:
                caller.Reply(AutoChestSystem.Text("HelpHeader"), new Color(255, 226, 128));
                caller.Reply(AutoChestSystem.Text("HelpLines"), new Color(220, 232, 255));
                break;
        }
    }
}
