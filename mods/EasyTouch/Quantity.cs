using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;

namespace EasyTouch;

/// <summary>An amount slider which is on screen: buying, selling or crafting.</summary>
/// <param name="Area">The slider and the button under it, so ours can sit just above.</param>
internal record Quantity(int Amount, int Max, Rectangle Area, Action<int> Set)
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly FieldInfo? Selling = typeof(ShopMenu).GetField("itemPlayerIsSelling", Hidden);
    private static readonly FieldInfo? CraftAmount = typeof(CraftingPage).GetField("quantityToCraft", Hidden);
    private static readonly FieldInfo? CraftMax = typeof(CraftingPage).GetField("quantityWeCanMake", Hidden);
    private static readonly FieldInfo? CraftShown = typeof(CraftingPage).GetField("showQuantitySlider", Hidden);
    private static readonly FieldInfo? CraftButton = typeof(CraftingPage).GetField("craftButton", Hidden);
    private static readonly FieldInfo? CraftSlider = typeof(CraftingPage).GetField("quantitySlider", Hidden);

    public static Quantity? Find()
    {
        IClickableMenu? menu = Game1.activeClickableMenu;
        if (menu == null || menu.GetChildMenu() != null)
            return null;
        if (menu is GameMenu tabs)
            menu = tabs.GetCurrentPage();

        return menu switch
        {
            ShopMenu shop => Sell(shop) ?? Buy(shop),
            CraftingPage page => Craft(page),
            _ => null
        };
    }

    private static Quantity? Buy(ShopMenu shop)
    {
        SliderBar? slider = shop.quantitySlider;
        if (slider == null || shop.inventoryVisible || shop.currentlySelectedItem < 0 || shop.maxBuyable <= 1 || shop.priceItem <= 0)
            return null;

        int max = shop.maxBuyable;
        Rectangle area = shop.buyButton != null ? Rectangle.Union(slider.bounds, shop.buyButton.bounds) : slider.bounds;
        return new Quantity(Math.Max(1, shop.quantityToBuy), max, area, amount =>
        {
            shop.quantityToBuy = amount;
            slider.value = Logic.SliderValue(amount, max);
        });
    }

    private static Quantity? Sell(ShopMenu shop)
    {
        SliderBar? slider = shop.sellQuantitySlider;
        if (slider == null || shop.sellPanelPosition.X <= -1 || Selling?.GetValue(shop) is not Item item || item.Stack <= 1)
            return null;

        int max = item.Stack;
        Rectangle area = shop.sellButton is { bounds.Width: > 0 } sell ? Rectangle.Union(slider.bounds, sell.bounds) : slider.bounds;
        return new Quantity(Math.Clamp(shop.quantityToSell, 1, max), max, area, amount =>
        {
            shop.quantityToSell = amount;
            slider.value = Logic.SliderValue(amount, max);
        });
    }

    private static Quantity? Craft(CraftingPage page)
    {
        if (CraftShown?.GetValue(page) is not true || CraftSlider?.GetValue(page) is not SliderBar slider
            || CraftAmount?.GetValue(page) is not int amount || CraftMax?.GetValue(page) is not int max || max <= 1)
            return null;

        // the buttons go just above the game's own orange Craft button, not on top of it
        Rectangle area = CraftButton?.GetValue(page) is Rectangle craft
            ? new Rectangle(craft.X, craft.Y - 14, craft.Width, craft.Height)
            : slider.bounds;
        return new Quantity(Math.Max(1, amount), max, area, next =>
        {
            CraftAmount.SetValue(page, next);
            slider.value = Logic.SliderValue(next, max);
        });
    }
}
