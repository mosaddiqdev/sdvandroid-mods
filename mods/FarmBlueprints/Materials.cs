using System.Collections.Generic;
using System.Linq;
using StardewValley;

namespace FarmBlueprints;

internal static class Materials
{
    /// <summary>Stands for gold in the lists below.</summary>
    public const string Gold = "$gold";

    /// <summary>Everything a blueprint takes, by item id (buildings add their materials and their gold).</summary>
    public static Dictionary<string, int> Needs(Blueprint plan)
    {
        var need = new Dictionary<string, int>();
        void Add(string id, int count)
        {
            if (count > 0 && !string.IsNullOrEmpty(id))
                need[id] = need.GetValueOrDefault(id) + count;
        }

        foreach (Piece piece in plan.Pieces)
        {
            if (piece.Kind != PieceKind.Building)
            {
                Add(piece.Item, 1);
                continue;
            }
            if (!Game1.buildingData.TryGetValue(piece.Id, out var data))
                continue;
            Add(Gold, data.BuildCost);
            foreach (var material in data.BuildMaterials ?? new())
                Add(ItemRegistry.QualifyItemId(material.ItemId) ?? material.ItemId, material.Amount);
        }
        return need;
    }

    /// <summary>How many of each item you have in your bag and your chests.</summary>
    public static Dictionary<string, int> Have(IEnumerable<string> ids)
    {
        var want = new HashSet<string>(ids);
        var found = new Dictionary<string, int>();
        Utility.ForEachItem(item =>
        {
            if (item != null && want.Contains(item.QualifiedItemId))
                found[item.QualifiedItemId] = found.GetValueOrDefault(item.QualifiedItemId) + item.Stack;
            return true;
        });
        found[Gold] = Game1.player.Money;
        return found;
    }

    public static string Name(string id) => id == Gold ? "Gold" : ItemRegistry.GetDataOrErrorItem(id).DisplayName;
}
