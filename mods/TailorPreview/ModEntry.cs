using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace TailorPreview;

/// <summary>A Preview button on the sewing machine: see each result on your character and what it takes, then choose it.</summary>
public class ModEntry : Mod
{
    private static IMonitor? monitor;

    private ModConfig config = new();
    private readonly PreviewState state = new();

    public static void Log(string text) => monitor?.LogOnce(text, LogLevel.Warn);

    public override void Entry(IModHelper helper)
    {
        monitor = this.Monitor;
        this.config = helper.ReadConfig<ModConfig>();
        Patches.Enabled = this.config.ChooseResult;
        Patches.Apply(this.ModManifest.UniqueID, this.Monitor);
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
        helper.Events.Display.MenuChanged += this.OnMenuChanged;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private static TailoringMenu? Machine => Game1.activeClickableMenu is TailoringMenu { } menu && menu.GetChildMenu() == null ? menu : null;

    /// <summary>Above the machine's window, or just inside it when there is no room above.</summary>
    private Rectangle ButtonArea(TailoringMenu menu)
    {
        Rectangle view = UiView.Rect;
        const int w = 220, h = 64;
        int x = menu.xPositionOnScreen + this.config.ButtonNudgeX;
        int y = menu.yPositionOnScreen - h - 12 + this.config.ButtonNudgeY;
        if (y < 8)
            y = menu.yPositionOnScreen + 8 + this.config.ButtonNudgeY;
        return new Rectangle(Math.Clamp(x, 0, view.Width - w), Math.Clamp(y, 0, view.Height - h), w, h);
    }

    private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        if (!this.config.ShowButton || Machine is not { } menu)
            return;
        Ui.Button(e.SpriteBatch, this.ButtonArea(menu), "Preview", primary: true);
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (e.OldMenu is TailoringMenu && e.NewMenu is not TailoringMenu)
            Patches.Chosen = null;   // a pick is for this visit only
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != SButton.MouseLeft || !this.config.ShowButton || Machine is not { } menu)
            return;
        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        if (!this.ButtonArea(menu).Contains(new Point((int)at.X, (int)at.Y)))
            return;

        this.Helper.Input.Suppress(e.Button);
        Game1.playSound("bigSelect");
        menu.SetChildMenu(new PreviewMenu(this.state, this.Choose, this.config.ChooseResult,
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft)));
    }

    private void Choose(Entry entry)
    {
        Patches.Chosen = entry.Id;
        string need = entry.Recipes.Count > 0 ? Catalog.Phrase(entry.Recipes[0].SecondItemTags) : "an item";
        Game1.addHUDMessage(new HUDMessage(this.config.ChooseResult
            ? $"Chosen: {entry.Name}. Put in cloth and: {need.ToLowerInvariant()}."
            : $"{entry.Name}: put in cloth and: {need.ToLowerInvariant()}."));
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () =>
        {
            this.Helper.WriteConfig(this.config);
            Patches.Enabled = this.config.ChooseResult;
        });
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Preview button", () => "A button on the sewing machine screen which opens the preview.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ChooseResult, v => this.config.ChooseResult = v,
            () => "Choose the result", () => "When a recipe makes one of several things at random, the sewing machine makes the one you picked in the preview. Off keeps the game's random choice.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonNudgeX, v => this.config.ButtonNudgeX = v,
            () => "Button: move right", () => "Pixels. Negative moves it left.", min: -400, max: 400, interval: 10);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonNudgeY, v => this.config.ButtonNudgeY = v,
            () => "Button: move down", () => "Pixels. Negative moves it up.", min: -400, max: 400, interval: 10);
    }
}
