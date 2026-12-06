using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace FarmBlueprints;

/// <summary>
/// What every screen of this mod shares: the game's frame, a close button, and touch scrolling with a fling that ends in a
/// tap only when the finger barely moved. The screens fill in what is drawn and what a tap does.
/// </summary>
internal abstract class FlatMenu : IClickableMenu
{
    protected const int Margin = 8, Pad = 32, BarHeight = 60, Gap = 20;
    protected static readonly RasterizerState ClipState = new() { ScissorTestEnable = true };

    private readonly TouchScroll touch = new();
    private readonly Func<bool> fingerDown;
    private float flingSpeed;
    private bool sawFingerDown;
    private int ticksSincePress;
    private Task<string>? keyboard;
    private Action<string>? typed;

    protected Rectangle panel, close, scrollArea;
    protected float scroll;

    protected FlatMenu(Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.fingerDown = fingerDown;
    }

    protected abstract float MaxScroll { get; }
    protected abstract float WheelStep { get; }
    protected abstract void Layout();
    protected abstract void OnTap(int x, int y);

    protected void BaseLayout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        this.close = new Rectangle(this.panel.Right - Pad - 56, this.panel.Y + Pad, 56, 56);
    }

    protected void ClampScroll() => this.scroll = Math.Clamp(this.scroll, 0, this.MaxScroll);

    protected void ScrollBy(float pixels) => this.scroll = Math.Clamp(this.scroll + pixels, 0, this.MaxScroll);

    protected void DrawFrame(SpriteBatch b, string title)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);
        Utility.drawTextWithShadow(b, title, Game1.dialogueFont, new Vector2(this.panel.X + Pad, this.panel.Y + Pad - 2), Theme.Text);
        Ui.IconButton(b, this.close, Icon.Close, Theme.Muted);
    }

    /// <summary>Draw inside an area and cut off anything which would stick out of it.</summary>
    protected void Clipped(SpriteBatch b, Rectangle area, Action draw)
    {
        Rectangle old = b.GraphicsDevice.ScissorRectangle;
        b.End();
        b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(area, new Rectangle(0, 0, this.width, this.height));
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ClipState);
        try
        {
            draw();
        }
        finally
        {
            b.End();
            b.GraphicsDevice.ScissorRectangle = old;
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
        }
    }

    protected void DrawScrollbar(SpriteBatch b, Rectangle area)
    {
        if (this.MaxScroll <= 0)
            return;
        int track = area.Height;
        int mark = Math.Max(40, (int)(track * track / (track + this.MaxScroll)));
        int y = area.Y + (int)((track - mark) * this.scroll / this.MaxScroll);
        Ui.Fill(b, new Rectangle(area.Right - 6, y, 4, mark), Theme.Border);
    }

    /// <summary>Ask for a line of text with the game's keyboard box.</summary>
    protected void AskText(string title, string current, Action<string> done)
    {
        try
        {
            var show = typeof(Vector2).Assembly.GetType("Microsoft.Xna.Framework.Input.KeyboardInput")
                ?.GetMethod("Show", new[] { typeof(string), typeof(string), typeof(string), typeof(bool) });
            this.keyboard = show?.Invoke(null, new object[] { title, "", current, false }) as Task<string>;
            this.typed = done;
        }
        catch (Exception)
        {
            this.keyboard = null;
        }
        if (this.keyboard == null)
            Game1.showRedMessage("This game has no keyboard box to type in.");
    }

    protected bool Typing => this.keyboard != null;

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.keyboard != null || this.touch.Active)
            return;
        this.touch.Press(x, y);
        this.flingSpeed = 0;
        this.sawFingerDown = false;
        this.ticksSincePress = 0;
    }

    public override void leftClickHeld(int x, int y)
    {
        if (this.touch.Active)
            this.ScrollBy(this.touch.Drag(x, y));
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);
        this.EndTouch();
    }

    private void EndTouch()
    {
        float fling = this.scrollArea.Contains(this.touch.StartX, this.touch.StartY) ? this.touch.FlingSpeed : 0;
        if (this.touch.Release())
        {
            int x = this.touch.StartX, y = this.touch.StartY;
            if (this.close.Contains(x, y))
            {
                Game1.playSound("bigDeSelect");
                this.exitThisMenu(false);
            }
            else
                this.OnTap(x, y);
        }
        else
            this.flingSpeed = Math.Clamp(fling, -90, 90);
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.ScrollBy(direction > 0 ? -this.WheelStep : this.WheelStep);

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.xPositionOnScreen = 0;
        this.yPositionOnScreen = 0;
        this.width = UiView.Rect.Width;
        this.height = UiView.Rect.Height;
        this.Layout();
    }

    public override void update(GameTime time)
    {
        base.update(time);

        if (!this.touch.Active && Math.Abs(this.flingSpeed) > 0.4f)
        {
            float before = this.scroll;
            this.ScrollBy(this.flingSpeed);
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

        if (this.keyboard is { IsCompleted: true } done)
        {
            this.keyboard = null;
            if (!done.IsFaulted && !done.IsCanceled && done.Result != null)
                this.typed?.Invoke(done.Result.Trim());
        }
    }
}
