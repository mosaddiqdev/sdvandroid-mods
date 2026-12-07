using System;
using System.Reflection;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace BuilderView;

/// <summary>
/// How far out the screen can go. The game draws the world into one picture as big as the screen divided by the zoom, and a
/// phone's graphics chip has a largest picture it can make. The game stops at 4096 pixels to be safe; this reads the chip's
/// real largest size (up to 8192, to keep memory sane) and never goes past it.
/// </summary>
internal static class ZoomLimit
{
    private const int Safe = 4096, Most = 8192, Margin = 128;
    private static int? cap;

    public static string Note = "";

    private static int Cap()
    {
        if (cap is int known)
            return known;
        int size = Safe;
        try
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            object? caps = typeof(GraphicsDevice).GetProperty("GraphicsCapabilities", any)?.GetValue(Game1.graphics.GraphicsDevice);
            object? value = caps?.GetType().GetProperty("MaxTextureSize", any)?.GetValue(caps)
                ?? caps?.GetType().GetField("_maxTextureSize", any)?.GetValue(caps);
            if (value is int chip && chip > 0)
                size = Math.Clamp(chip, Safe, Most);
            Note = $"graphics chip largest picture {value ?? "unknown"}";
        }
        catch (Exception ex)
        {
            Note = "could not read the graphics chip: " + ex.Message;
        }
        cap = size - Margin;
        return cap.Value;
    }

    /// <summary>The smallest zoom allowed (0.3 = 30%).</summary>
    public static float Floor
    {
        get
        {
            var screen = Game1.clientBounds;
            float widest = Math.Max(screen.Width, screen.Height);
            float hardware = widest / Cap();
            return Math.Max(hardware, Look.MinZoom ?? 0f);
        }
    }
}
