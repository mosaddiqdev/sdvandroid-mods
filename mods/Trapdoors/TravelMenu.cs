using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace Trapdoors;

/// <summary>
/// The list of places to go to. It is made to fit a phone: big cards in a grid of columns, one scrolling area which stays
/// inside the screen, and a close button which is always in view.
/// </summary>
internal class TravelMenu : IClickableMenu
{
    private const int Margin = 8, Pad = 28, Gap = 14, CardHeight = 88;
    private static readonly RasterizerState ClipState = new() { ScissorTestEnable = true };

    private readonly List<Spot> targets;
    private readonly Action<Spot> pick;
    private readonly Action closed;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();

    private Rectangle panel, body, close;
    private int columns;
    private float scroll, flingSpeed;
    private bool sawFingerDown;
    private int ticksSincePress;
    private bool chosen;

    public TravelMenu(List<Spot> targets, Action<Spot> pick, Action closed, Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.targets = targets;
        this.pick = pick;
        this.closed = closed;
        this.fingerDown = fingerDown;
        this.Layout();
    }

    private int Rows => (this.targets.Count + this.columns - 1) / this.columns;
    private float ContentHeight => this.Rows * (CardHeight + Gap) - Gap;
    private float MaxScroll => Math.Max(0, this.ContentHeight - this.body.Height);

    private void Layout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        this.close = new Rectangle(this.panel.Right - Pad - 56, this.panel.Y + Pad - 4, 56, 56);
        int top = this.panel.Y + Pad + 64;
        this.body = new Rectangle(this.panel.X + Pad, top, this.panel.Width - Pad * 2 - 14, this.panel.Bottom - Pad - top);
        this.columns = this.body.Width >= 1000 ? 3 : 2;
        this.scroll = Math.Clamp(this.scroll, 0, this.MaxScroll);
    }

    private Rectangle CardRect(int index)
    {
        int cardWidth = (this.body.Width - Gap * (this.columns - 1)) / this.columns;
        int row = index / this.columns, col = index % this.columns;
        return new Rectangle(this.body.X + col * (cardWidth + Gap), this.body.Y + row * (CardHeight + Gap) - (int)this.scroll, cardWidth, CardHeight);
    }

    /*********
    ** Input
    *********/
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.touch.Active)
            return;
        this.touch.Press(x, y);
        this.flingSpeed = 0;
        this.sawFingerDown = false;
        this.ticksSincePress = 0;
    }

    public override void leftClickHeld(int x, int y)
    {
        if (this.touch.Active)
            this.Scroll(this.touch.Drag(x, y));
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);
        this.EndTouch();
    }

    private void EndTouch()
    {
        float fling = this.touch.FlingSpeed;
        if (this.touch.Release())
            this.Tap(this.touch.StartX, this.touch.StartY);
        else
            this.flingSpeed = Math.Clamp(fling, -90, 90);
    }

    private void Scroll(float pixels) => this.scroll = Math.Clamp(this.scroll + pixels, 0, this.MaxScroll);

    private void Tap(int x, int y)
    {
        if (this.close.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu();
            return;
        }
        if (!this.body.Contains(x, y))
            return;
        for (int i = 0; i < this.targets.Count; i++)
        {
            if (this.CardRect(i).Contains(x, y))
            {
                this.chosen = true;
                Game1.playSound("smallSelect");
                Spot spot = this.targets[i];
                this.exitThisMenu(playSound: false);
                this.pick(spot);
                return;
            }
        }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -CardHeight : CardHeight);

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.xPositionOnScreen = 0;
        this.yPositionOnScreen = 0;
        this.width = UiView.Rect.Width;
        this.height = UiView.Rect.Height;
        this.Layout();
    }

    protected override void cleanupBeforeExit()
    {
        base.cleanupBeforeExit();
        if (!this.chosen)
            this.closed();
    }

    public override void update(GameTime time)
    {
        base.update(time);

        if (!this.touch.Active && Math.Abs(this.flingSpeed) > 0.4f)
        {
            float before = this.scroll;
            this.Scroll(this.flingSpeed);
            this.flingSpeed = this.scroll == before ? 0 : this.flingSpeed * 0.95f;
        }
        else if (!this.touch.Active)
            this.flingSpeed = 0;

        // backup in case the game doesn't report the finger lifting
        if (this.touch.Active)
        {
            this.touch.Tick();
            this.ticksSincePress++;
            if (this.fingerDown())
                this.sawFingerDown = true;
            else if (this.sawFingerDown || this.ticksSincePress > 30)
                this.EndTouch();
        }
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);
        Utility.drawTextWithShadow(b, "Where to?", Game1.dialogueFont, new Vector2(this.panel.X + Pad, this.panel.Y + Pad - 2), Theme.Text);
        Ui.IconButton(b, this.close, Icon.Close, Theme.Muted);
        Ui.Fill(b, new Rectangle(this.panel.X + Pad, this.body.Y - 12, this.panel.Width - Pad * 2, 2), Theme.Border);

        Rectangle old = b.GraphicsDevice.ScissorRectangle;
        b.End();
        b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(this.body, new Rectangle(0, 0, this.width, this.height));
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ClipState);
        try
        {
            for (int i = 0; i < this.targets.Count; i++)
            {
                Rectangle r = this.CardRect(i);
                if (r.Bottom < this.body.Y || r.Y > this.body.Bottom)
                    continue;
                Ui.Card(b, r, Theme.Surface);
                Ui.Text(b, new Rectangle(r.X + 24, r.Y, r.Width - 48, r.Height), this.targets[i].DisplayName, Theme.Text, bold: true, scale: 1.2f);
            }
        }
        finally
        {
            b.End();
            b.GraphicsDevice.ScissorRectangle = old;
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
        }

        if (this.MaxScroll > 0)
        {
            int track = this.body.Height;
            int mark = Math.Max(40, (int)(track * track / (track + this.MaxScroll)));
            int y = this.body.Y + (int)((track - mark) * this.scroll / this.MaxScroll);
            Ui.Fill(b, new Rectangle(this.body.Right + 6, y, 4, mark), Theme.Border);
        }

        this.drawMouse(b);
    }
}
