using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Menus;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace ChestPocket;

public class ModConfig
{
    public SButton OpenKey { get; set; } = SButton.P;
    public bool ShowScreenButton { get; set; }          // chest icon on the game screen, off unless wanted
    public int ButtonX { get; set; } = 36;              // percent of screen width
    public int ButtonY { get; set; } = 2;               // percent of screen height
    public int ConfigVersion { get; set; }
    public SButton DepositKey { get; set; } = SButton.Q;
    public string DepositReach { get; set; } = Deposit.ReachHere;
    public bool DepositAnyQuality { get; set; } = true;
    public bool DepositKeepToolbar { get; set; }
}

public class ModEntry : Mod
{
    private const int CurrentConfigVersion = 2;
    private const int ScreenButtonSize = 80;

    private ModConfig config = new();
    private BrowserState state = new();
    private object? lastUsed;
    private Action? afterClose;
    private Item? icon;
    private int heldInterval = -1;   // -1 = not holding the clock
    private int heldTime;
    private bool reportedClock;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        if (this.config.ConfigVersion < CurrentConfigVersion)
        {
            // 1.1 saved B as its default; move to the new default, but keep any other choice
            if (this.config.OpenKey == SButton.B)
                this.config.OpenKey = SButton.P;
            this.config.ConfigVersion = CurrentConfigVersion;
            helper.WriteConfig(this.config);
        }

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            this.state = new BrowserState();
            this.lastUsed = null;
            this.afterClose = null;
        };
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
    }

    /*********
    ** What's open
    *********/
    /// <summary>The storage whose screen is open (opened by this mod or by walking up to it), or null.</summary>
    private static object? OpenStorage => Game1.activeClickableMenu switch
    {
        BinMenu => BinMenu.Key,
        ItemGrabMenu { context: Chest chest } => chest,
        ItemGrabMenu { context: StorageFurniture furniture } => furniture,
        ItemGrabMenu { context: JunimoHut hut } => hut.GetOutputChest(),
        ItemGrabMenu { context: SObject { heldObject.Value: Chest held } } => held,
        ItemGrabMenu { shippingBin: true } => BinMenu.Key,
        ShopMenu { source: StorageFurniture furniture } => furniture,
        ShopMenu { ShopId: "Dresser" } shop => shop,
        _ => null
    };

    private static Rectangle? CloseButton => Game1.activeClickableMenu is BinMenu bin
        ? bin.CloseArea
        : Game1.activeClickableMenu?.upperRightCloseButton?.bounds;

    /// <summary>The chest list button sits just below the screen's close button.</summary>
    private static Rectangle ListButtonArea()
    {
        Rectangle view = UiView.Rect;
        Rectangle? close = CloseButton;
        int size = Math.Clamp(close?.Height ?? 80, 64, 96);
        int x = close != null ? close.Value.X + (close.Value.Width - size) / 2 : view.Width - size - 8;
        int y = close != null ? close.Value.Bottom + 8 : 96;
        return new Rectangle(Math.Clamp(x, 0, view.Width - size), Math.Clamp(y, 0, view.Height - size), size, size);
    }

    private Rectangle ScreenButtonArea()
    {
        Rectangle view = UiView.Rect;
        int x = Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - ScreenButtonSize);
        int y = Math.Clamp(view.Height * this.config.ButtonY / 100, 0, view.Height - ScreenButtonSize);
        return new Rectangle(x, y, ScreenButtonSize, ScreenButtonSize);
    }

    private bool ScreenButtonVisible => this.config.ShowScreenButton && Context.IsPlayerFree && Game1.activeClickableMenu == null && !Scene.Busy;

    /*********
    ** Drawing
    *********/
    private void DrawChestButton(Microsoft.Xna.Framework.Graphics.SpriteBatch b, Rectangle area)
    {
        if (Game1.activeClickableMenu is BinMenu)
            Ui.Card(b, area, Theme.Raised);   // matches our own screen
        else
            Ui.GameBox(b, area);
        this.icon ??= ItemRegistry.Create("(BC)130");   // the game's chest
        int inner = area.Width - 16;
        Ui.Item(b, this.icon, area.X + 8, area.Y + 8, inner);
    }

    private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        if (OpenStorage != null)
            this.DrawChestButton(e.SpriteBatch, ListButtonArea());
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (this.ScreenButtonVisible)
            this.DrawChestButton(e.SpriteBatch, this.ScreenButtonArea());
    }

    /*********
    ** Input
    *********/
    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        this.HoldClock();

        object? open = OpenStorage;
        if (open != null)
            this.lastUsed = open;   // however it was opened
        else if (this.afterClose != null)
        {
            this.afterClose();
            this.afterClose = null;
        }
    }

    /// <summary>
    /// Keep time still while the chest list or a storage screen is open in single player. The game should already do this;
    /// this is a second lock, and it writes to the SMAPI log if anything moved the clock anyway.
    /// </summary>
    private void HoldClock()
    {
        bool open = Context.IsWorldReady && (Game1.activeClickableMenu is BrowserMenu || OpenStorage != null);
        if (!open || Game1.IsMultiplayer)   // co-op time is shared, so leave it alone
        {
            this.heldInterval = -1;
            return;
        }

        if (this.heldInterval < 0)
        {
            // keep some room below the next 10-minute step
            this.heldInterval = Math.Min(Game1.gameTimeInterval, 5000);
            this.reportedClock = false;
        }
        else if (!this.reportedClock && (Game1.gameTimeInterval != this.heldInterval || Game1.timeOfDay != this.heldTime))
        {
            this.reportedClock = true;
            this.Monitor.Log(
                $"The clock moved while {Game1.activeClickableMenu?.GetType().Name} was open ({this.heldTime} -> {Game1.timeOfDay}, "
                + $"step {this.heldInterval} -> {Game1.gameTimeInterval}, game says time should pass: {Game1.shouldTimePass()}, "
                + $"viewing location: {Game1.player.viewingLocation.Value ?? "none"}). Holding it.",
                LogLevel.Warn);
        }

        Game1.gameTimeInterval = this.heldInterval;
        this.heldTime = Game1.timeOfDay;
    }

    // high priority, so the key is claimed before the game and most mods act on it
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (e.Button == SButton.MouseLeft)
            this.OnTap(e);
        else if (e.Button == this.config.OpenKey)
            this.OnOpenKey(e.Button);
        else if (e.Button == this.config.DepositKey && e.Button != SButton.None)
            this.OnDepositKey(e.Button);
    }

    private void OnDepositKey(SButton button)
    {
        IClickableMenu? menu = Game1.activeClickableMenu;
        // from normal play, or from the bag screen (closed first, so it doesn't show old slots)
        bool bag = menu is GameMenu gameMenu && gameMenu.GetCurrentPage() is InventoryPage page && page.readyToClose();
        bool playing = menu == null && Context.IsPlayerFree && !Game1.player.UsingTool && !Game1.player.isEating;
        if ((!bag && !playing) || Scene.Busy)
            return;

        this.Helper.Input.Suppress(button);
        if (bag)
            menu!.exitThisMenu(false);
        Deposit.Run(this.config, this.Monitor);
    }

    private void OnTap(ButtonPressedEventArgs e)
    {
        bool onChestScreen = OpenStorage != null;
        if (!onChestScreen && !this.ScreenButtonVisible)
            return;

        // the buttons are drawn at UI scale, so convert the tap to match
        Vector2 p = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        Rectangle area = onChestScreen ? ListButtonArea() : this.ScreenButtonArea();
        if (!area.Contains((int)p.X, (int)p.Y))
            return;

        IClickableMenu? menu = Game1.activeClickableMenu;
        if (menu != null && !menu.readyToClose())
            return;

        this.Helper.Input.Suppress(e.Button);   // don't also move an item, walk or use a tool
        Game1.playSound("bigSelect");
        menu?.exitThisMenu(false);
        this.OpenList();
    }

    private void OnOpenKey(SButton button)
    {
        IClickableMenu? menu = Game1.activeClickableMenu;
        if (menu is BrowserMenu || OpenStorage != null)
        {
            // the same key closes it again
            this.Helper.Input.Suppress(button);
            if (menu!.readyToClose())
                menu.exitThisMenu();
        }
        else if (menu == null && Context.IsPlayerFree && !Scene.Busy && !Game1.player.UsingTool && !Game1.player.isEating)
        {
            this.Helper.Input.Suppress(button);
            this.OpenDefaultChest();
        }
        else if (menu is GameMenu gameMenu && gameMenu.GetCurrentPage() is InventoryPage page && page.readyToClose())
        {
            this.Helper.Input.Suppress(button);
            menu.exitThisMenu(false);
            this.OpenDefaultChest();
        }
    }

    /*********
    ** Opening
    *********/
    /// <summary>Open the last storage used, else a chest nearby, else any chest.</summary>
    private void OpenDefaultChest()
    {
        var entries = ChestIndex.Find().Where(p => !p.Hidden).ToList();
        ChestEntry? entry = entries.FirstOrDefault(p => p.Key == this.lastUsed)
            ?? entries.FirstOrDefault(p => p.IsChest && p.Location == Game1.currentLocation)
            ?? entries.FirstOrDefault(p => p.IsChest)
            ?? entries.FirstOrDefault();

        if (entry == null)
            Game1.showRedMessage("Nothing to open yet.");
        else
            this.Open(entry);
    }

    private void OpenList()
    {
        Game1.activeClickableMenu = new BrowserMenu(this.state, this.Open, () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft));
    }

    private void Open(ChestEntry entry)
    {
        if (entry.InUse())
        {
            Game1.showRedMessage("Another player is using that.");
            return;
        }

        this.afterClose?.Invoke();   // finish with the previous one first
        Game1.playSound("openChest");
        entry.Show();
        this.lastUsed = entry.Key;
        this.afterClose = entry.AfterClose;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        // optional: only if Generic Mod Config Menu is installed
        var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (menu == null)
            return;

        menu.Register(this.ModManifest,
            reset: () => this.config = new ModConfig { ConfigVersion = CurrentConfigVersion },
            save: () => this.Helper.WriteConfig(this.config));
        menu.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v, () => "Open chest key");
        menu.AddKeybind(this.ModManifest, () => this.config.DepositKey, v => this.config.DepositKey = v, () => "Quick deposit key");
        menu.AddTextOption(this.ModManifest, () => this.config.DepositReach, v => this.config.DepositReach = v, () => "Quick deposit into chests",
            allowedValues: new[] { Deposit.ReachHere, Deposit.ReachEverywhere });
        menu.AddBoolOption(this.ModManifest, () => this.config.DepositAnyQuality, v => this.config.DepositAnyQuality = v, () => "Deposit any quality together",
            () => "Gold parsnips may go to the chest with normal parsnips.");
        menu.AddBoolOption(this.ModManifest, () => this.config.DepositKeepToolbar, v => this.config.DepositKeepToolbar = v, () => "Never deposit the first row",
            () => "Keeps your toolbar items (first 12 slots).");
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowScreenButton, v => this.config.ShowScreenButton = v, () => "Chest icon on game screen");
        menu.AddNumberOption(this.ModManifest, () => this.config.ButtonX, v => this.config.ButtonX = v, () => "Icon left-right (%)", min: 0, max: 100);
        menu.AddNumberOption(this.ModManifest, () => this.config.ButtonY, v => this.config.ButtonY = v, () => "Icon up-down (%)", min: 0, max: 100);
    }
}
