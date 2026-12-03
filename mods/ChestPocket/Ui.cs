using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace ChestPocket;

/// <summary>
/// The colours of the mod's own screens, taken from the game's player menu (the Skills tab): parchment panels, a darker
/// section shade, brown slots and the thin lines between them.
/// </summary>
internal static class Theme
{
    public static readonly Color Surface = new(238, 172, 104);    // rows and cards (the game's darker section shade)
    public static readonly Color Raised = new(201, 126, 31);      // tiles, slots (the game's skill-bar slots)
    public static readonly Color Border = new(214, 143, 84);      // the game's thin line between sections
    public static readonly Color SlotEdge = new(139, 84, 28);     // the edge of a slot
    public static readonly Color Selected = new(255, 224, 150);
    public static readonly Color Accent = new(177, 78, 5);        // the game's wooden frame
    public static readonly Color Text = new(86, 22, 12);          // the game's text colour
    public static readonly Color Muted = new(110, 52, 24);
    public static readonly Color Faint = new(139, 84, 28);
    public static readonly Color Gold = new(255, 214, 40);
    public static readonly Color Danger = new(176, 36, 24);

    public static Color Mix(Color from, Color to, float amount) => new(
        (int)(from.R + (to.R - from.R) * amount),
        (int)(from.G + (to.G - from.G) * amount),
        (int)(from.B + (to.B - from.B) * amount));
}

internal enum Icon { Star, StarOutline, Close, Search, Pencil, Up, Down, Clear }

internal static class Ui
{
    private const int Pixel = 4;   // one pixel of the game's art on screen

    public static void Fill(SpriteBatch b, Rectangle r, Color color) => b.Draw(Game1.staminaRect, r, color);

