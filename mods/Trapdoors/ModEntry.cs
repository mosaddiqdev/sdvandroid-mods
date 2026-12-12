using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace Trapdoors;

/// <summary>Trapdoors you step on to travel. This version: the editor, the saved spots and the travel menu.</summary>
public class ModEntry : Mod
{
    private const string SpotsFile = "spots.json";
    private const int BaseSize = 80;

    private ModConfig config = new();
    private List<Spot> spots = new();
    private Texture2D? sheet;

    private readonly Dictionary<Spot, (GameLocation Where, TrapdoorSprite Sprite)> sprites = new();
    private TrapdoorSprite? ghost;
    private GameLocation? ghostWhere;

    private bool editing, armed = true, menuOpen;
    private string toast = "";
    private int toastTicks;
    private Rectangle button, place, remove, copy, done;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.spots = helper.Data.ReadJsonFile<List<Spot>>(SpotsFile) ?? new List<Spot>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.ClearSprites();
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private Texture2D Sheet => this.sheet ??= this.LoadSheet();

    /// <summary>
    /// Read the picture from the mod folder. It is kept as plain colour values (already premultiplied, as the game draws),
    /// because the game's own picture reader isn't available to mods on the phone.
    /// </summary>
    private Texture2D LoadSheet()
    {
        byte[] raw = File.ReadAllBytes(Path.Combine(this.Helper.DirectoryPath, "trapdoor.rgba"));
        int width = TrapdoorSprite.FrameWidth * 16, height = TrapdoorSprite.FrameHeight;
        var pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
    }

    private bool Allowed(string location) =>
        this.config.AllowedPlaces.Split(',').Select(p => p.Trim()).Any(p => p.Equals(location, StringComparison.OrdinalIgnoreCase));

    private void SaveSpots() => this.Helper.Data.WriteJsonFile(SpotsFile, this.spots);

    private void Say(string text)
    {
        this.toast = text;
        this.toastTicks = 240;
    }

    /*********
    ** Sprites
    *********/
    private void ClearSprites()
    {
        foreach (var (where, sprite) in this.sprites.Values)
            where.TemporarySprites.Remove(sprite);
        this.sprites.Clear();
        if (this.ghost != null && this.ghostWhere != null)
            this.ghostWhere.TemporarySprites.Remove(this.ghost);
        this.ghost = null;
        this.ghostWhere = null;
    }

