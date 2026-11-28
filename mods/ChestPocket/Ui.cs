using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>Flat drawing in the game's style: its frames and fonts, no shadows.</summary>
internal static class Ui
{
    public static readonly Color Selected = new(255, 200, 90);

    public static void Fill(SpriteBatch b, Rectangle r, Color color) => b.Draw(Game1.staminaRect, r, color);

    /// <summary>The wooden frame used by the game's menus.</summary>
    public static void Panel(SpriteBatch b, Rectangle r) =>
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), r.X, r.Y, r.Width, r.Height, Color.White, 1f, false);

    /// <summary>The game's light button frame.</summary>
    public static void Box(SpriteBatch b, Rectangle r, bool selected = false) =>
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), r.X, r.Y, r.Width, r.Height, selected ? Selected : Color.White, 4f, false);

    public static void Button(SpriteBatch b, Rectangle r, string label, bool selected = false)
    {
        Box(b, r, selected);
        Text(b, new Rectangle(r.X + 8, r.Y, r.Width - 16, r.Height), label, center: true);
    }

    /// <summary>One line of text, vertically centred, shortened with dots rather than made unreadably small.</summary>
    public static void Text(SpriteBatch b, Rectangle r, string text, bool center = false, float scale = 1f, float opacity = 1f)
    {
        SpriteFont font = Game1.smallFont;
        float smallest = scale * 0.75f;
        float width = font.MeasureString(text).X;
        if (width * scale > r.Width)
            scale = Math.Max(smallest, r.Width / width);
        while (text.Length > 1 && font.MeasureString(text).X * scale > r.Width)
            text = text.TrimEnd('.')[..^1] + "..";

        Vector2 size = font.MeasureString(text) * scale;
        float x = center ? r.X + (r.Width - size.X) / 2 : r.X;
        b.DrawString(font, text, new Vector2((int)x, (int)(r.Y + (r.Height - size.Y) / 2) + 2), Game1.textColor * opacity, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    /// <summary>An item with its stack count, in a square slot.</summary>
    public static void Item(SpriteBatch b, Item item, int x, int y, int size, float opacity = 1f)
    {
        // drawInMenu works on a 64px slot centred on position + 32
        Vector2 position = new(x + (size - 64) / 2, y + (size - 64) / 2);
        item.drawInMenu(b, position, size / 64f, opacity, 0.9f, StackDrawType.Draw, Color.White, false);
    }

    /// <summary>A texture region fitted inside an area, keeping its shape.</summary>
    public static void Picture(SpriteBatch b, Texture2D texture, Rectangle source, Rectangle area, float opacity)
    {
        float scale = Math.Min(area.Width / (float)source.Width, area.Height / (float)source.Height);
        int width = (int)(source.Width * scale), height = (int)(source.Height * scale);
        b.Draw(texture, new Rectangle(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height), source, Color.White * opacity);
    }

    /// <summary>A pixel-art triangle for the scroll buttons.</summary>
    public static void Arrow(SpriteBatch b, Rectangle r, bool up)
    {
        const int unit = 4, rows = 5;
        for (int i = 0; i < rows; i++)
        {
            int width = (up ? i * 2 + 1 : (rows - i) * 2 - 1) * unit;
            Fill(b, new Rectangle(r.Center.X - width / 2, r.Center.Y - rows * unit / 2 + i * unit, width, unit), Game1.textColor);
        }
    }

    /// <summary>A pixel-art star. On: solid gold on a lit button. Off: just a faint outline.</summary>
    public static void Star(SpriteBatch b, Rectangle r, bool on)
    {
        string[] art =
        {
            "......#......",
            ".....###.....",
            ".....###.....",
            "....#####....",
            "#############",
            ".###########.",
            "..#########..",
            "...#######...",
            "...#######...",
            "..#########..",
            "..####.####..",
            ".###.....###.",
            ".#.........#."
        };
        const int unit = 4, size = 13;
        if (on)
            Box(b, new Rectangle(r.Center.X - 34, r.Center.Y - 34, 68, 68), selected: true);

        int left = r.Center.X - size * unit / 2, top = r.Center.Y - size * unit / 2;
        bool Solid(int x, int y) => x >= 0 && y >= 0 && x < size && y < size && art[y][x] == '#';
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (!Solid(x, y))
                    continue;

                bool edge = !Solid(x - 1, y) || !Solid(x + 1, y) || !Solid(x, y - 1) || !Solid(x, y + 1);
                if (!edge && !on)
                    continue;

                Color color = on
                    ? edge ? new Color(120, 55, 5) : new Color(255, 225, 40)
                    : Game1.textColor * 0.45f;
                Fill(b, new Rectangle(left + x * unit, top + y * unit, unit, unit), color);
            }
        }
    }
}
