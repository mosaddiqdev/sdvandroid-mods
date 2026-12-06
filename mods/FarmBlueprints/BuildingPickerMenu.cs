using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.TokenizableStrings;

namespace FarmBlueprints;

/// <summary>Every building you could ever build. Pick one, then tap a tile to put it there.</summary>
internal class BuildingPickerMenu : FlatMenu
{
    private const int RowHeight = 124;

    private record Row(string Id, string Name, Point Size, int Cost, Texture2D? Texture, Rectangle Source);

    private readonly Hub hub;
    private readonly List<Row> rows = new();
    private Rectangle list, cancel;

    public BuildingPickerMenu(Hub hub) : base(hub.FingerDown)
    {
        this.hub = hub;
        foreach (var (id, data) in Game1.buildingData)
        {
            if (string.IsNullOrEmpty(data.Builder) || id.Contains("Cabin"))
                continue;
            Texture2D? texture = null;
            try
            {
                texture = Game1.content.Load<Texture2D>(data.Texture);
            }
            catch (Exception)
            {
            }
            Rectangle source = data.SourceRect.Width > 0 ? data.SourceRect : texture?.Bounds ?? Rectangle.Empty;
            this.rows.Add(new Row(id, TokenParser.ParseText(data.Name) ?? id, data.Size, data.BuildCost, texture, source));
        }
        this.rows = this.rows.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        this.Layout();
    }

    protected override float MaxScroll => Math.Max(0, this.rows.Count * RowHeight - this.list.Height);
    protected override float WheelStep => RowHeight * 2;

    protected override void Layout()
    {
        this.BaseLayout();
        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad + 84;
        int barTop = this.panel.Bottom - Pad - BarHeight;
        this.list = new Rectangle(left, top, right - left, barTop - Gap - 14 - top);
        this.scrollArea = this.list;
        this.cancel = new Rectangle(right - 220, barTop, 220, BarHeight);
        this.ClampScroll();
    }

    protected override void OnTap(int x, int y)
    {
        if (this.cancel.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu(false);
            return;
        }
        if (this.list.Contains(x, y))
        {
            int index = (int)((y - this.list.Y + this.scroll) / RowHeight);
            if (index >= 0 && index < this.rows.Count)
            {
                Game1.playSound("smallSelect");
                this.exitThisMenu(false);
                this.hub.PlaceBuilding(this.rows[index].Id);
            }
        }
    }

    public override void draw(SpriteBatch b)
    {
        this.DrawFrame(b, "Buildings");
        int left = this.panel.X + Pad, right = this.panel.Right - Pad;
        Ui.Text(b, new Rectangle(left, this.panel.Y + Pad + 40, 1200, 36), "Pick one, then tap a tile. The tile you tap is its top left corner.", Theme.Faint, scale: 0.9f);
        Ui.Fill(b, new Rectangle(left, this.list.Y - 14, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(left, this.cancel.Y - Gap, right - left, 2), Theme.Border);
        this.Clipped(b, this.list, () => this.DrawRows(b));
        this.DrawScrollbar(b, this.list);
        Ui.Button(b, this.cancel, "Cancel");
        this.drawMouse(b);
    }

    private void DrawRows(SpriteBatch b)
    {
        int first = Math.Max(0, (int)(this.scroll / RowHeight));
        int last = Math.Min(this.rows.Count - 1, (int)((this.scroll + this.list.Height) / RowHeight));
        for (int i = first; i <= last; i++)
        {
            Row row = this.rows[i];
            var area = new Rectangle(this.list.X, this.list.Y + i * RowHeight - (int)this.scroll, this.list.Width - 14, RowHeight);
            var pic = new Rectangle(area.X + 8, area.Y + 8, 150, RowHeight - 18);
            Ui.Card(b, pic, Theme.Raised);
            if (row.Texture != null && row.Source.Width > 0)
                Ui.Picture(b, row.Texture, row.Source, new Rectangle(pic.X + 8, pic.Y + 8, pic.Width - 16, pic.Height - 16), 1f);
            Ui.Text(b, new Rectangle(area.X + 184, area.Y + 14, area.Width - 200, 44), row.Name, Theme.Text, bold: true);
            Ui.Text(b, new Rectangle(area.X + 184, area.Y + 62, area.Width - 200, 34), $"{row.Size.X} x {row.Size.Y} tiles", Theme.Faint, scale: 0.85f);
            Ui.Fill(b, new Rectangle(area.X, area.Bottom - 2, area.Width, 2), Theme.Border * 0.6f);
        }
    }
}
