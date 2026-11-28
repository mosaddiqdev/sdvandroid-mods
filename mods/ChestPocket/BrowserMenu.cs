using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>What the browser remembers between openings.</summary>
internal class BrowserState
{
    public string? Group;          // null = all
    public bool FavoritesOnly;
    public bool ShowHidden;
    public string Search = "";
    public int FirstRow, FirstGroup;
}

/// <summary>The full-screen chest list. It's a normal game menu, so the game itself reports where taps land.</summary>
internal class BrowserMenu : IClickableMenu
{
    private enum Page { List, Edit, Type }

    private const int Margin = 8, Pad = 20, TopBar = 72, MinRowHeight = 112, GroupHeight = 68, ArrowWidth = 72;

    private readonly BrowserState state;
    private readonly Action<ChestEntry> open;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();
    private readonly List<(Rectangle Area, string Label, bool Selected, Action Tap)> buttons = new();

    private List<ChestEntry> all = new();
    private List<ChestEntry> shown = new();
    private List<string> groups = new();   // sidebar entries after "All" and "Favorites"
    private Page page = Page.List;
    private ChestEntry? editing;
    private readonly Dictionary<ChestEntry, Search.Result> results = new();
    private bool closeMatches;
    private Rectangle panel, sidebar, list;

    private bool sawFingerDown;
    private int ticksSincePress;

    private Task<string>? keyboard;
    private Action<string>? apply;
    private string typed = "";

    public BrowserMenu(BrowserState state, Action<ChestEntry> open, Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.state = state;
        this.open = open;
        this.fingerDown = fingerDown;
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
            this.shown = visible.Where(p => (!this.state.FavoritesOnly || p.Favorite) && (this.state.Group == null || p.Group == this.state.Group)).ToList();
        this.Layout();
    }

    /// <summary>The heading above the groups; while searching, how much was found.</summary>
    private string Heading()
    {
        if (this.state.Search.Length == 0)
            return $"Storage ({this.shown.Count})";

        int total = this.results.Values.Sum(p => p.Count);
        if (this.closeMatches)
            return $"Close ({this.shown.Count})";
        return total > 0 ? $"{total} in {this.shown.Count}" : $"Found ({this.shown.Count})";
    }

