using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace GhostFriend;

internal static class Pixels
{
    /// <summary>Makes a texture from base64 RGBA. The game blends with premultiplied alpha, so the pixels are converted.</summary>
    public static Texture2D Make(string base64, int width, int height)
    {
        byte[] raw = Convert.FromBase64String(base64);
        var px = new Color[width * height];
        for (int i = 0; i < px.Length; i++)
            px[i] = Color.FromNonPremultiplied(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, width, height);
        tex.SetData(px);
        return tex;
    }
}
