using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ValleyTint;

/// <summary>A look is a small change of hue, colour strength and brightness, applied to the game's own pictures.</summary>
/// <param name="Vibrance">Extra toning down of the strongest colours (0 = none). Pale colours barely change.</param>
/// <param name="Highlights">Extra darkening of the brightest colours (0 = none), so whites and bright greens glare less.</param>
internal readonly record struct Look(string Name, float HueShift, float Saturation, float Brightness, float Vibrance = 0f, float Highlights = 0f)
{
    public static readonly Look[] All =
    {
        new("Natural", 0f, 0.95f, 1.00f, 0.30f, 0.06f), // the game's colours; only the loudest greens and brightest whites are calmed
        new("Toned Down", 0f, 0.84f, 0.94f), // everything a little less colourful and less bright; no change of hue
        new("Earthy",  6f, 0.78f, 0.97f),   // calmer, browner greens
        new("Soft",    0f, 0.70f, 1.07f),   // pastel
        new("Vibrant", 0f, 1.25f, 1.00f),
        new("Dusk",   -8f, 0.80f, 0.88f),   // cooler and darker
    };

    public static Look Find(string name) => Array.Find(All, p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { Name: not null } p ? p : All[0];
}

internal static class Tint
{
    /// <summary>Recolour a picture in place. Opaque, half see-through and empty pixels all keep their see-through-ness.</summary>
    public static void Apply(Texture2D texture, Look look, float strength)
    {
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);

        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            if (c.A == 0)
                continue;

            // the game keeps colours multiplied by their opacity, so undo that to see the real colour
            float a = c.A / 255f;
            float r = Math.Min(1f, c.R / 255f / a), g = Math.Min(1f, c.G / 255f / a), b = Math.Min(1f, c.B / 255f / a);

            (float h, float s, float v) = ToHsv(r, g, b);
            h = (h + look.HueShift / 360f + 1f) % 1f;
            s = Math.Clamp(s * (1f - look.Vibrance * s) * look.Saturation, 0f, 1f);
            v = Math.Clamp(v * look.Brightness * (1f - look.Highlights * v * v), 0f, 1f);
            (float r2, float g2, float b2) = FromHsv(h, s, v);

            r = MathHelper.Lerp(r, r2, strength);
            g = MathHelper.Lerp(g, g2, strength);
            b = MathHelper.Lerp(b, b2, strength);
            pixels[i] = new Color((int)Math.Round(r * a * 255f), (int)Math.Round(g * a * 255f), (int)Math.Round(b * a * 255f), c.A);
        }
        texture.SetData(pixels);
    }

    private static (float H, float S, float V) ToHsv(float r, float g, float b)
    {
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min, h = 0f;
        if (d > 1e-6f)
        {
            if (max == r) h = ((g - b) / d + 6f) % 6f;
            else if (max == g) h = (b - r) / d + 2f;
            else h = (r - g) / d + 4f;
            h /= 6f;
        }
        return (h, max <= 0f ? 0f : d / max, max);
    }

    private static (float R, float G, float B) FromHsv(float h, float s, float v)
    {
        float c = v * s, x = c * (1f - Math.Abs(h * 6f % 2f - 1f)), m = v - c;
        (float r, float g, float b) = (int)(h * 6f) switch
        {
            0 => (c, x, 0f), 1 => (x, c, 0f), 2 => (0f, c, x), 3 => (0f, x, c), 4 => (x, 0f, c), _ => (c, 0f, x)
        };
        return (r + m, g + m, b + m);
    }
}
