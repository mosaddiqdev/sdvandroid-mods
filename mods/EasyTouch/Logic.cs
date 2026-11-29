using System;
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
