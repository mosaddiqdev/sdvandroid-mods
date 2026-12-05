using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace MachineMap;

/// <summary>What the screen remembers while the game runs.</summary>
internal class ViewState
{
    public Scope Scope = Scope.Here;
    public float Scroll;
}

/// <summary>
/// Every machine, grouped by kind, for the place you are in, the farm, or everywhere. Flat on the game's frame: the title,
/// three tabs, a summary line, then the list between two hairlines.
/// </summary>
internal class OverviewMenu : IClickableMenu
{
    private const int Margin = 8, Pad = 32, BarHeight = 60, Gap = 20, KindHeight = 88, PlaceHeight = 56;
    private static readonly RasterizerState ClipState = new() { ScissorTestEnable = true };
    private static readonly Dictionary<string, Item> Sprites = new();

    private record Line(Kind Kind, string? Place, List<Machine>? Machines, int Y, int Height);

    private readonly ViewState state;
    private readonly Action<string?> showOnMap;
    private readonly Func<bool> shadeIsOn;
    private readonly Action hideShade;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();
    private readonly HashSet<string> open = new();

    private Rectangle panel, column, body, close, action;
    private Scope[] scopes = { Scope.Here, Scope.Farm, Scope.Everywhere };
    private Rectangle[] tabs = new Rectangle[3];
    private List<Machine> machines = new();
    private List<Kind> kinds = new();
    private List<Line> lines = new();
    private int contentHeight;
    private float flingSpeed;
    private bool sawFingerDown;
    private int ticksSincePress;

    public OverviewMenu(ViewState state, Action<string?> showOnMap, Func<bool> shadeIsOn, Action hideShade, Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.state = state;
        this.showOnMap = showOnMap;
        this.shadeIsOn = shadeIsOn;
        this.hideShade = hideShade;
        this.fingerDown = fingerDown;
        this.Layout();
        this.Refresh();
    }

    /*********
    ** Data
    *********/
    private static string TabName(Scope scope) => scope.ToString();

    private void Refresh()
    {
        this.machines = Census.Scan(this.state.Scope).ToList();
        this.kinds = Census.Group(this.machines);
        this.Rebuild();
    }

