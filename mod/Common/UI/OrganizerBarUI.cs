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
/// Compact draggable toolbar shown on mobile while the inventory is open.
/// </summary>
public class OrganizerBarState : UIState
{
    const float BarWidth = 318f;
    const float BarHeight = 46f;
    const float ButtonWidth = 94f;
    const float ButtonHeight = 32f;
    const float ButtonGap = 6f;
    const float SidePadding = 6f;

    DraggableBarPanel bar = null!;
    BarActionButton btnOrganize = null!;
    BarActionButton btnDeposit = null!;
    BarActionButton btnRoom = null!;
    FloatingBarPosition? appliedAnchor;
    int lastScreenW;
    int lastScreenH;

    public override void OnInitialize()
    {
        bar = new DraggableBarPanel();
        bar.SetPadding(0f);
        bar.Width.Set(BarWidth, 0f);
        bar.Height.Set(BarHeight, 0f);
        bar.BackgroundColor = new Color(28, 40, 74, 224);
        bar.BorderColor = new Color(118, 152, 220, 255);
        Append(bar);

        float x = SidePadding + 8f; // Small grip margin on the left for easy dragging.
        float y = (BarHeight - ButtonHeight) * 0.5f;

        btnOrganize = new BarActionButton(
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
            });
        btnOrganize.Left.Set(x, 0f);
        btnOrganize.Top.Set(y, 0f);
        bar.Append(btnOrganize);

        x += ButtonWidth + ButtonGap;
        btnDeposit = new BarActionButton(
            AutoChestSystem.UIText("BtnDeposit"),
            ButtonWidth,
            ButtonHeight,
            new Color(44, 118, 148, 235),
            () => AutoChestSystem.Instance?.RunDepositAction(Main.LocalPlayer, silent: false));
        btnDeposit.Left.Set(x, 0f);
        btnDeposit.Top.Set(y, 0f);
        bar.Append(btnDeposit);

        x += ButtonWidth + ButtonGap;
        btnRoom = new BarActionButton(
            AutoChestSystem.UIText("BtnRoom"),
            ButtonWidth,
            ButtonHeight,
            new Color(122, 92, 42, 235),
            () => AutoChestSystem.Instance?.RunRoomAction(Main.LocalPlayer, forceConsolidate: false));
        btnRoom.Left.Set(x, 0f);
        btnRoom.Top.Set(y, 0f);
        bar.Append(btnRoom);

        ApplyAnchor(AutoChestConfig.Instance?.FloatingBarPosition ?? FloatingBarPosition.TopCenter);
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);

        FloatingBarPosition anchor = AutoChestConfig.Instance?.FloatingBarPosition ?? FloatingBarPosition.TopCenter;
        if (appliedAnchor != anchor || (!bar.UserMoved && (lastScreenW != Main.screenWidth || lastScreenH != Main.screenHeight)))
        {
            bar.UserMoved = false;
            ApplyAnchor(anchor);
        }
        else if (lastScreenW != Main.screenWidth || lastScreenH != Main.screenHeight)
        {
            lastScreenW = Main.screenWidth;
            lastScreenH = Main.screenHeight;
            bar.ClampToScreen();
        }
    }

    void ApplyAnchor(FloatingBarPosition anchor)
    {
        appliedAnchor = anchor;
        lastScreenW = Main.screenWidth;
        lastScreenH = Main.screenHeight;

        float sw = Math.Max(BarWidth + 20f, Main.screenWidth);
        float sh = Math.Max(BarHeight + 20f, Main.screenHeight);

        float left;
        float top;
        switch (anchor)
        {
            case FloatingBarPosition.TopRight:
                left = sw - BarWidth - 18f;
                top = 74f;
                break;
            case FloatingBarPosition.BottomCenter:
                left = (sw - BarWidth) * 0.5f;
                top = sh - BarHeight - 28f;
                break;
            case FloatingBarPosition.BottomLeft:
                left = 18f;
                top = sh - BarHeight - 28f;
                break;
            case FloatingBarPosition.TopCenter:
            default:
                left = (sw - BarWidth) * 0.5f;
                top = 18f;
                break;
        }

        bar.HAlign = 0f;
        bar.VAlign = 0f;
        bar.Left.Set(Math.Clamp(left, 4f, sw - BarWidth - 4f), 0f);
        bar.Top.Set(Math.Clamp(top, 4f, sh - BarHeight - 4f), 0f);
        bar.Recalculate();
    }
}

public class DraggableBarPanel : UIPanel
{
    const float DragThresholdSq = 64f; // 8px drag threshold so normal taps don't drag.

    public bool UserMoved;
    Vector2? dragStartMouse;
    Vector2 dragOffset;
    bool dragging;

    public override void LeftMouseDown(UIMouseEvent evt)
    {
        base.LeftMouseDown(evt);
        if (evt.Target != this)
            return;

        CalculatedStyle d = GetDimensions();
        dragStartMouse = evt.MousePosition;
        dragOffset = new Vector2(evt.MousePosition.X - d.X, evt.MousePosition.Y - d.Y);
        dragging = false;
    }

    public override void LeftMouseUp(UIMouseEvent evt)
    {
        base.LeftMouseUp(evt);
        dragStartMouse = null;
        dragging = false;
    }

    public void ClampToScreen()
    {
        CalculatedStyle d = GetDimensions();
        float maxW = Math.Max(0f, Main.screenWidth - d.Width - 4f);
        float maxH = Math.Max(0f, Main.screenHeight - d.Height - 4f);
        Left.Set(Math.Clamp(d.X, 4f, Math.Max(4f, maxW)), 0f);
        Top.Set(Math.Clamp(d.Y, 4f, Math.Max(4f, maxH)), 0f);
        Recalculate();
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

        if (dragStartMouse is not Vector2 start)
            return;

        if (!Main.mouseLeft)
        {
            dragStartMouse = null;
            dragging = false;
            return;
        }

        float dx = Main.mouseX - start.X;
        float dy = Main.mouseY - start.Y;
        if (!dragging && dx * dx + dy * dy > DragThresholdSq)
            dragging = true;

        if (dragging)
        {
            UserMoved = true;
            MoveTo(Main.mouseX - dragOffset.X, Main.mouseY - dragOffset.Y);
        }
    }

    void MoveTo(float x, float y)
    {
        CalculatedStyle d = GetDimensions();
        float maxW = Math.Max(4f, Main.screenWidth - d.Width - 4f);
        float maxH = Math.Max(4f, Main.screenHeight - d.Height - 4f);
        HAlign = 0f;
        VAlign = 0f;
        Left.Set(Math.Clamp(x, 4f, maxW), 0f);
        Top.Set(Math.Clamp(y, 4f, maxH), 0f);
        Recalculate();
    }
}

public class BarActionButton : UIPanel
{
    static readonly Color HoverBorder = new(255, 228, 120, 255);
    static readonly Color NormalBorder = new(18, 22, 36, 255);

    readonly Color baseBackground;

    public BarActionButton(string text, float width, float height, Color backgroundColor, Action onClick)
    {
        baseBackground = backgroundColor;
        SetPadding(0f);
        Width.Set(width, 0f);
        Height.Set(height, 0f);
        BackgroundColor = backgroundColor;
        BorderColor = NormalBorder;

        var label = new UIText(text, 0.78f)
        {
            HAlign = 0.5f,
            VAlign = 0.5f,
            IgnoresMouseInteraction = true
        };
        Append(label);

        OnLeftClick += (_, _) =>
        {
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