    private void SyncSprites()
    {
        GameLocation here = Game1.currentLocation;

        // forget the ones whose spot is gone, and the ones left behind in another place
        foreach (Spot spot in this.sprites.Keys.ToList())
        {
            var (where, sprite) = this.sprites[spot];
            if (!this.spots.Contains(spot) || where != here)
            {
                where.TemporarySprites.Remove(sprite);
                this.sprites.Remove(spot);
            }
        }

        Point player = Game1.player.TilePoint;
        foreach (Spot spot in this.spots)
        {
            if (!spot.Location.Equals(here.Name, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!this.sprites.TryGetValue(spot, out var entry))
            {
                var sprite = new TrapdoorSprite(this.Sheet, new Point(spot.X, spot.Y));
                here.TemporarySprites.Add(sprite);
                this.sprites[spot] = entry = (here, sprite);
            }
            else if (!here.TemporarySprites.Contains(entry.Sprite))
                here.TemporarySprites.Add(entry.Sprite);   // the game clears the list at times

            entry.Sprite.Tile = new Point(spot.X, spot.Y);
            int dx = Math.Abs(player.X - spot.X), dy = Math.Abs(player.Y - spot.Y);
            entry.Sprite.Set(this.menuOpen && dx == 0 && dy == 0 ? DoorState.Hold
                : dx == 0 && dy == 0 ? DoorState.Open
                : dx <= 3 && dy <= 3 ? DoorState.Alert
                : DoorState.Idle);
            entry.Sprite.Step();
        }

        // while editing, a see-through trapdoor shows where "Place here" would put one
        if (this.editing)
        {
            if (this.ghost == null || this.ghostWhere != here)
            {
                if (this.ghost != null)
                    this.ghostWhere?.TemporarySprites.Remove(this.ghost);
                this.ghost = new TrapdoorSprite(this.Sheet, player) { Fade = 0.55f };
                this.ghostWhere = here;
                here.TemporarySprites.Add(this.ghost);
            }
            else if (!here.TemporarySprites.Contains(this.ghost))
                here.TemporarySprites.Add(this.ghost);
            this.ghost.Tile = player;
            this.ghost.Step();
        }
        else if (this.ghost != null)
        {
            this.ghostWhere?.TemporarySprites.Remove(this.ghost);
            this.ghost = null;
            this.ghostWhere = null;
        }
    }

    /*********
    ** Stepping on a trapdoor
    *********/
    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (this.toastTicks > 0)
            this.toastTicks--;
        if (!Context.IsWorldReady)
            return;

        this.SyncSprites();

        Spot? under = this.SpotUnderPlayer();
        if (under == null)
        {
            this.armed = true;   // you stepped off, so the next time counts
            return;
        }
        if (!this.armed || this.editing || this.menuOpen || !Context.IsPlayerFree || Scene.Busy)
            return;

        this.armed = false;
        List<Spot> others = this.spots.Where(s => s != under).ToList();
        if (others.Count == 0)
        {
            this.Say("This is the only trapdoor so far. Put another one somewhere.");
            Game1.addHUDMessage(new HUDMessage(this.toast, 2));
            return;
        }

        this.menuOpen = true;
        Game1.playSound("trashcanlid");
        Game1.activeClickableMenu = new TravelMenu(others, this.Travel, () => this.menuOpen = false,
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft));
    }

    private Spot? SpotUnderPlayer()
    {
        GameLocation here = Game1.currentLocation;
        Point tile = Game1.player.TilePoint;
        return this.spots.FirstOrDefault(s => s.X == tile.X && s.Y == tile.Y && s.Location.Equals(here.Name, StringComparison.OrdinalIgnoreCase));
    }

    private void Travel(Spot target)
    {
        this.menuOpen = false;
        this.armed = false;   // you land on a trapdoor; step off it before it opens again
        Game1.playSound("stairsdown");
        Game1.warpFarmer(target.Location, target.X, target.Y, 2);
    }

    /*********
    ** The Edit button and the editor
    *********/
    private Rectangle ButtonArea()
    {
        Rectangle view = UiView.Rect;
        int size = BaseSize * Math.Clamp(this.config.ButtonSize, 60, 180) / 100;
        int x = Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - size);
        int y = Math.Clamp(view.Height * this.config.ButtonY / 100, 0, Math.Max(0, view.Height - size));
        return new Rectangle(x, y, size, size);
    }

    private void LayoutToolbar()
    {
        Rectangle view = UiView.Rect;
        const int gap = 12, height = 68;
        int width = Math.Clamp((view.Width - 48 - gap * 3) / 4, 120, 240);
        int total = width * 4 + gap * 3;
        int x = view.Width / 2 - total / 2, y = view.Height - height - 20;
        this.place = new Rectangle(x, y, width, height);
        this.remove = new Rectangle(x + (width + gap), y, width, height);
        this.copy = new Rectangle(x + (width + gap) * 2, y, width, height);
        this.done = new Rectangle(x + (width + gap) * 3, y, width, height);
    }

    private bool InEditor(Point at) =>
        this.editing && (this.place.Contains(at) || this.remove.Contains(at) || this.copy.Contains(at) || this.done.Contains(at));

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || Scene.HudHidden)
            return;
        SpriteBatch b = e.SpriteBatch;

        if (this.config.ShowEditButton && Game1.activeClickableMenu == null && !Scene.Busy)
        {
            this.button = this.ButtonArea();
            DrawButton(b, this.button, this.editing, Math.Clamp(this.config.ButtonOpacity, 20, 100) / 100f);
        }

        if (!this.editing || Game1.activeClickableMenu != null)
            return;

        // the border: green where trapdoors are allowed, red where they are not
        Rectangle view = UiView.Rect;
        bool allowed = this.Allowed(Game1.currentLocation.Name);
        Color edge = (allowed ? new Color(60, 200, 110) : new Color(220, 70, 60)) * (0.75f + 0.25f * (float)Math.Sin(Game1.currentGameTime.TotalGameTime.TotalSeconds * 3));
        const int t = 8;
        Ui.Fill(b, new Rectangle(0, 0, view.Width, t), edge);
        Ui.Fill(b, new Rectangle(0, view.Height - t, view.Width, t), edge);
        Ui.Fill(b, new Rectangle(0, 0, t, view.Height), edge);
        Ui.Fill(b, new Rectangle(view.Width - t, 0, t, view.Height), edge);

        Point tile = Game1.player.TilePoint;
        Spot? mine = this.spots.FirstOrDefault(s => s.Location.Equals(Game1.currentLocation.Name, StringComparison.OrdinalIgnoreCase));
        string info = $"{Game1.currentLocation.Name}  tile {tile.X},{tile.Y}  -  "
            + (allowed ? (mine == null ? "no trapdoor here yet" : $"trapdoor at {mine.X},{mine.Y}") : "not allowed here")
            + $"  -  {this.spots.Count} saved";
        int w = Math.Min(view.Width - 40, Ui.TextWidth(info, 1.1f) + 40);
        var strip = new Rectangle(view.Width / 2 - w / 2, 18, w, 52);
        Ui.Card(b, strip, Theme.Surface);
        Ui.Text(b, new Rectangle(strip.X + 12, strip.Y, strip.Width - 24, strip.Height), info, Theme.Text, bold: true, center: true, scale: 1.1f);

        this.LayoutToolbar();
        Ui.Button(b, this.place, "Place here", primary: true);
        Ui.Button(b, this.remove, "Remove");
        Ui.Button(b, this.copy, "Copy all");
        Ui.Button(b, this.done, "Done");

        if (this.toastTicks > 0 && this.toast.Length > 0)
        {
            int tw = Math.Min(view.Width - 40, Ui.TextWidth(this.toast, 1.1f) + 48);
            var box = new Rectangle(view.Width / 2 - tw / 2, this.place.Y - 76, tw, 56);
            Ui.Card(b, box, Theme.Selected, Theme.Accent);
            Ui.Text(b, new Rectangle(box.X + 12, box.Y, box.Width - 24, box.Height), this.toast, Theme.Text, bold: true, center: true, scale: 1.1f);
        }
    }

    /// <summary>The Edit button: the game's HUD button shape with a little round hatch on it.</summary>
    private static void DrawButton(SpriteBatch b, Rectangle r, bool on, float opacity)
    {
        Ui.Card(b, r, on ? Theme.Selected : Theme.Raised, on ? Theme.Gold : Theme.SlotEdge);
        int u = Math.Max(2, r.Width / 16);
        int cx = r.Center.X, cy = r.Center.Y;
        void Box(int x, int y, int w, int h, Color c) => b.Draw(Game1.staminaRect, new Rectangle(x, y, w, h), c * opacity);
        // a round hatch: a dark disc, an aqua ring, two plates and a bright seam
        Box(cx - 4 * u, cy - 6 * u, 8 * u, 12 * u, new Color(20, 22, 34));
        Box(cx - 6 * u, cy - 4 * u, 12 * u, 8 * u, new Color(20, 22, 34));
        Box(cx - 3 * u, cy - 5 * u, 6 * u, 10 * u, new Color(74, 82, 106));
        Box(cx - 5 * u, cy - 3 * u, 10 * u, 6 * u, new Color(74, 82, 106));
        Box(cx - u / 2 - 1, cy - 5 * u, Math.Max(2, u), 10 * u, new Color(92, 214, 214));
        Box(cx - u, cy - u, u * 2, u * 2, new Color(250, 255, 250));
    }

    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || e.Button != SButton.MouseLeft || Game1.activeClickableMenu != null || Scene.Busy)
            return;
        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);   // everything here is drawn at UI scale
        var point = new Point((int)at.X, (int)at.Y);

        if (this.config.ShowEditButton && this.ButtonArea().Contains(point))
        {
            this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
            this.editing = !this.editing;
            Game1.playSound(this.editing ? "bigSelect" : "bigDeSelect");
            if (this.editing)
                this.Say("Edit mode. Walk to a spot, then tap Place here.");
            return;
        }
        if (!this.InEditor(point))
            return;

        this.Helper.Input.Suppress(e.Button);
        if (this.place.Contains(point))
            this.PlaceHere();
        else if (this.remove.Contains(point))
            this.RemoveHere();
        else if (this.copy.Contains(point))
            this.CopyAll();
        else
        {
            this.editing = false;
            Game1.playSound("bigDeSelect");
        }
    }

    private void PlaceHere()
    {
        GameLocation here = Game1.currentLocation;
        if (!this.Allowed(here.Name))
        {
            Game1.playSound("cancel");
            this.Say($"Not allowed in {here.Name}. Add it to Allowed places in the mod menu.");
            return;
        }

        Point tile = Game1.player.TilePoint;
        Spot? old = this.spots.FirstOrDefault(s => s.Location.Equals(here.Name, StringComparison.OrdinalIgnoreCase));
        if (old != null)
        {
            old.X = tile.X;
            old.Y = tile.Y;
        }
        else
            this.spots.Add(new Spot { Location = here.Name, X = tile.X, Y = tile.Y });
        this.SaveSpots();
        this.armed = false;
        Game1.playSound("axchop");
        this.Say($"{(old != null ? "Moved" : "Placed")}: {here.Name} {tile.X},{tile.Y}");
    }

    private void RemoveHere()
    {
        GameLocation here = Game1.currentLocation;
        int gone = this.spots.RemoveAll(s => s.Location.Equals(here.Name, StringComparison.OrdinalIgnoreCase));
        if (gone == 0)
        {
            Game1.playSound("cancel");
            this.Say("There is no trapdoor in this place.");
            return;
        }
        this.SaveSpots();
        Game1.playSound("trashcan");
        this.Say($"Removed the trapdoor in {here.Name}.");
    }

    private void CopyAll()
    {
        if (this.spots.Count == 0)
        {
            Game1.playSound("cancel");
            this.Say("Nothing to copy yet.");
            return;
        }

        string text = string.Join("\n", this.spots.Select(s => $"{s.Location}: {s.X}, {s.Y}"));
        this.Monitor.Log("Trapdoor spots:\n" + text, LogLevel.Info);
        bool copied = false;
        try
        {
            DesktopClipboard.SetText(text);
            copied = true;
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Could not use the clipboard: " + ex.Message, LogLevel.Debug);
        }
        Game1.playSound("coin");
        this.Say(copied ? $"Copied {this.spots.Count} spots. Paste them to me." : $"Clipboard failed. See the log or {SpotsFile}.");
    }

    /*********
    ** Mod menu
    *********/
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowEditButton, v => this.config.ShowEditButton = v,
            () => "Edit button", () => "A small hatch button on the game screen. Tap it to edit trapdoors: a green or red border shows, and you can place one where you stand.");
        gmcm.AddTextOption(this.ModManifest, () => this.config.AllowedPlaces, v => this.config.AllowedPlaces = v,
            () => "Allowed places", () => "Where a trapdoor may be placed, as the game names them, with commas. Example: Farm, Town, Beach");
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