    /// <summary>Lay the list out as lines with heights, so opening a kind just pushes the rest down.</summary>
    private void Rebuild()
    {
        this.lines = new List<Line>();
        int y = 0;
        foreach (Kind kind in this.kinds)
        {
            this.lines.Add(new Line(kind, null, null, y, KindHeight));
            y += KindHeight;
            if (this.state.Scope == Scope.Here || !this.open.Contains(kind.Id))
                continue;
            foreach (var place in kind.Machines.GroupBy(m => m.Place).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            {
                this.lines.Add(new Line(kind, place.Key, place.ToList(), y, PlaceHeight));
                y += PlaceHeight;
            }
        }
        this.contentHeight = y;
        this.ClampScroll();
    }

    private int Count(Status status) => this.machines.Count(m => m.Status == status);

    private static string Counts(IEnumerable<Machine> machines, out List<(Status, int)> parts)
    {
        parts = new List<(Status, int)>();
        foreach (Status status in new[] { Status.Ready, Status.Working, Status.Empty })
        {
            int n = machines.Count(m => m.Status == status);
            if (n > 0)
                parts.Add((status, n));
        }
        return "";
    }

    private static Item Sprite(string id)
    {
        if (!Sprites.TryGetValue(id, out Item? item))
            Sprites[id] = item = ItemRegistry.Create(id);
        return item;
    }

    /*********
    ** Layout
    *********/
    private float MaxScroll => Math.Max(0, this.contentHeight - this.body.Height);
    private void ClampScroll() => this.state.Scroll = Math.Clamp(this.state.Scroll, 0, this.MaxScroll);

    private void Layout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int top = this.panel.Y + Pad;
        this.close = new Rectangle(this.panel.Right - Pad - 56, top, 56, 56);

        int columnWidth = Math.Min(this.panel.Width - Pad * 2, Math.Max(760, this.panel.Width * 68 / 100));
        this.column = new Rectangle(this.panel.Center.X - columnWidth / 2, top, columnWidth, this.panel.Height - Pad * 2);

        // the island tab only shows once you can go there
        this.scopes = Census.IslandOpen
            ? new[] { Scope.Here, Scope.Farm, Scope.Island, Scope.Everywhere }
            : new[] { Scope.Here, Scope.Farm, Scope.Everywhere };
        if (!this.scopes.Contains(this.state.Scope))
            this.state.Scope = Scope.Here;
        this.tabs = new Rectangle[this.scopes.Length];

        int x = this.column.X, tabY = top + 68;
        for (int i = 0; i < this.scopes.Length; i++)
        {
            int w = Ui.TextWidth(TabName(this.scopes[i]), 1.1f) + 48;
            this.tabs[i] = new Rectangle(x, tabY, w, 52);
            x += w + 8;
        }

        int barTop = this.panel.Bottom - Pad - BarHeight;
        int bodyTop = tabY + 52 + 14 + 64 + 12;
        this.body = new Rectangle(this.column.X, bodyTop, this.column.Width, barTop - Gap - 8 - bodyTop);
        int buttonWidth = Math.Clamp(this.column.Width / 3, 200, 300);
        this.action = new Rectangle(this.column.Right - buttonWidth, barTop, buttonWidth, BarHeight);
        this.Rebuild();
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
        if (this.touch.Active && this.body.Contains(this.touch.StartX, this.touch.StartY))
            this.Scroll(this.touch.Drag(x, y));
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);
        this.EndTouch();
    }

    private void EndTouch()
    {
        float fling = this.body.Contains(this.touch.StartX, this.touch.StartY) ? this.touch.FlingSpeed : 0;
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
            return;
        }

        for (int i = 0; i < this.scopes.Length; i++)
        {
            if (this.tabs[i].Contains(x, y) && this.scopes[i] != this.state.Scope)
            {
                Game1.playSound("smallSelect");
                this.state.Scope = this.scopes[i];
                this.state.Scroll = 0;
                this.Refresh();
                return;
            }
        }

        if (this.action.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            if (this.shadeIsOn())
            {
                this.hideShade();
                return;
            }
            this.showOnMap(null);
            this.exitThisMenu();
            return;
        }

        if (!this.body.Contains(x, y))
            return;
        foreach (Line line in this.lines)
        {
            var rect = this.LineRect(line);
            if (line.Place != null || !rect.Contains(x, y))
                continue;
            Game1.playSound("smallSelect");
            if (this.state.Scope == Scope.Here)
            {
                this.showOnMap(line.Kind.Id);   // find this kind in the place you are in
                this.exitThisMenu();
            }
            else if (!this.open.Remove(line.Kind.Id))
            {
                this.open.Add(line.Kind.Id);
            }
            this.Rebuild();
            return;
        }
    }

    private Rectangle LineRect(Line line) =>
        new(this.body.X, this.body.Y + line.Y - (int)this.state.Scroll, this.body.Width, line.Height);

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -KindHeight : KindHeight);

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
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);

        int x = this.column.X, top = this.panel.Y + Pad;
        Utility.drawTextWithShadow(b, "Machines", Game1.dialogueFont, new Vector2(x, top - 2), Theme.Text);
        Ui.IconButton(b, this.close, Icon.Close, Theme.Muted);

        this.DrawTabs(b);
        this.DrawSummary(b);

        int line = this.body.Y - 12;
        Ui.Fill(b, new Rectangle(x, line, this.column.Width, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(x, this.action.Y - Gap, this.column.Width, 2), Theme.Border);

        if (this.lines.Count == 0)
        {
            string where = this.state.Scope switch { Scope.Here => "here", Scope.Farm => "on the farm", Scope.Island => "on the island farm", _ => "anywhere" };
            Ui.Text(b, new Rectangle(this.body.X, this.body.Center.Y - 40, this.body.Width, 44), $"No machines {where}.", Theme.Muted, bold: true, center: true, scale: 1.15f);
            Ui.Text(b, new Rectangle(this.body.X, this.body.Center.Y + 12, this.body.Width, 36), "Place a furnace, keg or bee house and it shows up.", Theme.Faint, center: true);
        }
        else
            this.DrawLines(b);

        string hint = this.state.Scope == Scope.Here ? "Tap a machine to find it on the map." : "Tap a machine to see where they are.";
        Ui.Text(b, new Rectangle(x, this.action.Y, this.column.Width - this.action.Width - 20, BarHeight), this.lines.Count > 0 ? hint : "", Theme.Faint);
        Ui.Button(b, this.action, this.shadeIsOn() ? "Hide from map" : "Show on map", primary: true);

        this.drawMouse(b);
    }

    private void DrawTabs(SpriteBatch b)
    {
        for (int i = 0; i < this.scopes.Length; i++)
        {
            bool on = this.scopes[i] == this.state.Scope;
            Rectangle tab = this.tabs[i];
            Ui.Text(b, tab, TabName(this.scopes[i]), on ? Theme.Text : Theme.Faint, bold: on, center: true, scale: 1.1f);
            if (on)
                Ui.Fill(b, new Rectangle(tab.X + 16, tab.Bottom - 4, tab.Width - 32, 4), Theme.Accent);
        }
    }

    /// <summary>One big number, then what the machines are doing in the three state colours.</summary>
    private void DrawSummary(SpriteBatch b)
    {
        int x = this.column.X, y = this.tabs[0].Bottom + 14;
        string total = this.machines.Count.ToString();
        Utility.drawTextWithShadow(b, total, Game1.dialogueFont, new Vector2(x, y + 4), Theme.Text);
        int numberWidth = (int)Game1.dialogueFont.MeasureString(total).X;
        string place = this.state.Scope switch
        {
            Scope.Here => "in " + (Game1.currentLocation?.DisplayName ?? "this area"),
            Scope.Farm => "on the farm",
            Scope.Island => "on the island farm",
            _ => "everywhere"
        };
        string unit = this.machines.Count == 1 ? "machine" : "machines";
        Ui.Text(b, new Rectangle(x + numberWidth + 16, y, 420, 64), $"{unit} {place}", Theme.Muted);

        // the states, from the right edge
        int right = this.column.Right;
        foreach (Status status in new[] { Status.Empty, Status.Working, Status.Ready })
        {
            string text = $"{this.Count(status)} {Colors.Word(status)}";
            int w = Ui.TextWidth(text);
            Ui.Text(b, new Rectangle(right - w, y, w, 64), text, Theme.Text);
            Ui.Round(b, new Rectangle(right - w - 26, y + 24, 16, 16), Colors.Of(status));
            right -= w + 26 + 24;
        }
    }

    private void DrawLines(SpriteBatch b)
    {
        Rectangle old = b.GraphicsDevice.ScissorRectangle;
        b.End();
        b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(this.body, new Rectangle(0, 0, this.width, this.height));
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ClipState);
        try
        {
            foreach (Line line in this.lines)
            {
                Rectangle row = this.LineRect(line);
                if (row.Bottom < this.body.Y || row.Y > this.body.Bottom)
                    continue;
                if (line.Place == null)
                    this.DrawKind(b, line.Kind, row);
                else
                    this.DrawPlace(b, line.Place, line.Machines!, row);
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
            int y = this.body.Y + (int)((track - mark) * this.state.Scroll / this.MaxScroll);
            Ui.Fill(b, new Rectangle(this.body.Right + 10, y, 4, mark), Theme.Border);
        }
    }

    private void DrawKind(SpriteBatch b, Kind kind, Rectangle row)
    {
        Ui.Item(b, Sprite(kind.Id), row.X + 4, row.Center.Y - 40, 80);
        Ui.Text(b, new Rectangle(row.X + 104, row.Y + 12, row.Width - 260, 36), kind.Name, Theme.Text, bold: true, scale: 1.05f);
        this.DrawStates(b, kind.Machines, row.X + 104, row.Y + 50);

        bool expandable = this.state.Scope != Scope.Here;
        int right = row.Right - (expandable ? 48 : 8);
        Ui.Text(b, new Rectangle(right - 120, row.Y, 120, row.Height), kind.Machines.Count.ToString(), Theme.Text, bold: true, right: true, scale: 1.6f);
        if (expandable)
            Ui.IconButton(b, new Rectangle(row.Right - 40, row.Y, 32, row.Height), this.open.Contains(kind.Id) ? Icon.Up : Icon.Down, Theme.Faint, 24);
        Ui.Fill(b, new Rectangle(row.X, row.Bottom - 2, row.Width, 2), Theme.Border * 0.7f);
    }

    private void DrawPlace(SpriteBatch b, string place, List<Machine> machines, Rectangle row)
    {
        Ui.Text(b, new Rectangle(row.X + 104, row.Y, row.Width - 330, row.Height), place, Theme.Muted);
        Ui.Text(b, new Rectangle(row.Right - 168, row.Y, 120, row.Height), machines.Count.ToString(), Theme.Text, bold: true, right: true, scale: 1.1f);
        this.DrawStates(b, machines, row.Right - 168 - 12 - StatesWidth(machines), row.Y + 20, small: true);
    }

    private static int StatesWidth(List<Machine> machines)
    {
        Counts(machines, out var parts);
        int w = 0;
        foreach (var (status, n) in parts)
            w += 22 + Ui.TextWidth($"{n} {Colors.Word(status)}", 0.85f) + 18;
        return Math.Max(0, w - 18);
    }

    /// <summary>"● 4 ready  ● 7 working": a colour dot and a count, only for the states that have machines.</summary>
    private void DrawStates(SpriteBatch b, IEnumerable<Machine> machines, int x, int y, bool small = false)
    {
        Counts(machines, out var parts);
        foreach (var (status, n) in parts)
        {
            string text = $"{n} {Colors.Word(status)}";
            int w = Ui.TextWidth(text, 0.85f);
            Ui.Round(b, new Rectangle(x, y + 8, 14, 14), Colors.Of(status));
            Ui.Text(b, new Rectangle(x + 22, y, w + 4, 30), text, Theme.Faint, scale: 0.85f);
            x += 22 + w + 18;
        }
    }
}
