using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>One of the mod's buttons, as the layout editor sees it.</summary>
/// <param name="Area">Where it is now.</param>
/// <param name="MoveTo">Save a new top-left corner, as percentages of the screen.</param>
internal record Movable(
    string Label,
    Func<Rectangle> Area,
    Action<SpriteBatch, Rectangle> Draw,
    Action<int, int> MoveTo,
    Func<int> Size,
    Action<int> SetSize,
    Func<int> Opacity,
    Action<int> SetOpacity);

/// <summary>Arrange the mod's buttons over the normal game screen: drag to move, tap to pick one and resize or fade it.</summary>
internal class LayoutMenu : IClickableMenu
{
    private const int MinSize = 60, MaxSize = 180, MinOpacity = 20, MaxOpacity = 100, Step = 10;
    private const int RowHeight = 64;

    private readonly List<Movable> items;
    private readonly Action reset, save;
    private Movable? selected, dragging;
    private Point grab;

    public LayoutMenu(List<Movable> items, Action reset, Action save)
    {
        this.items = items;
        this.reset = reset;
        this.save = save;
        this.selected = items[items.Count - 1];
    }

    private static Rectangle Panel
    {
        get
        {
            Rectangle view = UiView.Rect;
            int width = Math.Min(560, view.Width - 16);
            return new Rectangle((view.Width - width) / 2, Math.Max(0, (view.Height - 320) / 2), width, 320);
        }
    }

    private static Rectangle Row(int index) => new(Panel.X + 24, Panel.Y + 64 + index * (RowHeight + 12), Panel.Width - 48, RowHeight);
    private static Rectangle Minus(int row) => new(Row(row).Right - 232, Row(row).Y, RowHeight, RowHeight);
    private static Rectangle Plus(int row) => new(Row(row).Right - RowHeight, Row(row).Y, RowHeight, RowHeight);
    private static Rectangle ResetArea => new(Row(2).X, Row(2).Y + 4, Row(2).Width / 2 - 8, RowHeight);
    private static Rectangle DoneArea => new(Row(2).Center.X + 8, Row(2).Y + 4, Row(2).Width / 2 - 8, RowHeight);

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // the buttons come first, so one left on top of the panel can still be moved away
        for (int i = this.items.Count - 1; i >= 0; i--)
        {
            Rectangle area = this.items[i].Area();
            if (area.Contains(x, y))
            {
                this.selected = this.dragging = this.items[i];
                this.grab = new Point(x - area.X, y - area.Y);
                Game1.playSound("smallSelect");
                return;
            }
        }

        if (this.selected is Movable item)
        {
            if (Minus(0).Contains(x, y) || Plus(0).Contains(x, y))
            {
                item.SetSize(Math.Clamp(item.Size() + (Plus(0).Contains(x, y) ? Step : -Step), MinSize, MaxSize));
                Game1.playSound("smallSelect");
                return;
            }
            if (Minus(1).Contains(x, y) || Plus(1).Contains(x, y))
            {
                item.SetOpacity(Math.Clamp(item.Opacity() + (Plus(1).Contains(x, y) ? Step : -Step), MinOpacity, MaxOpacity));
                Game1.playSound("smallSelect");
                return;
            }
        }

        if (ResetArea.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            this.reset();
        }
        else if (DoneArea.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu(false);
        }
    }

    public override void leftClickHeld(int x, int y)
    {
        if (this.dragging == null)
            return;

        Rectangle view = UiView.Rect, area = this.dragging.Area();
        this.dragging.MoveTo(
            Percent(x - this.grab.X, view.Width, area.Width),
            Percent(y - this.grab.Y, view.Height, area.Height));
    }

    public override void releaseLeftClick(int x, int y) => this.dragging = null;

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    protected override void cleanupBeforeExit()
    {
        this.save();
        base.cleanupBeforeExit();
    }

    public override void draw(SpriteBatch b)
    {
        Rectangle view = UiView.Rect;
        b.Draw(Game1.fadeToBlackRect, view, Color.Black * 0.15f);   // light, so the rest of the screen stays readable

        Rectangle panel = Panel;
        Ui.GameBox(b, panel);
        Center(b, this.selected?.Label ?? "", new Rectangle(panel.X, panel.Y + 16, panel.Width, 40));
        if (this.selected is Movable item)
        {
            this.DrawStepper(b, 0, "Size", item.Size());
            this.DrawStepper(b, 1, "Opacity", item.Opacity());
        }
        foreach (var (area, text) in new[] { (ResetArea, "Reset"), (DoneArea, "Done") })
        {
            Ui.GameBox(b, area);
            Center(b, text, area);
        }

        foreach (Movable button in this.items)
        {
            Rectangle area = button.Area();
            if (button == this.selected)
                b.Draw(Game1.staminaRect, new Rectangle(area.X - 6, area.Y - 6, area.Width + 12, area.Height + 12), Color.White * 0.6f);
            button.Draw(b, area);

            // its name under it (above it at the bottom of the screen), kept on screen
            Vector2 size = Game1.smallFont.MeasureString(button.Label);
            float left = Math.Clamp(area.Center.X - size.X / 2, 4, Math.Max(4, view.Width - size.X - 4));
            float top = area.Bottom + size.Y + 8 < view.Height ? area.Bottom + 8 : area.Y - size.Y - 8;
            b.DrawString(Game1.smallFont, button.Label, new Vector2(left + 2, top + 2), Color.Black);
            b.DrawString(Game1.smallFont, button.Label, new Vector2(left, top), Color.White);
        }
        this.drawMouse(b);
    }

    private void DrawStepper(SpriteBatch b, int row, string name, int value)
    {
        Rectangle area = Row(row);
        Vector2 size = Game1.smallFont.MeasureString(name);
        b.DrawString(Game1.smallFont, name, new Vector2(area.X + 8, (int)(area.Center.Y - size.Y / 2)), Game1.textColor);
        Ui.GameBox(b, Minus(row));
        Center(b, "-", Minus(row));
        Center(b, $"{value}%", new Rectangle(Minus(row).Right, area.Y, Plus(row).X - Minus(row).Right, area.Height));
        Ui.GameBox(b, Plus(row));
        Center(b, "+", Plus(row));
    }

    private static void Center(SpriteBatch b, string text, Rectangle area)
    {
        Vector2 size = Game1.smallFont.MeasureString(text);
        b.DrawString(Game1.smallFont, text, new Vector2((int)(area.Center.X - size.X / 2), (int)(area.Center.Y - size.Y / 2)), Game1.textColor);
    }

    /// <summary>A screen position as the percentage which is saved.</summary>
    private static int Percent(int position, int screen, int size) =>
        screen <= 0 ? 0 : (int)Math.Round(Math.Clamp(position, 0, Math.Max(0, screen - size)) * 100.0 / screen);
}
