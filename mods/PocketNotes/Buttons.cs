using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace PocketNotes;

/// <summary>The notes button: the game's HUD button shape with a small sheet of paper on it.</summary>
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

    public static void Draw(SpriteBatch b, Rectangle r, float opacity)
    {
        Tile(b, r, opacity);

        // a sheet of paper with three lines of writing
        int u = Math.Max(2, r.Width / 16);
        int w = u * 8, h = u * 10;
        int x = r.Center.X - w / 2, y = r.Center.Y - Pixel - h / 2;
        void Box(int bx, int by, int bw, int bh, Color c) => b.Draw(Game1.staminaRect, new Rectangle(bx, by, bw, bh), c * opacity);
        Box(x - u / 2, y - u / 2, w + u, h + u, new Color(86, 22, 12));
        Box(x, y, w, h, new Color(255, 244, 214));
        for (int i = 0; i < 4; i++)
            Box(x + u, y + u + i * u * 2 + u / 2, i == 3 ? u * 3 : w - u * 2, Math.Max(1, u / 2 + 1), new Color(139, 84, 28));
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
