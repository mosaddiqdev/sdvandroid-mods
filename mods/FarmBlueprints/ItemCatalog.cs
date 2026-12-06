using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace FarmBlueprints;

internal record CatalogEntry(string Id, string Name, Item Item);

/// <summary>Everything which can be placed in the world, sorted into a few groups. Built once, the first time it's needed.</summary>
internal static class ItemCatalog
{
    public static readonly string[] Tabs = { "Craftables", "Furniture", "Floors", "Fences", "Trees", "Objects" };

    private static Dictionary<string, List<CatalogEntry>>? cache;

    public static List<CatalogEntry> Of(string tab)
    {
        cache ??= Build();
        return cache.TryGetValue(tab, out var list) ? list : new List<CatalogEntry>();
    }

    private static Dictionary<string, List<CatalogEntry>> Build()
    {
        var groups = Tabs.ToDictionary(t => t, _ => new List<CatalogEntry>());

        void Add(string tab, Item item) => groups[tab].Add(new CatalogEntry(item.QualifiedItemId, item.DisplayName, item));

        foreach (string typeId in new[] { "(BC)", "(F)", "(O)" })
        {
            IEnumerable<string> ids;
            try
            {
                ids = ItemRegistry.GetTypeDefinition(typeId).GetAllIds().ToList();
            }
            catch (Exception)
            {
                continue;
            }

            foreach (string id in ids)
            {
                try
                {
                    Item item = ItemRegistry.Create(typeId + id);
                    if (ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId).IsErrorItem)
                        continue;

                    if (typeId == "(BC)")
                        Add("Craftables", item);
                    else if (typeId == "(F)")
                        Add("Furniture", item);
                    else if (Flooring.GetFloorPathItemLookup().ContainsKey(item.QualifiedItemId) || Flooring.GetFloorPathItemLookup().ContainsKey(item.ItemId))
                        Add("Floors", item);
                    else if (item is Fence)
                        Add("Fences", item);
                    else if (Tree.GetWildTreeSeedLookup().ContainsKey(item.ItemId) || Game1.fruitTreeData.ContainsKey(item.ItemId))
                        Add("Trees", item);
                    else if (item is StardewValley.Object o && o.isPlaceable() && o.Category != StardewValley.Object.SeedsCategory)
                        Add("Objects", item);
                }
                catch (Exception)
                {
                    // an item which can't be made is just left out
                }
            }
        }

        foreach (var list in groups.Values)
            list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return groups;
    }
}
