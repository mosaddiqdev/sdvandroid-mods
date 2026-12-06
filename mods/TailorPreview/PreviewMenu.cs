using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.Crafting;
using StardewValley.Menus;
using StardewValley.Objects;

namespace TailorPreview;

/// <summary>What the screen remembers while the game runs.</summary>
internal class PreviewState
{
    public Kind Kind = Kind.Shirts;
    public string Search = "";
    public string? Selected;
    public float Scroll;
    public bool Elsewhere;   // clothes from other places, not the sewing machine
    public Entry? Hat, Shirt, Pants;   // what you picked so far, worn together in the preview
}

/// <summary>
/// Everything the sewing machine can make, on your own character, and what it takes. Three flat columns on the game's frame:
/// the list, the preview, and how to make it.
/// </summary>
internal class PreviewMenu : IClickableMenu
{
    private const int Margin = 8, Pad = 32, BarHeight = 60, Gap = 20, RowHeight = 76;
    private static readonly RasterizerState ClipState = new() { ScissorTestEnable = true };

    private record Need(string Phrase, List<(string Id, int Count, bool Own)> Items, int Have, string? Exact);
    private record Plan(List<Need> Needs, bool SpendsSecond, int Pool);

    private readonly PreviewState state;
    private readonly Action<Entry> choose;
    private readonly bool canChoose;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();
    private readonly List<Entry> sewing;
    private List<Entry>? elsewhere;
    private RenderTarget2D? stage;
    private readonly List<(bool Elsewhere, Rectangle Rect)> modes = new();
    private List<Entry> all => this.state.Elsewhere ? (this.elsewhere ??= Catalog.BuildElsewhere(this.sewing)) : this.sewing;

    private int bodyTop, bodyBottom;
    private Rectangle? bounds;
    private readonly Dictionary<string, bool> ready = new();
    private Rectangle panel, close, searchBox, list, preview, recipe, back, action;
    private readonly List<(Kind Kind, Rectangle Rect)> tabs = new();
    private List<Entry> shown = new();
    private List<Plan> plans = new();
    private Entry? selected;
    private Farmer? fake;
    private int facing = 2;
    private float flingSpeed;
    private bool sawFingerDown;
    private int ticksSincePress;
    private Task<string>? keyboard;

    public PreviewMenu(PreviewState state, Action<Entry> choose, bool canChoose, Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.state = state;
        this.choose = choose;
        this.canChoose = canChoose;
        this.fingerDown = fingerDown;
        Catalog.ResetHave();
        this.sewing = Catalog.Build();
        if (!this.all.Any(e => e.Kind == this.state.Kind) && this.all.Count > 0)
            this.state.Kind = this.all[0].Kind;
        this.Layout();
        this.Filter(keepSelection: true);
    }

    /*********
    ** Layout
    *********/
    private float MaxScroll => Math.Max(0, this.shown.Count * RowHeight - this.list.Height);
    private void ClampScroll() => this.state.Scroll = Math.Clamp(this.state.Scroll, 0, this.MaxScroll);

    private void Layout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad;
        this.close = new Rectangle(right - 56, top, 56, 56);

        this.modes.Clear();
        int mx = this.close.X - 24;
        foreach (var (name, other) in new[] { ("Elsewhere", true), ("Sewing", false) })
        {
            int w = Ui.TextWidth(name, 1.05f) + 44;
            mx -= w;
            this.modes.Add((other, new Rectangle(mx, top + 2, w, 52)));
        }

        int barTop = this.panel.Bottom - Pad - BarHeight;
        this.bodyTop = top + 56 + 14 + 18;
        this.bodyBottom = barTop - Gap - 14;
        int bodyHeight = this.bodyBottom - this.bodyTop;
        int inner = right - left;
        int listWidth = inner * 34 / 100, previewWidth = inner * 31 / 100;

