using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>What the browser remembers between openings.</summary>
internal class BrowserState
{
    public string? Group;          // null = all
    public bool FavoritesOnly;
    public bool ShowHidden;
    public string Search = "";
    public float Scroll;   // pixels from the top of the list
    public int FirstGroup;
}

/// <summary>The full-screen chest list. It's a normal game menu, so the game itself reports where taps land.</summary>
internal class BrowserMenu : IClickableMenu
{
    private enum Page { List, Edit, Type }

    private const int Margin = 8, Pad = 24, TopBar = 56, MinRowHeight = 100, GroupHeight = 54, Gutter = 44, Gap = 8;

    private readonly BrowserState state;
    private readonly Action<ChestEntry> open;
    private readonly Func<bool> fingerDown;
    private readonly string paintLook;   // how a painted chest shows: Tinted row, Coloured edge, or Plain
    private readonly bool lastFirst;   // move the chest used last to the top
    private float flingSpeed;
    private readonly object? lastUsed;   // the storage used before this list was opened
    private readonly TouchScroll touch = new();
    private readonly List<(Rectangle Area, Action<SpriteBatch>? Draw, Action Tap)> buttons = new();

    private List<ChestEntry> all = new();
    private List<ChestEntry> shown = new();
    private List<string> groups = new();   // sidebar entries after "All" and "Favorites"
    private Page page = Page.List;
    private ChestEntry? editing;
    private readonly Dictionary<ChestEntry, Search.Result> results = new();
    private bool closeMatches;
    private Rectangle panel, sidebar, list, search, card;

    private bool sawFingerDown;
    private int ticksSincePress;

    private Task<string>? keyboard;
    private Action<string>? apply;
    private string typed = "";

