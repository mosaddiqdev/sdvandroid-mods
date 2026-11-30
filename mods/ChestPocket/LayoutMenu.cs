using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>One thing which can be dragged around in the layout editor.</summary>
/// <param name="Area">Where it is now.</param>
/// <param name="Draw">Draw it there.</param>
/// <param name="MoveTo">Save a new top-left corner, as percentages of the screen.</param>
internal record Movable(string Label, Func<Rectangle> Area, Action<SpriteBatch, Rectangle> Draw, Action<int, int> MoveTo);

/// <summary>Drag the mod's buttons where you want them.</summary>
internal class LayoutMenu : IClickableMenu
{
    private readonly List<Movable> items;
    private readonly Action reset, save;
    private Movable? dragging;
    private Point grab;

    public LayoutMenu(List<Movable> items, Action reset, Action save)
    {
        this.items = items;
        this.reset = reset;
        this.save = save;
    }

    private static Rectangle Panel
    {
        get
        {
            Rectangle view = UiView.Rect;
            int width = Math.Min(560, view.Width - 16);
            return new Rectangle((view.Width - width) / 2, view.Height / 2 - 80, width, 160);
        }
    }

    private static Rectangle ResetArea => new(Panel.X + 24, Panel.Bottom - 88, Panel.Width / 2 - 36, 64);
    private static Rectangle DoneArea => new(Panel.Center.X + 12, Panel.Bottom - 88, Panel.Width / 2 - 36, 64);

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // the draggable things come first, so one left on top of the panel can still be moved away
        for (int i = this.items.Count - 1; i >= 0; i--)
        {
            Rectangle area = this.items[i].Area();
            if (area.Contains(x, y))
            {
                this.dragging = this.items[i];
                this.grab = new Point(x - area.X, y - area.Y);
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
        b.Draw(Game1.fadeToBlackRect, view, Color.Black * 0.5f);

        Rectangle panel = Panel;
        Ui.GameBox(b, panel);
        Center(b, "Drag the buttons where you want them", new Rectangle(panel.X, panel.Y + 16, panel.Width, 40));
        foreach (var (area, text) in new[] { (ResetArea, "Reset"), (DoneArea, "Done") })
        {
            Ui.GameBox(b, area);
            Center(b, text, area);
        }

        foreach (Movable item in this.items)
        {
            Rectangle area = item.Area();
            item.Draw(b, area);

            // a name under it (above it at the bottom of the screen), kept on screen
            Vector2 size = Game1.smallFont.MeasureString(item.Label);
            float left = Math.Clamp(area.Center.X - size.X / 2, 4, Math.Max(4, view.Width - size.X - 4));
            float top = area.Bottom + size.Y + 4 < view.Height ? area.Bottom + 2 : area.Y - size.Y - 2;
            b.DrawString(Game1.smallFont, item.Label, new Vector2(left + 2, top + 2), Color.Black);
            b.DrawString(Game1.smallFont, item.Label, new Vector2(left, top), Color.White);
        }
        this.drawMouse(b);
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