        // tabs and search belong to the list, so they sit on top of it
        this.tabs.Clear();
        int x = left;
        foreach (Kind kind in Enum.GetValues<Kind>())
        {
            int count = this.all.Count(e => e.Kind == kind);
            if (count == 0)
                continue;
            int w = Ui.TextWidth(kind.ToString(), 1.05f) + Ui.TextWidth(count.ToString(), 0.8f) + 44;
            this.tabs.Add((kind, new Rectangle(x, this.bodyTop, w, 52)));
            x += w + 4;
        }
        this.searchBox = new Rectangle(left, this.bodyTop + 62, listWidth, 52);
        int listTop = this.searchBox.Bottom + 12;
        this.list = new Rectangle(left, listTop, listWidth, this.bodyBottom - listTop);
        this.preview = new Rectangle(left + listWidth + 40, this.bodyTop, previewWidth - 40, bodyHeight);
        this.recipe = new Rectangle(this.preview.Right + 40, this.bodyTop, right - this.preview.Right - 40, bodyHeight);

        int buttonWidth = Math.Clamp(inner / 5, 180, 260);
        this.action = new Rectangle(right - buttonWidth, barTop, buttonWidth, BarHeight);
        this.back = new Rectangle(this.action.X - 20 - 140, barTop, 140, BarHeight);
        this.ClampScroll();
    }

    /*********
    ** The list and the choice
    *********/
    private void Filter(bool keepSelection)
    {
        string text = this.state.Search.Trim();
        this.shown = this.all.Where(e => e.Kind == this.state.Kind
                && (text.Length == 0 || e.Name.Contains(text, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        this.ClampScroll();

        Entry? want = keepSelection ? this.shown.FirstOrDefault(e => e.Id == this.state.Selected) : null;
        this.Select(want ?? this.shown.FirstOrDefault(), pick: false);
    }

    private void Select(Entry? entry, bool pick)
    {
        this.selected = entry;
        this.state.Selected = entry?.Id;
        this.plans = new List<Plan>();
        if (entry == null)
            return;

        foreach (var recipe in this.state.Elsewhere ? Enumerable.Empty<TailorItemRecipe>() : entry.Recipes.Take(2))
        {
            var needs = new List<Need> { this.MakeNeed(recipe.FirstItemTags), this.MakeNeed(recipe.SecondItemTags) };
            this.plans.Add(new Plan(needs, recipe.SpendRightItem, Catalog.Pool(recipe).Count));
        }
        if (pick)
            this.SetPick(entry, entry);
        this.Wear(entry);
    }

    private void SetPick(Entry entry, Entry? value)
    {
        switch (entry.Kind)
        {
            case Kind.Hats: this.state.Hat = value; break;
            case Kind.Shirts: this.state.Shirt = value; break;
            case Kind.Pants: this.state.Pants = value; break;
        }
    }

    private Need MakeNeed(IList<string>? tags)
    {
        var owned = Catalog.Owned(tags);
        var items = owned.Take(6).Select(p => (p.Id, p.Count, true)).ToList();
        if (items.Count < 4)
        {
            foreach (string id in Catalog.Suggest(tags))
            {
                if (items.Count >= 6)
                    break;
                if (items.All(i => i.Id != id))
                    items.Add((id, 0, false));
            }
        }
        return new Need(Catalog.Phrase(tags), items, owned.Sum(p => p.Count), Catalog.ExactId(tags));
    }

    /// <summary>Your own character, wearing the picked item over what you wear now.</summary>
    private void Wear(Entry entry)
    {
        try
        {
            this.fake ??= Game1.player.CreateFakeEventFarmer();
            Farmer me = Game1.player;
            this.fake.shirtItem.Value = me.shirtItem.Value;
            this.fake.pantsItem.Value = me.pantsItem.Value;
            this.fake.hat.Value = me.hat.Value;
            if (this.state.Shirt?.Item is Clothing shirt)
                this.fake.shirtItem.Value = shirt;
            if (this.state.Pants?.Item is Clothing pants)
                this.fake.pantsItem.Value = pants;
            if (this.state.Hat?.Item is Hat hat)
                this.fake.hat.Value = hat;
            this.fake.FarmerRenderer.MarkSpriteDirty();
        }
        catch (Exception ex)
        {
            ModEntry.Log("Couldn't dress the preview: " + ex.Message);
            this.fake = null;
        }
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
        if (this.touch.Active && this.list.Contains(this.touch.StartX, this.touch.StartY))
            this.Scroll(this.touch.Drag(x, y));
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);
        this.EndTouch();
    }

    private void EndTouch()
    {
        float fling = this.list.Contains(this.touch.StartX, this.touch.StartY) ? this.touch.FlingSpeed : 0;
        if (this.touch.Release())
            this.Tap(this.touch.StartX, this.touch.StartY);
        else
            this.flingSpeed = Math.Clamp(fling, -90, 90);
    }

    private void Scroll(float pixels) => this.state.Scroll = Math.Clamp(this.state.Scroll + pixels, 0, this.MaxScroll);

    private void Tap(int x, int y)
    {
        if (this.close.Contains(x, y) || this.back.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu(false);
            return;
        }

        foreach (var (other, rect) in this.modes)
        {
            if (rect.Contains(x, y) && other != this.state.Elsewhere)
            {
                Game1.playSound("smallSelect");
                this.state.Elsewhere = other;
                this.state.Scroll = 0;
                this.Layout();
                if (!this.all.Any(e => e.Kind == this.state.Kind) && this.all.Count > 0)
                    this.state.Kind = this.all[0].Kind;
                this.Filter(keepSelection: true);
                return;
            }
        }

        if (this.action.Contains(x, y) && this.selected != null && !this.state.Elsewhere)
        {
            Game1.playSound("select");
            this.choose(this.selected);
            this.exitThisMenu(false);
            return;
        }

        foreach (var (kind, rect) in this.tabs)
        {
            if (rect.Contains(x, y) && kind != this.state.Kind)
            {
                Game1.playSound("smallSelect");
                this.state.Kind = kind;
                this.state.Scroll = 0;
                this.Filter(keepSelection: false);
                return;
            }
        }

        if (this.searchBox.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            if (this.state.Search.Length > 0 && x > this.searchBox.Right - 56)
            {
                this.state.Search = "";
                this.Filter(keepSelection: true);
            }
            else
                this.AskSearch();
            return;
        }

        foreach (var (rect, label, pick) in this.OutfitSlots())
        {
            if (pick == null || !rect.Contains(x, y))
                continue;
            Game1.playSound("trashcan");
            this.SetPick(pick, null);
            this.Wear(this.selected ?? pick);
            return;
        }

        if (this.preview.Contains(x, y))
        {
            this.facing = this.facing switch { 2 => 1, 1 => 0, 0 => 3, _ => 2 };   // down, right, up, left
            Game1.playSound("shiny4");
            return;
        }

        if (this.list.Contains(x, y))
        {
            int index = (int)((y - this.list.Y + this.state.Scroll) / RowHeight);
            if (index >= 0 && index < this.shown.Count && this.shown[index] != this.selected)
            {
                Game1.playSound("smallSelect");
                this.Select(this.shown[index], pick: true);
            }
        }
    }

    private void AskSearch()
    {
        try
        {
            var show = typeof(Vector2).Assembly.GetType("Microsoft.Xna.Framework.Input.KeyboardInput")
                ?.GetMethod("Show", new[] { typeof(string), typeof(string), typeof(string), typeof(bool) });
            this.keyboard = show?.Invoke(null, new object[] { "Search", "", this.state.Search, false }) as Task<string>;
        }
        catch (Exception)
        {
            this.keyboard = null;
        }
        if (this.keyboard == null)
            Game1.showRedMessage("This game has no keyboard box to type in.");
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -RowHeight * 2 : RowHeight * 2);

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
            {
                this.state.Search = done.Result.Trim();
                this.state.Scroll = 0;
                this.Filter(keepSelection: true);
            }
        }
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);

        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad;
        Utility.drawTextWithShadow(b, "Tailor Preview", Game1.dialogueFont, new Vector2(left, top - 2), Theme.Text);
        Ui.IconButton(b, this.close, Icon.Close, Theme.Muted);

        // the two lists, as one small switch
        var switchRect = new Rectangle(this.modes[^1].Rect.X, this.modes[0].Rect.Y, this.modes.Sum(m => m.Rect.Width), 52);
        Ui.Card(b, switchRect, Theme.Surface, Theme.Border);
        foreach (var (other, rect) in this.modes)
        {
            bool on = other == this.state.Elsewhere;
            if (on)
                Ui.Card(b, new Rectangle(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8), Theme.Selected, Theme.Accent);
            Ui.Text(b, rect, other ? "Elsewhere" : "Sewing", on ? Theme.Text : Theme.Muted, bold: on, center: true, scale: 1.05f);
        }

        foreach (var (kind, rect) in this.tabs)
        {
            bool on = kind == this.state.Kind;
            string name = kind.ToString(), count = this.all.Count(e => e.Kind == kind).ToString();
            int nameWidth = Ui.TextWidth(name, 1.05f), total = nameWidth + 10 + Ui.TextWidth(count, 0.8f);
            int sx = rect.Center.X - total / 2;
            Ui.Text(b, new Rectangle(sx, rect.Y, nameWidth, rect.Height), name, on ? Theme.Text : Theme.Muted, bold: on, scale: 1.05f);
            Ui.Text(b, new Rectangle(sx + nameWidth + 10, rect.Y + 2, total, rect.Height), count, Theme.Faint, scale: 0.8f);
            if (on)
                Ui.Fill(b, new Rectangle(rect.X + 8, rect.Bottom - 4, rect.Width - 16, 4), Theme.Accent);
        }
        Ui.Fill(b, new Rectangle(left, this.bodyTop + 54, this.list.Width, 2), Theme.Border);
        this.DrawSearch(b);

        // structure: a line under the header, one above the buttons, and one between each column
        Ui.Fill(b, new Rectangle(left, this.bodyTop - 18, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(left, this.action.Y - Gap, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(this.list.Right + 19, this.bodyTop, 2, this.bodyBottom - this.bodyTop), Theme.Border);
        Ui.Fill(b, new Rectangle(this.preview.Right + 19, this.bodyTop, 2, this.bodyBottom - this.bodyTop), Theme.Border);

        if (this.shown.Count == 0)
            Ui.Text(b, this.list, "Nothing found.", Theme.Faint, center: true);
        else
            this.DrawList(b);

        if (this.selected != null)
        {
            this.DrawPreview(b, this.selected);
            this.DrawRecipe(b);
        }

        string hint = this.state.Elsewhere ? "The sewing machine can't make these."
            : this.canChoose ? "Choose it and the sewing machine makes exactly this." : "Just a preview.";
        Ui.Text(b, new Rectangle(left, this.action.Y, this.back.X - left - 20, BarHeight), hint, Theme.Faint);
        Ui.Text(b, this.back, "Back", Theme.Muted, bold: true, center: true);
        if (!this.state.Elsewhere)
            Ui.Button(b, this.action, this.canChoose ? "Choose this" : "Done", primary: true);

        this.drawMouse(b);
    }

    private void DrawSearch(SpriteBatch b)
    {
        bool has = this.state.Search.Length > 0;
        Ui.Card(b, this.searchBox, Theme.Surface, Theme.Border);
        Ui.Text(b, new Rectangle(this.searchBox.X + 20, this.searchBox.Y, this.searchBox.Width - 90, this.searchBox.Height),
            has ? this.state.Search : "Search by name", has ? Theme.Text : Theme.Faint, scale: 0.95f);
        if (has)
            Ui.IconButton(b, new Rectangle(this.searchBox.Right - 52, this.searchBox.Y, 52, this.searchBox.Height), Icon.Clear, Theme.Muted, 24);
    }

    private bool Ready(Entry entry)
    {
        if (!this.ready.TryGetValue(entry.Id, out bool ok))
            this.ready[entry.Id] = ok = entry.Recipes.Any(r => Catalog.HasAny(r.FirstItemTags) && Catalog.HasAny(r.SecondItemTags));
        return ok;
    }

    private bool Picked(Entry entry) => this.state.Hat?.Id == entry.Id || this.state.Shirt?.Id == entry.Id || this.state.Pants?.Id == entry.Id;

    private void DrawList(SpriteBatch b)
    {
        Rectangle old = b.GraphicsDevice.ScissorRectangle;
        b.End();
        b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(this.list, new Rectangle(0, 0, this.width, this.height));
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ClipState);
        try
        {
            int first = Math.Max(0, (int)(this.state.Scroll / RowHeight));
            int last = Math.Min(this.shown.Count - 1, (int)((this.state.Scroll + this.list.Height) / RowHeight));
            for (int i = first; i <= last; i++)
            {
                Entry entry = this.shown[i];
                var row = new Rectangle(this.list.X, this.list.Y + i * RowHeight - (int)this.state.Scroll, this.list.Width - 14, RowHeight);
                bool on = entry == this.selected;
                if (on)
                {
                    Ui.Fill(b, row, Theme.Selected * 0.8f);
                    Ui.Fill(b, new Rectangle(row.X, row.Y, 6, row.Height - 2), Theme.Accent);
                }
                var slot = new Rectangle(row.X + 18, row.Center.Y - 31, 62, 62);
                Ui.Card(b, slot, Theme.Raised);
                Ui.Item(b, entry.Item, slot.X + 5, slot.Y + 5, 52);
                int tx = slot.Right + 18, tw = row.Width - (tx - row.X) - 56;
                Ui.Text(b, new Rectangle(tx, row.Y + 8, tw, 36), entry.Name, Theme.Text, bold: on);
                if (this.state.Elsewhere)
                    Ui.Text(b, new Rectangle(tx, row.Y + 42, tw, 26), entry.Where.Count > 0 ? entry.Where[0] : "Source unknown", Theme.Faint, scale: 0.78f);
                else if (this.Ready(entry))
                    Ui.Text(b, new Rectangle(tx, row.Y + 42, tw, 26), "You have the materials", Colors.Have, scale: 0.78f);
                else
                    Ui.Text(b, new Rectangle(tx, row.Y + 42, tw, 26), "Needs materials", Theme.Faint, scale: 0.78f);
                if (this.Picked(entry))
                    Ui.Check(b, row.Right - 50, row.Center.Y - 18, true);
                Ui.Fill(b, new Rectangle(row.X, row.Bottom - 2, row.Width, 2), Theme.Border * 0.6f);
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
            int track = this.list.Height;
            int mark = Math.Max(40, (int)(track * track / (track + this.MaxScroll)));
            int y = this.list.Y + (int)((track - mark) * this.state.Scroll / this.MaxScroll);
            Ui.Fill(b, new Rectangle(this.list.Right - 6, y, 4, mark), Theme.Border);
        }
    }

    private void DrawPreview(SpriteBatch b, Entry entry)
    {
        var p = this.preview;
        Ui.Text(b, new Rectangle(p.X, p.Y, p.Width, 48), entry.Name, Theme.Text, bold: true, scale: 1.3f);
        Ui.Text(b, new Rectangle(p.X, p.Y + 46, p.Width, 30), entry.Kind.ToString().TrimEnd('s'), Theme.Faint, scale: 0.9f);

        var slots = this.OutfitSlots();
        int outfitTop = slots[0].Item1.Y - 40;
        var area = new Rectangle(p.X, p.Y + 90, p.Width, outfitTop - 44 - (p.Y + 90));
        if (this.fake != null)
        {
            try
            {
                this.DrawFarmer(b, area);
            }
            catch (Exception ex)
            {
                ModEntry.Log("Couldn't draw the preview: " + ex.Message);
                this.fake = null;
            }
        }
        else
            Ui.Item(b, entry.Item, area.Center.X - 64, area.Center.Y - 64, 128);
        Ui.Text(b, new Rectangle(p.X, outfitTop - 40, p.Width, 28), "Tap to turn around", Theme.Faint, center: true, scale: 0.8f);

        Ui.Fill(b, new Rectangle(p.X, outfitTop - 8, p.Width, 2), Theme.Border);
        Ui.Text(b, new Rectangle(p.X, outfitTop, p.Width, 36), "Outfit", Theme.Text, bold: true, scale: 0.95f);
        Ui.Text(b, new Rectangle(p.X, outfitTop, p.Width, 36), "tap to take off", Theme.Faint, right: true, scale: 0.75f);

        Farmer me = Game1.player;
        Item?[] yours = { me.hat.Value, me.shirtItem.Value, me.pantsItem.Value };
        for (int i = 0; i < slots.Length; i++)
        {
            var (rect, label, pick) = slots[i];
            var box = new Rectangle(rect.Center.X - 34, rect.Y + 26, 68, 68);
            Ui.Text(b, new Rectangle(rect.X, rect.Y, rect.Width, 26), label, Theme.Muted, center: true, scale: 0.8f);
            bool current = (i == 0 && entry.Kind == Kind.Hats) || (i == 1 && entry.Kind == Kind.Shirts) || (i == 2 && entry.Kind == Kind.Pants);
            Ui.Card(b, box, Theme.Raised, current ? Theme.Accent : null);
            if (pick != null)
            {
                Ui.Item(b, pick.Item, box.X + 4, box.Y + 4, 60);
                Ui.Draw(b, Icon.Close, new Rectangle(box.Right - 22, box.Y + 4, 18, 18), Theme.Selected);
            }
            else if (yours[i] != null)
                Ui.Item(b, yours[i]!, box.X + 4, box.Y + 4, 60, 0.45f);
            string name = pick?.Name ?? yours[i]?.DisplayName ?? "Nothing";
            Ui.Text(b, new Rectangle(rect.X + 4, rect.Y + 98, rect.Width - 8, 28), name, pick != null ? Theme.Text : Theme.Faint, center: true, scale: 0.8f);
        }
    }

    private (Rectangle, string, Entry?)[] OutfitSlots()
    {
        int gap = 10, w = (this.preview.Width - gap * 2) / 3, y = this.preview.Bottom - 130;
        return new[]
        {
            (new Rectangle(this.preview.X, y, w, 128), "Hat", this.state.Hat),
            (new Rectangle(this.preview.X + w + gap, y, w, 128), "Shirt", this.state.Shirt),
            (new Rectangle(this.preview.X + (w + gap) * 2, y, w, 128), "Pants", this.state.Pants),
        };
    }

    private void Heading(SpriteBatch b, string text)
    {
        Ui.Text(b, new Rectangle(this.recipe.X, this.recipe.Y, this.recipe.Width, 48), text, Theme.Text, bold: true, scale: 1.3f);
    }

    private static List<string> Wrap(string text, int width, float scale)
    {
        var lines = new List<string>();
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Ui.TextWidth(next, scale) > width)
            {
                lines.Add(line);
                line = word;
            }
            else
                line = next;
        }
        if (line.Length > 0)
            lines.Add(line);
        return lines;
    }

    private void DrawWhere(SpriteBatch b, int x, int y)
    {
        this.Heading(b, "Where to get it");
        y += 62;
        if (this.selected!.Where.Count > 0)
        {
            foreach (string place in this.selected.Where.Take(8))
            {
                Ui.Fill(b, new Rectangle(x, y + 19, 14, 14), Theme.Accent);
                Ui.Text(b, new Rectangle(x + 30, y, this.recipe.Width - 30, 52), place, Theme.Text);
                y += 52;
                Ui.Fill(b, new Rectangle(x, y - 1, this.recipe.Width, 2), Theme.Border * 0.6f);
            }
            return;
        }
        Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 40), "Not in any shop or event", Theme.Text, bold: true);
        y += 50;
        string why = "The game gives this one out in its own code, such as treasure chests, prizes, achievements or fishing. No list in the game shows that, so this mod can't tell you.";
        foreach (string line in Wrap(why, this.recipe.Width, 0.85f))
        {
            Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 32), line, Theme.Faint, scale: 0.85f);
            y += 34;
        }
    }

    private const int StageWidth = 96, StageHeight = 160;

    /// <summary>
    /// The game only ever draws a farmer at its own size and lets the screen scale it. Drawing it at another size misplaces
    /// the hair, shirt and hat. So draw it small, the way the game does, onto a little picture, then enlarge that picture.
    /// </summary>
    private void DrawFarmer(SpriteBatch b, Rectangle area)
    {
        Farmer who = this.fake!;
        GraphicsDevice device = b.GraphicsDevice;
        this.stage ??= new RenderTarget2D(device, StageWidth, StageHeight);

        var previous = device.GetRenderTargets();
        Viewport viewport = device.Viewport;
        b.End();
        try
        {
            device.SetRenderTarget(this.stage);
            device.Clear(Color.Transparent);
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
            int frame = this.facing switch { 1 => 6, 0 => 12, 3 => 6, _ => 0 };
            who.FacingDirection = this.facing;
            who.FarmerSprite.setCurrentSingleFrame(frame, 32000, false, this.facing == 3);
            who.FarmerRenderer.draw(b, who.FarmerSprite.CurrentAnimationFrame, who.FarmerSprite.CurrentFrame, who.FarmerSprite.SourceRect,
                new Vector2((StageWidth - 64) / 2, 16), Vector2.Zero, 0.8f, this.facing, Color.White, 0f, 1f, who);
            b.End();
        }
        finally
        {
            device.SetRenderTargets(previous);
            device.Viewport = viewport;
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
        }

        if (this.bounds == null)
        {
            // where the character is on the little picture, so it can be enlarged to fill the space
            var found = new Rectangle(0, 0, StageWidth, StageHeight);
            try
            {
                var pixels = new Color[StageWidth * StageHeight];
                this.stage.GetData(pixels);
                int minX = StageWidth, maxX = 0, minY = StageHeight, maxY = 0;
                for (int py = 0; py < StageHeight; py++)
                    for (int px = 0; px < StageWidth; px++)
                        if (pixels[py * StageWidth + px].A > 0)
                        {
                            minX = Math.Min(minX, px); maxX = Math.Max(maxX, px);
                            minY = Math.Min(minY, py); maxY = Math.Max(maxY, py);
                        }
                if (maxX > minX && maxY > minY)
                {
                    int x0 = Math.Max(0, minX - 10), y0 = Math.Max(0, minY - 18);
                    found = new Rectangle(x0, y0, Math.Min(StageWidth, maxX + 11) - x0, Math.Min(StageHeight, maxY + 5) - y0);
                }
            }
            catch (Exception)
            {
            }
            this.bounds = found;
        }

        Rectangle src = this.bounds.Value;
        int zoom = Math.Max(1, Math.Min(area.Width / src.Width, area.Height / src.Height));
        var target = new Rectangle(area.Center.X - src.Width * zoom / 2, area.Center.Y - src.Height * zoom / 2, src.Width * zoom, src.Height * zoom);

        // a soft shadow on the floor under the feet
        int feet = target.Bottom - 5 * zoom, wide = target.Width * 7 / 10;
        Color shade = Color.Black * 0.16f;
        Ui.Fill(b, new Rectangle(target.Center.X - wide * 3 / 10, feet - 10, wide * 6 / 10, 8), shade);
        Ui.Fill(b, new Rectangle(target.Center.X - wide / 2, feet - 2, wide, 10), shade);
        Ui.Fill(b, new Rectangle(target.Center.X - wide * 3 / 10, feet + 8, wide * 6 / 10, 8), shade);

        b.Draw(this.stage, target, src, Color.White);
    }

    protected override void cleanupBeforeExit()
    {
        this.stage?.Dispose();
        this.stage = null;
        base.cleanupBeforeExit();
    }

    private void DrawRecipe(SpriteBatch b)
    {
        int x = this.recipe.X, y = this.recipe.Y;
        if (this.state.Elsewhere)
        {
            this.DrawWhere(b, x, y);
            return;
        }
        this.Heading(b, "How to make it");
        y += 62;

        for (int p = 0; p < this.plans.Count; p++)
        {
            Plan plan = this.plans[p];
            int need = (this.plans.Count > 1 ? 40 : 0) + plan.Needs.Count * 170 + 70;
            if (p > 0 && y + need > this.recipe.Bottom)
            {
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 32), "It can also be made another way.", Theme.Faint, scale: 0.85f);
                break;
            }
            if (this.plans.Count > 1)
            {
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 32), $"Way {p + 1}", Theme.Muted, bold: true, scale: 0.95f);
                y += 40;
            }
            for (int n = 0; n < plan.Needs.Count; n++)
            {
                Need item = plan.Needs[n];
                var badge = new Rectangle(x, y + 4, 48, 48);
                Ui.Card(b, badge, Theme.Raised);
                Ui.Text(b, badge, (n + 1).ToString(), Theme.Selected, bold: true, center: true);
                int tx = x + 62, tw = this.recipe.Width - 62;
                Ui.Text(b, new Rectangle(tx, y, tw, 24), n == 0 ? "CLOTH" : "INGREDIENT", Theme.Faint, scale: 0.72f);
                Ui.Text(b, new Rectangle(tx, y + 24, tw, 34), item.Phrase, Theme.Text, bold: true, scale: 0.95f);

                string status = item.Have > 0 ? $"You have {item.Have}" : "None yet";
                Color tone = item.Have > 0 ? Colors.Have : Colors.Lack;
                int sw = Ui.TextWidth(status, 0.82f);
                Ui.Fill(b, new Rectangle(this.recipe.Right - sw - 24, y + 6, 12, 12), tone);
                Ui.Text(b, new Rectangle(this.recipe.Right - sw, y, sw, 24), status, tone, bold: true, scale: 0.82f);

                int sx = x;
                int iy = y + 68;
                foreach (var (id, count, own) in item.Items)
                {
                    var slot = new Rectangle(sx, iy, 64, 64);
                    Ui.Card(b, slot, Theme.Raised);
                    Ui.Item(b, ItemRegistry.Create(id), slot.X + 6, slot.Y + 6, 52, own ? 1f : 0.45f);
                    if (own && count > 1)
                        Ui.Text(b, new Rectangle(sx, iy + 66, 64, 22), "x" + count, Theme.Muted, center: true, scale: 0.72f);
                    sx += 74;
                }
                if (item.Items.Count == 0)
                    Ui.Text(b, new Rectangle(x, iy, this.recipe.Width, 52), "No example found", Theme.Faint);
                y += 168;
                Ui.Fill(b, new Rectangle(x, y - 12, this.recipe.Width, 2), Theme.Border * 0.7f);
            }
            Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 28),
                plan.SpendsSecond ? "The second item is used up." : "The second item is kept.", Theme.Faint, scale: 0.82f);
            y += 32;
            if (plan.Pool > 1)
            {
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 28),
                    this.canChoose ? $"Can make {plan.Pool} things; yours is the one you choose." : $"Makes 1 of {plan.Pool} things at random.", Theme.Muted, scale: 0.82f);
                y += 32;
            }
            y += 14;
        }
    }
}
