using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace CustomKeys;

internal static class Ui
{
    public static Rectangle Bounds(KeyDef k)
    {
        var view = UiView.Rect;
        int x = Math.Clamp((int)Math.Round(k.X * view.Width), 0, Math.Max(0, view.Width - k.Width));
        int y = Math.Clamp((int)Math.Round(k.Y * view.Height), 0, Math.Max(0, view.Height - k.Height));
        return new Rectangle(x, y, k.Width, k.Height);
    }

    /// <summary>A crossed circle on a button's top-right corner, marking it as hidden.</summary>
    public static void HiddenBadge(SpriteBatch b, Rectangle button)
    {
        // 9x9 grid of 3px blocks: O = outline, W = fill, X = cross
        string[] art =
        {
            "..OOOOO..",
            ".OWWWWWO.",
            "OWXWWWXWO",
            "OWWXWXWWO",
            "OWWWXWWWO",
            "OWWXWXWWO",
            "OWXWWWXWO",
            ".OWWWWWO.",
            "..OOOOO.."
        };
        const int unit = 3, size = 9 * unit;
        int left = Math.Min(button.Right - size / 2 - 4, UiView.Rect.Width - size);
        int top = Math.Max(button.Top - size / 2 + 4, 0);

        for (int y = 0; y < art.Length; y++)
        {
            for (int x = 0; x < art[y].Length; x++)
            {
                if (art[y][x] == '.')
                    continue;
                Color color = art[y][x] switch { 'O' => Game1.textColor, 'X' => Color.Red, _ => Color.White };
                b.Draw(Game1.staminaRect, new Rectangle(left + x * unit, top + y * unit, unit, unit), color);
            }
        }
    }

