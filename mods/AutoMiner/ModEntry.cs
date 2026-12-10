using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;

namespace AutoMiner;

/// <summary>Mobile players have to tap, walk, tap again for every rock. One tap here does the rounds.</summary>
public class ModEntry : Mod
{
    private const int BaseSize = 80;
    private static readonly int[] StopTimes = { 2300, 2400, 2500, 2550 };

    private ModConfig config = new();
    private Miner miner = null!;
    private Buddy? buddy;
    private readonly Panel panel = new();
    private readonly Bar pill = new();
    private bool open;
    private Rectangle button;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.miner = new Miner(() => this.config, text => Game1.addHUDMessage(new HUDMessage(text) { noIcon = true }),
            text => this.Monitor.Log(text, LogLevel.Debug));

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += (_, _) =>
        {
            this.miner.Tick();
            this.buddy ??= this.LoadBuddy();
            this.buddy?.Update(this.miner.Running && this.config.Buddy);
        };
        helper.Events.Display.RenderedWorld += (_, e) => this.buddy?.Draw(e.SpriteBatch);
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.miner.Stop();
        helper.Events.GameLoop.DayEnding += (_, _) => this.miner.Stop();
        helper.Events.Player.Warped += (_, e) =>
        {
            if (e.IsLocalPlayer)
                this.miner.OnWarped();
        };
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private bool CanShow => Context.IsWorldReady && Game1.currentLocation != null && Game1.activeClickableMenu == null
        && !Game1.eventUp && !Game1.isFestival() && !Scene.HudHidden && !Game1.globalFade && !Game1.isWarping && !Game1.newDay;

