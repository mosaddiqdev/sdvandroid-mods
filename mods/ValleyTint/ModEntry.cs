using System;
using System.Linq;
using System.Text.RegularExpressions;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace ValleyTint;

/// <summary>
/// Recolours the outdoor pictures when the game loads them, by shifting the game's own colours. Nothing is copied from
/// anyone's artwork; this only changes hue, colour strength and brightness of what is already there.
/// </summary>
public class ModEntry : Mod
{
    // the names are the game's own: Maps/spring_outdoorsTileSheet, TerrainFeatures/tree1_fall, TileSheets/bushes ...
    private static readonly Regex GroundName = new(@"^Maps/(spring|summer|fall|winter)_(outdoorsTileSheet2?|town|beach)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex PlantName = new(@"^(TerrainFeatures/(grass|hoeDirt\w*|mushroom_tree|tree\d+_(spring|summer|fall|winter)(_\w+)?)|TileSheets/bushes)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
    }

    private Look CurrentLook() => this.config.Look.Equals("Custom", StringComparison.OrdinalIgnoreCase)
        ? new Look("Custom", 0f, Math.Clamp(this.config.Saturation, 0, 200) / 100f, Math.Clamp(this.config.Brightness, 50, 150) / 100f)
        : Look.Find(this.config.Look);

    private bool Wanted(string name) =>
        this.config.Enabled && ((this.config.Ground && GroundName.IsMatch(name)) || (this.config.Plants && PlantName.IsMatch(name)));

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        string name = e.NameWithoutLocale.Name.Replace('\\', '/');
        if (e.DataType != typeof(Microsoft.Xna.Framework.Graphics.Texture2D) || !this.Wanted(name))
            return;

        // late, so it colours what other mods have already put in
        e.Edit(asset =>
        {
            try
            {
                Tint.Apply(asset.AsImage().Data, this.CurrentLook(), Math.Clamp(this.config.Strength, 0, 100) / 100f);
            }
            catch (Exception ex)
            {
                this.Monitor.LogOnce($"Couldn't recolour {name}, so it keeps the game's colours: {ex.Message}", LogLevel.Warn);
            }
        }, AssetEditPriority.Late);
    }

    /// <summary>Make the game load the pictures again, so a change shows without restarting.</summary>
    private void Save()
    {
        this.Helper.WriteConfig(this.config);
        this.Helper.GameContent.InvalidateCache(info =>
        {
            string name = info.NameWithoutLocale.Name.Replace('\\', '/');
            return GroundName.IsMatch(name) || PlantName.IsMatch(name);
        });
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), this.Save);
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Enabled, v => this.config.Enabled = v,
            () => "Recolour the world", () => "Turn all of it off to get the game's own colours back.");
        gmcm.AddTextOption(this.ModManifest, () => this.config.Look, v => this.config.Look = v,
            () => "Look", () => "Toned Down: the game's colours, less bright. Earthy: calm and brown. Soft: pastel. Vibrant: stronger colours. Dusk: cooler and darker. Custom: use the two sliders below.",
            allowedValues: Array.ConvertAll(Look.All, p => p.Name).Append("Custom").ToArray());
        gmcm.AddNumberOption(this.ModManifest, () => this.config.Saturation, v => this.config.Saturation = v,
            () => "Custom: colour strength", () => "Only for the Custom look. 100 = the game's own, lower = more grey.", min: 40, max: 130, interval: 5,
            formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.Brightness, v => this.config.Brightness = v,
            () => "Custom: brightness", () => "Only for the Custom look. 100 = the game's own, lower = darker.", min: 70, max: 120, interval: 2,
            formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.Strength, v => this.config.Strength = v,
            () => "Strength", () => "0 = the game's colours, 100 = the full look.", min: 0, max: 100, interval: 5,
            formatValue: v => v + "%");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Ground, v => this.config.Ground = v,
            () => "Ground and town", () => "Paths, cliffs, the town and the beach.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Plants, v => this.config.Plants = v,
            () => "Grass and trees", () => "Grass, tilled soil, trees and bushes.");
    }
}
