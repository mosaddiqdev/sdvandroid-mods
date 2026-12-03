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

    private Rectangle AddArea()
    {
        Rectangle recount = this.ButtonArea(), view = UiView.Rect;
        int y = Math.Min(view.Height - recount.Height, recount.Bottom + 8);
        if (y == recount.Y)   // no room below: put it above
            y = Math.Max(0, recount.Y - recount.Height - 8);
        return new Rectangle(recount.X, y, recount.Width, recount.Height);
    }

    private bool AddShown => this.ButtonShown && this.config.ShowAddButton;

    /// <summary>Only once there is something to count, so the screen stays clear before Ginger Island.</summary>
    private bool ButtonShown => this.config.ShowButton && Context.IsWorldReady && Game1.netWorldState.Value.GoldenWalnutsFound > 0;

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        // same rule as the game's toolbar, so the button fades in and out with it
        if (this.ButtonShown && Game1.activeClickableMenu == null && !Scene.HudHidden)
        {
            float opacity = Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f;
            Buttons.Draw(e.SpriteBatch, this.ButtonArea(), opacity);
            if (this.config.ShowAddButton)
                Buttons.Draw(e.SpriteBatch, this.AddArea(), opacity, plus: true);
        }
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
            var tap = new Point((int)at.X, (int)at.Y);
            bool recount = this.ButtonArea().Contains(tap), add = !recount && this.AddShown && this.AddArea().Contains(tap);
            if (!recount && !add)
                return;
            this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
            if (recount)
                this.Recount(quiet: false);
            else
                this.AddWalnuts();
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
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowAddButton, v => this.config.ShowAddButton = v,
            () => "Free walnuts button", () => "A second button, with a plus, under the first. Each tap gives golden walnuts to spend. Host only.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.WalnutsPerTap, v => this.config.WalnutsPerTap = v,
            () => "Walnuts per tap", () => "How many golden walnuts each tap on the plus button gives.", min: 1, max: 130, interval: 1);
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

    private const string ExtraKey = "You.WalnutRecount/Extra";

    /// <summary>Free walnuts given so far, kept in the save so a recount doesn't take them away.</summary>
    private int Extra => int.TryParse(Game1.player.modData.TryGetValue(ExtraKey, out string? text) ? text : "0", out int n) ? n : 0;

    private void AddWalnuts()
    {
        if (!Game1.IsMasterGame)
        {
            Game1.addHUDMessage(new HUDMessage("Only the host can add golden walnuts."));
            return;
        }

        int amount = Math.Clamp(this.config.WalnutsPerTap, 1, 130);
        Game1.netWorldState.Value.GoldenWalnuts += amount;
        Game1.player.modData[ExtraKey] = (this.Extra + amount).ToString();
        Game1.playSound("coin");
        Game1.addHUDMessage(new HUDMessage($"+{amount} golden walnuts. You have {Game1.netWorldState.Value.GoldenWalnuts} to spend."));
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
            // the recount works the walnuts to spend out from the real count, so give back the free ones
            Game1.netWorldState.Value.GoldenWalnuts += this.Extra;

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
