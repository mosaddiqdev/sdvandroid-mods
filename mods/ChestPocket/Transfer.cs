using System;
using System.Collections.Generic;
using StardewValley;

namespace ChestPocket;

/// <summary>Moving whole stacks between the bag and the shipping bin. Each item is always in exactly one place.</summary>
internal static class Transfer
{
    /// <summary>Put a bag item in the bin, topping up matching stacks first.</summary>
    public static void Ship(IList<Item> bin, Item item, Action<Item> removeFromBag)
    {
        foreach (Item slot in bin)
        {
            if (slot == null || !slot.canStackWith(item))
                continue;

            item.Stack = slot.addToStack(item);   // returns what didn't fit
            if (item.Stack <= 0)
                break;
        }

        if (item.Stack > 0)
            bin.Add(item);
        removeFromBag(item);
    }

    /// <summary>Take an item back. Whatever doesn't fit in the bag stays in the bin.</summary>
    /// <param name="addToBag">Adds an item to the bag and returns what didn't fit, or null.</param>
    /// <returns>Whether all of it was taken.</returns>
    public static bool Take(IList<Item> bin, Item item, Func<Item, Item?> addToBag)
    {
        Item? left = addToBag(item);
        if (left != null && left.Stack > 0)
            return false;   // the bin's item now holds just the remainder

        bin.Remove(item);
        return true;
    }
}
