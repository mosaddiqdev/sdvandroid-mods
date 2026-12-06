using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace FarmBlueprints;

/// <summary>Everything a blueprint takes, how many you have, and what is still missing.</summary>
internal class MaterialsMenu : FlatMenu
{
    private const int RowHeight = 84;

    private readonly Hub hub;
    private readonly Blueprint plan;
    private readonly List<(string Id, int Need, int Have)> rows = new();
    private Rectangle list, filter, back;
    private bool onlyMissing;

    public MaterialsMenu(Hub hub, Blueprint plan) : base(hub.FingerDown)
    {
        this.hub = hub;
        this.plan = plan;
        var need = Materials.Needs(plan);
        var have = Materials.Have(need.Keys);
        foreach (var (id, count) in need)
            this.rows.Add((id, count, have.GetValueOrDefault(id)));
        this.rows.Sort((a, b) =>
        {
            int missingA = a.Have >= a.Need ? 1 : 0, missingB = b.Have >= b.Need ? 1 : 0;
            return missingA != missingB ? missingA.CompareTo(missingB) : string.Compare(Materials.Name(a.Id), Materials.Name(b.Id), StringComparison.OrdinalIgnoreCase);
        });
        this.Layout();
    }

    private IEnumerable<(string Id, int Need, int Have)> Shown => this.onlyMissing ? this.rows.Where(r => r.Have < r.Need) : this.rows;
    protected override float MaxScroll => Math.Max(0, this.Shown.Count() * RowHeight - this.list.Height);
    protected override float WheelStep => RowHeight * 2;

    protected override void Layout()
    {
        this.BaseLayout();
        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad + 84;
        int barTop = this.panel.Bottom - Pad - BarHeight;
        this.list = new Rectangle(left, top, right - left, barTop - Gap - 14 - top);
        this.scrollArea = this.list;
        this.back = new Rectangle(right - 200, barTop, 200, BarHeight);
        this.filter = new Rectangle(left, barTop, 340, BarHeight);
        this.ClampScroll();
    }

    protected override void OnTap(int x, int y)
    {
        if (this.back.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu(false);
        }
        else if (this.filter.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            this.onlyMissing = !this.onlyMissing;
            this.scroll = 0;
        }
    }

    public override void draw(SpriteBatch b)
    {
        this.DrawFrame(b, "Materials");
        int left = this.panel.X + Pad, right = this.panel.Right - Pad;
        int enough = this.rows.Count(r => r.Have >= r.Need);
        Ui.Text(b, new Rectangle(left, this.panel.Y + Pad + 40, 900, 36), this.plan.Name, Theme.Text, bold: true, scale: 0.95f);
        Ui.Text(b, new Rectangle(right - 700, this.panel.Y + Pad + 40, 700, 36),
            $"{enough} of {this.rows.Count} materials ready", enough == this.rows.Count ? Colors.Have : Theme.Muted, right: true, scale: 0.9f);
        Ui.Fill(b, new Rectangle(left, this.list.Y - 14, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(left, this.back.Y - Gap, right - left, 2), Theme.Border);

        var shown = this.Shown.ToList();
        if (shown.Count == 0)
            Ui.Text(b, this.list, "You have everything.", Colors.Have, bold: true, center: true);
        else
            this.Clipped(b, this.list, () => this.DrawRows(b, shown));
        this.DrawScrollbar(b, this.list);

        Ui.Button(b, this.filter, this.onlyMissing ? "Showing: only missing" : "Showing: everything");
        Ui.Button(b, this.back, "Back", primary: true);
        this.drawMouse(b);
    }

    private void DrawRows(SpriteBatch b, List<(string Id, int Need, int Have)> shown)
    {
        int first = Math.Max(0, (int)(this.scroll / RowHeight));
        int last = Math.Min(shown.Count - 1, (int)((this.scroll + this.list.Height) / RowHeight));
        for (int i = first; i <= last; i++)
        {
            var (id, need, have) = shown[i];
            var row = new Rectangle(this.list.X, this.list.Y + i * RowHeight - (int)this.scroll, this.list.Width - 14, RowHeight);
            if (id != Materials.Gold)
            {
                var slot = new Rectangle(row.X + 8, row.Center.Y - 31, 62, 62);
                Ui.Card(b, slot, Theme.Raised);
                Ui.Item(b, ItemRegistry.Create(id), slot.X + 5, slot.Y + 5, 52);
            }
            Ui.Text(b, new Rectangle(row.X + 92, row.Y, row.Width - 520, row.Height), Materials.Name(id), Theme.Text);
            bool enough = have >= need;
            Color tone = enough ? Colors.Have : Colors.Lack;
            Ui.Text(b, new Rectangle(row.Right - 410, row.Y, 190, row.Height), $"{Math.Min(have, need)} / {need}", tone, bold: true, right: true);
            Ui.Text(b, new Rectangle(row.Right - 200, row.Y, 190, row.Height), enough ? "ready" : $"need {need - have} more", tone, right: true, scale: 0.85f);
            Ui.Fill(b, new Rectangle(row.X, row.Bottom - 2, row.Width, 2), Theme.Border * 0.6f);
        }
    }
}
