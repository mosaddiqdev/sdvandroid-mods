using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace CozyCampfire;

/// <summary>
/// Tap a campfire to rest by it. It asks with the game's own question box. A campfire with rests left gets log seats (one for
/// each rest) and a warm glow; with none left it is the game's plain campfire again.
/// </summary>
public class ModEntry : Mod
{
    private const string UsedKey = "You.CozyCampfire/Rests";   // "day:count" on the player, saved with the game
    private static readonly Rectangle GlowArt = new(0, 0, 48, 24), LogArt = new(48, 0, 16, 12);

    private ModConfig config = new();
    private Texture2D? atlas;
    private readonly Dictionary<Point, (GameLocation Where, List<PropSprite> Props, int Shown)> shown = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.config.RestsPerDay = Math.Clamp(this.config.RestsPerDay, 1, 10);
        this.config.RestMinutes = Math.Clamp(this.config.RestMinutes / 10 * 10, 0, 120);
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.ClearProps();
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    /// <summary>Saves the game's campfire picture into the Download folder (and the mod's Dump folder) when a save is loaded.</summary>
    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        if (!this.config.DumpCampfireArt)
            return;
        try
        {
            var (folders, info) = ArtDump.Run(this.Helper.DirectoryPath);
            this.Monitor.Log("Campfire art:\n" + info, LogLevel.Info);
            Game1.addHUDMessage(new HUDMessage(folders.Count > 0
                ? "Campfire pictures saved in: " + string.Join(" and ", folders)
                : "Campfire pictures could not be saved. See the log.", folders.Count > 0 ? 2 : 3));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Could not dump the campfire art: " + ex, LogLevel.Error);
            Game1.addHUDMessage(new HUDMessage("Campfire pictures could not be saved: " + ex.Message, 3));
        }
    }

    /*********
    ** Rests used today
    *********/
    private static int Today => Game1.Date.TotalDays;

    private int RestsLeft
    {
        get
        {
            int used = 0;
            if (Game1.player.modData.TryGetValue(UsedKey, out string? text))
            {
                string[] parts = text.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[0], out int day) && day == Today && int.TryParse(parts[1], out int count))
                    used = count;
            }
            return Math.Max(0, this.config.RestsPerDay - used);
        }
    }

    private void UseRest()
    {
        int used = this.config.RestsPerDay - this.RestsLeft + 1;
        Game1.player.modData[UsedKey] = $"{Today}:{used}";
    }

    private static bool IsCampfire(StardewValley.Object? obj) => obj is { bigCraftable.Value: true, Name: "Campfire" };

    /*********
    ** The extra look
    *********/
    private Texture2D Atlas => this.atlas ??= this.LoadAtlas();

    /// <summary>The picture is kept as plain colour values (already premultiplied, as the game draws), since mods can't read PNG files on the phone.</summary>
    private Texture2D LoadAtlas()
    {
        byte[] raw = File.ReadAllBytes(Path.Combine(this.Helper.DirectoryPath, "logs.rgba"));
        const int width = 64, height = 24;
        var pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
    }

    private void ClearProps()
    {
        foreach (var (where, props, _) in this.shown.Values)
            foreach (PropSprite p in props)
                where.TemporarySprites.Remove(p);
        this.shown.Clear();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;
        if (Game1.ticks % 10 != 0)
            return;

        GameLocation here = Game1.currentLocation;
        int left = this.config.ShowExtraLook ? Math.Min(2, this.RestsLeft) : 0;   // two seats at most
        var wanted = new HashSet<Point>();
        foreach (var pair in here.objects.Pairs)
        {
            if (IsCampfire(pair.Value))
                wanted.Add(new Point((int)pair.Key.X, (int)pair.Key.Y));
        }

        foreach (Point tile in this.shown.Keys.ToList())
        {
            var (where, props, count) = this.shown[tile];
            if (where != here || !wanted.Contains(tile) || count != left)
            {
                foreach (PropSprite p in props)
                    where.TemporarySprites.Remove(p);
                this.shown.Remove(tile);
            }
            else
            {
                foreach (PropSprite p in props)
                {
                    if (!here.TemporarySprites.Contains(p))
                        here.TemporarySprites.Add(p);   // the game clears the list at times
                }
            }
        }

        if (left == 0)
            return;
        foreach (Point tile in wanted)
        {
            if (this.shown.ContainsKey(tile))
                continue;
            List<PropSprite> props = this.Build(tile, left);
            foreach (PropSprite p in props)
                here.TemporarySprites.Add(p);
            this.shown[tile] = (here, props, left);
        }
    }

    private List<PropSprite> Build(Point tile, int seats)
    {
        Texture2D atlas = this.Atlas;
        float baseY = tile.Y * 64;
        var props = new List<PropSprite>
        {
            // the glow lies on the ground under everything
            new(atlas, GlowArt, false, new Vector2(tile.X * 64 + 32 - 96, baseY + 40 - 48), 0.0004f),
            // one seat for each rest left, the right one goes first
            new(atlas, LogArt, false, new Vector2(tile.X * 64 - 76, baseY + 18), (baseY + 62) / 10000f),
        };
        if (seats >= 2)
            props.Add(new(atlas, LogArt, true, new Vector2(tile.X * 64 + 76, baseY + 18), (baseY + 62) / 10000f));
        return props;
    }

    /*********
    ** Tapping the campfire
    *********/
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree || Scene.Busy || Game1.activeClickableMenu != null)
            return;
        if (e.Button != SButton.MouseLeft && e.Button != SButton.MouseRight)
            return;
        if (this.RestsLeft <= 0)
            return;   // none left: the game's own campfire

        Vector2 tile = e.Cursor.Tile;
        GameLocation here = Game1.currentLocation;
        if (!here.objects.TryGetValue(tile, out StardewValley.Object? obj) || !IsCampfire(obj))
            return;
        if (Vector2.Distance(Game1.player.Tile, tile) > 2.6f)
            return;

        this.Helper.Input.Suppress(e.Button);   // don't also swing the tool at it
        this.Ask(here, tile, obj);
    }

    private (int Energy, int Health, bool Cold) Amounts()
    {
        bool cold = Game1.timeOfDay >= 1800 || Game1.isRaining || Game1.isSnowing || Game1.IsWinter;
        return cold
            ? (Math.Clamp(this.config.ColdEnergyPercent, 0, 100), Math.Clamp(this.config.ColdHealthPercent, 0, 100), true)
            : (Math.Clamp(this.config.EnergyPercent, 0, 100), Math.Clamp(this.config.HealthPercent, 0, 100), false);
    }

    private void Ask(GameLocation here, Vector2 tile, StardewValley.Object campfire)
    {
        var (energy, health, cold) = this.Amounts();
        int left = this.RestsLeft;
        string question = (cold ? "The fire is warm against the cold." : "A warm little fire.")
            + $" Rest by it?^({left} of {this.config.RestsPerDay} rests left today)";
        var answers = new[]
        {
            new Response("rest", $"Rest ({this.config.RestMinutes} min: +{energy}% energy, +{health}% health)"),
            new Response("pick", "Pick up the campfire"),
            new Response("no", "Never mind"),
        };
        here.createQuestionDialogue(question, answers, (who, answer) =>
        {
            if (answer == "rest")
                this.Rest();
            else if (answer == "pick")
                this.PickUp(here, tile, campfire);
        });
    }

    private void Rest()
    {
        Farmer p = Game1.player;
        var (energy, health, _) = this.Amounts();

        if (p.Stamina >= p.MaxStamina && p.health >= p.maxHealth)
        {
            Game1.drawObjectDialogue("You feel fully rested already.");
            return;
        }
        if (Utility.ModifyTime(Game1.timeOfDay, this.config.RestMinutes) >= 2600)
        {
            Game1.drawObjectDialogue("It's too late to sit by the fire. Time for bed.");
            return;
        }

        this.UseRest();
        Game1.playSound("fireball");
        Game1.globalFadeToBlack(() =>
        {
            p.Stamina = Math.Min(p.MaxStamina, p.Stamina + p.MaxStamina * energy / 100f);
            p.health = Math.Min(p.maxHealth, p.health + (int)Math.Ceiling(p.maxHealth * health / 100f));
            for (int i = 0; i < this.config.RestMinutes / 10; i++)
                Game1.performTenMinuteClockUpdate();
            Game1.playSound("healSound");
            Game1.globalFadeToClear();
        }, 0.02f);
    }

    private void PickUp(GameLocation here, Vector2 tile, StardewValley.Object campfire)
    {
        if (!here.objects.Remove(tile))
            return;
        campfire.performRemoveAction();
        if (!Game1.player.addItemToInventoryBool(campfire))
            Game1.createItemDebris(campfire, tile * 64f, 2, here);
        Game1.playSound("coin");
    }
}
