using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace FarmBlueprints;

/// <summary>Your saved blueprints on the left; on the right what the chosen one is, what it takes, and what to do with it.</summary>
internal class HomeMenu : FlatMenu
{
    private const int RowHeight = 92;

    private readonly Hub hub;
    private List<Blueprint> plans;
    private Blueprint? chosen;
    private Rectangle list, details, design, show, materials, delete;
    private bool sure;

    public HomeMenu(Hub hub) : base(hub.FingerDown)
    {
        this.hub = hub;
        this.plans = hub.List();
        this.chosen = this.plans.FirstOrDefault(p => p.File == hub.Active()?.File) ?? this.plans.FirstOrDefault();
        this.Layout();
    }

    protected override float MaxScroll => Math.Max(0, this.plans.Count * RowHeight - this.list.Height);
    protected override float WheelStep => RowHeight * 2;

    protected override void Layout()
    {
        this.BaseLayout();
        int left = this.panel.X + Pad, right = this.panel.Right - Pad, top = this.panel.Y + Pad + 76;
        int barTop = this.panel.Bottom - Pad - BarHeight;
        int bottom = barTop - Gap - 14;
        int listWidth = (right - left) * 38 / 100;
        this.list = new Rectangle(left, top, listWidth, bottom - top);
        this.scrollArea = this.list;
        this.details = new Rectangle(this.list.Right + 44, top, right - this.list.Right - 44, bottom - top);
        this.design = new Rectangle(left, barTop, 300, BarHeight);

        int w = 230;
        this.show = new Rectangle(right - w, barTop, w, BarHeight);
        this.materials = new Rectangle(this.show.X - 16 - 200, barTop, 200, BarHeight);
        this.delete = new Rectangle(this.materials.X - 16 - 150, barTop, 150, BarHeight);
        this.ClampScroll();
    }

    protected override void OnTap(int x, int y)
    {
        if (this.design.Contains(x, y))
        {
            Game1.playSound("bigSelect");
            this.exitThisMenu(false);
            this.hub.StartDesign();
            return;
        }

        if (this.chosen != null)
        {
            if (this.show.Contains(x, y))
            {
                Game1.playSound("smallSelect");
                this.exitThisMenu(false);
                if (this.hub.Active()?.File == this.chosen.File)
                    this.hub.HideGhost();
                else
                    this.hub.Show(this.chosen);
                return;
            }
            if (this.materials.Contains(x, y))
            {
                Game1.playSound("smallSelect");
                this.exitThisMenu(false);
                this.hub.OpenMaterials(this.chosen);
                return;
            }
            if (this.delete.Contains(x, y))
            {
                Game1.playSound(this.sure ? "trashcan" : "smallSelect");
                if (this.sure)
                {
                    this.hub.Delete(this.chosen);
                    this.plans = this.hub.List();
                    this.chosen = this.plans.FirstOrDefault();
                    this.ClampScroll();
                }
                this.sure = !this.sure;
                return;
            }
        }

        if (this.list.Contains(x, y))
        {
            int index = (int)((y - this.list.Y + this.scroll) / RowHeight);
            if (index >= 0 && index < this.plans.Count && this.plans[index] != this.chosen)
            {
                Game1.playSound("smallSelect");
                this.chosen = this.plans[index];
                this.sure = false;
            }
        }
    }

    public override void draw(SpriteBatch b)
    {
        this.DrawFrame(b, "Blueprints");
        int left = this.panel.X + Pad, right = this.panel.Right - Pad;
        Ui.Text(b, new Rectangle(left + 330, this.panel.Y + Pad, 700, 56), "Design on an empty farm, then see it on your real one", Theme.Faint, scale: 0.85f);
        Ui.Fill(b, new Rectangle(left, this.list.Y - 14, right - left, 2), Theme.Border);
        Ui.Fill(b, new Rectangle(this.list.Right + 21, this.list.Y, 2, this.list.Height), Theme.Border);
        Ui.Fill(b, new Rectangle(left, this.design.Y - Gap, right - left, 2), Theme.Border);

        if (this.plans.Count == 0)
        {
            Ui.Text(b, new Rectangle(this.list.X, this.list.Y + 20, this.list.Width, 48), "Nothing saved yet", Theme.Text, bold: true);
            Ui.Text(b, new Rectangle(this.list.X, this.list.Y + 70, this.list.Width, 36), "Tap Design new, build on the empty", Theme.Faint, scale: 0.85f);
            Ui.Text(b, new Rectangle(this.list.X, this.list.Y + 104, this.list.Width, 36), "farm, then save your design.", Theme.Faint, scale: 0.85f);
        }
        else
            this.Clipped(b, this.list, () => this.DrawList(b));
        this.DrawScrollbar(b, this.list);

        if (this.chosen != null)
            this.DrawDetails(b, this.chosen);

        Ui.Button(b, this.design, "Design new", primary: this.plans.Count == 0);
        if (this.chosen != null)
        {
            bool active = this.hub.Active()?.File == this.chosen.File;
            Ui.Button(b, this.show, active ? "Hide on map" : "Show on map", primary: !active);
            Ui.Button(b, this.materials, "Materials");
            Ui.Button(b, this.delete, this.sure ? "Sure?" : "Delete", text: this.sure ? Theme.Danger : Theme.Muted);
        }
        this.drawMouse(b);
    }

