using System;
using System.Collections.Generic;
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
        const int Height = 44, Gap = 8, Inset = 20;
        var widths = new List<int>();
        int total = 0;
        foreach (BarItem item in items)
        {
            int w = Math.Max(item.Tap == null ? 0 : 56, Ui.TextWidth(item.Label) + (item.Tap == null ? 24 : 44));
            widths.Add(w);
            total += w + Gap;
        }
        total -= Gap;

        Rectangle view = UiView.Rect;
        int room = view.Width - 32 - Inset * 2;
        if (total > room)
        {
            widths[0] -= total - room;   // only the first item can be long (the status); it is shortened to fit
            total = room;
        }
        var pill = new Rectangle((centerX ?? view.Width / 2) - total / 2 - Inset, y, total + Inset * 2, Height + Inset * 2);
        this.Area = pill;
        Ui.Panel(b, pill);

        int x = pill.X + Inset;
        for (int i = 0; i < items.Count; i++)
        {
            var rect = new Rectangle(x, y + Inset, widths[i], Height);
            BarItem item = items[i];
            if (item.Tap == null)
                Ui.Text(b, rect, item.Label, Theme.Text, center: true, scale: 0.95f);
            else
            {
                Ui.Button(b, rect, item.Label, primary: item.On);
                this.hits.Add((rect, item.Tap));
            }
            x += widths[i] + Gap;
        }
        return pill.Bottom;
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
