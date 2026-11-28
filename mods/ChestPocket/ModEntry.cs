using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

public class ModConfig
{
    public bool ShowButton { get; set; } = true;
    public int ButtonX { get; set; } = 36;   // percent of screen width
    public int ButtonY { get; set; } = 2;    // percent of screen height
    public SButton OpenKey { get; set; } = SButton.B;
    public bool ReturnToList { get; set; } = true;
}

public class ModEntry : Mod
{
    private const int ButtonSize = 80;

    private ModConfig config = new();
    private BrowserState state = new();
    private bool returnToList;
    private Item? icon;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            this.state = new BrowserState();
            this.returnToList = false;
        };
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
    }

    private Rectangle ButtonArea()
    {
        var view = UiView.Rect;
        int x = System.Math.Clamp(view.Width * this.config.ButtonX / 100, 0, view.Width - ButtonSize);
        int y = System.Math.Clamp(view.Height * this.config.ButtonY / 100, 0, view.Height - ButtonSize);
        return new Rectangle(x, y, ButtonSize, ButtonSize);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!this.config.ShowButton || !Context.IsPlayerFree || Game1.activeClickableMenu != null)
            return;

        Rectangle area = this.ButtonArea();
        Ui.Box(e.SpriteBatch, area);
        this.icon ??= ItemRegistry.Create("(BC)130");   // the game's chest
        Ui.Item(e.SpriteBatch, this.icon, area.X + 8, area.Y + 8, 64);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || Game1.activeClickableMenu != null)
            return;

        bool tapped = false;
        if (e.Button == SButton.MouseLeft && this.config.ShowButton)
        {
            // the button is drawn at UI scale, so convert the tap to match
            Vector2 p = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
            tapped = this.ButtonArea().Contains((int)p.X, (int)p.Y);
        }

        if (tapped || e.Button == this.config.OpenKey)
        {
            this.Helper.Input.Suppress(e.Button);   // don't also walk or use a tool
            Game1.playSound("bigSelect");
            this.OpenList();
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!this.returnToList || !Context.IsWorldReady)
            return;

        IClickableMenu? menu = Game1.activeClickableMenu;
        if (menu is ItemGrabMenu)
            return;   // still in the chest

        if (menu != null)
            this.returnToList = false;   // something else took over
        else if (Context.IsPlayerFree)
        {
            this.returnToList = false;
            this.OpenList();
        }
    }

    private void OpenList()
    {
        Game1.activeClickableMenu = new BrowserMenu(this.state, this.OpenChest, () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft));
    }

    private void OpenChest(ChestEntry entry)
    {
        Game1.playSound("openChest");
        if (ChestIndex.Open(entry))
            this.returnToList = this.config.ReturnToList;
        else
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
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowButton, v => this.config.ShowButton = v, () => "Show chest button");
        menu.AddNumberOption(this.ModManifest, () => this.config.ButtonX, v => this.config.ButtonX = v, () => "Button left-right (%)", min: 0, max: 100);
        menu.AddNumberOption(this.ModManifest, () => this.config.ButtonY, v => this.config.ButtonY = v, () => "Button up-down (%)", min: 0, max: 100);
        menu.AddKeybind(this.ModManifest, () => this.config.OpenKey, v => this.config.OpenKey = v, () => "Open key");
        menu.AddBoolOption(this.ModManifest, () => this.config.ReturnToList, v => this.config.ReturnToList = v, () => "Back to list after closing a chest");
    }
}
