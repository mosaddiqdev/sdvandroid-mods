using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace PocketNotes;

/// <summary>Where the page was scrolled to, kept while the game runs so reopening it finds your place.</summary>
internal class NotesState
{
    public float Scroll;
}

/// <summary>One calm page: a title, the text, and one or two buttons.</summary>
internal class NotesMenu : IClickableMenu
{
    private const int Margin = 8, Pad = 32, BarHeight = 64, Gap = 16, PaperPad = 28;
    private static readonly Color Paper = new(255, 244, 214);
    private static readonly RasterizerState ClipState = new() { ScissorTestEnable = true };
    private static HashSet<char>? known;

    private readonly Notes notes;
    private readonly NotesState state;
    private readonly int textSize;
    private readonly Action save;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();

    private Rectangle panel, paper, close, add, edit;
    private List<string> lines = new();
    private string wrappedFor = "";
    private int wrappedWidth;
    private float lineHeight, scale, flingSpeed;
    private bool sawFingerDown;
    private int ticksSincePress;
    private Task<string>? keyboard;
    private bool appending;

    public NotesMenu(Notes notes, NotesState state, int textSize, Action save, Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.notes = notes;
        this.state = state;
        this.textSize = Math.Clamp(textSize, 80, 220);
        this.save = save;
        this.fingerDown = fingerDown;
        this.Layout();
    }

    /*********
    ** Layout and wrapping
    *********/
    private bool HasText => this.notes.Text.Trim().Length > 0;
    private int TextWidth => this.paper.Width - PaperPad * 2 - 14;
    private int ViewHeight => this.paper.Height - PaperPad * 2;
    private float MaxScroll => Math.Max(0, this.lines.Count * this.lineHeight - this.ViewHeight);

    private void Layout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int left = this.panel.X + Pad, right = this.panel.Right - Pad;
        int top = this.panel.Y + Pad;
        this.close = new Rectangle(right - 56, top, 56, 56);

        int headerBottom = top + 56 + 14;
        int barTop = this.panel.Bottom - Pad - BarHeight;
        this.paper = new Rectangle(left, headerBottom, right - left, barTop - Gap - headerBottom);

