using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace PathGuide;

/// <summary>Shows where villagers walk, so nothing gets placed in their way.</summary>
public class ModEntry : Mod
{
    private const string Prefix = "You.PathGuide/Seen/";

    private ModConfig config = new();
    private bool on;
    private GameLocation? shownIn;
    private int lastBuilt = -1000, tick;
    private Dictionary<Point, int> today = new();
    private HashSet<Point> earlier = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.DayStarted += (_, _) => this.OnDayStarted();
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnTicked();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.on = false;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));
        gmcm.AddKeybind(this.ModManifest, () => this.config.ToggleKey, v => this.config.ToggleKey = v,
            () => "Show or hide paths", () => "Press to show the tiles villagers walk on. Press again to hide them.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.Opacity, v => this.config.Opacity = v,
            () => "Colour strength", () => "How strong the colour on the tiles is.", min: 10, max: 90, interval: 5,
            formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.RememberDays, v => this.config.RememberDays = v,
            () => "Remember paths (days)",
            () => "Villagers walk around what you place, so today's paths hide the ones you blocked. Paths seen on earlier days stay on the guide (in blue) this many days. 0 = only today's paths.",
            min: 0, max: 112, interval: 7);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null || e.Button != this.config.ToggleKey)
            return;

        this.on = !this.on;
        this.lastBuilt = -1000;
        Game1.addHUDMessage(new HUDMessage(this.on ? "Villager paths: shown" : "Villager paths: hidden"));
    }

    /// <summary>The routes are made fresh each morning, so keep them for the guide before anything is placed or moved.</summary>
    private void OnDayStarted()
    {
        try
        {
            int days = this.config.RememberDays;
            if (days <= 0 || Game1.player == null)
                return;

            int now = Game1.Date.TotalDays;
            foreach (var (place, tiles) in Paths.Today(this.Monitor))
            {
                var seen = Load(place);
                foreach (Point tile in tiles.Keys)
                    seen[tile] = now;

                var keep = new List<string>();
                foreach (var (tile, day) in seen)
                {
                    if (now - day <= days)
                        keep.Add($"{tile.X},{tile.Y},{day}");
                }
                Game1.player.modData[Prefix + place] = string.Join(";", keep);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't remember today's paths: " + ex.Message, LogLevel.Warn);
        }
    }

    private static Dictionary<Point, int> Load(string place)
    {
        var seen = new Dictionary<Point, int>();
        if (Game1.player == null || !Game1.player.modData.TryGetValue(Prefix + place, out string text) || string.IsNullOrEmpty(text))
            return seen;

        foreach (string entry in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] p = entry.Split(',');
            if (p.Length == 3
                && int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                && int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)
                && int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day))
                seen[new Point(x, y)] = day;
        }
        return seen;
    }

    private void OnTicked()
    {
        if (!this.on || !Context.IsWorldReady)
            return;

        this.tick++;
        // again when you walk somewhere else, and every couple of seconds as the day goes on
        if (Game1.currentLocation != this.shownIn || this.tick - this.lastBuilt >= 120)
            this.Build();
    }

    private void Build()
    {
        this.lastBuilt = this.tick;
        this.shownIn = Game1.currentLocation;
        this.today = new Dictionary<Point, int>();
        this.earlier = new HashSet<Point>();
        if (this.shownIn == null)
            return;

        try
        {
            string place = this.shownIn.Name;
            if (Paths.Today(this.Monitor).TryGetValue(place, out var counts))
                this.today = counts;

            if (this.config.RememberDays > 0)
            {
                int now = Game1.Date.TotalDays;
                foreach (var (tile, day) in Load(place))
                {
                    if (now - day <= this.config.RememberDays && !this.today.ContainsKey(tile))
                        this.earlier.Add(tile);
                }
            }
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't work out the paths: " + ex, LogLevel.Warn);
        }
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!this.on || !Context.IsWorldReady || Game1.currentLocation != this.shownIn)
            return;

        SpriteBatch b = e.SpriteBatch;
        float strength = Math.Clamp(this.config.Opacity, 10, 90) / 100f;
        var view = Game1.viewport;
        // how far the world reaches on the screen; too generous is fine, it only draws a few extra tiles
        float zoom = Math.Max(0.1f, Math.Min(1f, Game1.options.zoomLevel));
        float wide = Game1.graphics.GraphicsDevice.Viewport.Width / zoom + 128, high = Game1.graphics.GraphicsDevice.Viewport.Height / zoom + 128;

        void Tile(Point tile, Color color, float alpha)
        {
            int x = tile.X * 64 - view.X, y = tile.Y * 64 - view.Y;
            if (x < -64 || y < -64 || x > wide || y > high)
                return;

            b.Draw(Game1.staminaRect, new Rectangle(x, y, 64, 64), color * alpha);
            Color edge = color * Math.Min(1f, alpha + 0.25f);
            b.Draw(Game1.staminaRect, new Rectangle(x, y, 64, 3), edge);
            b.Draw(Game1.staminaRect, new Rectangle(x, y + 61, 64, 3), edge);
            b.Draw(Game1.staminaRect, new Rectangle(x, y + 3, 3, 58), edge);
            b.Draw(Game1.staminaRect, new Rectangle(x + 61, y + 3, 3, 58), edge);
        }

        foreach (Point tile in this.earlier)
            Tile(tile, new Color(70, 140, 255), strength * 0.8f);

        foreach (var (tile, people) in this.today)
        {
            // one villager is amber; the more who walk it, the redder
            float busy = Math.Min(1f, (people - 1) / 4f);
            Color color = Color.Lerp(new Color(255, 175, 0), new Color(235, 45, 25), busy);
            Tile(tile, color, strength);
        }
    }
}
