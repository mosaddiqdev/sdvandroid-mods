using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TokenizableStrings;

namespace FarmBlueprints;

/// <summary>
/// Design on an empty practice farm with every item free, save it as a blueprint, then see a see-through copy of it on your
/// real farm, with a list of what it takes.
/// </summary>
public class ModEntry : Mod
{
    private const int BaseSize = 80;

    private ModConfig config = new();
    private Store store = null!;
    private readonly Hub hub = new();
    private readonly Ghost ghost = new();
    private readonly Sandbox sandbox = new();
    private readonly Bar bar = new();
    private readonly Bar hint = new();

    private string? placeType;     // a building waiting for a tap on a tile
    private bool removing;         // a tap on a building takes it away

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.store = new Store(helper, this.Monitor);
        this.WireHub();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.Reset();
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.sandbox.Tick();
        helper.Events.Player.Warped += this.OnWarped;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
    }

    private void Reset()
    {
        this.ghost.Hide();
        this.sandbox.Forget();
        this.placeType = null;
        this.removing = false;
        this.bar.Clear();
        this.hint.Clear();
    }

    /*********
    ** What the screens can ask for
    *********/
    private void WireHub()
    {
        this.hub.FingerDown = () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft);
        this.hub.List = this.store.All;
        this.hub.Active = () => this.ghost.Plan;
        this.hub.Done = () => this.ghost.Done;
        this.hub.StartDesign = this.StartDesign;
        this.hub.Delete = plan =>
        {
            if (this.ghost.Plan?.File == plan.File)
                this.ghost.Hide();
            this.store.Delete(plan);
        };
        this.hub.HideGhost = this.ghost.Hide;
        this.hub.Show = this.ShowGhost;
        this.hub.OpenMaterials = plan => Game1.activeClickableMenu = new MaterialsMenu(this.hub, plan);
        this.hub.Give = this.Give;
        this.hub.PlaceBuilding = id =>
        {
            this.removing = false;
            this.placeType = id;
        };
        this.hub.SaveAndLeave = this.SaveAndLeave;
    }

    private void OpenHome()
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null || this.sandbox.Active)
            return;
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new HomeMenu(this.hub);
    }

    private void StartDesign()
    {
        if (!Context.IsPlayerFree || this.sandbox.Place != null)
        {
            Game1.showRedMessage("Not now.");
            return;
        }
        this.placeType = null;
        this.removing = false;
        if (this.sandbox.Enter(this.Monitor))
            Game1.addHUDMessage(new HUDMessage("Practice farm: build anything, items are free.", HUDMessage.newQuest_type));
        else
            Game1.showRedMessage("Couldn't make the practice farm. See the SMAPI log.");
    }

    private void ShowGhost(Blueprint plan)
    {
        if (Game1.currentLocation == null || this.sandbox.Active)
            return;
        this.ghost.Show(plan, Game1.currentLocation);
        Game1.addHUDMessage(new HUDMessage($"Showing {plan.Name} here. Use the arrows to move it.", HUDMessage.newQuest_type));
    }

    private void Give(string id, int count)
    {
        Item item = ItemRegistry.Create(id, count);
        item.modData[Sandbox.FreeKey] = "1";
        if (!Game1.player.addItemToInventoryBool(item))
            Game1.showRedMessage("Your bag is full.");
    }

    private void SaveAndLeave(string name, bool save)
    {
        Blueprint? made = null;
        if (save && this.sandbox.Place != null)
        {
            made = Capture.Of(this.sandbox.Place, name.Length > 0 ? name : "Blueprint");
            if (made.Pieces.Count > 0)
                this.store.Save(made);
            else
                made = null;
        }
        this.placeType = null;
        this.removing = false;
        this.sandbox.Leave();
        if (made != null)
            Game1.addHUDMessage(new HUDMessage($"Saved {made.Name}: {made.Pieces.Count} pieces.", HUDMessage.newQuest_type));
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (!e.IsLocalPlayer)
            return;
        if (this.sandbox.Place != null && e.OldLocation == this.sandbox.Place)
        {
            Sandbox.StripFreeItems();
            this.sandbox.Forget();
        }
    }

    private void OpenExit()
    {
        if (Game1.activeClickableMenu != null || this.sandbox.Place == null)
            return;
        Game1.playSound("bigSelect");
        Blueprint count = Capture.Of(this.sandbox.Place, "");
        int pieces = count.Pieces.Count;
        this.hub.DesignPieces = () => pieces;
        string suggested = $"Blueprint {this.store.All().Count + 1}";
        Game1.activeClickableMenu = new ExitMenu(this.hub, suggested);
    }

    /*********
    ** Drawing
    *********/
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
        if (!Context.IsWorldReady || !this.ghost.On)
            return;
        try
        {
            this.ghost.Draw(e.SpriteBatch, this.config.GhostStrength, this.config.ShowDone);
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't draw the blueprint: " + ex.Message, LogLevel.Warn);
        }
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        this.bar.Clear();
        this.hint.Clear();
        if (!Context.IsWorldReady || Game1.activeClickableMenu != null || Scene.HudHidden)
            return;

        var b = e.SpriteBatch;
        if (this.sandbox.Active)
        {
            int bottom = this.bar.Draw(b, 12, new List<BarItem>
            {
                new("Items", () => Game1.activeClickableMenu = new ItemPickerMenu(this.hub)),
                new("Build", this.OnBuildTap, this.placeType != null),
                new("Remove", () => { this.placeType = null; this.removing = !this.removing; }, this.removing),
                new("Done", this.OpenExit)
            });
            string? text = this.placeType != null
                ? "Tap a tile to place " + (Game1.buildingData.TryGetValue(this.placeType, out var d) ? TokenParser.ParseText(d.Name) : this.placeType) + ". Tap Build to stop."
                : this.removing ? "Tap a building to remove it. Tap Remove to stop." : null;
            if (text != null)
                this.hint.Draw(b, bottom + 6, new List<BarItem> { new(text, null) });
            return;
        }

        if (this.config.ShowButton && !Scene.Busy)
            Buttons.Draw(b, this.ButtonArea(), Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f);

        if (this.ghost.On && this.ghost.Place == Game1.currentLocation)
        {
            int total = this.ghost.Plan!.Pieces.Count;
            this.bar.Draw(b, 12, new List<BarItem>
            {
                new($"{this.ghost.Plan.Name}  {this.ghost.Done}/{total}", null),
                new("<", () => this.ghost.Move(-1, 0)),
                new("^", () => this.ghost.Move(0, -1)),
                new("v", () => this.ghost.Move(0, 1)),
                new(">", () => this.ghost.Move(1, 0)),
                new("Materials", () => Game1.activeClickableMenu = new MaterialsMenu(this.hub, this.ghost.Plan)),
                new("Hide", this.ghost.Hide)
            });
        }
    }

    private void OnBuildTap()
    {
        if (this.placeType != null || this.removing)
        {
            this.placeType = null;
            this.removing = false;
        }
        else
            Game1.activeClickableMenu = new BuildingPickerMenu(this.hub);
    }

    /*********
    ** Taps
    *********/
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (e.Button == SButton.MouseLeft)
        {
            if (Game1.activeClickableMenu != null || Scene.Busy || !Context.IsPlayerFree)
                return;
            Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);   // the buttons are drawn at UI scale
            var point = new Point((int)at.X, (int)at.Y);

            if (this.bar.Area.Contains(point) || this.hint.Area.Contains(point))
            {
                this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
                if (this.bar.Tap(point))
                    Game1.playSound("smallSelect");
                return;
            }

            if (this.sandbox.Active && (this.placeType != null || this.removing))
            {
                this.Helper.Input.Suppress(e.Button);
                this.TapWorld(e.Cursor.Tile);
                return;
            }

            if (!this.sandbox.Active && this.config.ShowButton && this.ButtonArea().Contains(point))
            {
                this.Helper.Input.Suppress(e.Button);
                this.OpenHome();
            }
        }
        else if (e.Button == this.config.OpenKey && e.Button != SButton.None && Context.IsPlayerFree)
        {
            if (this.sandbox.Active)
                this.OpenExit();
            else
                this.OpenHome();
        }
    }

    private void TapWorld(Vector2 tile)
    {
        GameLocation? place = this.sandbox.Place;
        if (place == null)
            return;

        if (this.removing)
        {
            Building? there = place.getBuildingAt(tile);
            if (there == null)
                return;
            place.destroyStructure(there);
            Game1.playSound("axchop");
            return;
        }

        if (this.placeType == null || !Game1.buildingData.TryGetValue(this.placeType, out var data))
            return;

        var area = new Rectangle((int)tile.X, (int)tile.Y, data.Size.X, data.Size.Y);
        bool onMap = place.isTileOnMap(new Vector2(area.X, area.Y)) && place.isTileOnMap(new Vector2(area.Right - 1, area.Bottom - 1));
        bool taken = place.buildings.Any(b => area.Intersects(new Rectangle(b.tileX.Value, b.tileY.Value, b.tilesWide.Value, b.tilesHigh.Value)));
        if (!onMap || taken)
        {
            Game1.playSound("cancel");
            Game1.showRedMessage(onMap ? "Something is already there." : "That is off the map.");
            return;
        }

        try
        {
            Building building = Building.CreateInstanceFromId(this.placeType, tile);
            building.daysOfConstructionLeft.Value = 0;
            if (place.buildStructure(building, tile, Game1.player, skipSafetyChecks: true))
                Game1.playSound("axe");
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Couldn't place the building: " + ex, LogLevel.Warn);
            Game1.showRedMessage("Couldn't place that building.");
        }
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
            () => "Button", () => "A small button on the game screen. Tap it to open your blueprints.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v,
            () => "Open key", () => "A key which opens your blueprints (or the leave screen on the practice farm). None = off.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.GhostStrength, v => this.config.GhostStrength = v,
            () => "Copy strength", () => "How solid the see-through copy looks.", min: 15, max: 100, interval: 5, formatValue: v => v + "%");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowDone, v => this.config.ShowDone = v,
            () => "Show finished pieces", () => "Also draw the pieces which are already in place, faintly.");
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
