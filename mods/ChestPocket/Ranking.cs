using System;

namespace ChestPocket;

/// <summary>How suitable one chest is for one item from the bag. Only chests already holding the item are ranked.</summary>
/// <param name="SameKind">It holds the item at a quality which can share a stack.</param>
/// <param name="Order">The player's sort number, 0 for none.</param>
/// <param name="Amount">How many of the item it holds.</param>
/// <param name="Here">It's in the player's location.</param>
/// <param name="Distance">Tiles from the player, only meaningful when here.</param>
internal readonly record struct Rank(bool SameKind, bool Favorite, int Order, int Amount, bool Here, float Distance)
{
    /// <summary>Negative if the first chest should be filled before the second.</summary>
    public static int Compare(Rank a, Rank b)
    {
        static int Number(int order) => order > 0 ? order : int.MaxValue;

        int result = b.SameKind.CompareTo(a.SameKind);
        if (result == 0) result = b.Favorite.CompareTo(a.Favorite);
        if (result == 0) result = Number(a.Order).CompareTo(Number(b.Order));
        if (result == 0) result = b.Amount.CompareTo(a.Amount);
        if (result == 0) result = b.Here.CompareTo(a.Here);
        if (result == 0 && a.Here) result = a.Distance.CompareTo(b.Distance);
        return result;
    }
}
