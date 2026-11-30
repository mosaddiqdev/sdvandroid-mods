using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace EasyTouch;

/// <summary>The decisions which don't need the game: amounts, double taps and where things go.</summary>
internal static class Logic
{
    /// <summary>An amount after a +/- button, kept between 1 and the most possible.</summary>
    public static int Step(int amount, int delta, int max) => Math.Clamp(amount + delta, 1, Math.Max(1, max));

    public static int Half(int stack) => Math.Max(1, (stack + 1) / 2);

    /// <summary>The game's "held stack" value: -1 means the whole stack.</summary>
    public static int Held(int amount, int stack) => amount >= stack ? -1 : Math.Max(1, amount);

    public static int Amount(int held, int stack) => held < 0 || held > stack ? stack : held;

    /// <summary>Where the game's quantity slider sits for an amount. The game reads it back as 1 + value * max / 100.</summary>
    public static int SliderValue(int amount, int max) =>
        max <= 1 ? 0 : Math.Clamp((int)Math.Ceiling((amount - 1) * 100.0 / max), 0, 100);

    /// <summary>
    /// The amount the split panel shows: what the game holds if it holds a part, else the whole stack only once
    /// the player asked for all of it, else 1.
    /// </summary>
    public static int Shown(int held, int stack, bool whole) =>
        held >= 1 && held <= stack ? held : whole ? stack : 1;

    /// <summary>Like <see cref="Step"/>, but +5 from 1 gives 5 rather than 6.</summary>
    public static int SplitStep(int amount, int delta, int stack) =>
        amount == 1 && delta == 5 ? Step(delta, 0, stack) : Step(amount, delta, stack);

    /// <summary>
    /// A free square in a column of the game's buttons: the first gap from the top which fits between <paramref name="from"/>
    /// and <paramref name="to"/> without covering any of them.
    /// </summary>
    public static Rectangle? ColumnSpot(int centerX, int from, int to, IEnumerable<Rectangle> taken, int most = 80, int least = 48)
    {
        const int pad = 4;
        var column = new List<Rectangle>();
        foreach (Rectangle r in taken)
        {
            if (r.Right > centerX - most / 2 && r.X < centerX + most / 2 && r.Bottom > from && r.Y < to)
                column.Add(r);
        }
        column.Sort((a, b) => a.Y.CompareTo(b.Y));

        int top = from;
        for (int i = 0; i <= column.Count; i++)
        {
            int bottom = i < column.Count ? Math.Min(column[i].Y, to) : to;
            int size = Math.Min(most, bottom - top - pad * 2);
            if (size >= least)
                return new Rectangle(centerX - size / 2, top + pad, size, size);
            if (i < column.Count)
                top = Math.Max(top, column[i].Bottom);
        }
        return null;
    }

    /// <summary>The toolbar slot size which lets 12 fit in a length, never bigger than the player's own size.</summary>
    public static int ToolbarSlot(int own, int length) => Math.Max(32, Math.Min(own, length / 12));

    /// <summary>The next zoom level, in the game's range.</summary>
    public static float Zoom(float now, bool closer, float least) =>
        (float)Math.Round(Math.Clamp(closer ? now * 1.1f : now / 1.1f, Math.Max(0.25f, least), 4f), 2);

    /// <summary>A row of equal buttons centred on a point, kept on screen.</summary>
    public static Rectangle[] Row(Rectangle view, int count, int centerX, int y, int width = 96, int height = 72, int gap = 6)
    {
        if (count <= 0)
            return Array.Empty<Rectangle>();

        width = Math.Min(width, (view.Width - 16 - gap * (count - 1)) / count);
        int total = width * count + gap * (count - 1);
        int x = Math.Clamp(centerX - total / 2, 8, Math.Max(8, view.Width - total - 8));
        y = Math.Clamp(y, 8, Math.Max(8, view.Height - height - 8));

        var row = new Rectangle[count];
        for (int i = 0; i < count; i++)
            row[i] = new Rectangle(x + i * (width + gap), y, width, height);
        return row;
    }

    /// <summary>Whether the item bar goes at the bottom. "Auto" keeps it away from the chosen slot.</summary>
    public static bool BarAtBottom(string position, int slotY, int screenHeight) => position switch
    {
        "Top" => false,
        "Bottom" => true,
        _ => slotY < screenHeight / 2
    };
}

/// <summary>Spots a second tap on the same thing soon after the first.</summary>
internal class DoubleTap
{
    private object? target;
    private int slot;
    private long time;

    public bool Tap(object target, int slot, long now, int window)
    {
        bool isSecond = ReferenceEquals(this.target, target) && this.slot == slot && now - this.time <= window;
        this.target = isSecond ? null : target;   // a third tap starts again
        this.slot = slot;
        this.time = now;
        return isSecond;
    }

    public void Reset() => this.target = null;
}
