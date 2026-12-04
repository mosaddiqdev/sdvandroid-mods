using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

using Buttons_ = GiftPlanner.Buttons;

namespace GiftPlanner;

/// <summary>
/// Choose loved gifts for each villager from what is in your chests, then have them given on the next mornings.
/// Made for Qi's Kindness ("Give 50 loved gifts in one week"). The game's own rule stays: one gift a day, two a week, for each villager.
/// </summary>
public class ModEntry : Mod
{
    private const string SaveKey = "plan";
    private const int BaseSize = 80;

    private ModConfig config = new();
    private Plan plan = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.plan = this.Helper.Data.ReadSaveData<Plan>(SaveKey) ?? new Plan();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.plan = new Plan();
        helper.Events.GameLoop.Saving += (_, _) => this.SavePlan();
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
    }

    private void SavePlan()
    {
        if (Context.IsWorldReady)
            this.Helper.Data.WriteSaveData(SaveKey, this.plan);
    }

    /*********
    ** The morning delivery
    *********/
    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (!this.plan.Active || !this.config.AutoGive || !Game1.IsMasterGame)
            return;

        try
        {
            var (given, problems) = Delivery.Run(this.plan);
            foreach (string problem in problems)
                this.Monitor.Log("Gift Planner: " + problem, LogLevel.Warn);

            if (this.plan.Waiting == 0)
                this.plan.Active = false;
            this.SavePlan();

            this.Monitor.Log($"Gift Planner: gave {given} loved gifts this morning. {this.plan.Sent} given so far, {this.plan.Waiting} to go.", LogLevel.Info);
            string text = given > 0
                ? $"Gift Planner: gave {given} loved gifts ({this.plan.Sent} so far" + (this.plan.Waiting == 0 ? ", all done)" : $", {this.plan.Waiting} to go)")
                : "Gift Planner: nobody could be given a gift today";
            if (problems.Count > 0)
                text += $". {problems.Count} could not be given, see the SMAPI log";
            Game1.addHUDMessage(new HUDMessage(text, HUDMessage.newQuest_type));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Gift Planner couldn't give the gifts: " + ex, LogLevel.Error);
        }
    }

    /*********
    ** The button and the screen
    *********/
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
        // same rule as the game's toolbar, so the button fades in and out with it
        if (!this.config.ShowButton || !Context.IsWorldReady || Game1.activeClickableMenu != null || Scene.HudHidden)
            return;
        Buttons_.Draw(e.SpriteBatch, this.ButtonArea(), Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f);
    }

    private void OpenPlanner()
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null)
            return;
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new PlannerMenu(
            this.plan, this.config, this.SavePlan,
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
            // the button is drawn at UI scale, so convert the tap to match
            Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
            if (this.ButtonArea().Contains(new Point((int)at.X, (int)at.Y)))
            {
                this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
                this.OpenPlanner();
            }
        }
        else if (e.Button == this.config.OpenKey && e.Button != SButton.None)
            this.OpenPlanner();
    }

    /*********
    ** Settings
    *********/
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Button", () => "A button with a prismatic shard on it, on the game screen. Tap it to open the gift planner.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v,
            () => "Open key", () => "A key which opens the planner. None = off. Custom Keys can press it for you.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.MinimumOwned, v => this.config.MinimumOwned = v,
            () => "Items needed to be listed", () => "A loved item is only listed if you own at least this many (not counting ones set aside for other villagers). 2 means there is enough for both of a villager's gifts.", min: 1, max: 5, interval: 1);
        gmcm.AddBoolOption(this.ModManifest, () => this.config.AutoGive, v => this.config.AutoGive = v,
            () => "Give gifts each morning", () => "Off keeps your plan but gives nothing.");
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
