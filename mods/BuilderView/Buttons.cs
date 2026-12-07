using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace BuilderView;

/// <summary>The HUD button: the game's tile shape with this mod's own pixel icon on it.</summary>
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
        Mark(b, r, opacity);
    }

    /// <summary>
    /// The icon: a viewfinder (four corner brackets) around nine tiles with the middle one lit. 12 by 12 art pixels.
    /// </summary>
    private static void Mark(SpriteBatch b, Rectangle r, float opacity)
    {
        const int N = 12;
        int unit = Math.Max(2, r.Width * 6 / 10 / N);
        int left = r.Center.X - N * unit / 2, top = r.Center.Y - Pixel - N * unit / 2 + unit;

        bool Bracket(int x, int y) => ((x < 3 || x > 8) && (y == 0 || y == N - 1)) || ((y < 3 || y > 8) && (x == 0 || x == N - 1));
        // nine tiles (2 by 2 art pixels, 1 apart) at 2-3, 5-6 and 8-9
        bool Tile(int x, int y) => x is >= 2 and <= 9 && y is >= 2 and <= 9 && (x - 2) % 3 != 2 && (y - 2) % 3 != 2;
        bool Lit(int x, int y) => x is 5 or 6 && y is 5 or 6;

        void Cell(int x, int y, Color color) =>
            b.Draw(Game1.staminaRect, new Rectangle(left + x * unit, top + y * unit, unit, unit), color * opacity);

        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                if (Bracket(x, y) || Tile(x, y))
                    Cell(x, y, Lit(x, y) ? new Color(255, 236, 110) : new Color(255, 248, 226));
            }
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