    private void Layout()
    {
        this.buttons.Clear();
        this.width = UiView.Rect.Width;
        this.height = UiView.Rect.Height;
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad;
        int body = top + TopBar, bodyHeight = this.panel.Bottom - Pad - body;

        int sideWidth = Math.Clamp(this.panel.Width / 5, 160, 280);
        this.sidebar = new Rectangle(left, body, sideWidth, bodyHeight);
        this.list = new Rectangle(this.sidebar.Right + 12, body, right - this.sidebar.Right - 12 - ArrowWidth - 8, bodyHeight);

        this.state.FirstRow = TouchScroll.Clamp(this.state.FirstRow, this.shown.Count, this.VisibleRows);
        this.state.FirstGroup = TouchScroll.Clamp(this.state.FirstGroup, this.GroupCount, this.VisibleGroups);

        if (this.page == Page.List)
        {
            this.Add(new Rectangle(right - 64, top, 64, 64), "X", () => this.exitThisMenu());
            this.Add(new Rectangle(right - 64 - 188, top, 180, 64), this.state.ShowHidden ? "Hidden: On" : "Hidden: Off",
                () => { this.state.ShowHidden = !this.state.ShowHidden; this.Filter(); }, this.state.ShowHidden);

            bool searching = this.state.Search.Length > 0;
            int searchRight = right - 64 - 188 - 8;
            if (searching)
            {
                this.Add(new Rectangle(searchRight - 120, top, 112, 64), "Clear", () => { this.state.Search = ""; this.state.FirstRow = 0; this.Filter(); });
                searchRight -= 120;
            }
            this.Add(new Rectangle(this.list.X, top, searchRight - this.list.X - 8, 64), searching ? $"Search: {this.state.Search}" : "Search items or names",
                () => this.Ask("Search", this.state.Search, text => { this.state.Search = text; this.state.FirstRow = 0; }), searching);

            int arrowX = right - ArrowWidth;
            this.Add(new Rectangle(arrowX, body, ArrowWidth, 96), "Up", () => this.ScrollList(-this.VisibleRows));
            this.Add(new Rectangle(arrowX, body + bodyHeight - 96, ArrowWidth, 96), "Down", () => this.ScrollList(this.VisibleRows));
        }
        else if (this.page == Page.Edit && this.editing is ChestEntry chest)
        {
            int w = Math.Min(640, this.panel.Width - Pad * 2), x = this.panel.Center.X - w / 2, y = top + 84, half = (w - 8) / 2;
            int h = Math.Clamp((this.panel.Bottom - Pad - y) / 4, 56, 88);
            this.Add(new Rectangle(x, y, w, h - 8), $"Name: {chest.Name}", () => this.Ask("Name", chest.Name, text => chest.Name = text));
            this.Add(new Rectangle(x, y + h, w, h - 8), $"Group: {chest.Group}", () => this.Ask("Group (empty = location)", chest.Group, text => chest.Group = text));
            this.Add(new Rectangle(x, y + h * 2, half, h - 8), chest.Favorite ? "Favorite: Yes" : "Favorite: No", () => chest.Favorite = !chest.Favorite, chest.Favorite);
            this.Add(new Rectangle(x + half + 8, y + h * 2, half, h - 8), chest.Hidden ? "Hidden: Yes" : "Hidden: No", () => chest.Hidden = !chest.Hidden, chest.Hidden);
            this.Add(new Rectangle(x, y + h * 3, half, h - 8), "Reset", () => chest.Reset());
            this.Add(new Rectangle(x + half + 8, y + h * 3, half, h - 8), "Done", () => { this.page = Page.List; this.editing = null; this.Refresh(); });
        }
        else if (this.page == Page.Type)
        {
            const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-'";
            int columns = 10, cell = Math.Min(80, (this.panel.Width - Pad * 2) / columns), y = top + 84;
            int cellHeight = Math.Min(72, (this.panel.Bottom - Pad - y) / 5);
            int x = this.panel.Center.X - cell * columns / 2;
            for (int i = 0; i < letters.Length; i++)
            {
                char c = letters[i];
                this.Add(new Rectangle(x + i % columns * cell, y + i / columns * cellHeight, cell - 4, cellHeight - 4), c.ToString(), () => this.Type(c));
            }
            int row = y + 4 * cellHeight, quarter = cell * columns / 4;
            this.Add(new Rectangle(x, row, quarter - 4, cellHeight - 4), "Space", () => this.Type(' '));
            this.Add(new Rectangle(x + quarter, row, quarter - 4, cellHeight - 4), "Erase", () => { if (this.typed.Length > 0) this.typed = this.typed[..^1]; });
            this.Add(new Rectangle(x + quarter * 2, row, quarter - 4, cellHeight - 4), "Cancel", () => this.page = this.editing != null ? Page.Edit : Page.List);
            this.Add(new Rectangle(x + quarter * 3, row, quarter - 4, cellHeight - 4), "OK", () => this.Finish(this.typed));
        }
    }

    private void Add(Rectangle area, string label, Action tap, bool selected = false) => this.buttons.Add((area, label, selected, tap));

    private Rectangle RowArea(int index) => new(this.list.X, this.list.Y + (index - this.state.FirstRow) * this.RowHeight, this.list.Width, this.RowHeight - 8);
    private static Rectangle StarArea(Rectangle row) => new(row.Right - 168, row.Y, 72, row.Height);
    private static Rectangle EditArea(Rectangle row) => new(row.Right - 92, row.Y + (row.Height - 64) / 2, 80, 64);
    private Rectangle GroupArea(int index) => new(this.sidebar.X, this.sidebar.Y + (index - this.state.FirstGroup) * GroupHeight, this.sidebar.Width, GroupHeight - 8);

    private void ScrollList(int rows) => this.state.FirstRow = TouchScroll.Clamp(this.state.FirstRow + rows, this.shown.Count, this.VisibleRows);

    /*********
    ** Input
    *********/
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // act when the finger lifts, so a drag can scroll without opening anything
        if (this.keyboard != null || this.touch.Active)
            return;

