using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;

namespace EasyTouch;

/// <summary>The item chosen in one of a screen's item grids.</summary>
internal record Selection(IClickableMenu Menu, InventoryMenu Grid, int Index, Item Item)
{
    public int Amount => Logic.Amount(this.Grid.currentlyHeldStack, this.Item.Stack);
    public void SetAmount(int amount) => this.Grid.currentlyHeldStack = Logic.Held(amount, this.Item.Stack);
    public bool InBag => ReferenceEquals(this.Grid.actualInventory, Game1.player.Items);
    public Rectangle SlotBounds => this.Index < this.Grid.inventory.Count ? this.Grid.inventory[this.Index].bounds : Rectangle.Empty;
}

/// <summary>
/// Reads the game's item screens, and moves items by tapping for the player, so the game's own rules do the moving.
/// </summary>
internal static class Grids
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly FieldInfo? ShownItem = typeof(InventoryMenu).GetField("actualItemSelected", Hidden);
    private static readonly FieldInfo? ShippingArea = typeof(ItemGrabMenu).GetField("topInv", Hidden);
    private static readonly FieldInfo? TakesItems = typeof(ItemGrabMenu).GetField("behaviorFunction", Hidden);
    private static readonly FieldInfo? PageHeldItem = typeof(InventoryPage).GetField("heldItem", Hidden);

    /// <summary>The screen holding items, or null if the open menu isn't one.</summary>
    public static IClickableMenu? Screen
    {
        get
        {
            IClickableMenu? menu = Game1.activeClickableMenu;
            if (menu == null || menu.GetChildMenu() != null)
                return null;
            if (menu is GameMenu tabs)
                menu = tabs.GetCurrentPage();
            return menu is InventoryPage or ItemGrabMenu or GeodeMenu ? menu : null;
        }
    }

    public static IEnumerable<InventoryMenu> Of(IClickableMenu screen)
    {
        switch (screen)
        {
            case InventoryPage page:
                yield return page.inventory;
                break;
            case ItemGrabMenu chest:
                yield return chest.inventory;
                if (chest.ItemsToGrabMenu != null && chest.showReceivingMenu && !chest.shippingBin)
                    yield return chest.ItemsToGrabMenu;
                break;
            case GeodeMenu geode:
                yield return geode.inventory;
                break;
        }
    }

    public static Selection? Selected()
    {
        if (Screen is not IClickableMenu screen)
            return null;

        foreach (InventoryMenu grid in Of(screen))
        {
            int i = grid.currentlySelectedItem;
            if (grid.dragItem == -1 && i >= 0 && i < grid.actualInventory.Count && grid.actualInventory[i] is Item item)
                return new Selection(screen, grid, i, item);
        }
        return null;
    }

    /// <summary>The slot with an item under a point.</summary>
    public static (InventoryMenu Grid, int Index)? SlotAt(IClickableMenu screen, Point point)
    {
        foreach (InventoryMenu grid in Of(screen))
        {
            for (int i = 0; i < grid.inventory.Count && i < grid.actualInventory.Count; i++)
            {
                if (grid.actualInventory[i] != null && grid.inventory[i].bounds.Contains(point))
                    return (grid, i);
            }
        }
        return null;
    }

    /// <summary>The game's long-press details panel, shown for the chosen item without the long press.</summary>
    public static void ShowDetails(Selection chosen)
    {
        InventoryMenu grid = chosen.Grid;
        ShownItem?.SetValue(grid, chosen.Item);
        grid.hoverTitle = chosen.Item.DisplayName;
        grid.hoverText = chosen.Item.getDescription();
        grid.showItemInfo = true;
    }

    /// <summary>Where a tap would send the chosen item, if this screen has somewhere for it to go.</summary>
    public static Point? Destination(Selection chosen)
    {
        switch (chosen.Menu)
        {
            case GeodeMenu geode:
                return Utility.IsGeode(chosen.Item) ? geode.geodeSpot.bounds.Center : null;

            case ItemGrabMenu { shippingBin: true } bin:
                return chosen.InBag && chosen.Item.canBeShipped() ? ShippingPoint(bin) : null;

            case ItemGrabMenu chest when chest.showReceivingMenu && chest.ItemsToGrabMenu != null:
                bool fromBag = ReferenceEquals(chosen.Grid, chest.inventory);
                if (fromBag && !chest.reverseGrab && TakesItems != null && TakesItems.GetValue(chest) == null)
                    return null;   // a take-only screen, such as a reward
                InventoryMenu other = fromBag ? chest.ItemsToGrabMenu : chest.inventory;
                return FreeSlot(other, chosen.Item);

            default:
                return null;
        }
    }

    /// <summary>
    /// A spot in the shipping bin's own area. Not the middle: tapping the "last shipped" slot there takes that item back.
    /// </summary>
    private static Point? ShippingPoint(ItemGrabMenu bin)
    {
        if (ShippingArea?.GetValue(bin) is not Rectangle area)
            return null;

        Point[] spots = { new(area.X + 40, area.Center.Y), new(area.X + 40, area.Bottom - 24), new(area.Center.X, area.Bottom - 24) };
        foreach (Point spot in spots)
        {
            if (bin.lastShippedHolder?.containsPoint(spot.X, spot.Y) != true
                && bin.upperRightCloseButton?.containsPoint(spot.X, spot.Y) != true)
                return spot;
        }
        return null;
    }

    /// <summary>A slot already holding the same item with room, else an empty one.</summary>
    private static Point? FreeSlot(InventoryMenu grid, Item item)
    {
        bool bag = ReferenceEquals(grid.actualInventory, Game1.player.Items);
        int count = bag ? System.Math.Min(grid.inventory.Count, grid.actualInventory.Count) : System.Math.Min(grid.inventory.Count, grid.capacity);

        Point? empty = null;
        for (int i = 0; i < count; i++)
        {
            Item? there = i < grid.actualInventory.Count ? grid.actualInventory[i] : null;
            if (there == null)
                empty ??= grid.inventory[i].bounds.Center;
            else if (there.canStackWith(item) && there.Stack < there.maximumStackSize())
                return grid.inventory[i].bounds.Center;
        }
        return empty;
    }

    /// <summary>Send the chosen item (or the chosen part of it) across, as if the player tapped the other side.</summary>
    public static bool Move(Selection chosen)
    {
        if (Destination(chosen) is not Point to || Game1.activeClickableMenu is not IClickableMenu menu)
            return false;

        if (menu is MenuWithInventory { heldItem: null } holder)
            holder.heldItem = chosen.Item;
        menu.receiveLeftClick(to.X, to.Y);
        menu.releaseLeftClick(to.X, to.Y);
        return true;
    }

    /// <summary>Drop the chosen part of a bag item on the ground.</summary>
    public static void Drop(Selection chosen)
    {
        if (!chosen.InBag || !chosen.Item.canBeDropped())
            return;

        int amount = chosen.Amount;
        Item dropped = chosen.Item;
        if (amount < chosen.Item.Stack)
        {
            dropped = chosen.Item.getOne();
            dropped.Stack = amount;
            chosen.Item.Stack -= amount;
        }
        else
            Utility.removeItemFromInventory(chosen.Index, chosen.Grid.actualInventory);

        Clear(chosen);
        Game1.createItemDebris(dropped, Game1.player.getStandingPosition(), Game1.player.FacingDirection);
        Game1.playSound("throwDownITem");
    }

    /// <summary>Un-choose, including the screen's own note of what's held, so it can't be handled twice.</summary>
    private static void Clear(Selection chosen)
    {
        chosen.Grid.ClearSelection();
        chosen.Grid.currentlyHeldStack = -1;
        if (chosen.Menu is MenuWithInventory holder)
            holder.heldItem = null;
        else if (chosen.Menu is InventoryPage page)
            PageHeldItem?.SetValue(page, null);
    }
}
