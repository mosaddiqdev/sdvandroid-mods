using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace ChestPocket;

/// <summary>The look of the mod's buttons over the game: a rounded parchment tile with the game's own sprites.</summary>
internal static class Buttons
{
    private const int Pixel = 4;   // one pixel of the game's art on screen

    // read from the game's own journal and menu buttons
    private static readonly Color Outline = new(132, 54, 5);
    private static readonly Color Highlight = new(247, 184, 9);
    private static readonly Color Face = new(220, 123, 6);
    private static readonly Color Side = new(138, 65, 10);
    private static readonly Color Lip = new(178, 79, 0);
    private static readonly Color LipDark = new(155, 74, 27);
    private static readonly Color Shadow = new(91, 43, 41);
    private static readonly Color JunimoGreen = new(124, 214, 64);

    private static readonly Dictionary<(Texture2D, Rectangle), Rectangle> trimmed = new();
    private static Texture2D? junimo;

    /// <summary>A button which opens the storage list.</summary>
    public static void Storage(SpriteBatch b, Rectangle r, float opacity)
    {
        Tile(b, r, opacity);
        var (texture, source) = ChestSprite();
        // whole steps look crispest, but on a small button that would leave the chest tiny
        float fit = (r.Height - Pixel * 7) / (float)source.Height;
        float scale = fit >= 2 ? MathF.Floor(fit) : fit;
        Sprite(b, texture, source, r.Center.X, r.Center.Y - Pixel - (int)(source.Height * scale) / 2, scale, Color.White * opacity);
    }