    /// <summary>The wooden frame used by the game's menus.</summary>
    public static void Panel(SpriteBatch b, Rectangle r) =>
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), r.X, r.Y, r.Width, r.Height, Color.White, 1f, false);

    /// <summary>The game's own button box, as on its options and crafting screens.</summary>
    public static void GameBox(SpriteBatch b, Rectangle r, Color? tint = null) =>
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(256, 256, 10, 10), r.X, r.Y, r.Width, r.Height, tint ?? Color.White, 4f, false);

    public static readonly Color GoldTint = new(255, 232, 140);

    /// <summary>A filled rectangle with its corners stepped in by one art pixel.</summary>
    public static void Round(SpriteBatch b, Rectangle r, Color color)
    {
        Fill(b, new Rectangle(r.X + Pixel, r.Y, r.Width - Pixel * 2, Pixel), color);
        Fill(b, new Rectangle(r.X, r.Y + Pixel, r.Width, r.Height - Pixel * 2), color);
        Fill(b, new Rectangle(r.X + Pixel, r.Bottom - Pixel, r.Width - Pixel * 2, Pixel), color);
    }

    /// <summary>A stepped surface with a border.</summary>
    public static void Card(SpriteBatch b, Rectangle r, Color fill, Color? border = null)
    {
        // slots get the game's dark slot edge; everything else the thin section line
        Round(b, r, border ?? (fill == Theme.Raised ? Theme.SlotEdge : Theme.Border));
        Round(b, new Rectangle(r.X + Pixel, r.Y + Pixel, r.Width - Pixel * 2, r.Height - Pixel * 2), fill);
    }

    public static void Button(SpriteBatch b, Rectangle r, string label, bool primary = false, Color? text = null)
    {
        GameBox(b, r, primary ? GoldTint : Color.White);
        Text(b, new Rectangle(r.X + 10, r.Y, r.Width - 20, r.Height), label, text ?? Theme.Text, bold: true, center: true);
    }

    /// <summary>A button which is only its icon.</summary>
    public static void IconButton(SpriteBatch b, Rectangle r, Icon icon, Color color, int size = 32) =>
        Draw(b, icon, new Rectangle(r.Center.X - size / 2, r.Center.Y - size / 2, size, size), color);

    /// <summary>The game's checkbox.</summary>
    public static void Check(SpriteBatch b, int x, int y, bool on) =>
        b.Draw(Game1.mouseCursors, new Rectangle(x, y, 36, 36), new Rectangle(on ? 236 : 227, 425, 9, 9), Color.White);

    /// <summary>One line of text, vertically centred, shortened with dots rather than made unreadably small.</summary>
    /// <param name="bold">The game's font is thin, so draw it twice a pixel apart.</param>
    public static void Text(SpriteBatch b, Rectangle r, string text, Color color, bool bold = false, bool center = false, bool right = false, float scale = 1f, float opacity = 1f)
    {
        SpriteFont font = Game1.smallFont;
        int extra = bold ? 1 : 0;
        float smallest = scale * 0.82f;
        float width = font.MeasureString(text).X;
        if (width * scale + extra > r.Width)
            scale = Math.Max(smallest, (r.Width - extra) / width);
        while (text.Length > 1 && font.MeasureString(text).X * scale + extra > r.Width)
            text = text.TrimEnd('.')[..^1] + "..";

        Vector2 size = font.MeasureString(text) * scale;
        int x = (int)(center ? r.X + (r.Width - size.X) / 2 : right ? r.Right - size.X - extra : r.X);
        int y = (int)(r.Y + (r.Height - size.Y) / 2) + 2;
        for (int i = 0; i <= extra; i++)
            b.DrawString(font, text, new Vector2(x + i, y), color * opacity, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    public static int TextWidth(string text, float scale = 1f) => (int)(Game1.smallFont.MeasureString(text).X * scale) + 1;

    /// <summary>An item with its stack count, in a square slot.</summary>
    public static void Item(SpriteBatch b, Item item, int x, int y, int size, float opacity = 1f)
    {
        // drawInMenu works on a 64px slot centred on position + 32
        Vector2 position = new(x + (size - 64) / 2, y + (size - 64) / 2);
        item.drawInMenu(b, position, size / 64f, opacity, 0.9f, StackDrawType.Draw, Color.White, false);
    }

    /// <summary>
    /// A chest or other tall object at 1.5 times the usual slot size, so painted and unpainted ones match. The sprite is
    /// 16x32 with empty space on top, so it is raised a little to sit in the middle of the area.
    /// </summary>
    public static void BigObject(SpriteBatch b, Item item, Rectangle area, float opacity) =>
        Item(b, item, area.Center.X - 48, area.Center.Y - Lift - 48, 96, opacity);

    private const int Lift = 12;

    /// <summary>A painted chest, the same size and place as <see cref="BigObject"/>. Layers as in the game's Chest.draw.</summary>
    public static void PaintedChest(SpriteBatch b, Chest chest, Rectangle area, float opacity)
    {
        var data = ItemRegistry.GetData(chest.QualifiedItemId);
        if (data == null)
            return;

        int lid = chest.startingLidFrame.Value;   // closed
        int body = chest.ParentSheetIndex, trim = lid + 8, top = lid;
        if (chest.QualifiedItemId == "(BC)130")
            (body, trim, top) = (168, lid + 46, lid + 38);
        else if (chest.QualifiedItemId == "(BC)BigChest")
            (body, trim, top) = (312, lid + 16, lid + 8);

        Texture2D texture = data.GetTexture();
        const float scale = 3f;   // the sprite is 16x32
        Vector2 position = new(area.Center.X - 24, area.Center.Y - Lift - 48);
        Color paint = chest.playerChoiceColor.Value;
        void Layer(Rectangle source, Color color, float down = 0) =>
            b.Draw(texture, position + new Vector2(0, down * scale), source, color * opacity, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.9f);

        Layer(data.GetSourceRect(0, body), paint);
        Layer(data.GetSourceRect(0, top), paint);
        Layer(new Rectangle(0, body / 8 * 32 + 53, 16, 11), Color.White, 21);
        Layer(data.GetSourceRect(0, trim), Color.White);
    }

    /// <summary>A texture region fitted inside an area, keeping its shape.</summary>
    public static void Picture(SpriteBatch b, Texture2D texture, Rectangle source, Rectangle area, float opacity)
    {
        float scale = Math.Min(area.Width / (float)source.Width, area.Height / (float)source.Height);
        int width = (int)(source.Width * scale), height = (int)(source.Height * scale);
        b.Draw(texture, new Rectangle(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height), source, Color.White * opacity);
    }

    /// <summary>The game's own button frame, for buttons placed over the game's screens.</summary>
    public static void GameBox(SpriteBatch b, Rectangle r) =>
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), r.X, r.Y, r.Width, r.Height, Color.White, 4f, false);

    /*********
    ** Pixel-art icons
    *********/
    private static readonly Dictionary<Icon, string[]> Art = new()
    {
        [Icon.Star] = new[] { "....#....", "...###...", "...###...", "#########", ".#######.", "..#####..", "..#####..", ".###.###.", ".#.....#." },
        [Icon.Clear] = new[] { "##...##", "###.###", ".#####.", "..###..", ".#####.", "###.###", "##...##" },
        [Icon.Search] = new[] { "..####..", ".#....#.", "#......#", "#......#", ".#....#.", "..#####.", "......##", ".......#" },
        [Icon.Pencil] = new[] { "......##", ".....###", "....###.", "...###..", "..###...", ".###....", "###.....", "##......" },
        [Icon.Up] = new[] { "....#....", "...###...", "..#####..", ".#######.", "#########" },
        [Icon.Down] = new[] { "#########", ".#######.", "..#####..", "...###...", "....#...." }
    };

    /// <summary>Draw an icon centred in an area, in whole art pixels.</summary>
    public static void Draw(SpriteBatch b, Icon icon, Rectangle r, Color color)
    {
        if (icon == Icon.Close)
        {
            // the game's own red close button
            b.Draw(Game1.mouseCursors, new Rectangle(r.Center.X - 24, r.Center.Y - 24, 48, 48), new Rectangle(337, 494, 12, 12), Color.White);
            return;
        }

        bool star = icon is Icon.Star or Icon.StarOutline;
        string[] art = Art[star ? Icon.Star : icon];
        int width = art[0].Length, height = art.Length;
        int unit = Math.Max(2, r.Width / width);
        int left = r.Center.X - width * unit / 2, top = r.Center.Y - height * unit / 2;
        bool Solid(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && art[y][x] == '#';

        for (int y = -1; y <= height; y++)
        {
            for (int x = -1; x <= width; x++)
            {
                var pixel = new Rectangle(left + x * unit, top + y * unit, unit, unit);
                if (!star)
                {
                    if (Solid(x, y))
                        Fill(b, pixel, color);
                    continue;
                }

                // a star has a ring around it: solid gold inside it when on, nothing when off
                if (Solid(x, y))
                {
                    if (icon == Icon.Star)
                        Fill(b, pixel, Theme.Gold);
                }
                else if (Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1))
                    Fill(b, pixel, color);
            }
        }
    }
}
