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

internal static class OpenAs
{
    public const string List = "List of chests";
    public const string LastChest = "Last chest used";
}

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
    public bool DepositKeepHeld { get; set; }
    public string ButtonOpens { get; set; } = OpenAs.List;     // what the storage button opens
    public string KeyOpens { get; set; } = OpenAs.LastChest;   // what the open key opens
    public string PaintedLook { get; set; } = "Tinted row";   // Tinted row, Coloured edge or Plain
    public bool LastChestFirst { get; set; }            // the list puts the chest used last on top; off keeps the list steady
    public bool CraftFromChests { get; set; } = true;
    public bool ReplantAfterPicking { get; set; } = true;
    public string CraftReach { get; set; } = Deposit.ReachHere;
    public bool ShowDepositButton { get; set; } = true; // the Junimo on the game screen
    public bool ShowCraftButton { get; set; }           // the workbench on the game screen, off unless wanted
    public int CraftButtonX { get; set; } = 54;         // percent of screen
    public int CraftButtonY { get; set; } = 2;
    public int CraftButtonSize { get; set; } = 100;
    public int CraftButtonOpacity { get; set; } = 100;
    public int DepositButtonX { get; set; } = 45;       // percent of screen
    public int DepositButtonY { get; set; } = 2;
    public int ListButtonX { get; set; } = -1;          // the button on chest screens; -1 = below the close button
    public int ListButtonY { get; set; } = -1;
    public int ButtonSize { get; set; } = 100;          // percent, for the storage button on the game screen
    public int ButtonOpacity { get; set; } = 100;
    public int DepositButtonSize { get; set; } = 100;
    public int DepositButtonOpacity { get; set; } = 100;
    public int ListButtonSize { get; set; } = 100;
    public int ListButtonOpacity { get; set; } = 100;
    public string LockedLook { get; set; } = "Padlock";   // Padlock, Border, Border and padlock or Dim and padlock
    public bool ShowLockButton { get; set; } = true;     // the padlock on bag and chest screens
    public int LockButtonX { get; set; } = -1;           // -1 = below the close button
    public int LockButtonY { get; set; } = -1;
}

public class ModEntry : Mod
{
    private const int CurrentConfigVersion = 2;
    private const int ScreenButtonSize = 80;

    private ModConfig config = new();
    private BrowserState state = new();
    private object? lastUsed;
    private Action? afterClose;
    private int heldInterval = -1;   // -1 = not holding the clock
    private int heldTime;
    private bool reportedClock;
    private Rectangle editArea;      // the "Edit" button inside Generic Mod Config Menu
    private int editDrawnAt = -10;   // the last tick it was on screen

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

