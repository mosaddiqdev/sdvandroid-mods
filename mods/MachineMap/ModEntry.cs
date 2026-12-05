using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MachineMap;

/// <summary>See every machine you own: a screen for how many and where, and a shading over them in the world.</summary>
public class ModEntry : Mod
{
    private const int BaseSize = 80;

    private ModConfig config = new();
    private readonly ViewState state = new();
    private readonly Shade shade = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.shade.Hide();
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
    }

    private Rectangle ButtonArea()
    {
        Rectangle view = UiView.Rect;
        int size = BaseSize * Math.Clamp(this.config.ButtonSize, 60, 180) / 100;
        int x = Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - size);
        int y = Math.Clamp(view.Height * this.config.ButtonY / 100, 0, Math.Max(0, view.Height - size));
        return new Rectangle(x, y, size, size);
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || !this.shade.On)
            return;
        try
        {
            this.shade.DrawWorld(e.SpriteBatch, this.config.ShadeStrength);
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't shade the machines: " + ex.Message, LogLevel.Warn);
        }
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null || Scene.HudHidden)
            return;
        if (this.config.ShowButton)
            Buttons.Draw(e.SpriteBatch, this.ButtonArea(), Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f);
        this.shade.DrawLegend(e.SpriteBatch);
    }

    private void Open()
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null)
            return;
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new OverviewMenu(this.state, this.shade.Show, () => this.shade.On, this.shade.Hide,
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft));
    }

    private void ToggleShade()
    {
        if (this.shade.On)
            this.shade.Hide();
        else
            this.shade.Show(null);
        Game1.playSound(this.shade.On ? "smallSelect" : "bigDeSelect");
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (e.Button == SButton.MouseLeft)
        {
            if (Game1.activeClickableMenu != null || Scene.Busy || !Context.IsPlayerFree)
                return;
            Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);   // the button is drawn at UI scale
            var point = new Point((int)at.X, (int)at.Y);
            if (this.shade.On && this.shade.Pill.Contains(point))
            {
                this.Helper.Input.Suppress(e.Button);
                this.shade.Hide();
            }
            else if (this.config.ShowButton && this.ButtonArea().Contains(point))
            {
                this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
                this.Open();
            }
        }
        else if (e.Button == this.config.OpenKey && e.Button != SButton.None && Context.IsPlayerFree)
            this.Open();
        else if (e.Button == this.config.ShadeKey && e.Button != SButton.None && Context.IsPlayerFree)
            this.ToggleShade();
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Button", () => "A small furnace button on the game screen. Tap it to see your machines.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v,
            () => "Open key", () => "A key which opens the machine screen. None = off.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.ShadeKey, v => this.config.ShadeKey = v,
            () => "Shade key", () => "A key which shades the machines where you are (and hides it again), without opening the screen.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ShadeStrength, v => this.config.ShadeStrength = v,
            () => "Shade strength", () => "How strongly each machine's tile is coloured.", min: 5, max: 80, interval: 5, formatValue: v => v + "%");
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