    public BrowserMenu(BrowserState state, Action<ChestEntry> open, Func<bool> fingerDown, object? lastUsed = null, bool lastFirst = false, string paintLook = "Tinted row")
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.state = state;
        this.open = open;
        this.fingerDown = fingerDown;
        this.lastUsed = lastUsed;
        this.lastFirst = lastFirst;
        this.paintLook = paintLook;
        this.Refresh();
    }

    // rows stretch a little so the list fills the screen exactly
    private int VisibleRows => Math.Max(1, this.list.Height / MinRowHeight);
    private int RowHeight => Math.Max(MinRowHeight, this.list.Height / this.VisibleRows);
    private int VisibleGroups => Math.Max(1, this.sidebar.Height / GroupHeight);
    private int GroupCount => this.groups.Count + 2;

    /*********
    ** Data and layout
    *********/
    private void Refresh()
    {
        this.all = ChestIndex.Find();
        this.Filter();
    }

    private void Filter()
    {
        var visible = this.all.Where(p => this.state.ShowHidden || !p.Hidden).ToList();
        this.groups = visible.Select(p => p.Group).Distinct().OrderBy(p => p, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (this.state.Group != null && !this.groups.Contains(this.state.Group))
            this.state.Group = null;

        // a search looks through everything, whichever group is selected
        this.results.Clear();
        this.closeMatches = false;
        if (this.state.Search.Length > 0)
        {
            var contents = visible.Select(p => (Entry: p, Items: p.Items.Select(item => (item.DisplayName, item.getCategoryName() ?? "", item.Stack)).ToList())).ToList();
            string[] words = Search.Words(this.state.Search);
            foreach (bool fuzzy in new[] { false, true })   // forgive typos only if nothing matches as typed
            {
                foreach (var (entry, items) in contents)
                {
                    if (Search.Match(words, $"{entry.Name} {entry.Place} {entry.Group}", items, fuzzy) is Search.Result result)
                        this.results[entry] = result;
                }
                this.closeMatches = fuzzy && this.results.Count > 0;
                if (this.results.Count > 0)
                    break;
            }

            this.shown = visible
                .Where(this.results.ContainsKey)
                .OrderBy(p => this.results[p].Rank)
                .ThenByDescending(p => p.Favorite)
                .ThenByDescending(p => this.results[p].Count)
                .ToList();
        }
        else
        {
            // the order stays put; only if asked does the chest used last go first
            var chests = visible.Where(p => (!this.state.FavoritesOnly || p.Favorite) && (this.state.Group == null || p.Group == this.state.Group));
            this.shown = (this.lastFirst ? chests.OrderByDescending(p => this.IsLast(p)) : chests.OrderBy(p => 0)).ToList();
        }
        this.Layout();
    }

    private bool IsLast(ChestEntry chest) => this.lastFirst && this.lastUsed != null && chest.Key == this.lastUsed;

    /// <summary>The line under the title: how much there is, or how much a search found.</summary>
    private string Summary()
    {
        if (this.state.Search.Length == 0)
            return $"{this.shown.Count} shown";

        int total = this.results.Values.Sum(p => p.Count);
        if (this.closeMatches)
            return $"{this.shown.Count} close matches";
        return total > 0 ? $"{total} found in {this.shown.Count}" : $"{this.shown.Count} found";
    }

    private void Layout()
    {
        this.buttons.Clear();
        this.width = UiView.Rect.Width;
        this.height = UiView.Rect.Height;
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad;
        int body = top + TopBar + 12, bodyHeight = this.panel.Bottom - Pad - body;

        int sideWidth = Math.Clamp(this.panel.Width / 5, 170, 250);
        this.sidebar = new Rectangle(left, body, sideWidth, bodyHeight);
        int mainX = this.sidebar.Right + Pad * 2;
        this.list = new Rectangle(mainX, body, right - mainX - Gutter - Gap, bodyHeight);

        this.ClampScroll();
        this.state.FirstGroup = TouchScroll.Clamp(this.state.FirstGroup, this.GroupCount, this.VisibleGroups);

        if (this.page == Page.List)
            this.LayoutList(mainX, right, top, body, bodyHeight);
        else if (this.page == Page.Edit && this.editing != null)
            this.LayoutEdit(this.editing);
        else if (this.page == Page.Type)
            this.LayoutType();
    }

    private void LayoutList(int mainX, int right, int top, int body, int bodyHeight)
    {
        var close = new Rectangle(right - TopBar, top, TopBar, TopBar);
        this.Add(close, b => Ui.IconButton(b, close, Icon.Close, Theme.Muted), () => this.exitThisMenu());

        var hidden = new Rectangle(close.X - Gap - 200, top, 200, TopBar);
        this.Add(hidden, b =>
        {
            Ui.GameBox(b, hidden);
            Ui.Text(b, new Rectangle(hidden.X + 14, hidden.Y, hidden.Width - 90, hidden.Height), "Hidden", this.state.ShowHidden ? Theme.Text : Theme.Muted, bold: true);
            Ui.Check(b, hidden.Right - 52, hidden.Center.Y - 18, this.state.ShowHidden);
        }, () => { this.state.ShowHidden = !this.state.ShowHidden; this.Filter(); });

        this.search = new Rectangle(mainX, top, hidden.X - Gap - mainX, TopBar);
        if (this.state.Search.Length > 0)   // added first, so it wins over the box around it
        {
            var clear = new Rectangle(this.search.Right - TopBar, top, TopBar, TopBar);
            this.Add(clear, null, () => { this.state.Search = ""; this.ResetScroll(); this.Filter(); });
        }
        this.Add(this.search, null, () => this.Ask("Search", this.state.Search, text => { this.state.Search = text; this.ResetScroll(); }));

        if (this.shown.Count > this.VisibleRows)
        {
            // the game's own scrollbar, as on its crafting page; dragging the list scrolls it
            var bar = new MobileScrollbar(right - Gutter + 6, body, 1, bodyHeight, 0, 40, false);
            this.Add(Rectangle.Empty, b =>
            {
                bar.setPercentage(100f * this.state.Scroll / Math.Max(1, this.MaxScroll));
                bar.draw(b);
            }, () => { });
        }
    }

    private void LayoutEdit(ChestEntry chest)
    {
        bool automate = chest.CanAutomateStore || chest.CanAutomateTake;
        int w = Math.Min(760, this.panel.Width - Pad * 2);
        int row = this.panel.Height < (automate ? 500 : 420) ? 46 : 54;
        int h = 24 + 72 + 12 + (30 + row) + 12 + row + (automate ? 12 + 30 + row : 0) + 20 + row + 20;
        this.card = new Rectangle(this.panel.Center.X - w / 2, this.panel.Center.Y - h / 2, w, h);
        int x = this.card.X + 24, inner = w - 48, half = (inner - 16) / 2, third = (inner - 24) / 3;

        void Done() { this.page = Page.List; this.editing = null; this.Refresh(); }
        var close = new Rectangle(this.card.Right - 24 - 56, this.card.Y + 24, 56, 56);
        this.Add(close, b => Ui.IconButton(b, close, Icon.Close, Theme.Muted), Done);

        void Label(SpriteBatch b, Rectangle below, string text) =>
            Ui.Text(b, new Rectangle(below.X, below.Y - 30, below.Width, 28), text, Theme.Muted, bold: true, scale: 0.85f);

        // name and group
        void Field(Rectangle area, string label, string value, Action tap) => this.Add(area, b =>
        {
            Label(b, area, label);
            Ui.Card(b, area, Theme.Surface);
            Ui.Text(b, new Rectangle(area.X + 14, area.Y, area.Width - 62, area.Height), value, Theme.Text, bold: true);
            Ui.Draw(b, Icon.Pencil, new Rectangle(area.Right - 38, area.Center.Y - 12, 24, 24), Theme.Muted);
        }, tap);
        int y = this.card.Y + 24 + 72 + 12 + 30;
        Field(new Rectangle(x, y, half, row), "Name", chest.Name, () => this.Ask("Name", chest.Name, text => chest.Name = text));
        Field(new Rectangle(x + half + 16, y, half, row), "Group", chest.Group, () => this.Ask("Group (blank uses the location)", chest.Group, text => chest.Group = text));
        y += row + 12;

        // order stepper, favorite, hidden
        var order = new Rectangle(x, y, third, row);
        var less = new Rectangle(order.Right - 144, y, 48, row);
        var value = new Rectangle(order.Right - 96, y, 48, row);
        var more = new Rectangle(order.Right - 48, y, 48, row);
        this.Add(less, null, () => chest.Order = Math.Max(0, chest.Order - 1));
        this.Add(more, null, () => chest.Order = Math.Min(999, chest.Order + 1));
        this.Add(value, null, () => this.Ask("Order (blank for none)", chest.Order == 0 ? "" : chest.Order.ToString(),
            text => chest.Order = int.TryParse(text, out int number) ? Math.Clamp(number, 0, 999) : 0));
        this.Add(order, b =>
        {
            Ui.GameBox(b, order);
            Ui.Text(b, new Rectangle(order.X + 14, order.Y, order.Width - 160, order.Height), "Order", Theme.Text, bold: true);
            Ui.Text(b, less, "-", Theme.Text, bold: true, center: true, scale: 1.3f);
            Ui.Text(b, value, chest.Order == 0 ? "off" : chest.Order.ToString(), Theme.Accent, bold: true, center: true, scale: 0.9f);
            Ui.Text(b, more, "+", Theme.Text, bold: true, center: true, scale: 1.3f);
        }, () => { });

        void Toggle(Rectangle area, string label, bool on, Action tap) => this.Add(area, b =>
        {
            Ui.GameBox(b, area);
            Ui.Text(b, new Rectangle(area.X + 14, area.Y, area.Width - 74, area.Height), label, Theme.Text, bold: true);
            Ui.Check(b, area.Right - 50, area.Center.Y - 18, on);
        }, tap);
        Toggle(new Rectangle(x + third + 12, y, third, row), "Favorite", chest.Favorite, () => chest.Favorite = !chest.Favorite);
        Toggle(new Rectangle(x + (third + 12) * 2, y, third, row), "Hidden", chest.Hidden, () => chest.Hidden = !chest.Hidden);
        y += row;

        // Automate: three choices side by side
        if (automate)
        {
            y += 12 + 30;
            void Choice(int left, string label, string current, Action<string> set)
            {
                int cell = half / 3;
                var whole = new Rectangle(left, y, half, row);
                this.Add(Rectangle.Empty, b => Label(b, whole, label), () => { });
                foreach (var (index, key, text) in new[] { (0, "Allow", "Yes"), (1, "Prefer", "First"), (2, "Disable", "Never") })
                {
                    var area = new Rectangle(left + index * cell, y, cell - 4, row);
                    this.Add(area, b => Ui.Button(b, area, text, primary: current == key), () => set(key));
                }
            }
            if (chest.CanAutomateStore)
                Choice(x, "Automate: put items in", chest.AutomateStore, v => chest.AutomateStore = v);
            if (chest.CanAutomateTake)
                Choice(x + half + 16, "Automate: take items out", chest.AutomateTake, v => chest.AutomateTake = v);
            y += row;
        }

        y += 20;
        var reset = new Rectangle(x, y, 180, row);
        this.Add(reset, b => Ui.Button(b, reset, "Reset", text: Theme.Danger), () => chest.Reset());
        if (automate)
            this.Add(Rectangle.Empty, b => Ui.Text(b, new Rectangle(reset.Right + 12, y, inner - 384, row),
                "Automate picks this up tomorrow", Theme.Faint, center: true, scale: 0.8f), () => { });
        var done = new Rectangle(this.card.Right - 24 - 180, y, 180, row);
        this.Add(done, b => Ui.Button(b, done, "Done", primary: true), Done);
    }

    private void LayoutType()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-'";
        const int columns = 10;
        int cell = Math.Min(80, (this.panel.Width - Pad * 2) / columns), y = this.panel.Y + Pad + 84;
        int cellHeight = Math.Min(72, (this.panel.Bottom - Pad - y) / 5);
        int x = this.panel.Center.X - cell * columns / 2;
        this.card = new Rectangle(x, this.panel.Y + Pad, cell * columns - 6, 64);

        void Key(Rectangle area, string label, Action tap, bool primary = false) => this.Add(area, b => Ui.Button(b, area, label, primary), tap);
        for (int i = 0; i < letters.Length; i++)
        {
            char c = letters[i];
            Key(new Rectangle(x + i % columns * cell, y + i / columns * cellHeight, cell - 6, cellHeight - 6), c.ToString(), () => this.Type(c));
        }
        int row = y + 4 * cellHeight, quarter = cell * columns / 4;
        Key(new Rectangle(x, row, quarter - 6, cellHeight - 6), "Space", () => this.Type(' '));
        Key(new Rectangle(x + quarter, row, quarter - 6, cellHeight - 6), "Erase", () => { if (this.typed.Length > 0) this.typed = this.typed[..^1]; });
        Key(new Rectangle(x + quarter * 2, row, quarter - 6, cellHeight - 6), "Cancel", () => this.page = this.editing != null ? Page.Edit : Page.List);
        Key(new Rectangle(x + quarter * 3, row, quarter - 6, cellHeight - 6), "OK", () => this.Finish(this.typed), primary: true);
    }

    private void Add(Rectangle area, Action<SpriteBatch>? draw, Action tap) => this.buttons.Add((area, draw, tap));

    private Rectangle RowArea(int index) => new(this.list.X, this.list.Y + index * this.RowHeight - (int)this.state.Scroll, this.list.Width, this.RowHeight - Gap);
    private static Rectangle EditArea(Rectangle row) => new(row.Right - 68, row.Y + (row.Height - 64) / 2, 60, 64);
    private static Rectangle StarArea(Rectangle row) => new(row.Right - 132, row.Y + (row.Height - 64) / 2, 60, 64);
    private Rectangle GroupArea(int index) => new(this.sidebar.X, this.sidebar.Y + (index - this.state.FirstGroup) * GroupHeight, this.sidebar.Width, GroupHeight - 4);

    private float MaxScroll => Math.Max(0, this.shown.Count * this.RowHeight - Gap - this.list.Height);

    private void ClampScroll() => this.state.Scroll = Math.Clamp(this.state.Scroll, 0, this.MaxScroll);

    private void ResetScroll()
    {
        this.state.Scroll = 0;
        this.flingSpeed = 0;
    }

    private void ScrollBy(float pixels)
    {
        this.state.Scroll += pixels;
        this.ClampScroll();
    }

    /// <summary>The rows which show at least in part.</summary>
    private (int First, int Last) RowRange()
    {
        int first = Math.Max(0, (int)this.state.Scroll / this.RowHeight);
        int last = Math.Min(this.shown.Count - 1, ((int)this.state.Scroll + this.list.Height) / this.RowHeight);
        return (first, last);
    }

    /*********
    ** Input
    *********/
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // act when the finger lifts, so a drag can scroll without opening anything
        if (this.keyboard != null || this.touch.Active)
            return;

        this.touch.Press(x, y);
        this.flingSpeed = 0;   // a touch stops a fling
        this.sawFingerDown = false;
        this.ticksSincePress = 0;
    }

    public override void leftClickHeld(int x, int y)
    {
        if (!this.touch.Active)
            return;

        if (this.page != Page.List)
            return;

        // drag whichever column the finger started in
        bool onGroups = this.touch.StartX < this.list.X;
        if (onGroups)
        {
            int rows = this.touch.Move(x, y, GroupHeight);
            this.state.FirstGroup = TouchScroll.Clamp(this.state.FirstGroup + rows, this.GroupCount, this.VisibleGroups);
        }
        else
            this.ScrollBy(this.touch.Drag(x, y));
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);   // a drag stays a drag even if no movement was reported until now
        this.EndTouch();
    }

    private void EndTouch()
    {
        float fling = this.touch.StartX < this.list.X ? 0 : this.touch.FlingSpeed;
        if (this.touch.Release())
            this.Tap(this.touch.StartX, this.touch.StartY);
        else
            this.flingSpeed = Math.Clamp(fling, -90, 90);
    }

    private void Tap(int x, int y)
    {
        foreach (var button in this.buttons)
        {
            if (!button.Area.Contains(x, y))
                continue;

            Game1.playSound("smallSelect");
            button.Tap();
            this.Layout();
            return;
        }

        if (this.page != Page.List)
            return;

        if (this.sidebar.Contains(x, y))
        {
            for (int i = this.state.FirstGroup; i < Math.Min(this.GroupCount, this.state.FirstGroup + this.VisibleGroups); i++)
            {
                if (!this.GroupArea(i).Contains(x, y))
                    continue;

                this.state.FavoritesOnly = i == 1;
                this.state.Group = i >= 2 ? this.groups[i - 2] : null;
                this.state.Search = "";
                this.ResetScroll();
                Game1.playSound("smallSelect");
                this.Filter();
                return;
            }
            return;
        }

        if (!this.list.Contains(x, y))
            return;

        (int firstRow, int lastRow) = this.RowRange();
        for (int i = firstRow; i <= lastRow; i++)
        {
            Rectangle row = this.RowArea(i);
            if (!row.Contains(x, y))
                continue;

            ChestEntry chest = this.shown[i];
            if (EditArea(row).Contains(x, y))
            {
                Game1.playSound("smallSelect");
                this.editing = chest;
                this.page = Page.Edit;
                this.Layout();
            }
            else if (StarArea(row).Contains(x, y))
            {
                chest.Favorite = !chest.Favorite;   // stays in place until the list is next rebuilt
                Game1.playSound(chest.Favorite ? "coin" : "cancel");
                if (this.state.FavoritesOnly)
                    this.Filter();
            }
            else
                this.open(chest);
            return;
        }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction)
    {
        if (this.page == Page.List)
            this.ScrollBy(direction > 0 ? -this.RowHeight : this.RowHeight);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.Layout();

    public override void update(GameTime time)
    {
        base.update(time);

        // keep gliding after a flick, slowing down like the game's own lists
        if (this.page == Page.List && !this.touch.Active && Math.Abs(this.flingSpeed) > 0.4f)
        {
            float before = this.state.Scroll;
            this.ScrollBy(this.flingSpeed);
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
            if (done.IsFaulted)
                this.UseLetterPad();
            else if (!done.IsCanceled && done.Result != null)
                this.Finish(done.Result);
        }
    }

    /*********
    ** Typing
    *********/
    /// <summary>Open the phone's keyboard, or the built-in letter pad if this game build has none.</summary>
    private void Ask(string title, string current, Action<string> onDone)
    {
        this.apply = onDone;
        this.typed = current;
        try
        {
            var show = typeof(Vector2).Assembly
                .GetType("Microsoft.Xna.Framework.Input.KeyboardInput")
                ?.GetMethod("Show", new[] { typeof(string), typeof(string), typeof(string), typeof(bool) });
            this.keyboard = show?.Invoke(null, new object[] { title, "", current, false }) as Task<string>;
        }
        catch (Exception)
        {
            this.keyboard = null;
        }

        if (this.keyboard == null)
            this.UseLetterPad();
    }

    private void UseLetterPad()
    {
        this.page = Page.Type;
        this.Layout();
    }

    private void Type(char c)
    {
        if (this.typed.Length < 24)
            this.typed += c;
    }

    private void Finish(string text)
    {
        // the game font can't draw every character (e.g. emoji)
        string clean = new(text.Trim().Where(c => Game1.smallFont.Characters.Contains(c)).Take(24).ToArray());
        this.apply?.Invoke(clean);
        this.page = this.editing != null ? Page.Edit : Page.List;
        if (this.page == Page.List)
            this.Filter();
        else
            this.Layout();
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        if (this.page != Page.Edit)
            Ui.Panel(b, this.panel);   // the edit page is just its card

        if (this.page == Page.List)
        {
            this.DrawHeader(b);
            this.DrawGroups(b);
            this.DrawRows(b);
        }
        else if (this.page == Page.Edit && this.editing is ChestEntry chest)
        {
            Ui.Card(b, this.card, Theme.Surface);
            var tile = new Rectangle(this.card.X + 24, this.card.Y + 24, 72, 72);
            DrawTile(b, chest, tile, 1f, true);
            int textX = tile.Right + 16, textWidth = this.card.Right - 96 - textX;
            Ui.Text(b, new Rectangle(textX, tile.Y + 2, textWidth, 38), chest.Name, Theme.Text, bold: true, scale: 1.15f);
            Ui.Text(b, new Rectangle(textX, tile.Y + 40, textWidth, 30), $"{chest.Place}  -  {Count(chest, chest.Items.Count)}", Theme.Muted, bold: true, scale: 0.85f);
        }
        else if (this.page == Page.Type)
        {
            Ui.Card(b, this.card, Theme.Surface, Theme.Accent);
            Ui.Text(b, new Rectangle(this.card.X + 16, this.card.Y, this.card.Width - 32, this.card.Height), this.typed + "_", Theme.Text, bold: true);
        }

        foreach (var button in this.buttons)
            button.Draw?.Invoke(b);   // areas with nothing to draw only take taps
    }

    private void DrawHeader(SpriteBatch b)
    {
        int x = this.sidebar.X + 6, y = this.panel.Y + Pad;
        SpriteText.drawString(b, "Storage", x, y - 6);
        Ui.Text(b, new Rectangle(x, y + 32, this.sidebar.Width, 26), this.Summary(), Theme.Muted, scale: 0.82f);
        Ui.Fill(b, new Rectangle(this.sidebar.Right + Pad / 2 + 4, this.panel.Y + Pad, 4, this.panel.Height - Pad * 2), Theme.Border);

        // the search box
        bool searching = this.state.Search.Length > 0;
        Ui.GameBox(b, this.search, searching ? Ui.GoldTint : Color.White);
        Ui.Draw(b, Icon.Search, new Rectangle(this.search.X + 16, this.search.Center.Y - 12, 24, 24), Theme.Muted);
        Ui.Text(b, new Rectangle(this.search.X + 52, this.search.Y, this.search.Width - 52 - TopBar, this.search.Height),
            searching ? this.state.Search : "Find an item or chest", searching ? Theme.Text : Theme.Faint, bold: searching);
        if (searching)
            Ui.Draw(b, Icon.Clear, new Rectangle(this.search.Right - 42, this.search.Center.Y - 14, 28, 28), Theme.Muted);
    }

    private void DrawGroups(SpriteBatch b)
    {
        for (int i = this.state.FirstGroup; i < Math.Min(this.GroupCount, this.state.FirstGroup + this.VisibleGroups); i++)
        {
            string label = i == 0 ? "All" : i == 1 ? "Favorites" : this.groups[i - 2];
            bool selected = this.state.Search.Length == 0 && (i == 0
                ? !this.state.FavoritesOnly && this.state.Group == null
                : i == 1 ? this.state.FavoritesOnly : this.state.Group == this.groups[i - 2]);
            Rectangle area = this.GroupArea(i);
            if (selected)
            {
                Ui.GameBox(b, area, Ui.GoldTint);
            }

            int count = this.all.Count(p => (this.state.ShowHidden || !p.Hidden) && (i == 0 || (i == 1 ? p.Favorite : p.Group == label)));
            Ui.Text(b, new Rectangle(area.X + 16, area.Y, area.Width - 70, area.Height), label, selected ? Theme.Text : Theme.Muted, bold: true, scale: 0.92f);
            Ui.Text(b, new Rectangle(area.Right - 54, area.Y, 42, area.Height), count.ToString(), Theme.Faint, right: true, scale: 0.82f);
        }
    }

    private static string Count(ChestEntry chest, int count)
    {
        int capacity = chest.Capacity();
        return capacity > 0 ? $"{count}/{capacity}" : count == 1 ? "1 item" : $"{count} items";
    }

    /// <summary>The storage's picture on a rounded tile; a painted chest tints the tile and its edge.</summary>
    private static void DrawTile(SpriteBatch b, ChestEntry chest, Rectangle tile, float opacity, bool showPaint)
    {
        if (showPaint && chest.Tint() is Color paint)
            Ui.Card(b, tile, Theme.Mix(Theme.Raised, paint, 0.35f), Theme.Mix(paint, Theme.Text, 0.15f));
        else
            Ui.Card(b, tile, Theme.Raised);
        chest.DrawIcon(b, new Rectangle(tile.Center.X - 30, tile.Center.Y - 30, 60, 60), opacity);
    }

    private void DrawRows(SpriteBatch b)
    {
        if (this.shown.Count == 0)
        {
            Ui.Text(b, new Rectangle(this.list.X, this.list.Y, this.list.Width, this.RowHeight),
                this.state.Search.Length > 0 ? "No matches. Try fewer letters." : "Nothing stored here yet", Theme.Muted, bold: true, center: true);
            return;
        }

        // rows slide under the edges of the list, so clip to it like the game's own lists do
        Rectangle oldClip = b.GraphicsDevice.ScissorRectangle;
        b.End();
        b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(this.list, new Rectangle(0, 0, this.width, this.height));
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ClipState);
        try
        {
            (int firstRow, int lastRow) = this.RowRange();
            for (int i = firstRow; i <= lastRow; i++)
                this.DrawRow(b, i);
        }
        finally
        {
            b.End();
            b.GraphicsDevice.ScissorRectangle = oldClip;
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
        }
    }

    private static readonly RasterizerState ClipState = new() { ScissorTestEnable = true };

    private void DrawRow(SpriteBatch b, int i)
    {
        {
            ChestEntry chest = this.shown[i];
            Rectangle row = this.RowArea(i);
            float opacity = chest.Hidden ? 0.45f : 1f;

            // a painted chest shows its colour the way the player picked
            Color? paint = this.paintLook == "Plain" ? null : chest.Tint();
            if (paint is Color tinted && this.paintLook == "Coloured edge")
            {
                Ui.GameBox(b, row, Color.White * 0.6f);
                var edge = new Rectangle(row.X + 8, row.Y + 8, row.Width - 16, row.Height - 16);
                Ui.Fill(b, new Rectangle(edge.X, edge.Y, edge.Width, 4), tinted);
                Ui.Fill(b, new Rectangle(edge.X, edge.Bottom - 4, edge.Width, 4), tinted);
                Ui.Fill(b, new Rectangle(edge.X, edge.Y, 4, edge.Height), tinted);
                Ui.Fill(b, new Rectangle(edge.Right - 4, edge.Y, 4, edge.Height), tinted);
            }
            else if (paint is Color wash)
                Ui.GameBox(b, row, Color.Lerp(Color.White, wash, 0.4f) * 0.85f);
            else if (this.IsLast(chest) && this.state.Search.Length == 0)
                Ui.GameBox(b, row, Ui.GoldTint);   // the one used last
            else
                Ui.GameBox(b, row, Color.White * 0.6f);

            var tile = new Rectangle(row.X + 12, row.Center.Y - 36, 72, 72);
            DrawTile(b, chest, tile, opacity, this.paintLook != "Plain");

            var items = chest.Items;
            Search.Result? result = this.state.Search.Length > 0 ? this.results.GetValueOrDefault(chest) : null;
            int textX = tile.Right + 14, end = StarArea(row).X - Gap;
            int textWidth = Math.Clamp((end - textX) * 2 / 5, 180, 290);
            string detail = result is { Count: > 0 } ? $"{result.Count} found" : Count(chest, items.Count);
            Ui.Text(b, new Rectangle(textX, row.Center.Y - 36, textWidth, 38), chest.Name, Theme.Text, bold: true, opacity: opacity);
            int detailWidth = Math.Min(Ui.TextWidth(detail, 0.82f), textWidth);
            Ui.Text(b, new Rectangle(textX, row.Center.Y + 4, textWidth - detailWidth - 14, 30), chest.Place, Theme.Muted, bold: true, scale: 0.82f, opacity: opacity);
            int placeWidth = Math.Min(Ui.TextWidth(chest.Place, 0.82f), textWidth - detailWidth - 14);
            Ui.Text(b, new Rectangle(textX + placeWidth + 14, row.Center.Y + 4, detailWidth + 1, 30), detail,
                result is { Count: > 0 } ? Theme.Accent : Theme.Faint, bold: true, scale: 0.82f, opacity: opacity);

            // contents preview; search hits come first
            var preview = items.Select((item, index) => (Item: item, Hit: result?.Items.Contains(index) == true))
                .OrderByDescending(p => p.Hit)
                .ToList();
            int previewX = textX + textWidth + 12;
            const int slot = 58;
            int slots = Math.Max(0, (end - previewX) / slot);
            bool more = preview.Count > slots;
            if (more)
                slots = Math.Max(0, (end - previewX - 52) / slot);
            for (int s = 0; s < Math.Min(slots, preview.Count); s++)
            {
                var area = new Rectangle(previewX + s * slot, row.Center.Y - 27, 54, 54);
                if (preview[s].Hit)
                    Ui.Card(b, area, Theme.Selected, Theme.Accent);
                else
                    Ui.Round(b, area, Theme.Text * 0.07f);
                Ui.Item(b, preview[s].Item, area.X + 3, area.Y + 3, 48, opacity);
            }
            if (more)
                Ui.Text(b, new Rectangle(previewX + slots * slot, row.Y, 52, row.Height), $"+{preview.Count - slots}", Theme.Faint, bold: true, scale: 0.82f);
            if (items.Count == 0)
                Ui.Text(b, new Rectangle(previewX, row.Y, Math.Max(0, end - previewX), row.Height), "Empty", Theme.Faint, scale: 0.85f);

            Ui.IconButton(b, StarArea(row), chest.Favorite ? Icon.Star : Icon.StarOutline, chest.Favorite ? Theme.Accent : Theme.Faint, 36);
            Ui.IconButton(b, EditArea(row), Icon.Pencil, Theme.Muted);
        }
    }
}
