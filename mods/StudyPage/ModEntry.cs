using System;
using System.IO;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StudyPage;

/// <summary>A key opens one full screen page which shows study.md. Replace that file to show your own text.</summary>
public class ModEntry : Mod
{
    private const string FileName = "study.md";

    private ModConfig config = new();
    private readonly ReaderState state = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private string ReadFile()
    {
        string path = Path.Combine(this.Helper.DirectoryPath, FileName);
        try
        {
            return File.Exists(path)
                ? File.ReadAllText(path)
                : "# No page yet\n\nPut a file called study.md in this mod's folder and open this page again.";
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Can't read {FileName}: {ex.Message}", LogLevel.Warn);
            return "# Can't read study.md\n\nThe file is there but could not be opened.";
        }
    }

    private void Open()
    {
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new ReaderMenu(this.ReadFile(), this.state, this.config.TextSize,
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft));
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || this.config.OpenKey == SButton.None || e.Button != this.config.OpenKey)
            return;

        if (Game1.activeClickableMenu is ReaderMenu menu)
        {
            this.Helper.Input.Suppress(e.Button);
            menu.exitThisMenu();   // the same key closes it
        }
        else if (Context.IsPlayerFree)
            this.Open();
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));
        gmcm.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v,
            () => "Open key", () => "A key which opens the page. Press it again to close. None = off. Custom Keys can press it for you.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.TextSize, v => this.config.TextSize = v,
            () => "Text size", () => "How big the writing is.", min: 80, max: 220, interval: 5, formatValue: v => v + "%");
    }
}
