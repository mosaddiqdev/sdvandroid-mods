using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace CataloguePins;

/// <summary>
/// A star on each row of the catalogues. Tap it to pin the item; pinned items move to the top. It adds to the game's own
/// shop screen and does not replace it.
/// </summary>
public class ModEntry : Mod
{
    private const string PinFile = "pins";
    private static readonly FieldInfo? IsCatalogue = typeof(ShopMenu).GetField("_isCatalogue", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

    // the shop's scroll box is private in the game, so it is read by name
    private static readonly FieldInfo? ScrollArea = typeof(ShopMenu).GetField("scrollArea", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private static readonly FieldInfo? BoundsField = typeof(MobileScrollbox).GetField("Bounds", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private static readonly PropertyInfo? BoundsProperty = typeof(MobileScrollbox).GetProperty("Bounds", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

    private static readonly FieldInfo? TabField = typeof(ShopMenu).GetField("currentTab", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private static int TabOf(ShopMenu menu) => TabField?.GetValue(menu) is int tab ? tab : 0;

    private ModConfig config = new();
    private Pins pins = new();

    // the list as the game made it, so unpinning puts an item back where it was
    private ShopMenu? shop;
    private List<ISalable> original = new();
    private List<string> pinOrder = new();   // the pins as they were when the list was last sorted, so a new pin doesn't jump
    private int lastTab;
    private string search = "";
    private Task<string>? keyboard;
    private static readonly MethodInfo? Refresh = typeof(ShopMenu).GetMethod("setScrollBarToCurrentIndex", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.pins = helper.Data.ReadGlobalData<Pins>(PinFile) ?? new Pins();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Display.MenuChanged += this.OnMenuChanged;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
    }

    /*********
    ** Which shops
    *********/
    private bool Applies(ShopMenu menu)
    {
        if (!this.config.Enabled)
            return false;
        if (this.config.AllShops)
            return true;
        if (IsCatalogue?.GetValue(menu) is true)
            return true;
        return (menu.ShopId ?? "").Contains("Catalogue", StringComparison.OrdinalIgnoreCase);
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        this.shop = null;
        if (e.NewMenu is not ShopMenu menu || !this.Applies(menu))
            return;
        this.shop = menu;
        this.search = "";
        this.keyboard = null;
        this.lastTab = TabOf(menu);
        this.Resort();
    }

    /// <summary>A new tab makes the game rebuild the list, so sort it again then (and not when you pin something).</summary>
    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (this.shop == null || Game1.activeClickableMenu != this.shop)
            return;

        if (TabOf(this.shop) != this.lastTab)
        {
            this.lastTab = TabOf(this.shop);
            this.Resort();
        }

        if (this.keyboard is { IsCompleted: true } done)
        {
            this.keyboard = null;
            if (!done.IsFaulted && !done.IsCanceled && done.Result != null)
            {
                this.search = done.Result.Trim();
                this.Rebuild();
            }
        }
    }

    /// <summary>Take the game's list as it is now, remember the pins, and show it sorted.</summary>
    private void Resort()
    {
        if (this.shop == null)
            return;
        this.original = this.shop.forSale.ToList();
        this.pinOrder = this.pins.Items.ToList();
        this.Rebuild();
    }

    /// <summary>Pinned items first (newest pin first), everything else in the game's order; only what matches the search.</summary>
    private void Rebuild()
    {
        if (this.shop == null)
            return;
        IEnumerable<ISalable> list = this.original;
        if (this.search.Length > 0)
            list = list.Where(item => item.DisplayName.Contains(this.search, StringComparison.OrdinalIgnoreCase));
        if (this.config.PinnedFirst)
            list = list.OrderBy(item => { int i = this.pinOrder.IndexOf(item.QualifiedItemId); return i < 0 ? int.MaxValue : i; });
        var result = list.ToList();

        bool sameSize = result.Count == this.shop.forSale.Count;
        this.shop.forSale.Clear();
        this.shop.forSale.AddRange(result);
        if (!sameSize)
        {
            this.shop.currentItemIndex = 0;   // the game sizes its scroll box and goes back to the top
            Refresh?.Invoke(this.shop, null);
        }
    }

    /*********
    ** The stars
    *********/
    /// <summary>The visible rows: their position on screen and the item each one shows.</summary>
    private static Rectangle View(ShopMenu menu)
    {
        object? box = ScrollArea?.GetValue(menu);
        if (box == null)
            return Rectangle.Empty;
        return BoundsField?.GetValue(box) is Rectangle field ? field
            : BoundsProperty?.GetValue(box) is Rectangle property ? property
            : Rectangle.Empty;
    }

    private IEnumerable<(Rectangle Star, ISalable Item)> Rows(ShopMenu menu)
    {
        Rectangle view = View(menu);
        if (view.IsEmpty)
        {
            this.Monitor.LogOnce("Catalogue Pins couldn't find the shop's visible area, so no stars are shown.", LogLevel.Warn);
            yield break;
        }

        for (int i = 0; i < menu.forSaleButtons.Count && i < menu.forSale.Count; i++)
        {
            Rectangle row = menu.forSaleButtons[i].bounds;
            var star = new Rectangle(row.Right - this.config.StarFromRight - this.config.StarSize, row.Y + (row.Height - this.config.StarSize) / 2 + this.config.StarMoveDown, this.config.StarSize, this.config.StarSize);
            if (view.Contains(star.Center))   // only the rows you can see
                yield return (star, menu.forSale[i]);
        }
    }

    private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        if (this.shop == null || Game1.activeClickableMenu != this.shop)
            return;

        try
        {
            SpriteBatch b = e.SpriteBatch;
            this.DrawSearch(b);
            foreach (var (star, item) in this.Rows(this.shop))
            {
                bool pinned = this.pins.Has(item.QualifiedItemId);
                // the game's own quality stars: gold when pinned, a faint silver one when not
                Rectangle source = pinned ? new Rectangle(346, 400, 8, 8) : new Rectangle(338, 400, 8, 8);
                b.Draw(Game1.mouseCursors, star, source, pinned ? Color.White : Color.White * 0.45f);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce("Couldn't draw the stars: " + ex.Message, LogLevel.Warn);
        }
    }

    /*********
    ** The search box
    *********/
    /// <summary>Below the item's details, above the buy button. Sizes follow the list, so it fits any screen.</summary>
    private Rectangle SearchBox(ShopMenu menu)
    {
        Rectangle view = View(menu);
        if (view.IsEmpty || !this.config.SearchBox)
            return Rectangle.Empty;
        int h = view.Height;
        int height = h * 85 / 1000;
        return new Rectangle(view.Right + h * this.config.SearchFromList / 100, view.Bottom - h * this.config.SearchFromBottom / 100,
            h * 70 / 100, height);
    }

    private void DrawSearch(SpriteBatch b)
    {
        Rectangle box = this.SearchBox(this.shop!);
        if (box.IsEmpty)
            return;

        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(256, 256, 10, 10), box.X, box.Y, box.Width, box.Height, Color.White, 4f, false);
        bool has = this.search.Length > 0;
        string text = has ? this.search : "Search";
        int room = box.Width - 40 - (has ? box.Height : 0);
        while (text.Length > 1 && Game1.smallFont.MeasureString(text).X > room)
            text = text.Substring(1);   // show the end of a long word
        Vector2 size = Game1.smallFont.MeasureString(text);
        Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2(box.X + 20, box.Center.Y - size.Y / 2),
            has ? Game1.textColor : Game1.textColor * 0.5f);
        if (has)
            Utility.drawTextWithShadow(b, "x", Game1.smallFont, new Vector2(box.Right - box.Height / 2 - 6, box.Center.Y - size.Y / 2), Game1.textColor);
    }

    private void AskSearch()
    {
        try
        {
            var show = typeof(Vector2).Assembly.GetType("Microsoft.Xna.Framework.Input.KeyboardInput")
                ?.GetMethod("Show", new[] { typeof(string), typeof(string), typeof(string), typeof(bool) });
            this.keyboard = show?.Invoke(null, new object[] { "Search", "", this.search, false }) as Task<string>;
        }
        catch (Exception ex)
        {
            this.keyboard = null;
            this.Monitor.LogOnce("Couldn't open the keyboard for the search: " + ex.Message, LogLevel.Warn);
        }
    }

    /*********
    ** Tapping a star
    *********/
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != SButton.MouseLeft || this.shop == null || Game1.activeClickableMenu != this.shop)
            return;

        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        var point = new Point((int)at.X, (int)at.Y);

        Rectangle box = this.SearchBox(this.shop);
        if (!box.IsEmpty && box.Contains(point))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("smallSelect");
            if (this.search.Length > 0 && point.X > box.Right - box.Height)
            {
                this.search = "";
                this.Rebuild();
            }
            else if (this.keyboard == null)
                this.AskSearch();
            return;
        }

