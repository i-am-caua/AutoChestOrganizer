using System;
using AutoChestOrganizerMod.Common.Core;
using AutoChestOrganizerMod.Common.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace AutoChestOrganizerMod.Common.UI;

/// <summary>
/// Compact 3-button organizer extension docked to Terraria Mobile's native Tools / Quick Stack menu.
/// </summary>
public class OrganizerBarState : UIState
{
    public const float PanelWidth = 186f;
    public const float PanelHeight = 90f;
    const float SidePadding = 6f;
    const float FullButtonWidth = 174f;
    const float HalfButtonWidth = 84f;
    const float PrimaryButtonHeight = 27f;
    const float SecondaryButtonHeight = 26f;
    const float ButtonGapX = 6f;
    const float HideButtonWidth = 58f;
    const float HideButtonHeight = 20f;

    OrganizerExtensionPanel panel = null!;
    Rectangle lastAnchor;
    int lastScreenW;
    int lastScreenH;
    bool hasAnchor;

    internal string TitleText { get; private set; } = "";
    internal string HideText { get; private set; } = "";
    internal string RoomText { get; private set; } = "";
    internal string DepositText { get; private set; } = "";
    internal string OrganizeText { get; private set; } = "";

    public override void OnInitialize()
    {
        panel = new OrganizerExtensionPanel();
        panel.SetPadding(0f);
        panel.Width.Set(PanelWidth, 0f);
        panel.Height.Set(PanelHeight, 0f);
        panel.BackgroundColor = new Color(24, 34, 66, 232);
        panel.BorderColor = new Color(118, 152, 220, 255);
        Append(panel);

        TitleText = AutoChestSystem.UIText("ExtensionTitle");
        var title = new UIText(TitleText, 0.68f)
        {
            IgnoresMouseInteraction = true
        };
        title.Left.Set(8f, 0f);
        title.Top.Set(6f, 0f);
        panel.Append(title);

        HideText = AutoChestSystem.UIText("BtnHide");
        var btnHide = new BarActionButton(
            HideText,
            HideButtonWidth,
            HideButtonHeight,
            new Color(132, 48, 58, 235),
            () => AutoChestSystem.Instance?.SetExtensionVisible(false, notify: true),
            textScale: 0.62f);
        btnHide.Left.Set(PanelWidth - SidePadding - HideButtonWidth, 0f);
        btnHide.Top.Set(4f, 0f);
        panel.Append(btnHide);

        RoomText = AutoChestSystem.UIText("BtnRoom");
        var btnRoom = new BarActionButton(
            RoomText,
            FullButtonWidth,
            PrimaryButtonHeight,
            new Color(138, 100, 38, 240),
            () =>
            {
                Player p = Main.LocalPlayer;
                if (!p.IsNull && p.active && !p.dead)
                    AutoChestSystem.Instance?.RunRoomAction(p, forceConsolidate: false);
            },
            textScale: 0.76f);
        btnRoom.Left.Set(SidePadding, 0f);
        btnRoom.Top.Set(28f, 0f);
        panel.Append(btnRoom);

        DepositText = AutoChestSystem.UIText("BtnDeposit");
        var btnDeposit = new BarActionButton(
            DepositText,
            HalfButtonWidth,
            SecondaryButtonHeight,
            new Color(44, 118, 148, 235),
            () =>
            {
                Player p = Main.LocalPlayer;
                if (!p.IsNull && p.active && !p.dead)
                    AutoChestSystem.Instance?.RunDepositAction(p, silent: false);
            },
            textScale: 0.72f);
        btnDeposit.Left.Set(SidePadding, 0f);
        btnDeposit.Top.Set(59f, 0f);
        panel.Append(btnDeposit);

        OrganizeText = AutoChestSystem.UIText("BtnOrganize");
        var btnOrganize = new BarActionButton(
            OrganizeText,
            HalfButtonWidth,
            SecondaryButtonHeight,
            new Color(52, 92, 168, 235),
            () =>
            {
                Player p = Main.LocalPlayer;
                if (p.IsNull || !p.active || p.dead)
                    return;
                if (p.chest != -1)
                    AutoChestSystem.Instance?.RunOpenContainerAction(p);
                else
                    AutoChestSystem.Instance?.RunInventoryAction(p);
            },
            textScale: 0.72f);
        btnOrganize.Left.Set(SidePadding + HalfButtonWidth + ButtonGapX, 0f);
        btnOrganize.Top.Set(59f, 0f);
        panel.Append(btnOrganize);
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
            // Audio feedback is handled safely inside each action via AutoChestSystem.PlayCue.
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
