using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AutoMiner;

internal record BarItem(string Label, Action? Tap, bool On = false);

/// <summary>A row of buttons at the top of the game screen, with taps checked against where they were drawn.</summary>
internal class Bar
{
    private readonly List<(Rectangle Rect, Action Tap)> hits = new();

    public Rectangle Area { get; private set; }

    public void Clear()
    {
        this.hits.Clear();
        this.Area = Rectangle.Empty;
    }

    /// <summary>Draw the items centred, starting at a height. Items with no action are plain text. Returns the bottom.</summary>
    public int Draw(SpriteBatch b, int y, IList<BarItem> items, int? centerX = null)
    {
        this.hits.Clear();
        // just the text: white with a dark edge, like the game's own on-screen messages. No box.
        string text = string.Join("   ", items.Select(i => i.Label));
        Rectangle view = UiView.Rect;
        float scale = 1f;
        float width = Game1.smallFont.MeasureString(text).X;
        float room = view.Width - 48;
        if (width > room)
            scale = room / width;
        Vector2 size = Game1.smallFont.MeasureString(text) * scale;
        var at = new Vector2((centerX ?? view.Width / 2) - size.X / 2, y + 4);
        this.Area = new Rectangle((int)at.X - 8, (int)at.Y - 4, (int)size.X + 16, (int)size.Y + 8);
        foreach (Vector2 d in new[] { new Vector2(-2, 0), new Vector2(2, 0), new Vector2(0, -2), new Vector2(0, 2), new Vector2(2, 2) })
            b.DrawString(Game1.smallFont, text, at + d, Color.Black * 0.85f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, at, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        return this.Area.Bottom;
    }

    public bool Tap(Point point)
    {
        foreach (var (rect, tap) in this.hits)
        {
            if (rect.Contains(point))
            {
                tap();
                return true;
            }
        }
        return this.Area.Contains(point);
    }
}
