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
        int mx = this.close.X - 20;
        foreach (var (name, other) in new[] { ("Elsewhere", true), ("Sewing", false) })
        {
            int w = Ui.TextWidth(name, 1.05f) + 40;
            mx -= w;
            this.modes.Add((other, new Rectangle(mx, top + 2, w, 52)));
            mx -= 4;
        }

        this.tabs.Clear();
        int x = left, tabY = top + 68;
        foreach (Kind kind in Enum.GetValues<Kind>())
        {
            if (!this.all.Any(e => e.Kind == kind))
                continue;
            int w = Ui.TextWidth(kind.ToString(), 1.1f) + 48;
            this.tabs.Add((kind, new Rectangle(x, tabY, w, 52)));
            x += w + 8;
        }
        this.searchBox = new Rectangle(right - 320, tabY, 320, 52);

        int barTop = this.panel.Bottom - Pad - BarHeight;
        int bodyTop = tabY + 52 + 18;
        int bodyHeight = barTop - Gap - 14 - bodyTop;
        int inner = right - left;
        int listWidth = inner * 33 / 100, previewWidth = inner * 25 / 100;
        this.list = new Rectangle(left, bodyTop, listWidth, bodyHeight);
        this.preview = new Rectangle(this.list.Right + 28, bodyTop, previewWidth - 28, bodyHeight);
        this.recipe = new Rectangle(this.preview.Right + 28, bodyTop, right - this.preview.Right - 28, bodyHeight);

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
        foreach (var (other, rect) in this.modes)
        {
            bool on = other == this.state.Elsewhere;
            Ui.Text(b, rect, other ? "Elsewhere" : "Sewing", on ? Theme.Text : Theme.Faint, bold: on, center: true, scale: 1.05f);
            if (on)
                Ui.Fill(b, new Rectangle(rect.X + 14, rect.Bottom - 4, rect.Width - 28, 4), Theme.Accent);
        }

        foreach (var (kind, rect) in this.tabs)
        {
            bool on = kind == this.state.Kind;
            Ui.Text(b, rect, kind.ToString(), on ? Theme.Text : Theme.Faint, bold: on, center: true, scale: 1.1f);
            if (on)
                Ui.Fill(b, new Rectangle(rect.X + 16, rect.Bottom - 4, rect.Width - 32, 4), Theme.Accent);
        }
        this.DrawSearch(b);

        Ui.Fill(b, new Rectangle(left, this.list.Y - 10, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(left, this.action.Y - Gap, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(this.list.Right + 13, this.list.Y, 2, this.list.Height), Theme.Border);
        Ui.Fill(b, new Rectangle(this.preview.Right + 13, this.list.Y, 2, this.list.Height), Theme.Border);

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
        Ui.Fill(b, new Rectangle(this.searchBox.X, this.searchBox.Bottom - 2, this.searchBox.Width, 2), Theme.Border);
        Ui.Text(b, new Rectangle(this.searchBox.X + 8, this.searchBox.Y, this.searchBox.Width - 70, this.searchBox.Height),
            has ? this.state.Search : "Search", has ? Theme.Text : Theme.Faint);
        if (has)
            Ui.IconButton(b, new Rectangle(this.searchBox.Right - 52, this.searchBox.Y, 52, this.searchBox.Height), Icon.Clear, Theme.Muted, 24);
    }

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
                if (entry == this.selected)
                    Ui.Fill(b, row, Theme.Selected * 0.7f);
                Ui.Item(b, entry.Item, row.X + 8, row.Center.Y - 28, 56);
                Ui.Text(b, new Rectangle(row.X + 80, row.Y, row.Width - 90, row.Height), entry.Name, Theme.Text, bold: entry == this.selected);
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
        Ui.Text(b, new Rectangle(this.preview.X, this.preview.Y, this.preview.Width, 44), entry.Name, Theme.Text, bold: true, center: true, scale: 1.15f);
        Ui.Text(b, new Rectangle(this.preview.X, this.preview.Y + 40, this.preview.Width, 32), entry.Kind.ToString().TrimEnd('s'), Theme.Faint, center: true, scale: 0.9f);

        var area = new Rectangle(this.preview.X, this.preview.Y + 84, this.preview.Width, this.preview.Height - 84 - 92);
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

        var slots = this.OutfitSlots();
        for (int i = 0; i < slots.Length; i++)
        {
            var (rect, label, pick) = slots[i];
            Ui.Text(b, new Rectangle(rect.X, rect.Y, rect.Width, 22), label, Theme.Faint, center: true, scale: 0.75f);
            Ui.Text(b, new Rectangle(rect.X, rect.Y + 22, rect.Width, 28), pick?.Name ?? "-", pick != null ? Theme.Text : Theme.Faint, center: true, scale: 0.8f);
        }
        Ui.Text(b, new Rectangle(this.preview.X, this.preview.Bottom - 40, this.preview.Width, 36), "Tap to turn around. Tap a slot to take it off", Theme.Faint, center: true, scale: 0.85f);
    }

    private (Rectangle, string, Entry?)[] OutfitSlots()
    {
        int w = this.preview.Width / 3, y = this.preview.Bottom - 92;
        return new[]
        {
            (new Rectangle(this.preview.X, y, w, 50), "Hat", this.state.Hat),
            (new Rectangle(this.preview.X + w, y, w, 50), "Shirt", this.state.Shirt),
            (new Rectangle(this.preview.X + 2 * w, y, w, 50), "Pants", this.state.Pants),
        };
    }

    private void DrawWhere(SpriteBatch b, int x, int y)
    {
        Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 44), "Where to get it", Theme.Text, bold: true, scale: 1.15f);
        y += 60;
        if (this.selected!.Where.Count > 0)
        {
            foreach (string place in this.selected.Where.Take(8))
            {
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 36), place, Theme.Text);
                y += 44;
            }
            return;
        }
        Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 36), "No shop or event lists this.", Theme.Text, bold: true);
        Ui.Text(b, new Rectangle(x, y + 44, this.recipe.Width, 32), "The game gives it out in its own code:", Theme.Faint, scale: 0.9f);
        Ui.Text(b, new Rectangle(x, y + 78, this.recipe.Width, 32), "a chest, prize, achievement or fishing.", Theme.Faint, scale: 0.9f);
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

        int zoom = Math.Max(1, Math.Min(area.Width / StageWidth, area.Height / StageHeight));
        var target = new Rectangle(area.Center.X - StageWidth * zoom / 2, area.Center.Y - StageHeight * zoom / 2, StageWidth * zoom, StageHeight * zoom);
        b.Draw(this.stage, target, Color.White);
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
        Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 44), "How to make it", Theme.Text, bold: true, scale: 1.15f);
        y += 56;

        for (int p = 0; p < this.plans.Count; p++)
        {
            Plan plan = this.plans[p];
            if (this.plans.Count > 1)
            {
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 32), $"Way {p + 1}", Theme.Muted, bold: true, scale: 0.95f);
                y += 36;
            }
            for (int n = 0; n < plan.Needs.Count; n++)
            {
                Need need = plan.Needs[n];
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 36), (n == 0 ? "Cloth: " : "With: ") + need.Phrase, Theme.Text, bold: true, scale: 0.95f);
                y += 40;
                int sx = x;
                foreach (var (id, count, own) in need.Items)
                {
                    Item item = ItemRegistry.Create(id);
                    Ui.Item(b, item, sx, y, 52, own ? 1f : 0.45f);
                    if (own && count > 1)
                        Ui.Text(b, new Rectangle(sx, y + 46, 52, 22), "x" + count, Theme.Faint, center: true, scale: 0.7f);
                    sx += 62;
                }
                if (need.Items.Count == 0)
                    Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 52), "No example found", Theme.Faint);
                y += 72;
                string status = need.Have > 0 ? $"You have {need.Have}" : "You have none yet";
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 28), status, need.Have > 0 ? Colors.Have : Colors.Lack, bold: true, scale: 0.85f);
                y += 40;
            }
            Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 28),
                plan.SpendsSecond ? "The second item is used up." : "The second item is kept.", Theme.Faint, scale: 0.85f);
            y += 34;
            if (plan.Pool > 1)
            {
                Ui.Text(b, new Rectangle(x, y, this.recipe.Width, 28),
                    this.canChoose ? $"Can make {plan.Pool} things; yours is the one you choose." : $"Makes 1 of {plan.Pool} things at random.", Theme.Muted, scale: 0.85f);
                y += 34;
            }
            y += 14;
        }
    }
}