    private Rectangle ButtonArea()
    {
        Rectangle view = UiView.Rect;
        int size = BaseSize * Math.Clamp(this.config.ButtonSize, 60, 180) / 100;
        int x = Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - size);
        int y = Math.Clamp(view.Height * this.config.ButtonY / 100, 0, Math.Max(0, view.Height - size));
        return new Rectangle(x, y, size, size);
    }

    private bool buddyTried;

    /// <summary>Builds the flying friend's picture (see BuddyArt) once the world is ready. The game blends with premultiplied alpha, so the pixels are converted.</summary>
    private Buddy? LoadBuddy()
    {
        if (this.buddyTried || !Context.IsWorldReady)
            return null;
        this.buddyTried = true;
        try
        {
            byte[] raw = Convert.FromBase64String(BuddyArt.Rgba);
            var px = new Color[BuddyArt.Width * BuddyArt.Height];
            for (int i = 0; i < px.Length; i++)
                px[i] = Color.FromNonPremultiplied(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
            var tex = new Microsoft.Xna.Framework.Graphics.Texture2D(Game1.graphics.GraphicsDevice, BuddyArt.Width, BuddyArt.Height);
            tex.SetData(px);
            return new Buddy(tex);
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Could not build the flying friend: " + ex.Message, LogLevel.Warn);
            return null;
        }
    }

    private void Save() => this.Helper.WriteConfig(this.config);

    private SwitchRow Switch(string label, Func<bool> get, Action<bool> set) =>
        new(label, get(), () =>
        {
            set(!get());
            this.Save();
        });

    private int page;

    private void Wait(int by)
    {
        this.config.WaitTicks = Math.Clamp(this.config.WaitTicks + by, 0, 120);
        this.Save();
    }

    private List<Row> Rows()
    {
        var rows = new List<Row>
        {
            new TitleRow("Autopilot", () => this.open = false),
            new ButtonRow(this.miner.Running ? "Stop" : "Start", () =>
            {
                if (this.miner.Running)
                    this.miner.Stop();
                else
                {
                    this.miner.Start();
                    this.open = !this.miner.Running;   // out of the way while it works
                }
            }),
            new SegRow("Page", new[] { "Mine", "Farm", "Safety" }, this.page, i => this.page = i)
        };

        if (this.page == 0)
        {
            rows.Add(this.Switch("Ores", () => this.config.Ores, v => this.config.Ores = v));
            rows.Add(this.Switch("Gems and geodes", () => this.config.Gems, v => this.config.Gems = v));
            rows.Add(this.Switch("Boulders", () => this.config.Boulders, v => this.config.Boulders = v));
            rows.Add(this.Switch("Plain stone", () => this.config.Stone, v => this.config.Stone = v));
            rows.Add(this.Switch("Crates and barrels", () => this.config.Crates, v => this.config.Crates = v));
            rows.Add(this.Switch("Forage and crystals", () => this.config.Forage, v => this.config.Forage = v));
            rows.Add(this.Switch("Take the ladder when done", () => this.config.GoDown, v => this.config.GoDown = v));
            rows.Add(new StepRow("Wait (debug)", this.config.WaitTicks + " ticks", () => this.Wait(-5), () => this.Wait(5)));
        }
        else if (this.page == 1)
        {
            rows.Add(this.Switch("Chop trees", () => this.config.Trees, v => this.config.Trees = v));
            rows.Add(this.Switch("Stumps, logs and twigs", () => this.config.Stumps, v => this.config.Stumps = v));
            rows.Add(this.Switch("Water crops", () => this.config.Water, v => this.config.Water = v));
        }
        else
        {
            rows.Add(this.Switch("Eat when low", () => this.config.EatWhenLow, v => this.config.EatWhenLow = v));
            rows.Add(new SegRow("Eat below", new[] { "1%", "5%", "25%" }, this.config.EatAt <= 1 ? 0 : this.config.EatAt <= 5 ? 1 : 2, i =>
            {
                this.config.EatAt = new[] { 1, 5, 25 }[i];
                this.Save();
            }));
            rows.Add(this.Switch("Fight monsters", () => this.config.FightMonsters, v => { this.config.FightMonsters = v; if (!v) this.config.HuntMonsters = false; }));
            rows.Add(this.Switch("Hunt monsters when done", () => this.config.HuntMonsters, v => { this.config.HuntMonsters = v; if (v) this.config.FightMonsters = true; }));
            rows.Add(this.Switch("Stop at night", () => this.config.StopAtTime, v => this.config.StopAtTime = v));
            rows.Add(new SegRow("Stop at", new[] { "11 PM", "12 AM", "1 AM", "1:50 AM" }, Array.IndexOf(StopTimes, this.config.StopTime) is var k and >= 0 ? k : 2, i =>
            {
                this.config.StopTime = StopTimes[i];
                this.Save();
            }));
            rows.Add(this.Switch("Skip mummies and armored bugs", () => this.config.AvoidTough, v => this.config.AvoidTough = v));
            rows.Add(this.Switch("Flying friend", () => this.config.Buddy, v => this.config.Buddy = v));
            rows.Add(this.Switch("Show button on screen", () => this.config.ShowButton, v => this.config.ShowButton = v));
        }
        return rows;
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        this.panel.Clear();
        this.pill.Clear();
        if (!this.CanShow)
            return;

        var b = e.SpriteBatch;
        if (this.miner.Running)
            this.pill.Draw(b, 8, new List<BarItem> { new("Autopilot: " + this.miner.Status, null) });

        if (this.open && !this.miner.Running)
        {
            this.panel.Draw(b, this.Rows());
            return;
        }
        if (this.config.ShowButton)
        {
            this.button = this.ButtonArea();
            Buttons.Draw(b, this.button, Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f, this.miner.Running);
        }
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!this.CanShow)
            return;

        if (e.Button == this.config.OpenKey && e.Button != SButton.None)
        {
            if (Game1.keyboardDispatcher?.Subscriber != null || Game1.chatBox?.isActive() == true)
                return;   // typing
            if (this.miner.Running)
                this.miner.Stop("Stopped.");
            else
                this.open = !this.open;
            return;
        }
        if (e.Button == this.config.StartKey && e.Button != SButton.None)
        {
            if (Game1.keyboardDispatcher?.Subscriber != null || Game1.chatBox?.isActive() == true)
                return;   // typing
            if (this.miner.Running)
                this.miner.Stop("Stopped.");
            else if (Context.IsPlayerFree)
            {
                this.miner.Start();
                this.open = false;
            }
            return;
        }
        if (e.Button != SButton.MouseLeft)
            return;

        // any other tap while it works means the player wants control back
        Vector2 tap = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        if (this.miner.Running && !(this.config.ShowButton && this.button.Contains(new Point((int)tap.X, (int)tap.Y))))
        {
            this.Helper.Input.Suppress(e.Button);
            this.miner.Stop("You took control. Stopped.");
            return;
        }

        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        var point = new Point((int)at.X, (int)at.Y);

        if (this.config.ShowButton && !(this.open && !this.miner.Running) && this.button.Contains(point))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("bigSelect");
            if (this.miner.Running)
                this.miner.Stop("Stopped.");
            else
                this.open = !this.open;
            return;
        }
        if (this.open && !this.miner.Running && this.panel.Tap(point))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("smallSelect");
        }
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), this.Save);
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v,
            () => "Show button on screen", () => "Off = no button; use the keys below. On a phone with no keyboard, turn this on (or use the Custom Keys mod to press the keys).");
        gmcm.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v,
            () => "Open key", () => "Opens the panel, or stops the miner while it works. Default N, which the game does not use. None = off.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.StartKey, v => this.config.StartKey = v,
            () => "Start / stop key", () => "Starts Autopilot at once with your saved settings, or stops it. Default K, which the game does not use. None = off.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Ores, v => this.config.Ores = v, () => "Mine ores");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Gems, v => this.config.Gems = v, () => "Mine gems and geodes");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Boulders, v => this.config.Boulders = v, () => "Mine boulders");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Trees, v => this.config.Trees = v, () => "Chop trees",
            () => "Grown trees only. Never trees with a tapper, mystic trees, young trees, fruit trees or the Town's trees.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Stumps, v => this.config.Stumps = v, () => "Stumps, logs and twigs");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Water, v => this.config.Water = v, () => "Water crops",
            () => "Waters dry crops and garden pots, and refills the can at water. Needs a watering can in your backpack.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Stone, v => this.config.Stone = v, () => "Mine plain stone");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Crates, v => this.config.Crates = v, () => "Break crates and barrels");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Forage, v => this.config.Forage = v, () => "Pick up forage");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.EatWhenLow, v => this.config.EatWhenLow = v, () => "Eat when low", () => "Eats before energy reaches 0 (exhausted) and when health is low.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.EatAt, v => this.config.EatAt = v, () => "Eat at", () => "Eats when health or energy falls to this percent. 1, 5 or 25.", min: 1, max: 25, interval: 1, formatValue: v => v + "%");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.StopAtTime, v => this.config.StopAtTime = v, () => "Stop at night",
            () => "Stops so the farmer does not pass out at 2 AM.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.StopTime / 100, v => this.config.StopTime = v * 100, () => "Stop hour",
            () => "The hour to stop. The farmer passes out at 2 AM, so 1 AM or earlier is safe.", min: 18, max: 25, interval: 1,
            formatValue: v => (v % 12 == 0 ? 12 : v % 12) + (v % 24 >= 12 ? " PM" : " AM"));
        gmcm.AddBoolOption(this.ModManifest, () => this.config.FightMonsters, v => this.config.FightMonsters = v, () => "Fight monsters", () => "On: hit monsters that come close, with your best sword. Off: wait until you have dealt with them.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.GoDown, v => this.config.GoDown = v, () => "Take the ladder when done",
            () => "Takes the ladder or shaft when there is nothing left to mine. Plain stone is mined too, until the ladder shows.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.AvoidTough, v => this.config.AvoidTough = v, () => "Skip mummies and armored bugs",
            () => "Do not fight mummies (they get back up) or armored bugs (hits bounce off); walk past them and keep working.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.HuntMonsters, v => this.config.HuntMonsters = v, () => "Hunt monsters when done",
            () => "When everything else on the floor is done, walks to the monsters and kills them, then looks for the way down. Needs Fight monsters and a weapon.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.WaitTicks, v => this.config.WaitTicks = v, () => "Wait after breaking (debug)", () => "Game ticks to stand still after breaking something so its drops can be picked up. 60 = one second.", min: 0, max: 120, interval: 5);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonX, v => this.config.ButtonX = v, () => "Button: left-right", min: 0, max: 98, interval: 1, formatValue: v => v + "%");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.ButtonY, v => this.config.ButtonY = v, () => "Button: up-down", min: 0, max: 98, interval: 1, formatValue: v => v + "%");
    }
}
