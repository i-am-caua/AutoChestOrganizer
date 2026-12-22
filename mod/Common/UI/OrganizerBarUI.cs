using System;
using AutoChestOrganizerMod.Common.Configs;
using AutoChestOrganizerMod.Common.Core;
using AutoChestOrganizerMod.Common.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.UI;

namespace AutoChestOrganizerMod.Common.UI;

/// <summary>
/// Compact organizer extension docked to Terraria Mobile's native Tools / Quick Stack menu.
/// </summary>
public class OrganizerBarState : UIState
{
    public const float PanelWidth = 186f;
    public const float PanelHeight = 92f;
    const float SidePadding = 6f;
    const float ButtonWidth = 84f;
    const float ButtonHeight = 27f;
    const float ButtonGapX = 6f;
    const float ButtonGapY = 4f;
    const float HideButtonWidth = 58f;
    const float HideButtonHeight = 20f;

    OrganizerExtensionPanel panel = null!;
    Rectangle lastAnchor;
    int lastScreenW;
    int lastScreenH;
    bool hasAnchor;

    public override void OnInitialize()
    {
        panel = new OrganizerExtensionPanel();
        panel.SetPadding(0f);
        panel.Width.Set(PanelWidth, 0f);
        panel.Height.Set(PanelHeight, 0f);
        panel.BackgroundColor = new Color(24, 34, 66, 232);
        panel.BorderColor = new Color(118, 152, 220, 255);
        Append(panel);

        var title = new UIText(AutoChestSystem.UIText("ExtensionTitle"), 0.68f)
        {
            IgnoresMouseInteraction = true
        };
        title.Left.Set(8f, 0f);
        title.Top.Set(6f, 0f);
        panel.Append(title);

        var btnHide = new BarActionButton(
            AutoChestSystem.UIText("BtnHide"),
            HideButtonWidth,
            HideButtonHeight,
            new Color(132, 48, 58, 235),
            () => AutoChestSystem.Instance?.SetExtensionVisible(false, notify: true),
            textScale: 0.62f);
        btnHide.Left.Set(PanelWidth - SidePadding - HideButtonWidth, 0f);
        btnHide.Top.Set(4f, 0f);
        panel.Append(btnHide);

        float col1X = SidePadding;
        float col2X = SidePadding + ButtonWidth + ButtonGapX;
        float row1Y = 30f;
        float row2Y = row1Y + ButtonHeight + ButtonGapY;

        var btnOrganize = new BarActionButton(
            AutoChestSystem.UIText("BtnOrganize"),
            ButtonWidth,
            ButtonHeight,
            new Color(52, 92, 168, 235),
            () =>
            {
                Player p = Main.LocalPlayer;
                if (p.chest != -1)
                    AutoChestSystem.Instance?.RunOpenContainerAction(p);
                else
                    AutoChestSystem.Instance?.RunInventoryAction(p);
            },
            textScale: 0.72f);
        btnOrganize.Left.Set(col1X, 0f);
        btnOrganize.Top.Set(row1Y, 0f);
        panel.Append(btnOrganize);

        var btnDeposit = new BarActionButton(
            AutoChestSystem.UIText("BtnDeposit"),
            ButtonWidth,
            ButtonHeight,
            new Color(44, 118, 148, 235),
            () => AutoChestSystem.Instance?.RunDepositAction(Main.LocalPlayer, silent: false),
            textScale: 0.72f);
        btnDeposit.Left.Set(col2X, 0f);
        btnDeposit.Top.Set(row1Y, 0f);
        panel.Append(btnDeposit);

        var btnRoom = new BarActionButton(
            AutoChestSystem.UIText("BtnRoom"),
            ButtonWidth,
            ButtonHeight,
            new Color(122, 92, 42, 235),
            () => AutoChestSystem.Instance?.RunRoomAction(Main.LocalPlayer, forceConsolidate: false),
            textScale: 0.72f);
        btnRoom.Left.Set(col1X, 0f);
        btnRoom.Top.Set(row2Y, 0f);
        panel.Append(btnRoom);

        var btnName = new BarActionButton(
            AutoChestSystem.UIText("BtnName"),
            ButtonWidth,
            ButtonHeight,
            new Color(66, 114, 72, 235),
            () => AutoChestSystem.Instance?.RunNameNearbyAction(Main.LocalPlayer, force: false),
            textScale: 0.72f);
        btnName.Left.Set(col2X, 0f);
        btnName.Top.Set(row2Y, 0f);
        panel.Append(btnName);
    }

    public void SyncAnchor(Rectangle toolsRegion)
    {
        if (panel == null)
            return;

        if (hasAnchor &&
            lastAnchor.X == toolsRegion.X &&
            lastAnchor.Y == toolsRegion.Y &&
            lastAnchor.Width == toolsRegion.Width &&
            lastAnchor.Height == toolsRegion.Height &&
            lastScreenW == Main.screenWidth &&
            lastScreenH == Main.screenHeight)
        {
            return;
        }

        hasAnchor = true;
        lastAnchor = toolsRegion;
        lastScreenW = Main.screenWidth;
        lastScreenH = Main.screenHeight;

        var (x, y) = ToolsDockLayout.ComputeAnchor(
            toolsRegion.X,
            toolsRegion.Y,
            toolsRegion.Width,
            toolsRegion.Height,
            PanelWidth,
            PanelHeight,
            Main.screenWidth,
            Main.screenHeight);

        panel.HAlign = 0f;
        panel.VAlign = 0f;
        panel.Left.Set(x, 0f);
        panel.Top.Set(y, 0f);
        panel.Recalculate();
    }

    public bool ContainsScreenPoint(int x, int y)
    {
        return panel != null && panel.ContainsPoint(new Vector2(x, y));
    }
}

public class OrganizerExtensionPanel : UIPanel
{
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (ContainsPoint(Main.MouseScreen))
        {
            Player localPlayer = Main.LocalPlayer;
            if (!localPlayer.IsNull)
                localPlayer.mouseInterface = true;
        }
    }
}

public class BarActionButton : UIPanel
{
    static readonly Color HoverBorder = new(255, 228, 120, 255);
    static readonly Color NormalBorder = new(18, 22, 36, 255);

    readonly Color baseBackground;

    public BarActionButton(
        string text,
        float width,
        float height,
        Color backgroundColor,
        Action onClick,
        float textScale = 0.72f)
    {
        baseBackground = backgroundColor;
        SetPadding(0f);
        Width.Set(width, 0f);
        Height.Set(height, 0f);
        BackgroundColor = backgroundColor;
        BorderColor = NormalBorder;

        var label = new UIText(text, textScale)
        {
            HAlign = 0.5f,
            VAlign = 0.5f,
            IgnoresMouseInteraction = true
        };
        Append(label);

        OnLeftClick += (_, _) =>
        {
            AutoChestSystem.Instance?.ClearTouchHold();
            AutoChestConfig cfg = AutoChestConfig.Instance;
            if (cfg == null || cfg.PlaySounds)
                SoundEngine.PlaySound(SoundID.MenuTick, -1, -1, 1, 0.8f, 0f);
            onClick();
        };
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (ContainsPoint(Main.MouseScreen))
        {
            Player localPlayer = Main.LocalPlayer;
            if (!localPlayer.IsNull)
                localPlayer.mouseInterface = true;
        }

        BorderColor = IsMouseHovering ? HoverBorder : NormalBorder;
        BackgroundColor = IsMouseHovering ? baseBackground * 1.15f : baseBackground;
    }
}
