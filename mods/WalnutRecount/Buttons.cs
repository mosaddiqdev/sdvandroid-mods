using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace WalnutRecount;

/// <summary>The recount button, drawn like the game's own HUD buttons with a golden walnut on it.</summary>
internal static class Buttons
{
    private const int Pixel = 4;

    private static readonly Color Outline = new(132, 54, 5);
    private static readonly Color Highlight = new(247, 184, 9);
    private static readonly Color Face = new(220, 123, 6);
    private static readonly Color Side = new(138, 65, 10);
    private static readonly Color Lip = new(178, 79, 0);
    private static readonly Color LipDark = new(155, 74, 27);
    private static readonly Color Shadow = new(91, 43, 41);

    public static void Draw(SpriteBatch b, Rectangle r, float opacity, bool plus = false)
    {
        Tile(b, r, opacity);

        var data = ItemRegistry.GetDataOrErrorItem("(O)73");   // golden walnut
        int size = r.Width - Pixel * 7;
        var area = new Rectangle(r.Center.X - size / 2, r.Center.Y - Pixel - size / 2, size, size);
        b.Draw(data.GetTexture(), area, data.GetSourceRect(), Color.White * opacity);

        if (plus)
        {
            // a little plus in the corner: this button gives walnuts
            int u = Math.Max(2, r.Width / 20), x = r.Right - u * 8, y = r.Y + u * 3;
            Color dark = new Color(86, 22, 12) * opacity, light = new Color(120, 230, 90) * opacity;
            b.Draw(Game1.staminaRect, new Rectangle(x - u, y + u * 2 - u, u * 7, u * 3), dark);
            b.Draw(Game1.staminaRect, new Rectangle(x + u * 2 - u, y - u, u * 3, u * 7), dark);
            b.Draw(Game1.staminaRect, new Rectangle(x, y + u * 2, u * 5, u), light);
            b.Draw(Game1.staminaRect, new Rectangle(x + u * 2, y, u, u * 5), light);
        }
    }

    private static void Tile(SpriteBatch b, Rectangle r, float opacity)
    {
        int w = Math.Max(8, r.Width / Pixel), h = Math.Max(8, r.Height / Pixel);
        int ox = r.X + (r.Width - w * Pixel) / 2, oy = r.Y + (r.Height - h * Pixel) / 2;

        void Fill(int x, int y, int cols, int rows, Color color) =>
            b.Draw(Game1.staminaRect, new Rectangle(ox + x * Pixel, oy + y * Pixel, cols * Pixel, rows * Pixel), color * opacity);

        int inner = w - 4;
        Fill(2, 0, inner, 1, Outline);
        Fill(2, 1, inner, 1, Highlight);
        Fill(1, 1, 1, 1, Outline);
        Fill(w - 2, 1, 1, 1, Outline);
        Fill(1, 2, 1, 1, Highlight);
        Fill(w - 2, 2, 1, 1, Highlight);
        Fill(1, 3, 1, h - 6, Side);
        Fill(w - 2, 3, 1, h - 6, Side);
        Fill(0, 3, 1, h - 6, Shadow);
        Fill(w - 1, 3, 1, h - 6, Shadow);
        Fill(2, 2, inner, h - 5, Face);
        Fill(1, h - 3, 1, 1, Side);
        Fill(w - 2, h - 3, 1, 1, Side);
        Fill(2, h - 3, inner, 1, Lip);
        Fill(1, h - 2, 1, 1, Lip);
        Fill(w - 2, h - 2, 1, 1, Lip);
        Fill(2, h - 2, inner, 1, LipDark);
        Fill(2, h - 1, inner, 1, Shadow);
    }
}
