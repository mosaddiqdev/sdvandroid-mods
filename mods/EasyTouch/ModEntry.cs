using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace EasyTouch;

public class ModEntry : Mod
{
    private const int HoldDelayMs = 400, HoldEveryMs = 90;

    /// <summary>One button on screen this frame. Hold-to-repeat only for the +/- ones.</summary>
    private record Control(string Id, string Label, Rectangle Area, Action Run, bool Repeats = false);

    private ModConfig config = new();
    private readonly DoubleTap taps = new();
    private bool chestPocket;
    private InventoryMenu? detailsOn;   // the grid we opened the details panel on
    private (InventoryMenu, int, Item)? whole;   // the chosen item the player asked to take all of
    private Hud hud = null!;

    private string? held;               // id of the +/- button being held
    private long nextRepeat;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.Forget();
        this.hud = new Hud(helper, this.Monitor, () => this.config);
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
    }

    private void Forget()
    {
        this.taps.Reset();
        this.detailsOn = null;
        this.held = null;
        this.whole = null;
        this.hud.Forget();
    }

    private static (InventoryMenu, int, Item) KeyOf(Selection chosen) => (chosen.Grid, chosen.Index, chosen.Item);

    /// <summary>How many of the chosen item the buttons act on. Starts at 1.</summary>
    private int Shown(Selection chosen) =>
        Logic.Shown(chosen.Grid.currentlyHeldStack, chosen.Item.Stack, this.whole == KeyOf(chosen));

    /// <summary>Pick an amount: from now on a tap on another slot moves this many too.</summary>
    private void Use(Selection chosen, int amount)
    {
        chosen.SetAmount(amount);
        this.whole = amount >= chosen.Item.Stack ? KeyOf(chosen) : null;
    }

    /*********
    ** What's on screen
    *********/
    private List<Control> Controls()
    {
        var controls = new List<Control>();
        Rectangle view = UiView.Rect;

        if (this.config.BarOn && Grids.Selected() is Selection chosen)
            this.AddItemBar(controls, view, chosen);

        if (this.config.QuantityButtons && Quantity.Find() is Quantity quantity)
        {
            Rectangle[] row = Logic.Row(view, 4, quantity.Area.Center.X, quantity.Area.Y - 72, width: 80, height: 64);
            int[] steps = { -5, -1, 1, 5 };
            for (int i = 0; i < steps.Length; i++)
            {
                int step = steps[i];
                controls.Add(new Control("amount" + step, step > 0 ? "+" + step : step.ToString(), row[i],
                    () => quantity.Set(Logic.Step(quantity.Amount, step, quantity.Max)), Repeats: true));
            }
        }

        return controls;
    }

    private void AddItemBar(List<Control> controls, Rectangle view, Selection chosen)
    {
        var buttons = new List<(string Id, string Label, Action Run, bool Repeats)>();
        int stack = chosen.Item.Stack;

        bool split = this.config.ShowSplit && stack > 1;
        if (split)
        {
            int shown = this.Shown(chosen);
            void Step(int by) => buttons.Add(("split" + by, by > 0 ? "+" + by : by.ToString(),
                () => this.Use(chosen, Logic.SplitStep(this.Shown(chosen), by, stack)), true));
            Step(-5);
            Step(-1);
            // tapping the number takes that many, so 1 needs no +/- first
            buttons.Add(("count", $"{shown}/{stack}", () => this.Use(chosen, shown), false));
            Step(1);
            Step(5);
            buttons.Add(("half", "Half", () => this.Use(chosen, Logic.Half(stack)), false));
            buttons.Add(("all", "All", () => this.Use(chosen, stack), false));
        }

        // Move and Drop act on the number shown; without the split buttons that's whatever the game holds
        void Take()
        {
            if (split)
                chosen.SetAmount(this.Shown(chosen));
        }
        if (this.config.ShowMove && Grids.Destination(chosen) != null)
            buttons.Add(("move", "Move", () => { Take(); Grids.Move(chosen); }, false));
        if (this.config.ShowDrop && chosen.InBag && chosen.Menu is not GeodeMenu && chosen.Item.canBeDropped())
            buttons.Add(("drop", "Drop", () => { Take(); Grids.Drop(chosen); }, false));

        bool bottom = Logic.BarAtBottom(this.config.BarPosition, chosen.SlotBounds.Center.Y, view.Height);
        Rectangle[] row = Logic.Row(view, buttons.Count, view.Width / 2, bottom ? view.Height - 80 : 8);
        for (int i = 0; i < row.Length; i++)
            controls.Add(new Control(buttons[i].Id, buttons[i].Label, row[i], buttons[i].Run, buttons[i].Repeats));
    }

    /// <summary>Where the Junimo goes, on screens with items.</summary>
    private Rectangle? ToggleArea()
    {
        if (!this.config.ShowToggleButton || Grids.Screen is not IClickableMenu screen)
            return null;

        const int size = 80;
        Rectangle view = UiView.Rect;
        bool auto = this.config.ButtonX < 0 && this.config.ButtonY < 0;
        if (auto && BesideBag(screen, view) is Rectangle spot)
            return spot;

        // else under the close button; Chest Pocket has its own button just there on chest screens
        Rectangle? close = Game1.activeClickableMenu?.upperRightCloseButton?.bounds;
        int below = this.chestPocket && Game1.activeClickableMenu is ItemGrabMenu ? 112 : 8;
        int x = this.config.ButtonX >= 0 ? view.Width * this.config.ButtonX / 100
            : close != null ? close.Value.Center.X - size / 2 : view.Width - size - 8;
        int y = this.config.ButtonY >= 0 ? view.Height * this.config.ButtonY / 100
            : close != null ? close.Value.Bottom + below : 96;
        return new Rectangle(Math.Clamp(x, 0, view.Width - size), Math.Clamp(y, 0, view.Height - size), size, size);
    }

    /// <summary>A free spot in the game's own column of buttons beside the bag (sort, trash), covering none of them.</summary>
    private static Rectangle? BesideBag(IClickableMenu screen, Rectangle view)
    {
        InventoryMenu? bag = null;
        foreach (InventoryMenu grid in Grids.Of(screen))
        {
            bag = grid;   // the first grid is always the bag
            break;
        }
        ClickableComponent? anchor = bag?.showOrganizeButton == true ? bag.organizeButton : null;
        anchor ??= bag?.trashCan;
        if (bag == null || anchor == null || bag.inventory.Count == 0)
            return null;

        var taken = new List<Rectangle>();
        void Add(ClickableComponent? button)
        {
            if (button != null)
                taken.Add(button.bounds);
        }
        foreach (InventoryMenu grid in Grids.Of(screen))
        {
            if (grid.showOrganizeButton)
                Add(grid.organizeButton);
            Add(grid.trashCan);
            foreach (ClickableComponent slot in grid.inventory)
                Add(slot);
        }
        if (screen is ItemGrabMenu chest)
        {
            Add(chest.organizeButton);
            Add(chest.fillStacksButton);
            Add(chest.colorPickerToggleButton);
            Add(chest.specialButton);
            Add(chest.junimoNoteIcon);
        }
        if (screen is MenuWithInventory holder)
            Add(holder.trashCan);
        Add(Game1.activeClickableMenu?.upperRightCloseButton);

        int top = Math.Max(0, bag.inventory[0].bounds.Y - 16);
        return Logic.ColumnSpot(anchor.bounds.Center.X, top, view.Height - 4, taken) is Rectangle spot
            && spot.X >= 0 && spot.Right <= view.Width ? spot : null;
    }

    /*********
    ** Events
    *********/
    private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (this.ToggleArea() is Rectangle toggle)
            Ui.Junimo(e.SpriteBatch, toggle, !this.config.ToggledOff);
        foreach (Control control in this.Controls())
            Ui.Button(e.SpriteBatch, control.Area, control.Label);
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        this.RepeatHeld();

        // leave the panel to the game while a finger is down, or its long press (pick part of a stack) can't start
        if (this.FingerDown)
            return;

        // the game clears its details panel when the finger lifts, so put it back while the item stays chosen
        Selection? selected = Grids.Selected();
        if (this.whole != null && (selected == null || KeyOf(selected) != this.whole))
            this.whole = null;   // choosing it again starts at 1

        Selection? chosen = this.config.InfoOn ? selected : null;
        if (chosen != null)
        {
            Grids.ShowDetails(chosen);
            this.detailsOn = chosen.Grid;
        }
        else if (this.detailsOn != null)
        {
            this.detailsOn.showItemInfo = false;
            this.detailsOn = null;
        }
    }

    private bool FingerDown => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft);

    private void RepeatHeld()
    {
        if (this.held == null)
            return;
        if (!this.FingerDown)
        {
            this.held = null;
            return;
        }
        if (Environment.TickCount64 < this.nextRepeat)
            return;

        this.nextRepeat = Environment.TickCount64 + HoldEveryMs;
        this.Controls().Find(p => p.Id == this.held)?.Run();
    }

    // high priority, so a tap on our buttons doesn't also reach what's under them
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || e.Button != SButton.MouseLeft || Game1.activeClickableMenu == null)
            return;

        Vector2 p = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        Point tap = new((int)p.X, (int)p.Y);

        if (this.ToggleArea() is Rectangle toggle && toggle.Contains(tap))
        {
            this.Helper.Input.Suppress(e.Button);
            this.config.ToggledOff = !this.config.ToggledOff;
            this.Helper.WriteConfig(this.config);
            Game1.playSound("junimoMeep1");
            return;
        }

        foreach (Control control in this.Controls())
        {
            if (!control.Area.Contains(tap))
                continue;

            this.Helper.Input.Suppress(e.Button);
            this.taps.Reset();
            Game1.playSound("smallSelect");
            control.Run();
            this.held = control.Repeats ? control.Id : null;
            this.nextRepeat = Environment.TickCount64 + HoldDelayMs;
            return;
        }

        // a new press on the screen itself: take our panel away so the game starts fresh
        if (this.detailsOn != null)
        {
            this.detailsOn.showItemInfo = false;
            this.detailsOn = null;
        }

        this.CheckDoubleTap(e.Button, tap);
    }

    private void CheckDoubleTap(SButton button, Point tap)
    {
        if (!this.config.DoubleTapMove || Grids.Screen is not IClickableMenu screen || screen is InventoryPage
            || Grids.SlotAt(screen, tap) is not (InventoryMenu grid, int index))
        {
            this.taps.Reset();
            return;
        }

        if (!this.taps.Tap(grid, index, Environment.TickCount64, this.config.DoubleTapMs))
            return;

        // the first tap chose the item; if the game did something else with it, leave the second tap alone
        if (Grids.Selected() is Selection chosen && ReferenceEquals(chosen.Grid, grid) && chosen.Index == index
            && Grids.Destination(chosen) != null)
        {
            this.Helper.Input.Suppress(button);
            Grids.Move(chosen);
        }
    }

    /*********
    ** Settings
    *********/
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.chestPocket = this.Helper.ModRegistry.IsLoaded("You.ChestPocket");

        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));

        void Bool(string name, Func<bool> get, Action<bool> set, string? tip = null) =>
            gmcm.AddBoolOption(this.ModManifest, get, set, () => name, tip == null ? null : () => tip);
        void Choice(string name, Func<string> get, Action<string> set, string[] values, string? tip = null) =>
            gmcm.AddTextOption(this.ModManifest, get, set, () => name, tip == null ? null : () => tip, values);
        void Number(string name, Func<int> get, Action<int> set, int min, int max, int step, string? tip = null) =>
            gmcm.AddNumberOption(this.ModManifest, get, set, () => name, tip == null ? null : () => tip, min, max, step);

        gmcm.AddSectionTitle(this.ModManifest, () => "When you tap an item");
        Bool("Show details", () => this.config.ShowInfo, v => this.config.ShowInfo = v);
        Bool("Split buttons", () => this.config.ShowSplit, v => this.config.ShowSplit = v);
        Bool("Move button", () => this.config.ShowMove, v => this.config.ShowMove = v);
        Bool("Drop button", () => this.config.ShowDrop, v => this.config.ShowDrop = v);
        Choice("Buttons position", () => this.config.BarPosition, v => this.config.BarPosition = v, new[] { "Auto", "Top", "Bottom" },
            "Auto keeps them away from the item you tapped.");

        gmcm.AddSectionTitle(this.ModManifest, () => "Junimo button");
        Bool("Show it", () => this.config.ShowToggleButton, v => this.config.ShowToggleButton = v);
        Choice("It hides", () => this.config.ToggleHides, v => this.config.ToggleHides = v, new[] { "Both", "Details", "Split" },
            "Split means the whole row of buttons.");
        Number("Left to right", () => this.config.ButtonX, v => this.config.ButtonX = v, -1, 100, 1, "-1 for both puts it beside your bag, by the sort button.");
        Number("Top to bottom", () => this.config.ButtonY, v => this.config.ButtonY = v, -1, 100, 1, "-1 for both puts it beside your bag, by the sort button.");

        gmcm.AddSectionTitle(this.ModManifest, () => "Other");
        Bool("Double tap moves items", () => this.config.DoubleTapMove, v => this.config.DoubleTapMove = v,
            "In chests, the shipping bin and geode breaking.");
        Number("Double tap time (ms)", () => this.config.DoubleTapMs, v => this.config.DoubleTapMs = v, 200, 800, 50);
        Bool("+/- amount buttons", () => this.config.QuantityButtons, v => this.config.QuantityButtons = v, "For buying, selling and crafting.");

        gmcm.AddSectionTitle(this.ModManifest, () => "While playing");
        Bool("Menu pages button", () => this.config.TabsButton, v => this.config.TabsButton = v, "Opens a menu page directly.");
        Bool("Zoom buttons", () => this.config.ZoomButtons, v => this.config.ZoomButtons = v);
        Bool("Screenshot button", () => this.config.ScreenshotButton, v => this.config.ScreenshotButton = v,
            "Saves a picture of the whole map you are in.");
        Number("Screenshot size (%)", () => this.config.ScreenshotSize, v => this.config.ScreenshotSize = v, 25, 100, 25);
        Number("Button size", () => this.config.HudButtonSize, v => this.config.HudButtonSize = v, 48, 96, 4);
        Number("Buttons left to right", () => this.config.HudX, v => this.config.HudX = v, -1, 100, 1, "-1 puts them beside the menu button.");
        Number("Buttons top to bottom", () => this.config.HudY, v => this.config.HudY = v, -1, 100, 1, "-1 puts them beside the menu button.");
        Bool("12 slot toolbar", () => this.config.TwelveSlotToolbar, v => this.config.TwelveSlotToolbar = v,
            "Makes toolbar slots smaller until 12 fit.");
        Bool("PC style date box", () => this.config.PcDateBox, v => this.config.PcDateBox = v);
    }
}
