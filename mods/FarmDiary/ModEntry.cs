using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Mods;

namespace FarmDiary;

public class ModConfig
{
    public bool Enabled { get; set; } = true;
    public string Frequency { get; set; } = "Daily";
    public bool LargePicture { get; set; } = true;
    public bool ShowMessage { get; set; } = true;
    public bool HideModDrawings { get; set; } = true;

    /// <summary>Not a setting: the last photo day of each save, so moving a photo away doesn't cause a second one.</summary>
    public Dictionary<string, int> LastPhoto { get; set; } = new();
}

public class ModEntry : Mod
{
    private const int SettleTicks = 60;   // about a second on the farm, so fades and doors have finished

    private ModConfig config = new();
    private int ticks;
    private int checkedDay = -1;   // the day already dealt with during this visit

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.config.LastPhoto ??= new();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            this.ticks = 0;
            this.checkedDay = -1;
        };
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        // only the farm itself: not the house, town, forest or anywhere else
        if (!this.config.Enabled || !Context.IsWorldReady || Game1.currentLocation is not Farm)
        {
            this.ticks = 0;
            this.checkedDay = -1;
            return;
        }

        // wait until nothing is in the way: no menu, dialogue, scene, festival or fade
        if (!Context.IsPlayerFree || Game1.activeClickableMenu != null || Game1.eventUp || Game1.farmEvent != null
            || Game1.globalFade || Game1.isWarping || Game1.newDay || Game1.fadeToBlackAlpha > 0f && Game1.fadeToBlack)
        {
            this.ticks = 0;
            return;
        }

        int today = Diary.Day(Game1.year, Game1.seasonIndex, Game1.dayOfMonth);
        if (this.checkedDay == today || ++this.ticks < SettleTicks)
            return;

        this.checkedDay = today;
        try
        {
            this.TakeIfDue(today);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Couldn't take the farm photo: {ex}", LogLevel.Error);
        }
    }

    private void TakeIfDue(int today)
    {
        string save = Game1.uniqueIDForThisGame.ToString();
        string folder = $"{Diary.SafeName(Game1.player.farmName.Value)}_{save}";
        string fullFolder = Path.Combine(Game1.game1.GetScreenshotFolder(true), folder);
        Directory.CreateDirectory(fullFolder);
        this.MoveOldPhotos(folder);

        // photos on disk and our own note both count, so leaving without sleeping never causes a repeat
        var taken = Directory.EnumerateFiles(fullFolder, "*.png")
            .Select(path => Diary.DayOf(Path.GetFileName(path)))
            .OfType<int>()
            .ToList();
        if (this.config.LastPhoto.TryGetValue(save, out int last))
            taken.Add(last);
        if (!Diary.Due(this.config.Frequency, today, taken))
            return;

        string name = Diary.FileName(Game1.year, Game1.seasonIndex, Game1.dayOfMonth);
        // the game's own whole-map screenshot, as used by its button; it leaves out the toolbar and menus.
        // Scale 0.25 is what the button uses; 1 gives the biggest picture the phone build allows (2048px).
        string? result = this.Capture(Path.Combine(folder, name));

        string file = Path.Combine(fullFolder, name + ".png");
        if (result == null || !File.Exists(file))
        {
            this.Monitor.Log("The game couldn't take the screenshot. It'll try again next time you come to the farm.", LogLevel.Warn);
            return;
        }

        this.config.LastPhoto[save] = today;
        this.Helper.WriteConfig(this.config);
        this.Monitor.Log($"Saved farm photo: {file}", LogLevel.Info);
        if (this.config.ShowMessage)
        {
            Game1.playSound("cameraNoise");
            Game1.addHUDMessage(new HUDMessage($"Farm photo saved: {name}", 2));
        }
    }

    /// <summary>Version 1.1 put farm folders inside an extra "FarmDiary" folder; move those photos up.</summary>
    private void MoveOldPhotos(string folder)
    {
        string root = Game1.game1.GetScreenshotFolder(true);
        string oldRoot = Path.Combine(root, "FarmDiary"), oldFolder = Path.Combine(oldRoot, folder);
        if (!Directory.Exists(oldFolder))
            return;

        try
        {
            foreach (string path in Directory.GetFiles(oldFolder, "*.png"))
            {
                string target = Path.Combine(root, folder, Path.GetFileName(path));
                if (!File.Exists(target))
                    File.Move(path, target);
            }
            foreach (string empty in new[] { oldFolder, oldRoot })
            {
                if (Directory.Exists(empty) && !Directory.EnumerateFileSystemEntries(empty).Any())
                    Directory.Delete(empty);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Couldn't move old photos out of {oldFolder}: {ex.Message}", LogLevel.Warn);
        }
    }

    /// <summary>
    /// Take the screenshot with mods' drawing switched off. Mods draw through the game's "render step" hooks (SMAPI's
    /// Rendered... events), which still run during a screenshot. So swap in the game's own do-nothing hooks for this one
    /// call. The screenshot is drawn immediately, and the real hooks are put back before anything else happens.
    /// </summary>
    private string? Capture(string name)
    {
        FieldInfo? hooks = this.config.HideModDrawings
            ? typeof(Game1).GetField("hooks", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            : null;
        if (this.config.HideModDrawings && hooks == null)
            this.Monitor.Log("Can't switch off mods' drawing in this game version, so it may show in the photo.", LogLevel.Warn);

        object? real = hooks?.GetValue(null);
        try
        {
            hooks?.SetValue(null, new ModHooks());
            return Game1.game1.takeMapScreenshot(this.config.LargePicture ? 1f : 0.25f, name, () => { });
        }
        finally
        {
            hooks?.SetValue(null, real);
        }
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        // optional: only if Generic Mod Config Menu is installed
        var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (menu == null)
            return;

        menu.Register(this.ModManifest,
            reset: () => this.config = new ModConfig { LastPhoto = this.config.LastPhoto },
            save: () =>
            {
                this.Helper.WriteConfig(this.config);
                this.checkedDay = -1;
            });
        menu.AddBoolOption(this.ModManifest, () => this.config.Enabled, v => this.config.Enabled = v, () => "Take farm photos");
        menu.AddTextOption(this.ModManifest, () => this.config.Frequency, v => this.config.Frequency = v, () => "How often", allowedValues: Diary.Frequencies);
        menu.AddBoolOption(this.ModManifest, () => this.config.LargePicture, v => this.config.LargePicture = v, () => "Large picture",
            () => "Off: the same smaller size as the game's screenshot button.");
        menu.AddBoolOption(this.ModManifest, () => this.config.HideModDrawings, v => this.config.HideModDrawings = v, () => "Hide other mods' drawings",
            () => "Keeps mod buttons and overlays out of the photo. Turn off if something a mod adds to your farm is missing.");
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowMessage, v => this.config.ShowMessage = v, () => "Tell me when saved");
    }
}
