using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.BigCraftables;

namespace CozyCampfire;

/// <summary>Saves the game's own campfire picture as PNG files so it can be edited.</summary>
internal static class ArtDump
{
    private static readonly string[] DownloadFolders = { "/storage/emulated/0/Download", "/sdcard/Download", "/storage/emulated/0/Downloads" };

    /// <summary>Returns the folders the files were written to, and a text about what was saved.</summary>
    public static (List<string> Folders, string Info) Run(string modFolder)
    {
        var info = new StringBuilder();
        var files = new List<(string Name, Texture2D Picture, Rectangle? Part, int Scale)>();

        BigCraftableData? data = Game1.bigCraftableData.TryGetValue("146", out BigCraftableData? d) ? d : null;
        string sheetName = data?.Texture ?? "TileSheets/Craftables";
        int index = data?.SpriteIndex ?? 146;
        info.AppendLine($"Campfire: (BC)146, name '{data?.Name}', picture '{sheetName}', frame number {index}");
        Texture2D sheet = Game1.content.Load<Texture2D>(sheetName);
        int perRow = Math.Max(1, sheet.Width / 16);
        var frame = new Rectangle(index % perRow * 16, index / perRow * 32, 16, 32);
        info.AppendLine($"Sheet is {sheet.Width} x {sheet.Height} pixels, {perRow} frames per row. The campfire frame is at x {frame.X}, y {frame.Y}, size 16 x 32.");

        files.Add(("campfire_frame_16x32.png", sheet, frame, 1));
        files.Add(("campfire_frame_big_8x.png", sheet, frame, 8));
        // the frames next to it, in case the fire is drawn in a few steps
        var strip = new Rectangle(Math.Max(0, frame.X - 16), frame.Y, Math.Min(64, sheet.Width - Math.Max(0, frame.X - 16)), 32);
        files.Add(("campfire_and_neighbours.png", sheet, strip, 4));
        files.Add(("Craftables_whole_sheet.png", sheet, null, 1));

        var folders = new List<string>();
        var targets = new List<string>();
        foreach (string dl in DownloadFolders)
        {
            if (Directory.Exists(dl))
                targets.Add(Path.Combine(dl, "CozyCampfire"));
        }
        targets.Add(Path.Combine(modFolder, "Dump"));

        foreach (string dir in targets)
        {
            try
            {
                Directory.CreateDirectory(dir);
                foreach (var (name, picture, part, scale) in files)
                    Save(picture, part, scale, Path.Combine(dir, name));
                File.WriteAllText(Path.Combine(dir, "info.txt"), info.ToString());
                folders.Add(dir);
            }
            catch (Exception ex)
            {
                info.AppendLine($"Could not write to {dir}: {ex.Message}");
            }
        }
        return (folders, info.ToString());
    }

    /// <summary>The phone keeps pictures in its own format, so saving one directly comes out scrambled. Draw it onto a plain canvas first and save the canvas, with the colours turned back from the game's "premultiplied" form.</summary>
    private static void Save(Texture2D tex, Rectangle? part, int scale, string file)
    {
        Rectangle src = part ?? new Rectangle(0, 0, tex.Width, tex.Height);
        int w = src.Width * scale, h = src.Height * scale;
        GraphicsDevice gd = Game1.graphics.GraphicsDevice;
        using var canvas = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        using var sb = new SpriteBatch(gd);
        gd.SetRenderTarget(canvas);
        gd.Clear(Color.Transparent);
        sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        sb.Draw(tex, new Rectangle(0, 0, w, h), src, Color.White);
        sb.End();
        gd.SetRenderTarget(null);
        var px = new Color[w * h];
        canvas.GetData(px);
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            if (c.A > 0 && c.A < 255)
                px[i] = new Color(Math.Min(255, c.R * 255 / c.A), Math.Min(255, c.G * 255 / c.A), Math.Min(255, c.B * 255 / c.A), c.A);
        }
        using var plain = new Texture2D(gd, w, h, false, SurfaceFormat.Color);
        plain.SetData(px);
        using var fs = File.Create(file);
        plain.SaveAsPng(fs, w, h);
    }
}
