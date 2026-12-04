using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace GiftPlanner;

/// <summary>All villagers as portraits; tap one to choose the loved gifts for them from what you own.</summary>
internal class PlannerMenu : IClickableMenu
{
    private const int Margin = 8, Pad = 22, Gap = 10, ButtonHeight = 52, RowHeight = 76, TileW = 210, TileH = 196;
    private const int Goal = 50;   // Qi's Kindness

    private readonly Plan plan;
    private readonly ModConfig config;
    private readonly Action save;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();

    private List<NPC> villagers = new();
    private List<Stock> stock = new();
    private string? current;          // the villager being chosen for; null = the grid
    private bool byPrice = true, sawFingerDown;
    private int gridRow, listRow, ticksSincePress, refreshIn;
    private Rectangle panel, body;
    private MobileScrollbar? scrollbar;
    private List<Stock> choices = new();

    public PlannerMenu(Plan plan, ModConfig config, Action save, Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.plan = plan;
        this.config = config;
        this.save = save;
        this.fingerDown = fingerDown;
        this.Layout();
        this.Reload();
    }

    /*********
    ** Data
    *********/
    private void Reload()
    {
        this.villagers = Delivery.Villagers();
        this.stock = Storage.Count();
        this.Rebuild();
    }

    private NPC? Npc => this.current == null ? null : this.villagers.FirstOrDefault(n => n.Name == this.current);

    /// <summary>
    /// What this villager can be given: loved items you own. Items set aside for other villagers are not counted, and an item
    /// is listed only if you own at least the number from the settings (so there is enough for both of their gifts).
    /// </summary>
    private void Rebuild()
    {
        this.choices = new List<Stock>();
        if (this.Npc is NPC npc)
        {
            var mine = this.plan.For(npc.Name);
            foreach (Stock s in this.stock)
            {
                int others = this.plan.Reserved(s.ItemId, s.Quality, npc.Name);
                int mineOfThis = mine.Count(p => !p.Sent && p.ItemId == s.ItemId && p.Quality == s.Quality);
                int free = s.Count - others;
                if (free >= Math.Max(1, this.config.MinimumOwned) && free - mineOfThis >= 1 && Delivery.Loves(npc, s.Sample))
                    this.choices.Add(s);
            }
            this.choices = (this.byPrice
                ? this.choices.OrderByDescending(s => s.Price).ThenBy(s => s.Name)
                : this.choices.OrderBy(s => s.Name).ThenByDescending(s => s.Quality)).ToList();
        }
        this.listRow = TouchScroll.Clamp(this.listRow, this.choices.Count, this.VisibleRows);
        this.gridRow = TouchScroll.Clamp(this.gridRow, this.GridRows, this.VisibleGridRows);
    }