        int buttonWidth = Math.Clamp(this.panel.Width / 5, 150, 220);
        if (this.HasText)
        {
            this.edit = new Rectangle(right - buttonWidth, barTop, buttonWidth, BarHeight);
            this.add = new Rectangle(this.edit.X - Gap - buttonWidth, barTop, buttonWidth, BarHeight);
        }
        else
        {
            this.edit = new Rectangle(right - buttonWidth, barTop, buttonWidth, BarHeight);
            this.add = Rectangle.Empty;
        }
        this.Wrap();
    }

    /// <summary>The game's font has no glyphs for every character, and drawing one it lacks fails, so show those as "?".</summary>
    private static string Clean(string text)
    {
        known ??= new HashSet<char>(Game1.smallFont.Characters);
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (c == '\r')
                continue;
            sb.Append(c == '\n' ? '\n' : c == '\t' ? ' ' : known.Contains(c) ? c : '?');
        }
        return sb.ToString();
    }

    private void Wrap()
    {
        this.scale = this.textSize / 100f;
        SpriteFont font = Game1.smallFont;
        this.lineHeight = font.LineSpacing * this.scale * 1.3f;
        if (this.wrappedFor == this.notes.Text && this.wrappedWidth == this.TextWidth)
        {
            this.state.Scroll = Math.Clamp(this.state.Scroll, 0, this.MaxScroll);
            return;
        }

        this.wrappedFor = this.notes.Text;
        this.wrappedWidth = this.TextWidth;
        this.lines = new List<string>();
        float room = this.TextWidth / this.scale;
        foreach (string paragraph in Clean(this.notes.Text).Split('\n'))
        {
            if (paragraph.Length == 0)
            {
                this.lines.Add("");
                continue;
            }

            string line = "";
            foreach (string word in paragraph.Split(' '))
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (font.MeasureString(candidate).X <= room)
                {
                    line = candidate;
                    continue;
                }
                if (line.Length > 0)
                    this.lines.Add(line);
                line = word;
                // a word wider than the page is cut into pieces
                while (line.Length > 1 && font.MeasureString(line).X > room)
                {
                    int cut = line.Length - 1;
                    while (cut > 1 && font.MeasureString(line.Substring(0, cut)).X > room)
                        cut--;
                    this.lines.Add(line.Substring(0, cut));
                    line = line.Substring(cut);
                }
            }
            this.lines.Add(line);
        }
        this.state.Scroll = Math.Clamp(this.state.Scroll, 0, this.MaxScroll);
    }

    /*********
    ** Input
    *********/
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
        if (!this.touch.Active)
            return;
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

    private void Scroll(float pixels) => this.state.Scroll = Math.Clamp(this.state.Scroll + pixels, 0, this.MaxScroll);

    private void Tap(int x, int y)
    {
        if (this.close.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu();
        }
        else if (this.edit.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            this.Ask(this.HasText ? "Edit" : "Write", this.notes.Text, appending: false);
        }
        else if (!this.add.IsEmpty && this.add.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            this.Ask("Add", "", appending: true);
        }
    }

    private void Ask(string title, string current, bool appending)
    {
        this.appending = appending;
        try
        {
            var show = typeof(Vector2).Assembly.GetType("Microsoft.Xna.Framework.Input.KeyboardInput")
                ?.GetMethod("Show", new[] { typeof(string), typeof(string), typeof(string), typeof(bool) });
            this.keyboard = show?.Invoke(null, new object[] { title, "", current, false }) as Task<string>;
        }
        catch (Exception)
        {
            this.keyboard = null;
        }
        if (this.keyboard == null)
            Game1.showRedMessage("This game has no keyboard box to type in.");
    }

    private void Finish(string typed)
    {
        typed = typed.Replace("\r\n", "\n").Replace('\r', '\n');
        if (this.appending)
        {
            if (typed.Trim().Length == 0)
                return;
            this.notes.Text = this.HasText ? this.notes.Text.TrimEnd() + "\n" + typed : typed;
        }
        else
            this.notes.Text = typed;

        this.save();
        this.Layout();
        if (this.appending)
            this.state.Scroll = this.MaxScroll;   // show what was just added
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -this.lineHeight * 3 : this.lineHeight * 3);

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
            float before = this.state.Scroll;
            this.Scroll(this.flingSpeed);
            this.flingSpeed = this.state.Scroll == before ? 0 : this.flingSpeed * 0.95f;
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
                this.Finish(done.Result);
        }
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);

        // the title is the one big thing; everything else is quiet
        int left = this.panel.X + Pad, top = this.panel.Y + Pad;
        Utility.drawTextWithShadow(b, "Notes", Game1.dialogueFont, new Vector2(left, top - 4), Theme.Text);
        string meta = this.HasText ? WordCount(this.notes.Text) : "";
        if (meta.Length > 0)
        {
            float titleWidth = Game1.dialogueFont.MeasureString("Notes").X;
            Ui.Text(b, new Rectangle(left + (int)titleWidth + 20, top, 400, 52), meta, Theme.Faint, scale: 0.9f);
        }
        Ui.IconButton(b, this.close, Icon.Close, Theme.Muted);

        // the page
        Ui.Card(b, this.paper, Paper, Theme.Border);
        if (!this.HasText)
        {
            Ui.Text(b, this.paper, "Nothing here yet.", Theme.Muted, bold: true, center: true, scale: 1.15f);
            Ui.Text(b, new Rectangle(this.paper.X, this.paper.Center.Y + 34, this.paper.Width, 40), "Tap Write to type or paste.", Theme.Faint, center: true);
        }
        else
            this.DrawText(b);

        if (!this.add.IsEmpty)
            Ui.Button(b, this.add, "Add");
        Ui.Button(b, this.edit, this.HasText ? "Edit" : "Write", primary: true);

        this.drawMouse(b);
    }

    private void DrawText(SpriteBatch b)
    {
        var view = new Rectangle(this.paper.X + PaperPad, this.paper.Y + PaperPad, this.TextWidth + 14, this.ViewHeight);
        Rectangle old = b.GraphicsDevice.ScissorRectangle;
        b.End();
        b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(view, new Rectangle(0, 0, this.width, this.height));
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ClipState);
        try
        {
            int first = Math.Max(0, (int)(this.state.Scroll / this.lineHeight));
            int last = Math.Min(this.lines.Count - 1, (int)((this.state.Scroll + view.Height) / this.lineHeight));
            for (int i = first; i <= last; i++)
            {
                if (this.lines[i].Length == 0)
                    continue;
                var at = new Vector2(view.X, view.Y + i * this.lineHeight - this.state.Scroll);
                b.DrawString(Game1.smallFont, this.lines[i], at, Theme.Text, 0f, Vector2.Zero, this.scale, SpriteEffects.None, 1f);
            }
        }
        finally
        {
            b.End();
            b.GraphicsDevice.ScissorRectangle = old;
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
        }

        // a thin scroll mark, only when there is more than fits
        if (this.MaxScroll > 0)
        {
            int track = view.Height;
            int mark = Math.Max(40, (int)(track * track / (track + this.MaxScroll)));
            int y = view.Y + (int)((track - mark) * this.state.Scroll / this.MaxScroll);
            Ui.Round(b, new Rectangle(this.paper.Right - 16, y, 8, mark), Theme.Border);
        }
    }

    private static string WordCount(string text)
    {
        int words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        return words == 1 ? "1 word" : $"{words} words";
    }
}
