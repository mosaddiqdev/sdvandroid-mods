using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>The shipping bin, opened from anywhere: your bag on the left, the bin on the right. Tap an item to move it across.</summary>
internal class BinMenu : IClickableMenu
{
    public static readonly object Key = new();   // identifies the bin among the storage entries

    private const int Pad = 24, Gap = 6, Header = 56, Title = 52, Footer = 36, Rail = 64, Between = 32;

    private readonly Farm farm;
    private Rectangle panel, header, bag, bin, footer;
    private Rectangle binUp, binDown;
    private int cell, columns, rows, page;
    private Item? lastShipped;
    private string message = "Tap an item to ship it. Tap it in the bin to take it back.";

    /// <summary>The close button. The chest list button goes below it.</summary>
    public Rectangle CloseArea { get; private set; }

    public BinMenu(Farm farm)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.farm = farm;
        this.Layout();
    }

    /// <summary>What's in the bin, newest first.</summary>
    private List<Item> BinItems => this.farm.getShippingBin(Game1.player).Where(item => item != null).Reverse().ToList();
    private int PerPage => this.columns * this.rows;

    private void Layout()
    {
        Rectangle view = UiView.Rect;
        this.width = view.Width;
        this.height = view.Height;
        int w = Math.Min(view.Width - 16, 1280), h = Math.Min(view.Height - 16, 720);
        this.panel = new Rectangle((view.Width - w) / 2, (view.Height - h) / 2, w, h);

        int left = this.panel.X + Pad, top = this.panel.Y + Pad;
        this.CloseArea = new Rectangle(this.panel.Right - Pad - Rail, top, Rail, Rail);
        int right = this.CloseArea.X - 12;
        this.header = new Rectangle(left, top, right - left, Header);
        this.footer = new Rectangle(left, this.panel.Bottom - Pad - Footer, right - left, Footer);

        int sectionWidth = (right - left - Between) / 2;   // the cards extend 8px beyond each grid
        int gridTop = this.header.Bottom + 8 + Title, gridHeight = this.footer.Y - 16 - gridTop;

        // the biggest slots which still show the whole bag at once
        this.cell = 48;
        int usable = sectionWidth - 16;
        for (int size = 80; size >= 48; size -= 4)
        {
            if ((usable + Gap) / (size + Gap) * ((gridHeight + Gap) / (size + Gap)) >= Game1.player.MaxItems)
            {
                this.cell = size;
                break;
            }
        }
        this.columns = Math.Max(1, (usable + Gap) / (this.cell + Gap));
        this.rows = Math.Max(1, (gridHeight + Gap) / (this.cell + Gap));

        int gridWidth = this.columns * (this.cell + Gap) - Gap;
        int inset = (sectionWidth - gridWidth) / 2;
        this.bag = new Rectangle(left + inset, gridTop, gridWidth, gridHeight);
        this.bin = new Rectangle(left + sectionWidth + Between + inset, gridTop, gridWidth, gridHeight);
        this.binDown = new Rectangle(this.bin.Right - 56, gridTop - Title, 56, Title - 8);
        this.binUp = new Rectangle(this.binDown.X - 62, this.binDown.Y, 56, Title - 8);
    }

    private Rectangle CellArea(Rectangle grid, int index) =>
        new(grid.X + index % this.columns * (this.cell + Gap), grid.Y + index / this.columns * (this.cell + Gap), this.cell, this.cell);

    private static int Value(Item item) => Math.Max(0, item.sellToStorePrice(-1L)) * item.Stack;

    private void ClampPage(int count) => this.page = Math.Clamp(this.page, 0, Math.Max(0, (count - 1) / this.PerPage));

    private void UpdateLastShipped() => this.farm.lastItemShipped = this.farm.getShippingBin(Game1.player).LastOrDefault(item => item != null);

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.CloseArea.Contains(x, y))
        {
            this.exitThisMenu();
            return;
        }

        var binItems = this.BinItems;
        if (binItems.Count > this.PerPage && (this.binUp.Contains(x, y) || this.binDown.Contains(x, y)))
        {
            this.page += this.binUp.Contains(x, y) ? -1 : 1;
            this.ClampPage(binItems.Count);
            Game1.playSound("shwip");
            return;
        }

        var bagItems = Game1.player.Items;
        for (int i = 0; i < Math.Min(bagItems.Count, Game1.player.MaxItems); i++)
        {
            if (!this.CellArea(this.bag, i).Contains(x, y))
                continue;

            Item item = bagItems[i];
            if (item == null)
                return;
            if (!Utility.highlightShippableObjects(item))
            {
                this.message = $"{item.DisplayName} can't be shipped.";
                Game1.playSound("cancel");
                return;
            }

            this.message = $"Shipped {item.Stack} x {item.DisplayName} for {Value(item):N0}g. Changed your mind? Tap it on the right.";
            Transfer.Ship(this.farm.getShippingBin(Game1.player), item, Game1.player.removeItemFromInventory);
            this.lastShipped = item;
            this.page = 0;
            this.UpdateLastShipped();
            Game1.playSound("Ship");
            return;
        }

        int first = this.page * this.PerPage;
        for (int i = first; i < Math.Min(binItems.Count, first + this.PerPage); i++)
        {
            if (!this.CellArea(this.bin, i - first).Contains(x, y))
                continue;

            Item item = binItems[i];
            if (!Game1.player.couldInventoryAcceptThisItem(item))
            {
                this.message = "No room in your bag.";
                Game1.playSound("cancel");
                return;
            }

            string name = item.DisplayName;
            bool all = Transfer.Take(this.farm.getShippingBin(Game1.player), item, Game1.player.addItemToInventory);
            this.message = all ? $"Back in your bag: {name}." : $"Only some of the {name} fit in your bag.";
            this.ClampPage(this.BinItems.Count);
            this.UpdateLastShipped();
            Game1.playSound("coin");
            return;
        }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction)
    {
        this.page += direction > 0 ? -1 : 1;
        this.ClampPage(this.BinItems.Count);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.Layout();

    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);

        var binItems = this.BinItems;
        this.ClampPage(binItems.Count);

        // header: title, then tonight's earnings as a badge
        Ui.Text(b, new Rectangle(this.header.X, this.header.Y, 260, Header), "Shipping bin", Theme.Text, bold: true, scale: 1.15f);
        string earnings = $"Tonight: about {binItems.Sum(Value):N0}g";
        int badgeWidth = Math.Min(Ui.TextWidth(earnings) + 36, this.header.Width - 270);
        var badge = new Rectangle(this.header.Right - badgeWidth, this.header.Y + 4, badgeWidth, Header - 8);
        Ui.Card(b, badge, Theme.Surface);
        Ui.Text(b, new Rectangle(badge.X + 10, badge.Y, badge.Width - 20, badge.Height), earnings, Theme.Text, bold: true, center: true);

        // the two sides
        int titleY = this.bag.Y - Title;
        foreach (Rectangle grid in new[] { this.bag, this.bin })
            Ui.Card(b, new Rectangle(grid.X - 8, titleY, grid.Width + 16, this.footer.Y - titleY - 6), Theme.Surface);

        Ui.Text(b, new Rectangle(this.bag.X + 4, titleY + 2, this.bag.Width, Title - 6), "Your bag", Theme.Muted, bold: true, scale: 0.9f);
        bool paged = binItems.Count > this.PerPage;
        Ui.Text(b, new Rectangle(this.bin.X + 4, titleY + 2, this.bin.Width - (paged ? 128 : 0), Title - 6), $"In the bin: {binItems.Count}", Theme.Muted, bold: true, scale: 0.9f);
        if (paged)
        {
            foreach (var (area, icon) in new[] { (this.binUp, Icon.Up), (this.binDown, Icon.Down) })
            {
                Ui.Card(b, area, Theme.Raised);
                Ui.IconButton(b, area, icon, Theme.Text, 26);
            }
        }

        var bagItems = Game1.player.Items;
        for (int i = 0; i < Game1.player.MaxItems; i++)
        {
            Rectangle area = this.CellArea(this.bag, i);
            Ui.Round(b, area, Theme.Raised);
            if (i < bagItems.Count && bagItems[i] is Item item)
                Ui.Item(b, item, area.X + 4, area.Y + 4, area.Width - 8, Utility.highlightShippableObjects(item) ? 1f : 0.3f);
        }

        int first = this.page * this.PerPage;
        for (int slot = 0; slot < this.PerPage; slot++)
        {
            Rectangle area = this.CellArea(this.bin, slot);
            if (first + slot >= binItems.Count)
            {
                Ui.Round(b, area, Theme.Text * 0.07f);   // an empty place, kept quiet
                continue;
            }

            Item item = binItems[first + slot];
            if (item == this.lastShipped)
                Ui.Card(b, area, Theme.Selected, Theme.Accent);
            else
                Ui.Round(b, area, Theme.Raised);
            Ui.Item(b, item, area.X + 4, area.Y + 4, area.Width - 8);
        }

        Ui.Text(b, this.footer, this.message, Theme.Muted, center: true, scale: 0.85f);
        Ui.IconButton(b, this.CloseArea, Icon.Close, Theme.Muted);
    }
}
