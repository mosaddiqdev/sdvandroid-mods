using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Objects;

namespace ChestPocket;

/// <summary>One chest the player can open.</summary>
internal class ChestEntry
{
    // the same keys Chests Anywhere uses, so names and groups set there carry over
    private const string NameKey = "Pathoschild.ChestsAnywhere/Name";
    private const string GroupKey = "Pathoschild.ChestsAnywhere/Category";
    private const string HiddenKey = "Pathoschild.ChestsAnywhere/IsIgnored";
    private const string FavoriteKey = "You.ChestPocket/Favorite";

    public Chest Chest { get; }
    public GameLocation Location { get; }
    public string Place { get; }
    public string DefaultName { get; }
    public bool IsFridge { get; }

    public ChestEntry(Chest chest, GameLocation location, string place, string defaultName, bool isFridge)
    {
        this.Chest = chest;
        this.Location = location;
        this.Place = place;
        this.DefaultName = defaultName;
        this.IsFridge = isFridge;
    }

    public string Name
    {
        get => this.Read(NameKey) ?? this.DefaultName;
        set => this.Write(NameKey, value == this.DefaultName ? null : value);
    }

    /// <summary>The sidebar group: the player's own, or the location.</summary>
    public string Group
    {
        get => this.Read(GroupKey) ?? this.Place;
        set => this.Write(GroupKey, value == this.Place ? null : value);
    }

    public bool Favorite
    {
        get => this.Read(FavoriteKey) != null;
        set => this.Write(FavoriteKey, value ? "true" : null);
    }

    public bool Hidden
    {
        get => string.Equals(this.Read(HiddenKey), "true", StringComparison.OrdinalIgnoreCase);
        set => this.Write(HiddenKey, value ? "true" : null);
    }

    public IList<Item> Items => this.Chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);

    public void Reset()
    {
        foreach (string key in new[] { NameKey, GroupKey, HiddenKey, FavoriteKey })
            this.Chest.modData.Remove(key);
    }

    private string? Read(string key) =>
        this.Chest.modData.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    private void Write(string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            this.Chest.modData.Remove(key);
        else
            this.Chest.modData[key] = value.Trim();
    }
}

internal static class ChestIndex
{
    /// <summary>Find every player chest and fridge, favourites first.</summary>
    public static List<ChestEntry> Find()
    {
        var found = new List<ChestEntry>();
        var names = new Dictionary<string, int>();
        bool junimoAdded = false;

        void Add(Chest chest, GameLocation location, string place, string name, bool isFridge)
        {
            string key = place + "/" + name;
            names[key] = names.TryGetValue(key, out int count) ? count + 1 : 1;
            found.Add(new ChestEntry(chest, location, place, names[key] > 1 ? $"{name} {names[key]}" : name, isFridge));
        }

        Utility.ForEachLocation(location =>
        {
            string place = string.IsNullOrWhiteSpace(location.DisplayName) ? location.Name : location.DisplayName;

            if (location is FarmHouse house && house.fridgePosition != Point.Zero)
                Add(house.fridge.Value, location, place, "Fridge", true);
            else if (location is IslandFarmHouse island && island.visited.Value)
                Add(island.fridge.Value, location, place, "Fridge", true);

            foreach (var pair in location.Objects.Pairs)
            {
                if (pair.Value is not Chest chest || !chest.playerChest.Value)
                    continue;

                // every Junimo chest shares one inventory, so list it once
                if (chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest)
                {
                    if (junimoAdded)
                        continue;
                    junimoAdded = true;
                }

                Add(chest, location, place, chest.DisplayName, false);
            }
            return true;
        });

        return found
            .OrderByDescending(p => p.Favorite)
            .ThenBy(p => p.Group, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Open the game's own chest screen. Returns false if another player is using it.</summary>
    public static bool Open(ChestEntry entry)
    {
        Chest chest = entry.Chest;
        if (Context.IsMultiplayer && chest.GetMutex().IsLocked())
            return false;

        // the Android game handles item moves itself when given the menu this way
        var menu = new ItemGrabMenu(
            inventory: entry.Items,
            reverseGrab: true,
            showReceivingMenu: true,
            highlightFunction: InventoryMenu.highlightAllItems,
            behaviorOnItemSelectFunction: null,
            message: null,
            behaviorOnItemGrab: null,
            canBeExitedWithKey: true,
            showOrganizeButton: true,
            source: ItemGrabMenu.source_chest,
            sourceItem: chest,
            context: chest
        );
        if (entry.IsFridge)
        {
            menu.chestColorPicker = null;
            menu.colorPickerToggleButton = null;
        }
        Game1.activeClickableMenu = menu;
        return true;
    }
}