        this.touch.Press(x, y);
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
        int rows = this.touch.Move(x, y, onGroups ? GroupHeight : this.RowHeight);
        if (onGroups)
            this.state.FirstGroup = TouchScroll.Clamp(this.state.FirstGroup + rows, this.GroupCount, this.VisibleGroups);
        else
            this.ScrollList(rows);
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);   // a drag stays a drag even if no movement was reported until now
        this.EndTouch();
    }

    private void EndTouch()
    {
        if (this.touch.Release())
            this.Tap(this.touch.StartX, this.touch.StartY);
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
                this.state.FirstRow = 0;
                Game1.playSound("smallSelect");
                this.Filter();
                return;
            }
            return;
        }

        for (int i = this.state.FirstRow; i < Math.Min(this.shown.Count, this.state.FirstRow + this.VisibleRows); i++)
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
            this.ScrollList(direction > 0 ? -1 : 1);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.Layout();

    public override void update(GameTime time)
    {
        base.update(time);

        // backup in case the game doesn't report the finger lifting
        if (this.touch.Active)
        {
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
        Ui.Panel(b, this.panel);
        int top = this.panel.Y + Pad;

        if (this.page == Page.List)
        {
            Ui.Text(b, new Rectangle(this.sidebar.X + 8, top, this.sidebar.Width - 8, 64), this.Heading());
            this.DrawGroups(b);
            this.DrawRows(b);
        }
        else
        {
            string title = this.page == Page.Type ? this.typed + "_" : $"{this.editing?.Name}  -  {this.editing?.Place}";
            Ui.Text(b, new Rectangle(this.panel.X + Pad, top, this.panel.Width - Pad * 2, 64), title, center: true);
        }

        foreach (var button in this.buttons)
        {
            if (button.Label is "Up" or "Down")
            {
                Ui.Box(b, button.Area);
                Ui.Arrow(b, button.Area, button.Label == "Up");
            }
            else
                Ui.Button(b, button.Area, button.Label, button.Selected);
        }
    }

    private void DrawGroups(SpriteBatch b)
    {
        for (int i = this.state.FirstGroup; i < Math.Min(this.GroupCount, this.state.FirstGroup + this.VisibleGroups); i++)
        {
            string label = i == 0 ? "All" : i == 1 ? "Favorites" : this.groups[i - 2];
            bool selected = this.state.Search.Length == 0 && (i == 0
                ? !this.state.FavoritesOnly && this.state.Group == null
                : i == 1 ? this.state.FavoritesOnly : this.state.Group == this.groups[i - 2]);
            Ui.Button(b, this.GroupArea(i), label, selected);
        }
    }

    private void DrawRows(SpriteBatch b)
    {
        if (this.shown.Count == 0)
        {
            Ui.Text(b, new Rectangle(this.list.X, this.list.Y, this.list.Width, this.RowHeight),
                this.state.Search.Length > 0 ? "Nothing found" : "Nothing stored here yet", center: true);
            return;
        }

        for (int i = this.state.FirstRow; i < Math.Min(this.shown.Count, this.state.FirstRow + this.VisibleRows); i++)
        {
            ChestEntry chest = this.shown[i];
            Rectangle row = this.RowArea(i);
            float opacity = chest.Hidden ? 0.5f : 1f;
            Ui.Box(b, row);

            // a painted chest colours its whole row
            if (chest.Tint() is Color paint)
                Ui.Fill(b, new Rectangle(row.X + 8, row.Y + 8, row.Width - 16, row.Height - 16), paint * (0.4f * opacity));
            chest.DrawIcon(b, new Rectangle(row.X + 14, row.Y + (row.Height - 64) / 2, 64, 64), opacity);

            int textX = row.X + 88, textWidth = StarArea(row).X - textX - 8;
            var items = chest.Items;
            int capacity = chest.Capacity();
            Ui.Text(b, new Rectangle(textX, row.Y + 8, textWidth, 36), chest.Name, opacity: opacity);
            Search.Result? result = this.state.Search.Length > 0 ? this.results.GetValueOrDefault(chest) : null;
            string detail = result is { Count: > 0 } ? $"{result.Count} found" : capacity > 0 ? $"{items.Count}/{capacity}" : $"{items.Count}";
            Ui.Text(b, new Rectangle(textX + textWidth / 2, row.Y + 8, textWidth / 2, 36), $"{chest.Place}  {detail}", scale: 0.75f, opacity: 0.7f);

            // contents preview; search hits come first
            var preview = items.Select((item, index) => (Item: item, Hit: result?.Items.Contains(index) == true))
                .OrderByDescending(p => p.Hit)
                .ToList();
            int slots = Math.Max(0, textWidth / 60);
            for (int s = 0; s < Math.Min(slots, preview.Count); s++)
            {
                if (preview[s].Hit)
                    Ui.Fill(b, new Rectangle(textX + s * 60, row.Y + 46, 58, 58), Ui.Selected * 0.8f);
                Ui.Item(b, preview[s].Item, textX + s * 60 + 3, row.Y + 49, 52, opacity);
            }
            if (items.Count == 0)
                Ui.Text(b, new Rectangle(textX, row.Y + 52, textWidth, 48), "Empty", opacity: 0.6f);

            Ui.Star(b, StarArea(row), chest.Favorite);
            Ui.Button(b, EditArea(row), "Edit");
        }
    }
}
