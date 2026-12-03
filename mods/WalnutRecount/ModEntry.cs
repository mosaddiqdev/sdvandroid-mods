using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

using Buttons_ = WalnutRecount.Buttons;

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
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.spots.Clear();
    }

    private const int BaseSize = 80, Spacing = 8;

    private enum Slot { Tracker, Recount, Add }

    /// <summary>The buttons which are on, stacked downwards from the chosen place (moved up if they would run off the screen).</summary>
    private List<(Slot Slot, Rectangle Area)> Buttons()
    {
        var shown = new List<Slot>();
        if (this.config.ShowTrackerButton)
            shown.Add(Slot.Tracker);
        if (this.config.ShowButton)
            shown.Add(Slot.Recount);
        if (this.config.ShowAddButton)
            shown.Add(Slot.Add);

        Rectangle view = UiView.Rect;
        int size = BaseSize * Math.Clamp(this.config.ButtonSize, 60, 180) / 100;
        int x = Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - size);
        int stack = shown.Count * size + Math.Max(0, shown.Count - 1) * Spacing;
        int y = Math.Clamp(view.Height * this.config.ButtonY / 100, 0, Math.Max(0, view.Height - stack));
        return shown.Select((slot, i) => (slot, new Rectangle(x, y + i * (size + Spacing), size, size))).ToList();
    }

    /// <summary>Only once there is something to count, so the screen stays clear before Ginger Island.</summary>
    private static bool ButtonsShown => Context.IsWorldReady && Game1.netWorldState.Value.GoldenWalnutsFound > 0;

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        // same rule as the game's toolbar, so the buttons fade in and out with it
        if (!ButtonsShown || Game1.activeClickableMenu != null || Scene.HudHidden)
            return;

        float opacity = Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f;
        foreach (var (slot, area) in this.Buttons())
        {
            Buttons_.Badge badge = slot switch { Slot.Tracker => Buttons_.Badge.List, Slot.Add => Buttons_.Badge.Plus, _ => Buttons_.Badge.Tick };
            Buttons_.Draw(e.SpriteBatch, area, opacity, badge);
        }
    }

    private void ToggleMarkers()
    {
        this.config.ShowMarkers = !this.config.ShowMarkers;
        this.Helper.WriteConfig(this.config);
        this.spotsFor = null;   // look again at once
    }

    /*********
    ** Markers on the unfound bushes and dig spots
    *********/
    private List<Walnuts.Marker> spots = new();
    private GameLocation? spotsFor;
    private int spotsAge;

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!this.config.ShowMarkers || !Context.IsWorldReady || Game1.currentLocation == null)
            return;

        try
        {
            // look again when you change place, and now and then as walnuts get found
            if (Game1.currentLocation != this.spotsFor || ++this.spotsAge > 120)
            {
                this.spotsFor = Game1.currentLocation;
                this.spotsAge = 0;
                this.spots = Walnuts.UnfoundSpots(Game1.currentLocation.Name);
            }
            if (this.spots.Count == 0)
                return;

            SpriteBatch b = e.SpriteBatch;
            var view = Game1.viewport;
            float zoom = Math.Max(0.1f, Math.Min(1f, Game1.options.zoomLevel));
            float wide = Game1.graphics.GraphicsDevice.Viewport.Width / zoom + 128, high = Game1.graphics.GraphicsDevice.Viewport.Height / zoom + 128;
            Point me = Game1.player.TilePoint;
            int range = this.config.MarkerRange;
            var walnut = ItemRegistry.GetDataOrErrorItem("(O)73");
            float t = (Game1.ticks % 90) / 90f, bob = (float)Math.Sin(Game1.ticks / 12.0) * 6f;

            foreach (var spot in this.spots)
            {
                if (range > 0 && Math.Max(Math.Abs(spot.X - me.X), Math.Abs(spot.Y - me.Y)) > range)
                    continue;
                int x = spot.X * 64 - view.X, y = spot.Y * 64 - view.Y;
                if (x < -96 || y < -96 || x > wide || y > high)
                    continue;

                // a ring which grows and fades, like a radar ping, around the tile
                int grow = (int)(t * 40);
                Color gold = new Color(255, 214, 40) * (1f - t);
                var ring = new Rectangle(x - grow, y - grow, 64 + grow * 2, 64 + grow * 2);
                b.Draw(Game1.staminaRect, new Rectangle(ring.X, ring.Y, ring.Width, 4), gold);
                b.Draw(Game1.staminaRect, new Rectangle(ring.X, ring.Bottom - 4, ring.Width, 4), gold);
                b.Draw(Game1.staminaRect, new Rectangle(ring.X, ring.Y + 4, 4, ring.Height - 8), gold);
                b.Draw(Game1.staminaRect, new Rectangle(ring.Right - 4, ring.Y + 4, 4, ring.Height - 8), gold);

                // and a walnut floating over it
                b.Draw(walnut.GetTexture(), new Rectangle(x + 8, (int)(y - 44 + bob), 48, 48), walnut.GetSourceRect(), Color.White);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't draw the walnut markers: " + ex.Message, LogLevel.Warn);
        }
    }

    private void OpenTracker()
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null)
            return;
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new TrackerMenu(
            () => this.Recount(quiet: false),
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft),
            () => this.config.ShowMarkers,
            this.ToggleMarkers);
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (e.Button == SButton.MouseLeft)
        {
            if (!ButtonsShown || Game1.activeClickableMenu != null || Scene.Busy || !Context.IsPlayerFree)
                return;
            // the buttons are drawn at UI scale, so convert the tap to match
            Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
            var tap = new Point((int)at.X, (int)at.Y);
            foreach (var (slot, area) in this.Buttons())
            {
                if (!area.Contains(tap))
                    continue;
                this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
                if (slot == Slot.Tracker)
                    this.OpenTracker();
                else if (slot == Slot.Recount)
                    this.Recount(quiet: false);
                else
                    this.AddWalnuts();
                return;
            }
        }
        else if (e.Button == this.config.RecountKey && e.Button != SButton.None && Game1.activeClickableMenu == null)
            this.Recount(quiet: false);
        else if (e.Button == this.config.TrackerKey && e.Button != SButton.None)
            this.OpenTracker();
        else if (e.Button == this.config.MarkerKey && e.Button != SButton.None && Game1.activeClickableMenu == null)
            this.ToggleMarkers();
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
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowMarkers, v => this.config.ShowMarkers = v,
            () => "Mark unfound walnuts", () => "Show a pulsing ring and a floating walnut over bushes and dig spots which still hold a golden walnut, when you are near them. Puzzles and quests are not marked.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.MarkerRange, v => this.config.MarkerRange = v,
            () => "Marker range", () => "How many tiles away a marker shows. 0 = everywhere in the place you are in.", min: 0, max: 60, interval: 2);
        gmcm.AddKeybind(this.ModManifest, () => this.config.MarkerKey, v => this.config.MarkerKey = v,
            () => "Marker key", () => "A key which turns the markers on and off. None = off. Custom Keys can press it for you.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowTrackerButton, v => this.config.ShowTrackerButton = v,
            () => "Tracker button", () => "A button with a list on it, on the game screen. Tap it to see every golden walnut source and what you have found.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.TrackerKey, v => this.config.TrackerKey = v,
            () => "Tracker key", () => "A key which opens the tracker. None = off. Custom Keys can press it for you.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Recount button", () => "A button with a tick on it. Tap it to recount your golden walnuts.");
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
