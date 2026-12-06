using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using System.Text.RegularExpressions;
using StardewValley.GameData.Crafting;
using StardewValley.Menus;

namespace TailorPreview;

internal enum Kind { Shirts, Pants, Hats, Other }

/// <summary>One thing the sewing machine can make, and the recipes which make it.</summary>
internal class Entry
{
    public string Id = "";
    public string Name = "";
    public Kind Kind;
    public Item Item = null!;
    public List<TailorItemRecipe> Recipes = new();
    public List<string> Where = new();   // for clothes the sewing machine doesn't make: the shops which sell it
}

/// <summary>What the game's tailoring recipes can make. Read live from the game, so other mods' clothing is included.</summary>
internal static class Catalog
{
    private static readonly Dictionary<string, List<string>> Examples = new();

    public static List<TailorItemRecipe> Recipes() =>
        DataLoader.TailoringRecipes(Game1.content) ?? new List<TailorItemRecipe>();

    /// <summary>What a recipe can make for this farmer, the way the game picks it: a feminine result first, else the list, else the one result.</summary>
    public static List<string> Pool(TailorItemRecipe recipe)
    {
        IEnumerable<string?> raw;
        if (!string.IsNullOrEmpty(recipe.CraftedItemIdFeminine) && !Game1.player.IsMale)
            raw = new[] { recipe.CraftedItemIdFeminine };
        else if (recipe.CraftedItemIds is { Count: > 0 })
            raw = recipe.CraftedItemIds;
        else
            raw = new[] { recipe.CraftedItemId };

        return raw.Where(id => !string.IsNullOrEmpty(id))
            .Select(id => TailoringMenu.ConvertLegacyItemId(id!))
            .Where(id => ItemRegistry.GetData(id) != null)
            .Distinct()
            .ToList();
    }

