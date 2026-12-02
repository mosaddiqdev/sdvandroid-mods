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

    private static readonly Color Outline = new(133, 54, 5);
    private static readonly Color Rim = new(220, 123, 5);
    private static readonly Color Face = new(255, 203, 123);   // the game's panel colour
    private static readonly Color JunimoGreen = new(124, 214, 64);

    private static readonly Dictionary<(Texture2D, Rectangle), Rectangle> trimmed = new();
    private static Texture2D? junimo;

    /// <summary>A button which opens the storage list.</summary>
    public static void Storage(SpriteBatch b, Rectangle r, float opacity)
    {
        Tile(b, r, opacity);
        var (texture, source) = ChestSprite();
        // whole steps look crispest, but on a small button that would leave the chest tiny
        float fit = (r.Height - Pixel * 4) / (float)source.Height;
        float scale = fit >= 2 ? MathF.Floor(fit) : fit;
        Sprite(b, texture, source, r.Center.X, r.Center.Y - (int)(source.Height * scale) / 2, scale, Color.White * opacity);
    }

    /// <summary>The quick stash button: a Junimo holding a chest over its head.</summary>
    public static void Stash(SpriteBatch b, Rectangle r, float opacity)
    {
        Tile(b, r, opacity);
        var inner = new Rectangle(r.X + 6, r.Y + 6, r.Width - 12, r.Height - 12);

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
        Tile(b, r, opacity, solid: true);
        var (texture, source) = WorkbenchSprite();
        float fit = (r.Height - Pixel * 4) / (float)source.Height;
        float scale = fit >= 2 ? MathF.Floor(fit) : fit;
        Sprite(b, texture, source, r.Center.X, r.Center.Y - (int)(source.Height * scale) / 2, scale, Color.White * opacity);
    }

    /// <summary>A tile with its corners rounded by one art pixel. No layer overlaps another, so it fades evenly.</summary>
    /// <param name="solid">Fill the inside with the frame colour instead of parchment.</param>
    private static void Tile(SpriteBatch b, Rectangle r, float opacity, bool solid = false)
    {
        void Fill(int x, int y, int width, int height, Color color) =>
            b.Draw(Game1.staminaRect, new Rectangle(x, y, width, height), color * opacity);

        void Edges(Rectangle area, int skip, Color color)
        {
            Fill(area.X + skip, area.Y, area.Width - skip * 2, Pixel, color);
            Fill(area.X + skip, area.Bottom - Pixel, area.Width - skip * 2, Pixel, color);
            Fill(area.X, area.Y + skip, Pixel, area.Height - skip * 2, color);
            Fill(area.Right - Pixel, area.Y + skip, Pixel, area.Height - skip * 2, color);
        }

        Edges(r, Pixel, Outline);
        var second = new Rectangle(r.X + Pixel, r.Y + Pixel, r.Width - Pixel * 2, r.Height - Pixel * 2);
        Edges(second, Pixel, Rim);
        foreach (int x in new[] { second.X, second.Right - Pixel })
        {
            foreach (int y in new[] { second.Y, second.Bottom - Pixel })
                Fill(x, y, Pixel, Pixel, solid ? Rim : Outline);   // a solid tile has no inner corner to shade
        }
        Fill(second.X + Pixel, second.Y + Pixel, second.Width - Pixel * 2, second.Height - Pixel * 2, solid ? Rim : Face);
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
