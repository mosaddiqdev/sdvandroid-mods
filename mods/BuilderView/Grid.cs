using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace BuilderView;

/// <summary>Lines between the tiles. Every 5th is stronger, and every 10th crossing says which tile it is.</summary>
internal static class Grid
{
    public static void Draw(SpriteBatch b, int strength)
    {
        GameLocation? place = Game1.currentLocation;
        if (place == null)
            return;

        var view = Game1.viewport;
        float zoom = Math.Max(0.05f, Game1.options.zoomLevel);
        int viewWidth = (int)(Game1.graphics.GraphicsDevice.Viewport.Width / zoom) + 128;
        int viewHeight = (int)(Game1.graphics.GraphicsDevice.Viewport.Height / zoom) + 128;
        int tilesWide = place.Map.DisplayWidth / 64, tilesHigh = place.Map.DisplayHeight / 64;
        if (tilesWide <= 0 || tilesHigh <= 0)
            return;

        int x0 = Math.Max(0, view.X / 64), x1 = Math.Min(tilesWide, (view.X + viewWidth) / 64 + 1);
        int y0 = Math.Max(0, view.Y / 64), y1 = Math.Min(tilesHigh, (view.Y + viewHeight) / 64 + 1);
        if (x0 >= x1 || y0 >= y1)
            return;

        float basic = Math.Clamp(strength, 10, 100) / 100f;
        int line = Math.Max(1, (int)Math.Round(1.5f / zoom));
        int top = y0 * 64 - view.Y, height = (y1 - y0) * 64;
        int left = x0 * 64 - view.X, width = (x1 - x0) * 64;

        for (int x = x0; x <= x1; x++)
        {
            (int thick, float alpha) = Style(x, line, basic);
            b.Draw(Game1.staminaRect, new Rectangle(x * 64 - view.X - thick / 2, top, thick, height), Color.White * alpha);
        }
        for (int y = y0; y <= y1; y++)
        {
            (int thick, float alpha) = Style(y, line, basic);
            b.Draw(Game1.staminaRect, new Rectangle(left, y * 64 - view.Y - thick / 2, width, thick), Color.White * alpha);
        }

        // numbers where the 10th lines cross, big enough to read at the zoom you are at
        float scale = Math.Clamp(0.8f / zoom, 0.8f, 4f);
        for (int x = x0 - x0 % 10 + (x0 % 10 == 0 ? 0 : 10); x <= x1; x += 10)
        {
            for (int y = y0 - y0 % 10 + (y0 % 10 == 0 ? 0 : 10); y <= y1; y += 10)
            {
                var at = new Vector2(x * 64 - view.X + 4, y * 64 - view.Y + 2);
                string text = x + "," + y;
                b.DrawString(Game1.smallFont, text, at + new Vector2(2, 2), Color.Black * 0.8f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
                b.DrawString(Game1.smallFont, text, at, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
            }
        }
    }

    private static (int Thick, float Alpha) Style(int tile, int line, float basic) =>
        tile % 10 == 0 ? (line * 3, Math.Min(1f, basic + 0.45f))
        : tile % 5 == 0 ? (line * 2, Math.Min(1f, basic + 0.2f))
        : (line, basic * 0.7f);
}
