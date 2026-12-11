using System;
using System.IO;
using System.Text;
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
                using (var fs = File.Create(file))
                    tex.SaveAsPng(fs, tex.Width, tex.Height);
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
