using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace HorseDump;

/// <summary>Saves the game's horse picture(s) as PNG files in the mod's "Dump" folder, once when a save is loaded.</summary>
internal class ModEntry : Mod
{
    // the horse's sprite sheet (Content/Animals/horse); more names can be added here
    private static readonly string[] Assets = { "Animals/horse" };

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.Dump();
    }

    /// <summary>The phone keeps this picture in its own format, so saving it directly came out scrambled. Instead it is drawn onto a plain
    /// canvas first and the canvas is saved, with the colours turned back from the game's "premultiplied" form.</summary>
    private void Save(Texture2D tex, string file)
    {
        GraphicsDevice gd = Game1.graphics.GraphicsDevice;
        var old = gd.GetRenderTargets();
        using var canvas = new RenderTarget2D(gd, tex.Width, tex.Height, false, SurfaceFormat.Color, DepthFormat.None);
        using var sb = new SpriteBatch(gd);
        gd.SetRenderTarget(canvas);
        gd.Clear(Color.Transparent);
        sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        sb.Draw(tex, Vector2.Zero, Color.White);
        sb.End();
        gd.SetRenderTarget(null);
        var px = new Color[tex.Width * tex.Height];
        canvas.GetData(px);
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            if (c.A > 0 && c.A < 255)
                px[i] = new Color(Math.Min(255, c.R * 255 / c.A), Math.Min(255, c.G * 255 / c.A), Math.Min(255, c.B * 255 / c.A), c.A);
        }
        using var plain = new Texture2D(gd, tex.Width, tex.Height, false, SurfaceFormat.Color);
        plain.SetData(px);
        using var fs = File.Create(file);
        plain.SaveAsPng(fs, tex.Width, tex.Height);
    }

    private void Dump()
    {
        string dir = Path.Combine(this.Helper.DirectoryPath, "Dump");
        Directory.CreateDirectory(dir);
        var info = new StringBuilder();
        int done = 0;
        foreach (string name in Assets)
        {
            try
            {
                Texture2D tex = Game1.content.Load<Texture2D>(name);
                string file = Path.Combine(dir, name.Replace('/', '_') + ".png");
                this.Save(tex, file);
                info.AppendLine($"{name}: {tex.Width} x {tex.Height} pixels -> {file}");
                done++;
            }
            catch (Exception ex)
            {
                info.AppendLine($"{name}: failed ({ex.Message})");
            }
        }
        try
        {
            // the horse that really exists in the save: which picture it uses and how big one frame is
            bool found = false;
            Utility.ForEachLocation(l =>
            {
                foreach (NPC c in l.characters)
                    if (!found && c is StardewValley.Characters.Horse h)
                    {
                        found = true;
                        info.AppendLine($"Horse '{h.Name}' uses '{h.Sprite.textureName.Value}', frame {h.Sprite.SpriteWidth} x {h.Sprite.SpriteHeight}");
                    }
                return true;
            });
        }
        catch { }
        File.WriteAllText(Path.Combine(dir, "info.txt"), info.ToString());
        this.Monitor.Log("Horse dump:\n" + info, LogLevel.Info);
        if (done > 0)
            Game1.addHUDMessage(new HUDMessage("Horse picture saved in the mod's Dump folder.", HUDMessage.achievement_type));
    }
}
