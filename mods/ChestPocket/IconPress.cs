using System;

namespace ChestPocket;

internal enum PressResult { None, Waiting, Tap, StartMove, Moving, Drop }

/// <summary>A finger on a screen icon: a quick touch is a tap; holding it or dragging it moves it. Uses no game types.</summary>
internal class IconPress
{
    private const int HoldTicks = 30;   // half a second
    private const int Slop = 24;        // finger wobble which still counts as a tap

    private int startX, startY, ticks;

    public bool Active { get; private set; }
    public bool Moving { get; private set; }

    public void Press(int x, int y)
    {
        this.startX = x;
        this.startY = y;
        this.ticks = 0;
        this.Active = true;
        this.Moving = false;
    }

    public PressResult Update(bool down, int x, int y)
    {
        if (!this.Active)
            return PressResult.None;

        if (!down)
        {
            bool moved = this.Moving;
            this.Cancel();
            return moved ? PressResult.Drop : PressResult.Tap;
        }

        if (this.Moving)
            return PressResult.Moving;

        if (++this.ticks < HoldTicks && Math.Abs(x - this.startX) <= Slop && Math.Abs(y - this.startY) <= Slop)
            return PressResult.Waiting;

        this.Moving = true;
        return PressResult.StartMove;
    }

    public void Cancel() => this.Active = this.Moving = false;

    /// <summary>A screen position as the percentage which is saved.</summary>
    public static int Percent(int position, int screen, int size) =>
        screen <= 0 ? 0 : (int)Math.Round(Math.Clamp(position, 0, Math.Max(0, screen - size)) * 100.0 / screen);
}
