using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace WalnutRecount;

/// <summary>Runs the game's own "/recountnuts" command, for phones where there is no chat box to type it in.</summary>
public class ModEntry : Mod
{
    private ModConfig config = new();
    private bool recountNow;   // the switch in the settings menu; never saved

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.DayStarted += (_, _) =>
        {
            if (this.config.RecountEachDay)
                this.Recount(quiet: true);
        };
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
    }

    private const int BaseSize = 80;

    private Rectangle ButtonArea()
    {
        Rectangle view = UiView.Rect;
        int size = BaseSize * Math.Clamp(this.config.ButtonSize, 60, 180) / 100;
        return new Rectangle(
            Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - size),
            Math.Clamp(view.Height * this.config.ButtonY / 100, 0, view.Height - size),
            size, size);
    }

    /// <summary>Only once there is something to count, so the screen stays clear before Ginger Island.</summary>
    private bool ButtonShown => this.config.ShowButton && Context.IsWorldReady && Game1.netWorldState.Value.GoldenWalnutsFound > 0;

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        // same rule as the game's toolbar, so the button fades in and out with it
        if (this.ButtonShown && Game1.activeClickableMenu == null && !Scene.HudHidden)
            Buttons.Draw(e.SpriteBatch, this.ButtonArea(), Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f);
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (e.Button == SButton.MouseLeft)
        {
            if (!this.ButtonShown || Game1.activeClickableMenu != null || Scene.Busy || !Context.IsPlayerFree)
                return;
            // the button is drawn at UI scale, so convert the tap to match
            Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
            if (!this.ButtonArea().Contains((int)at.X, (int)at.Y))
                return;
            this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
            this.Recount(quiet: false);
        }
        else if (e.Button == this.config.RecountKey && e.Button != SButton.None && Game1.activeClickableMenu == null)
            this.Recount(quiet: false);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), this.OnSaved);
        gmcm.AddBoolOption(this.ModManifest, () => this.recountNow, v => this.recountNow = v,
            () => "Recount golden walnuts now",
            () => "Turn this on, then save and close the menu. The game recounts your golden walnuts and shows the answer on screen. It switches itself off again.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Button on screen", () => "A walnut button on the game screen. Tap it to recount. It shows once you have found a golden walnut.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonX, v => this.config.ButtonX = v,
            () => "Button: left-right", () => "Where the button is, as a percent of the screen width.", min: 0, max: 98, interval: 1, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonY, v => this.config.ButtonY = v,
            () => "Button: up-down", () => "Where the button is, as a percent of the screen height.", min: 0, max: 98, interval: 1, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonSize, v => this.config.ButtonSize = v,
            () => "Button size", min: 60, max: 180, interval: 10, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonOpacity, v => this.config.ButtonOpacity = v,
            () => "Button strength", min: 20, max: 100, interval: 10, formatValue: v => v + "%");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.RecountEachDay, v => this.config.RecountEachDay = v,
            () => "Recount every morning", () => "Recount at the start of every day. You only need this if the count keeps going wrong.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.RecountKey, v => this.config.RecountKey = v,
            () => "Recount key", () => "A key which recounts. None = off. Custom Keys can press it for you.");
    }

    private void OnSaved()
    {
        this.Helper.WriteConfig(this.config);
        if (!this.recountNow)
            return;

        this.recountNow = false;
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first, then try again.", LogLevel.Info);
            return;
        }
        this.Recount(quiet: false);
    }

    private void Recount(bool quiet)
    {
        try
        {
            if (!Game1.IsMasterGame)
            {
                if (!quiet)
                    Game1.addHUDMessage(new HUDMessage("Only the host can recount golden walnuts."));
                return;
            }

            int before = Game1.netWorldState.Value.GoldenWalnutsFound;
            Game1.game1.RecountWalnuts();   // the same code as the chat command
            int after = Game1.netWorldState.Value.GoldenWalnutsFound;

            this.Monitor.Log($"Golden walnuts found: {before} -> {after} of 130.", LogLevel.Info);
            if (!quiet || before != after)
                Game1.addHUDMessage(new HUDMessage(before == after
                    ? $"Golden walnuts found: {after} of 130 (no change)"
                    : $"Golden walnuts found: {before} -> {after} of 130"));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Couldn't recount: " + ex, LogLevel.Error);
            if (!quiet)
                Game1.addHUDMessage(new HUDMessage("Couldn't recount golden walnuts. See the SMAPI log."));
        }
    }
}
