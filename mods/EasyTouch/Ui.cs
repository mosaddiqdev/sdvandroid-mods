using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace EasyTouch;

/// <summary>Buttons in the game's own wood and parchment style.</summary>
internal static class Ui
{
    private static Texture2D? junimo;

    public static void Box(SpriteBatch b, Rectangle r, Color? tint = null) =>
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), r.X, r.Y, r.Width, r.Height, tint ?? Color.White, 1f, false);

    public static void Button(SpriteBatch b, Rectangle r, string label, bool enabled = true)
    {
        Box(b, r);
        SpriteFont font = Game1.smallFont;
        Vector2 size = font.MeasureString(label);
        float scale = System.Math.Min(1f, (r.Width - 16) / System.Math.Max(1f, size.X));
        Vector2 at = new((int)(r.Center.X - size.X * scale / 2), (int)(r.Center.Y - size.Y * scale / 2) + 2);
        Color color = Game1.textColor * (enabled ? 1f : 0.4f);
        for (int i = 0; i < 2; i++)   // the game's font is thin, so draw it twice
            b.DrawString(font, label, at + new Vector2(i, 0), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    /// <summary>The toggle button: the game's own Junimo holding something over its head.</summary>
    public static void Junimo(SpriteBatch b, Rectangle r, bool on)
    {
        Box(b, r, on ? Color.White : Color.Gray);
        junimo ??= Game1.content.Load<Texture2D>("Characters\\Junimo");

        // frame 44 of the sheet (8 frames of 16x16 per row) is the first of the carrying animation
        Rectangle frame = new(64, 80, 16, 16);
        int size = (r.Width - 16) / 16 * 16;
        Rectangle at = new(r.Center.X - size / 2, r.Center.Y - size / 2, size, size);
        b.Draw(junimo, at, frame, on ? Color.LimeGreen : Color.DarkGray);
    }
}