    /// <summary>The lock button. Gold edge while lock mode is on.</summary>
    public static void Lock(SpriteBatch b, Rectangle r, float opacity, bool on)
    {
        Tile(b, r, opacity);
        int size = r.Width / 2;
        Padlock(b, new Rectangle(r.Center.X - size / 2, r.Center.Y - Pixel - size / 2, size, size), opacity, closed: true);
        if (on)
        {
            Color gold = new Color(255, 214, 40) * opacity;
            b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, r.Width, Pixel), gold);
            b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Bottom - Pixel, r.Width, Pixel), gold);
            b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, Pixel, r.Height), gold);
            b.Draw(Game1.staminaRect, new Rectangle(r.Right - Pixel, r.Y, Pixel, r.Height), gold);
        }
    }

    /// <summary>A small padlock in whole art pixels: a gold body and a dark loop.</summary>
    public static void Padlock(SpriteBatch b, Rectangle r, float opacity, bool closed)
    {
        int u = Math.Max(2, r.Width / 8);
        int w = u * 6, h = u * 7;
        int x = r.Center.X - w / 2, y = r.Center.Y - h / 2;
        Color dark = new Color(86, 22, 12) * opacity, gold = new Color(255, 214, 40) * opacity, shade = new Color(214, 143, 20) * opacity;
        void Box(int bx, int by, int bw, int bh, Color c) => b.Draw(Game1.staminaRect, new Rectangle(bx, by, bw, bh), c);
        // the loop
        int top = closed ? y : y - u;
        Box(x + u, top, u * 4, u, dark);
        Box(x + u, top, u, u * 3, dark);
        Box(x + u * 4, top, u, closed ? u * 3 : u * 2, dark);
        // the body
        Box(x, y + u * 3, w, u * 4, dark);
        Box(x + u, y + u * 3 + u / 2 + 1, w - u * 2, u * 3 - u / 2, gold);
        Box(x + u, y + u * 5, w - u * 2, u, shade);
        Box(x + u * 5 / 2, y + u * 4, u, u * 2, dark);
    }

    /// <summary>The quick stash button: a Junimo holding a chest over its head.</summary>
    public static void Stash(SpriteBatch b, Rectangle r, float opacity)
    {
        Tile(b, r, opacity);
        var inner = new Rectangle(r.X + Pixel * 3, r.Y + Pixel * 3, r.Width - Pixel * 6, r.Height - Pixel * 6 - Pixel);

        junimo ??= Game1.content.Load<Texture2D>("Characters\\Junimo");
        // frame 44 of the sheet (8 frames of 16x16 per row) is the first of the carrying animation
        Rectangle body = Trim(junimo, new Rectangle(64, 80, 16, 16));
        float bodyScale = Whole(inner.Height * 0.65f / body.Height);
        Sprite(b, junimo, body, inner.Center.X, inner.Bottom - (int)(body.Height * bodyScale), bodyScale, JunimoGreen * opacity);

        var (texture, chest) = ChestSprite();
        float chestScale = Whole(inner.Height * 0.52f / chest.Height);
        Sprite(b, texture, chest, inner.Center.X, inner.Y, chestScale, Color.White * opacity);
    }

    /// <summary>The craft button: a workbench on a tile which is the game's frame colour all the way through.</summary>
    public static void Craft(SpriteBatch b, Rectangle r, float opacity)
    {
        Tile(b, r, opacity);
        var (texture, source) = WorkbenchSprite();
        float fit = (r.Height - Pixel * 7) / (float)source.Height;
        float scale = fit >= 2 ? MathF.Floor(fit) : fit;
        Sprite(b, texture, source, r.Center.X, r.Center.Y - Pixel - (int)(source.Height * scale) / 2, scale, Color.White * opacity);
    }

    /// <summary>
    /// The game's own HUD button (the journal and menu buttons): an orange face with a yellow highlight on top,
    /// a raised lip at the bottom and a dark shadow. Built from flat pieces which never overlap, so it fades evenly.
    /// </summary>
    private static void Tile(SpriteBatch b, Rectangle r, float opacity)
    {
        int w = Math.Max(8, r.Width / Pixel), h = Math.Max(8, r.Height / Pixel);
        int ox = r.X + (r.Width - w * Pixel) / 2, oy = r.Y + (r.Height - h * Pixel) / 2;

        void Fill(int x, int y, int cols, int rows, Color color) =>
            b.Draw(Game1.staminaRect, new Rectangle(ox + x * Pixel, oy + y * Pixel, cols * Pixel, rows * Pixel), color * opacity);

        int inner = w - 4;   // the width between the two outline columns
        Fill(2, 0, inner, 1, Outline);                        // top edge
        Fill(2, 1, inner, 1, Highlight);                      // the bright line under it
        Fill(1, 1, 1, 1, Outline);
        Fill(w - 2, 1, 1, 1, Outline);
        Fill(1, 2, 1, 1, Highlight);                          // lit corners
        Fill(w - 2, 2, 1, 1, Highlight);
        Fill(1, 3, 1, h - 6, Side);                           // side edges
        Fill(w - 2, 3, 1, h - 6, Side);
        Fill(0, 3, 1, h - 6, Shadow);                         // shadow beside them
        Fill(w - 1, 3, 1, h - 6, Shadow);
        Fill(2, 2, inner, h - 5, Face);                       // the orange face
        Fill(1, h - 3, 1, 1, Side);
        Fill(w - 2, h - 3, 1, 1, Side);
        Fill(2, h - 3, inner, 1, Lip);                        // raised lip
        Fill(1, h - 2, 1, 1, Lip);
        Fill(w - 2, h - 2, 1, 1, Lip);
        Fill(2, h - 2, inner, 1, LipDark);
        Fill(2, h - 1, inner, 1, Shadow);                     // drop shadow
    }

    private static (Texture2D, Rectangle) WorkbenchSprite()
    {
        var data = ItemRegistry.GetData("(BC)208");   // the game's workbench
        if (data == null || data.IsErrorItem)
            return ChestSprite();
        Texture2D texture = data.GetTexture();
        return (texture, Trim(texture, data.GetSourceRect()));
    }

    private static (Texture2D, Rectangle) ChestSprite()
    {
        var data = ItemRegistry.GetData("(BC)130");   // the game's chest
        Texture2D texture = data.GetTexture();
        return (texture, Trim(texture, data.GetSourceRect()));
    }

    /// <summary>The part of a sprite which has anything drawn in it, so it can be sized and centred by what's visible.</summary>
    private static Rectangle Trim(Texture2D texture, Rectangle source)
    {
        if (trimmed.TryGetValue((texture, source), out Rectangle found))
            return found;

        found = source;
        try
        {
            var pixels = new Color[source.Width * source.Height];
            texture.GetData(0, source, pixels, 0, pixels.Length);
            int left = source.Width, top = source.Height, right = -1, bottom = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].A < 128)
                    continue;
                int x = i % source.Width, y = i / source.Width;
                (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
            }
            if (right >= left)
                found = new Rectangle(source.X + left, source.Y + top, right - left + 1, bottom - top + 1);
        }
        catch (Exception)
        {
            // keep the whole sprite
        }
        return trimmed[(texture, source)] = found;
    }

    /// <summary>A whole-number scale where possible, so art pixels stay even.</summary>
    private static float Whole(float scale) => Math.Max(1f, MathF.Round(scale));

    private static void Sprite(SpriteBatch b, Texture2D texture, Rectangle source, int centerX, int top, float scale, Color color)
    {
        var position = new Vector2(centerX - (int)(source.Width * scale) / 2, top);
        b.Draw(texture, position, source, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }
}
