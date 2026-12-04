using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace GiftPlanner;

/// <summary>A kind of item you own, with how many, wherever it is stored.</summary>
internal class Stock
{
    public required string ItemId { get; init; }
    public required int Quality { get; init; }
    public required SObject Sample { get; init; }
    public int Count { get; set; }
    public int Price => this.Sample.sellToStorePrice();
    public string Name => this.Sample.DisplayName;
}

/// <summary>Counts what is in the backpack and in every chest, and takes items out again.</summary>
internal static class Storage
{
    /// <summary>Everything which can be given as a gift. The same item with a different quality is a different kind.</summary>
    public static List<Stock> Count()
    {
        var kinds = new Dictionary<(string, int), Stock>();
        foreach (var (items, _) in Containers())
        {
            foreach (Item? item in items)
            {
                if (item is not SObject obj || obj.bigCraftable.Value || !obj.canBeGivenAsGift())
                    continue;
                var key = (obj.QualifiedItemId, obj.Quality);
                if (!kinds.TryGetValue(key, out Stock? stock))
                    kinds[key] = stock = new Stock { ItemId = obj.QualifiedItemId, Quality = obj.Quality, Sample = obj };
                stock.Count += obj.Stack;
            }
        }
        return kinds.Values.ToList();
    }

    /// <summary>Take one of an item out of the backpack or a chest. Returns it, or null if there is none left.</summary>
    public static SObject? TakeOne(string itemId, int quality)
    {
        foreach (var (items, chest) in Containers())
        {
            foreach (Item? item in items)
            {
                if (item is not SObject obj || obj.QualifiedItemId != itemId || obj.Quality != quality)
                    continue;
                var one = (SObject)obj.getOne();
                one.Quality = quality;
                obj.Stack--;
                if (obj.Stack <= 0)
                {
                    if (chest != null)
                    {
                        chest.Items.Remove(obj);
                        chest.clearNulls();
                    }
                    else
                        Game1.player.removeItemFromInventory(obj);
                }
                return one;
            }
        }
        return null;
    }

    /// <summary>The backpack first, then every chest and fridge.</summary>
    private static IEnumerable<(IList<Item> Items, Chest? Chest)> Containers()
    {
        yield return (Game1.player.Items, null);

        var seen = new HashSet<Chest>();
        bool junimo = false;
        var found = new List<Chest>();
        Utility.ForEachLocation(location =>
        {
            foreach (SObject obj in location.Objects.Values)
            {
                if (obj is not Chest chest)
                    continue;
                if (!chest.playerChest.Value && !(chest.bigCraftable.Value && chest.fridge.Value))
                    continue;
                if (chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest)
                {
                    if (junimo)
                        continue;   // every Junimo chest holds the same things
                    junimo = true;
                }
                if (seen.Add(chest))
                    found.Add(chest);
            }
            if (location is StardewValley.Locations.FarmHouse house && house.GetFridge(true) is Chest fridge && seen.Add(fridge))
                found.Add(fridge);
            else if (location is StardewValley.Locations.IslandFarmHouse island && island.visited.Value && island.fridge.Value is Chest islandFridge && seen.Add(islandFridge))
                found.Add(islandFridge);
            return true;
        });

        foreach (Chest chest in found)
            yield return (chest.Items, chest);
    }
}
