using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace ValleyTint;

/// <summary>
/// Recolours the outdoor pictures by shifting the game's own colours. It is done while the game starts (when the SMAPI
/// console is showing) and again once a save is loaded, so nothing is left to do while you play. Anything missed is still
/// recoloured when the game loads it.
/// </summary>
public class ModEntry : Mod
{
    // the names are the game's own: Maps/spring_outdoorsTileSheet, TerrainFeatures/tree1_fall, TileSheets/bushes ...
    private static readonly Regex Wanted = new(@"^(Maps/(spring|summer|fall|winter)_(outdoorsTileSheet2?|town|beach)|TerrainFeatures/(grass|hoeDirt\w*|mushroom_tree|tree\d+_(spring|summer|fall|winter)(_\w+)?)|TileSheets/bushes)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private ModConfig config = new();
    private readonly HashSet<string> done = new();
    private bool told;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.Monitor.Log(this.config.Enabled
            ? $"Valley Tint is ON (strength {this.config.Strength}%). It recolours the pictures while the game starts, and logs each one."
            : "Valley Tint is OFF in its settings, so nothing is recoloured.", LogLevel.Info);
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.Preload("save loaded");
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
    }

    /*********
    ** Recolouring
    *********/
    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        string name = e.NameWithoutLocale.Name.Replace('\\', '/');
        if (!this.config.Enabled || e.DataType != typeof(Texture2D) || !Wanted.IsMatch(name))
            return;

        // late, so it colours what other mods have already put in
        e.Edit(asset =>
        {
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Tint.Apply(asset.AsImage().Data, Look.Regular, Math.Clamp(this.config.Strength, 0, 100) / 100f);
                if (this.done.Add(name))
                    this.Monitor.Log($"Valley Tint recoloured {name} ({watch.ElapsedMilliseconds} ms).", LogLevel.Info);
            }
            catch (Exception ex)
            {
                this.Monitor.LogOnce($"Couldn't recolour {name}, so it keeps the game's colours: {ex.Message}", LogLevel.Warn);
            }
        }, AssetEditPriority.Late);
    }

    /// <summary>Every picture the mod changes. Not all exist in every game version; the missing ones are skipped.</summary>
    private static IEnumerable<string> Names()
    {
        string[] seasons = { "spring", "summer", "fall", "winter" };
        foreach (string season in seasons)
        {
            yield return $"Maps/{season}_outdoorsTileSheet";
            yield return $"Maps/{season}_outdoorsTileSheet2";
            yield return $"Maps/{season}_town";
            yield return $"Maps/{season}_beach";
            foreach (int tree in new[] { 1, 2, 3, 8 })
                yield return $"TerrainFeatures/tree{tree}_{season}";
        }
        foreach (string name in new[] { "grass", "hoeDirt", "hoeDirtDark", "hoeDirtSnow", "mushroom_tree" })
            yield return "TerrainFeatures/" + name;
        yield return "TileSheets/bushes";
    }

    /// <summary>
    /// Load the pictures now, through both of the game's content managers (the second is the one maps use), so they are
    /// already recoloured when you walk into a place.
    /// </summary>
    private void Preload(string when)
    {
        if (!this.config.Enabled)
            return;

        var watch = System.Diagnostics.Stopwatch.StartNew();
        int loaded = 0, skipped = 0;
        foreach (string name in Names())
        {
            foreach (var manager in new[] { Game1.content, Game1.game1?.xTileContent })
            {
                if (manager == null)
                    continue;
                try
                {
                    manager.Load<Texture2D>(name);
                    loaded++;
                }
                catch (Exception ex)
                {
                    skipped++;
                    this.Monitor.Log($"Valley Tint skipped {name}: {ex.Message}", LogLevel.Trace);
                }
            }
        }
        this.Monitor.Log($"Valley Tint ({when}): {this.done.Count} pictures recoloured, {loaded} loads, {skipped} skipped, {watch.ElapsedMilliseconds} ms.", LogLevel.Info);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.Preload("game launch");

        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), this.Save);
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Enabled, v => this.config.Enabled = v,
            () => "Recolour the world", () => "Turn it off to get the game's own colours back.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.Strength, v => this.config.Strength = v,
            () => "Strength", () => "0 = the game's colours, 100 = the full look.", min: 0, max: 100, interval: 5,
            formatValue: v => v + "%");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowMessage, v => this.config.ShowMessage = v,
            () => "Say what was recoloured", () => "A message when the first day starts. The SMAPI log always lists every recoloured picture.");
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (!this.config.ShowMessage || this.told)
            return;
        this.told = true;
        string text = !this.config.Enabled ? "Valley Tint is off"
            : this.done.Count > 0 ? $"Valley Tint: {this.done.Count} pictures recoloured"
            : "Valley Tint is on, but nothing was recoloured";
        Game1.addHUDMessage(new HUDMessage(text, HUDMessage.newQuest_type));
    }

    /// <summary>Make the game load the pictures again, so a change shows after the next place you enter.</summary>
    private void Save()
    {
        this.Helper.WriteConfig(this.config);
        this.done.Clear();
        this.Helper.GameContent.InvalidateCache(info => Wanted.IsMatch(info.NameWithoutLocale.Name.Replace('\\', '/')));
        this.Preload("settings saved");
    }
}
