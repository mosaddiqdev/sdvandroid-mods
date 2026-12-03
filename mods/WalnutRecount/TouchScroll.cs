using System;

namespace WalnutRecount;

/// <summary>Tells a tap apart from a drag, and turns dragging into whole rows of scrolling. Uses no game types.</summary>
internal class TouchScroll
{
    private const int Slop = 16;   // finger wobble which still counts as a tap

    private int startX, startY, lastY;

    public bool Active { get; private set; }
    public bool Dragged { get; private set; }
    public int StartX => this.startX;
    public int StartY => this.startY;

    public void Press(int x, int y)
    {
        this.startX = x;
        this.startY = this.lastY = y;
        this.Active = true;
        this.Dragged = false;
    }

    /// <summary>Get the rows to scroll for the finger's new position (positive shows later rows).</summary>
    public int Move(int x, int y, int rowHeight)
    {
        if (!this.Active)
            return 0;

        if (Math.Abs(x - this.startX) > Slop || Math.Abs(y - this.startY) > Slop)
            this.Dragged = true;
        if (!this.Dragged || rowHeight <= 0)
            return 0;

        int rows = (this.lastY - y) / rowHeight;   // dragging up moves forward
        this.lastY -= rows * rowHeight;
        return rows;
    }

    /// <summary>End the touch. Returns true if it was a tap.</summary>
    public bool Release()
    {
        bool tap = this.Active && !this.Dragged;
        this.Active = false;
        return tap;
    }

    public static int Clamp(int first, int count, int visible) => Math.Clamp(first, 0, Math.Max(0, count - visible));
}
