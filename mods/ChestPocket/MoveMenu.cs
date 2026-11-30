using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>Shown while an icon is being dragged, so the game doesn't react to the finger.</summary>
internal class MoveMenu : IClickableMenu
{
    private readonly Action<SpriteBatch> drawIcons;

    public MoveMenu(Action<SpriteBatch> drawIcons)
    {
        this.drawIcons = drawIcons;
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true) { }
    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void draw(SpriteBatch b)
    {
        Rectangle view = UiView.Rect;
        b.Draw(Game1.fadeToBlackRect, view, Color.Black * 0.35f);
        this.drawIcons(b);

        const string hint = "Drag, then lift your finger";
        Vector2 size = Game1.smallFont.MeasureString(hint);
        var box = new Rectangle((int)(view.Width - size.X) / 2 - 20, view.Height / 2 - 30, (int)size.X + 40, (int)size.Y + 24);
        Ui.GameBox(b, box);
        b.DrawString(Game1.smallFont, hint, new Vector2(box.X + 20, box.Y + 14), Game1.textColor);
    }
}