    public static List<Entry> Build()
    {
        var entries = new Dictionary<string, Entry>();
        foreach (TailorItemRecipe recipe in Recipes())
        {
            foreach (string id in Pool(recipe))
            {
                if (!entries.TryGetValue(id, out Entry? entry))
                {
                    Item item = ItemRegistry.Create(id);
                    entries[id] = entry = new Entry { Id = id, Name = item.DisplayName, Item = item, Kind = KindOf(id) };
                }
                entry.Recipes.Add(recipe);
            }
        }
        return entries.Values.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Every shirt, pair of pants and hat the sewing machine does NOT make, with the shops which sell it, if any.</summary>
    public static List<Entry> BuildElsewhere(IEnumerable<Entry> sewing)
    {
        var made = sewing.Select(e => e.Id).ToHashSet();
        var shops = Sources();
        var list = new List<Entry>();
        foreach (string kind in new[] { "(S)", "(P)", "(H)" })
        {
            var definition = ItemRegistry.GetTypeDefinition(kind);
            if (definition == null)
                continue;
            foreach (string local in definition.GetAllIds())
            {
                string id = kind + local;
                if (made.Contains(id) || ItemRegistry.GetData(id) is not { IsErrorItem: false })
                    continue;
                try
                {
                    Item item = ItemRegistry.Create(id);
                    list.Add(new Entry { Id = id, Name = item.DisplayName, Item = item, Kind = KindOf(id), Where = shops.GetValueOrDefault(id) ?? new List<string>() });
                }
                catch (Exception)
                {
                    // a broken item from some mod: skip it
                }
            }
        }
        return list.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Where clothes come from, as far as the game's data says: shops, events, mail and monster drops. Some things are
    /// given out by the game's code itself (treasure chests, achievements, prizes), which no list shows.
    /// </summary>
    private static Dictionary<string, List<string>> Sources()
    {
        var map = new Dictionary<string, List<string>>();

        void Add(string id, string text)
        {
            if (!map.TryGetValue(id, out var places))
                map[id] = places = new List<string>();
            if (!places.Contains(text))
                places.Add(text);
        }

        // any "(S)123", "(P)5" or "(H)Name" written inside a script or letter
        void Scan(string? text, string label)
        {
            if (string.IsNullOrEmpty(text))
                return;
            foreach (Match m in Regex.Matches(text, @"\((S|P|H)\)[A-Za-z0-9_\.\-]+"))
                Add(m.Value, label);
        }

        try
        {
            foreach (var (shopId, shop) in DataLoader.Shops(Game1.content))
            {
                string name = Regex.Replace(shopId.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ");
                foreach (var sale in shop.Items ?? new())
                {
                    string? id = sale.ItemId;
                    if (string.IsNullOrEmpty(id) || id.Contains(' '))
                        continue;   // a search ("ALL_ITEMS ...") rather than one item
                    Add(id, "Sold at " + (sale.Price > 0 ? $"{name}, {sale.Price}g" : name));
                }
            }
        }
        catch (Exception)
        {
            // without the shop list the other sources still work
        }

        try
        {
            foreach (var (key, letter) in DataLoader.Mail(Game1.content))
                Scan(letter, "Sent to you in the mail");
        }
        catch (Exception)
        {
        }

        try
        {
            Utility.ForEachLocation(location =>
            {
                try
                {
                    var events = Game1.content.Load<Dictionary<string, string>>("Data/Events/" + location.Name);
                    foreach (string script in events.Values)
                        Scan(script, "Event in " + (location.DisplayName ?? location.Name));
                }
                catch (Exception)
                {
                    // most places have no events
                }
                return true;
            }, includeInteriors: false, includeGenerated: false);
        }
        catch (Exception)
        {
        }

        return map;
    }

    private static Kind KindOf(string id) =>
        id.StartsWith("(S)") ? Kind.Shirts : id.StartsWith("(P)") ? Kind.Pants : id.StartsWith("(H)") ? Kind.Hats : Kind.Other;

    public static bool Matches(Item item, IList<string>? tags) =>
        tags == null || tags.Count == 0 || tags.All(item.HasContextTag);

    /// <summary>The recipe the sewing machine would use for these two items: the first which fits, as the game does.</summary>
    public static TailorItemRecipe? Match(Item? left, Item? right)
    {
        if (left == null || right == null)
            return null;
        return Recipes().FirstOrDefault(r => Matches(left, r.FirstItemTags) && Matches(right, r.SecondItemTags));
    }

    /*********
    ** What you need
    *********/
    /// <summary>Plain words for a list of item tags: "Cloth", "Any red item", "Any fish".</summary>
    public static string Phrase(IList<string>? tags)
    {
        if (tags == null || tags.Count == 0)
            return "Any item";

        var parts = new List<string>();
        foreach (string raw in tags)
        {
            bool not = raw.StartsWith("!");
            string tag = not ? raw.Substring(1) : raw;
            string text;
            if (tag.StartsWith("id_o_") && ItemRegistry.GetData("(O)" + tag.Substring(5)) is { } data)
                return data.DisplayName;   // one exact item
            else if (tag.StartsWith("color_"))
                text = tag.Substring(6).Replace('_', ' ') + " coloured";
            else if (tag.StartsWith("category_"))
                text = tag.Substring(9).Replace('_', ' ');
            else if (tag.StartsWith("quality_"))
                text = tag.Substring(8).Replace('_', ' ') + " quality";
            else if (tag.StartsWith("item_"))
                text = tag.Substring(5).Replace('_', ' ');
            else
                text = tag.Replace('_', ' ');
            parts.Add(not ? "not " + text : text);
        }
        return "Any " + string.Join(", ", parts) + " item";
    }

    /// <summary>The exact item a list of tags names, if it names one.</summary>
    public static string? ExactId(IList<string>? tags)
    {
        string? tag = tags?.FirstOrDefault(t => t.StartsWith("id_o_"));
        return tag == null ? null : "(O)" + tag.Substring(5);
    }

    private static readonly Dictionary<string, bool> HaveCache = new();

    public static void ResetHave() => HaveCache.Clear();

    /// <summary>Whether you have anything at all which fits the tags. Remembered, since looking through every chest is slow.</summary>
    public static bool HasAny(IList<string>? tags)
    {
        string key = tags == null ? "" : string.Join("|", tags);
        if (!HaveCache.TryGetValue(key, out bool has))
            HaveCache[key] = has = Owned(tags).Count > 0;
        return has;
    }

    /// <summary>What you have anywhere (bag, chests) which fits the tags, most first.</summary>
    public static List<(string Id, int Count)> Owned(IList<string>? tags)
    {
        var found = new Dictionary<string, int>();
        Utility.ForEachItem(item =>
        {
            if (item != null && Matches(item, tags))
                found[item.QualifiedItemId] = found.GetValueOrDefault(item.QualifiedItemId) + item.Stack;
            return true;
        });
        return found.OrderByDescending(p => p.Value).Select(p => (p.Key, p.Value)).ToList();
    }

    /// <summary>A few items which would work, for when you have none. Looked up once per tag list.</summary>
    public static List<string> Suggest(IList<string>? tags)
    {
        string key = tags == null ? "" : string.Join("|", tags);
        if (Examples.TryGetValue(key, out List<string>? known))
            return known;

        var list = new List<string>();
        int looked = 0;
        foreach (string id in Game1.objectData.Keys)
        {
            if (++looked > 1500 || list.Count >= 6)
                break;
            try
            {
                Item item = ItemRegistry.Create("(O)" + id);
                if (Matches(item, tags))
                    list.Add(item.QualifiedItemId);
            }
            catch (Exception)
            {
                // an item the game can't make: skip it
            }
        }
        return Examples[key] = list;
    }
}
