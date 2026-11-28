using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>The shipping bin, opened from anywhere: tap a bag item to ship it, tap a bin item to take it back.</summary>
internal class BinMenu : IClickableMenu
{
    public static readonly object Key = new();   // identifies the bin among the storage entries

    private const int Pad = 20, Cell = 72, Side = 96, Title = 44;

    private readonly Farm farm;
    private Rectangle panel, bin, bag, up, down;
    private int columns, firstRow;

    /// <summary>The close button. The chest list button goes below it.</summary>
    public Rectangle CloseArea { get; private set; }

    public BinMenu(Farm farm)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.farm = farm;
        this.Layout();
    }

    private List<Item> BinItems => this.farm.getShippingBin(Game1.player).Where(item => item != null).ToList();
    private int VisibleRows => Math.Max(1, this.bin.Height / Cell);

    private void Layout()
    {
        Rectangle view = UiView.Rect;
        this.width = view.Width;
        this.height = view.Height;
        this.panel = new Rectangle(8, 8, view.Width - 16, view.Height - 16);

        int contentWidth = this.panel.Width - Pad * 2 - Side;
        this.columns = Math.Max(1, contentWidth / Cell);
        int bagHeight = (Game1.player.MaxItems + this.columns - 1) / this.columns * Cell;
        int left = this.panel.X + Pad;
        this.bag = new Rectangle(left, this.panel.Bottom - Pad - bagHeight, this.columns * Cell, bagHeight);
        int binTop = this.panel.Y + Pad + Title;
        this.bin = new Rectangle(left, binTop, this.columns * Cell, Math.Max(Cell, this.bag.Y - Title - binTop));

        int sideX = this.panel.Right - Pad - 64;
        this.CloseArea = new Rectangle(sideX, this.panel.Y + Pad, 64, 64);
        this.up = new Rectangle(sideX, this.panel.Bottom - Pad - 152, 64, 72);
        this.down = new Rectangle(sideX, this.panel.Bottom - Pad - 72, 64, 72);
    }

    private void Scroll(int rows)
    {
        int total = (this.BinItems.Count + this.columns - 1) / this.columns;
        this.firstRow = TouchScroll.Clamp(this.firstRow + rows, total, this.VisibleRows);
    }

    private Rectangle CellArea(Rectangle grid, int index) =>
        new(grid.X + index % this.columns * Cell, grid.Y + index / this.columns * Cell, Cell - 4, Cell - 4);

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.CloseArea.Contains(x, y))
            this.exitThisMenu();
        else if (this.up.Contains(x, y))
            this.Scroll(-1);
        else if (this.down.Contains(x, y))
            this.Scroll(1);
        else if (this.bag.Contains(x, y))
        {
            var items = Game1.player.Items;
            for (int i = 0; i < Math.Min(items.Count, Game1.player.MaxItems); i++)
            {
                if (!this.CellArea(this.bag, i).Contains(x, y))
                    continue;

                Item item = items[i];
                if (item == null)
                    return;
                if (!Utility.highlightShippableObjects(item))
                {
                    Game1.playSound("cancel");
                    return;
                }
                Transfer.Ship(this.farm.getShippingBin(Game1.player), item, Game1.player.removeItemFromInventory);
                this.farm.lastItemShipped = this.BinItems.LastOrDefault();
                Game1.playSound("Ship");
                return;
            }
        }
        else if (this.bin.Contains(x, y))
        {
            var items = this.BinItems;
            int first = this.firstRow * this.columns;
            for (int i = first; i < Math.Min(items.Count, first + this.VisibleRows * this.columns); i++)
            {
                if (!this.CellArea(this.bin, i - first).Contains(x, y))
                    continue;

                Item item = items[i];
                if (!Game1.player.couldInventoryAcceptThisItem(item))
                {
                    Game1.showRedMessage("Your bag is full.");
                    return;
                }
                var contents = this.farm.getShippingBin(Game1.player);
                Transfer.Take(contents, item, Game1.player.addItemToInventory);
                this.farm.lastItemShipped = this.BinItems.LastOrDefault();
                this.Scroll(0);
                Game1.playSound("coin");
                return;
            }
        }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -1 : 1);

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.Layout();

    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);

        var items = this.BinItems;
        Ui.Text(b, new Rectangle(this.bin.X, this.panel.Y + Pad, this.bin.Width, Title - 4), $"Shipping bin ({items.Count}) - tap to take back");
        Ui.Text(b, new Rectangle(this.bag.X, this.bag.Y - Title, this.bag.Width, Title - 4), "Your bag - tap to ship");

        int first = this.firstRow * this.columns;
        for (int slot = 0; slot < this.VisibleRows * this.columns; slot++)
        {
            Rectangle area = this.CellArea(this.bin, slot);
            Ui.Box(b, area);
            if (first + slot < items.Count)
                Ui.Item(b, items[first + slot], area.X + 2, area.Y + 2, area.Width - 4);
        }

        var bagItems = Game1.player.Items;
        for (int i = 0; i < Game1.player.MaxItems; i++)
        {
            Rectangle area = this.CellArea(this.bag, i);
            Ui.Box(b, area);
            if (i < bagItems.Count && bagItems[i] is Item item)
                Ui.Item(b, item, area.X + 2, area.Y + 2, area.Width - 4, Utility.highlightShippableObjects(item) ? 1f : 0.35f);
        }

        Ui.Button(b, this.CloseArea, "X");
        foreach (var (area, isUp) in new[] { (this.up, true), (this.down, false) })
        {
            Ui.Box(b, area);
            Ui.Arrow(b, area, isUp);
        }
    }
}
