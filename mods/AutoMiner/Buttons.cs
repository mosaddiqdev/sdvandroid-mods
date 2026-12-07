using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AutoMiner;

/// <summary>The HUD button: the game's tile shape with this mod's own pixel icon (a pickaxe, or a stop square while running).</summary>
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

    private static readonly string[] Pick =
    {
        "...XXXXXX...",
        ".XXXXXXXXXX.",
        "XX...HH...XX",
        "X....HH....X",
        ".....HH.....",
        ".....HH.....",
        ".....HH.....",
        ".....HH.....",
        ".....HH.....",
        ".....HH.....",
        ".....HH.....",
        ".....HH....."
    };

    public static void Draw(SpriteBatch b, Rectangle r, float opacity, bool running)
    {
        Tile(b, r, opacity);
        Mark(b, r, opacity, running);
    }

    private static void Mark(SpriteBatch b, Rectangle r, float opacity, bool running)
    {
        const int N = 12;
        int unit = Math.Max(2, r.Width * 6 / 10 / N);
        int left = r.Center.X - N * unit / 2, top = r.Center.Y - Pixel - N * unit / 2 + unit;

        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                bool on, handle = false;
                if (running)
                    on = x is >= 2 and <= 9 && y is >= 2 and <= 9;   // a stop square
                else
                {
                    char c = Pick[y][x];
                    on = c != '.';
                    handle = c == 'H';
                }
                if (on)
                    b.Draw(Game1.staminaRect, new Rectangle(left + x * unit, top + y * unit, unit, unit),
                        (handle ? new Color(255, 214, 120) : new Color(255, 248, 226)) * opacity);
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