        foreach (var (star, item) in this.Rows(this.shop))
        {
            // a little bigger than the picture, so a finger can hit it
            Rectangle hit = new(star.X - 10, star.Y - 10, star.Width + 20, star.Height + 20);
            if (!hit.Contains(point))
                continue;

            this.Helper.Input.Suppress(e.Button);   // do not also buy or select the item
            bool pinned = this.pins.Toggle(item.QualifiedItemId);
            this.Helper.Data.WriteGlobalData(PinFile, this.pins);
            Game1.playSound(pinned ? "coin" : "smallSelect");
            Game1.addHUDMessage(new HUDMessage(pinned ? $"Pinned {item.DisplayName}" : $"Unpinned {item.DisplayName}"));
            return;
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
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Enabled, v => this.config.Enabled = v,
            () => "Pins on", () => "Show a star on each row of the catalogues.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.PinnedFirst, v => this.config.PinnedFirst = v,
            () => "Pinned first", () => "Pinned items go to the top, newest pin first. The list re-sorts when you reopen the shop or change tab, not the moment you tap.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.SearchBox, v => this.config.SearchBox = v,
            () => "Search box", () => "A search box on the shop screen.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.SearchFromList, v => this.config.SearchFromList = v,
            () => "Search box: distance from the list", () => "Percent of the list's height. Bigger moves it right.", min: 0, max: 60, interval: 1);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.SearchFromBottom, v => this.config.SearchFromBottom = v,
            () => "Search box: height above the bottom", () => "Percent of the list's height. Bigger moves it up.", min: 10, max: 95, interval: 1);
        gmcm.AddBoolOption(this.ModManifest, () => this.config.AllShops, v => this.config.AllShops = v,
            () => "All shops", () => "Also put the stars in other shops, not only the catalogues. Reopen the shop to see it.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.StarSize, v => this.config.StarSize = v,
            () => "Star size", min: 24, max: 80, interval: 4);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.StarFromRight, v => this.config.StarFromRight = v,
            () => "Star: distance from the right", () => "Make it bigger to move the star to the left, away from the price.", min: 0, max: 600, interval: 10);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.StarMoveDown, v => this.config.StarMoveDown = v,
            () => "Star: move down", () => "The star is centred on the row. Use this to nudge it down (or up with a negative number).", min: -40, max: 40, interval: 2);
    }
}