    private void DrawList(SpriteBatch b)
    {
        int first = Math.Max(0, (int)(this.scroll / RowHeight));
        int last = Math.Min(this.plans.Count - 1, (int)((this.scroll + this.list.Height) / RowHeight));
        for (int i = first; i <= last; i++)
        {
            Blueprint plan = this.plans[i];
            bool on = plan == this.chosen;
            var row = new Rectangle(this.list.X, this.list.Y + i * RowHeight - (int)this.scroll, this.list.Width - 14, RowHeight);
            if (on)
            {
                Ui.Fill(b, row, Theme.Selected * 0.8f);
                Ui.Fill(b, new Rectangle(row.X, row.Y, 6, row.Height - 2), Theme.Accent);
            }
            Ui.Text(b, new Rectangle(row.X + 22, row.Y + 10, row.Width - 120, 40), plan.Name, Theme.Text, bold: on, scale: 1.05f);
            Ui.Text(b, new Rectangle(row.X + 22, row.Y + 50, row.Width - 120, 30), $"{plan.Pieces.Count} pieces, {plan.Width} x {plan.Height} tiles", Theme.Faint, scale: 0.8f);
            if (this.hub.Active()?.File == plan.File)
                Ui.Text(b, new Rectangle(row.Right - 110, row.Y, 100, row.Height), "shown", Colors.Have, bold: true, right: true, scale: 0.85f);
            Ui.Fill(b, new Rectangle(row.X, row.Bottom - 2, row.Width, 2), Theme.Border * 0.6f);
        }
    }

    private void DrawDetails(SpriteBatch b, Blueprint plan)
    {
        var d = this.details;
        Ui.Text(b, new Rectangle(d.X, d.Y, d.Width, 52), plan.Name, Theme.Text, bold: true, scale: 1.3f);
        Ui.Text(b, new Rectangle(d.X, d.Y + 52, d.Width, 30), plan.Made.Length > 0 ? "Made " + plan.Made : "", Theme.Faint, scale: 0.85f);
        Ui.Text(b, new Rectangle(d.X, d.Y + 88, d.Width, 36), plan.Describe(), Theme.Muted, scale: 0.9f);

        Ui.Fill(b, new Rectangle(d.X, d.Y + 134, d.Width, 2), Theme.Border);
        Ui.Text(b, new Rectangle(d.X, d.Y + 146, d.Width, 36), "What it takes", Theme.Text, bold: true, scale: 0.95f);

        var need = Materials.Needs(plan);
        var have = Materials.Have(need.Keys);
        int y = d.Y + 190, shown = 0;
        foreach (var (id, count) in need.OrderByDescending(p => p.Value))
        {
            if (y + 56 > d.Bottom - 30)
                break;
            int owned = have.GetValueOrDefault(id);
            if (id != Materials.Gold)
            {
                var slot = new Rectangle(d.X, y, 52, 52);
                Ui.Card(b, slot, Theme.Raised);
                Ui.Item(b, ItemRegistry.Create(id), slot.X + 4, slot.Y + 4, 44);
            }
            Ui.Text(b, new Rectangle(d.X + 68, y, d.Width - 260, 52), Materials.Name(id), Theme.Text, scale: 0.9f);
            Color tone = owned >= count ? Colors.Have : Colors.Lack;
            Ui.Text(b, new Rectangle(d.Right - 190, y, 190, 52), $"{Math.Min(owned, count)} / {count}", tone, bold: true, right: true, scale: 0.9f);
            y += 58;
            shown++;
        }
        if (shown < need.Count)
            Ui.Text(b, new Rectangle(d.X, y, d.Width, 30), $"and {need.Count - shown} more. See Materials.", Theme.Faint, scale: 0.8f);
    }
}