    /// <summary>The wooden frame used by the game's menus.</summary>
    public static void Panel(SpriteBatch b, Rectangle r)
    {
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            r.X, r.Y, r.Width, r.Height, Color.White, 1f, false);
    }

    /// <summary>The editor button: a small pixel-art keyboard.</summary>
    public static void KeyboardButton(SpriteBatch b, KeyDef k, float opacity)
    {
        Rectangle r = Bounds(k);
        Frame(b, r, k.Style, false, opacity);

        // drawn on a 14x8 grid
        int unit = Math.Max(1, Math.Min((r.Width - 16) / 14, (r.Height - 12) / 8));
        int left = r.X + (r.Width - 14 * unit) / 2, top = r.Y + (r.Height - 8 * unit) / 2;
        Color color = Game1.textColor * opacity;

        for (int row = 0; row < 2; row++)
        {
            for (int column = 0; column < 5; column++)
                b.Draw(Game1.staminaRect, new Rectangle(left + column * 3 * unit, top + row * 3 * unit, 2 * unit, 2 * unit), color);
        }
        b.Draw(Game1.staminaRect, new Rectangle(left + 3 * unit, top + 6 * unit, 8 * unit, 2 * unit), color);
    }

    /// <summary>The hide-all button: a pixel-art eye, crossed out while keys are hidden.</summary>
    public static void HideButton(SpriteBatch b, KeyDef k, bool hidden, float opacity)
    {
        Rectangle r = Bounds(k);
        Frame(b, r, k.Style, false, opacity);

        // drawn on a 12x8 grid
        int unit = Math.Max(1, Math.Min((r.Width - 16) / 12, (r.Height - 12) / 8));
        int left = r.X + (r.Width - 12 * unit) / 2, top = r.Y + (r.Height - 8 * unit) / 2;
        Color color = Game1.textColor * opacity;
        void Pixel(int x, int y, int w, int h) =>
            b.Draw(Game1.staminaRect, new Rectangle(left + x * unit, top + y * unit, w * unit, h * unit), color);

        Pixel(3, 1, 6, 1);   // upper lid
        Pixel(1, 2, 2, 1);
        Pixel(9, 2, 2, 1);
        Pixel(0, 3, 1, 2);   // corners
        Pixel(11, 3, 1, 2);
        Pixel(1, 5, 2, 1);   // lower lid
        Pixel(9, 5, 2, 1);
        Pixel(3, 6, 6, 1);
        Pixel(5, 3, 2, 2);   // pupil

        if (hidden)
        {
            for (int i = 0; i < 8; i++)
                Pixel(2 + i, 7 - i, 2, 1);
        }
    }

    /// <summary>A flat button in the game's colours. A held or active button only changes colour.</summary>
    public static void Box(SpriteBatch b, Rectangle r, string text, float opacity, KeyStyle style = KeyStyle.Parchment, bool active = false)
    {
        Frame(b, r, style, active, opacity);
        Text(b, r, text, opacity);
    }

    /// <summary>A flat outline marking the selected button, visible however faint the button is.</summary>
    public static void Outline(SpriteBatch b, Rectangle r)
    {
        const int line = 4;
        Ring(b, new Rectangle(r.X - line, r.Y - line, r.Width + line * 2, r.Height + line * 2), line, Color.Gold);
    }

    /// <summary>A slider drawn like the ones in the game's options page.</summary>
    public static void Slider(SpriteBatch b, Rectangle track, float position)
    {
        const int height = 24, handle = 40;
        int top = track.Y + (track.Height - height) / 2;
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(403, 383, 6, 6),
            track.X, top, track.Width, height, Color.White, 4f, false);
        int left = track.X + (int)((track.Width - handle) * Math.Clamp(position, 0f, 1f));
        b.Draw(Game1.mouseCursors, new Rectangle(left, top, handle, height), new Rectangle(420, 441, 10, 6), Color.White);
    }

    /// <summary>Centred menu text without a shadow. Large buttons use the game's larger font.</summary>
    public static void Text(SpriteBatch b, Rectangle r, string text, float opacity = 1f)
    {
        bool large = r.Height >= 88;
        SpriteFont font = large ? Game1.dialogueFont : Game1.smallFont;
        Vector2 size = font.MeasureString(text);
        if (size.X <= 0 || size.Y <= 0)
            return;

        int padding = Math.Clamp(r.Width / 10, 4, 32);
        float largest = large ? Math.Clamp(r.Height / 112f, 1f, 3f) : 1f;
        float scale = Math.Min(largest, Math.Min((r.Width - padding * 2) / size.X, (r.Height - 8) / size.Y));
        Vector2 pos = new((int)(r.X + (r.Width - size.X * scale) / 2), (int)(r.Y + (r.Height - size.Y * scale) / 2) + 2);
        b.DrawString(font, text, pos, Game1.textColor * opacity, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    // outer ring first, fill last; colours picked to match the game's wood and parchment
    // the same colours as Chest Pocket's buttons, taken from the game's player menu
    private static readonly Color[] Parchment = { new(133, 54, 5), new(220, 123, 5), new(255, 203, 123) };
    private static readonly Color[] Wood = { new(91, 43, 42), new(177, 78, 5), new(220, 123, 5), new(133, 54, 5), new(255, 203, 123) };
    private static readonly Color[] Active = { new(91, 43, 42), new(220, 123, 5), new(255, 190, 40) };

    /// <summary>Draw a flat pixel-art squircle: rings with a one-pixel stepped corner, then the fill.</summary>
    private static void Frame(SpriteBatch b, Rectangle r, KeyStyle style, bool active, float opacity)
    {
        Color[] colors = active ? Active : style == KeyStyle.Wood ? Wood : Parchment;
        int unit = Unit(r);
        for (int i = 0; i < colors.Length - 1; i++)
        {
            int inset = i * unit;
            Ring(b, new Rectangle(r.X + inset, r.Y + inset, r.Width - inset * 2, r.Height - inset * 2), unit, colors[i] * opacity);
        }

        // nothing overlaps, so faint buttons stay evenly see-through
        int d = (colors.Length - 1) * unit;
        Color fill = colors[^1] * opacity;
        Fill(b, r.X + d + unit, r.Y + d, r.Width - (d + unit) * 2, r.Height - d * 2, fill);
        Fill(b, r.X + d, r.Y + d + unit, unit, r.Height - (d + unit) * 2, fill);
        Fill(b, r.Right - d - unit, r.Y + d + unit, unit, r.Height - (d + unit) * 2, fill);
    }

    /// <summary>One screen size for each art pixel, finer on small buttons.</summary>
    private static int Unit(Rectangle r)
    {
        int smallest = Math.Min(r.Width, r.Height);
        return smallest < 40 ? 2 : smallest < 56 ? 3 : 4;
    }

    private static void Ring(SpriteBatch b, Rectangle r, int unit, Color color)
    {
        // edges stop one pixel short of each corner
        Fill(b, r.X + unit, r.Y, r.Width - unit * 2, unit, color);
        Fill(b, r.X + unit, r.Bottom - unit, r.Width - unit * 2, unit, color);
        Fill(b, r.X, r.Y + unit, unit, r.Height - unit * 2, color);
        Fill(b, r.Right - unit, r.Y + unit, unit, r.Height - unit * 2, color);

        // one pixel inside each corner closes the curve
        Fill(b, r.X + unit, r.Y + unit, unit, unit, color);
        Fill(b, r.Right - unit * 2, r.Y + unit, unit, unit, color);
        Fill(b, r.X + unit, r.Bottom - unit * 2, unit, unit, color);
        Fill(b, r.Right - unit * 2, r.Bottom - unit * 2, unit, unit, color);
    }

    private static void Fill(SpriteBatch b, int x, int y, int width, int height, Color color) =>
        b.Draw(Game1.staminaRect, new Rectangle(x, y, width, height), color);
}
