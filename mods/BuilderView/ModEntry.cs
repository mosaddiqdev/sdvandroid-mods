using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace BuilderView;

/// <summary>Look at your farm the way a builder wants to: any light, any season, far out, free camera, tile grid. Looks only.</summary>
public class ModEntry : Mod
{
    private const int BaseSize = 80;

    private ModConfig config = new();
    private bool open;
    private readonly Panel panel = new();
    private readonly Bar hintBar = new();
    private Rectangle button;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        Look.MinZoom = Math.Clamp(this.config.ZoomOutLimit, 5, 100) / 100f;
        Look.KeepAnimalsInside = this.config.KeepAnimalsInside;
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.Monitor.Log($"Zoom out limit: {Math.Round(ZoomLimit.Floor * 100)}% ({ZoomLimit.Note}).", LogLevel.Info);
        ZoomLimit.Configure(this.config.MaxWorldPicture);
        Patches.Apply(new Harmony(this.ModManifest.UniqueID), this.Monitor);

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.ResetLooks();
        helper.Events.GameLoop.DayEnding += (_, _) => this.ResetLooks();
        helper.Events.GameLoop.Saving += (_, _) => this.ResetLooks();
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Player.Warped += this.OnWarped;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private int hint;

    private void SetClean(bool on)
    {
        if (Look.Clean == on)
            return;
        Look.Clean = on;
        if (!on)
            Game1.displayHUD = true;
        else
        {
            this.open = false;
            this.hint = 300;
        }
    }

    private void ResetLooks()
    {
        Look.Time = TimeLook.Auto;
        Look.Season = SeasonLook.Auto;
        Look.Weather = WeatherLook.Auto;
        Look.Grid = false;
        this.SetClean(false);
        Camera.Stop();
        this.open = false;
    }

    private bool CanShow => Context.IsWorldReady && Game1.activeClickableMenu == null && !Scene.HudHidden
        && !Game1.globalFade && !Game1.isWarping && !Game1.newDay;

