using System;
using System.Collections.Generic;
using StardewValley;

namespace ChestPocket;

/// <summary>Moving whole stacks between the bag and the shipping bin. Each item is always in exactly one place.</summary>
internal static class Transfer
{
    /// <summary>Put a bag item in the bin as its own entry, as the game does, so it can be taken back as it was.</summary>
    public static void Ship(IList<Item> bin, Item item, Action<Item> removeFromBag)
    {
        removeFromBag(item);
        bin.Add(item);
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
