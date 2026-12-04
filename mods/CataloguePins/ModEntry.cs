using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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

    private ModConfig config = new();
    private Pins pins = new();

    // the list as the game made it, so unpinning puts an item back where it was
    private ShopMenu? shop;
    private List<ISalable> original = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.pins = helper.Data.ReadGlobalData<Pins>(PinFile) ?? new Pins();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Display.MenuChanged += this.OnMenuChanged;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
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
        this.original = menu.forSale.ToList();
        this.Reorder();
    }

    /// <summary>Pinned items first, newest pin first; everything else in the game's own order.</summary>
    private void Reorder()
    {
        if (this.shop == null || !this.config.PinnedFirst)
            return;
        var sorted = this.original.OrderBy(item => this.pins.Rank(item.QualifiedItemId)).ToList();
        this.shop.forSale.Clear();
        this.shop.forSale.AddRange(sorted);
    }

    /*********
    ** The stars
    *********/
    /// <summary>The visible rows: their position on screen and the item each one shows.</summary>
    private IEnumerable<(Rectangle Star, ISalable Item)> Rows(ShopMenu menu)
    {
        object? box = ScrollArea?.GetValue(menu);
        if (box == null)
            yield break;
        Rectangle view = BoundsField?.GetValue(box) is Rectangle field ? field
            : BoundsProperty?.GetValue(box) is Rectangle property ? property
            : Rectangle.Empty;
        if (view.IsEmpty)
        {
            this.Monitor.LogOnce("Catalogue Pins couldn't find the shop's visible area, so no stars are shown.", LogLevel.Warn);
            yield break;
        }

        for (int i = 0; i < menu.forSaleButtons.Count && i < menu.forSale.Count; i++)
        {
            Rectangle row = menu.forSaleButtons[i].bounds;
            var star = new Rectangle(row.Right - this.config.StarFromRight - this.config.StarSize, row.Y + this.config.StarFromTop, this.config.StarSize, this.config.StarSize);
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
    ** Tapping a star
    *********/
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != SButton.MouseLeft || this.shop == null || Game1.activeClickableMenu != this.shop)
            return;

        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        var point = new Point((int)at.X, (int)at.Y);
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
            this.Reorder();
            Game1.addHUDMessage(new HUDMessage(pinned
                ? $"Pinned {item.DisplayName}" + (this.config.PinnedFirst ? " (moved to the top)" : "")
                : $"Unpinned {item.DisplayName}"));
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
            () => "Pinned first", () => "Move pinned items to the top, newest pin first.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.AllShops, v => this.config.AllShops = v,
            () => "All shops", () => "Also put the stars in other shops, not only the catalogues. Reopen the shop to see it.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.StarSize, v => this.config.StarSize = v,
            () => "Star size", min: 24, max: 80, interval: 4);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.StarFromRight, v => this.config.StarFromRight = v,
            () => "Star: distance from the right", () => "Make it bigger to move the star to the left, away from the price.", min: 0, max: 600, interval: 10);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.StarFromTop, v => this.config.StarFromTop = v,
            () => "Star: distance from the top", () => "How far down the row the star sits.", min: 0, max: 80, interval: 2);
    }
}
