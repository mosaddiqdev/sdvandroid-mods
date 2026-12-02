using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace RangeGuide;

/// <summary>Shows how far sprinklers, scarecrows, bee houses and Junimo huts reach.</summary>
public class ModEntry : Mod
{
    private ModConfig config = new();
    private bool on;
    private GameLocation? shownIn;
    private int tick, lastBuilt = -1000;
    private readonly List<(Layer Layer, HashSet<Point> Tiles)> built = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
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
            () => "Show or hide ranges", () => "Press to show every range switched on below. Press again to hide them.");
        foreach (Layer layer in Layer.All)
        {
            Layer l = layer;
            gmcm.AddBoolOption(this.ModManifest, () => l.IsOn(this.config), v => l.Set(this.config, v), () => l.Name, () => l.Help);
        }
        gmcm.AddNumberOption(this.ModManifest, () => this.config.Opacity, v => this.config.Opacity = v,
            () => "Colour strength", () => "How strong the colour on the tiles is.", min: 10, max: 90, interval: 5,
            formatValue: v => v + "%");
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null || e.Button != this.config.ToggleKey)
            return;

        var active = Layer.All.Where(l => l.IsOn(this.config)).Select(l => l.Name).ToList();
        if (active.Count == 0)
        {
            this.on = false;
            Game1.addHUDMessage(new HUDMessage("No ranges are switched on. Choose some in Generic Mod Config Menu."));
            return;
        }

        this.on = !this.on;
        this.lastBuilt = -1000;
        Game1.addHUDMessage(new HUDMessage(this.on ? "Ranges shown: " + string.Join(", ", active) : "Ranges hidden"));
    }

    private void OnTicked()
    {
        if (!this.on || !Context.IsWorldReady)
            return;

        this.tick++;
        // again when you walk somewhere else, and twice a second so a newly placed sprinkler shows up
        if (Game1.currentLocation != this.shownIn || this.tick - this.lastBuilt >= 30)
            this.Build();
    }

    private void Build()
    {
        this.lastBuilt = this.tick;
        this.shownIn = Game1.currentLocation;
        this.built.Clear();
        if (this.shownIn == null)
            return;

        foreach (Layer layer in Layer.All)
        {
            if (!layer.IsOn(this.config))
                continue;
            try
            {
                var tiles = layer.Tiles(this.shownIn);
                if (tiles.Count > 0)
                    this.built.Add((layer, tiles));
            }
            catch (Exception ex)
            {
                this.Monitor.LogOnce($"Couldn't work out the {layer.Name} range: {ex.Message}", LogLevel.Warn);
            }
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

        foreach (var (layer, tiles) in this.built)
        {
            foreach (Point tile in tiles)
            {
                int x = tile.X * 64 - view.X, y = tile.Y * 64 - view.Y;
                if (x < -64 || y < -64 || x > wide || y > high)
                    continue;

                b.Draw(Game1.staminaRect, new Rectangle(x, y, 64, 64), layer.Colour * strength);

                // a line only along the outside of the area, so a big range stays easy to read
                Color edge = layer.Colour * Math.Min(1f, strength + 0.35f);
                if (!tiles.Contains(new Point(tile.X, tile.Y - 1)))
                    b.Draw(Game1.staminaRect, new Rectangle(x, y, 64, 4), edge);
                if (!tiles.Contains(new Point(tile.X, tile.Y + 1)))
                    b.Draw(Game1.staminaRect, new Rectangle(x, y + 60, 64, 4), edge);
                if (!tiles.Contains(new Point(tile.X - 1, tile.Y)))
                    b.Draw(Game1.staminaRect, new Rectangle(x, y, 4, 64), edge);
                if (!tiles.Contains(new Point(tile.X + 1, tile.Y)))
                    b.Draw(Game1.staminaRect, new Rectangle(x + 60, y, 4, 64), edge);
            }
        }
    }
}