    private Rectangle ButtonArea()
    {
        Rectangle view = UiView.Rect;
        int size = BaseSize * Math.Clamp(this.config.ButtonSize, 60, 180) / 100;
        int x = Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - size);
        int y = Math.Clamp(view.Height * this.config.ButtonY / 100, 0, Math.Max(0, view.Height - size));
        return new Rectangle(x, y, size, size);
    }

    // ---- the looks ---------------------------------------------------------------------------------------------

    private static string Name<T>(T value) where T : struct, Enum => value.ToString();

    private static T Next<T>(T value) where T : struct, Enum
    {
        var all = (T[])Enum.GetValues(typeof(T));
        return all[(Array.IndexOf(all, value) + 1) % all.Length];
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (Look.Time != TimeLook.Auto && Game1.currentLocation is { IsOutdoors: true })
        {
            // the game's own light, held at one point of the day (its dark-out shades, from the clock code)
            // The game's own clock code (UpdateGameClock) sets the light like this; at full day it is plain white, and
            // white means "don't draw lighting". UpdateOther decides whether to draw lighting from that value earlier in
            // the same tick, so it must be set here too, or Night by day would never be drawn and Day by night stays dark.
            bool rain = Game1.currentLocation.IsRainingHere();
            Game1.outdoorLight = Look.Time == TimeLook.Day
                ? (rain ? Game1.ambientLight * 0.3f : Game1.ambientLight)
                : (rain ? Game1.ambientLight : Game1.eveningColor) * 0.93f;
            Game1.drawLighting = !Game1.outdoorLight.Equals(Color.White) || !Game1.ambientLight.Equals(Color.White);
        }

        if (Look.Clean && !Game1.eventUp && Game1.activeClickableMenu == null)
            Game1.displayHUD = false;

        if (Look.Camera)
        {
            if (Game1.activeClickableMenu != null || Scene.HudHidden)
                Camera.Stop();
            else
                // once we suppress the press, SMAPI no longer reports it as down, so ask for suppressed too
                Camera.Tick(this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft), this.Helper.Input.GetCursorPosition().ScreenPixels);
        }
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        Camera.Stop();   // a new place: the view follows the player again
        if (Look.Season != SeasonLook.Auto)
            this.RefreshSeason();
    }

    private void RefreshSeason()
    {
        try
        {
            Game1.currentLocation?.updateSeasonalTileSheets();
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't refresh the season look: " + ex.Message, LogLevel.Warn);
        }
    }

    // ---- zoom --------------------------------------------------------------------------------------------------

    private void SetZoom(float zoom)
    {
        float floor = ZoomLimit.Floor;
        if (zoom < floor)
        {
            zoom = floor;
            Game1.addHUDMessage(new HUDMessage($"Furthest zoom out on this phone: {Math.Round(floor * 100)}%") { noIcon = true });
        }
        zoom = Math.Min(zoom, 4f);
        try
        {
            // the same steps as the game's own pinch zoom; the game then resizes its screen and keeps the view centred
            Type? pinch = Array.Find(typeof(Game1).Assembly.GetTypes(), t => t.Name == "PinchZoom");
            object? instance = pinch?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            pinch?.GetMethod("SetZoomLevel")?.Invoke(instance, new object[] { zoom });
            Game1.options.desiredBaseZoomLevel = zoom;
            Game1.game1.refreshWindowSettings();
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't change zoom: " + ex.Message, LogLevel.Warn);
        }
    }

    private void Zoom(float by) => this.SetZoom(Game1.options.zoomLevel * by);

    /// <summary>Zoom so the whole map fits on the screen.</summary>
    private void Fit()
    {
        var map = Game1.currentLocation?.Map;
        if (map == null || map.DisplayWidth <= 0 || map.DisplayHeight <= 0)
            return;
        float fit = Math.Min((float)Game1.viewport.Width / map.DisplayWidth, (float)Game1.viewport.Height / map.DisplayHeight);
        this.SetZoom(Game1.options.zoomLevel * fit * 0.97f);
    }

    // ---- animals -----------------------------------------------------------------------------------------------

    private void SendHome()
    {
        int sent = 0;
        foreach (FarmAnimal animal in Game1.getFarm().animals.Values.ToList())   // a copy: sending one home changes the list
        {
            if (animal.currentLocation == null || animal.home == null || animal.currentLocation == animal.home.GetIndoors())
                continue;
            animal.warpHome();
            sent++;
        }
        Game1.addHUDMessage(new HUDMessage(sent > 0 ? $"{sent} animals sent home." : "All animals are already home.") { noIcon = true });
    }

    // ---- the buttons -------------------------------------------------------------------------------------------

    private static int Index<T>(T value) where T : struct, Enum => Array.IndexOf(Enum.GetValues(typeof(T)), value);

    private static string[] Names<T>() where T : struct, Enum => Enum.GetNames(typeof(T));

    private List<Row> Rows() => new()
    {
        new TitleRow("Builder View", () => this.open = false),

        new SectionRow("Look"),
        new SegRow("Time", Names<TimeLook>(), Index(Look.Time), i => Look.Time = (TimeLook)i),
        new SegRow("Season", Names<SeasonLook>(), Index(Look.Season), i =>
        {
            Look.Season = (SeasonLook)i;
            this.RefreshSeason();
        }),
        new SegRow("Weather", Names<WeatherLook>(), Index(Look.Weather), i => Look.Weather = (WeatherLook)i),

        new SectionRow("View"),
        new ZoomRow((int)Math.Round(Game1.options.zoomLevel * 100), () => this.Zoom(0.8f), () => this.Zoom(1.25f), this.Fit),
        new SwitchRow("Tile grid", Look.Grid, () => Look.Grid = !Look.Grid),
        new SwitchRow("Free camera", Look.Camera, () =>
        {
            if (Look.Camera)
                Camera.Stop();
            else
                Camera.Start();
        }),

        new SectionRow("Animals"),
        new SwitchRow("Keep animals inside", Look.KeepAnimalsInside, () =>
        {
            Look.KeepAnimalsInside = !Look.KeepAnimalsInside;
            this.config.KeepAnimalsInside = Look.KeepAnimalsInside;
            this.Helper.WriteConfig(this.config);
            if (Look.KeepAnimalsInside)
                this.SendHome();
            else
                Game1.addHUDMessage(new HUDMessage("Animals can go out again.") { noIcon = true });
        }),

        new ButtonRow("Clean view (hide all buttons)", () => this.SetClean(true))
    };

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (Look.Grid && Context.IsWorldReady && !Scene.HudHidden && Game1.activeClickableMenu == null)
            Grid.Draw(e.SpriteBatch, Math.Clamp(this.config.GridStrength, 10, 100));
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        this.panel.Clear();
        this.hintBar.Clear();
        if (!this.CanShow)
            return;

        var b = e.SpriteBatch;
        if (Look.Clean)
        {
            if (this.hint > 0)
            {
                this.hint--;
                this.hintBar.Draw(b, 8, new List<BarItem> { new("Clean view. Tap the top-left corner to bring the buttons back.", null) });
            }
            return;
        }
        if (this.open)
        {
            this.panel.Draw(b, this.Rows());
            if (Look.Camera)
            {
                int right = this.panel.Area.Right;
                this.hintBar.Draw(b, 8, new List<BarItem> { new("Drag the screen to look around", null) }, (right + UiView.Rect.Width) / 2);
            }
            return;
        }
        if (this.config.ShowButton)
        {
            this.button = this.ButtonArea();
            Buttons.Draw(b, this.button, Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f);
        }
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!this.CanShow)
            return;

        if (Look.Clean && e.Button == this.config.OpenKey && this.config.OpenKey != SButton.None)
        {
            this.SetClean(false);   // the same key brings everything back
            return;
        }
        if (Look.Clean && e.Button == SButton.MouseLeft)
        {
            Vector2 c = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
            if (c.X < 140 && c.Y < 140)
            {
                this.Helper.Input.Suppress(e.Button);
                this.SetClean(false);
            }
            else if (Look.Camera)
            {
                this.Helper.Input.Suppress(e.Button);
                Camera.Press(e.Cursor.ScreenPixels);
            }
            return;
        }
        if (e.Button == this.config.OpenKey && e.Button != SButton.None)
        {
            if (Game1.keyboardDispatcher?.Subscriber != null || Game1.chatBox?.isActive() == true)
                return;   // typing in a text box or in chat

            this.open = !this.open;
            return;
        }
        if (e.Button != SButton.MouseLeft)
            return;

        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        var point = new Point((int)at.X, (int)at.Y);

        if (!this.open && this.config.ShowButton && this.button.Contains(point))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("bigSelect");
            this.open = !this.open;
            return;
        }
        if (this.open && this.panel.Tap(point))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("smallSelect");
            return;
        }
        if (Look.Camera)
        {
            this.Helper.Input.Suppress(e.Button);
            Camera.Press(e.Cursor.ScreenPixels);
        }
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () =>
        {
            this.Helper.WriteConfig(this.config);
            Look.MinZoom = Math.Clamp(this.config.ZoomOutLimit, 5, 100) / 100f;
            Look.KeepAnimalsInside = this.config.KeepAnimalsInside;
        });
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Show button on screen", () => "Off = no button on the game screen; use the key below to open the panel. On a phone with no keyboard, leave this on.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v,
            () => "Open key", () => "One key which shows or hides the panel (and brings back the screen after Clean view). Default B, which the game does not use. None = off.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ZoomOutLimit, v => this.config.ZoomOutLimit = v,
            () => "Furthest zoom out", () => "Lower = see more. Your phone's graphics chip sets its own limit, which applies anyway.", min: 5, max: 60, interval: 5, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.MaxWorldPicture, v => this.config.MaxWorldPicture = v,
            () => "Zoom-out picture size", () => "How big a picture the game may draw when zoomed out. Bigger = zoom out further but uses more memory (8192 is about 120 MB). If the game closes by itself after zooming out, lower this. Restart the game after changing.", min: 4096, max: 16384, interval: 2048);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.GridStrength, v => this.config.GridStrength = v,
            () => "Grid strength", min: 10, max: 100, interval: 10, formatValue: v => v + "%");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.KeepAnimalsInside, v => this.config.KeepAnimalsInside = v,
            () => "Keep animals inside", () => "Animals stay in their barn or coop until this is off. Also in the bar.");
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