    /*********
    ** Layout
    *********/
    private void Layout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int top = this.panel.Y + 196;
        this.body = new Rectangle(this.panel.X + Pad, top, this.panel.Width - Pad * 2 - 44, this.panel.Bottom - Pad - top);
        this.scrollbar = new MobileScrollbar(this.body.Right + 14, this.body.Y, 1, this.body.Height, 0, 40, false);
    }

    private int Columns => Math.Max(1, (this.body.Width + Gap) / (TileW + Gap));
    private int GridRows => (this.villagers.Count + this.Columns - 1) / this.Columns;
    private int VisibleGridRows => Math.Max(1, this.body.Height / (TileH + Gap));
    private int VisibleRows => Math.Max(1, (this.body.Height - 90) / RowHeight);
    private Rectangle CloseArea => new(this.panel.Right - Pad - 56, this.panel.Y + Pad - 6, 56, 56);
    private int BarTop => this.panel.Y + 94;
    private Rectangle BarArea => new(this.panel.X + Pad, this.BarTop, Math.Min(360, this.panel.Width / 3), 24);
    private int ChipsTop => this.panel.Y + 134;
    private Rectangle StartArea => new(this.panel.Right - Pad - 250, this.ChipsTop, 250, ButtonHeight);
    private Rectangle ClearArea => new(this.StartArea.X - Gap - 170, this.ChipsTop, 170, ButtonHeight);
    private Rectangle BackArea => new(this.body.X, this.ChipsTop, 130, ButtonHeight);
    private Rectangle PriceArea => new(this.BackArea.Right + Gap, this.ChipsTop, 190, ButtonHeight);
    private Rectangle NameArea => new(this.PriceArea.Right + Gap, this.ChipsTop, 150, ButtonHeight);

    private Rectangle Tile(int index)
    {
        int row = index / this.Columns - this.gridRow, col = index % this.Columns;
        return new Rectangle(this.body.X + col * (TileW + Gap), this.body.Y + row * (TileH + Gap), TileW, TileH);
    }

    private Rectangle Row(int index) => new(this.body.X, this.body.Y + (index - this.listRow) * RowHeight + 90, this.body.Width, RowHeight - 10);

    /// <summary>The two cards at the top of a villager's page which show the gifts chosen.</summary>
    private Rectangle SlotCard(int slot) => new(this.body.X + 330 + slot * 330, this.body.Y, 310, 80);

    /*********
    ** Input
    *********/
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.touch.Active)
            return;
        this.touch.Press(x, y);
        this.sawFingerDown = false;
        this.ticksSincePress = 0;
    }

    public override void leftClickHeld(int x, int y)
    {
        if (!this.touch.Active || this.touch.StartY < this.body.Y)
            return;
        if (this.current == null)
            this.gridRow = TouchScroll.Clamp(this.gridRow + this.touch.Move(x, y, TileH + Gap), this.GridRows, this.VisibleGridRows);
        else
            this.listRow = TouchScroll.Clamp(this.listRow + this.touch.Move(x, y, RowHeight), this.choices.Count, this.VisibleRows);
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);
        this.EndTouch();
    }

    private void EndTouch()
    {
        if (this.touch.Release())
            this.Tap(new Point(this.touch.StartX, this.touch.StartY));
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction)
    {
        int step = direction > 0 ? -1 : 1;
        if (this.current == null)
            this.gridRow = TouchScroll.Clamp(this.gridRow + step, this.GridRows, this.VisibleGridRows);
        else
            this.listRow = TouchScroll.Clamp(this.listRow + step, this.choices.Count, this.VisibleRows);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.Layout();
        this.Rebuild();
    }

    public override void update(GameTime time)
    {
        base.update(time);
        if (--this.refreshIn <= 0)
        {
            this.refreshIn = 180;
            this.Reload();
        }
        if (this.touch.Active)
        {
            this.ticksSincePress++;
            if (this.fingerDown())
                this.sawFingerDown = true;
            else if (this.sawFingerDown || this.ticksSincePress > 30)
                this.EndTouch();
        }
    }

    private void Changed()
    {
        this.save();
        this.stock = Storage.Count();
        this.Rebuild();
    }

    private void Tap(Point p)
    {
        if (this.CloseArea.Contains(p))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu();
            return;
        }

        if (this.current == null)
            this.TapGrid(p);
        else
            this.TapVillager(p);
    }

    private void TapGrid(Point p)
    {
        if (this.StartArea.Contains(p))
        {
            if (!this.plan.Active && this.plan.Waiting == 0)
                return;
            this.plan.Active = !this.plan.Active;
            Game1.playSound(this.plan.Active ? "reward" : "smallSelect");
            this.Changed();
            return;
        }
        if (this.ClearArea.Contains(p))
        {
            // only gifts which are not given yet; the ones already given stay counted
            foreach (var (name, picks) in this.plan.Picks.ToList())
                foreach (Pick pick in picks.Where(x => !x.Sent).ToList())
                    this.plan.Remove(name, pick);
            this.plan.Active = false;
            Game1.playSound("trashcan");
            this.Changed();
            return;
        }
        if (!this.body.Contains(p))
            return;
        for (int i = this.gridRow * this.Columns; i < Math.Min(this.villagers.Count, (this.gridRow + this.VisibleGridRows + 1) * this.Columns); i++)
        {
            if (!this.Tile(i).Contains(p) || this.Tile(i).Bottom > this.body.Bottom + 4)
                continue;
            this.current = this.villagers[i].Name;
            this.listRow = 0;
            Game1.playSound("smallSelect");
            this.Rebuild();
            return;
        }
    }

    private void TapVillager(Point p)
    {
        if (this.BackArea.Contains(p))
        {
            this.current = null;
            Game1.playSound("bigDeSelect");
            this.Rebuild();
            return;
        }
        if (this.PriceArea.Contains(p) || this.NameArea.Contains(p))
        {
            this.byPrice = this.PriceArea.Contains(p);
            Game1.playSound("smallSelect");
            this.Rebuild();
            return;
        }
        if (this.Npc is not NPC npc)
            return;

        // tapping a chosen gift takes it off again (gifts already given stay)
        var mine = this.plan.For(npc.Name);
        for (int slot = 0; slot < mine.Count; slot++)
        {
            if (this.SlotCard(slot).Contains(p) && !mine[slot].Sent)
            {
                this.plan.Remove(npc.Name, mine[slot]);
                Game1.playSound("trashcan");
                this.Changed();
                return;
            }
        }

        // tapping an item chooses it, if there is a free slot
        for (int i = this.listRow; i < Math.Min(this.choices.Count, this.listRow + this.VisibleRows); i++)
        {
            if (!this.Row(i).Contains(p) || this.Row(i).Bottom > this.body.Bottom + 4)
                continue;
            if (mine.Count >= Plan.Slots)
            {
                Game1.playSound("cancel");
                Game1.addHUDMessage(new HUDMessage($"{npc.displayName} already has {Plan.Slots} gifts. Tap one above to take it off first."));
                return;
            }
            this.plan.Add(npc.Name, new Pick { ItemId = this.choices[i].ItemId, Quality = this.choices[i].Quality });
            Game1.playSound("coin");
            this.Changed();
            return;
        }
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);
        SpriteText.drawStringWithScrollCenteredAt(b, "Qi's Kindness", this.panel.Center.X, this.panel.Y + 18);
        Ui.Draw(b, Icon.Close, this.CloseArea, Theme.Text);

        // progress towards 50 loved gifts
        int planned = this.plan.Planned;
        Rectangle bar = this.BarArea;
        Ui.Card(b, bar, Theme.Surface);
        int fill = (bar.Width - 8) * Math.Min(planned, Goal) / Goal;
        if (fill > 0)
            Ui.Fill(b, new Rectangle(bar.X + 4, bar.Y + 4, fill, bar.Height - 8), planned >= Goal ? new Color(110, 200, 70) : Theme.Gold);
        string summary = $"{planned} of {Goal} loved gifts planned";
        if (this.plan.Sent > 0)
            summary += $", {this.plan.Sent} given";
        Ui.Text(b, new Rectangle(bar.Right + 14, bar.Y - 4, 460, 30), summary, Theme.Text, bold: true, scale: 0.95f);
        string state = this.plan.Active
            ? $"Giving: {this.plan.Waiting} to go, one a morning each"
            : this.plan.Waiting > 0 ? "Not started" : "";
        Ui.Text(b, new Rectangle(bar.Right + 480, bar.Y - 4, Math.Max(100, this.CloseArea.X - bar.Right - 490), 30), state, this.plan.Active ? new Color(30, 110, 40) : Theme.Muted, scale: 0.85f, right: true);

        if (this.current == null)
            this.DrawGrid(b);
        else
            this.DrawVillager(b);
    }

    /// <summary>The game's own button box, as on its options and crafting screens.</summary>
    private static void Box(SpriteBatch b, Rectangle r, Color? tint = null) =>
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(256, 256, 10, 10), r.X, r.Y, r.Width, r.Height, tint ?? Color.White, 4f, false);

    private static void GameButton(SpriteBatch b, Rectangle area, string label, Color tint, bool enabled = true)
    {
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(256, 256, 10, 10), area.X, area.Y, area.Width, area.Height, enabled ? tint : Color.Gray * 0.7f, 4f, false);
        Ui.Text(b, new Rectangle(area.X + 8, area.Y, area.Width - 16, area.Height), label, enabled ? Theme.Text : Theme.Muted, bold: true, center: true);
    }

    private void DrawGrid(SpriteBatch b)
    {
        bool canStart = this.plan.Active || this.plan.Waiting > 0;
        GameButton(b, this.StartArea, this.plan.Active ? "Stop giving" : "Start: give from tomorrow", new Color(255, 232, 140), canStart);
        GameButton(b, this.ClearArea, "Clear plan", Color.White, this.plan.Waiting > 0);
        Ui.Text(b, new Rectangle(this.body.X, this.ChipsTop, this.ClearArea.X - this.body.X - 16, ButtonHeight), "Tap a villager to choose their loved gifts.", Theme.Muted, scale: 0.9f);

        if (this.villagers.Count == 0)
        {
            Ui.Text(b, new Rectangle(this.body.X, this.body.Y + 20, this.body.Width, 40), "You have not met any villagers yet.", Theme.Muted, center: true);
            return;
        }

        for (int i = this.gridRow * this.Columns; i < Math.Min(this.villagers.Count, (this.gridRow + this.VisibleGridRows + 1) * this.Columns); i++)
        {
            Rectangle tile = this.Tile(i);
            if (tile.Bottom > this.body.Bottom + 4)
                break;
            NPC npc = this.villagers[i];
            var picks = this.plan.For(npc.Name);
            bool full = picks.Count >= Plan.Slots;

            Box(b, tile);
            if (full)
                Ui.Fill(b, new Rectangle(tile.X + 8, tile.Y + 8, tile.Width - 16, tile.Height - 16), new Color(110, 200, 70) * 0.22f);
            if (npc.Portrait != null)
                b.Draw(npc.Portrait, new Rectangle(tile.Center.X - 48, tile.Y + 12, 96, 96), new Rectangle(0, 0, 64, 64), Color.White);
            Ui.Text(b, new Rectangle(tile.X + 6, tile.Y + 108, tile.Width - 12, 30), npc.displayName, Theme.Text, bold: true, center: true, scale: 0.9f);
            for (int slot = 0; slot < Plan.Slots; slot++)
            {
                var spot = new Rectangle(tile.Center.X - 66 + slot * 70, tile.Y + 142, 62, 46);
                Ui.Card(b, spot, Theme.Raised, Theme.SlotEdge);
                if (slot < picks.Count)
                {
                    Item gift = ItemRegistry.Create(picks[slot].ItemId, 1, picks[slot].Quality);
                    Ui.Item(b, gift, spot.Center.X - 22, spot.Center.Y - 22, 44, picks[slot].Sent ? 0.5f : 1f);
                    if (picks[slot].Sent)
                        Ui.Check(b, spot.Right - 24, spot.Bottom - 24, true);
                }
            }
        }
        this.DrawScrollbar(b, this.gridRow, this.GridRows, this.VisibleGridRows);
    }

    private void DrawVillager(SpriteBatch b)
    {
        NPC? npc = this.Npc;
        if (npc == null)
            return;

        GameButton(b, this.BackArea, "Back", Color.White);
        GameButton(b, this.PriceArea, "Highest price", this.byPrice ? new Color(255, 232, 140) : Color.White);
        GameButton(b, this.NameArea, "Name", !this.byPrice ? new Color(255, 232, 140) : Color.White);

        // who, and the two gifts chosen
        var face = new Rectangle(this.body.X, this.body.Y - 4, 96, 96);
        if (npc.Portrait != null)
            b.Draw(npc.Portrait, face, new Rectangle(0, 0, 64, 64), Color.White);
        Ui.Text(b, new Rectangle(face.Right + 8, this.body.Y + 10, 210, 36), npc.displayName, Theme.Text, bold: true);
        Ui.Text(b, new Rectangle(face.Right + 8, this.body.Y + 44, 210, 30), "loves these:", Theme.Muted, scale: 0.85f);

        var mine = this.plan.For(npc.Name);
        for (int slot = 0; slot < Plan.Slots; slot++)
        {
            Rectangle card = this.SlotCard(slot);
            Box(b, card, slot < mine.Count ? new Color(255, 232, 140) : Color.White * 0.5f);
            if (slot < mine.Count)
            {
                Pick pick = mine[slot];
                Item gift = ItemRegistry.Create(pick.ItemId, 1, pick.Quality);
                Ui.Item(b, gift, card.X + 14, card.Y + 12, 56);
                Ui.Text(b, new Rectangle(card.X + 78, card.Y + 6, card.Width - 90, 34), gift.DisplayName, Theme.Text, bold: true, scale: 0.85f);
                Ui.Text(b, new Rectangle(card.X + 78, card.Y + 40, card.Width - 90, 30), pick.Sent ? "given" : "tap to remove", pick.Sent ? new Color(30, 110, 40) : Theme.Muted, scale: 0.75f);
            }
            else
                Ui.Text(b, card, "empty", Theme.Muted, center: true, scale: 0.9f);
        }

        if (this.choices.Count == 0)
        {
            string why = this.config.MinimumOwned > 1
                ? $"No loved item which you own {this.config.MinimumOwned} or more of, in your bag and chests."
                : "No loved item in your bag and chests.";
            Ui.Text(b, new Rectangle(this.body.X, this.body.Y + 110, this.body.Width, 40), why, Theme.Muted, center: true);
            return;
        }

        for (int i = this.listRow; i < Math.Min(this.choices.Count, this.listRow + this.VisibleRows); i++)
        {
            Rectangle row = this.Row(i);
            if (row.Bottom > this.body.Bottom + 4)
                break;
            Stock s = this.choices[i];
            Box(b, row);
            Ui.Item(b, s.Sample, row.X + 14, row.Center.Y - 28, 56);
            string quality = s.Quality switch { 1 => "  silver", 2 => "  gold", 4 => "  iridium", _ => "" };
            Ui.Text(b, new Rectangle(row.X + 84, row.Y + 8, row.Width - 400, 30), s.Name + quality, Theme.Text, bold: true);
            int free = s.Count - this.plan.Reserved(s.ItemId, s.Quality);
            Ui.Text(b, new Rectangle(row.X + 84, row.Y + 38, row.Width - 400, 24), $"you have {s.Count}" + (free != s.Count ? $", {free} not set aside" : ""), Theme.Muted, scale: 0.78f);
            Ui.Text(b, new Rectangle(row.Right - 220, row.Y, 200, row.Height), s.Price + "g", Theme.Text, bold: true, right: true);
        }
        this.DrawScrollbar(b, this.listRow, this.choices.Count, this.VisibleRows);
    }

    private void DrawScrollbar(SpriteBatch b, int first, int count, int visible)
    {
        if (count <= visible || this.scrollbar == null)
            return;
        this.scrollbar.setPercentage(100f * first / Math.Max(1, count - visible));
        this.scrollbar.draw(b);
    }
}
