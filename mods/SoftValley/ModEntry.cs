using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace SoftValley;

public class ModConfig
{
    public string Style { get; set; } = "Soft";   // Soft, Earthy, Fresh or Off
    public int LessVivid { get; set; } = 38;      // percent
    public int LessBright { get; set; } = 13;
    public bool Ground { get; set; } = true;
    public bool Grass { get; set; } = true;
    public bool Water { get; set; } = true;
    public bool Snow { get; set; } = true;
    public bool MenusAndPeople { get; set; } = true;
}

public class ModEntry : Mod
{
    private static readonly string[] Choices = { "Soft", "Earthy", "Fresh", "Off" };
    private ModConfig config = new();
    private readonly HashSet<string> done = new();   // pictures recoloured, to report whether the mod is working
    private int failed;
    private int ticksInWorld;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        if (this.config.Style != "Off" && !SoftValley.Style.All.ContainsKey(this.config.Style))
            this.Monitor.Log($"Unknown style '{this.config.Style}', so colours are unchanged. Use Soft, Earthy, Fresh or Off.", LogLevel.Warn);

        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.ticksInWorld = 0;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        string name = e.NameWithoutLocale.Name;
        if (e.DataType != typeof(Texture2D) || !Targets.Matches(name, this.config.MenusAndPeople) || !SoftValley.Style.All.TryGetValue(this.config.Style, out Style? style))
            return;

        var palette = new Palette(style, this.config.LessVivid, this.config.LessBright,
            this.config.Ground, this.config.Grass, this.config.Water, this.config.Snow);
        bool winter = Targets.IsWinter(name);

        // late, so it also recolours changes other mods made to the same picture
        e.Edit(asset =>
        {
            try
            {
                Recolour(asset.AsImage().Data, palette, winter);
                this.done.Add(name);
                this.Monitor.Log($"Recoloured {name}");
            }
            catch (Exception ex)
            {
                this.failed++;
                this.Monitor.Log($"Couldn't recolour {name}: {ex.Message}", LogLevel.Warn);
            }
        }, AssetEditPriority.Late);
    }

    private static void Recolour(Texture2D texture, Palette palette, bool winter)
    {
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);

        // pixel art repeats the same colours, so each is worked out once
        var done = new Dictionary<uint, Color>();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color old = pixels[i];
            if (old.A == 0)
                continue;

            if (!done.TryGetValue(old.PackedValue, out Color now))
            {
                // the game stores see-through colours already multiplied by their opacity
                int a = old.A;
                byte Solid(byte c) => (byte)Math.Min(255, (c * 255 + a / 2) / a);
                byte Faded(byte c) => (byte)((c * a + 127) / 255);

                var (r, g, b) = palette.Change(Solid(old.R), Solid(old.G), Solid(old.B), winter);
                now = new Color(Faded(r), Faded(g), Faded(b), a);
                done[old.PackedValue] = now;
            }
            pixels[i] = now;
        }
        texture.SetData(pixels);
    }

    /// <summary>Load pictures again, so ones already in memory get the current colours too.</summary>
    private void Reload()
    {
        this.done.Clear();
        this.failed = 0;
        // both settings of MenusAndPeople, so turning it off also puts those pictures back
        this.Helper.GameContent.InvalidateCache(asset =>
            asset.DataType == typeof(Texture2D) && Targets.Matches(asset.NameWithoutLocale.Name, everything: true));
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        // a few seconds into the day, say whether it's working
        if (!Context.IsWorldReady || this.ticksInWorld > 180 || ++this.ticksInWorld != 180)
            return;

        string text = this.config.Style == "Off"
            ? "Soft Valley is off"
            : $"Soft Valley {this.config.Style}: {this.done.Count} pictures recoloured"
                + (this.failed > 0 ? $", {this.failed} failed" : "");
        this.Monitor.Log(text, LogLevel.Info);
        Game1.addHUDMessage(new HUDMessage(text));
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        if (this.config.Style != "Off")
            this.Reload();

        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () =>
        {
            this.Helper.WriteConfig(this.config);
            this.Reload();
        });
        gmcm.AddTextOption(this.ModManifest, () => this.config.Style, v => this.config.Style = v,
            () => "Style", () => "Soft: calmer. Earthy: browner. Fresh: greener. Off: the game's own colours.", Choices);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.LessVivid, v => this.config.LessVivid = v,
            () => "Less vivid (%)", () => "Higher means calmer colours.", 0, 60, 2);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.LessBright, v => this.config.LessBright = v,
            () => "Less bright (%)", () => "Higher means darker.", 0, 30, 1);

        void Part(string label, Func<bool> get, Action<bool> set) =>
            gmcm.AddBoolOption(this.ModManifest, get, set, () => label);
        Part("Dirt, paths and cliffs", () => this.config.Ground, v => this.config.Ground = v);
        Part("Grass and leaves", () => this.config.Grass, v => this.config.Grass = v);
        Part("Water", () => this.config.Water, v => this.config.Water = v);
        Part("Softer snow", () => this.config.Snow, v => this.config.Snow = v);
        Part("Also menus, people and items", () => this.config.MenusAndPeople, v => this.config.MenusAndPeople = v);
    }
}