        CraftSpeed.Apply(this.ModManifest.UniqueID, this.Monitor);
        SavedLayout.Restore(this.config, helper, this.Monitor);   // buttons stay where they were, even after the mod is replaced
        ToolbarInEditor.Apply(this.ModManifest.UniqueID, this.Monitor);
        Locks.Apply(this.ModManifest.UniqueID, this.Monitor);
        helper.Events.GameLoop.SaveLoaded += (_, _) => Locks.Load(helper);
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            Locks.Clear();
            this.state = new BrowserState();
            this.lastUsed = null;
            this.afterClose = null;
        };
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Display.MenuChanged += (_, _) => Locks.Mode = false;
        helper.Events.Display.MenuChanged += (_, e) => CraftFromChests.OnMenuChanged(e.NewMenu, this.config, this.Monitor);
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
    private Rectangle ListButtonArea()
    {
        Rectangle view = UiView.Rect;
        Rectangle? close = CloseButton;
        int size = Math.Clamp(close?.Height ?? 80, 64, 96) * Math.Clamp(this.config.ListButtonSize, 60, 180) / 100;
        int x = close != null ? close.Value.X + (close.Value.Width - size) / 2 : view.Width - size - 8;
        int y = close != null ? close.Value.Bottom + 8 : 96;
        if (this.config.ListButtonX >= 0 && this.config.ListButtonY >= 0)   // moved by the player
            (x, y) = (view.Width * this.config.ListButtonX / 100, view.Height * this.config.ListButtonY / 100);
        return new Rectangle(Math.Clamp(x, 0, view.Width - size), Math.Clamp(y, 0, view.Height - size), size, size);
    }

    /// <summary>The padlock sits under the close button (and under the list button on chest screens).</summary>
    private Rectangle LockButtonArea()
    {
        Rectangle view = UiView.Rect;
        Rectangle? close = CloseButton;
        if (!this.config.ShowLockButton || Locks.Bag == null || (close == null && this.config.LockButtonX < 0))
            return Rectangle.Empty;
        int size = Math.Clamp(close?.Height ?? 80, 64, 96);
        int x = close != null ? close.Value.X + (close.Value.Width - size) / 2 : view.Width - size - 8;
        int y = close != null ? close.Value.Bottom + 8 + (OpenStorage != null ? size + 8 : 0) : 96;
        if (this.config.LockButtonX >= 0 && this.config.LockButtonY >= 0)
            (x, y) = (view.Width * this.config.LockButtonX / 100, view.Height * this.config.LockButtonY / 100);
        return new Rectangle(Math.Clamp(x, 0, view.Width - size), Math.Clamp(y, 0, view.Height - size), size, size);
    }

    private static Rectangle ScreenArea(int percentX, int percentY, int sizePercent)
    {
        Rectangle view = UiView.Rect;
        int size = ScreenButtonSize * Math.Clamp(sizePercent, 60, 180) / 100;
        int x = Math.Clamp(view.Width * percentX / 100, 0, view.Width - size);
        int y = Math.Clamp(view.Height * percentY / 100, 0, view.Height - size);
        return new Rectangle(x, y, size, size);
    }

    private Rectangle ChestIconArea() => ScreenArea(this.config.ButtonX, this.config.ButtonY, this.config.ButtonSize);
    private Rectangle CraftIconArea() => ScreenArea(this.config.CraftButtonX, this.config.CraftButtonY, this.config.CraftButtonSize);
    private Rectangle DepositIconArea() => ScreenArea(this.config.DepositButtonX, this.config.DepositButtonY, this.config.DepositButtonSize);

    private static bool HudFree => Context.IsPlayerFree && Game1.activeClickableMenu == null && !Scene.Busy;

    /*********
    ** Drawing
    *********/
    private void DrawListButton(Microsoft.Xna.Framework.Graphics.SpriteBatch b, Rectangle area) =>
        Buttons.Storage(b, area, this.config.ListButtonOpacity / 100f);

    private void DrawChestButton(Microsoft.Xna.Framework.Graphics.SpriteBatch b, Rectangle area) =>
        Buttons.Storage(b, area, this.config.ButtonOpacity / 100f);

    private void DrawDepositButton(Microsoft.Xna.Framework.Graphics.SpriteBatch b, Rectangle area) =>
        Buttons.Stash(b, area, this.config.DepositButtonOpacity / 100f);

    private void DrawCraftButton(Microsoft.Xna.Framework.Graphics.SpriteBatch b, Rectangle area) =>
        Buttons.Craft(b, area, this.config.CraftButtonOpacity / 100f);

    private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        if (OpenStorage != null)
            this.DrawListButton(e.SpriteBatch, this.ListButtonArea());

        Rectangle padlock = this.LockButtonArea();
        if (!padlock.IsEmpty)
            Buttons.Lock(e.SpriteBatch, padlock, 1f, Locks.Mode);
        Locks.Look = this.config.LockedLook;
        Locks.DrawSlots(e.SpriteBatch);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        // same rule as the game's toolbar, so the icons fade in and out with it
        if (Context.IsWorldReady && Game1.activeClickableMenu == null && !Scene.HudHidden)
            this.DrawScreenIcons(e.SpriteBatch);
    }

    private void DrawScreenIcons(Microsoft.Xna.Framework.Graphics.SpriteBatch b)
    {
        if (this.config.ShowScreenButton)
            this.DrawChestButton(b, this.ChestIconArea());
        if (this.config.ShowDepositButton)
            this.DrawDepositButton(b, this.DepositIconArea());
        if (this.config.ShowCraftButton)
            this.DrawCraftButton(b, this.CraftIconArea());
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

    /// <summary>The padlock button, and then the slots it locks.</summary>
    private bool OnLockTap(ButtonPressedEventArgs e, Point p)
    {
        InventoryMenu? bag = Locks.Bag;
        if (bag == null)
        {
            Locks.Mode = false;
            return false;
        }

        if (this.LockButtonArea() is { IsEmpty: false } button && button.Contains(p))
        {
            this.Helper.Input.Suppress(e.Button);
            Locks.Mode = !Locks.Mode;
            Game1.playSound(Locks.Mode ? "smallSelect" : "bigDeSelect");
            if (Locks.Mode)
                Game1.addHUDMessage(new HUDMessage("Tap a slot to lock or unlock it. Tap the padlock again when done."));
            return true;
        }

        if (!Locks.Mode)
            return false;
        for (int i = 0; i < bag.inventory.Count; i++)
        {
            if (!bag.inventory[i].bounds.Contains(p))
                continue;
            this.Helper.Input.Suppress(e.Button);   // don't also pick up the item
            Locks.Toggle(this.Helper, i);
            Game1.playSound(Locks.IsLocked(i) ? "select" : "smallSelect");
            return true;
        }
        return false;
    }

    private void OnTap(ButtonPressedEventArgs e)
    {
        // the buttons are drawn at UI scale, so convert the tap to match
        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        Point p = new((int)at.X, (int)at.Y);

        // the "Edit" button in the settings menu
        if (Game1.ticks - this.editDrawnAt <= 2 && this.editArea.Contains(p))
        {
            this.Helper.Input.Suppress(e.Button);
            this.editDrawnAt = -10;
            this.OpenLayoutEditor();
            return;
        }

        if (this.OnLockTap(e, p))
            return;

        if (OpenStorage != null)
        {
            if (!this.ListButtonArea().Contains(p))
                return;
            IClickableMenu menu = Game1.activeClickableMenu!;
            if (!menu.readyToClose())
                return;
            this.Helper.Input.Suppress(e.Button);   // don't also move an item
            Game1.playSound("bigSelect");
            menu.exitThisMenu(false);
            this.OpenList();
        }
        else if (!HudFree)
            return;
        else if (this.config.ShowDepositButton && this.DepositIconArea().Contains(p))
        {
            this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
            if (!Game1.player.UsingTool && !Game1.player.isEating)
                Deposit.Run(this.config, this.Monitor);
        }
        else if (this.config.ShowCraftButton && this.CraftIconArea().Contains(p))
        {
            this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
            if (!Game1.player.UsingTool && !Game1.player.isEating)
            {
                Game1.playSound("bigSelect");
                Game1.activeClickableMenu = new GameMenu(GameMenu.craftingTab, -1);   // chests are added when it opens
            }
        }
        else if (this.config.ShowScreenButton && this.ChestIconArea().Contains(p))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("bigSelect");
            this.OpenFor(this.config.ButtonOpens);
        }
    }

    /*********
    ** Moving the buttons
    *********/
    private void OpenLayoutEditor()
    {
        // switched-off buttons can still be arranged, and say so
        string Hidden(bool shown) => shown ? "" : " (hidden)";
        ModConfig c = this.config;
        var items = new System.Collections.Generic.List<Movable>
        {
            new("In chests", this.ListButtonArea, this.DrawListButton,
                (x, y) => (this.config.ListButtonX, this.config.ListButtonY) = (x, y),
                () => this.config.ListButtonSize, v => this.config.ListButtonSize = v,
                () => this.config.ListButtonOpacity, v => this.config.ListButtonOpacity = v),
            new("Storage" + Hidden(c.ShowScreenButton), this.ChestIconArea, this.DrawChestButton,
                (x, y) => (this.config.ButtonX, this.config.ButtonY) = (x, y),
                () => this.config.ButtonSize, v => this.config.ButtonSize = v,
                () => this.config.ButtonOpacity, v => this.config.ButtonOpacity = v),
            new("Quick Stash" + Hidden(c.ShowDepositButton), this.DepositIconArea, this.DrawDepositButton,
                (x, y) => (this.config.DepositButtonX, this.config.DepositButtonY) = (x, y),
                () => this.config.DepositButtonSize, v => this.config.DepositButtonSize = v,
                () => this.config.DepositButtonOpacity, v => this.config.DepositButtonOpacity = v),
            new("Craft" + Hidden(c.ShowCraftButton), this.CraftIconArea, this.DrawCraftButton,
                (x, y) => (this.config.CraftButtonX, this.config.CraftButtonY) = (x, y),
                () => this.config.CraftButtonSize, v => this.config.CraftButtonSize = v,
                () => this.config.CraftButtonOpacity, v => this.config.CraftButtonOpacity = v)
        };

        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new LayoutMenu(items, this.ResetLayout, this.SaveConfig);
    }

    private void SaveConfig()
    {
        this.Helper.WriteConfig(this.config);
        SavedLayout.Save(this.config, this.Helper, this.Monitor);
    }

    private void ResetLayout()
    {
        var fresh = new ModConfig();
        (this.config.ButtonX, this.config.ButtonY) = (fresh.ButtonX, fresh.ButtonY);
        (this.config.DepositButtonX, this.config.DepositButtonY) = (fresh.DepositButtonX, fresh.DepositButtonY);
        (this.config.ListButtonX, this.config.ListButtonY) = (fresh.ListButtonX, fresh.ListButtonY);
        (this.config.CraftButtonX, this.config.CraftButtonY) = (fresh.CraftButtonX, fresh.CraftButtonY);
        (this.config.CraftButtonSize, this.config.CraftButtonOpacity) = (fresh.CraftButtonSize, fresh.CraftButtonOpacity);
        (this.config.ButtonSize, this.config.ButtonOpacity) = (fresh.ButtonSize, fresh.ButtonOpacity);
        (this.config.DepositButtonSize, this.config.DepositButtonOpacity) = (fresh.DepositButtonSize, fresh.DepositButtonOpacity);
        (this.config.ListButtonSize, this.config.ListButtonOpacity) = (fresh.ListButtonSize, fresh.ListButtonOpacity);
    }

    /// <summary>Draw the "Edit" button in Generic Mod Config Menu. Taps on it are handled in <see cref="OnTap"/>.</summary>
    private void DrawEditOption(Microsoft.Xna.Framework.Graphics.SpriteBatch b, Vector2 position)
    {
        string text = Context.IsWorldReady ? "Arrange" : "Load a save first";
        Vector2 size = Game1.smallFont.MeasureString(text);
        var area = new Rectangle((int)position.X, (int)position.Y, Math.Max(160, (int)size.X + 40), 60);
        Ui.GameBox(b, area);
        b.DrawString(Game1.smallFont, text, new Vector2((int)(area.Center.X - size.X / 2), (int)(area.Center.Y - size.Y / 2)), Game1.textColor);

        if (Context.IsWorldReady)
        {
            this.editArea = area;
            this.editDrawnAt = Game1.ticks;
        }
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
            this.OpenFor(this.config.KeyOpens);
        }
        else if (menu is GameMenu gameMenu && gameMenu.GetCurrentPage() is InventoryPage page && page.readyToClose())
        {
            this.Helper.Input.Suppress(button);
            menu.exitThisMenu(false);
            this.OpenFor(this.config.KeyOpens);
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
            Game1.showRedMessage("No storage yet. Craft a chest to start.");
        else
            this.Open(entry);
    }

    private void OpenFor(string choice)
    {
        if (choice == OpenAs.List)
            this.OpenList();
        else
            this.OpenDefaultChest();
    }

    private void OpenList()
    {
        Game1.activeClickableMenu = new BrowserMenu(this.state, this.Open,
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft), this.lastUsed, this.config.LastChestFirst, this.config.PaintedLook);
    }

    private void Open(ChestEntry entry)
    {
        if (entry.InUse())
        {
            Game1.showRedMessage("A friend has that one open.");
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
            save: this.SaveConfig);
        menu.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v, () => "Open storage key");
        menu.AddTextOption(this.ModManifest, () => this.config.KeyOpens, v => this.config.KeyOpens = v, () => "Open key shows",
            () => "Last chest used opens it straight away. List of chests lets you pick one.",
            allowedValues: new[] { OpenAs.LastChest, OpenAs.List });
        menu.AddTextOption(this.ModManifest, () => this.config.ButtonOpens, v => this.config.ButtonOpens = v, () => "Storage button shows",
            () => "List of chests lets you pick one. Last chest used opens it straight away.",
            allowedValues: new[] { OpenAs.List, OpenAs.LastChest });
        menu.AddTextOption(this.ModManifest, () => this.config.PaintedLook, v => this.config.PaintedLook = v, () => "Painted chests look",
            () => "Tinted row: the whole row takes the paint colour. Coloured edge: a normal row with a thin edge in the paint colour. Plain: no colour.",
            allowedValues: new[] { "Tinted row", "Coloured edge", "Plain" });
        menu.AddBoolOption(this.ModManifest, () => this.config.LastChestFirst, v => this.config.LastChestFirst = v, () => "Last chest on top",
            () => "The chest you used last jumps to the top of the list. Off keeps the list in one steady order.");
        menu.AddKeybind(this.ModManifest, () => this.config.DepositKey, v => this.config.DepositKey = v, () => "Quick Stash key");
        menu.AddTextOption(this.ModManifest, () => this.config.DepositReach, v => this.config.DepositReach = v, () => "Stash into",
            allowedValues: new[] { Deposit.ReachHere, Deposit.ReachEverywhere });
        menu.AddBoolOption(this.ModManifest, () => this.config.DepositAnyQuality, v => this.config.DepositAnyQuality = v, () => "Mix qualities",
            () => "Gold parsnips can join the chest with regular ones.");
        menu.AddBoolOption(this.ModManifest, () => this.config.DepositKeepToolbar, v => this.config.DepositKeepToolbar = v, () => "Keep my toolbar",
            () => "Quick Stash leaves your first 12 slots alone.");
        Replant.Start(this.ModManifest.UniqueID, this.Monitor, () => this.config.ReplantAfterPicking);
        this.AddEditButton();
        menu.AddBoolOption(this.ModManifest, () => this.config.DepositKeepHeld, v => this.config.DepositKeepHeld = v, () => "Keep what I'm holding",
            () => "Quick Stash leaves the selected item in your bag.");
        menu.AddBoolOption(this.ModManifest, () => this.config.ReplantAfterPicking, v => this.config.ReplantAfterPicking = v, () => "Replant after picking",
            () => "Pick a crop by hand while holding seeds, and one seed is planted in its place.");
        menu.AddBoolOption(this.ModManifest, () => this.config.CraftFromChests, v => this.config.CraftFromChests = v, () => "Craft from chests",
            () => "Crafting and cooking use items from your chests and fridge, not only your bag.");
        menu.AddTextOption(this.ModManifest, () => this.config.CraftReach, v => this.config.CraftReach = v, () => "Craft from",
            () => "This place: chests in the room you are in. Everywhere: every chest you own.",
            allowedValues: new[] { Deposit.ReachHere, Deposit.ReachEverywhere });
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowLockButton, v => this.config.ShowLockButton = v, () => "Show lock button",
            () => "A padlock on the bag and chest screens. Turn it on, then tap bag slots to lock them: Organize and stacking into chests leave locked slots alone.");
        menu.AddTextOption(this.ModManifest, () => this.config.LockedLook, v => this.config.LockedLook = v, () => "Locked slot look",
            () => "Padlock: a small padlock in the corner. Border: a gold edge round the slot. Border and padlock: both. Dim and padlock: the slot is darkened too.",
            allowedValues: new[] { "Padlock", "Border", "Border and padlock", "Dim and padlock" });
        menu.AddNumberOption(this.ModManifest, () => this.config.LockButtonX, v => this.config.LockButtonX = v, () => "Lock button: left-right",
            () => "-1 puts it under the close button. Otherwise a percent of the screen width (set up-down too).", min: -1, max: 98, interval: 1);
        menu.AddNumberOption(this.ModManifest, () => this.config.LockButtonY, v => this.config.LockButtonY = v, () => "Lock button: up-down",
            () => "-1 puts it under the close button. Otherwise a percent of the screen height (set left-right too).", min: -1, max: 98, interval: 1);
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowDepositButton, v => this.config.ShowDepositButton = v, () => "Show Quick Stash button",
            () => "The Junimo with a chest. Tap it to stash.");
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowCraftButton, v => this.config.ShowCraftButton = v, () => "Show craft button",
            () => "A workbench on your game screen which opens crafting.");
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowScreenButton, v => this.config.ShowScreenButton = v, () => "Show storage button",
            () => "A chest on your game screen which opens everything you own.");
    }

    private void AddEditButton()
    {
        try
        {
            var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuDrawApi>("spacechase0.GenericModConfigMenu");
            if (menu == null)
            {
                this.Monitor.Log("This Generic Mod Config Menu can't show the \"Button layout\" button.", LogLevel.Warn);
                return;
            }
            menu.AddComplexOption(this.ModManifest, () => "Button layout", this.DrawEditOption,
                tooltip: () => "Move, resize and fade the buttons. Save other changes first.", height: () => 72);
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Couldn't add the \"Button layout\" button: " + ex, LogLevel.Warn);
        }
    }
}
