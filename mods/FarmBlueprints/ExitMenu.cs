using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace FarmBlueprints;

/// <summary>Leaving the practice farm: name the design and keep it, or leave without keeping it.</summary>
internal class ExitMenu : FlatMenu
{
    private readonly Hub hub;
    private string name;
    private Rectangle field, save, discard, stay;

    public ExitMenu(Hub hub, string suggested) : base(hub.FingerDown)
    {
        this.hub = hub;
        this.name = suggested;
        this.Layout();
    }

    protected override float MaxScroll => 0;
    protected override float WheelStep => 0;

    protected override void Layout()
    {
        this.BaseLayout();
        int w = Math.Min(760, this.panel.Width - Pad * 4);
        int x = this.panel.Center.X - w / 2, y = this.panel.Y + Pad + 200;
        this.field = new Rectangle(x, y, w, 72);
        this.save = new Rectangle(x, y + 120, w, BarHeight + 10);
        this.stay = new Rectangle(x, y + 210, w, BarHeight + 10);
        this.discard = new Rectangle(x, y + 300, w, BarHeight + 10);
        this.scrollArea = Rectangle.Empty;
    }

    protected override void OnTap(int x, int y)
    {
        if (this.field.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            this.AskText("Name this blueprint", this.name, text =>
            {
                if (text.Length > 0)
                    this.name = text;
            });
        }
        else if (this.save.Contains(x, y) && this.hub.DesignPieces() > 0)
        {
            Game1.playSound("bigSelect");
            this.exitThisMenu(false);
            this.hub.SaveAndLeave(this.name, true);
        }
        else if (this.stay.Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu(false);
        }
        else if (this.discard.Contains(x, y))
        {
            Game1.playSound("trashcan");
            this.exitThisMenu(false);
            this.hub.SaveAndLeave(this.name, false);
        }
    }

    public override void draw(SpriteBatch b)
    {
        this.DrawFrame(b, "Leave the practice farm");
        int pieces = this.hub.DesignPieces();
        Ui.Text(b, new Rectangle(this.field.X, this.field.Y - 80, this.field.Width, 40), pieces == 0 ? "Nothing built yet." : $"You built {pieces} pieces.", Theme.Muted, bold: true);
        Ui.Text(b, new Rectangle(this.field.X, this.field.Y - 44, this.field.Width, 32), "Name", Theme.Faint, scale: 0.8f);
        Ui.Card(b, this.field, Theme.Surface, Theme.Border);
        Ui.Text(b, new Rectangle(this.field.X + 22, this.field.Y, this.field.Width - 100, this.field.Height), this.name, Theme.Text, bold: true);
        Ui.IconButton(b, new Rectangle(this.field.Right - 70, this.field.Y, 60, this.field.Height), Icon.Pencil, Theme.Muted, 32);

        Ui.Button(b, this.save, pieces > 0 ? "Save blueprint and leave" : "Nothing to save", primary: pieces > 0, text: pieces > 0 ? null : Theme.Faint);
        Ui.Button(b, this.stay, "Keep designing");
        Ui.Button(b, this.discard, "Leave without saving", text: Theme.Danger);
        this.drawMouse(b);
    }
}
