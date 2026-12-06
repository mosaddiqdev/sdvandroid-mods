using System;

namespace FarmBlueprints;

/// <summary>Tells a tap apart from a drag, and turns dragging into whole rows of scrolling. Uses no game types.</summary>
internal class TouchScroll
{
    private const int Slop = 16;   // finger wobble which still counts as a tap

    private int startX, startY, lastY, sinceMove;
    private float speed;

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
        this.speed = 0;
        this.sinceMove = 0;
    }

    /// <summary>Call once a tick so a finger that stopped moving doesn't fling.</summary>
    public void Tick() => this.sinceMove++;

    /// <summary>Get the pixels to scroll for the finger's new position (positive shows later rows), following the finger exactly.</summary>
    public float Drag(int x, int y)
    {
        if (!this.Active)
            return 0;

        if (!this.Dragged)
        {
            if (Math.Abs(x - this.startX) <= Slop && Math.Abs(y - this.startY) <= Slop)
                return 0;
            this.Dragged = true;
            this.lastY = y;   // start from here, so the list doesn't jump by the wobble
            return 0;
        }

        float delta = this.lastY - y;
        this.lastY = y;
        if (delta != 0)
        {
            this.speed = this.speed * 0.5f + delta * 0.5f;
            this.sinceMove = 0;
        }
        return delta;
    }

    /// <summary>How fast the list should keep going after the finger lifts, in pixels per tick.</summary>
    public float FlingSpeed => this.Dragged && this.sinceMove <= 4 ? this.speed : 0;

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
