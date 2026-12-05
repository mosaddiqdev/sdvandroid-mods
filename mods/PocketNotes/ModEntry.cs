using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace PocketNotes;

/// <summary>A button which opens one calm page to write or paste anything and read it again.</summary>
public class ModEntry : Mod
{
    private const string DataKey = "notes";
    private const int BaseSize = 80;

    private ModConfig config = new();
    private Notes notes = new();
    private readonly NotesState state = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.notes = helper.Data.ReadGlobalData<Notes>(DataKey) ?? new Notes();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
    }

    private void Save() => this.Helper.Data.WriteGlobalData(DataKey, this.notes);

    private Rectangle ButtonArea()
    {
        Rectangle view = UiView.Rect;
        int size = BaseSize * Math.Clamp(this.config.ButtonSize, 60, 180) / 100;
        int x = Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - size);
        int y = Math.Clamp(view.Height * this.config.ButtonY / 100, 0, Math.Max(0, view.Height - size));
        return new Rectangle(x, y, size, size);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!this.config.ShowButton || !Context.IsWorldReady || Game1.activeClickableMenu != null || Scene.HudHidden)
            return;
        Buttons.Draw(e.SpriteBatch, this.ButtonArea(), Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f);
    }

    private void Open()
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null)
            return;
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new NotesMenu(this.notes, this.state, this.config.TextSize, this.Save,
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft));
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (e.Button == SButton.MouseLeft)
        {
            if (!this.config.ShowButton || Game1.activeClickableMenu != null || Scene.Busy || !Context.IsPlayerFree)
                return;
            Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);   // the button is drawn at UI scale
            if (this.ButtonArea().Contains(new Point((int)at.X, (int)at.Y)))
            {
                this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
                this.Open();
            }
        }
        else if (e.Button == this.config.OpenKey && e.Button != SButton.None && Context.IsPlayerFree)
            this.Open();
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Button", () => "A small paper button on the game screen. Tap it to open your notes.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v,
            () => "Open key", () => "A key which opens the notes. None = off. Custom Keys can press it for you.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.TextSize, v => this.config.TextSize = v,
            () => "Text size", () => "How big the writing is on the page.", min: 80, max: 220, interval: 5, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonX, v => this.config.ButtonX = v,
            () => "Button: left-right", () => "As a percent of the screen width.", min: 0, max: 98, interval: 1, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonY, v => this.config.ButtonY = v,
            () => "Button: up-down", () => "As a percent of the screen height.", min: 0, max: 98, interval: 1, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonSize, v => this.config.ButtonSize = v,
            () => "Button size", min: 60, max: 180, interval: 10, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonOpacity, v => this.config.ButtonOpacity = v,
            () => "Button strength", min: 20, max: 100, interval: 10, formatValue: v => v + "%");
    }
}
