using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace ChestPocket;

public class ModConfig
{
    public SButton OpenKey { get; set; } = SButton.B;
}

public class ModEntry : Mod
{
    private ModConfig config = new();
    private BrowserState state = new();
    private Chest? lastChest;
    private Item? icon;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            this.state = new BrowserState();
            this.lastChest = null;
        };
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
    }

    /// <summary>The open menu, if it's a chest's screen (opened by this mod or by walking up to it).</summary>
    private static ItemGrabMenu? ChestMenu => Game1.activeClickableMenu is ItemGrabMenu { context: Chest } menu ? menu : null;

    /// <summary>Where the chest list button goes: just left of the chest screen's close button.</summary>
    private static Rectangle ListButtonArea(ItemGrabMenu menu)
    {
        Rectangle view = UiView.Rect;
        Rectangle? close = menu.upperRightCloseButton?.bounds;
        int size = Math.Clamp(close?.Height ?? 80, 64, 96);
        int x = close != null ? close.Value.X - size - 12 : view.Width - size - 112;
        int y = close != null ? close.Value.Y + (close.Value.Height - size) / 2 : 8;
        return new Rectangle(Math.Clamp(x, 0, view.Width - size), Math.Clamp(y, 0, view.Height - size), size, size);
    }

    private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        if (ChestMenu is not ItemGrabMenu menu)
            return;

        Rectangle area = ListButtonArea(menu);
        Ui.Box(e.SpriteBatch, area);
        this.icon ??= ItemRegistry.Create("(BC)130");   // the game's chest
        Ui.Item(e.SpriteBatch, this.icon, area.X + (area.Width - 56) / 2, area.Y + (area.Height - 56) / 2, 56);
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        // remember the last chest looked in, however it was opened
        if (ChestMenu?.context is Chest chest)
            this.lastChest = chest;
    }

    // high priority, so the key is claimed before the game and most mods act on it
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        // the list button on a chest screen
        if (e.Button == SButton.MouseLeft)
        {
            if (ChestMenu is ItemGrabMenu open)
            {
                Vector2 p = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
                if (ListButtonArea(open).Contains((int)p.X, (int)p.Y) && open.readyToClose())
                {
                    this.Helper.Input.Suppress(e.Button);
                    Game1.playSound("bigSelect");
                    open.exitThisMenu(false);
                    this.OpenList();
                }
            }
            return;
        }

        if (e.Button != this.config.OpenKey)
            return;

        IClickableMenu? menu = Game1.activeClickableMenu;
        if (menu is BrowserMenu || ChestMenu != null)
        {
            // the same key closes it again
            this.Helper.Input.Suppress(e.Button);
            if (menu!.readyToClose())
                menu.exitThisMenu();
        }
        else if (menu == null && Context.IsPlayerFree && !Game1.player.UsingTool && !Game1.player.isEating)
        {
            this.Helper.Input.Suppress(e.Button);
            this.OpenDefaultChest();
        }
        else if (menu is GameMenu gameMenu && gameMenu.GetCurrentPage() is InventoryPage page && page.readyToClose())
        {
            this.Helper.Input.Suppress(e.Button);
            menu.exitThisMenu(false);
            this.OpenDefaultChest();
        }
    }

    /// <summary>Open the last chest used, else one nearby, else the first one.</summary>
    private void OpenDefaultChest()
    {
        var chests = ChestIndex.Find().Where(p => !p.Hidden).ToList();
        ChestEntry? entry = chests.FirstOrDefault(p => p.Chest == this.lastChest)
            ?? chests.FirstOrDefault(p => p.Location == Game1.currentLocation)
            ?? chests.FirstOrDefault();

        if (entry == null)
            Game1.showRedMessage("You don't have a chest yet.");
        else
            this.OpenChest(entry);
    }

    private void OpenList()
    {
        Game1.activeClickableMenu = new BrowserMenu(this.state, this.OpenChest, () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft));
    }

    private void OpenChest(ChestEntry entry)
    {
        Game1.playSound("openChest");
        if (!ChestIndex.Open(entry))
            Game1.showRedMessage("Another player is using that chest.");
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        // optional: only if Generic Mod Config Menu is installed
        var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (menu == null)
            return;

        menu.Register(this.ModManifest,
            reset: () => this.config = new ModConfig(),
            save: () => this.Helper.WriteConfig(this.config));
        menu.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v, () => "Open chest key");
    }
}
