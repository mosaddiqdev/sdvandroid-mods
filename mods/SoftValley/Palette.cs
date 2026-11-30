using System;
using System.Collections.Generic;

namespace SoftValley;

/// <summary>One family of colours: where it sits on the colour wheel, and how it changes.</summary>
internal readonly record struct Band(float Center, float Half, float Turn, float Chroma, float Light);

internal sealed record Style(Band Gold, Band Grass, Band Water, float Snow)
{
    public static readonly Dictionary<string, Style> All = new()
    {
        // calmer, closest to the game
        ["Soft"] = new(new(74, 34, -4, 0.80f, 0.975f), new(138, 36, 3, 0.87f, 0.99f), new(228, 45, 0, 0.93f, 0.99f), 0.03f),
        // browner dirt, olive grass
        ["Earthy"] = new(new(74, 34, -9, 0.68f, 0.925f), new(138, 36, -5, 0.80f, 0.955f), new(228, 45, -2, 0.90f, 0.955f), 0.045f),
        // cooler, brighter green
        ["Fresh"] = new(new(74, 34, -8, 0.74f, 0.975f), new(138, 36, 7, 0.86f, 0.975f), new(228, 45, 0, 0.94f, 0.98f), 0.04f)
    };
}

/// <summary>
/// Changes one colour. It works in OKLCh (lightness, colourfulness, hue), so a colour can be calmed or turned a little
/// without losing its shading, and everything outside the chosen families stays exactly as it was.
/// </summary>
internal sealed class Palette
{
    private readonly Style style;
    private readonly float calm, dim;
    private readonly bool ground, grass, water, snow;

    public Palette(Style style, int lessVividPercent, int lessBrightPercent, bool ground, bool grass, bool water, bool snow)
    {
        this.style = style;
        this.calm = Math.Clamp(lessVividPercent, 0, 60) / 100f;
        this.dim = Math.Clamp(lessBrightPercent, 0, 30) / 100f;
        this.ground = ground;
        this.grass = grass;
        this.water = water;
        this.snow = snow;
    }

    private static double Smooth(double x, double from, double to)
    {
        double t = Math.Clamp((x - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

    private static byte Encode(double c)
    {
        c = Math.Clamp(c, 0, 1);
        double v = c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;
        return (byte)Math.Clamp((int)(v * 255 + 0.5), 0, 255);
    }

    /// <summary>The new colour for a solid (not see-through) one. <paramref name="winter"/> marks snowy artwork.</summary>
    public (byte R, byte G, byte B) Change(byte r, byte g, byte b, bool winter)
    {
        double lr = Linear(r / 255.0), lg = Linear(g / 255.0), lb = Linear(b / 255.0);
        double l = Math.Cbrt(0.4122214708 * lr + 0.5363325363 * lg + 0.0514459929 * lb);
        double m = Math.Cbrt(0.2119034982 * lr + 0.6806995451 * lg + 0.1073969566 * lb);
        double s = Math.Cbrt(0.0883024619 * lr + 0.2817188376 * lg + 0.6299787005 * lb);
        double light = 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
        double a = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
        double bb = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;
        double chroma = Math.Sqrt(a * a + bb * bb);
        double hue = (Math.Atan2(bb, a) * 180 / Math.PI + 360) % 360;

        double newLight = light, newChroma = chroma, newHue = hue;
        double vivid = Smooth(chroma, 0.02, 0.07);   // greys stay
        double lit = Smooth(light, 0.25, 0.45);      // dark outlines stay dark
        bool changed = false;

        void Apply(in Band band, bool isGold)
        {
            double away = Math.Abs((hue - band.Center + 540) % 360 - 180);
            double w = (1 - Smooth(away, band.Half * 0.55, band.Half * 1.15)) * vivid;
            double turn = w, kc = band.Chroma;
            if (isGold)
            {
                w *= 1 - 0.55 * Smooth(light, 0.84, 0.94);   // pale things (sand, skin, paper) change less
                double yellow = Smooth(hue, 55, 76);        // only yellow-golds turn; autumn orange stays orange
                turn = w * yellow;
                kc = 1 + (kc - 1) * (0.45 + 0.55 * yellow);
            }
            if (w <= 0)
                return;

            changed = true;
            newHue += band.Turn * turn;
            newChroma *= 1 + (kc - 1) * w;
            newLight *= 1 + (band.Light - 1) * w * lit;
        }

        if (this.ground)
            Apply(this.style.Gold, isGold: true);
        if (this.grass)
            Apply(this.style.Grass, isGold: false);
        if (this.water)
            Apply(this.style.Water, isGold: false);

        if (winter && this.snow)
        {
            double white = Smooth(light, 0.80, 0.97);
            if (white > 0)
            {
                changed = true;
                newLight -= this.style.Snow * white;
                double pale = white * (1 - vivid);
                newChroma = newChroma * (1 - pale) + 0.012 * pale;   // snow leans a little blue, not grey
                if (pale > 0.5)
                    newHue = 235;
            }
        }

        // then everything is calmed for long play: strong colours lose the most, bright parts get darker than dark ones
        if (this.calm > 0 || this.dim > 0)
        {
            changed = true;
            newChroma *= 1 - this.calm * (0.35 + 0.65 * Smooth(newChroma, 0.04, 0.16));
            newLight *= 1 - this.dim * Smooth(newLight, 0.2, 0.95);
        }

        if (!changed)
            return (r, g, b);

        double na = newChroma * Math.Cos(newHue * Math.PI / 180), nb = newChroma * Math.Sin(newHue * Math.PI / 180);
        double x = newLight + 0.3963377774 * na + 0.2158037573 * nb;
        double y = newLight - 0.1055613458 * na - 0.0638541728 * nb;
        double z = newLight - 0.0894841775 * na - 1.2914855480 * nb;
        x = x * x * x;
        y = y * y * y;
        z = z * z * z;
        return (
            Encode(4.0767416621 * x - 3.3077115913 * y + 0.2309699292 * z),
            Encode(-1.2684380046 * x + 2.6097574011 * y - 0.3413193965 * z),
            Encode(-0.0041960863 * x - 0.7034186147 * y + 1.7076147010 * z)
        );
    }
}
