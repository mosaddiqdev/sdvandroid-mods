using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace WalnutRecount;

/// <summary>Every golden walnut source, how many you have, and a tick when it is done.</summary>
internal class TrackerMenu : IClickableMenu
{
    private enum Kind { Area, Way, Part }

    private sealed record Line(Kind Kind, string Text, string Detail, string Count, bool Done, string? WayKey, bool Expandable, bool Open);

    private const int Margin = 8, Pad = 22, RowHeight = 76, Gap = 8, ButtonHeight = 52;

    private readonly Action recount, toggleMarkers;
    private readonly Func<bool> markersOn;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();
    private readonly HashSet<string> open = new();

    private List<Way> ways = new();
    private List<Line> lines = new();
    private bool missingOnly, sawFingerDown;
    private int firstRow, ticksSincePress, refreshIn;
    private Rectangle panel, list;
    private MobileScrollbar? scrollbar;

    public TrackerMenu(Action recount, Func<bool> fingerDown, Func<bool> markersOn, Action toggleMarkers)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.recount = recount;
        this.markersOn = markersOn;
        this.toggleMarkers = toggleMarkers;
        this.fingerDown = fingerDown;
        this.Layout();
        this.Reload();
    }

    /*********
    ** Data
    *********/
    private void Reload()
    {
        this.ways = Walnuts.Build();
        this.Rebuild();
    }

    private static string Key(Way way) => way.Area + "/" + way.Name;

    private void Rebuild()
    {
        this.lines = new List<Line>();
        foreach (string area in Walnuts.Areas)
        {
            var inArea = this.ways.Where(w => w.Area == area).ToList();
            var shown = this.missingOnly ? inArea.Where(w => !w.Done).ToList() : inArea;
            if (shown.Count == 0)
                continue;

            int found = inArea.Sum(w => w.Found), total = inArea.Sum(w => w.Total);
            this.lines.Add(new Line(Kind.Area, area, "", $"{found}/{total}", found >= total, null, false, false));
            foreach (Way way in shown)
            {
                bool many = way.Parts.Count > 1, expanded = many && this.open.Contains(Key(way));
                this.lines.Add(new Line(Kind.Way, way.Name, way.Hint, $"{way.Found}/{way.Total}", way.Done, Key(way), many, expanded));
                if (!expanded)
                    continue;
                foreach (Part part in way.Parts.Where(p => !this.missingOnly || !p.Done))
                    this.lines.Add(new Line(Kind.Part, part.Label, "", part.Value > 1 ? $"{Math.Min(part.Value, part.Found)}/{part.Value}" : "", part.Done, null, false, false));
            }
        }
        this.firstRow = TouchScroll.Clamp(this.firstRow, this.lines.Count, this.VisibleRows);
    }

    /*********
    ** Layout
    *********/
    private void Layout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int top = this.ChipsTop + ButtonHeight + 12;
        this.list = new Rectangle(this.panel.X + Pad, top, this.panel.Width - Pad * 2 - 44, this.panel.Bottom - Pad - top);
        // the game's own scrollbar, as on its crafting page
        this.scrollbar = new MobileScrollbar(this.list.Right + 14, this.list.Y, 1, this.list.Height, 0, 40, false);
    }

    private int VisibleRows => Math.Max(1, this.list.Height / RowHeight);
    private Rectangle CloseArea => new(this.panel.Right - Pad - 56, this.panel.Y + Pad - 6, 56, 56);
    private Rectangle BarArea => new(this.panel.X + Pad, this.panel.Y + 94, Math.Min(360, this.panel.Width / 3), 24);
    private int NoteWidth => Math.Max(120, this.CloseArea.X - (this.BarArea.Right + 12) - 8);
    private int ChipsTop => this.panel.Y + 134;
    private Rectangle AllArea => new(this.list.X, this.ChipsTop, 110, ButtonHeight);
    private Rectangle MissingArea => new(this.AllArea.Right + Gap, this.ChipsTop, 220, ButtonHeight);
    private Rectangle MarkersArea => new(this.MissingArea.Right + Gap, this.ChipsTop, 230, ButtonHeight);
    private Rectangle RecountArea => new(this.panel.Right - Pad - 180, this.ChipsTop, 180, ButtonHeight);
    private Rectangle RowArea(int index) => new(this.list.X, this.list.Y + (index - this.firstRow) * RowHeight, this.list.Width, RowHeight - 10);

    /*********
    ** Input
    *********/
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // act when the finger lifts, so a drag can scroll without choosing anything
        if (this.touch.Active)
            return;
        this.touch.Press(x, y);
        this.sawFingerDown = false;
        this.ticksSincePress = 0;
    }

    public override void leftClickHeld(int x, int y)
    {
        if (!this.touch.Active || this.touch.StartY < this.list.Y)
            return;
        this.Scroll(this.touch.Move(x, y, RowHeight));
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

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -1 : 1);

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.Layout();
        this.Rebuild();
    }

    public override void update(GameTime time)
    {
        base.update(time);

        // someone else in co-op can find a walnut while this is open
        if (--this.refreshIn <= 0)
        {
            this.refreshIn = 60;
            this.Reload();
        }

        // backup in case the game doesn't report the finger lifting
        if (this.touch.Active)
        {
            this.ticksSincePress++;
            if (this.fingerDown())
                this.sawFingerDown = true;
            else if (this.sawFingerDown || this.ticksSincePress > 30)
                this.EndTouch();
        }
    }

    private void Scroll(int rows) => this.firstRow = TouchScroll.Clamp(this.firstRow + rows, this.lines.Count, this.VisibleRows);

    private void Tap(Point p)
    {
        if (this.CloseArea.Contains(p))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu();
            return;
        }
        if (this.AllArea.Contains(p) || this.MissingArea.Contains(p))
        {
            this.missingOnly = this.MissingArea.Contains(p);
            Game1.playSound("smallSelect");
            this.Rebuild();
            return;
        }
        if (this.MarkersArea.Contains(p))
        {
            this.toggleMarkers();
            Game1.playSound("smallSelect");
            return;
        }
        if (this.RecountArea.Contains(p))
        {
            this.recount();
            this.Reload();
            return;
        }
        if (!this.list.Contains(p))
            return;

        int index = this.firstRow + (p.Y - this.list.Y) / RowHeight;
        if (index < 0 || index >= this.lines.Count || !this.RowArea(index).Contains(p))
            return;
        Line line = this.lines[index];
        if (line is { Kind: Kind.Way, Expandable: true })
        {
            if (!this.open.Remove(line.WayKey!))
                this.open.Add(line.WayKey!);
            Game1.playSound("smallSelect");
            this.Rebuild();
        }
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);

        int found = Walnuts.FoundTotal(this.ways), counter = Game1.netWorldState.Value.GoldenWalnutsFound;
        SpriteText.drawStringWithScrollCenteredAt(b, "Golden Walnuts", this.panel.Center.X, this.panel.Y + 18);
        Ui.Draw(b, Icon.Close, this.CloseArea, Theme.Text);

        // progress
        Rectangle bar = this.BarArea;
        Ui.Card(b, bar, Theme.Surface);
        int fill = (bar.Width - 8) * Math.Min(found, Walnuts.Total) / Walnuts.Total;
        if (fill > 0)
            Ui.Fill(b, new Rectangle(bar.X + 4, bar.Y + 4, fill, bar.Height - 8), Theme.Gold);
        string summary = found >= Walnuts.Total ? "All 130 found" : $"{found} of {Walnuts.Total} found, {Walnuts.Total - found} to go";
        Ui.Text(b, new Rectangle(bar.Right + 14, bar.Y - 4, 340, 30), summary, Theme.Text, bold: true, scale: 0.95f);
        if (counter != found)
        {
            int noteLeft = bar.Right + 14 + 340;
            Ui.Text(b, new Rectangle(noteLeft, bar.Y - 4, Math.Max(100, this.CloseArea.X - noteLeft - 8), 30), $"Game counter says {counter}: tap Recount", Theme.Danger, scale: 0.8f, right: true);
        }

        // filter and recount
        Chip(b, this.AllArea, "All", !this.missingOnly);
        Chip(b, this.MissingArea, "Missing only", this.missingOnly);
        GameButton(b, this.MarkersArea, this.markersOn() ? "Markers: on" : "Markers: off", this.markersOn() ? new Color(255, 232, 140) : Color.White);
        GameButton(b, this.RecountArea, "Recount", new Color(255, 232, 140));

        this.DrawList(b);
    }

    private static void Chip(SpriteBatch b, Rectangle area, string label, bool on) =>
        GameButton(b, area, label, on ? new Color(255, 232, 140) : Color.White);

    /// <summary>The game's own button box, as used by its options screen.</summary>
    private static void GameButton(SpriteBatch b, Rectangle area, string label, Color tint)
    {
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(256, 256, 10, 10), area.X, area.Y, area.Width, area.Height, tint, 4f, false);
        Ui.Text(b, new Rectangle(area.X + 8, area.Y, area.Width - 16, area.Height), label, Theme.Text, bold: true, center: true);
    }

    private void DrawList(SpriteBatch b)
    {
        if (this.lines.Count == 0)
        {
            Ui.Text(b, new Rectangle(this.list.X, this.list.Y + 20, this.list.Width, 40), "Nothing missing. Every walnut is found.", Theme.Muted, center: true);
            return;
        }

        for (int i = this.firstRow; i < Math.Min(this.lines.Count, this.firstRow + this.VisibleRows); i++)
        {
            Line line = this.lines[i];
            Rectangle row = this.RowArea(i);
            Color text = line.Done ? Theme.Muted : Theme.Text;

            switch (line.Kind)
            {
                case Kind.Area:
                    SpriteText.drawString(b, line.Text, row.X + 6, row.Y + 16);
                    SpriteText.drawString(b, line.Count, row.Right - 6 - SpriteText.getWidthOfString(line.Count), row.Y + 16);
                    Ui.Fill(b, new Rectangle(row.X, row.Bottom - 2, row.Width, 3), Theme.Border);
                    break;

                case Kind.Way:
                    // unfinished rows are the bright orange game box; finished ones fade back into the panel
                    IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(256, 256, 10, 10), row.X, row.Y, row.Width, row.Height,
                        line.Done ? Color.White * 0.4f : Color.White, 4f, false);
                    Ui.Check(b, row.X + 18, row.Center.Y - 18, line.Done);
                    int right = row.Right - 130 - (line.Expandable ? 40 : 0);
                    Ui.Text(b, new Rectangle(row.X + 70, row.Y + 8, right - row.X - 70, 30), line.Text, Theme.Text, bold: true);
                    Ui.Text(b, new Rectangle(row.X + 70, row.Y + 38, right - row.X - 70, 24), line.Detail, Theme.Muted, scale: 0.78f);
                    Ui.Text(b, new Rectangle(row.Right - 130 - (line.Expandable ? 40 : 0), row.Y, 112, row.Height), line.Count,
                        line.Done ? new Color(30, 110, 40) : Theme.Text, bold: true, right: true);
                    if (line.Expandable)
                        Ui.IconButton(b, new Rectangle(row.Right - 48, row.Y, 36, row.Height), line.Open ? Icon.Up : Icon.Down, Theme.Muted, 24);
                    break;

                default:
                    Ui.Fill(b, new Rectangle(row.X + 40, row.Y, row.Width - 40, row.Height), Theme.Surface * 0.55f);
                    Ui.Check(b, row.X + 52, row.Center.Y - 14, line.Done);
                    Ui.Text(b, new Rectangle(row.X + 100, row.Y, row.Width - 230, row.Height), line.Text, text, scale: 0.9f);
                    Ui.Text(b, new Rectangle(row.Right - 120, row.Y, 106, row.Height), line.Count, text, right: true, scale: 0.9f);
                    break;
            }
        }

        if (this.lines.Count > this.VisibleRows && this.scrollbar != null)
        {
            this.scrollbar.setPercentage(100f * this.firstRow / Math.Max(1, this.lines.Count - this.VisibleRows));
            this.scrollbar.draw(b);
        }
    }
}
