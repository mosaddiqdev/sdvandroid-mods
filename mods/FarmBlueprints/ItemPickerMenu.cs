using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace FarmBlueprints;

/// <summary>Every placeable item, free. Tap one and it goes into your bag.</summary>
internal class ItemPickerMenu : FlatMenu
{
    private const int Cell = 104;

    private static string rememberedTab = ItemCatalog.Tabs[0];
    private static string rememberedSearch = "";

    private readonly Hub hub;
    private readonly List<(string Tab, Rectangle Rect)> tabs = new();
    private List<CatalogEntry> shown = new();
    private Rectangle searchBox, grid, done;
    private int columns = 1;
    private string message = "";

    public ItemPickerMenu(Hub hub) : base(hub.FingerDown)
    {
        this.hub = hub;
        this.Layout();
        this.Filter();
    }

    private int Rows => (this.shown.Count + this.columns - 1) / this.columns;
    protected override float MaxScroll => Math.Max(0, this.Rows * Cell - this.grid.Height);
    protected override float WheelStep => Cell * 2;

    protected override void Layout()
    {
        this.BaseLayout();
        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad;
        this.tabs.Clear();
        int x = left, y = top + 70;
        foreach (string tab in ItemCatalog.Tabs)
        {
            int w = Ui.TextWidth(tab, 1.05f) + 44;
            this.tabs.Add((tab, new Rectangle(x, y, w, 52)));
            x += w + 4;
        }
        int barTop = this.panel.Bottom - Pad - BarHeight;
        this.searchBox = new Rectangle(right - 420, y, 420, 52);
        int gridTop = y + 52 + 18;
        this.grid = new Rectangle(left, gridTop, right - left, barTop - Gap - 14 - gridTop);
        this.scrollArea = this.grid;
        this.columns = Math.Max(1, (this.grid.Width - 14) / Cell);
        this.done = new Rectangle(right - 220, barTop, 220, BarHeight);
        this.ClampScroll();
    }

    private void Filter()
    {
        string text = rememberedSearch.Trim();
        this.shown = ItemCatalog.Of(rememberedTab).Where(e => text.Length == 0 || e.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
        this.ClampScroll();
    }

    protected override void OnTap(int x, int y)
    {
        if (this.done.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu(false);
            return;
        }

        foreach (var (tab, rect) in this.tabs)
        {
            if (rect.Contains(x, y) && tab != rememberedTab)
            {
                Game1.playSound("smallSelect");
                rememberedTab = tab;
                this.scroll = 0;
                this.Filter();
                return;
            }
        }

        if (this.searchBox.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            if (rememberedSearch.Length > 0 && x > this.searchBox.Right - 56)
            {
                rememberedSearch = "";
                this.Filter();
            }
            else
                this.AskText("Search", rememberedSearch, text =>
                {
                    rememberedSearch = text;
                    this.scroll = 0;
                    this.Filter();
                });
            return;
        }

        if (this.grid.Contains(x, y))
        {
            int col = (x - this.grid.X) / Cell, row = (int)((y - this.grid.Y + this.scroll) / Cell);
            int index = row * this.columns + col;
            if (col < this.columns && index >= 0 && index < this.shown.Count)
            {
                CatalogEntry entry = this.shown[index];
                Game1.playSound("coin");
                this.hub.Give(entry.Id, Math.Min(entry.Item.maximumStackSize(), 100));
                this.message = "Added " + entry.Name;
            }
        }
    }

    public override void draw(SpriteBatch b)
    {
        this.DrawFrame(b, "Free items");
        int left = this.panel.X + Pad, right = this.panel.Right - Pad;
        foreach (var (tab, rect) in this.tabs)
        {
            bool on = tab == rememberedTab;
            Ui.Text(b, rect, tab, on ? Theme.Text : Theme.Muted, bold: on, center: true, scale: 1.05f);
            if (on)
                Ui.Fill(b, new Rectangle(rect.X + 8, rect.Bottom - 4, rect.Width - 16, 4), Theme.Accent);
        }
        bool has = rememberedSearch.Length > 0;
        Ui.Card(b, this.searchBox, Theme.Surface, Theme.Border);
        Ui.Text(b, new Rectangle(this.searchBox.X + 20, this.searchBox.Y, this.searchBox.Width - 90, this.searchBox.Height),
            has ? rememberedSearch : "Search by name", has ? Theme.Text : Theme.Faint, scale: 0.95f);
        if (has)
            Ui.IconButton(b, new Rectangle(this.searchBox.Right - 52, this.searchBox.Y, 52, this.searchBox.Height), Icon.Clear, Theme.Muted, 24);

        Ui.Fill(b, new Rectangle(left, this.grid.Y - 10, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(left, this.done.Y - Gap, right - left, 2), Theme.Border);

        if (this.shown.Count == 0)
            Ui.Text(b, this.grid, "Nothing found.", Theme.Faint, center: true);
        else
            this.Clipped(b, this.grid, () => this.DrawGrid(b));
        this.DrawScrollbar(b, this.grid);

        Ui.Text(b, new Rectangle(left, this.done.Y, this.done.X - left - 20, BarHeight),
            this.message.Length > 0 ? this.message : "Items you add vanish when you leave the practice farm.", this.message.Length > 0 ? Theme.Text : Theme.Faint, bold: this.message.Length > 0);
        Ui.Button(b, this.done, "Done", primary: true);
        this.drawMouse(b);
    }

    private void DrawGrid(SpriteBatch b)
    {
        int first = Math.Max(0, (int)(this.scroll / Cell));
        int last = Math.Min(this.Rows - 1, (int)((this.scroll + this.grid.Height) / Cell));
        for (int r = first; r <= last; r++)
        {
            for (int c = 0; c < this.columns; c++)
            {
                int index = r * this.columns + c;
                if (index >= this.shown.Count)
                    break;
                var cell = new Rectangle(this.grid.X + c * Cell, this.grid.Y + r * Cell - (int)this.scroll, Cell - 8, Cell - 8);
                Ui.Card(b, cell, Theme.Raised);
                Ui.Item(b, this.shown[index].Item, cell.X + 8, cell.Y + 8, cell.Width - 16);
            }
        }
    }
}
