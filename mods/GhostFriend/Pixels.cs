using System;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace GhostFriend;

internal static class Pixels
{
    /// <summary>Makes a texture from zlib-compressed base64 RGBA. The game blends with premultiplied alpha, so the pixels are converted.</summary>
    public static Texture2D Make(string base64, int width, int height)
    {
        byte[] raw;
        using (var input = new MemoryStream(Convert.FromBase64String(base64)))
        using (var z = new ZLibStream(input, CompressionMode.Decompress))
        using (var output = new MemoryStream())
        {
            z.CopyTo(output);
            raw = output.ToArray();
        }
        var px = new Color[width * height];
        for (int i = 0; i < px.Length; i++)
            px[i] = Color.FromNonPremultiplied(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, width, height);
        tex.SetData(px);
        return tex;
    }
}
